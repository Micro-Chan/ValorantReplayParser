using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Events.Effects;

namespace Replay.Valorant.Events.Vision;

/// <summary>
/// A player became visible to other players through an ability (Spycam dart pulse, Haunt, Recon Bolt, ...), from the
/// viewers' <c>VisibleCharacterOverrides</c>. Ordinary line of sight is not in the replay.
/// </summary>
/// <param name="TimeSeconds">Replay time the reveal started.</param>
/// <param name="PacketId">Packet the reveal started in.</param>
/// <param name="Target">The revealed character.</param>
/// <param name="Viewers">The characters it was revealed to, as first sent.</param>
/// <param name="Cause">
/// The reveal effect on the target at that moment (instigator and ability), or null when none was found.
/// </param>
/// <param name="IsTeleport">
/// True for Chamber's Rendezvous teleport: the game shows him to all ten players (teammates too) for 0.1 s as he
/// moves. Not a reveal by the enemy; <paramref name="Cause"/> is the teleport effect.
/// </param>
public sealed record ValorantPlayerRevealed(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Target,
    IReadOnlyList<ValorantActorRef> Viewers,
    ValorantGameplayEffect? Cause,
    bool IsTeleport)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>A reveal from <see cref="ValorantPlayerRevealed"/> ended: no viewer is forced to see the target any more.</summary>
/// <param name="TimeSeconds">Replay time the reveal ended.</param>
/// <param name="PacketId">Packet the reveal ended in.</param>
/// <param name="Target">The revealed character.</param>
/// <param name="Viewers">Every character it was revealed to during the reveal.</param>
/// <param name="StartedAtSeconds">Replay time the reveal started.</param>
/// <param name="Cause">The cause given when the reveal started.</param>
/// <param name="IsTeleport">As in <see cref="ValorantPlayerRevealed"/>.</param>
/// <param name="EndedByClose">True when the reveal ended because the target or a viewer left the replay (death, round end).</param>
public sealed record ValorantPlayerRevealEnded(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Target,
    IReadOnlyList<ValorantActorRef> Viewers,
    float StartedAtSeconds,
    ValorantGameplayEffect? Cause,
    bool IsTeleport,
    bool EndedByClose)
    : ReplayEvent(TimeSeconds, PacketId)
{
    /// <summary>How long the target was revealed.</summary>
    public float DurationSeconds => TimeSeconds - StartedAtSeconds;
}

/// <summary>
/// The game left a "last seen" marker for a player on the enemy minimap
/// (<c>ShooterCharacter:MulticastApplyLastSeenMinimapSnapshot</c>), sent when a reveal of that player ends.
/// </summary>
/// <param name="TimeSeconds">Replay time of the snapshot.</param>
/// <param name="PacketId">Packet the snapshot arrived in.</param>
/// <param name="Player">The player the marker shows.</param>
/// <param name="Location">Where the marker is.</param>
/// <param name="Facing">Facing shown on the marker, a horizontal unit vector.</param>
public sealed record ValorantLastSeenSnapshot(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Player,
    FVector? Location,
    FVector? Facing)
    : ReplayEvent(TimeSeconds, PacketId);
