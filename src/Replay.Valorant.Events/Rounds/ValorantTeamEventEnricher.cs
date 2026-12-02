using Replay.Models.Events;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Rounds;

/// <summary>
/// Turns team states, player team assignments and the game state's round results into
/// <see cref="ValorantTeamUpdated"/>, <see cref="ValorantPlayerTeamAssigned"/> and <see cref="ValorantRoundDecided"/>.
/// Updates are partial, so each team and player is merged before an event is emitted.
/// </summary>
internal sealed class ValorantTeamEventEnricher(IReplayEventSink inner) : IReplayEventSink
{
    private readonly Dictionary<uint, ValorantTeam> _teams = [];
    private readonly Dictionary<uint, (uint Team, string? Subject)> _players = [];
    private readonly HashSet<int> _decidedRounds = [];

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
