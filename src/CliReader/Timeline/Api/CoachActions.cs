using System.Text.Json;
using static CliReader.Timeline.CoachRound;

namespace CliReader.Timeline;

/// <summary>Chronological facts. A shot is never combined with other shots, even inside one burst.</summary>
internal static class CoachActions
{
    private static readonly string[] Kinds = [
        "kill", "revive", "shot", "use", "utility_effect", "utility_destroyed", "reveal", "spike_pickup",
        "spike_drop", "plant_attempt", "spike_planted", "defuse_attempt", "round_decided", "ult_orb"
    ];
    internal sealed record Hit(string Victim, double? Damage, bool? Killed);
    internal sealed record Response(string LossId, string Teammate, float Delay);
    internal sealed record Fact(string Id, int Round, float T, string Type, string? Actor, string? Target,
        string? Detail, string? Place, string? Before, string? After, Response? Trade, Hit[]? Hits);

    private static string? Side(string? name) =>
        name != null && (name.EndsWith(" A", StringComparison.Ordinal) || name.EndsWith(" B", StringComparison.Ordinal))
        ? name[^1..] : null;

    private static string? Near(JsonElement e, string key) =>
        e.TryGetProperty(key, out var pos) && pos.ValueKind == JsonValueKind.Object ?
        Field(pos, key == "at" ? "near" : "place") : null;

    internal static IEnumerable<Fact> Read(CoachRound round, string[] roster, string focus)
    {
        var alive = roster.ToHashSet(StringComparer.Ordinal);
        bool known = alive.Count == roster.Length && roster.All(p => Side(p) != null) && alive.Contains(focus);
        var team = Side(focus);
        string? Count()
        {
            if (!known) return null;
            int ours = alive.Count(p => Side(p) == team);
            return $"{ours}v{alive.Count - ours}";
        }
        var last = new Dictionary<string, Fact>(StringComparer.Ordinal);
        int seq = 0;
        foreach (JsonElement e in round.Events(round.Info.Start, round.Info.End, null, Kinds))
        {
            var kind = Field(e, "type")!;
            var t = Time(e);
            var actor = kind switch
            {
                "kill" => Field(e, "killer"),
                "utility_destroyed" or "reveal" => Field(e, "by"),
                _ => Field(e, "player")
            };
            var target = Field(e, "victim") ?? Field(e, "target") ?? Field(e, "owner");
            var detail = Field(e, "ability") ?? Field(e, "weapon") ?? Field(e, "with") ?? Field(e, "object");
            if (Field(e, "outcome") is string effect) detail = $"{detail} {effect}".Trim();
            if (kind == "round_decided") detail = $"{Field(e, "winner")} {Field(e, "by")}".Trim();
            Hit[]? hits = null;
            if (kind == "shot")
            {
                if (!e.TryGetProperty("hits", out var matched) || matched.ValueKind != JsonValueKind.Array) continue;
                hits = matched.EnumerateArray().Where(h => h.TryGetProperty("is_player_character", out var p)
                    && p.ValueKind == JsonValueKind.True && Field(h, "victim") != null)
                    .Select(h => new Hit(Field(h, "victim")!,
                        h.TryGetProperty("damage_taken", out var d) && d.ValueKind == JsonValueKind.Number ? d.GetDouble() : null,
                        h.TryGetProperty("killed", out var k) && k.ValueKind is JsonValueKind.False or JsonValueKind.True ? k.GetBoolean() : null))
                    .ToArray();
                if (hits.Length == 0) continue;
                kind = hits.Select(h => h.Victim).Distinct().Skip(1).Any() ? "shared_hit" : "hit";
            }
            var before = Count();
            Response? trade = null;
            if (kind == "kill")
            {
                if (target == null || !alive.Remove(target)) known = false;
                if (known && target != null && last.Remove(target, out var loss) && loss.Target != null &&
                    actor != null && actor != loss.Target && Side(actor) != null && Side(actor) == Side(loss.Target)
                    && Side(target) != null && Side(actor) != Side(target) && t > loss.T && t - loss.T <= 3)
                    trade = new(loss.Id, loss.Target, t - loss.T);
            }
            if (kind == "revive")
            {
                if (actor == null || !roster.Contains(actor) || !alive.Add(actor)) known = false;
                if (actor != null) last.Remove(actor);
            }
            var fact = new Fact($"R{round.Info.Round}E{seq++}", round.Info.Round, t, kind, actor, target, detail,
                Near(e, "at") ?? Near(e, "victim_movement"), before, Count(), trade, hits);
            if (kind == "kill" && actor != null && actor != target && Side(actor) != null && Side(actor) != Side(target))
                last[actor] = fact;
            yield return fact;
        }
    }
}
