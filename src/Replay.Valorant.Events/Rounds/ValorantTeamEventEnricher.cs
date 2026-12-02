using Replay.Models.Events;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Rounds;

/// <summary>
/// Turns team states, player team assignments, the game state's round results and each player's scoreboard components
/// into <see cref="ValorantTeamUpdated"/>, <see cref="ValorantPlayerTeamAssigned"/>, <see cref="ValorantRoundDecided"/>
/// and <see cref="ValorantScoreboardUpdated"/>.
/// Updates are partial, so each team and player is merged before an event is emitted.
/// </summary>
internal sealed class ValorantTeamEventEnricher(IReplayEventSink inner) : IReplayEventSink
{
    private readonly Dictionary<uint, ValorantTeam> _teams = [];
    private readonly Dictionary<uint, (uint Team, string? Subject)> _players = [];
    private readonly HashSet<int> _decidedRounds = [];
    private readonly Dictionary<uint, (int Kills, int Deaths, int Assists, int Score)> _scoreboard = [];

    public void Emit(ReplayEvent replayEvent)
    {
        inner.Emit(replayEvent);
        switch (replayEvent)
        {
            case ExportGroupReceived { Payload: BaseTeamStateDescriptor team } export:
                OnTeam(export, team);
                break;
            case ExportGroupReceived { Payload: BombPlayerStateDescriptor player } export:
                OnPlayer(export, player);
                break;
            case ExportGroupReceived { Payload: BombGameStateDescriptor { RoundResults: AresRoundResultsUpdate results } } export:
                OnRoundResults(export, results);
                break;
            case ExportGroupReceived { Payload: BasicCombatStatsDescriptor stats } export:
                OnScoreboard(export, line => line with
                {
                    Kills = stats.HasDecoded(nameof(stats.AggregateKills)) ? stats.AggregateKills : line.Kills,
                    Deaths = stats.HasDecoded(nameof(stats.AggregateDeaths)) ? stats.AggregateDeaths : line.Deaths,
                    Assists = stats.HasDecoded(nameof(stats.AggregateAssists)) ? stats.AggregateAssists : line.Assists,
                });
                break;
            case ExportGroupReceived { Payload: PlayerScoreDescriptor score } export when score.HasDecoded(nameof(score.Score)):
                OnScoreboard(export, line => line with { Score = score.Score });
                break;
        }
    }

    private void OnTeam(ExportGroupReceived export, BaseTeamStateDescriptor update)
    {
        var known = _teams.GetValueOrDefault(export.ActorNetGuid) ??
                    new ValorantTeam(export.ActorNetGuid, AresTeamRole.None, AresTeamRole.None, 0, 0, 0);
        var merged = known with
        {
            InitialRole = update.HasDecoded(nameof(update.InitialRole)) ? update.InitialRole : known.InitialRole,
            Role = update.HasDecoded(nameof(update.TeamRole)) ? update.TeamRole : known.Role,
            Wins = update.HasDecoded(nameof(update.Wins)) ? update.Wins : known.Wins,
            LoadoutValue = update.HasDecoded(nameof(update.LoadoutValue)) ? update.LoadoutValue : known.LoadoutValue,
            AverageLoadoutValue = update.HasDecoded(nameof(update.AverageLoadoutValue))
                ? update.AverageLoadoutValue
                : known.AverageLoadoutValue,
        };
        if (_teams.TryAdd(export.ActorNetGuid, merged) || merged != known)
        {
            _teams[export.ActorNetGuid] = merged;
            inner.Emit(new ValorantTeamUpdated(export.TimeSeconds, export.PacketId, merged));
        }
    }

    private void OnPlayer(ExportGroupReceived export, BombPlayerStateDescriptor update)
    {
        var known = _players.GetValueOrDefault(export.ActorNetGuid);
        var team = update.HasDecoded(nameof(update.AssignedTeamState)) ? update.AssignedTeamState.NetGuid : known.Team;
        var subject = update.HasDecoded(nameof(update.Subject)) && !string.IsNullOrEmpty(update.Subject)
            ? update.Subject
            : known.Subject;
        _players[export.ActorNetGuid] = (team, subject);
        if (team != 0 && (team != known.Team || subject != known.Subject))
        {
            inner.Emit(new ValorantPlayerTeamAssigned(export.TimeSeconds, export.PacketId, export.ActorNetGuid, subject, team));
        }
    }

    /// <summary>Both scoreboard components are subobjects of the player state, so the actor is the player state.</summary>
    private void OnScoreboard(
        ExportGroupReceived export,
        Func<(int Kills, int Deaths, int Assists, int Score), (int Kills, int Deaths, int Assists, int Score)> apply)
    {
        var known = _scoreboard.GetValueOrDefault(export.ActorNetGuid);
        var line = apply(known);
        if (_scoreboard.TryAdd(export.ActorNetGuid, line) || line != known)
        {
            _scoreboard[export.ActorNetGuid] = line;
            inner.Emit(new ValorantScoreboardUpdated(export.TimeSeconds, export.PacketId, export.ActorNetGuid,
                _players.GetValueOrDefault(export.ActorNetGuid).Subject, line.Kills, line.Deaths, line.Assists, line.Score));
        }
    }

    private void OnRoundResults(ExportGroupReceived export, AresRoundResultsUpdate results)
    {
        foreach (var result in results.Updates)
        {
            // Each update re-sends the changed entries; a round is decided once.
            if (result.WinningTeamRole is null or AresTeamRole.None || !_decidedRounds.Add(result.RoundNumber))
            {
                continue;
            }

            var winner = _teams.Values.FirstOrDefault(team => team.Role == result.WinningTeamRole)?.TeamNetGuid;
            inner.Emit(new ValorantRoundDecided(
                export.TimeSeconds,
                export.PacketId,
                result.RoundNumber + 1,
                result.WinningTeam,
                result.WinningTeamRole,
                result.RoundResult,
                winner));
        }
    }
}
