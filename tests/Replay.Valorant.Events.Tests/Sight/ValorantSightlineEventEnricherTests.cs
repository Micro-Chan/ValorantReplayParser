using System.Text.Json;
using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Combat;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Events.Sight;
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

        enricher.Emit(new NetGuidExported(0, 1, 5, "/Game/Maps/Test/Test", 0));
        foreach (var p in new[] { killer, killerMate, victim, behindWall, inTheOpen })
        {
            enricher.Emit(new ValorantPlayerTeamAssigned(0, 1, p.State, null, p.Team));
        }

        // Wall at x = 500 from y = -500 to 500. The killer is beyond it.
        enricher.Emit(Move(10f, killer, 1000, 0));
        enricher.Emit(Move(10f, killerMate, 950, 300));
        enricher.Emit(Move(10f, victim, 900, 0));
        enricher.Emit(Move(10f, behindWall, 0, 0));
        enricher.Emit(Move(10f, inTheOpen, 0, 2000));
        enricher.Emit(Kill(10.1f, killer, victim));
        enricher.Emit(Move(11.1f, behindWall, 0, 1500)); // steps out: the line now passes the wall's end
        enricher.Emit(Move(13.5f, killer, 1000, 0)); // after the 3 s window

        var sight = sink.Events.OfType<ValorantKillSightlines>().Single();
        var byPlayer = sight.Players.ToDictionary(p => p.Player.ActorNetGuid);
        Assert.Multiple(() =>
        {
            Assert.That(sight.TimeSeconds, Is.EqualTo(10.1f));
            Assert.That(byPlayer.Keys, Is.EquivalentTo(new[] { killerMate.Guid, behindWall.Guid, inTheOpen.Guid }));
            Assert.That(byPlayer[behindWall.Guid].SeesKiller, Is.False);
            Assert.That(byPlayer[behindWall.Guid].KillerBlocker, Is.EqualTo("SM_Wall"));
            Assert.That(byPlayer[behindWall.Guid].FirstSawKillerAfterSeconds, Is.EqualTo(1f).Within(0.01));
            Assert.That(byPlayer[inTheOpen.Guid].SeesKiller, Is.True);
            Assert.That(byPlayer[inTheOpen.Guid].FirstSawKillerAfterSeconds, Is.Zero);
            Assert.That(byPlayer[killerMate.Guid].SeesVictim, Is.True);
            Assert.That(byPlayer[killerMate.Guid].FirstSawKillerAfterSeconds, Is.Null, "not on the victim's team");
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

    private static ValorantPlayerMovement Move(float time, Player player, double x, double y) =>
        new(time, 1, player.Ref, new FVector(x, y, 0), null, 0, 0, ValorantMovementKeys.None, false, false, 0, 0);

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
