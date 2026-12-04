using System.Text.Json;
using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Combat;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Events.Sight;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.Vision;
using Replay.Valorant.Maps.Geometry;

namespace Replay.Valorant.Events.Tests.Sight;

public sealed class ValorantSightlineEventEnricherTests
{
    private const uint AttackTeam = 1;
    private const uint DefendTeam = 2;
    private string _root = "";

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "valorant-sight-tests", Guid.NewGuid().ToString("N"));
        WriteWallMap(Path.Combine(_root, "Test"));
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_root, recursive: true);

    [Test]
    public void Kill_ReportsWhoSawTheKiller_AndWhenATeammateGotATradeLine()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantSightlineEventEnricher(sink, new ValorantMapGeometryLibrary(_root));
        Player killer = new(10, AttackTeam), killerMate = new(11, AttackTeam);
        Player victim = new(20, DefendTeam), behindWall = new(21, DefendTeam), inTheOpen = new(22, DefendTeam);
        Player lookingAway = new(23, DefendTeam);

        enricher.Emit(new NetGuidExported(0, 1, 5, "/Game/Maps/Test/Test", 0));
        foreach (var p in new[] { killer, killerMate, victim, behindWall, inTheOpen, lookingAway })
        {
            enricher.Emit(new ValorantPlayerTeamAssigned(0, 1, p.State, null, p.Team));
        }

        // Wall at x = 500 from y = -500 to 500. The killer is beyond it. Yaw 0 looks along +X, 90 along +Y.
        enricher.Emit(Move(10f, killer, 1000, 0, yaw: 180));
        enricher.Emit(Move(10f, killerMate, 950, 300, yaw: 270));
        enricher.Emit(Move(10f, victim, 900, 0));
        enricher.Emit(Move(10f, behindWall, 0, 0));
        enricher.Emit(Move(10f, inTheOpen, 0, 2000, yaw: 300)); // killer at bearing 296.6°: on screen
        enricher.Emit(Move(10f, lookingAway, 0, 2000, yaw: 90)); // same spot, looking along +Y: 153° away
        var camera = new ValorantActorRef(99, "Pawn_Gumshoe_E_PossessableCamera", "Cypher", false, inTheOpen.Guid, inTheOpen.State, null);
        enricher.Emit(new ValorantPlayerMovement(10f, 1, camera, new FVector(0, 1000, 0), null, 300, 0, ValorantMovementKeys.None, false, false, 0, 0));
        enricher.Emit(Kill(10.1f, killer, victim));
        enricher.Emit(Move(10.6f, behindWall, 0, 1500)); // steps out: the line passes the wall's end, killer 56° off
        enricher.Emit(Move(11.1f, behindWall, 0, 1500, yaw: 304)); // turns to the killer
        enricher.Emit(Move(13.5f, killer, 1000, 0)); // after the 3 s window

        var sight = sink.Events.OfType<ValorantKillSightlines>().Single();
        var byPlayer = sight.Players.ToDictionary(p => p.Player.ActorNetGuid);
        Assert.Multiple(() =>
        {
            Assert.That(sight.TimeSeconds, Is.EqualTo(10.1f));
            Assert.That(byPlayer.Keys, Is.EquivalentTo(new[] { killerMate.Guid, behindWall.Guid, inTheOpen.Guid, lookingAway.Guid }));
            Assert.That(byPlayer[behindWall.Guid].SeesKiller, Is.False);
            Assert.That(byPlayer[behindWall.Guid].KillerBlocker, Is.EqualTo("SM_Wall"));
            Assert.That(byPlayer[behindWall.Guid].FirstSawKillerAfterSeconds, Is.EqualTo(1f).Within(0.01));
            Assert.That(byPlayer[inTheOpen.Guid].SeesKiller, Is.True);
            Assert.That(byPlayer[inTheOpen.Guid].FirstSawKillerAfterSeconds, Is.Zero);
            Assert.That(byPlayer[lookingAway.Guid].HasLineToKiller, Is.True);
            Assert.That(byPlayer[lookingAway.Guid].SeesKiller, Is.False, "clear line but looking away");
            Assert.That(byPlayer[lookingAway.Guid].KillerOffCentreDegrees, Is.EqualTo(153.4).Within(0.5));
            Assert.That(byPlayer[lookingAway.Guid].FirstSawKillerAfterSeconds, Is.Null);
            Assert.That(byPlayer[killerMate.Guid].SeesVictim, Is.True);
            Assert.That(byPlayer[killerMate.Guid].FirstSawKillerAfterSeconds, Is.Null, "not on the victim's team");
        });
    }

    [Test]
    public void Smoke_BlocksTheLine_AndIsNamed()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantSightlineEventEnricher(sink, new ValorantMapGeometryLibrary(_root));
        Player killer = new(10, AttackTeam), victim = new(20, DefendTeam), watcher = new(21, DefendTeam);
        enricher.Emit(new NetGuidExported(0, 1, 5, "/Game/Maps/Test/Test", 0));
        foreach (var p in new[] { killer, victim, watcher })
        {
            enricher.Emit(new ValorantPlayerTeamAssigned(0, 1, p.State, null, p.Team));
        }

        // No wall between y = 2000 and the killer; a Ruse smoke sits on the line.
        var ruse = ValorantSmokes.FromClass("GameObject_Smonk_NewSmoke_C")!;
        var smoke = new ValorantSmokeDeployed(5f, 1, new ValorantActorRef(900, "GameObject_Smonk_NewSmoke_C", "Clove", false, 30, 130, null),
            ruse, new FVector(500, 1000, 0));
        enricher.Emit(smoke);
        enricher.Emit(Move(10f, killer, 1000, 0, yaw: 180));
        enricher.Emit(Move(10f, victim, 900, 0));
        enricher.Emit(Move(10f, watcher, 0, 2000, yaw: 300));
        enricher.Emit(Kill(10.1f, killer, victim));
        enricher.Emit(new ValorantSmokeEnded(10.5f, 1, smoke.Smoke, ruse, smoke.Location, 5f));
        enricher.Emit(Move(10.6f, watcher, 0, 2000, yaw: 300)); // smoke gone: now sees the killer
        enricher.Complete();

        var sight = sink.Events.OfType<ValorantKillSightlines>().Single().Players.Single(p => p.Player.ActorNetGuid == watcher.Guid);
        Assert.Multiple(() =>
        {
            Assert.That(sight.SeesKiller, Is.False);
            Assert.That(sight.HasLineToKiller, Is.False);
            Assert.That(sight.KillerBlocker, Is.Null);
            Assert.That(sight.KillerSmoke, Is.SameAs(smoke));
            Assert.That(sight.FirstSawKillerAfterSeconds, Is.EqualTo(0.5f).Within(0.01));
        });
    }

    [Test]
    public void BlazeWall_BlocksTheLine_UntilItFalls()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantSightlineEventEnricher(sink, new ValorantMapGeometryLibrary(_root));
        Player killer = new(10, AttackTeam), victim = new(20, DefendTeam), watcher = new(21, DefendTeam);
        enricher.Emit(new NetGuidExported(0, 1, 5, "/Game/Maps/Test/Test", 0));
        foreach (var p in new[] { killer, victim, watcher })
        {
            enricher.Emit(new ValorantPlayerTeamAssigned(0, 1, p.State, null, p.Team));
        }

        // A Blaze segment across the watcher's line to the killer (the line runs from (0, 2000) to (1000, 0)).
        var manager = new ValorantActorRef(700, "GameObject_Phoenix_Q_FlameWallManager_Production_C", "Phoenix", false, 30, 130, null);
        var segment = new ValorantWallSegmentAdded(2f, 1, manager, ValorantWalls.Blaze, 1, new FVector(500, 1000, 0), 45);
        enricher.Emit(segment);
        enricher.Emit(Move(9f, killer, 1000, 0, yaw: 180));
        enricher.Emit(Move(9f, victim, 900, 0));
        enricher.Emit(Move(9f, watcher, 0, 2000, yaw: 300));
        enricher.Emit(Kill(9.1f, killer, victim));
        enricher.Emit(Move(10.5f, watcher, 0, 2000, yaw: 300)); // 8.5 s after the last segment: the wall is down
        enricher.Complete();

        var sight = sink.Events.OfType<ValorantKillSightlines>().Single().Players.Single(p => p.Player.ActorNetGuid == watcher.Guid);
        Assert.Multiple(() =>
        {
            Assert.That(sight.HasLineToKiller, Is.False);
            Assert.That(sight.KillerWall, Is.SameAs(segment));
            Assert.That(sight.KillerSmoke, Is.Null);
            Assert.That((double?)sight.FirstSawKillerAfterSeconds, Is.EqualTo(1.4).Within(0.01));
        });
    }

    [Test]
    public void WithoutGeometry_NothingIsEmitted()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantSightlineEventEnricher(sink, new ValorantMapGeometryLibrary(_root));
        Player killer = new(10, AttackTeam), victim = new(20, DefendTeam);
        enricher.Emit(new NetGuidExported(0, 1, 5, "/Game/Maps/Ascent/Ascent", 0));
        enricher.Emit(Move(10f, killer, 1000, 0));
        enricher.Emit(Move(10f, victim, 900, 0));
        enricher.Emit(Kill(10.1f, killer, victim));
        enricher.Complete();

        Assert.That(sink.Events.OfType<ValorantKillSightlines>(), Is.Empty);
    }

    private sealed record Player(uint Guid, uint Team)
    {
        public uint State => Guid + 100;
        public ValorantActorRef Ref => new(Guid, "Hunter_PC_C", "Sova", true, Guid, State, null);
    }

    private static ValorantPlayerMovement Move(float time, Player player, double x, double y, double yaw = 0) =>
        new(time, 1, player.Ref, new FVector(x, y, 0), null, yaw, 0, ValorantMovementKeys.None, false, false, 0, 0);

    private static ValorantKill Kill(float time, Player killer, Player victim)
    {
        var hit = new ValorantDamageDealt(time, 1, victim.Ref, killer.Ref, 150, 100, EAresRegionalDamage.RegionalDamage_Headshot,
            true, null, null, true);
        return new ValorantKill(time, 1, victim.Ref, killer.Ref, killer.State, [], hit);
    }

    /// <summary>One wall at x = 500: 1000 wide (y ±500), from z = -100 to 300.</summary>
    private static void WriteWallMap(string folder)
    {
        Directory.CreateDirectory(Path.Combine(folder, "meshes"));
        using (var writer = new BinaryWriter(File.Create(Path.Combine(folder, "meshes", "0.bin"))))
        {
            float[] vertices = [0, -100, -100, 0, 100, -100, 0, 100, 100, 0, -100, 100];
            uint[] indices = [0, 1, 2, 0, 2, 3];
            writer.Write(4);
            writer.Write(indices.Length);
            foreach (var v in vertices) writer.Write(v);
            foreach (var i in indices) writer.Write(i);
        }

        File.WriteAllText(Path.Combine(folder, "meshes.json"), """[{"id":0,"path":"/Game/Test/SM_Wall.SM_Wall"}]""");
        File.WriteAllText(Path.Combine(folder, "manifest.json"), """{"sublevels":{"Test_Art":"AlwaysLoaded"}}""");
        File.WriteAllText(Path.Combine(folder, "placements.jsonl"), JsonSerializer.Serialize(new
        {
            sublevel = "Test_Art", actor = "Wall", actorClass = "StaticMeshActor", component = "StaticMeshComponent0",
            componentClass = "StaticMeshComponent", mesh = 0, hiddenInGame = false, visible = true, collisionProfile = "BlockAll",
            transforms = new[] { new double[] { 500, 0, 100, 0, 0, 0, 1, 1, 5, 2 } },
        }) + "\n");
    }

    private sealed class CapturingSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
