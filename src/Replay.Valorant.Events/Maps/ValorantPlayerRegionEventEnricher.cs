using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Valorant.Maps;

namespace Replay.Valorant.Events.Maps;

/// <summary>
/// Emits <see cref="ValorantPlayerRegionChanged"/> from each character's <c>CalloutRegionTracker</c> subobject. The
/// region is a level actor in <c>/Game/Maps/&lt;map&gt;/&lt;map&gt;_CalloutVolumes</c>, which also names the map.
/// </summary>
internal sealed class ValorantPlayerRegionEventEnricher : IReplayEventSink
{
    private readonly IReplayEventSink _inner;
    private readonly NetGuidCache _netGuidCache;
    private readonly ValorantActorDirectory _actors;
    private readonly Dictionary<uint, string?> _current = [];

    public ValorantPlayerRegionEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _netGuidCache = netGuidCache;
        _actors = new ValorantActorDirectory(netGuidCache);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        _actors.Observe(replayEvent);
        _inner.Emit(replayEvent);
        if (replayEvent is not ExportGroupReceived { Payload: CalloutRegionTrackingDescriptor tracker } export ||
            !tracker.HasDecoded(nameof(CalloutRegionTrackingDescriptor.CurrentRegion)))
        {
            return;
        }

        var region = tracker.CurrentRegion is { NetGuid: > 0 } reference &&
                     _netGuidCache.TryGetPath(reference.NetGuid, out var name)
            ? name
            : null;
        if (_current.TryGetValue(export.ActorNetGuid, out var previous) && previous == region)
        {
            return;
        }

        _current[export.ActorNetGuid] = region;
        var callout = region is null ? null : ValorantCallouts.RegionName(MapOf(tracker.CurrentRegion!.Value.NetGuid), region);
        _inner.Emit(new ValorantPlayerRegionChanged(
            export.TimeSeconds, export.PacketId, _actors.Describe(export.ActorNetGuid), region, callout));
    }

    /// <summary>The level path above a region actor: <c>/Game/Maps/Juliett/Juliett_CalloutVolumes</c>.</summary>
    private string? MapOf(uint region)
    {
        var current = region;
        for (var depth = 0; depth < 8 && _netGuidCache.TryGetOuterNetGuid(current, out var outer) && outer.Value > 0; depth++)
        {
            current = outer.Value;
            if (_netGuidCache.TryGetPath(current, out var path) && path.StartsWith("/Game/Maps/", StringComparison.Ordinal))
            {
                return path;
            }
        }

        return null;
    }
}
