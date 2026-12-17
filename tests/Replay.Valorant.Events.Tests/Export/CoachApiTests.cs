using System.Text.Json;
using CliReader.Timeline;
using Replay.Models.Unreal;
using Replay.Valorant.Maps.Geometry;

namespace Replay.Valorant.Events.Tests.Export;

public sealed class CoachApiTests
{
    private string _root = "";

    [SetUp]
    public void Prepare() => _root = Directory.CreateTempSubdirectory("coach-api-").FullName;

    [TearDown]
    public void Cleanup() => Directory.Delete(_root, true);

    private static Sample Pose(float t, double x = 0) =>
        new(t, new FVector(x, 0, 0), null, 0, 0, 0, false, false, 0);

    private static CoachRound Round(JsonElement[] rows, params Life[] lives) =>
        new(new RoundInfo(1, 0, 1, 10, null, null, 0), new RoundData(rows, lives, new([], [], [], [], [])),
            new() { ["Astra A"] = [Pose(1), Pose(2), Pose(2.5f), Pose(3.1f)] });

    [Test]
    public void ActionsSeparateRevivesTradesAndSharedDamage()
    {
        var round = Round(JsonSerializer.Deserialize<JsonElement[]>("""
            [
              {"type":"kill","t":1,"killer":"Sova B","victim":"Clove A"},
              {"type":"revive","t":2,"player":"Clove A"},
              {"type":"kill","t":3,"killer":"Astra A","victim":"Jett B"},
              {"type":"shot","t":4,"player":"Sova B","hits":[
                {"victim":"Astra A","is_player_character":true,"killed":false},
                {"victim":"Clove A","is_player_character":true,"killed":false}]},
              {"type":"kill","t":4.1,"killer":"Sova B","victim":"Astra A"},
              {"type":"kill","t":4.2,"killer":"Sova B","victim":"Clove A"}
            ]
            """)!);
        var rows = CoachActions.Read(round, ["Astra A", "Clove A", "Jett B", "Sova B"], "Astra A").ToArray();
        Assert.That(rows.Select(x => x.After), Is.EqualTo(new[] { "1v2", "2v2", "2v1", "2v1", "1v1", "0v1" }));
        Assert.That(rows[2].Trade, Is.Null);
        Assert.That(rows[3].Type, Is.EqualTo("shared_hit"));
        Assert.That(rows[3].Hits!.All(h => h.Killed == false), Is.True);
    }

    [TestCase(4, true)]
    [TestCase(4.1f, false)]
    public void ActionsKeepEarlierLossWhenSelectingLaterEvents(float time, bool traded)
    {
        var round = Round([
            JsonSerializer.SerializeToElement(new { type = "kill", t = 1, killer = "Sova B", victim = "Clove A" }),
            JsonSerializer.SerializeToElement(new { type = "kill", t = time, killer = "Astra A", victim = "Sova B" })
        ]);
        var row = CoachActions.Read(round, ["Astra A", "Clove A", "Sova B"], "Astra A").Last();
        Assert.That(row.Before, Is.EqualTo("1v1"));
        Assert.That(row.Trade?.LossId, Is.EqualTo(traded ? "R1E0" : null));
    }

    [Test]
    public void CacheReopensAndPagesNativeSamplesWithoutIdentityFields()
    {
        var path = TimelineJsonWriterTests.Fixture("viper_wall.vrf");
        using (var first = new CoachStore(path, _root))
        {
            Assert.That(first.Index.Players, Does.Contain("Astra"));
            Assert.That(first.Load(1).At("Astra", 3), Is.Not.Null);
        }
        var file = Directory.GetFiles(_root).Single();
        var stamp = File.GetLastWriteTimeUtc(file);
        using var store = new CoachStore(path, _root);
        var api = new CoachApi(store, null);
        JsonElement Ask(string s)
        {
            var line = api.Reply(s);
            Assert.That(line, Does.Not.Contain("puuid"));
            return JsonSerializer.Deserialize<JsonElement>(line);
        }
        var tools = Ask("""{"method":"tools"}""").GetProperty("result").GetProperty("methods");
        var project = tools.EnumerateArray().Single(e => e.GetProperty("name").GetString() == "project");
        Assert.That(project.GetProperty("parameters").GetProperty("properties").GetProperty("point")
            .GetProperty("minItems").GetInt32(), Is.EqualTo(3));
        var overview = Ask("""{"method":"overview","id":"a"}""");
        Assert.That(overview.GetProperty("id").GetString(), Is.EqualTo("a"));
        Assert.That(overview.GetProperty("result").GetProperty("map").GetString(), Is.EqualTo("Ascent"));
        Assert.That(Ask("{").TryGetProperty("error", out _), Is.True);
        foreach (var query in new[]
        {
            """{"method":"state","round":1,"player":"Unknown","t":3}""",
            """{"method":"events","round":1,"from":6,"to":5}""",
            """{"method":"overview","limit":101}""",
            """{"method":"scene","round":90,"t":3}""",
            """{"method":"render","round":1,"t":3,"player":"Astra","view":"pov"}""",
            """{"method":"events","path":"somewhere"}""",
        }) Assert.That(Ask(query).TryGetProperty("error", out _), Is.True);
        const string request = """{"method":"movement","round":1,"player":"astra","from":2,"to":3,"limit":1,"cursor":""";
        var page = Ask(request + "0}").GetProperty("result");
        Assert.That(page.GetProperty("next").GetInt32(), Is.EqualTo(1));
        var next = Ask(request + "1}").GetProperty("result");
        Assert.That(next.GetProperty("items")[0].GetProperty("sample").GetSingle(),
            Is.GreaterThan(page.GetProperty("items")[0].GetProperty("sample").GetSingle()));
        Assert.That(File.GetLastWriteTimeUtc(file), Is.EqualTo(stamp));
    }

    [Test]
    public void DeathAndRevivalDoNotReuseAnOldBody()
    {
        var r = Round([], new Life(2, "Astra A", false), new Life(3, "Astra A", true));
        Assert.That(r.At("Astra A", 2, true)?.T, Is.EqualTo(2));
        Assert.That(r.At("Astra A", 2), Is.Null);
        Assert.That(r.At("Astra A", 3), Is.Null);
        Assert.That(r.At("Astra A", 3.2f)?.T, Is.EqualTo(3.1f));
        Assert.That(r.At("Astra A", 5), Is.Null);
    }

    [Test]
    public void StowingPreviousItemAtSameTimeDoesNotClearNewItem()
    {
        var round = Round(JsonSerializer.Deserialize<JsonElement[]>("""
            [
              {"t":1,"player":"Astra A","type":"weapon","action":"ready","item":1},
              {"t":2,"player":"Astra A","type":"weapon","action":"equipping","item":2},
              {"t":2,"player":"Astra A","type":"weapon","action":"stowed","item":1},
              {"t":3,"player":"Astra A","type":"weapon","action":"stowed","item":2}
            ]
            """)!);
        var current = JsonSerializer.SerializeToElement(round.PlayerState("Astra A", 2));
        Assert.That(current.GetProperty("equipment").GetProperty("item").GetInt32(), Is.EqualTo(2));
        Assert.That(JsonSerializer.SerializeToElement(round.PlayerState("Astra A", 3))
            .GetProperty("equipment").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public void PatternsJoinAcrossTeamSwapsButExcludeDuplicatesOtherAccountsAndUnknownBalances()
    {
        PlayerRound RoundWith(int n, int? start, int? death, float[] uses, string side = "attack") =>
            new(n, side, 12, false, false, true, [new("Cage", start, death, uses)]);
        var a = new PlayerProfile("private", "Cypher A", "Cypher",
            [RoundWith(1, 2, 2, []), RoundWith(2, 2, 2, [10]), RoundWith(3, null, 2, []),
             RoundWith(4, 2, null, []), RoundWith(5, 0, 0, []), RoundWith(6, 1, 1, [], "defense")]);
        var b = a with { Label = "Cypher B", Rounds = [RoundWith(1, 1, 1, [])] };
        var first = new MatchProfile("one", "Lotus", [a]);
        var rows = MatchProfile.Compare([
            ("111111111111", first), ("222222222222", first),
            ("333333333333", new("two", "Bind", [b, a with { Key = "someone" }])),
            ("444444444444", new("three", "Haven", [a with { Agent = "Chamber" }]))], a, "Cage");
        var result = JsonSerializer.SerializeToElement(rows);
        Assert.That(result.GetArrayLength(), Is.EqualTo(2));
        Assert.That(result[0].GetProperty("eligible_deaths").GetInt32(), Is.EqualTo(3));
        Assert.That(result[0].GetProperty("observed").GetInt32(), Is.EqualTo(2));
        Assert.That(result[0].GetProperty("by_start")[0].GetProperty("observed").GetInt32(), Is.EqualTo(1));
        Assert.That(result[0].GetProperty("repeated").GetBoolean(), Is.True);
        Assert.That(result[1].GetProperty("repeated").GetBoolean(), Is.False);
        Assert.That(result.ToString(), Does.Not.Contain("private"));
    }

    [Test]
    public void DigestKeepsOtherPlayersRevivalBetweenDeaths()
    {
        var round = Round(JsonSerializer.Deserialize<JsonElement[]>("""
            [{"type":"kill","t":1,"victim":"Clove A"},{"type":"kill","t":3,"victim":"Clove A"}]
            """)!, new Life(1, "Clove A", false), new Life(2, "Clove A", true), new Life(3, "Clove A", false));
        var rows = JsonSerializer.SerializeToElement(CoachEvidence.Digest(round, 1, 3, "Cypher A", null));
        Assert.That(rows.GetArrayLength(), Is.EqualTo(3));
        Assert.That(rows[1].GetProperty("type").GetString(), Is.EqualTo("revive"));
        Assert.That(rows[1].GetProperty("player").GetString(), Is.EqualTo("Clove A"));
        Assert.That(round.Events(2.1f, 3, null, ["revive"]), Is.Empty);
    }

    [Test]
    public void DigestKeepsTeamContextAndDropsUnrelatedUtility()
    {
        var round = Round(JsonSerializer.Deserialize<JsonElement[]>("""
            [
              {"type":"kill","t":1,"killer":"Jett B","victim":"Sage A","fight":{"details":1}},
              {"type":"use","t":2,"player":"Sage B","ability":"Slow"},
              {"type":"utility_effect","t":3,"player":"Sage B","target":"Astra A","outcome":"slowed"}
            ]
            """)!);
        var result = JsonSerializer.SerializeToElement(CoachEvidence.Digest(round, 1, 3, "Astra A", null));
        Assert.That(result.GetArrayLength(), Is.EqualTo(2));
        Assert.That(result.ToString(), Does.Not.Contain("details").And.Contain("slowed"));
    }

    [Test]
    public void IntervalCompressionPreservesGapsAndUnknownGeometry()
    {
        var r = new CoachRound(new(1, 0, 1, 10, null, null, 0),
            new([], [], new([], [], [], [], [])), new()
            {
                ["Astra A"] = [Pose(1), Pose(2), Pose(3)],
                ["Sage B"] = [Pose(1, 1000), Pose(3, 1000)],
            });
        var intervals = CoachEvidence.Intervals(r, null, "Astra A", "Sage B", 1, 3, 4).ToArray();
        Assert.That(intervals.Select(x => x.Status), Is.EqualTo(new[] { "unknown_geometry", "missing_pose", "unknown_geometry" }));
        Assert.That(intervals.Sum(x => x.Samples), Is.EqualTo(9));
    }

    [Test]
    public void ProjectionAndRenderingPreserveUnknownAndOccludedSight()
    {
        var scene = new Scene(1, new() { ["Astra A"] = Pose(1), ["Sage B"] = Pose(1, 1000) }, [], null);
        var sight = scene.Sight("Astra A", "Sage B");
        Assert.That(sight.PotentialContact, Is.Null);
        Assert.That(sight.Head.U, Is.EqualTo(0.5));
        Assert.That(sight.Head.V, Is.EqualTo(0.5));
        File.WriteAllText(Path.Combine(_root, "meshes.json"), "[]");
        File.WriteAllText(Path.Combine(_root, "placements.jsonl"), "");
        scene = scene with { Map = ValorantMapGeometry.Load(_root) };
        Assert.That(scene.Sight("Astra A", "Sage B").PotentialContact, Is.True);
        scene.Obstacles.Add(new ValorantSightSphere(new(500, 0, 60), 100));
        Assert.That(scene.Sight("Astra A", "Sage B").PotentialContact, Is.False);
        var rays = scene.Cone("Astra A", 24).ToArray();
        Assert.That(rays[12].DistanceCm, Is.InRange(400d, 403d));
        Assert.That(rays[0].DistanceCm, Is.EqualTo(30000));
        var memory = new VisualMemory();
        var first = JsonSerializer.SerializeToElement(memory.Capture(scene, 1, "Astra A", "pov"));
        var again = JsonSerializer.SerializeToElement(memory.Capture(scene, 1, "Astra A", "pov"));
        var id = first.GetProperty("facts").GetProperty("frame").GetString()!;
        Assert.That(first.TryGetProperty("attachment", out _), Is.True);
        Assert.That(again.TryGetProperty("attachment", out _), Is.False);
        Assert.That(again.GetProperty("facts").ToString(), Is.EqualTo(JsonSerializer.Serialize(memory.Recall(id))));
        Assert.Throws<ArgumentException>(() => new VisualMemory().Recall(id));
        var image = JsonSerializer.SerializeToElement(CoachRenderer.Render(scene, "Astra A", "pov"));
        Assert.That(image.GetProperty("Markers").GetArrayLength(), Is.Zero);
        Assert.That(image.GetProperty("Base64").GetString(), Does.StartWith("iVBORw0KGgo"));
        var map = JsonSerializer.SerializeToElement(CoachRenderer.Render(scene, "Astra A", "overhead"));
        Assert.That(map.GetProperty("Markers").GetArrayLength(), Is.EqualTo(2));
    }
}
