using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Models.Unreal;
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

    private static ActorSpawned Spawn(uint actor, string archetype, FVector? location, float time = 1f) =>
        new(time, 1, actor, 0, true, null, 0, archetype, null, 0, location, null, null, null);

    private sealed class CapturingReplayEventSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
