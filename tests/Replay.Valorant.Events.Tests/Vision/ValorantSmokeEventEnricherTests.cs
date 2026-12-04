using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Models.Unreal;
using Replay.Valorant.Descriptors.Agents.Mage;
using Replay.Valorant.Descriptors.Agents.Pandemic.SmokeScreen;
using Replay.Valorant.Descriptors.Agents.Phoenix;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.Events.Vision;

namespace Replay.Valorant.Events.Tests.Vision;

public sealed class ValorantSmokeEventEnricherTests
{
    private const uint Clove = 20;
    private const uint Ruse = 900;

    [Test]
    public void SmokeActor_IsDeployedWithItsCaster_AndEnds()
    {
        var sink = new CapturingReplayEventSink();
        var enricher = new ValorantSmokeEventEnricher(sink, new NetGuidCache());
        enricher.Emit(Spawn(Clove, "Default__Smonk_PC_C", null));
        enricher.Emit(Spawn(Ruse, "Default__GameObject_Smonk_NewSmoke_C", new FVector(9946.5, -4388.5, 575), time: 52.28f));
        enricher.Emit(new ValorantActorOwnerObserved(52.28f, 1, Ruse, new ActorOwnerReferences(Clove, null, null)));
        Assert.That(sink.Events.OfType<ValorantSmokeDeployed>(), Is.Empty, "held until time moves on");

        enricher.Emit(new ActorClosed(67.27f, 2, Ruse, 1, ChannelCloseReason.Destroyed));

        var deployed = sink.Events.OfType<ValorantSmokeDeployed>().Single();
        var ended = sink.Events.OfType<ValorantSmokeEnded>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(deployed.TimeSeconds, Is.EqualTo(52.28f));
            Assert.That(deployed.Info.Ability, Is.EqualTo("Ruse"));
            Assert.That(deployed.Location, Is.EqualTo(new FVector(9946.5, -4388.5, 575)));
            Assert.That(deployed.Smoke.PlayerCharacterNetGuid, Is.EqualTo(Clove));
            Assert.That(ended.DurationSeconds, Is.EqualTo(14.99f).Within(0.01));
            Assert.That(sink.Events.IndexOf(ended), Is.GreaterThan(sink.Events.IndexOf(deployed)));
        });
    }

    [Test]
    public void OtherActors_AreIgnored()
    {
        var sink = new CapturingReplayEventSink();
        var enricher = new ValorantSmokeEventEnricher(sink, new NetGuidCache());
        enricher.Emit(Spawn(Ruse, "Default__Ability_Smonk_E_MapTargetSmokeV2_C", new FVector(0, 0, 0)));
        enricher.Complete();
        Assert.That(sink.Events.OfType<ValorantSmokeDeployed>(), Is.Empty);
    }

    [Test]
    public void BlazePoints_BecomeWallSegments_WithTheCaster_AndAGapStartsTheNextWall()
    {
        const uint phoenix = 30, manager = 6674;
        var sink = new CapturingReplayEventSink();
        var enricher = new ValorantSmokeEventEnricher(sink, new NetGuidCache());
        enricher.Emit(Spawn(phoenix, "Default__Phoenix_PC_C", null));
        enricher.Emit(new ValorantActorOwnerObserved(1f, 1, manager, new ActorOwnerReferences(phoenix, null, null)));
        // Two points 33.3° along the wall (as in 1bdffde3 R2), then a second wall 20 s later.
        var q = new FQuat(0, 0, 0.28642806620919586, 0.9581017497571229);
        enricher.Emit(AddPoint(134.69f, manager, new FVector(6104.2, 9910.6, 97.2), q));
        enricher.Emit(AddPoint(134.74f, manager, new FVector(6208.7, 9979.2, 100), q));
        enricher.Emit(AddPoint(154.74f, manager, new FVector(0, 0, 100), new FQuat(0, 0, 0, 1)));

        var segments = sink.Events.OfType<ValorantWallSegmentAdded>().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(segments, Has.Count.EqualTo(3));
            Assert.That(segments[0].Info.Ability, Is.EqualTo("Blaze"));
            Assert.That(segments[0].Wall.PlayerCharacterNetGuid, Is.EqualTo(phoenix));
            Assert.That(segments[0].YawDegrees, Is.EqualTo(33.3).Within(0.1));
            Assert.That(segments.Select(s => s.WallNumber), Is.EqualTo(new[] { 1, 1, 2 }));
            var (start, end) = segments[0].Ends;
            Assert.That(Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2)), Is.EqualTo(125).Within(0.01));
        });
    }

    [Test]
    public void ToxicScreen_SegmentsSwitchesAndRemoval_AndHighTideAnchors()
    {
        const uint viper = 31, manager = 16822, harborManager = 6570;
        var sink = new CapturingReplayEventSink();
        var enricher = new ValorantSmokeEventEnricher(sink, new NetGuidCache());
        enricher.Emit(Spawn(viper, "Default__Pandemic_PC_C", null));
        enricher.Emit(Spawn(manager, "Default__GameObject_Pandemic_E_SmokeScreenManager_C", new FVector(0, 0, 0), time: 1467.22f));
        enricher.Emit(new ValorantActorOwnerObserved(1467.22f, 1, manager, new ActorOwnerReferences(viper, null, null)));
        var path = "/Game/Characters/Pandemic/S0/Ability_E/GameObject_Pandemic_E_SmokeScreenManager.GameObject_Pandemic_E_SmokeScreenManager_C";
        enricher.Emit(new RpcReceived(1467.25f, 1, manager, manager, 1, path, "MulticastAddSmokeScreenPoint", path + ":MulticastAddSmokeScreenPoint", 1,
            ExportCategory.Ability, 993, 993, true,
            new MulticastAddSmokeScreenPointParameters { Translation = new FVector(-990.9, -765, 200), Rotation = new FQuat(0, 0, 0.7607, 0.6491) }, 6, []));
        enricher.Emit(Manager(1467.70f, manager, null)); // an update without the flag: no switch
        enricher.Emit(Manager(1469.02f, manager, true));
        enricher.Emit(Manager(1470.43f, manager, null));
        enricher.Emit(Manager(1471.59f, manager, false));
        enricher.Emit(new RpcReceived(737.24f, 1, harborManager, harborManager, 1, HighTideWallManagerDescriptor.ManagerPath, "MulticastAddAnchor",
            HighTideWallManagerDescriptor.ManagerPath + ":MulticastAddAnchor", 1, ExportCategory.Ability, 657, 657, true,
            new HighTideAddAnchorParameters { Translation = new FVector(9976.3, 2223.6, 632.7), Rotation = new FQuat(0, 0, -0.702, 0.7122) }, 3, []));
        enricher.Emit(new ActorClosed(1620.35f, 2, manager, 1, ChannelCloseReason.Destroyed));

        Assert.Multiple(() =>
        {
            var segments = sink.Events.OfType<ValorantWallSegmentAdded>().ToList();
            Assert.That(segments.Select(s => s.Info.Ability), Is.EqualTo(new[] { "Toxic Screen", "High Tide" }));
            Assert.That(segments[0].Wall.PlayerCharacterNetGuid, Is.EqualTo(viper));
            Assert.That(segments[0].YawDegrees, Is.EqualTo(99.1).Within(0.2));
            Assert.That(sink.Events.OfType<ValorantWallToggled>().Select(t => (t.TimeSeconds, t.Up)),
                Is.EqualTo(new[] { (1469.02f, true), (1471.59f, false) }));
            Assert.That(sink.Events.OfType<ValorantWallRemoved>().Single().TimeSeconds, Is.EqualTo(1620.35f));
        });
    }

    private static ExportGroupReceived Manager(float time, uint manager, bool? up) =>
        new(time, 1, manager, manager, 1, true, false, 0, "GameObject_Pandemic_E_SmokeScreenManager_C", ExportGroupKind.Actor,
            ExportCategory.Ability, 0, 0, null, null, null, 47, 47, true, new SmokeScreenManagerDescriptor { WallActivated = up }, 1, []);

    private static RpcReceived AddPoint(float time, uint manager, FVector at, FQuat rotation) =>
        new(time, 1, manager, manager, 1, BlazeWallManagerDescriptor.ManagerPath, "MulticastAddSmokeScreenPoint",
            BlazeWallManagerDescriptor.ManagerPath + ":MulticastAddSmokeScreenPoint", 1, ExportCategory.Ability, 657, 657, true,
            new BlazeAddWallPointParameters { Rotation = rotation, Translation = at, Scale3D = new FVector(1, 1, 1) }, 3, []);

    private static ActorSpawned Spawn(uint actor, string archetype, FVector? location, float time = 1f) =>
        new(time, 1, actor, 0, true, null, 0, archetype, null, 0, location, null, null, null);

    private sealed class CapturingReplayEventSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
