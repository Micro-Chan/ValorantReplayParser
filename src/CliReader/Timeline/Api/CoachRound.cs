using System.Text.Json;
using Replay.Models.Unreal;
using Replay.Valorant.Events.Sight;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.Maps.Geometry;

namespace CliReader.Timeline;

internal sealed class CoachRound(RoundInfo info, RoundData data, Dictionary<string, Sample[]> tracks)
{
    internal RoundInfo Info => info;
    private readonly Replay.Models.Events.ReplayEvent[] _effects = data.Effects.Ordered();
    internal static float Time(JsonElement e) => e.GetProperty("t").GetSingle();
    internal static string? Field(JsonElement e, string field) =>
        e.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    public Sample? At(string player, float t, bool beforeDeaths = false)
    {
        if (!tracks.TryGetValue(player, out var track)) return null;
        var life = data.Lives.LastOrDefault(x => x.Player == player && (x.Time < t || (x.Time == t && (x.Alive || !beforeDeaths))));
        if (life is { Alive: false }) return null;
        int lo = 0, hi = track.Length;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (track[mid].T <= t) lo = mid + 1;
            else hi = mid;
        }
        if (lo == 0 || t - track[lo - 1].T > 1 || track[lo - 1].T < life?.Time) return null;
        return track[lo - 1];
    }

    internal static object Pose(Sample m) => new
    {
        sample = m.T, position = XYZ(m.Position), eye = XYZ(ValorantSightlines.Eye(m.Position, m.Crouch)),
        velocity = m.Velocity is { } v ? XYZ(v) : null, m.Yaw, m.Pitch, m.Crouch, m.Walk, m.Crouching,
        keys = m.Keys.ToString(),
    };

    internal static double[] XYZ(FVector p) => [p.X, p.Y, p.Z];

    public object PlayerState(string player, float t)
    {
        var history = data.Events.Where(e => Time(e) <= t && Field(e, "player") == player).ToList();
        var life = data.Lives.LastOrDefault(l => l.Player == player && l.Time <= t);
        JsonElement? equipment = null;
        foreach (var e in history)
        {
            if (Field(e, "type") != "weapon" || life is { Alive: false } || Time(e) < life?.Time) continue;
            var action = Field(e, "action");
            if (action is "equipping" or "ready" or "reload_started") equipment = e;
            else if (equipment is { } current && action != "selected" &&
                     e.GetProperty("item").GetUInt32() == current.GetProperty("item").GetUInt32())
                equipment = action == "stowed" ? null : e;
        }
        var abilities = history.Where(e => Field(e, "type") is "ability_charges" or "ability_cooldown" or "signature_progress")
            .GroupBy(e => (Field(e, "ability"), Field(e, "type"))).Select(g => g.Last());
        return new
        {
            player, t, last_life_event = life, pose = At(player, t) is { } pose ? Pose(pose) : null,
            equipment, ability_observations = abilities,
            snapshot = history.Where(e => Field(e, "type") == "ability_snapshot").Cast<JsonElement?>().LastOrDefault(),
            effects = data.Events.Where(e => Field(e, "type") == "utility_effect" && Field(e, "target") == player &&
                Time(e) <= t && e.GetProperty("seconds").ValueKind == JsonValueKind.Number &&
                Time(e) + e.GetProperty("seconds").GetSingle() > t),
        };
    }

    // Round summaries carry the precise life transitions separately from the event rows.
    // A post-death cast alone is not a revive.
    private IEnumerable<JsonElement> Timeline()
    {
        if (!data.Lives.Any(l => l.Alive)) return data.Events;
        var revives = data.Lives.Where(l => l.Alive && !data.Events.Any(e =>
                Field(e, "type") == "revive" && Field(e, "player") == l.Player && Time(e) == l.Time))
            .Select(l => JsonSerializer.SerializeToElement(new { type = "revive", t = l.Time, player = l.Player }));
        return data.Events.Concat(revives).OrderBy(Time);
    }

    public object Catalog() => Timeline().GroupBy(e => Field(e, "type")!).ToDictionary(g => g.Key, g => g.Count());

    public IEnumerable<object> Exchange(string player, string target, float start, float end, ValorantMapGeometry? map, bool compact = false)
    {
        foreach (var e in data.Events)
        {
            var t = Time(e);
            if (t < start || t > end || Field(e, "type") != "shot") continue;
            var shooter = Field(e, "player");
            if (shooter != player && shooter != target) continue;
            var opponent = shooter == player ? target : player;
            // Evaluate the last live pose when a shot and a death share the same replay timestamp.
            var frame = Frame(t, map, beforeDeaths: true);
            var pose = frame.Players.GetValueOrDefault(shooter);
            var sight = frame.Players.ContainsKey(shooter) && frame.Players.ContainsKey(opponent)
                ? frame.Sight(shooter, opponent) : null;
            if (compact)
            {
                yield return new
                {
                    t, shooter, outcome = Field(e, "outcome"), contact = sight?.PotentialContact,
                    victims = e.GetProperty("hits").EnumerateArray()
                        .Where(h => h.GetProperty("is_player_character").GetBoolean()).Select(h => Field(h, "victim")),
                };
                continue;
            }
            yield return new
            {
                t, shooter, opponent, weapon = Field(e, "weapon"), outcome = Field(e, "outcome"),
                hits = e.GetProperty("hits"), ammo = e.GetProperty("ammo_remaining"),
                speed_cm_s = pose.Velocity is { } v ? Math.Sqrt(v.X * v.X + v.Y * v.Y) : (double?)null,
                sight,
            };
        }
    }

    public IEnumerable<object> Events(float start, float end, string? player, string[]? types)
    {
        foreach (var e in Timeline())
        {
            if (Time(e) < start || Time(e) > end) continue;
            var kind = Field(e, "type")!;
            if (types == null ? kind is "round_summary" or "weapon" or "shot" or "sound" or "ability_charges" or
                "ability_snapshot" or "ability_cooldown" or "signature_progress" : !types.Contains(kind)) continue;
            if (player != null && !Mentions(e, player)) continue;
            yield return e;
        }
    }

    private static bool Mentions(JsonElement e, string name) => e.ValueKind switch
    {
        JsonValueKind.String => e.GetString() == name,
        JsonValueKind.Array => e.EnumerateArray().Any(v => Mentions(v, name)),
        JsonValueKind.Object => e.EnumerateObject().Any(p => Mentions(p.Value, name)),
        _ => false,
    };

    public IEnumerable<object> Movement(string player, float start, float end)
    {
        if (!tracks.TryGetValue(player, out var track)) yield break;
        foreach (var m in track)
            if (m.T >= start && m.T <= end && At(player, m.T) != null) yield return Pose(m);
    }

    public Scene Frame(float t, ValorantMapGeometry? map, bool beforeDeaths = false)
    {
        var obstacles = new ValorantVisionObstacles();
        foreach (var e in _effects)
        {
            if (e.TimeSeconds > t) break;
            obstacles.Observe(e);
        }
        Dictionary<string, Sample> poses = [];
        foreach (var player in tracks.Keys)
            if (At(player, t, beforeDeaths) is { } pose) poses[player] = pose;
        return new Scene(t, poses, obstacles.At(t) ?? [], map);
    }
}

internal sealed record Scene(float T, Dictionary<string, Sample> Players,
    List<ValorantSightObstacle> Obstacles, ValorantMapGeometry? Map)
{
    public Sample Require(string player) => Players.TryGetValue(player, out var pose)
        ? pose : throw new ArgumentException("No live, recent pose for that player at this time.");

    public static string? Label(ValorantSightObstacle? obstacle) => obstacle?.Tag switch
    {
        ValorantSmokeDeployed s => s.Info.Ability,
        ValorantWallSegmentAdded w => w.Info.Ability,
        _ => null,
    };

    public object Describe(string? level) => new
    {
        t = T, geometry = Map != null, players = Players.ToDictionary(p => p.Key, p => CoachRound.Pose(p.Value)),
        nearest_callouts = Players.ToDictionary(p => p.Key,
            p => Replay.Valorant.Maps.ValorantCallouts.Nearest(level, p.Value.Position)?.Name),
        obstacles = Obstacles.Select(o => o is ValorantSightSphere s
            ? (object)new { ability = Label(o), center = CoachRound.XYZ(s.Center), s.Radius }
            : o is ValorantSightWall w ? new { ability = Label(o), start = CoachRound.XYZ(w.Start),
                end = CoachRound.XYZ(w.End), w.Bottom, w.Top } : null),
    };

    public static FVector Eye(Sample p) => ValorantSightlines.Eye(p.Position, p.Crouch);
    public static FVector Chest(Sample p) => p.Position with { Z = p.Position.Z + ValorantSightlines.ChestHeight };

    // Trace level rays independently of pitch. The projected player tests use full 3D instead.
    internal sealed record Ray(double Yaw, double DistanceCm, double[] End, string? Blocker);

    public IEnumerable<Ray> Cone(string player, int intervals)
    {
        if (Map == null) throw new ArgumentException("Map geometry unavailable.");
        var pose = Require(player);
        var eye = Eye(pose);
        for (int i = 0; i <= intervals; i++)
        {
            double yaw = pose.Yaw + (i / (double)intervals - 0.5) * ValorantSightlines.HorizontalFieldOfView;
            double angle = yaw * Math.PI / 180;
            FVector Point(double d) => new(eye.X + Math.Cos(angle) * d, eye.Y + Math.Sin(angle) * d, eye.Z);
            var hit = Map.Raycast(eye, Point(30000));
            double distance = hit?.Distance ?? 30000;
            string? blocker = hit == null ? null : "map";
            foreach (var obstacle in Obstacles)
            {
                if (!obstacle.Intersects(eye, Point(distance))) continue;
                double low = 0;
                while (distance - low > 0.5)
                {
                    var mid = (low + distance) / 2;
                    if (obstacle.Intersects(eye, Point(mid))) distance = mid;
                    else low = mid;
                }
                blocker = Label(obstacle) ?? "utility";
            }
            yield return new(yaw, distance, CoachRound.XYZ(Point(distance)), blocker);
        }
    }

    public Projection Project(Sample camera, FVector point)
    {
        var eye = Eye(camera);
        var offset = ValorantSightlines.ViewOffset(eye, camera.Yaw, camera.Pitch, point);
        var check = Map == null ? null : ValorantSightlines.Line(Map, eye, point, Obstacles);
        var scale = Math.Tan(ValorantSightlines.HorizontalFieldOfView * Math.PI / 360);
        double? u = offset.OnScreen ? 0.5 + Math.Tan(offset.Horizontal * Math.PI / 180) / (2 * scale) : null;
        double? v = offset.OnScreen ? 0.5 - Math.Tan(offset.Vertical * Math.PI / 180) * 8 / (9 * scale) : null;
        return new(offset, u, v, check?.Visible, Label(check?.Obstacle) ?? check?.Blocker?.Component.MeshPath);
    }

    public View Sight(string observer, string target)
    {
        var camera = Require(observer);
        var other = Require(target);
        var head = Project(camera, Eye(other));
        var chest = Project(camera, Chest(other));
        return new(T, observer, target, camera.T, other.T, head, chest, Map == null ? null :
            (head.Offset.OnScreen && head.Clear == true) || (chest.Offset.OnScreen && chest.Clear == true));
    }

    internal sealed record Projection(ValorantViewOffset Offset, double? U, double? V, bool? Clear, string? Blocker);
    internal sealed record View(float T, string Observer, string Target, float ObserverSample,
        float TargetSample, Projection Head, Projection Chest, bool? PotentialContact);
}
