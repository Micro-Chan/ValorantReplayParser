using System.Text.Json;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Maps.Geometry;

namespace CliReader.Timeline;

internal sealed partial class TimelineJsonWriter
{
    internal sealed record Moment(int Round, float Time, string Player, string? Other,
        string Kind, int Priority, string Explanation, object Source, float? Began = null);

    // Prefer distinct kinds, then different rounds. Suppress multiple accounts of one exchange.
    internal static List<Moment> Pick(IEnumerable<Moment> candidates, int limit)
    {
        var remaining = candidates.ToList();
        List<Moment> chosen = [];
        while (remaining.Count > 0 && chosen.Count < limit)
        {
            var next = remaining.OrderBy(m => chosen.Count(c => c.Kind == m.Kind))
                .ThenBy(m => chosen.Count(c => c.Round == m.Round))
                .ThenByDescending(m => m.Priority).ThenBy(m => m.Time).First();
            chosen.Add(next);
            remaining.RemoveAll(m => m.Round == next.Round && Math.Abs(m.Time - next.Time) <= 3);
        }
        return chosen;
    }

    private IEnumerable<Moment> Candidates(ValorantRoundSummary r, string? focus,
        ValorantSpikeAttempt[] attempts, ValorantDuel[] duels)
    {
        bool Matches(string name) => focus == null || focus.Equals(name, StringComparison.OrdinalIgnoreCase);
        bool Live(float t) => t >= r.LiveSeconds && t <= r.TimeSeconds &&
            (r.Result == null || t <= r.Result.TimeSeconds + 0.05f);
        foreach (var a in attempts.Where(a => Live(a.TimeSeconds) && Matches(Name(a.Actor))))
        {
            var player = Name(a.Actor);
            // A series of defuse taps is one review, including any handoff to another player.
            if (a.IsDefuse && attempts.Any(prior => prior.IsDefuse && Live(prior.TimeSeconds) &&
                prior.StartedAtSeconds < a.StartedAtSeconds && Matches(Name(prior.Actor)))) continue;
            var action = a.IsDefuse ? "defuse" : "plant";
            var outcome = TimelineRunner.SpikeOutcome(a);
            var checkpoint = a.StartedFromHalf ? " The defuse resumed from the saved checkpoint." : "";
            yield return new(r.Round, a.TimeSeconds, player, null, action,
                a.Outcome is ValorantSpikeAttemptOutcome.Planted or ValorantSpikeAttemptOutcome.Defused ? 2 : 5,
                FormattableString.Invariant($"{player} held the {action} for {a.HeldSeconds:F2}s. The recorded outcome was {outcome}.") + checkpoint,
                new { a.StartedAtSeconds, a.HeldSeconds, a.Outcome, a.StartedFromHalf, a.HalfSavedAtSeconds }, a.StartedAtSeconds);
        }

        foreach (var k in r.Kills.Where(k => !k.AfterRoundDecided && Live(k.Kill.TimeSeconds)))
        {
            if (k.Kill.Killer is not { } actor || TeamOf(actor) is not char team ||
                TeamOf(k.Kill.Victim) is not char enemy || team == enemy) continue;
            var killer = Name(actor);
            var victim = Name(k.Kill.Victim);
            if (!Matches(killer) && !Matches(victim)) continue;
            var player = Matches(victim) ? victim : killer;
            var other = player == victim ? killer : victim;
            var t = k.Kill.TimeSeconds;
            var kind = k.FirstBlood ? "opening" : k.IsTrade ? "trade" : k.TradedBy != null ? "traded_death" : "elimination";
            var explanation = $"{killer} eliminated {victim}.";
            if (k.FirstBlood) explanation += " This was the first elimination of the round.";
            if (k.IsTrade)
            {
                var prior = r.Kills.LastOrDefault(x => x.Kill.Killer?.Subject == k.Kill.Victim.Subject &&
                    x.Kill.TimeSeconds <= t && t - x.Kill.TimeSeconds <= ValorantRoundSummary.TradeWindowSeconds &&
                    TeamOf(x.Kill.Victim) == team);
                if (prior != null)
                    explanation += FormattableString.Invariant($" {victim} had eliminated {Name(prior.Kill.Victim)} {t - prior.Kill.TimeSeconds:F2}s earlier.");
            }
            if (k.TradedBy is { } trade)
                explanation += FormattableString.Invariant($" {killer} was eliminated in return {trade.TimeSeconds - t:F2}s later.");
            yield return new(r.Round, t, player, other, kind, kind == "elimination" ? 1 : 4, explanation,
                new { killer, victim, k.FirstBlood, k.IsTrade, traded_at = k.TradedBy?.TimeSeconds, k.AttackersAlive, k.DefendersAlive });
        }

        foreach (var e in r.UtilityEffects.Where(e => Live(e.TimeSeconds) && e.OnEnemy && e.Caster != null &&
                     e.Ability != null && e.Outcome is "blinded" or "nearsighted" or "deafened"))
        {
            var caster = Name(e.Caster!);
            var target = Name(e.Target);
            if (!Matches(caster) && !Matches(target)) continue;
            var player = Matches(caster) ? caster : target;
            var duration = e.Seconds is float seconds ? FormattableString.Invariant($" for {seconds:F2}s") : "";
            yield return new(r.Round, e.TimeSeconds, player, player == target ? caster : target, "utility", 3,
                $"{caster}'s {e.Ability!.Name} {e.Outcome} {target}{duration}.",
                new { caster, target, ability = e.Ability.Name, e.Outcome, e.Seconds });
        }

        foreach (var d in duels.Where(d => d.Kill == null && Live(d.TimeSeconds)))
        {
            var opener = Name(d.Opener.Player);
            var other = Name(d.Other.Player);
            if (!Matches(opener) && !Matches(other)) continue;
            var player = Matches(opener) ? opener : other;
            yield return new(r.Round, d.TimeSeconds, player, player == opener ? other : opener, "exchange", 1,
                FormattableString.Invariant($"{opener} dealt {d.Opener.Damage:0.#} damage to {other} and received {d.Other.Damage:0.#} in return. This exchange ended without a kill."),
                new { opener, other, dealt = d.Opener.Damage, received = d.Other.Damage, d.StartSeconds }, d.StartSeconds);
        }
    }

    private void Investigate(Stream output, ValorantRoundSummary[] rounds, string? focus, int limit,
        int hz, ValorantMapGeometryLibrary? maps, List<ShotRow> shots)
    {
        var attempts = _events.OfType<ValorantSpikeAttempt>().ToArray();
        var duels = _events.OfType<ValorantDuel>().ToArray();
        var candidates = rounds.SelectMany(r => Candidates(r, focus, attempts, duels)).ToList();
        var chosen = Pick(candidates, limit);
        var geometry = _level == null ? null : maps?.Get(_level);
        Row(output, new { type = "investigation_index", focus, rounds = rounds.Select(r => r.Round),
            candidates = candidates.Count, selected = chosen.Count, hz, geometry_available = geometry != null,
            by_kind = candidates.GroupBy(m => m.Kind).ToDictionary(g => g.Key, g => g.Count()),
            method = "rule_based", scope = "retrospective", contact_model = "potential_geometric" });
        foreach (var m in chosen)
        {
            var round = rounds.Single(r => r.Round == m.Round);
            var start = Math.Max(round.BuyPhaseSeconds, (m.Began ?? m.Time) - 3);
            var end = m.Kind == "defuse" ? round.TimeSeconds : Math.Min(round.TimeSeconds, m.Time + 3);
            var context = Context(round, attempts, start, end, m).OrderBy(c => c.Time).ToArray();
            List<(float Time, object Data)> rows = [];
            Frames(round, start, end, m.Player, hz, false, geometry, shots, rows);
            var evidence = rows.OrderBy(x => x.Time).Select(x => JsonSerializer.SerializeToElement(x.Data, CoachJson))
                .Where(e => Relevant(e, m)).ToArray();
            var explanation = Explain(m, evidence);
            if (m.Kind == "defuse")
                foreach (var action in context.Where(c => c.Time > m.Time && c.Kind is "kill" or "defuse"))
                    explanation += " " + action.Description;
            Row(output, new { type = "investigation", m.Round, t = m.Time, replay = TimelineRunner.Format(m.Time),
                clock = RoundClock(round, m.Time), m.Player, m.Other, m.Kind, explanation, anchor = m.Source,
                window = new { start, end }, context, evidence });
        }
    }

    private sealed record ActionContext(float Time, string Clock, string Kind, string Description);

    private IEnumerable<ActionContext> Context(ValorantRoundSummary r, ValorantSpikeAttempt[] attempts,
        float start, float end, Moment m)
    {
        bool Inside(float t) => t >= start && t <= end && (r.Result == null || t <= r.Result.TimeSeconds + 0.05f);
        foreach (var k in r.Kills.Where(k => !k.AfterRoundDecided && Inside(k.Kill.TimeSeconds)))
        {
            var t = k.Kill.TimeSeconds;
            var victim = Name(k.Kill.Victim);
            var summary = k.Kill.Killer is { } killer && Name(killer) != victim
                ? $"{Name(killer)} eliminated {victim}." : $"{victim} died.";
            yield return new(t, RoundClock(r, t), "kill", summary);
        }
        foreach (var a in attempts.Where(a => Inside(a.TimeSeconds) && a.StartedAtSeconds >= r.BuyPhaseSeconds))
        {
            var action = a.IsDefuse ? "defuse" : "plant";
            var outcome = TimelineRunner.SpikeOutcome(a);
            var clock = RoundClock(r, a.TimeSeconds);
            var description = a.Outcome == ValorantSpikeAttemptOutcome.Defused
                ? $"{Name(a.Actor)} completed the defuse with {clock.Replace("spike ", "")} on the spike clock."
                : FormattableString.Invariant($"{Name(a.Actor)} held the {action} for {a.HeldSeconds:F2}s ({outcome}).");
            yield return new(a.TimeSeconds, clock, action, description);
        }
        foreach (var effect in r.UtilityEffects.Where(e => Inside(e.TimeSeconds) && e.Ability != null &&
                     e.Caster != null && (Name(e.Target) == m.Player || Name(e.Caster) == m.Player)))
            yield return new(effect.TimeSeconds, RoundClock(r, effect.TimeSeconds), "effect",
                $"{Name(effect.Caster!)} used {effect.Ability!.Name}. Recorded effect on {Name(effect.Target)} ({effect.Outcome}).");
    }

    private static string? Field(JsonElement row, string key) =>
        row.TryGetProperty(key, out var value) ? value.GetString() : null;

    private static bool Relevant(JsonElement row, Moment m) => Field(row, "type") switch
    {
        "shot" or "equipment_snapshot" => true,
        "weapon" => Field(row, "action") is not ("ammo_changed" or "selected"),
        "perception_effect" or "reveal_viewers" or "reveal_snapshot" or "reveal_end" =>
            Field(row, "target") == m.Player || Field(row, "target") == m.Other,
        "contact_start" or "contact_end" => m.Other == null || Field(row, "target") == m.Other,
        _ => false,
    };

    internal static string Explain(Moment m, JsonElement[] evidence)
    {
        var explanation = m.Explanation;
        var prior = evidence.Where(e => e.GetProperty("t").GetSingle() <= m.Time).ToList();
        var last = prior.LastOrDefault(e => Field(e, "type") == "contact_start");
        if (last.ValueKind != JsonValueKind.Undefined)
        {
            var target = Field(last, "target");
            var t = last.GetProperty("t").GetSingle();
            // A death closes contact at the anchor itself. Preserve the preceding live interval.
            var ended = prior.Any(e => Field(e, "type") == "contact_end" && Field(e, "target") == target &&
                e.GetProperty("t").GetSingle() >= t &&
                !(Field(e, "reason") == "death" && e.GetProperty("t").GetSingle() == m.Time));
            if (!ended)
            {
                explanation += last.GetProperty("at_boundary").GetBoolean()
                    ? $" {target} was already in {m.Player}'s modeled view at the first sample."
                    : FormattableString.Invariant($" {target} entered {m.Player}'s modeled view {m.Time - t:F2}s before this event.");
                if (last.TryGetProperty("offset", out var offset))
                    explanation += FormattableString.Invariant($" The modeled head position was {offset.GetProperty("off_centre").GetDouble():F2} degrees from the crosshair at that sample.");
            }
        }
        var fired = prior.Where(e => Field(e, "type") == "shot").ToList();
        if (fired.Count > 0 && m.Other != null)
        {
            var hits = fired.Count(e => e.GetProperty("hits").EnumerateArray().Any(h =>
                h.GetProperty("is_player_character").GetBoolean() && Field(h, "victim") == m.Other));
            var count = fired.Count == 1 ? "1 shot" : $"{fired.Count} shots";
            explanation += $" {m.Player} fired {count} from the window start through this event. The replay links {hits} to damage against {m.Other}.";
        }
        return explanation;
    }
}
