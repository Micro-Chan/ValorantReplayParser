using System.Numerics;
using System.Text.Json;
using Replay.Models.Unreal;

namespace Replay.Valorant.Maps.Geometry;

/// <summary>One placed mesh component of an extracted map, as listed in its <c>placements.jsonl</c>.</summary>
/// <param name="Index">Position in the file.</param>
/// <param name="Sublevel">Streamed sublevel, e.g. <c>Duality_Art_A</c> or <c>Duality_BVPawn</c>.</param>
/// <param name="Actor">Level actor name.</param>
/// <param name="ActorClass">Actor class, e.g. <c>StaticMeshActor</c> or <c>BP_BlockingVolume_C</c>.</param>
/// <param name="Component">Component name.</param>
/// <param name="ComponentClass">Component class, e.g. <c>StaticMeshComponent</c>.</param>
/// <param name="MeshId">Mesh id within the map folder.</param>
/// <param name="MeshPath">Mesh asset path.</param>
/// <param name="HiddenInGame">The component is not drawn in game.</param>
/// <param name="Visible">The component's visibility flag.</param>
/// <param name="CollisionProfile">Collision profile, e.g. <c>BlockAll</c>, or null for the default.</param>
/// <param name="CollisionEnabled">Collision setting, e.g. <c>ECollisionEnabled::NoCollision</c>, or null for the default.</param>
/// <param name="Instances">How many instances the component places.</param>
/// <param name="Streaming">
/// How the map streams the sublevel: <c>Persistent</c>, <c>AlwaysLoaded</c> (every match) or <c>Dynamic</c> (on
/// demand: game modes, buy-phase barriers, greybox and test layouts).
/// </param>
public sealed record ValorantMapComponent(
    int Index,
    string Sublevel,
    string? Actor,
    string? ActorClass,
    string? Component,
    string? ComponentClass,
    int MeshId,
    string MeshPath,
    bool HiddenInGame,
    bool Visible,
    string? CollisionProfile,
    string? CollisionEnabled,
    int Instances,
    string Streaming)
{
    /// <summary>
    /// The component exists during a standard (spike) match round: its sublevel is always loaded, or is the spike mode
    /// sublevel. Excludes other modes, greybox/test layouts and the buy-phase spawn barriers.
    /// </summary>
    public bool InStandardRound => Streaming is "Persistent" or "AlwaysLoaded" ||
                                   (Streaming == "Dynamic" && Sublevel.Contains("Bomb", StringComparison.OrdinalIgnoreCase));

    /// <summary>An invisible blocking volume (<c>_BVPawn</c> for players, <c>_BVProjectile</c> for projectiles).</summary>
    public bool IsBlockingVolume => Sublevel.Contains("_BV", StringComparison.Ordinal);

    /// <summary>The component has collision turned off (decoration such as trims and foliage cards).</summary>
    public bool HasNoCollision => CollisionEnabled == "ECollisionEnabled::NoCollision" || CollisionProfile == "NoCollision";

    /// <summary>
    /// An invisible gameplay helper: kill/trigger/blocking volumes, buy-phase spawn barriers, sound barriers, spike
    /// site outlines and volumes, POIs, spawners, rope thresholds, and no-collision meshes in a <c>_Gameplay</c>
    /// sublevel, and the invisible navigation targeting meshes (<c>*_NavMesh_Targeting*</c>).
    /// </summary>
    public bool IsGameplayHelper =>
        MeshPath.Contains("NavMesh", StringComparison.OrdinalIgnoreCase) ||
        (ActorClass is { } actor && HelperClassWords.Any(word => actor.Contains(word, StringComparison.OrdinalIgnoreCase))) ||
        (HasNoCollision && Sublevel.Contains("_Gameplay", StringComparison.OrdinalIgnoreCase));

    /// <summary>Blocks a bullet: in the round, has collision and is not a volume or helper.</summary>
    public bool BlocksBullets => InStandardRound && !IsBlockingVolume && !IsGameplayHelper && !HasNoCollision;

    /// <summary>Blocks sight: in the round and drawn (collision or not, e.g. foliage), not a volume or helper.</summary>
    public bool BlocksSight => InStandardRound && !IsBlockingVolume && !IsGameplayHelper && !HiddenInGame && Visible;

    private static readonly string[] HelperClassWords =
    [
        "Volume", "Barrier", "Outline", "POI", "Landmark", "Spawner", "SpawnLocation", "RopeAscender", "Trigger",
        "BombDestination",
    ];
}

/// <summary>The first surface a segment hits.</summary>
/// <param name="Distance">Distance from the segment start, in cm.</param>
/// <param name="Point">Where it hits.</param>
/// <param name="Component">The component hit.</param>
public sealed record ValorantMapHit(float Distance, FVector Point, ValorantMapComponent Component);

/// <summary>
/// A map's triangles in world space (the replay's coordinates), loaded from a local extraction (see
/// docs/REVERSE_ENGINEERING_NOTES.md "Map geometry"), with a bounding volume hierarchy for segment tests.
/// </summary>
/// <remarks>No game data ships with the parser: the folder comes from the user's own extraction.</remarks>
public sealed class ValorantMapGeometry
{
    private const int LeafSize = 6;

    private readonly Vector3[] _a;
    private readonly Vector3[] _b;
    private readonly Vector3[] _c;
    private readonly int[] _owner;
    private readonly int[] _order;
    private readonly List<Node> _nodes = [];

    private ValorantMapGeometry(
        IReadOnlyList<ValorantMapComponent> components, Vector3[] a, Vector3[] b, Vector3[] c, int[] owner)
    {
        Components = components;
        _a = a;
        _b = b;
        _c = c;
        _owner = owner;
        _order = Enumerable.Range(0, a.Length).ToArray();
        if (a.Length > 0)
        {
            var centroids = new Vector3[a.Length];
            for (var i = 0; i < a.Length; i++)
            {
                centroids[i] = (a[i] + b[i] + c[i]) / 3f;
            }

            Build(0, a.Length, centroids);
        }
    }

    /// <summary>Every component in the folder, including those not loaded as triangles.</summary>
    public IReadOnlyList<ValorantMapComponent> Components { get; }

    /// <summary>Triangles loaded.</summary>
    public int TriangleCount => _a.Length;

    /// <summary>
    /// Loads a map folder (<c>placements.jsonl</c> and <c>meshes/*.bin</c>), keeping the components
    /// <paramref name="include"/> accepts (all when null).
    /// </summary>
    public static ValorantMapGeometry Load(string mapFolder, Func<ValorantMapComponent, bool>? include = null)
    {
        var meshPaths = ReadMeshPaths(Path.Combine(mapFolder, "meshes.json"));
        var streaming = ReadStreaming(Path.Combine(mapFolder, "manifest.json"));
        var meshes = new Dictionary<int, (Vector3[] Vertices, uint[] Indices)>();
        var components = new List<ValorantMapComponent>();
        var a = new List<Vector3>();
        var b = new List<Vector3>();
        var c = new List<Vector3>();
        var owner = new List<int>();
        foreach (var line in File.ReadLines(Path.Combine(mapFolder, "placements.jsonl")))
        {
            using var json = JsonDocument.Parse(line);
            var root = json.RootElement;
            var meshId = root.GetProperty("mesh").GetInt32();
            var transforms = root.GetProperty("transforms");
            var component = new ValorantMapComponent(
                components.Count,
                root.GetProperty("sublevel").GetString() ?? "",
                Text(root, "actor"),
                Text(root, "actorClass"),
                Text(root, "component"),
                Text(root, "componentClass"),
                meshId,
                meshPaths.GetValueOrDefault(meshId) ?? "",
                root.TryGetProperty("hiddenInGame", out var hidden) && hidden.GetBoolean(),
                !root.TryGetProperty("visible", out var visible) || visible.GetBoolean(),
                Text(root, "collisionProfile"),
                Text(root, "collisionEnabled"),
                transforms.GetArrayLength(),
                streaming.GetValueOrDefault(root.GetProperty("sublevel").GetString() ?? "", "Unknown"));
            components.Add(component);
            if (include is not null && !include(component))
            {
                continue;
            }

            if (!meshes.TryGetValue(meshId, out var mesh))
            {
                mesh = ReadMesh(Path.Combine(mapFolder, "meshes", $"{meshId}.bin"));
                meshes[meshId] = mesh;
            }

            foreach (var t in transforms.EnumerateArray())
            {
                var v = t.EnumerateArray().Select(e => (float)e.GetDouble()).ToArray();
                var translation = new Vector3(v[0], v[1], v[2]);
                var rotation = new Quaternion(v[3], v[4], v[5], v[6]);
                var scale = new Vector3(v[7], v[8], v[9]);
                var world = mesh.Vertices.Select(p => Vector3.Transform(p * scale, rotation) + translation).ToArray();
                for (var i = 0; i + 2 < mesh.Indices.Length; i += 3)
                {
                    a.Add(world[mesh.Indices[i]]);
                    b.Add(world[mesh.Indices[i + 1]]);
                    c.Add(world[mesh.Indices[i + 2]]);
                    owner.Add(component.Index);
                }
            }
        }

        return new ValorantMapGeometry(components, [.. a], [.. b], [.. c], [.. owner]);
    }

    /// <summary>
    /// The first surface between <paramref name="from"/> and <paramref name="to"/> from a component
    /// <paramref name="blocks"/> accepts (all loaded components when null), or null when the segment is clear.
    /// </summary>
    public ValorantMapHit? Raycast(FVector from, FVector to, Func<ValorantMapComponent, bool>? blocks = null)
    {
        if (_nodes.Count == 0)
        {
            return null;
        }

        var origin = new Vector3((float)from.X, (float)from.Y, (float)from.Z);
        var delta = new Vector3((float)to.X, (float)to.Y, (float)to.Z) - origin;
        var length = delta.Length();
        if (length < 1e-3f)
        {
            return null;
        }

        var direction = delta / length;
        var inverse = new Vector3(1f / direction.X, 1f / direction.Y, 1f / direction.Z);
        var best = length;
        var bestTriangle = -1;
        Span<int> stack = stackalloc int[128];
        var top = 0;
        stack[top++] = 0;
        while (top > 0)
        {
            var node = _nodes[stack[--top]];
            if (!HitsBox(node.Min, node.Max, origin, inverse, best))
            {
                continue;
            }

            if (node.Count > 0)
            {
                for (var k = node.Start; k < node.Start + node.Count; k++)
                {
                    var triangle = _order[k];
                    if (Intersect(origin, direction, triangle, out var distance) && distance < best &&
                        (blocks is null || blocks(Components[_owner[triangle]])))
                    {
                        best = distance;
                        bestTriangle = triangle;
                    }
                }
            }
            else if (top + 2 <= stack.Length)
            {
                stack[top++] = node.Left;
                stack[top++] = node.Right;
            }
        }

        if (bestTriangle < 0)
        {
            return null;
        }

        var point = origin + direction * best;
        return new ValorantMapHit(best, new FVector(point.X, point.Y, point.Z), Components[_owner[bestTriangle]]);
    }

    private bool Intersect(Vector3 origin, Vector3 direction, int triangle, out float distance)
    {
        // Möller–Trumbore, both faces.
        distance = 0;
        var edge1 = _b[triangle] - _a[triangle];
        var edge2 = _c[triangle] - _a[triangle];
        var p = Vector3.Cross(direction, edge2);
        var determinant = Vector3.Dot(edge1, p);
        if (MathF.Abs(determinant) < 1e-8f)
        {
            return false;
        }

        var inverse = 1f / determinant;
        var s = origin - _a[triangle];
        var u = Vector3.Dot(s, p) * inverse;
        if (u is < 0 or > 1)
        {
            return false;
        }

        var q = Vector3.Cross(s, edge1);
        var v = Vector3.Dot(direction, q) * inverse;
        if (v < 0 || u + v > 1)
        {
            return false;
        }

        distance = Vector3.Dot(edge2, q) * inverse;
        return distance > 0.01f;
    }

    private static bool HitsBox(Vector3 min, Vector3 max, Vector3 origin, Vector3 inverse, float limit)
    {
        var t1 = (min - origin) * inverse;
        var t2 = (max - origin) * inverse;
        var near = Vector3.Min(t1, t2);
        var far = Vector3.Max(t1, t2);
        var enter = MathF.Max(MathF.Max(near.X, near.Y), MathF.Max(near.Z, 0));
        var exit = MathF.Min(MathF.Min(far.X, far.Y), MathF.Min(far.Z, limit));
        return enter <= exit;
    }

    private int Build(int start, int count, Vector3[] centroids)
    {
        var index = _nodes.Count;
        _nodes.Add(default);
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        var centroidMin = new Vector3(float.MaxValue);
        var centroidMax = new Vector3(float.MinValue);
        for (var k = start; k < start + count; k++)
        {
            var t = _order[k];
            min = Vector3.Min(min, Vector3.Min(_a[t], Vector3.Min(_b[t], _c[t])));
            max = Vector3.Max(max, Vector3.Max(_a[t], Vector3.Max(_b[t], _c[t])));
            centroidMin = Vector3.Min(centroidMin, centroids[t]);
            centroidMax = Vector3.Max(centroidMax, centroids[t]);
        }

        var extent = centroidMax - centroidMin;
        if (count <= LeafSize || extent.Length() < 1e-3f)
        {
            _nodes[index] = new Node(min, max, -1, -1, start, count);
            return index;
        }

        var axis = extent.X >= extent.Y && extent.X >= extent.Z ? 0 : extent.Y >= extent.Z ? 1 : 2;
        var middle = start + count / 2;
        Array.Sort(_order, start, count, Comparer<int>.Create((x, y) => Axis(centroids[x], axis).CompareTo(Axis(centroids[y], axis))));
        var leftIndex = Build(start, middle - start, centroids);
        var rightIndex = Build(middle, start + count - middle, centroids);
        _nodes[index] = new Node(min, max, leftIndex, rightIndex, 0, 0);
        return index;
    }

    private static float Axis(Vector3 v, int axis) => axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static Dictionary<int, string> ReadMeshPaths(string file)
    {
        var paths = new Dictionary<int, string>();
        if (!File.Exists(file))
        {
            return paths;
        }

        using var json = JsonDocument.Parse(File.ReadAllText(file));
        foreach (var mesh in json.RootElement.EnumerateArray())
        {
            paths[mesh.GetProperty("id").GetInt32()] = mesh.GetProperty("path").GetString() ?? "";
        }

        return paths;
    }

    private static Dictionary<string, string> ReadStreaming(string file)
    {
        var streaming = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(file))
        {
            return streaming;
        }

        using var json = JsonDocument.Parse(File.ReadAllText(file));
        if (json.RootElement.TryGetProperty("sublevels", out var sublevels) && sublevels.ValueKind == JsonValueKind.Object)
        {
            foreach (var sublevel in sublevels.EnumerateObject())
            {
                streaming[sublevel.Name] = sublevel.Value.GetString() ?? "Unknown";
            }
        }

        return streaming;
    }

    private static (Vector3[] Vertices, uint[] Indices) ReadMesh(string file)
    {
        using var reader = new BinaryReader(File.OpenRead(file));
        var vertexCount = reader.ReadInt32();
        var indexCount = reader.ReadInt32();
        var vertices = new Vector3[vertexCount];
        for (var i = 0; i < vertexCount; i++)
        {
            vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }

        var indices = new uint[indexCount];
        for (var i = 0; i < indexCount; i++)
        {
            indices[i] = reader.ReadUInt32();
        }

        return (vertices, indices);
    }

    /// <summary>A tree node: children for an inner node, a run of <see cref="_order"/> for a leaf (Count &gt; 0).</summary>
    private readonly record struct Node(Vector3 Min, Vector3 Max, int Left, int Right, int Start, int Count);
}
