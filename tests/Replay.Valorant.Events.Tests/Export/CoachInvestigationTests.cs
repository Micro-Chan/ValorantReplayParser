using System.Text.Json;
using CliReader.Timeline;
using Moment = CliReader.Timeline.TimelineJsonWriter.Moment;

namespace Replay.Valorant.Events.Tests.Export;

public sealed class CoachInvestigationTests
{
    private static Moment Event(int round, float t, string kind, int priority = 1) =>
        new(round, t, "Cypher A", "Fade B", kind, priority, "Observed.", new { });

    [Test]
    public void SelectionDiversifiesAndSuppressesNearbyDuplicates()
    {
        var first = Event(1, 10, "defuse", 5);
        var second = Event(2, 50, "opening");
        var third = Event(3, 100, "defuse");
        var candidates = new[] { third, first, Event(1, 13, "trade"), second, Event(1, 20, "opening", 4) };
        Assert.That(TimelineJsonWriter.Pick(candidates, 3), Is.EqualTo(new[] { first, second, third }));
        Assert.That(TimelineJsonWriter.Pick([], 3), Is.Empty);
    }

    [Test]
    public void ExplanationUsesOnlyPriorObservationsAndDoesNotAssignAllDamageToTheOpponent()
    {
        var evidence = JsonSerializer.Deserialize<JsonElement[]>("""
            [
              {"type":"contact_start","t":8,"target":"Fade B","at_boundary":true},
              {"type":"shot","t":9,"hits":[{"is_player_character":true,"victim":"Jett B"}]},
              {"type":"shot","t":10,"hits":[{"is_player_character":true,"victim":"Fade B"}]},
              {"type":"contact_end","t":10.1,"target":"Fade B"},
              {"type":"shot","t":11,"hits":[]}
            ]
            """)!;
        var explanation = TimelineJsonWriter.Explain(Event(1, 10, "opening"), evidence);
        Assert.That(explanation, Does.Contain("already in").And.Contain("fired 2").And.Contain("links 1"));
        Assert.That(TimelineJsonWriter.Explain(Event(1, 12, "opening"), evidence), Does.Not.Contain("modeled view"));
    }

    [Test]
    public void SameTimeDeathPreservesLastLiveContact()
    {
        var rows = JsonSerializer.Deserialize<JsonElement[]>("""
            [
              {"type":"contact_start","t":9,"target":"Fade B","at_boundary":false,"offset":{"off_centre":1.25}},
              {"type":"contact_end","t":10,"target":"Fade B","reason":"death"}
            ]
            """)!;
        Assert.That(TimelineJsonWriter.Explain(Event(1, 10, "opening"), rows),
            Does.Contain("1.00s").And.Contain("1.25 degrees"));
    }

    [Test]
    public void ReviewCanReturnAnEmptyIndexAndRejectsIncompatibleOptions()
    {
        var path = TimelineJsonWriterTests.Fixture("viper_wall.vrf");
        var file = Path.GetTempFileName();
        try
        {
            Assert.That(TimelineJsonWriter.Coach(path, file, null, 1, null, null, null, 16, true, 1), Is.Zero);
            var rows = File.ReadLines(file).Select(s => JsonSerializer.Deserialize<JsonElement>(s)).ToArray();
            Assert.That(rows[1].GetProperty("type").GetString(), Is.EqualTo("investigation_index"));
            Assert.That(rows[1].GetProperty("selected").GetInt32(), Is.EqualTo(rows.Length - 2));
            Assert.That(rows.Length, Is.LessThanOrEqualTo(3));
            Assert.That(TimelineJsonWriter.Coach(path, file, null, 1, 2, null, null, 16, true), Is.Not.Zero);
            Assert.That(TimelineJsonWriter.Coach(path, file, null, null, null, null, null, 16, true, 0), Is.Not.Zero);
            Assert.That(TimelineJsonWriter.Coach(path, file, null, null, null, null, null, 16, false, 1), Is.Not.Zero);
        }
        finally
        {
            File.Delete(file);
        }
    }
}
