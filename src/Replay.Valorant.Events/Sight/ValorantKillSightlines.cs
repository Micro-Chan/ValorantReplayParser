using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Events.Combat;

namespace Replay.Valorant.Events.Sight;

/// <summary>One living player's line of sight at a kill.</summary>
/// <param name="Player">The player.</param>
/// <param name="Position">Their character position at the kill.</param>
/// <param name="SeesKiller">They had a clear line to the killer at the moment of the kill.</param>
/// <param name="SeesVictim">They had a clear line to the victim at the moment of the kill.</param>
/// <param name="FirstSawKillerAfterSeconds">
/// For the victim's teammates: seconds after the kill until they first had a clear line to the killer within the
/// trade window (0 when they already had one), or null when they never did. Null for the killer's team.
/// </param>
/// <param name="KillerBlocker">What blocked their view of the killer at the kill (mesh name), when it was blocked.</param>
public sealed record ValorantKillSight(
    ValorantActorRef Player,
    FVector Position,
    bool SeesKiller,
    bool SeesVictim,
    float? FirstSawKillerAfterSeconds,
    string? KillerBlocker);

/// <summary>
/// Who could see whom around a kill, from the map geometry (<c>ValorantMapGeometryLibrary</c>): every living
/// player's line of sight to the killer and the victim at the kill, and whether the victim's teammates got a line on
/// the killer within <see cref="TradeWindowSeconds"/> (a trade chance). Emitted when the window closes (or the round
/// ends). Smokes and ability walls are not taken into account yet.
/// </summary>
/// <param name="TimeSeconds">Replay time of the kill.</param>
/// <param name="PacketId">Packet of the kill.</param>
/// <param name="Kill">The kill.</param>
/// <param name="KillerPosition">Killer's character position at the kill.</param>
/// <param name="VictimPosition">Victim's character position at the kill.</param>
/// <param name="Players">Every other living player.</param>
public sealed record ValorantKillSightlines(
    float TimeSeconds,
    int PacketId,
    ValorantKill Kill,
    FVector KillerPosition,
    FVector VictimPosition,
    IReadOnlyList<ValorantKillSight> Players)
    : ReplayEvent(TimeSeconds, PacketId)
{
    /// <summary>How long after a kill the victim's teammates are checked for a line on the killer.</summary>
    public const float TradeWindowSeconds = 3f;
}
