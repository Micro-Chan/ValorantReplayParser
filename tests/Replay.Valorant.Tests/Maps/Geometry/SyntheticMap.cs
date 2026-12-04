using System.Text.Json;

namespace Replay.Valorant.Tests.Maps.Geometry;

/// <summary>Writes a tiny extracted-map folder: one square mesh (200 × 200 cm in the YZ plane) placed as walls.</summary>
internal static class SyntheticMap
{
    /// <summary>A wall: centre x/y/z, scale along Y (width/200) and Z (height/200), in a sublevel.</summary>
    public sealed record Wall(string Sublevel, double X, double Y, double Z, double ScaleY, double ScaleZ, string? ActorClass = "StaticMeshActor");

    public static string Write(string root, string codename, IReadOnlyDictionary<string, string> streaming, params Wall[][] placements)
    {
        var folder = Path.Combine(root, codename);
        Directory.CreateDirectory(Path.Combine(folder, "meshes"));
        using (var writer = new BinaryWriter(File.Create(Path.Combine(folder, "meshes", "0.bin"))))
        {
            float[] vertices = [0, -100, -100, 0, 100, -100, 0, 100, 100, 0, -100, 100];
            uint[] indices = [0, 1, 2, 0, 2, 3];
            writer.Write(4);
            writer.Write(indices.Length);
            foreach (var v in vertices) writer.Write(v);
            foreach (var i in indices) writer.Write(i);
        }

        File.WriteAllText(Path.Combine(folder, "meshes.json"), """[{"id":0,"path":"/Game/Test/SM_Wall.SM_Wall"}]""");
        File.WriteAllText(Path.Combine(folder, "manifest.json"), JsonSerializer.Serialize(new { sublevels = streaming }));
        File.WriteAllLines(Path.Combine(folder, "placements.jsonl"), placements.Select(walls => JsonSerializer.Serialize(new
        {
            sublevel = walls[0].Sublevel,
            actor = "Wall",
            actorClass = walls[0].ActorClass,
            component = "StaticMeshComponent0",
            componentClass = "StaticMeshComponent",
            mesh = 0,
            hiddenInGame = false,
            visible = true,
            collisionProfile = "BlockAll",
            transforms = walls.Select(w => new[] { w.X, w.Y, w.Z, 0, 0, 0, 1, 1, w.ScaleY, w.ScaleZ }),
        })));
        return folder;
    }

    public static string TempRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "valorant-geometry-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }
}
