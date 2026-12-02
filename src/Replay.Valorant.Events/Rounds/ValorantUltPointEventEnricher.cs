using Replay.Models.Events;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Rounds;

/// <summary>
/// Turns changes of <c>BombPlayerState.NumUltimatePoints</c> into <see cref="ValorantUltPointsChanged"/> with a cause.
/// Sits at the end of the enricher chain so it sees kills, orbs, plants and round results. The cause can arrive
/// just after the change (an orb is recognised when its actor closes), so each change waits briefly before it is
/// emitted; <see cref="Complete"/> flushes the rest.
/// </summary>
internal sealed class ValorantUltPointEventEnricher(IReplayEventSink inner) : IReplayEventSink
{
    /// <summary>How far apart a change and its cause may arrive.</summary>
    private const float CauseWindow = 0.4f;

    /// <summary>A defuse's round result arrives up to ~0.7 s after the defuser's point.</summary>
    private const float DefuseWindow = 0.8f;

    /// <summary>Regulation ends after round 24; every later round is overtime.</summary>
    private const int LastRegulationRound = 24;

    private readonly Dictionary<uint, int> _points = [];
    private readonly Dictionary<uint, string> _subjects = [];
    private readonly List<(float Time, ValorantUltPointCause Cause, uint? PlayerState)> _causes = [];
    private readonly List<Pending> _pending = [];
    private float _roundStart = float.NegativeInfinity;
    private int _round;
    private int _lastDecidedRound;

    public void Emit(ReplayEvent replayEvent)
    {
        inner.Emit(replayEvent);
        switch (replayEvent)
        {
            case ValorantRoundPhaseChanged { Phase: ValorantRoundPhase.BuyPhaseStarted } phase
                when phase.TimeSeconds - _roundStart > 5: // the reset is sometimes sent twice
                _roundStart = phase.TimeSeconds;
                _round = Math.Max(_round + 1, _lastDecidedRound + 1);
                break;
            case ValorantRoundDecided decided:
                _lastDecidedRound = Math.Max(_lastDecidedRound, decided.RoundNumber);
                _round = Math.Max(_round, decided.RoundNumber);
                if (decided.Outcome == AresRoundOutcome.Defuse)
                {
                    _causes.Add((decided.TimeSeconds, ValorantUltPointCause.SpikeDefused, null));
                }

                break;
            case ValorantKill kill:
                if (kill.KillCreditPlayerStateNetGuid is { } credit and not 0)
                {
                    _causes.Add((kill.TimeSeconds, ValorantUltPointCause.Kill, credit));
                    if (kill.Victim.PlayerStateNetGuid is { } victim && victim != credit)
                    {
                        _causes.Add((kill.TimeSeconds, ValorantUltPointCause.Death, victim));
                    }
                }

                break;
            case ValorantUltOrbTaken { Player.PlayerStateNetGuid: { } taker } orb:
                _causes.Add((orb.TimeSeconds, ValorantUltPointCause.UltOrb, taker));
                break;
            case ValorantSpikePlanted { Planter.PlayerStateNetGuid: { } planter } plant:
                _causes.Add((plant.TimeSeconds, ValorantUltPointCause.SpikePlanted, planter));
                break;
            case ExportGroupReceived { Payload: BombPlayerStateDescriptor player } export:
                OnPlayer(export, player);
                break;
        }

        Flush(replayEvent.TimeSeconds - DefuseWindow);
    }

    /// <summary>Emits the changes still waiting for a cause. Call once after the replay is read.</summary>
    public void Complete() => Flush(float.PositiveInfinity);

    private void OnPlayer(ExportGroupReceived export, BombPlayerStateDescriptor player)
    {
        if (player.HasDecoded(nameof(player.Subject)) && !string.IsNullOrEmpty(player.Subject))
        {
            _subjects[export.ActorNetGuid] = player.Subject;
        }

        if (!player.HasDecoded(nameof(player.NumUltimatePoints)))
        {
            return;
        }

        var known = _points.TryGetValue(export.ActorNetGuid, out var previous);
        var points = player.NumUltimatePoints;
        _points[export.ActorNetGuid] = points;
        // A count never sent before starts at 0.
        if (points != previous && (known || points != 0))
        {
            _pending.Add(new Pending(export.TimeSeconds, export.PacketId, export.ActorNetGuid, previous, points, _round,
                Math.Abs(export.TimeSeconds - _roundStart) < 0.5f));
        }
    }

    private void Flush(float olderThan)
    {
        var ready = _pending.Where(change => change.Time < olderThan).ToList();
        foreach (var change in ready)
        {
            _pending.Remove(change);
            inner.Emit(new ValorantUltPointsChanged(change.Time, change.PacketId, change.PlayerState,
                _subjects.GetValueOrDefault(change.PlayerState), change.Round, change.Previous, change.Points,
                CauseOf(change)));
        }

        var oldest = _pending.Count == 0 ? olderThan : _pending.Min(change => change.Time);
        _causes.RemoveAll(cause => cause.Time < Math.Min(oldest, olderThan) - DefuseWindow);
    }

    private ValorantUltPointCause CauseOf(Pending change)
    {
        if (change.AtRoundStart)
        {
            return change.Round > LastRegulationRound ? ValorantUltPointCause.OvertimeReset
                : change.Points == 0 ? ValorantUltPointCause.HalfTimeReset
                : change.Points > change.Previous ? ValorantUltPointCause.LateDeathReward
                : ValorantUltPointCause.Unknown;
        }

        if (change.Points < change.Previous)
        {
            return change.Points == 0 ? ValorantUltPointCause.UltUsed : ValorantUltPointCause.Unknown;
        }

        foreach (var cause in new[]
                 {
                     ValorantUltPointCause.Kill, ValorantUltPointCause.Death, ValorantUltPointCause.UltOrb,
                     ValorantUltPointCause.SpikePlanted,
                 })
        {
            if (_causes.Any(c => c.Cause == cause && c.PlayerState == change.PlayerState &&
                                 Math.Abs(c.Time - change.Time) <= CauseWindow))
            {
                return cause;
            }
        }

        return _causes.Any(c => c.Cause == ValorantUltPointCause.SpikeDefused && Math.Abs(c.Time - change.Time) <= DefuseWindow)
            ? ValorantUltPointCause.SpikeDefused
            : ValorantUltPointCause.Unknown;
    }

    private sealed record Pending(
        float Time,
        int PacketId,
        uint PlayerState,
        int Previous,
        int Points,
        int Round,
        bool AtRoundStart);
}
