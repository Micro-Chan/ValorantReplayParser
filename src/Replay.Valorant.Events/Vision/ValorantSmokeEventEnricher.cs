using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Valorant.Vision;

namespace Replay.Valorant.Events.Vision;

/// <summary>
/// Emits <see cref="ValorantSmokeDeployed"/> and <see cref="ValorantSmokeEnded"/> from smoke actors
/// (<see cref="ValorantSmokes"/>). A deploy is held until replay time moves on, so the owner (replicated right after
/// the spawn) is known.
/// </summary>
internal sealed class ValorantSmokeEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache) : IReplayEventSink
{
    private readonly ValorantActorDirectory _actors = new(netGuidCache);
    private readonly List<ActorSpawned> _pending = [];
    private readonly Dictionary<uint, ValorantSmokeDeployed> _active = [];
    private readonly Dictionary<uint, ValorantSmokeInfo> _pendingInfo = [];

    public void Emit(ReplayEvent replayEvent)
    {
        _actors.Observe(replayEvent);
        if (_pending.Count > 0 && replayEvent.TimeSeconds > _pending[0].TimeSeconds)
        {
            Flush();
        }

        switch (replayEvent)
        {
            case ActorSpawned { Location: not null } spawned when
                ValorantSmokes.FromClass(spawned.ArchetypePath ?? spawned.ReplicationClassPath) is { } info:
                _pending.Add(spawned);
                _pendingInfo[spawned.ActorNetGuid] = info;
                break;
            case ActorClosed closed:
                if (_pendingInfo.ContainsKey(closed.ActorNetGuid))
                {
                    Flush();
                }

                if (_active.Remove(closed.ActorNetGuid, out var deployed))
                {
                    inner.Emit(replayEvent);
                    inner.Emit(new ValorantSmokeEnded(closed.TimeSeconds, closed.PacketId, _actors.Describe(closed.ActorNetGuid),
                        deployed.Info, deployed.Location, deployed.TimeSeconds));
                    return;
                }

                break;
        }

        inner.Emit(replayEvent);
    }

    /// <summary>Emits deploys still held (the replay ended).</summary>
    public void Complete() => Flush();

    private void Flush()
    {
        foreach (var spawned in _pending)
        {
            var deployed = new ValorantSmokeDeployed(spawned.TimeSeconds, spawned.PacketId, _actors.Describe(spawned.ActorNetGuid),
                _pendingInfo[spawned.ActorNetGuid], spawned.Location!.Value);
            _pendingInfo.Remove(spawned.ActorNetGuid);
            _active[spawned.ActorNetGuid] = deployed;
            inner.Emit(deployed);
        }

        _pending.Clear();
    }
}
