using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Abilities;
using Replay.Valorant.Combat;
using Replay.Valorant.Events.Abilities;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Economy;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Flashes;
using Replay.Valorant.Events.Maps;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Rounds;

/// <summary>
/// Collects each round (buy phase to the next buy phase) and emits a <see cref="ValorantRoundSummary"/> just before
/// the next buy phase. Sits at the very end of the chain so it sees kills, utility, effects, flashes, plants, ult
/// points, completed defuses and results.
/// </summary>
internal sealed class ValorantRoundSummaryEventEnricher(IReplayEventSink inner) : IReplayEventSink
{
    private const float SnapshotAfterLiveSeconds = 15;

    private readonly Dictionary<uint, uint> _teamByPlayerState = [];
    private readonly Dictionary<uint, AresTeamRole> _roleByTeam = [];
    private readonly Dictionary<uint, ValorantActorRef> _playerByState = [];
    private readonly Dictionary<uint, uint> _stateByCharacter = [];
    private readonly Dictionary<uint, FVector> _positions = [];
    private readonly Dictionary<uint, string?> _callouts = [];
    private Round? _round;
    private float _lastBuyPhase = float.NegativeInfinity;
    private int _count;

    public void Emit(ReplayEvent replayEvent)
    {
        // The reset is sometimes sent twice; a buy phase after a round result is always a new round (custom games can
        // skip a round within seconds).
        if (replayEvent is ValorantRoundPhaseChanged { Phase: ValorantRoundPhase.BuyPhaseStarted } buy &&
            (buy.TimeSeconds - _lastBuyPhase > 5 || _round?.Result is not null))
        {
            Finish(buy.TimeSeconds, buy.PacketId);
            _lastBuyPhase = buy.TimeSeconds;
            _round = new Round(buy.TimeSeconds);
        }

        inner.Emit(replayEvent);
        Observe(replayEvent);
    }

    /// <summary>Emits the last round's summary.</summary>
    public void Complete()
    {
        if (_round is { } round)
        {
            Finish(round.LastSeconds, 0);
        }
    }

    private void Observe(ReplayEvent replayEvent)
    {
        switch (replayEvent)
        {
            case ValorantPlayerTeamAssigned assigned:
                _teamByPlayerState[assigned.PlayerStateNetGuid] = assigned.TeamNetGuid;
                return;
            case ValorantTeamUpdated updated:
                _roleByTeam[updated.Team.TeamNetGuid] = updated.Team.Role;
                return;
            case ValorantPlayerMovement movement:
                Remember(movement.Player);
                _positions[movement.Player.ActorNetGuid] = movement.Position;
                break;
            case ValorantPlayerRegionChanged region:
                Remember(region.Player);
                _callouts[region.Player.ActorNetGuid] = region.Callout;
                break;
        }

        if (_round is not { } round)
        {
            return;
        }

        round.LastSeconds = Math.Max(round.LastSeconds, replayEvent.TimeSeconds);
        if (round.LiveSeconds is { } live && round.Result is null && !round.SnapshotTaken &&
            replayEvent.TimeSeconds >= live + SnapshotAfterLiveSeconds)
        {
            round.SnapshotTaken = true;
            round.Snapshots.Add(Snapshot(round, $"{SnapshotAfterLiveSeconds:0}s after barrier drop", live + SnapshotAfterLiveSeconds));
        }

        switch (replayEvent)
        {
            case ValorantRoundPhaseChanged { Phase: ValorantRoundPhase.RoundLive } phase when round.LiveSeconds is null:
                round.LiveSeconds = phase.TimeSeconds;
                round.Alive.UnionWith(_teamByPlayerState.Keys);
                break;
            case ValorantRoundDecided decided:
                round.Result ??= decided;
                break;
            case ValorantPlayerLoadout loadout when loadout.Player.PlayerStateNetGuid is { } state:
                Remember(loadout.Player);
                round.Loadouts[state] = loadout;
                break;
            case ValorantKill kill:
                Remember(kill.Victim);
                if (kill.Killer is { } killer)
                {
                    Remember(killer);
                }

                round.Kills.Add(kill);
                if (kill.Victim.PlayerStateNetGuid is { } dead)
                {
                    round.Alive.Remove(dead);
                }

                break;
            case RpcReceived { Payload: MulticastSectionLifeChangeParameters { AliveOnServer: true } } life
                when round.LiveSeconds is not null && _stateByCharacter.TryGetValue(life.ActorNetGuid, out var revived) &&
                     _teamByPlayerState.ContainsKey(revived) && round.Alive.Add(revived):
                round.Revives.Add(new ValorantRevive(life.TimeSeconds, _playerByState[revived]));
                break;
            case ValorantDamageDealt hit when IsAgent(hit.Victim) && hit.Attacker?.PlayerStateNetGuid is { } attacker &&
                                              hit.Victim.PlayerStateNetGuid is { } victim && IsEnemy(attacker, victim):
                round.DamageDealt[attacker] = round.DamageDealt.GetValueOrDefault(attacker) + hit.DamageTaken;
                round.DamageTaken[victim] = round.DamageTaken.GetValueOrDefault(victim) + hit.DamageTaken;
                if (!round.ContactTaken && round.LiveSeconds is not null)
                {
                    round.ContactTaken = true;
                    round.Snapshots.Add(Snapshot(round, "first contact", hit.TimeSeconds));
                }

                break;
            case ValorantSpikePlanted plant when round.Plant is null:
                round.Plant = plant;
                round.Snapshots.Add(Snapshot(round, "spike planted", plant.TimeSeconds));
                break;
            case ValorantSpikeAttempt { Outcome: ValorantSpikeAttemptOutcome.Defused } completed:
                round.Defuser = completed.Actor.PlayerStateNetGuid;
                break;
            case ValorantUltPointsChanged { Cause: ValorantUltPointCause.SpikeDefused } defused when round.Defuser is null:
                round.Defuser = defused.PlayerStateNetGuid;
                break;
            case ValorantUtilityUsed used:
                round.Uses.Add(used);
                break;
            case ValorantGameplayEffectStarted started:
                OnEffect(round, started);
                break;
            case ValorantGameplayEffectEnded ended
                when round.EffectsById.TryGetValue((ended.Effect.ReplicationId, ended.Effect.Target.ActorNetGuid, ended.Effect.StartedAtSeconds), out var effect) &&
                     !effect.IsAssistMarker:
                effect.Seconds = ended.ActiveSeconds;
                break;
            case ValorantFlashPlayerHit flash:
                OnFlash(round, flash);
                break;
        }
    }

    private void OnEffect(Round round, ValorantGameplayEffectStarted started)
    {
        var effect = started.Effect;
        if (OutcomeOf(effect) is not { } outcome || effect.TargetWasDead || !IsAgent(effect.Target))
        {
            return;
        }

        var casterCharacter = effect.Instigator?.PlayerCharacterNetGuid;
        if (casterCharacter is null || casterCharacter == effect.Target.ActorNetGuid)
        {
            return; // own buffs (casting, Neon's sprint, Clove's Pick-Me-Up haste) are not what the utility did to others
        }

        var built = new EffectBuilder(started.TimeSeconds, effect.Instigator, effect.Ability, effect.Target, outcome, null)
        {
            IsAssistMarker = effect.Kind == ValorantGameplayEffectKind.AssistEligible,
            Causer = effect.EffectCauser is { NetGuid: > 0 } causer ? causer.NetGuid : null,
        };
        round.Effects.Add(built);
        round.EffectsById[(effect.ReplicationId, effect.Target.ActorNetGuid, effect.StartedAtSeconds)] = built;
    }

    private void OnFlash(Round round, ValorantFlashPlayerHit flash)
    {
        var use = round.Uses.LastOrDefault(u => u.Utility.ActorNetGuid == flash.FlashActorNetGuid || u.Utility.ActorNetGuid == flash.CausingActorNetGuid);
        if (use is null || !_stateByCharacter.TryGetValue(flash.TargetCharacterNetGuid, out var state) ||
            !_playerByState.TryGetValue(state, out var target) || target.ActorNetGuid != flash.TargetCharacterNetGuid)
        {
            return;
        }

        // The blind time the game gave this player: full when the flash went off in front of them, falling to 0 between
        // about 60 and 90 degrees off their view. Under the threshold they had turned away (the game still sends the
        // hit and its blind assist marker).
        var seconds = flash.InitialDurationSeconds ?? 0;
        var blinded = seconds >= ValorantUtilityEffect.TurnedAwayBelowSeconds;
        if (!blinded && use.Utility.PlayerStateNetGuid == state)
        {
            return; // the thrower turning away from their own flash is the normal throw; blinding themselves is kept
        }

        round.Effects.Add(new EffectBuilder(flash.TimeSeconds, Agent(use.Utility), use.Ability, target,
            blinded ? "blinded" : "turned away", use)
        {
            Seconds = blinded ? seconds : null,
            IsFlashHit = true,
        });
    }

    /// <summary>What an effect did, for effects that are utility landing on someone; null for everything else.</summary>
    private static string? OutcomeOf(ValorantGameplayEffect effect) => effect.Kind switch
    {
        ValorantGameplayEffectKind.AssistEligible => effect.AssistCategory switch
        {
            "Blind" or "BlindLong" => "blinded",
            "Concuss" => "concussed",
            "Slow" or "Slow_Level" => "slowed",
            "Heal" => "healed",
            "Resurrection" => "revived",
            _ => null, // smoke and reveal markers: SMOKE and REVEAL lines already say it
        },
        ValorantGameplayEffectKind.Other => effect.Info?.Category switch
        {
            ValorantEffectCategory.Stun => "concussed",
            ValorantEffectCategory.Slow => "slowed",
            ValorantEffectCategory.Nearsight => "nearsighted",
            ValorantEffectCategory.Heal => "healed",
            ValorantEffectCategory.Overheal => "given temporary health",
            ValorantEffectCategory.Haste => "sped up",
            ValorantEffectCategory.DamageOverTime => "burned",
            ValorantEffectCategory.Decay => "decayed",
            ValorantEffectCategory.Vulnerable => "made vulnerable",
            ValorantEffectCategory.Suppressed => "suppressed",
            ValorantEffectCategory.Deafened => "deafened",
            ValorantEffectCategory.Displaced => "displaced",
            ValorantEffectCategory.Blinded => "blinded",
            _ => null,
        },
        _ => null,
    };

    private void Finish(float time, int packetId)
    {
        if (_round is not { } round)
        {
            return;
        }

        _round = null;
        if (round.LiveSeconds is null && round.Kills.Count == 0 && round.Result is null)
        {
            return; // a buy phase that never went live (after the last round of a drawn match)
        }

        _count = Math.Max(_count + 1, round.Result?.RoundNumber ?? 0);
        var number = round.Result?.RoundNumber ?? _count;
        inner.Emit(new ValorantRoundSummary(
            time,
            packetId,
            number,
            round.BuyPhaseSeconds,
            round.LiveSeconds,
            round.Result,
            Kills(round),
            round.Revives,
            round.Plant,
            round.Defuser is { } defuser ? _playerByState.GetValueOrDefault(defuser) : null,
            Players(round),
            Effects(round),
            round.Snapshots.OrderBy(snapshot => snapshot.TimeSeconds).ToList()));
    }

    private List<ValorantRoundKill> Kills(Round round)
    {
        var playing = _teamByPlayerState.Keys.ToList();
        int Alive(HashSet<uint> alive, AresTeamRole role) => playing.Count(state => alive.Contains(state) && RoleOf(state) == role);
        var alive = new HashSet<uint>(playing);
        var changes = round.Kills.Select(kill => (kill.TimeSeconds, Kill: (ValorantKill?)kill, Revived: (uint?)null))
            .Concat(round.Revives.Select(revive => (revive.TimeSeconds, Kill: (ValorantKill?)null, revive.Player.PlayerStateNetGuid)))
            .OrderBy(change => change.TimeSeconds)
            .ToList();
        var result = new List<ValorantRoundKill>();
        var firstBloodTaken = false;
        foreach (var (_, kill, revived) in changes)
        {
            if (revived is { } back)
            {
                alive.Add(back);
                continue;
            }

            var victim = kill!.Victim.PlayerStateNetGuid;
            var killer = kill.Killer?.PlayerStateNetGuid;
            if (victim is { } dead)
            {
                alive.Remove(dead);
            }

            var enemyKill = killer is { } k && victim is { } v && IsEnemy(k, v);
            var firstBlood = enemyKill && !firstBloodTaken;
            firstBloodTaken |= firstBlood;
            var tradedBy = enemyKill
                ? round.Kills.FirstOrDefault(later => later.TimeSeconds >= kill.TimeSeconds && !ReferenceEquals(later, kill) &&
                                                      later.TimeSeconds - kill.TimeSeconds <= ValorantRoundSummary.TradeWindowSeconds &&
                                                      later.Victim.PlayerStateNetGuid == killer &&
                                                      later.Killer?.PlayerStateNetGuid is { } avenger && !IsEnemy(avenger, victim!.Value))
                : null;
            var isTrade = enemyKill && round.Kills.Any(earlier => earlier.TimeSeconds <= kill.TimeSeconds && !ReferenceEquals(earlier, kill) &&
                                                                  kill.TimeSeconds - earlier.TimeSeconds <= ValorantRoundSummary.TradeWindowSeconds &&
                                                                  earlier.Killer?.PlayerStateNetGuid == victim &&
                                                                  earlier.Victim.PlayerStateNetGuid is { } fallen && !IsEnemy(fallen, killer!.Value));
            result.Add(new ValorantRoundKill(kill, firstBlood, tradedBy, isTrade,
                Alive(alive, AresTeamRole.Attacker), Alive(alive, AresTeamRole.Defender),
                round.Result is { } decided && kill.TimeSeconds > decided.TimeSeconds + 0.05f));
        }

        return result;
    }

    private List<ValorantRoundPlayer> Players(Round round)
    {
        var kills = Kills(round);
        return _teamByPlayerState.Keys
            .Where(_playerByState.ContainsKey)
            .OrderBy(state => RoleOf(state) == AresTeamRole.Defender ? 1 : 0)
            .Select(state =>
            {
                var player = _playerByState[state];
                var death = kills.LastOrDefault(kill => kill.Kill.Victim.PlayerStateNetGuid == state);
                var revivedAfter = death is not null && round.Revives.Any(r => r.Player.PlayerStateNetGuid == state && r.TimeSeconds > death.Kill.TimeSeconds);
                return new ValorantRoundPlayer(
                    player,
                    RoleOf(state),
                    kills.Count(kill => CreditedTo(kill.Kill) == state && kill.Kill.Victim.PlayerStateNetGuid is { } v && IsEnemy(state, v)),
                    kills.Count(kill => kill.Kill.Victim.PlayerStateNetGuid == state && !IsSpikeDeath(kill.Kill)),
                    death is not null && !revivedAfter,
                    death?.TradedBy is not null,
                    round.DamageDealt.GetValueOrDefault(state),
                    round.DamageTaken.GetValueOrDefault(state),
                    round.Uses.Where(use => use.Utility.PlayerStateNetGuid == state).Select(use => use.Ability.Label).ToList(),
                    round.Loadouts.GetValueOrDefault(state));
            })
            .ToList();
    }

    /// <summary>
    /// One entry per use, target and outcome: the flash hit over the assist marker, the longest time. An effect belongs
    /// to the use whose actor caused it, else to the caster's latest use of the same ability (the use's actor can
    /// arrive up to a second after the first effect, e.g. Dizzy's blind marker).
    /// </summary>
    private List<ValorantUtilityEffect> Effects(Round round)
    {
        var resolved = round.Effects
            .Select(e => e.Use is not null ? e : FindUse(round, e) is { } use
                ? e with { Use = use, Caster = Agent(use.Utility), Ability = use.Ability }
                : e)
            .ToList();
        // A flash hit says how long the player was blinded (or that they turned away); the game's blind assist marker
        // for the same flash and player says nothing more, and comes even for 0-second hits.
        var flashed = resolved.Where(e => e is { IsFlashHit: true, Use: not null })
            .Select(e => (e.Use!, e.Target.ActorNetGuid)).ToHashSet();
        return resolved
            .Where(e => !(e.IsAssistMarker && e.Outcome == "blinded" && e.Use is { } use && flashed.Contains((use, e.Target.ActorNetGuid))))
            .GroupBy(e => (Use: e.Use is { } use ? (object)use : (e.Caster?.ActorNetGuid, e.Ability?.Name), e.Target.ActorNetGuid, e.Outcome))
            .Select(group => group.OrderByDescending(e => e.IsFlashHit).ThenByDescending(e => e.Seconds ?? -1).First() with { })
            .OrderBy(e => e.TimeSeconds)
            .Select(e => new ValorantUtilityEffect(
                e.TimeSeconds,
                e.Caster,
                e.Ability,
                e.Target,
                e.Outcome,
                e.Caster?.PlayerStateNetGuid is { } caster && e.Target.PlayerStateNetGuid is { } target && IsEnemy(caster, target),
                e.Seconds is > 0 ? e.Seconds : null,
                e.Use))
            .ToList();
    }

    private static ValorantUtilityUsed? FindUse(Round round, EffectBuilder effect)
    {
        if (effect.Causer is { } causer && round.Uses.LastOrDefault(u => u.Utility.ActorNetGuid == causer) is { } caused)
        {
            return caused;
        }

        return effect.Caster?.PlayerCharacterNetGuid is { } caster && effect.Ability is { } ability
            ? round.Uses.LastOrDefault(u => u.Utility.PlayerCharacterNetGuid == caster && u.Ability.Name == ability.Name &&
                                            u.TimeSeconds <= effect.TimeSeconds + 1f)
            : null;
    }

    private ValorantRoundSnapshot Snapshot(Round round, string moment, float time) =>
        new(moment, time, round.Alive
            .Where(_playerByState.ContainsKey)
            .Select(state => _playerByState[state])
            .OrderBy(player => RoleOf(player.PlayerStateNetGuid!.Value) == AresTeamRole.Defender ? 1 : 0)
            .Select(player => new ValorantPlayerPlace(player, RoleOf(player.PlayerStateNetGuid!.Value),
                _callouts.GetValueOrDefault(player.ActorNetGuid),
                _positions.TryGetValue(player.ActorNetGuid, out var position) ? position : null))
            .ToList());

    /// <summary>The agent behind a utility actor, when that player was seen.</summary>
    private ValorantActorRef? Agent(ValorantActorRef? utility) =>
        utility?.PlayerStateNetGuid is { } state && _playerByState.TryGetValue(state, out var player) ? player : utility;

    private void Remember(ValorantActorRef player)
    {
        if (player is { IsPlayerCharacter: true, PlayerStateNetGuid: { } state } && IsAgent(player))
        {
            _playerByState[state] = player;
            _stateByCharacter[player.ActorNetGuid] = state;
        }
    }

    /// <summary>The player the game credited (a self-inflicted death after enemy damage goes to the enemy).</summary>
    private static uint? CreditedTo(ValorantKill kill) => kill.KillCreditPlayerStateNetGuid ?? kill.Killer?.PlayerStateNetGuid;

    /// <summary>
    /// A spike detonation: the hit's source is the spike, or the victim is its own killer and nobody is credited (some
    /// detonations carry a credit). The scoreboard does not count these deaths.
    /// </summary>
    private static bool IsSpikeDeath(ValorantKill kill) =>
        kill.FinalHit.Source?.Kind == ValorantDamageSourceKind.Spike ||
        (kill.KillCreditPlayerStateNetGuid is null && kill.Killer?.ActorNetGuid == kill.Victim.ActorNetGuid);

    private static bool IsAgent(ValorantActorRef actor) =>
        actor.IsPlayerCharacter && !(actor.ClassName?.Contains("PostDeath", StringComparison.Ordinal) ?? false);

    private AresTeamRole? RoleOf(uint playerState) =>
        _teamByPlayerState.TryGetValue(playerState, out var team) && _roleByTeam.TryGetValue(team, out var role) ? role : null;

    private bool IsEnemy(uint a, uint b) =>
        _teamByPlayerState.TryGetValue(a, out var teamA) && _teamByPlayerState.TryGetValue(b, out var teamB) && teamA != teamB;

    private sealed class Round(float buyPhaseSeconds)
    {
        public float BuyPhaseSeconds { get; } = buyPhaseSeconds;
        public float LastSeconds { get; set; } = buyPhaseSeconds;
        public float? LiveSeconds { get; set; }
        public ValorantRoundDecided? Result { get; set; }
        public ValorantSpikePlanted? Plant { get; set; }
        public uint? Defuser { get; set; }
        public bool SnapshotTaken { get; set; }
        public bool ContactTaken { get; set; }
        public HashSet<uint> Alive { get; } = [];
        public List<ValorantKill> Kills { get; } = [];
        public List<ValorantRevive> Revives { get; } = [];
        public List<ValorantUtilityUsed> Uses { get; } = [];
        public List<EffectBuilder> Effects { get; } = [];
        public Dictionary<(int, uint, float), EffectBuilder> EffectsById { get; } = [];
        public Dictionary<uint, float> DamageDealt { get; } = [];
        public Dictionary<uint, float> DamageTaken { get; } = [];
        public Dictionary<uint, ValorantPlayerLoadout> Loadouts { get; } = [];
        public List<ValorantRoundSnapshot> Snapshots { get; } = [];
    }

    private sealed record EffectBuilder(
        float TimeSeconds,
        ValorantActorRef? Caster,
        ValorantAbility? Ability,
        ValorantActorRef Target,
        string Outcome,
        ValorantUtilityUsed? Use)
    {
        public float? Seconds { get; set; }
        public bool IsFlashHit { get; init; }
        public bool IsAssistMarker { get; init; }
        public uint? Causer { get; init; }
    }
}
