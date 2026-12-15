using System.Text.Json;
using System.Text.Json.Serialization;
using Replay.Models.Events;
using Replay.Valorant;
using Replay.Valorant.Events;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Maps.Geometry;

namespace CliReader.Timeline;

internal sealed partial class TimelineJsonWriter
{
    private bool _preciseTime;
    private static readonly JsonSerializerOptions CoachJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    private sealed class Sink(List<ReplayEvent> events) : IReplayEventSink
    {
        public void Emit(ReplayEvent e) => events.Add(e);
    }

    internal static int Coach(string path, string? output, string? folder, int? number,
        float? from, float? to, string? focus, int hz, bool investigate = false, int? limit = null)
    {
        try
        {
            var detail = from.HasValue || to.HasValue;
            if (limit is < 1 or > 25 || (!investigate && limit != null) || (investigate && detail))
                throw new ArgumentException("Use --limit 1-25 with --investigate. Omit --from and --to during investigation.");
            if (hz is < 1 or > 128 || number is <= 0 || (number is null && (detail || (focus != null && !investigate))) ||
                !float.IsFinite(from ?? 0) || !float.IsFinite(to ?? 0) || from < 0 || to < 0 || from > to)
                throw new ArgumentException("Use a positive round for windows or player focus, ordered nonnegative seconds and 1-128 Hz.");
            if (output != null && (Path.GetFullPath(path).Equals(Path.GetFullPath(output), StringComparison.OrdinalIgnoreCase) ||
                Path.GetExtension(output).Equals(".vrf", StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Choose a separate output file outside the .vrf replay format.");

            var events = new List<ReplayEvent>();
            var maps = (number != null || investigate) && folder != null ? new ValorantMapGeometryLibrary(folder) : null;
            var sink = new ValorantEventEnricher(new Sink(events), maps);
            using var input = File.OpenRead(path);
            var result = new ValorantReplayReader(eventSink: sink).Read(input);
            sink.Complete();
            using var timeline = new MemoryStream();
            var writer = new TimelineJsonWriter(timeline, result, events, false) { _preciseTime = true };
            var rounds = events.OfType<ValorantRoundSummary>().ToArray();
            var round = rounds.FirstOrDefault(r => r.Round == number);
            if (number != null && round == null) throw new ArgumentException("Round absent from this replay.");
            if (focus != null && !writer._teams.Players.Values.Select(Name).Contains(focus, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException("Unknown player. Use an agent and team from the match index.");
            if (round != null && (from > round.TimeSeconds || to < round.BuyPhaseSeconds))
                throw new ArgumentException("Window does not overlap this round.");

            using var stream = output == null ? Console.OpenStandardOutput() : File.Create(output);
            var index = new TimelineJsonWriter(stream, result, events, false);
            index.WriteMatch();
            var shots = ResolveShots(events);
            if (investigate)
            {
                writer.Investigate(stream, round == null ? rounds : [round], focus, limit ?? 5, hz, maps, shots);
                return 0;
            }
            if (round == null)
            {
                index.WriteScoreboard();
                foreach (var r in rounds)
                {
                    var counts = shots.Where(s => s.Time >= r.BuyPhaseSeconds && s.Time <= r.TimeSeconds)
                        .GroupBy(s => s.Outcome).ToDictionary(g => g.Key, g => g.Count());
                    Row(stream, new { type = "round_index", r.Round, start = r.BuyPhaseSeconds, live = r.LiveSeconds,
                        end = r.TimeSeconds, outcome = r.Result?.Outcome, kills = r.Kills.Count, plant = r.Plant?.TimeSeconds,
                        shots = counts, players = r.Players.Select(p => new { player = writer.Name(p.Player),
                            p.Kills, p.Deaths, p.DamageDealt, p.DamageTaken }) });
                }
                return 0;
            }

            var start = Math.Max(from ?? 0, round.BuyPhaseSeconds);
            var end = Math.Min(to ?? round.TimeSeconds, round.TimeSeconds);
            var geometry = writer._level is { } level ? maps?.Get(level) : null;
            Row(stream, new { type = "query", round = number, start, end, focus, hz, detail,
                geometry_available = geometry != null, contact_model = "potential_geometric", sound_model = "emissions_only" });
            writer.Write();
            timeline.Position = 0;
            using var reader = new StreamReader(timeline);
            var rows = new List<(float Time, object Data)>();
            while (reader.ReadLine() is { } line)
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                if (!root.TryGetProperty("t", out var time)) continue;
                var t = time.GetSingle();
                if (t >= start && t <= end &&
                    root.GetProperty("round").GetInt32() == number)
                    rows.Add((t, root.Clone()));
            }
            writer.Frames(round, start, end, focus, hz, detail, geometry, shots, rows);
            foreach (var row in rows.OrderBy(r => r.Time)) Row(stream, row.Data);
            return 0;
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }

    private static void Row(Stream output, object row)
    {
        JsonSerializer.Serialize(output, row, CoachJson);
        output.WriteByte((byte)'\n');
    }

    internal sealed record ShotRow(float Time, uint State, ValorantShot Shot, string Outcome, ValorantDamageDealt[] Hits);

    internal static List<ShotRow> ResolveShots(IEnumerable<ReplayEvent> events)
    {
        var damage = events.OfType<ValorantDamageDealt>().ToLookup(d =>
            (d.TimeSeconds, d.Attacker?.PlayerStateNetGuid ?? 0, d.Equippable?.NetGuid ?? 0));
        List<ShotRow> rows = [];
        foreach (var group in events.OfType<ValorantShotReceived>()
            .Where(s => s.Shot.FiringPlayerState?.NetGuid > 0 && s.Shot.Equippable?.NetGuid > 0)
            .GroupBy(s => (s.TimeSeconds, State: s.Shot.FiringPlayerState!.Value.NetGuid, s.Shot.Equippable!.NetGuid)))
        {
            var hits = damage[group.Key].ToArray();
            var outcome = hits.Length == 0 ? "no_recorded_damage" : group.Count() > 1 ? "ambiguous"
                : hits.Any(h => h.Victim.IsPlayerCharacter) ? "player_damage" : "object_damage";
            foreach (var s in group)
                rows.Add(new(s.TimeSeconds, group.Key.State, s.Shot, outcome, outcome == "ambiguous" ? [] : hits));
        }
        return rows;
    }
}
