using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Maps.Geometry;
using Replay.Valorant.Events.Abilities;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Crosshair;
using Replay.Valorant.Events.Economy;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Flashes;
using Replay.Valorant.Events.Maps;
using Replay.Valorant.Events.Footsteps;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.Events.Nearsights;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Events.Sight;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.Events.Walls;

namespace Replay.Valorant.Events;

/// <summary>Derives gameplay events from native parser events and forwards both to the consumer.</summary>
/// <remarks>Create one instance per replay. Call Complete only after a successful read.</remarks>
public sealed class ValorantEventEnricher : IReplayEventSink
{
    private readonly ValorantRoundSummaryEventEnricher _summary;
    private readonly ValorantCombatEventEnricher _combat;
    private readonly NetGuidCache _netGuidCache = new();
    private readonly IReplayEventSink _events;
    private readonly ValorantFlashEventEnricher _flashes;
    private readonly ValorantNearsightEventEnricher _nearsights;
    private readonly ValorantWallEventEnricher _walls;
    private readonly ValorantGameplayEffectEventEnricher _effects;
    private readonly ValorantSpikeEventEnricher _spike;
    private readonly ValorantUtilityEventEnricher _utility;
    private readonly ValorantVisionEventEnricher _vision;
    private readonly ValorantSightlineEventEnricher _sightlines;
    private readonly ValorantSmokeEventEnricher _smokes;
    private readonly ValorantUltPointEventEnricher _ultPoints;
    private bool _completed;

    /// <param name="sink">Receives native and gameplay events.</param>
    /// <param name="maps">
    /// Local map geometry (see docs/REVERSE_ENGINEERING_NOTES.md "Map geometry"); when given, kills get
    /// <see cref="ValorantKillSightlines"/>.
    /// </param>
    public ValorantEventEnricher(IReplayEventSink sink, ValorantMapGeometryLibrary? maps = null)
    {
        ArgumentNullException.ThrowIfNull(sink);
        // Ult points come last: their causes (kills, orbs, plants, round results) are derived upstream.
        // The round summary is last of all: it sums up everything the other enrichers derived.
        _summary = new ValorantRoundSummaryEventEnricher(sink);
        _ultPoints = new ValorantUltPointEventEnricher(_summary);
        _utility = new ValorantUtilityEventEnricher(_ultPoints, _netGuidCache);
        // Vision follows effects so a reveal can name the effect behind it.
        _vision = new ValorantVisionEventEnricher(new ValorantTabletEventEnricher(_utility, _netGuidCache), _netGuidCache);
        // Sightlines follow combat (kills) and movement; they need no effects.
        _sightlines = new ValorantSightlineEventEnricher(_vision, maps);
        // Smokes feed sightlines (a smoke blocks sight).
        _smokes = new ValorantSmokeEventEnricher(_sightlines, _netGuidCache);
        _spike = new ValorantSpikeEventEnricher(_smokes, _netGuidCache);
        _effects = new ValorantGameplayEffectEventEnricher(_spike, _netGuidCache);
        // Combat feeds effects so effects can tell when a target was already dead.
        _combat = new ValorantCombatEventEnricher(_effects, _netGuidCache);
        _walls = new ValorantWallEventEnricher(new ValorantFootstepEventEnricher(new ValorantCrosshairEventEnricher(new ValorantTeamEventEnricher(new ValorantEconomyEventEnricher(_combat, _netGuidCache)), _netGuidCache), _netGuidCache));
        _nearsights = new ValorantNearsightEventEnricher(_walls, _netGuidCache);
        _flashes = new ValorantFlashEventEnricher(_nearsights, _netGuidCache);
        _events = new ValorantMovementEventEnricher(new ValorantPlayerMovementEventEnricher(
            new ValorantPlayerRegionEventEnricher(new ValorantShotEventEnricher(_flashes, _netGuidCache), _netGuidCache),
            _netGuidCache));
    }

    public void Emit(ReplayEvent replayEvent)
    {
        if (_completed)
            throw new InvalidOperationException("This replay's event enrichment is complete.");

        if (replayEvent is NetGuidExported exported)
        {
            _netGuidCache.SetNetGuidPath(exported.NetGuid, exported.Path, new NetworkGuid(exported.OuterNetGuid));
        }

        if (replayEvent is RpcReceived rpc && ValorantRoundPhaseChanged.From(rpc) is { } phase) _events.Emit(phase);
        if (replayEvent is ExportGroupReceived export && ValorantActorOwnerObserved.From(export) is { } owner) _events.Emit(owner);
        _events.Emit(replayEvent);
    }

    /// <summary>Flushes deferred gameplay events after parsing succeeds. Repeated calls have no effect.</summary>
    public void Complete()
    {
        if (_completed) return;
        _completed = true;
        _flashes.Complete();
        _nearsights.Complete();
        _walls.Complete();
        _combat.Complete();
        _effects.Complete();
        _spike.Complete();
        _smokes.Complete();
        _sightlines.Complete();
        _vision.Complete();
        _utility.Complete();
        _ultPoints.Complete();
        _summary.Complete();
    }
}
