using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Abilities;
using Replay.Valorant.Descriptors.Agents;

namespace Replay.Valorant.Events.Abilities;

/// <summary>
/// Turns the map-tablet component's RPCs (<c>MapTargetingStateComponent</c>) into <see cref="ValorantTabletUsed"/>.
/// The RPCs arrive on the ability actor, which persists across the half: open
/// (<c>MulticastClearClickedLocations</c>), one per marker (<c>MulticastRespondToValidSingleMapClick</c>), confirm
/// (<c>MulticastRespondToValidMapClick</c>, all targets) and close (<c>MulticastStopClickedLocationsFXCs</c>, also sent
/// right after a confirm; only a close with no confirm since the open is reported, as a cancel).
/// </summary>
internal sealed class ValorantTabletEventEnricher : IReplayEventSink
{
    private const string FunctionPrefix = "/Script/ShooterGame.MapTargetingStateComponent:";

    private readonly IReplayEventSink _inner;
    private readonly ValorantActorDirectory _actors;
    private readonly HashSet<uint> _open = [];

    public ValorantTabletEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _actors = new ValorantActorDirectory(netGuidCache);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        _actors.Observe(replayEvent);
        _inner.Emit(replayEvent);
        if (replayEvent is RpcReceived rpc && rpc.FunctionExportPath.StartsWith(FunctionPrefix, StringComparison.Ordinal) &&
            Create(rpc) is { } used)
        {
            _inner.Emit(used);
        }
    }

    private ValorantTabletUsed? Create(RpcReceived rpc)
    {
        var tablet = rpc.ActorNetGuid;
        ValorantTabletAction action;
        IReadOnlyList<FVector> locations = [];
        switch (rpc.FunctionExportPath)
        {
            case MapTargetingPaths.Opened:
                _open.Add(tablet);
                action = ValorantTabletAction.Opened;
                break;
            case MapTargetingPaths.MarkerPlaced when rpc.Payload is MapTargetingMarkerParameters { ClickedLocation: { } marker }:
                action = ValorantTabletAction.MarkerPlaced;
                locations = [marker];
                break;
            case MapTargetingPaths.Confirmed when rpc.Payload is MapTargetingConfirmedParameters confirmed:
                _open.Remove(tablet);
                action = ValorantTabletAction.Confirmed;
                locations = confirmed.WorldLocation?
                    .Select(target => target?.Location)
                    .OfType<FVector>()
                    .ToArray() ?? [];
                break;
            case MapTargetingPaths.Closed when _open.Remove(tablet):
                action = ValorantTabletAction.Cancelled;
                break;
            default:
                return null;
        }

        return new ValorantTabletUsed(
            rpc.TimeSeconds,
            rpc.PacketId,
            _actors.Describe(tablet),
            ValorantAbilities.Find(_actors.GetClassName(tablet)),
            action,
            locations);
    }
}
