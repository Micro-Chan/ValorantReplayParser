using System.Text.Json;
using CliReader.Timeline;
using Replay.Models.Events;
using Replay.Valorant.Events.Abilities;

namespace Replay.Valorant.Events.Tests.Export;

public sealed class TimelineJsonWriterTests
{
    [Test]
    public void Replay_IsWrittenAsOneJsonObjectPerLine_WithRoundAndClockOnEveryEvent()
    {
        var events = new List<ReplayEvent>();
        var enricher = new ValorantEventEnricher(new CollectingSink(events));
        ValorantReplayReadResult result;
        using (var stream = File.OpenRead(Fixture("viper_wall.vrf")))
        {
            result = new ValorantReplayReader(eventSink: enricher).Read(stream);
        }

        enricher.Complete();
        using var output = new MemoryStream();
        TimelineJsonWriter.Write(output, result, events, includeAll: false);

        var lines = System.Text.Encoding.UTF8.GetString(output.ToArray()).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonDocument.Parse(line).RootElement).ToList();
        var match = lines[0];
        var charges = lines.Where(line => line.GetProperty("type").GetString() == "ability_charges").ToList();
        var observations = events.OfType<ValorantAbilityChargesChanged>().ToList();
        Assert.That(charges, Has.Count.EqualTo(observations.Count).And.Not.Empty);
        foreach (var (line, observation) in charges.Zip(observations))
        {
            Assert.That(line.GetProperty("actor").GetUInt32(), Is.EqualTo(observation.Utility.ActorNetGuid));
            Assert.That(line.GetProperty("remaining").GetInt32(), Is.EqualTo(observation.Remaining));
            Assert.That(line.TryGetProperty("previous", out var previous) ? previous.GetInt32() : (int?)null,
                Is.EqualTo(observation.Previous));
        }
        var uses = lines.Where(line => line.GetProperty("type").GetString() == "use").ToList();
        Assert.Multiple(() =>
        {
            Assert.That(match.GetProperty("type").GetString(), Is.EqualTo("match"));
            Assert.That(match.GetProperty("diagnostics").GetInt32(), Is.Zero);
            Assert.That(lines.Skip(1).Where(line => line.GetProperty("type").GetString() != "scoreboard"), Has.All.Matches<JsonElement>(line =>
                line.TryGetProperty("t", out _) && line.TryGetProperty("round", out _) && line.TryGetProperty("phase", out _)));
            Assert.That(uses, Has.Count.EqualTo(events.OfType<Replay.Valorant.Events.Abilities.ValorantUtilityUsed>().Count()).And.Not.Empty);
            Assert.That(uses, Has.All.Matches<JsonElement>(use =>
                use.GetProperty("player").GetString()!.Length > 0 && use.GetProperty("ability").GetString()!.Length > 0));
            Assert.That(uses.Where(use => use.GetProperty("phase").GetString() != "buy"), Has.All.Matches<JsonElement>(use =>
                use.TryGetProperty("clock", out _)));
            Assert.That(lines.Count(line => line.GetProperty("type").GetString() == "round_summary"),
                Is.EqualTo(events.OfType<Replay.Valorant.Events.Rounds.ValorantRoundSummary>().Count()));
        });
    }

    internal static string Fixture(string name)
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ValorantReplayParser.sln")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory!.FullName, "tests", "Test.Integration", "Replays", name);
    }

    private sealed class CollectingSink(List<ReplayEvent> events) : IReplayEventSink
    {
        public void Emit(ReplayEvent replayEvent) => events.Add(replayEvent);
    }
}
