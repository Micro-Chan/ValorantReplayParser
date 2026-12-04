using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Descriptors.Agents.Mage;
using Replay.Valorant.Descriptors.Agents.Pandemic.SmokeScreen;
using Replay.Valorant.Descriptors.Agents.Phoenix;
using Replay.Valorant.Vision;

namespace Replay.Valorant.Events.Vision;

/// <summary>
/// Emits <see cref="ValorantSmokeDeployed"/> and <see cref="ValorantSmokeEnded"/> from smoke actors
/// (<see cref="ValorantSmokes"/>). A deploy is held until replay time moves on, so the owner (replicated right after
/// the spawn) is known. Also emits the sight-blocking walls (<see cref="ValorantWalls"/>):
/// <see cref="ValorantWallSegmentAdded"/> for each point a wall manager adds, <see cref="ValorantWallToggled"/> when
/// Viper switches a Toxic Screen, and <see cref="ValorantWallRemoved"/> when a manager with segments closes.
/// </summary>
internal sealed class ValorantSmokeEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache) : IReplayEventSink
{
    private readonly ValorantActorDirectory _actors = new(netGuidCache);
    private readonly List<ActorSpawned> _pending = [];
    private readonly Dictionary<uint, ValorantSmokeDeployed> _active = [];
    private readonly Dictionary<uint, ValorantSmokeInfo> _pendingInfo = [];
    private readonly Dictionary<uint, (int Number, float Last)> _walls = [];
    private readonly Dictionary<uint, bool> _wallUp = [];

    /// <summary>Points of one wall arrive ~25 a second; a longer gap starts the next wall.</summary>
    private const float NewWallGapSeconds = 1.5f;

    public void Emit(ReplayEvent replayEvent)
    {
        _actors.Observe(replayEvent);
        if (_pending.Count > 0 && replayEvent.TimeSeconds > _pending[0].TimeSeconds)
        {
            Flush();
        }

        switch (replayEvent)
        {
            case RpcReceived rpc when WallPoint(rpc.Payload) is ({ } center, var rotation) &&
                                      ValorantWalls.FromClass(rpc.ClassPath) is { } wallInfo:
                inner.Emit(replayEvent);
                var wall = _walls.GetValueOrDefault(rpc.ActorNetGuid);
                wall = (wall.Number == 0 || rpc.TimeSeconds - wall.Last > NewWallGapSeconds ? wall.Number + 1 : wall.Number, rpc.TimeSeconds);
                _walls[rpc.ActorNetGuid] = wall;
                inner.Emit(new ValorantWallSegmentAdded(rpc.TimeSeconds, rpc.PacketId, _actors.Describe(rpc.ActorNetGuid), wallInfo,
                    wall.Number, center, Yaw(rotation)));
                return;
            case ExportGroupReceived { Payload: SmokeScreenManagerDescriptor { WallActivated: { } up } } group
                when _wallUp.GetValueOrDefault(group.ActorNetGuid) != up:
                inner.Emit(replayEvent);
                _wallUp[group.ActorNetGuid] = up;
                inner.Emit(new ValorantWallToggled(group.TimeSeconds, group.PacketId, _actors.Describe(group.ActorNetGuid),
                    ValorantWalls.ToxicScreen, Math.Max(1, _walls.GetValueOrDefault(group.ActorNetGuid).Number), up));
                return;
            case ActorClosed closedWall when _walls.Remove(closedWall.ActorNetGuid):
                _wallUp.Remove(closedWall.ActorNetGuid);
                if (ValorantWalls.FromClass(_actors.GetClassName(closedWall.ActorNetGuid)) is { } removedInfo)
                {
                    var manager = _actors.Describe(closedWall.ActorNetGuid);
                    inner.Emit(replayEvent);
                    inner.Emit(new ValorantWallRemoved(closedWall.TimeSeconds, closedWall.PacketId, manager, removedInfo));
                    return;
                }

                break;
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

    /// <summary>The centre and rotation of a wall point RPC (Blaze, High Tide, Toxic Screen).</summary>
    private static (FVector? Center, FQuat? Rotation) WallPoint(object? payload) => payload switch
    {
        BlazeAddWallPointParameters blaze => (blaze.Translation, blaze.Rotation),
        HighTideAddAnchorParameters tide => (tide.Translation, tide.Rotation),
        MulticastAddSmokeScreenPointParameters viper => (viper.Translation, viper.Rotation),
        _ => (null, null),
    };

    /// <summary>World yaw in degrees of a rotation about Z (0 when none).</summary>
    private static double Yaw(FQuat? rotation)
    {
        if (rotation is not { } q)
        {
            return 0;
        }

        return Math.Atan2(2 * (q.W * q.Z + q.X * q.Y), 1 - 2 * (q.Y * q.Y + q.Z * q.Z)) * 180 / Math.PI;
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
