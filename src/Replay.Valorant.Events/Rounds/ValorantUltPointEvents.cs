using Replay.Models.Events;

namespace Replay.Valorant.Events.Rounds;

/// <summary>Why a player's ult points changed (rules confirmed by the user; see docs/GAME_SEMANTICS.md).</summary>
public enum ValorantUltPointCause
{
    /// <summary>The player was credited with a kill.</summary>
    Kill,

    /// <summary>The player died to an opponent (deaths with no enemy credit give nothing).</summary>
    Death,

    /// <summary>The player took an ult orb.</summary>
    UltOrb,

    /// <summary>The player planted the spike.</summary>
    SpikePlanted,

    /// <summary>The player defused the spike.</summary>
    SpikeDefused,

    /// <summary>The player used their ult; points go to 0.</summary>
    UltUsed,

    /// <summary>Clove's death point, which the game gives at the start of the next round.</summary>
    LateDeathReward,

    /// <summary>Half-time: everyone's points go to 0.</summary>
    HalfTimeReset,

    /// <summary>Each overtime round: everyone's points are set to their ult cost minus 3.</summary>
    OvertimeReset,

    /// <summary>No known cause was found next to the change.</summary>
    Unknown,
}

/// <summary>A player's ult points changed (the game's own count, <c>BombPlayerState.NumUltimatePoints</c>).</summary>
/// <param name="TimeSeconds">Replay time of the change.</param>
/// <param name="PacketId">Packet the change arrived in.</param>
/// <param name="PlayerStateNetGuid">The player's state.</param>
/// <param name="Subject">The player's PUUID, when known.</param>
/// <param name="RoundNumber">The round the change happened in, starting at 1.</param>
/// <param name="PreviousPoints">Points before the change.</param>
/// <param name="Points">Points after the change.</param>
/// <param name="Cause">Why the points changed.</param>
public sealed record ValorantUltPointsChanged(
    float TimeSeconds,
    int PacketId,
    uint PlayerStateNetGuid,
    string? Subject,
    int RoundNumber,
    int PreviousPoints,
    int Points,
    ValorantUltPointCause Cause)
    : ReplayEvent(TimeSeconds, PacketId);
