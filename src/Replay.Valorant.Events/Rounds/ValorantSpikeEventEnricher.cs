using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Rounds;

/// <summary>Pairs objective RPCs independently of generic interaction effects (doors, orbs and pickups).</summary>
internal sealed class ValorantSpikeEventEnricher(IReplayEventSink inner, NetGuidCache cache) : IReplayEventSink
{
    private sealed record Hold(float Start, ValorantActorRef Actor, FVector? Location, byte? Site, bool FromHalf);
    private readonly ValorantActorDirectory _actors = new(cache);
    private readonly Dictionary<uint, FVector> _positions = [];
    private readonly Dictionary<uint, FVector?> _ground = [];
    private Hold? _plant;
    private Hold? _defuse;
    private float? _halfAt;
    private double? _progress;
    private float? _plantedAt;
    private FVector? _spike;
    private byte? _site;
    private float? _carrierKilledAt;
    private float? _resetAt;
    private float? _spawnAt;
    private ValorantSpikeEvent? _drop;
    private bool _decided;
    private float _last;
    private int _packet;

    public void Emit(ReplayEvent e)
    {
        // A drop can precede the reset or planted actor at the same timestamp. Wait through that
        // timestamp, but flush before a same-tick handoff (notably Gekko to Wingman).
        if (_drop is { } drop && e.TimeSeconds > drop.TimeSeconds) FlushDrop();
        _actors.Observe(e);
        if (e.TimeSeconds >= _last)
        {
            _last = e.TimeSeconds;
            _packet = e.PacketId;
        }

        if (e is ValorantRoundPhaseChanged { EndsRound: true })
        {
            _resetAt = e.TimeSeconds;
            _drop = null;
            _spawnAt = null;
            Close(e.TimeSeconds, e.PacketId, ValorantSpikeAttemptOutcome.RoundEnded);
            _halfAt = _plantedAt = _carrierKilledAt = null;
            _spike = null;
            _site = null;
            _decided = false;
            _ground.Clear();
            _positions.Clear();
        }

        if (e is ValorantSpikePlanted placed)
        {
            _drop = null;
            _plantedAt = placed.TimeSeconds;
            _spike = placed.Location;
            _halfAt = null;
            if (_plant is { } planting)
            {
                _site = planting.Site;
                e = placed with { Planter = planting.Actor, InteractionSeconds = placed.TimeSeconds - planting.Start };
            }
        }

        inner.Emit(e);
        switch (e)
        {
            case ValorantRoundDecided:
                _decided = true;
                break;
            case ValorantPlayerMovement movement:
                _positions[movement.Player.ActorNetGuid] = movement.Position;
                break;
            case ActorSpawned spawn:
                var name = _actors.GetClassName(spawn.ActorNetGuid);
                if (name == "BombEquippable")
                {
                    _spawnAt = spawn.TimeSeconds;
                    inner.Emit(new ValorantSpikeEvent(spawn.TimeSeconds, spawn.PacketId, ValorantSpikeAction.OnGround,
                        null, spawn.Location));
                }
                if (name == "EquippableGroundPickup") _ground[spawn.ActorNetGuid] = spawn.Location;
                if (name == "Pawn_Aggrobot_SeekerNade" && spawn.Location is { } at)
                    _positions[spawn.ActorNetGuid] = at;
                break;
            case ExportGroupReceived { Payload: WingmanDescriptor { ReplicatedMovement.Location: { } position } } wingman:
                _positions[wingman.ActorNetGuid] = position;
                break;
            case ExportGroupReceived { Payload: EquippableGroundPickupDescriptor pickup } x
                when _actors.GetClassName(pickup.MyEquippable.NetGuid) == "BombEquippable" &&
                     _ground.Remove(x.ActorNetGuid, out var location):
                if (x.TimeSeconds != _spawnAt)
                    inner.Emit(new ValorantSpikeEvent(x.TimeSeconds, x.PacketId, ValorantSpikeAction.OnGround, null, location));
                break;
            case ExportGroupReceived { Payload: TimedBombDescriptor { DefuseProgress: { } progress } } when _defuse != null:
                _progress = progress;
                break;
            case RpcReceived rpc:
                ObserveRpc(rpc);
                break;
        }
    }

    public void Complete()
    {
        FlushDrop();
        Close(_last, _packet, _decided
            ? ValorantSpikeAttemptOutcome.RoundEnded : ValorantSpikeAttemptOutcome.ReplayEnded);
    }

    private void FlushDrop()
    {
        if (_drop is not null) inner.Emit(_drop);
        _drop = null;
    }

    private FVector? At(uint id) => _positions.TryGetValue(id, out var position) ? position : null;

    private void ObserveRpc(RpcReceived rpc)
    {
        var t = rpc.TimeSeconds;
        var packet = rpc.PacketId;
        // A site-zero cancel omits the only argument. Also accept a raw empty body on that exact RPC path.
        if (rpc.FunctionExportPath == BombPlantCancelRpcParameters.ExportPath &&
            (rpc.WasDecoded || rpc.PayloadBits == 9))
        {
            Finish(ref _plant, false, t, packet, ValorantSpikeAttemptOutcome.Cancelled);
            return;
        }

        if (!rpc.WasDecoded) return;
        switch (rpc.Payload)
        {
            case BombPickedUpRpcParameters { NewBombHolder.NetGuid: > 0 } picked:
                FlushDrop();
                var holder = picked.NewBombHolder.NetGuid;
                inner.Emit(new ValorantSpikeEvent(t, packet, ValorantSpikeAction.PickedUp, _actors.Describe(holder), At(holder)));
                break;
            case BombCarrierKilledRpcParameters:
                _carrierKilledAt = t;
                break;
            case BombDroppedRpcParameters { OldBombHolder.NetGuid: > 0 } dropped when _plantedAt != t && _resetAt != t:
                // Planting removes the carried item at the same instant the TimedBomb spawns.
                var old = dropped.OldBombHolder.NetGuid;
                _drop = new ValorantSpikeEvent(t, packet, ValorantSpikeAction.Dropped, _actors.Describe(old), At(old),
                    CarrierKilled: _carrierKilledAt == t);
                break;
            case BombPlantStartRpcParameters { Planter: { NetGuid: > 0 } planter } start:
                Finish(ref _plant, false, t, packet, ValorantSpikeAttemptOutcome.Interrupted);
                _plant = new Hold(t, _actors.Describe(planter.NetGuid), At(planter.NetGuid), start.PlantSite ?? 0, false);
                inner.Emit(new ValorantSpikeEvent(t, packet, ValorantSpikeAction.PlantStarted, _plant.Actor, _plant.Location, _plant.Site));
                break;
            case BombPlanterKilledRpcParameters:
                Finish(ref _plant, false, t, packet, ValorantSpikeAttemptOutcome.Killed);
                break;
            case BombPlantedRpcParameters plant:
                _drop = null;
                if (plant.HasDecoded(nameof(plant.PlantLocation))) _spike = plant.PlantLocation;
                _site = plant.PlantSite;
                Finish(ref _plant, false, t, packet, ValorantSpikeAttemptOutcome.Planted);
                break;
            case BombDefuseStartRpcParameters { Defuser: { NetGuid: > 0 } defuser }:
                Finish(ref _defuse, true, t, packet, ValorantSpikeAttemptOutcome.Interrupted);
                _defuse = new Hold(t, _actors.Describe(defuser.NetGuid), _spike, _site, _halfAt.HasValue);
                _progress = _halfAt.HasValue ? 3.5 : 0;
                inner.Emit(new ValorantSpikeEvent(t, packet, ValorantSpikeAction.DefuseStarted, _defuse.Actor,
                    _spike, _site, HalfSaved: _halfAt.HasValue, ProgressSeconds: _progress));
                break;
            case BombDefuseCheckpointReachedRpcParameters { CheckpointNumber: 1 } checkpoint:
                _halfAt = t;
                _progress = checkpoint.Progress ?? _progress;
                inner.Emit(new ValorantSpikeEvent(t, packet, ValorantSpikeAction.HalfSaved, _defuse?.Actor,
                    _spike, _site, HalfSaved: true, ProgressSeconds: _progress));
                break;
            case BombDefuserKilledRpcParameters:
                Finish(ref _defuse, true, t, packet, ValorantSpikeAttemptOutcome.Killed);
                break;
            case BombDefusedRpcParameters:
                Finish(ref _defuse, true, t, packet, ValorantSpikeAttemptOutcome.Defused);
                break;
            case BombExplodedRpcParameters:
                Finish(ref _defuse, true, t, packet, ValorantSpikeAttemptOutcome.Exploded);
                inner.Emit(new ValorantSpikeEvent(t, packet, ValorantSpikeAction.Exploded, null, _spike, _site));
                break;
            default:
                if (rpc.FunctionExportPath == BombObjectiveClassNetCacheDescriptor.ObjectiveRpcPath + "BombDefuseStopRPC")
                    Finish(ref _defuse, true, t, packet, ValorantSpikeAttemptOutcome.Released);
                break;
        }
    }

    private void Close(float t, int packet, ValorantSpikeAttemptOutcome outcome)
    {
        Finish(ref _plant, false, t, packet, outcome);
        Finish(ref _defuse, true, t, packet, outcome);
    }

    private void Finish(ref Hold? current, bool defuse, float t, int packet, ValorantSpikeAttemptOutcome outcome)
    {
        if (current is not { } hold) return;
        current = null;
        var planted = outcome == ValorantSpikeAttemptOutcome.Planted;
        inner.Emit(new ValorantSpikeAttempt(t, packet, defuse, hold.Actor, hold.Start,
            planted ? _spike ?? hold.Location : hold.Location, planted ? _site : hold.Site, outcome, hold.FromHalf,
            defuse && !hold.FromHalf ? _halfAt : null, defuse ? _progress : null));
    }
}
