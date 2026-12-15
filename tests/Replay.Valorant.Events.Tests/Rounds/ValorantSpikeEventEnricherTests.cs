using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Models.Unreal;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Tests.Rounds;

public sealed class ValorantSpikeEventEnricherTests
{
    private sealed class Sink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent e) => Events.Add(e);
    }

    private static RpcReceived Rpc(float t, ExportGroupDescriptor? payload = null)
    {
        var path = payload?.Path ?? BombObjectiveClassNetCacheDescriptor.ObjectiveRpcPath + "BombDefuseStopRPC";
        return new RpcReceived(t, (int)t, 1, 2, 1, "", path.Split(':')[1], path, 0, ExportCategory.GameState,
            41, 41, true, payload, 0, []);
    }

    private static RpcReceived Plant(float t) => Rpc(t,
        new BombPlantStartRpcParameters { Planter = new NetObjectReference(20, null), PlantSite = 1 });

    private static RpcReceived Defuse(float t, uint id) => Rpc(t,
        new BombDefuseStartRpcParameters { Defuser = new NetObjectReference(id, null) });

    private static RpcReceived Drop(float t) => Rpc(t,
        new BombDroppedRpcParameters { OldBombHolder = new NetObjectReference(20, null) });

    [Test]
    public void CheckpointSurvivesDeathAndHandoff_CompletionAbsorbsStop()
    {
        var sink = new Sink();
        var tracker = new ValorantSpikeEventEnricher(sink, new NetGuidCache());
        tracker.Emit(Defuse(10, 20));
        tracker.Emit(Rpc(13.47f, new BombDefuseCheckpointReachedRpcParameters { CheckpointNumber = 1, Progress = 3.469 }));
        tracker.Emit(Rpc(15, new BombDefuserKilledRpcParameters()));
        tracker.Emit(Rpc(15));
        tracker.Emit(Defuse(16, 22));
        tracker.Emit(Rpc(19.5f, new BombDefusedRpcParameters { DefusingCharacter = new NetObjectReference(22, null) }));
        tracker.Emit(Rpc(19.5f));
        tracker.Complete();

        var holds = sink.Events.OfType<ValorantSpikeAttempt>().ToArray();
        Assert.That(holds, Has.Length.EqualTo(2));
        Assert.That(holds[0].Outcome, Is.EqualTo(ValorantSpikeAttemptOutcome.Killed));
        Assert.That(holds[0].HalfSavedAtSeconds, Is.EqualTo(13.47f));
        Assert.That(holds[1].StartedFromHalf, Is.True);
        Assert.That(holds[1].HeldSeconds, Is.EqualTo(3.5f));
        Assert.That(holds[1].Actor.ActorNetGuid, Is.EqualTo(22));
        Assert.That(holds[1].Outcome, Is.EqualTo(ValorantSpikeAttemptOutcome.Defused));
    }

    [Test]
    public void ElapsedTimeAloneNeverAwardsHalfOrCompletion()
    {
        var sink = new Sink();
        var tracker = new ValorantSpikeEventEnricher(sink, new NetGuidCache());
        tracker.Emit(Defuse(10, 20));
        tracker.Emit(Rpc(17));
        var released = sink.Events.OfType<ValorantSpikeAttempt>().Single();
        Assert.That(released.Outcome, Is.EqualTo(ValorantSpikeAttemptOutcome.Released));
        Assert.That(released.HalfSaved, Is.False);
    }

    [Test]
    public void EmptyCancelIsRecognizedOnlyForObjectiveRpc_AndKilledPlanterDoesNotCancelTwice()
    {
        var sink = new Sink();
        var tracker = new ValorantSpikeEventEnricher(sink, new NetGuidCache());
        var cancel = Rpc(2, new BombPlantCancelRpcParameters()) with { WasDecoded = false, PayloadBits = 9, Payload = null };
        tracker.Emit(Plant(1));
        tracker.Emit(cancel with { FunctionExportPath = "unrelated" });
        tracker.Emit(cancel with { PayloadBits = 27 });
        Assert.That(sink.Events.OfType<ValorantSpikeAttempt>(), Is.Empty);
        tracker.Emit(cancel);
        tracker.Emit(Plant(3));
        tracker.Emit(Rpc(4, new BombPlanterKilledRpcParameters()));
        tracker.Emit(cancel with { TimeSeconds = 4 });
        Assert.That(sink.Events.OfType<ValorantSpikeAttempt>().Select(h => h.Outcome), Is.EqualTo(new[]
            { ValorantSpikeAttemptOutcome.Cancelled, ValorantSpikeAttemptOutcome.Killed }));
    }

    [Test]
    public void PlantAndResetRemovalDoNotBecomeDrops_RealHandoffPreservesOrder()
    {
        var sink = new Sink();
        var tracker = new ValorantSpikeEventEnricher(sink, new NetGuidCache());
        tracker.Emit(Rpc(1, new BombCarrierKilledRpcParameters()));
        tracker.Emit(Drop(1));
        tracker.Emit(Rpc(1, new BombPickedUpRpcParameters { NewBombHolder = new NetObjectReference(30, null) }));
        tracker.Emit(Plant(2));
        tracker.Emit(Drop(6));
        tracker.Emit(new ValorantSpikePlanted(6, 6, 100, new FVector(1, 2, 3), null, null));
        tracker.Emit(Rpc(6, new BombPlantedRpcParameters { PlantSite = 1 }));
        tracker.Emit(Drop(8));
        tracker.Emit(new ValorantRoundPhaseChanged(8, 8, 1, ValorantRoundPhase.RoundEnded));
        tracker.Emit(Drop(8));
        tracker.Complete();
        var spikes = sink.Events.OfType<ValorantSpikeEvent>().ToArray();
        Assert.That(spikes.Select(e => e.Action), Is.EqualTo(new[]
            { ValorantSpikeAction.Dropped, ValorantSpikeAction.PickedUp, ValorantSpikeAction.PlantStarted }));
        Assert.That(spikes[0].CarrierKilled, Is.True);
        var plant = sink.Events.OfType<ValorantSpikePlanted>().Single();
        Assert.That(plant.Planter?.ActorNetGuid, Is.EqualTo(20));
        Assert.That(plant.InteractionSeconds, Is.EqualTo(4));
        Assert.That(sink.Events.OfType<ValorantSpikeAttempt>().Single().Location, Is.EqualTo(plant.Location));
    }

    [Test]
    public void PartialReplay_DoesNotInventCompletion()
    {
        var sink = new Sink();
        var tracker = new ValorantSpikeEventEnricher(sink, new NetGuidCache());
        tracker.Emit(Plant(10));
        tracker.Emit(Rpc(11));
        tracker.Complete();
        tracker.Complete();
        var attempt = sink.Events.OfType<ValorantSpikeAttempt>().Single();
        Assert.That(attempt.HeldSeconds, Is.EqualTo(1));
        Assert.That(attempt.Outcome, Is.EqualTo(ValorantSpikeAttemptOutcome.ReplayEnded));
    }
}
