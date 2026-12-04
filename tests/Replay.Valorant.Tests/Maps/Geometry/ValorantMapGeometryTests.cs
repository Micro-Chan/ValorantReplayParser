using Replay.Models.Unreal;
using Replay.Valorant.Maps.Geometry;
using static Replay.Valorant.Tests.Maps.Geometry.SyntheticMap;

namespace Replay.Valorant.Tests.Maps.Geometry;

public sealed class ValorantMapGeometryTests
{
    private static readonly Dictionary<string, string> Streaming = new()
    {
        ["Test_Art"] = "AlwaysLoaded",
        ["Test_BVPawn"] = "AlwaysLoaded",
        ["Test_Greybox"] = "Dynamic",
        ["Test_Gameplay"] = "AlwaysLoaded",
    };

    private string _root = "";

    /// <summary>One component's instances.</summary>
    private static Wall[] P(params Wall[] walls) => walls;

    [SetUp]
    public void SetUp() => _root = TempRoot();

    [TearDown]
    public void TearDown() => Directory.Delete(_root, recursive: true);

    [Test]
    public void Raycast_HitsTheFirstWall_AndPassesOverIt()
    {
        // Two instances of one component: walls at x = 500 and x = 800, 1000 wide, from z = -100 to 300.
        var folder = Write(_root, "Test", Streaming, P(new Wall("Test_Art", 500, 0, 100, 5, 2), new Wall("Test_Art", 800, 0, 100, 5, 2)));
        var geometry = ValorantMapGeometry.Load(folder);

        var hit = geometry.Raycast(new FVector(0, 0, 100), new FVector(1000, 0, 100));
        var fromBetween = geometry.Raycast(new FVector(600, 0, 100), new FVector(1000, 0, 100));
        Assert.Multiple(() =>
        {
            Assert.That(geometry.TriangleCount, Is.EqualTo(4));
            Assert.That(hit?.Distance, Is.EqualTo(500).Within(0.01));
            Assert.That(hit?.Component.Sublevel, Is.EqualTo("Test_Art"));
            Assert.That(hit?.Component.MeshPath, Is.EqualTo("/Game/Test/SM_Wall.SM_Wall"));
            Assert.That(fromBetween?.Point.X, Is.EqualTo(800).Within(0.01));
            Assert.That(geometry.Raycast(new FVector(0, 0, 400), new FVector(1000, 0, 400)), Is.Null, "over the walls");
            Assert.That(geometry.Raycast(new FVector(0, 0, 100), new FVector(400, 0, 100)), Is.Null, "stops short");
        });
    }

    [Test]
    public void SightBlockers_SkipVolumesHelpersAndOnDemandSublevels()
    {
        var folder = Write(_root, "Test", Streaming,
            P(new Wall("Test_Greybox", 200, 0, 100, 5, 2)),
            P(new Wall("Test_BVPawn", 300, 0, 100, 5, 2, "BP_BlockingVolume_C")),
            P(new Wall("Test_Gameplay", 400, 0, 100, 5, 2, "SpawnBarrier_C")),
            P(new Wall("Test_Art", 500, 0, 100, 5, 2)));

        var everything = ValorantMapGeometry.Load(folder);
        var sight = ValorantMapGeometry.Load(folder, c => c.BlocksSight);
        var from = new FVector(0, 0, 100);
        var to = new FVector(1000, 0, 100);
        Assert.Multiple(() =>
        {
            Assert.That(everything.Raycast(from, to)?.Distance, Is.EqualTo(200).Within(0.01));
            Assert.That(everything.Raycast(from, to, c => c.BlocksBullets)?.Distance, Is.EqualTo(500).Within(0.01));
            Assert.That(sight.Raycast(from, to)?.Distance, Is.EqualTo(500).Within(0.01));
            Assert.That(sight.TriangleCount, Is.EqualTo(2));
            Assert.That(everything.Components.Select(c => c.InStandardRound), Is.EqualTo(new[] { false, true, true, true }));
            Assert.That(everything.Components.Select(c => c.IsGameplayHelper), Is.EqualTo(new[] { false, true, true, false }));
        });
    }

    [Test]
    public void Sightlines_UseEyeHeight_AndSeeAHeadOverLowCover()
    {
        // Low cover at x = 500: from z = -100 to 50 (a character's position is its capsule centre).
        var folder = Write(_root, "Test", Streaming, P(new Wall("Test_Art", 500, 0, -25, 5, 0.75)));
        var geometry = ValorantMapGeometry.Load(folder, c => c.BlocksSight);
        var observer = new FVector(0, 0, 0);
        var target = new FVector(1000, 0, 0);

        var standing = ValorantSightlines.Check(geometry, observer, 0, target, 0);
        Assert.Multiple(() =>
        {
            Assert.That(ValorantSightlines.Eye(observer, 0).Z, Is.EqualTo(76));
            Assert.That(ValorantSightlines.Eye(observer, 1).Z, Is.EqualTo(58));
            Assert.That(standing.Visible, Is.True, "eye to head passes over the cover");
            Assert.That(geometry.Raycast(ValorantSightlines.Eye(observer, 0), new FVector(1000, 0, ValorantSightlines.ChestHeight)), Is.Not.Null,
                "the chest is behind the cover");
        });

        var tall = ValorantMapGeometry.Load(Write(_root, "Tall", Streaming, P(new Wall("Test_Art", 500, 0, 100, 5, 2))), c => c.BlocksSight);
        var blocked = ValorantSightlines.Check(tall, observer, 0, target, 1);
        Assert.Multiple(() =>
        {
            Assert.That(blocked.Visible, Is.False);
            Assert.That(blocked.Blocker?.Point.X, Is.EqualTo(500).Within(0.01));
        });
    }

    [Test]
    public void Library_LoadsByLevelPath_AndReturnsNullForUnknownMaps()
    {
        Write(_root, "Duality", Streaming, P(new Wall("Test_Art", 500, 0, 100, 5, 2)));
        var library = new ValorantMapGeometryLibrary(_root);
        Assert.Multiple(() =>
        {
            Assert.That(library.Get("/Game/Maps/Duality/Duality")?.TriangleCount, Is.EqualTo(2));
            Assert.That(library.Get("duality"), Is.SameAs(library.Get("/Game/Maps/Duality/Duality")));
            Assert.That(library.Get("/Game/Maps/Ascent/Ascent"), Is.Null);
        });
    }
}
