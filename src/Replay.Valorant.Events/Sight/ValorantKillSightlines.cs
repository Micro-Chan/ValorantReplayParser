using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Vision;

namespace Replay.Valorant.Events.Sight;

/// <summary>One living player's view at a kill.</summary>
/// <param name="Player">The player.</param>
/// <param name="Position">Their character position at the kill.</param>
/// <param name="SeesKiller">The killer was on their screen with a clear line at the moment of the kill.</param>
/// <param name="SeesVictim">The victim was on their screen with a clear line at the moment of the kill.</param>
/// <param name="FirstSawKillerAfterSeconds">
/// For the victim's teammates: seconds after the kill until the killer was first on their screen with a clear line,
/// within the trade window (0 when already at the kill), or null when never. Null for the killer's team.
/// </param>
/// <param name="KillerBlocker">What on the map blocked their line to the killer at the kill (mesh name), when it did.</param>
/// <param name="HasLineToKiller">
/// A clear line to the killer at the kill (no map mesh, smoke or wall), whichever way they were looking.
/// </param>
/// <param name="HasLineToVictim">A clear line to the victim at the kill, whichever way they were looking.</param>
/// <param name="KillerOffCentreDegrees">
/// Angle between where they looked and the killer at the kill (0 = on the crosshair, 180 = behind them). On screen up
/// to 51.5° left/right and ~35° up/down (VALORANT's fixed 103° field of view).
/// </param>
/// <param name="KillerSmoke">
/// The smoke that blocked their line to the killer at the kill when the map itself was clear (the smoke actor,
/// resolved to whoever cast it).
/// </param>
/// <param name="KillerWall">
/// The wall segment (Phoenix's Blaze) that blocked their line to the killer at the kill when the map itself was clear.
/// </param>
public sealed record ValorantKillSight(
    ValorantActorRef Player,
    FVector Position,
    bool SeesKiller,
    bool SeesVictim,
    float? FirstSawKillerAfterSeconds,
    string? KillerBlocker,
    bool HasLineToKiller,
    bool HasLineToVictim,
    double KillerOffCentreDegrees,
    ValorantSmokeDeployed? KillerSmoke = null,
    ValorantWallSegmentAdded? KillerWall = null);

/// <summary>
/// Who could see whom around a kill, from the map geometry (<c>ValorantMapGeometryLibrary</c>) and where each player
/// looked: every living player's line of sight to the killer and the victim at the kill, whether they were on screen,
/// and whether the victim's teammates got the killer on screen within <see cref="TradeWindowSeconds"/> (a trade
/// chance). Emitted when the window closes (or the round
/// ends). Smokes (<see cref="ValorantSmokeDeployed"/>) and Phoenix's Blaze (<see cref="ValorantWallSegmentAdded"/>)
/// block sight; Viper's, Harbor's and Astra's walls are not taken into account yet.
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
