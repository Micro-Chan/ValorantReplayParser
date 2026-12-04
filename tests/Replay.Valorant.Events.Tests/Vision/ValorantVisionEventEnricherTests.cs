using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Models.Unreal;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.Vision;

namespace Replay.Valorant.Events.Tests.Vision;

public sealed class ValorantVisionEventEnricherTests
{
    private const uint Target = 1498;
    private const uint ViewerA = 572;
    private const uint ViewerB = 782;

    [Test]
    public void Reveal_CollectsViewersSentAtTheSameTime_AndNamesTheRevealEffect()
    {
        var (enricher, sink) = Create();

        enricher.Emit(Vision(48.2f, 10, ViewerA, Target));
        enricher.Emit(Vision(48.2f, 11, ViewerB, Target)); // same reveal, next packet
        enricher.Emit(Effect(48.2f, 11, "Buff_Gumshoe_RecentlyRevealed")); // cause arrives after the viewers
        enricher.Emit(Vision(49.45f, 20, ViewerA));
        enricher.Emit(Vision(49.45f, 20, ViewerB));

        var revealed = sink.Events.OfType<ValorantPlayerRevealed>().Single();
        var ended = sink.Events.OfType<ValorantPlayerRevealEnded>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(revealed.TimeSeconds, Is.EqualTo(48.2f));
            Assert.That(revealed.Target.ActorNetGuid, Is.EqualTo(Target));
            Assert.That(revealed.Viewers.Select(v => v.ActorNetGuid), Is.EqualTo(new[] { ViewerA, ViewerB }));
            Assert.That(revealed.Cause?.EffectName, Is.EqualTo("Buff_Gumshoe_RecentlyRevealed"));
            Assert.That(revealed.IsTeleport, Is.False);
            Assert.That(ended.DurationSeconds, Is.EqualTo(1.25f).Within(0.001f));
            Assert.That(ended.EndedByClose, Is.False);
            Assert.That(sink.Events.IndexOf(revealed), Is.LessThan(sink.Events.IndexOf(ended)));
        });
    }

    [Test]
    public void TeleportEffectAtTheSameTime_MarksTheRevealAsATeleport()
    {
        var (enricher, sink) = Create();

        enricher.Emit(Effect(100f, 1, ValorantVisionEventEnricher.TeleportEffect));
        enricher.Emit(Vision(100f, 1, ViewerA, Target));
        enricher.Emit(Vision(100.1f, 2, ViewerA));

        var revealed = sink.Events.OfType<ValorantPlayerRevealed>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(revealed.IsTeleport, Is.True);
            Assert.That(revealed.Cause?.EffectName, Is.EqualTo(ValorantVisionEventEnricher.TeleportEffect));
            Assert.That(sink.Events.OfType<ValorantPlayerRevealEnded>().Single().IsTeleport, Is.True);
        });
    }

    [Test]
    public void ClosedTarget_EndsTheReveal_AndNullEntriesAreIgnored()
    {
        var (enricher, sink) = Create();

        enricher.Emit(Vision(5f, 1, ViewerA, 0, Target));
        enricher.Emit(new ActorClosed(6f, 2, Target, 9, ChannelCloseReason.Destroyed));

        var ended = sink.Events.OfType<ValorantPlayerRevealEnded>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.OfType<ValorantPlayerRevealed>().Single().Cause, Is.Null);
            Assert.That(ended.EndedByClose, Is.True);
            Assert.That(ended.Viewers.Select(v => v.ActorNetGuid), Is.EqualTo(new[] { ViewerA }));
        });
    }

    [Test]
    public void LastSeenRpc_BecomesASnapshot()
    {
        var (enricher, sink) = Create();
        var parameters = new MulticastApplyLastSeenMinimapSnapshotParameters
        {
            SnapshotLocation = new FVector(10476, -6358, 800),
            SnapshotFacing = new FVector(-0.75, 0.66, 0),
        };

        enricher.Emit(new RpcReceived(52.98f, 3, Target, Target, 4, "Deadeye_PC_C",
            MulticastApplyLastSeenMinimapSnapshotParameters.FunctionName,
            MulticastApplyLastSeenMinimapSnapshotParameters.ExportPath, 8, ExportCategory.Movement, 441, 441, true,
            parameters, 2, []));

        var snapshot = sink.Events.OfType<ValorantLastSeenSnapshot>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Player.ActorNetGuid, Is.EqualTo(Target));
            Assert.That(snapshot.Location, Is.EqualTo(parameters.SnapshotLocation));
            Assert.That(snapshot.Facing, Is.EqualTo(parameters.SnapshotFacing));
        });
    }

    private static ExportGroupReceived Vision(float time, int packet, uint viewer, params uint[] targets)
    {
        var vision = new ShooterCharacterVisionDescriptor
        {
            VisibleCharacterOverrides = targets
                .Select(target => target == 0
                    ? null!
                    : new VisibleCharacterOverride { Character = new NetObjectReference(target, null) })
                .ToArray(),
        };
        vision.MarkDecoded(nameof(ShooterCharacterVisionDescriptor.VisibleCharacterOverrides));
        return new ExportGroupReceived(time, packet, viewer, viewer + 1, 3, false, false, 0, vision.Path, vision.Kind,
            vision.Categories, 0, 0, ShooterCharacterVisionDescriptor.SubobjectName, null, null, 11, 11, true, vision, 1, []);
    }

    private static ValorantGameplayEffectStarted Effect(float time, int packet, string name)
    {
        var target = new ValorantActorRef(Target, "Deadeye_PC_C", "Chamber", true, Target, null, null);
        var effect = new ValorantGameplayEffect(1, name, ValorantGameplayEffectKind.Other, null, target, null, null, null,
            null, null, null, time, false, null, Replay.Valorant.Abilities.ValorantEffects.Find(name));
        return new ValorantGameplayEffectStarted(time, packet, effect);
    }

    private static (ValorantVisionEventEnricher Enricher, CapturingSink Sink) Create()
    {
        var sink = new CapturingSink();
        return (new ValorantVisionEventEnricher(sink, new NetGuidCache()), sink);
    }

    private sealed class CapturingSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
