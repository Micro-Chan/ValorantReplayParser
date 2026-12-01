using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Valorant.Abilities;

namespace Replay.Valorant.Events.Abilities;

/// <summary>
/// Emits <see cref="ValorantUtilityUsed"/> when an actor that marks one use of an ability spawns
/// (<see cref="ValorantAbilityObjectRole.Cast"/>). The owner arrives in the same packet as the spawn, so the event is
/// emitted when that packet is complete: just before the first event of the next packet.
/// </summary>
internal sealed class ValorantUtilityEventEnricher : IReplayEventSink
{
    private readonly IReplayEventSink _inner;
    private readonly ValorantActorDirectory _actors;
    private readonly List<(ActorSpawned Spawned, ValorantAbilityObject Object)> _pending = [];

    public ValorantUtilityEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _actors = new ValorantActorDirectory(netGuidCache);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        // Frame-level events (PacketId -1) can arrive between a packet's events; they do not end the packet.
        if (_pending.Count > 0 && replayEvent.PacketId >= 0 &&
            (replayEvent.PacketId != _pending[0].Spawned.PacketId || replayEvent.TimeSeconds != _pending[0].Spawned.TimeSeconds))
        {
            Flush();
        }

        _actors.Observe(replayEvent);
        _inner.Emit(replayEvent);
        if (replayEvent is ActorSpawned spawned &&
            ValorantAbilities.FindObject(_actors.GetClassName(spawned.ActorNetGuid)) is { Role: ValorantAbilityObjectRole.Cast } utility)
        {
            _pending.Add((spawned, utility));
        }
    }

    /// <summary>Emits uses still waiting for the end of their packet.</summary>
    public void Complete() => Flush();

    private void Flush()
    {
        foreach (var (spawned, utility) in _pending)
        {
            _inner.Emit(new ValorantUtilityUsed(
                spawned.TimeSeconds,
                spawned.PacketId,
                _actors.Describe(spawned.ActorNetGuid),
                utility.Ability,
                utility.Note,
                spawned.Location));
        }

        _pending.Clear();
    }
}
