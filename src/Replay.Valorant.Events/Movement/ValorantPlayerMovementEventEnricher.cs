using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Valorant.Movement;

namespace Replay.Valorant.Events.Movement;

/// <summary>
/// Turns every move of a <see cref="RemoteCharacterUpdateBatch"/> into a <see cref="ValorantPlayerMovement"/> with the
/// player resolved and the move's fields read as view angles, keys, walk and crouch (docs/REVERSE_ENGINEERING_NOTES.md,
/// "Movement").
/// </summary>
internal sealed class ValorantPlayerMovementEventEnricher : IReplayEventSink
{
    internal const double TickSeconds = 1.0 / 128;
    private const byte CrouchFlag = 0x02;
    private const byte WalkFlag = 0x10;

    /// <summary>Input vectors are half-length while a key is held; below this nothing is held.</summary>
    private const double MinInput = 0.1;

    /// <summary>A move counter this far below the last one is a new counter, not a re-sent move.</summary>
    private const uint CounterResetGap = 1024;

    private readonly IReplayEventSink _inner;
    private readonly ValorantActorDirectory _actors;
    private readonly Dictionary<uint, ValorantActorRef> _players = [];
    private readonly Dictionary<uint, (uint Number, float Time)> _lastMoves = [];

    public ValorantPlayerMovementEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _actors = new ValorantActorDirectory(netGuidCache);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        _actors.Observe(replayEvent);
        _inner.Emit(replayEvent);
        if (replayEvent is not RpcReceived { WasDecoded: true, Payload: RemoteCharacterUpdateBatch batch } rpc)
        {
            return;
        }

        foreach (var update in batch.Updates)
        {
            if (update is not { ShooterCharacterNetGuidValue: { } character, ComponentDataStream: { } stream } ||
                stream.Moves.Count == 0)
            {
                continue;
            }

            var player = Player(character);
            var newest = stream.Moves[^1].Timestamp;
            var known = _lastMoves.TryGetValue(character, out var previous);
            var (last, lastTime) = previous;
            foreach (var move in stream.Moves)
            {
                // Some updates re-send moves that already arrived (bursts of up to 16): keep each move once.
                if (known && move.Timestamp <= last && last - move.Timestamp < CounterResetGap)
                {
                    continue;
                }

                // Back-dating a batch from its arrival time can land up to ~0.1 s before moves that arrived alone
                // earlier (arrival jitter); the counter is in order, so keep times from going backwards.
                var ticksBefore = newest >= move.Timestamp ? newest - move.Timestamp : 0;
                var time = rpc.TimeSeconds - (float)(ticksBefore * TickSeconds);
                if (known && time < lastTime)
                {
                    time = lastTime;
                }

                _inner.Emit(Create(time, rpc.PacketId, player, move));
                last = move.Timestamp;
                lastTime = time;
                known = true;
            }

            _lastMoves[character] = (last, lastTime);
        }
    }

    internal static ValorantPlayerMovement Create(float time, int packetId, ValorantActorRef player, MovementMove move)
    {
        var flags = (byte)move.RotationYawMultiplier;
        return new ValorantPlayerMovement(
            time,
            packetId,
            player,
            move.Position,
            move.Velocity,
            move.Yaw,
            move.Pitch > 180 ? move.Pitch - 360 : move.Pitch,
            Keys(move.RotationInput.X, move.RotationInput.Y, move.Yaw),
            (flags & WalkFlag) != 0,
            (flags & CrouchFlag) != 0,
            (move.OptionalMovementRawByte ?? 0) / 255.0,
            move.Timestamp);
    }

    /// <summary>The input direction is world-space; turned into the view's frame it falls on the eight WASD directions.</summary>
    internal static ValorantMovementKeys Keys(double inputX, double inputY, double viewYaw)
    {
        if (Math.Sqrt(inputX * inputX + inputY * inputY) < MinInput)
        {
            return ValorantMovementKeys.None;
        }

        var relative = Math.Atan2(inputY, inputX) * 180 / Math.PI - viewYaw;
        var octant = ((int)Math.Round(relative / 45) % 8 + 8) % 8; // 0 = forward, 2 = right (yaw grows clockwise)
        return octant switch
        {
            0 => ValorantMovementKeys.Forward,
            1 => ValorantMovementKeys.Forward | ValorantMovementKeys.Right,
            2 => ValorantMovementKeys.Right,
            3 => ValorantMovementKeys.Back | ValorantMovementKeys.Right,
            4 => ValorantMovementKeys.Back,
            5 => ValorantMovementKeys.Back | ValorantMovementKeys.Left,
            6 => ValorantMovementKeys.Left,
            _ => ValorantMovementKeys.Forward | ValorantMovementKeys.Left,
        };
    }

    private ValorantActorRef Player(uint character)
    {
        if (_players.TryGetValue(character, out var known) && known.Subject is not null)
        {
            return known;
        }

        var described = _actors.Describe(character);
        _players[character] = described;
        return described;
    }
}
