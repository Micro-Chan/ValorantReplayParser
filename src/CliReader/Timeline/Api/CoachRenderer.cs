using System.Buffers.Binary;
using System.IO.Compression;
using Replay.Models.Unreal;
using Replay.Valorant.Maps.Geometry;

namespace CliReader.Timeline;

/// <summary>Small, texture-free analytical images. Each pixel has a corresponding world ray.</summary>
internal static class CoachRenderer
{
    private const int Width = 480, Height = 270;
    private const double Scale = 20; // overhead centimetres per pixel
    private const int Focus = 0xffd166, Ally = 0x41e5da, Enemy = 0xff637d, Utility = 0xa78bfa;

    internal sealed record Marker(string Player, int X, int Y, string Point, float Sample);
    internal sealed record Image(string View, float T, string Player, int Width, int Height, List<Marker> Markers,
        string Reconstruction, double? CmPerPixel, string Legend, string Mime, string Base64);

    public static Image Render(Scene scene, string player, string? view)
    {
        if (view is not ("pov" or "overhead")) throw new ArgumentException("Use pov or overhead.");
        var map = scene.Map ?? throw new ArgumentException("Map geometry unavailable.");
        var camera = scene.Require(player);
        var eye = Scene.Eye(camera);
        bool overhead = view == "overhead";
        int[] pixels = new int[Width * Height];
        double yaw = camera.Yaw * Math.PI / 180, pitch = camera.Pitch * Math.PI / 180;
        double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch);
        double step = 2 * Math.Tan(ValorantSightlines.HorizontalFieldOfView * Math.PI / 360) / Width;
        Parallel.For(0, Height, y =>
        {
            for (int x = 0; x < Width; x++)
            {
                FVector origin, end;
                if (overhead)
                {
                    // Horizontal slice at the observer's eye height. No roofs above this plane.
                    origin = new(eye.X + (x + 0.5 - Width / 2) * Scale, eye.Y + (y + 0.5 - Height / 2) * Scale, eye.Z);
                    end = origin with { Z = origin.Z - 650 };
                }
                else
                {
                    origin = eye;
                    double right = (x + 0.5 - Width / 2) * step, up = (Height / 2 - y - 0.5) * step;
                    double ahead = cp - sp * up;
                    end = new(eye.X + 30000 * (cy * ahead - sy * right),
                        eye.Y + 30000 * (sy * ahead + cy * right), eye.Z + 30000 * (sp + cp * up));
                }
                var hit = map.Raycast(origin, end);
                var point = hit?.Point ?? end;
                var color = 0x0c1321;
                if (hit != null)
                {
                    var depth = overhead ? Math.Clamp(1 - Math.Abs(hit.Distance - 165) / 240, 0, 1)
                        : 1 / (1 + hit.Distance / 1500.0);
                    int light = (int)(120 * depth);
                    color = 0x203047 + light * 0x010101;
                }
                foreach (var blocker in scene.Obstacles)
                    if (blocker.Intersects(origin, point))
                    {
                        color = Utility;
                        break;
                    }
                pixels[y * Width + x] = color;
            }
        });

        void Dot(int x, int y, int radius, int color)
        {
            for (int j = -radius; j <= radius; j++)
                for (int i = -radius; i <= radius; i++)
                    if (i * i + j * j <= radius * radius && (uint)(x + i) < Width && (uint)(y + j) < Height)
                        pixels[(y + j) * Width + x + i] = color;
        }
        if (overhead)
        {
            var filled = new bool[pixels.Length];
            foreach (var ray in scene.Cone(player, 720))
            {
                double angle = ray.Yaw * Math.PI / 180;
                for (int i = 0; i * Scale < ray.DistanceCm; i++)
                {
                    int x = Width / 2 + (int)Math.Round(Math.Cos(angle) * i);
                    int y = Height / 2 + (int)Math.Round(Math.Sin(angle) * i);
                    if ((uint)x >= Width || (uint)y >= Height) break;
                    int at = y * Width + x;
                    if (filled[at]) continue;
                    filled[at] = true;
                    pixels[at] = (pixels[at] & 0xfefefe) / 2 + 0x76602a;
                }
            }
        }
        List<Marker> markers = [];
        foreach (var (name, pose) in scene.Players.OrderBy(p => p.Key == player))
        {
            int x, y;
            string point;
            if (overhead)
            {
                x = (int)Math.Floor((pose.Position.X - eye.X) / Scale + Width / 2);
                y = (int)Math.Floor((pose.Position.Y - eye.Y) / Scale + Height / 2);
                point = "position";
            }
            else
            {
                if (name == player) continue;
                var sight = scene.Sight(player, name);
                if (sight.PotentialContact != true) continue;
                var projected = sight.Head is { Clear: true, U: not null } ? sight.Head : sight.Chest;
                x = Math.Min(Width - 1, (int)(projected.U!.Value * Width));
                y = Math.Min(Height - 1, (int)(projected.V!.Value * Height));
                point = projected == sight.Head ? "head" : "chest";
            }
            if ((uint)x >= Width || (uint)y >= Height) continue;
            int color = name == player ? Focus : name.EndsWith(" A", StringComparison.Ordinal) || name.EndsWith(" B", StringComparison.Ordinal)
                ? (name[^1] == player[^1] ? Ally : Enemy) : 0xffffff;
            if (overhead)
            {
                var angle = pose.Yaw * Math.PI / 180;
                for (int i = 0; i <= 14; i++)
                    Dot(x + (int)(Math.Cos(angle) * i), y + (int)(Math.Sin(angle) * i), 1, color);
            }
            Dot(x, y, 5, 0x07101c);
            Dot(x, y, 4, color);
            markers.Add(new(name, x, y, point, pose.T));
        }
        if (!overhead)
            for (int i = -8; i <= 8; i++)
                if (Math.Abs(i) >= 3)
                {
                    Dot(Width / 2 + i, Height / 2, 0, Focus);
                    Dot(Width / 2, Height / 2 + i, 0, Focus);
                }
        return new Image(view, scene.T, player, Width, Height, markers,
            overhead ? "omniscient eye-height slice, +X right, +Y down" : "103 degree geometric depth",
            overhead ? Scale : null, "gold focus, teal ally, pink opponent, purple vision utility",
            "image/png", Convert.ToBase64String(Png(pixels)));
    }

    // Dependency-free RGB PNG, one unfiltered scanline per row.
    private static byte[] Png(int[] pixels)
    {
        using var image = new MemoryStream();
        image.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        void Number(uint n)
        {
            Span<byte> bytes = stackalloc byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, n);
            image.Write(bytes);
        }
        void Chunk(ReadOnlySpan<byte> name, ReadOnlySpan<byte> data)
        {
            Number((uint)data.Length);
            var start = (int)image.Position;
            image.Write(name);
            image.Write(data);
            uint crc = uint.MaxValue;
            foreach (byte b in image.GetBuffer().AsSpan(start, 4 + data.Length))
            {
                crc ^= b;
                for (int i = 0; i < 8; i++) crc = (crc >> 1) ^ ((crc & 1) == 1 ? 0xedb88320u : 0u);
            }
            Number(~crc);
        }
        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), Height);
        header[8] = 8;
        header[9] = 2;
        Chunk("IHDR"u8, header);
        using var compressed = new MemoryStream();
        using (var z = new ZLibStream(compressed, CompressionLevel.Fastest, true))
        {
            byte[] line = new byte[Width * 3 + 1];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int rgb = pixels[y * Width + x];
                    line[1 + 3 * x] = (byte)(rgb >> 16);
                    line[2 + 3 * x] = (byte)(rgb >> 8);
                    line[3 + 3 * x] = (byte)rgb;
                }
                z.Write(line);
            }
        }
        Chunk("IDAT"u8, compressed.ToArray());
        Chunk("IEND"u8, []);
        return image.ToArray();
    }
}
