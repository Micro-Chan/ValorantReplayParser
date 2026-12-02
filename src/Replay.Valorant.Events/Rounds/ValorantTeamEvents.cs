using Replay.Models.Events;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Rounds;

/// <summary>One team as the game state reports it.</summary>
/// <param name="TeamNetGuid">The team actor (<c>BaseTeamState</c>); players point at it.</param>
/// <param name="InitialRole">The side the team started the match on.</param>
/// <param name="Role">The side the team plays now (sides swap at half time and in overtime).</param>
/// <param name="Wins">Rounds won so far.</param>
/// <param name="LoadoutValue">Total loadout value of the team this round.</param>
/// <param name="AverageLoadoutValue">Average loadout value per player this round.</param>
public sealed record ValorantTeam(
    uint TeamNetGuid,
    AresTeamRole InitialRole,
    AresTeamRole Role,
    int Wins,
    int LoadoutValue,
    int AverageLoadoutValue);

/// <summary>A team's sides, wins or loadout value changed.</summary>
public sealed record ValorantTeamUpdated(float TimeSeconds, int PacketId, ValorantTeam Team)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>A player was assigned to a team (at match start, or when their PUUID first became known).</summary>
/// <param name="TimeSeconds">Replay time of the assignment.</param>
/// <param name="PacketId">Packet the player state update arrived in.</param>
/// <param name="PlayerStateNetGuid">The player's state.</param>
/// <param name="Subject">The player's PUUID, when known.</param>
/// <param name="TeamNetGuid">The team actor; see <see cref="ValorantTeam.TeamNetGuid"/>.</param>
public sealed record ValorantPlayerTeamAssigned(
    float TimeSeconds,
    int PacketId,
    uint PlayerStateNetGuid,
    string? Subject,
    uint TeamNetGuid)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>
/// The game decided a round: the moment of the winning kill, defuse, detonation or time-out. The round transition
/// (<see cref="ValorantRoundPhase.RoundEnded"/>) follows about 6–7 s later.
/// </summary>
/// <param name="TimeSeconds">Replay time the result arrived.</param>
/// <param name="PacketId">Packet the result arrived in.</param>
/// <param name="RoundNumber">Round number, starting at 1.</param>
/// <param name="WinningTeamName">The game's name for the winning team, e.g. <c>Blue</c> or <c>Red</c>.</param>
/// <param name="WinningRole">The side that won the round.</param>
/// <param name="Outcome">How it was won: elimination, defuse, detonation, time expired, surrender.</param>
/// <param name="WinningTeamNetGuid">The winning team actor: the team playing <paramref name="WinningRole"/>.</param>
public sealed record ValorantRoundDecided(
    float TimeSeconds,
    int PacketId,
    int RoundNumber,
    string? WinningTeamName,
    AresTeamRole? WinningRole,
    AresRoundOutcome? Outcome,
    uint? WinningTeamNetGuid)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>A player's scoreboard line changed (the game's own running totals).</summary>
/// <param name="TimeSeconds">Replay time of the change.</param>
/// <param name="PacketId">Packet the update arrived in.</param>
/// <param name="PlayerStateNetGuid">The player's state.</param>
/// <param name="Subject">The player's PUUID, when known.</param>
/// <param name="Kills">Kills so far.</param>
/// <param name="Deaths">Deaths so far.</param>
/// <param name="Assists">Assists so far.</param>
/// <param name="Score">Combat score so far; ACS is this divided by rounds played.</param>
public sealed record ValorantScoreboardUpdated(
    float TimeSeconds,
    int PacketId,
    uint PlayerStateNetGuid,
    string? Subject,
    int Kills,
    int Deaths,
    int Assists,
    int Score)
    : ReplayEvent(TimeSeconds, PacketId);
