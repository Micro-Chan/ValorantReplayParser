using System.Text.Json;
using Replay.Valorant.Maps.Geometry;
using static CliReader.Timeline.CoachRound;

namespace CliReader.Timeline;

/// <summary>Lossy summaries for discovery. Round and absolute timestamps remain usable in raw queries.</summary>
internal static class CoachEvidence
{
    private static readonly string[] DefaultKinds =
    [
        "kill", "spike_planted", "plant_attempt", "defuse_attempt", "round_decided",
        "use", "utility_effect", "reveal", "reveal_end", "revive",
    ];

    internal static IEnumerable<object> Digest(CoachRound round, float start, float end, string? player, string[]? kinds)
    {
        foreach (JsonElement e in round.Events(start, end, null, kinds ?? DefaultKinds))
        {
            string? kind = Field(e, "type");
            if (player != null && kind is not ("kill" or "revive" or "spike_planted" or "plant_attempt" or "defuse_attempt" or "round_decided") &&
                Field(e, "player") != player && Field(e, "target") != player && Field(e, "victim") != player) continue;
            Dictionary<string, object> row = new() { ["t"] = Time(e), ["type"] = kind! };
            foreach (var p in e.EnumerateObject())
                if (p.Name is "player" or "killer" or "victim" or "target" or "ability" or "outcome" or "winner"
                    or "with" or "clock" or "seconds" or "held_s" or "remaining" or "action" or "weapon" or "note"
                    or "moment" or "kind" or "half_saved" or "started_from_half" or "by")
                    row[p.Name] = p.Value;
            foreach (var (key, field, alias) in new[] { ("at", "near", "near"),
                         ("killer_movement", "place", "killer_place"), ("victim_movement", "place", "victim_place") })
                if (e.TryGetProperty(key, out var obj) && obj.ValueKind == JsonValueKind.Object && Field(obj, field) is { } value)
                    row[alias] = value;
            if (kind == "ability_snapshot" && e.TryGetProperty("abilities", out var items))
                row["balances"] = items.EnumerateArray().Select(a => new
                {
                    ability = Field(a, "ability"), left = a.TryGetProperty("remaining", out var n) ? n : (JsonElement?)null,
                }).ToArray();
            yield return row;
        }
    }

    internal sealed record Interval(float First, float Last, int Samples, string Status, double? FirstOffset, string? HeadBlocker);

    internal static IEnumerable<Interval> Intervals(CoachRound round, ValorantMapGeometry? geometry,
        string player, string target, float start, float end, int hz)
    {
        Interval? current = null;
        for (int i = 0; start + i / (float)hz <= end; i++)
        {
            float t = start + i / (float)hz;
            var scene = round.Frame(t, geometry);
            var view = scene.Players.ContainsKey(player) && scene.Players.ContainsKey(target)
                ? scene.Sight(player, target) : null;
            var status = view == null ? "missing_pose"
                : !view.Head.Offset.OnScreen && !view.Chest.Offset.OnScreen ? "off_screen"
                : view.PotentialContact == null ? "unknown_geometry"
                : view.PotentialContact.Value ? "contact" : "blocked";
            var blocker = status == "blocked" ? view?.Head.Blocker : null;
            if (current != null && current.Status == status && current.HeadBlocker == blocker)
            {
                current = current with { Last = t, Samples = current.Samples + 1 };
                continue;
            }
            if (current != null) yield return current;
            current = new(t, t, 1, status,
                view == null ? null : Math.Round(view.Head.Offset.OffCentre, 2), blocker);
        }
        if (current != null) yield return current;
    }
}

/// <summary>Only compact facts are retained. A host can discard image bytes after one submission.</summary>
internal sealed class VisualMemory
{
    private readonly Dictionary<(int Round, float T, string Player, string View), string> _keys = [];
    private readonly Dictionary<string, object> _facts = [];
    private readonly Queue<(int Round, float T, string Player, string View)> _order = [];
    private readonly string _session = Guid.NewGuid().ToString("N")[..10];
    private int _sequence;

    public object Recall(string id) => _facts.TryGetValue(id, out var facts) ? facts :
        throw new ArgumentException("Unknown or expired frame in this session.");

    public object Capture(Scene scene, int round, string player, string view)
    {
        var key = (round, scene.T, player, view);
        if (_keys.TryGetValue(key, out var existing)) return new { facts = Recall(existing) };
        var image = CoachRenderer.Render(scene, player, view);
        var id = $"{_session}-{++_sequence}";
        var facts = new
        {
            frame = id, round, scene.T, player, view,
            markers = image.Markers.Select(m => new { m.Player, m.X, m.Y, m.Point }).ToArray(),
            mutual = image.Markers.Where(m => m.Player != player &&
                scene.Sight(player, m.Player).PotentialContact == true &&
                scene.Sight(m.Player, player).PotentialContact == true).Select(m => m.Player).ToArray(),
            scene_utility = scene.Obstacles.Select(Scene.Label).Where(n => n != null).Distinct().ToArray(),
        };
        if (_keys.Count >= 128)
        {
            var oldest = _order.Dequeue();
            _facts.Remove(_keys[oldest]);
            _keys.Remove(oldest);
        }
        _order.Enqueue(key);
        _keys.Add(key, id);
        _facts.Add(id, facts);
        return new { facts, attachment = new { image.Mime, image.Base64, image.Width, image.Height, image.Legend, image.Reconstruction } };
    }
}
