using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Descriptors.Agents.Phoenix;
using Replay.Valorant.Vision;

namespace Replay.Valorant.Events.Vision;

/// <summary>
/// Emits <see cref="ValorantSmokeDeployed"/> and <see cref="ValorantSmokeEnded"/> from smoke actors
/// (<see cref="ValorantSmokes"/>). A deploy is held until replay time moves on, so the owner (replicated right after
/// the spawn) is known. Also emits <see cref="ValorantWallSegmentAdded"/> for each point a wall manager adds
/// (<see cref="ValorantWalls"/>).
/// </summary>
internal sealed class ValorantSmokeEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache) : IReplayEventSink
{
    private readonly ValorantActorDirectory _actors = new(netGuidCache);
    private readonly List<ActorSpawned> _pending = [];
    private readonly Dictionary<uint, ValorantSmokeDeployed> _active = [];
    private readonly Dictionary<uint, ValorantSmokeInfo> _pendingInfo = [];
    private readonly Dictionary<uint, (int Number, float Last)> _walls = [];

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
            case RpcReceived { Payload: BlazeAddWallPointParameters { Translation: { } center } point } rpc when
                ValorantWalls.FromClass(rpc.ClassPath) is { } wallInfo:
                inner.Emit(replayEvent);
                var wall = _walls.GetValueOrDefault(rpc.ActorNetGuid);
                wall = (wall.Number == 0 || rpc.TimeSeconds - wall.Last > NewWallGapSeconds ? wall.Number + 1 : wall.Number, rpc.TimeSeconds);
                _walls[rpc.ActorNetGuid] = wall;
                inner.Emit(new ValorantWallSegmentAdded(rpc.TimeSeconds, rpc.PacketId, _actors.Describe(rpc.ActorNetGuid), wallInfo,
                    wall.Number, center, Yaw(point.Rotation)));
                return;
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
