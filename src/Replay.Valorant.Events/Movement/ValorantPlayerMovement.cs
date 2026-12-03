using Replay.Models.Events;
using Replay.Models.Unreal;

namespace Replay.Valorant.Events.Movement;

/// <summary>Movement keys held on one tick, read from the move's input direction relative to the view.</summary>
[Flags]
public enum ValorantMovementKeys
{
    /// <summary>No movement key.</summary>
    None = 0,

    /// <summary>W.</summary>
    Forward = 1,

    /// <summary>S.</summary>
    Back = 2,

    /// <summary>A.</summary>
    Left = 4,

    /// <summary>D.</summary>
    Right = 8,
}

/// <summary>
/// One server tick (128 Hz) of a player's character: where it is, where the player is looking and which movement keys
/// are held. Every move of every remote-character update becomes one of these, so this is the full mouse and keyboard
/// trace the replay holds. Checked against shots: the view yaw matches the shot's yaw (median 0.02°, 88% within 1°);
/// the shot's pitch sits above the view pitch by the recoil (0.4° on the first shot of a burst, ~6.7° by the tenth).
/// </summary>
/// <param name="TimeSeconds">
/// Replay time of the tick. Moves batched in one update are placed by their move number, one tick (1/128 s) apart, the
/// newest at the update's time, and never earlier than the character's previous move (arrival jitter, ≤0.1 s). Moves an
/// update re-sends are emitted once.
/// </param>
/// <param name="PacketId">Packet the update arrived in.</param>
/// <param name="Player">The character, resolved to its player.</param>
/// <param name="Position">Character location (capsule centre; drops while crouching).</param>
/// <param name="Velocity">Velocity in units per second (100 units = 1 m); vertical speed is non-zero in the air.</param>
/// <param name="ViewYaw">Where the player looks, degrees 0–360 (world yaw, 0 = +X, clockwise from above).</param>
/// <param name="ViewPitch">Where the player looks, degrees −90 (down) to +90 (up). Recoil is not included.</param>
/// <param name="Keys">Movement keys held (W/A/S/D), from the input direction relative to <paramref name="ViewYaw"/>.</param>
/// <param name="IsWalking">Walk key held (top speed 405 instead of 675).</param>
/// <param name="IsCrouching">Crouch key held.</param>
/// <param name="CrouchAmount">How far into the crouch the character is, 0 (standing) to 1 (fully crouched).</param>
/// <param name="MoveNumber">The game's move counter for this character (+1 per move).</param>
public sealed record ValorantPlayerMovement(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Player,
    FVector Position,
    FVector? Velocity,
    double ViewYaw,
    double ViewPitch,
    ValorantMovementKeys Keys,
    bool IsWalking,
    bool IsCrouching,
    double CrouchAmount,
    uint MoveNumber)
    : ReplayEvent(TimeSeconds, PacketId);
