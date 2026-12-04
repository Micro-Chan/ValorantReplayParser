using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Abilities;

namespace Replay.Valorant.Events.Abilities;

/// <summary>What a player did on a map tablet.</summary>
public enum ValorantTabletAction
{
    /// <summary>Tablet opened.</summary>
    Opened,

    /// <summary>A marker placed on the map (<see cref="ValorantTabletUsed.Locations"/> holds it).</summary>
    MarkerPlaced,

    /// <summary>Targets confirmed: the ability goes off at every location in <see cref="ValorantTabletUsed.Locations"/>.</summary>
    Confirmed,

    /// <summary>Tablet closed without confirming.</summary>
    Cancelled,
}

/// <summary>
/// A player used a map tablet: Clove Ruse, Brimstone Sky Smoke and Orbital Strike, Omen From the Shadows, Tejo Guided
/// Salvo and Armageddon, Miks Waveform. Shows where they aimed, how many markers, how long they spent on the map and
/// when they backed out without casting.
/// </summary>
/// <param name="TimeSeconds">Replay time.</param>
/// <param name="PacketId">Packet the tablet RPC arrived in.</param>
/// <param name="Player">The tablet's ability actor, resolved to its player.</param>
/// <param name="Ability">The ability the tablet belongs to, when known.</param>
/// <param name="Action">What happened.</param>
/// <param name="Locations">
/// World locations: the new marker for <see cref="ValorantTabletAction.MarkerPlaced"/>, every target for
/// <see cref="ValorantTabletAction.Confirmed"/>, empty otherwise. Z is the map height under the marker.
/// </param>
public sealed record ValorantTabletUsed(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Player,
    ValorantAbility? Ability,
    ValorantTabletAction Action,
    IReadOnlyList<FVector> Locations)
    : ReplayEvent(TimeSeconds, PacketId);
