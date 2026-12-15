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
        var image = JsonSerializer.SerializeToElement(CoachRenderer.Render(scene, "Astra A", "pov"));
        Assert.That(image.GetProperty("markers").GetArrayLength(), Is.Zero);
        Assert.That(image.GetProperty("base64").GetString(), Does.StartWith("iVBORw0KGgo"));
        var map = JsonSerializer.SerializeToElement(CoachRenderer.Render(scene, "Astra A", "overhead"));
        Assert.That(map.GetProperty("markers").GetArrayLength(), Is.EqualTo(2));
    }
}
