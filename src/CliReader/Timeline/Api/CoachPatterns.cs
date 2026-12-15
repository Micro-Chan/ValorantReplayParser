using System.Security.Cryptography;
using System.Text;
using Replay.Models.Events;
using Replay.Valorant.Events.Abilities;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.GameState;
using Replay.Valorant.Maps;

namespace CliReader.Timeline;

internal sealed record ChargeRecord(string Ability, int? Start, int? Death, float[] Uses);
internal sealed record PlayerRound(int Round, string Side, float? Death, bool Traded, bool OpeningDeath,
    bool AfterPlant, ChargeRecord[] Charges);
internal sealed record PlayerProfile(string Key, string Label, string Agent, PlayerRound[] Rounds);
internal sealed record MatchProfile(string? Match, string? Map, PlayerProfile[] Players)
{
    internal const string Entry = "profile-v1";

    internal static string Hash(string id) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id)));

    internal static IEnumerable<object> Compare(IEnumerable<(string FileId, MatchProfile Profile)> archives,
        PlayerProfile anchor, string? ability)
    {
        var games = archives.DistinctBy(x => x.Profile.Match ?? x.FileId)
            .Select(x => (Id: x.FileId[..12], x.Profile.Map,
                Player: x.Profile.Players.SingleOrDefault(p => p.Key == anchor.Key && p.Agent == anchor.Agent)))
            .Where(x => x.Player != null).ToArray();
        var rounds = games.SelectMany(g => g.Player!.Rounds.Select(r => (g.Id, g.Map, Round: r)));
        foreach (var group in rounds.GroupBy(x => x.Round.Side).OrderBy(g => g.Key))
        {
            var deaths = group.Where(x => x.Round.Death.HasValue).ToArray();
            if (ability == null)
                yield return new
                {
                    metric = "rounds", side = group.Key, matches = group.Select(x => x.Id).Distinct().Count(),
                    rounds = group.Count(), deaths = deaths.Length, traded = deaths.Count(x => x.Round.Traded),
                    opening_deaths = deaths.Count(x => x.Round.OpeningDeath),
                    postplant_deaths = deaths.Count(x => x.Round.AfterPlant),
                };
            var records = deaths.SelectMany(x => x.Round.Charges.Select(c => (x.Id, x.Map, x.Round, Charge: c)));
            foreach (var byAbility in records.GroupBy(x => x.Charge.Ability).OrderBy(g => g.Key))
            {
                if (ability != null && !ability.Equals(byAbility.Key, StringComparison.OrdinalIgnoreCase)) continue;
                var eligible = byAbility.Where(x => x.Charge.Start > 0 && x.Charge.Death.HasValue).ToList();
                if (eligible.Count == 0) continue;
                var held = eligible.Where(x => x.Charge.Uses.Length == 0 && x.Charge.Start == x.Charge.Death).ToList();
                var matches = eligible.Select(x => x.Id).Distinct().Count();
                var observed = held.Select(x => x.Id).Distinct().Count();
                yield return new
                {
                    metric = "same_positive_balance_no_use", side = group.Key, ability = byAbility.Key,
                    eligible_deaths = eligible.Count, observed = held.Count, eligible_matches = matches,
                    observed_matches = observed, repeated = observed >= 2,
                    postplant_eligible = eligible.Count(x => x.Round.AfterPlant),
                    postplant_observed = held.Count(x => x.Round.AfterPlant),
                    by_start = eligible.GroupBy(x => x.Charge.Start).OrderBy(g => g.Key).Select(g => new
                    {
                        start = g.Key, eligible = g.Count(), observed = held.Count(x => x.Charge.Start == g.Key),
                        matches = held.Where(x => x.Charge.Start == g.Key).Select(x => x.Id).Distinct().Count(),
                    }),
                    examples = held.DistinctBy(x => x.Id).Take(3).Select(x =>
                        new { match = x.Id, x.Map, x.Round.Round, t = x.Round.Death, x.Charge.Start }),
                };
            }
        }
    }
}

internal sealed partial class TimelineJsonWriter
{
    private MatchProfile Profile(ValorantRoundSummary[] rounds)
    {
        var match = _events.OfType<ExportGroupReceived>().Select(e => (e.Payload as BombGameStateDescriptor)?.MatchID)
            .FirstOrDefault(s => Guid.TryParse(s, out var id) && id != Guid.Empty);
        var snapshots = _events.OfType<ValorantAbilitySnapshot>().ToLookup(x => x.Player.Subject);
        var uses = _events.OfType<ValorantUtilityUsed>().ToLookup(x => x.Utility.Subject);
        List<PlayerProfile> profiles = [];
        foreach (var (subject, player) in _teams.Players)
        {
            if (!Guid.TryParse(subject, out var account) || account == Guid.Empty) continue;
            List<PlayerRound> history = [];
            foreach (var r in rounds)
            {
                var role = r.Players.FirstOrDefault(p => p.Player.Subject == subject)?.Role;
                if (role is not (AresTeamRole.Attacker or AresTeamRole.Defender) || r.LiveSeconds is not float live) continue;
                var death = r.Kills.FirstOrDefault(k => !k.AfterRoundDecided && k.Kill.Victim.Subject == subject);
                var end = death?.Kill.TimeSeconds ?? r.Result?.TimeSeconds ?? r.TimeSeconds;
                var samples = snapshots[subject].Where(s => s.TimeSeconds >= r.BuyPhaseSeconds && s.TimeSeconds <= r.TimeSeconds);
                var start = samples.FirstOrDefault(s => s.Moment == ValorantAbilityMoment.BarrierDrop);
                var last = death == null ? null : samples.FirstOrDefault(s => s.Moment == ValorantAbilityMoment.Death &&
                    Math.Abs(s.TimeSeconds - end) < 0.05f);
                var casts = uses[subject].Where(x => x.TimeSeconds >= live && x.TimeSeconds <= end).ToArray();
                var balances = start?.Abilities.Select(a => new ChargeRecord(a.Ability.Label,
                    a.InferredInitialZero ? null : a.Remaining,
                    last?.Abilities.FirstOrDefault(b => b.Ability.Label == a.Ability.Label && !b.InferredInitialZero)?.Remaining,
                    casts.Where(u => u.Ability.Label == a.Ability.Label).Select(u => u.TimeSeconds).ToArray())).ToArray() ?? [];
                history.Add(new(r.Round, role == AresTeamRole.Attacker ? "attack" : "defense",
                    death?.Kill.TimeSeconds, death?.TradedBy != null, death?.FirstBlood == true,
                    death != null && r.Plant?.TimeSeconds <= end, balances));
            }
            profiles.Add(new(MatchProfile.Hash(account.ToString("D")), Name(player), player.Agent, history.ToArray()));
        }
        return new(match == null ? null : MatchProfile.Hash(Guid.Parse(match).ToString("N")),
            ValorantMapObjects.MapName(_level), profiles.ToArray());
    }
}
