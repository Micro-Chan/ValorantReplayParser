using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Models.Unreal;
using Replay.Valorant.Abilities;
using Replay.Valorant.AbilitySystem;
using Replay.Valorant.Combat;
using Replay.Valorant.Descriptors;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Rounds;

namespace Replay.Valorant.Events.Effects;

/// <summary>
/// Tracks every actor's <c>ActiveGameplayEffects</c> and emits start, refresh and end events with the target and the
/// responsible player resolved. Also emits <see cref="ValorantSpikePlanted"/> when the spike actor appears after a
/// plant interaction.
/// </summary>
internal sealed class ValorantGameplayEffectEventEnricher : IReplayEventSink
{
    private const string AssistPrefix = "Buff_Assist_";
    private const string AssistTailPrefix = "Buff_AssistTail_";
    private const string SpikePlantEffect = "BombInteractionBuff";
    private const string InteractionEffect = "Buff_InteractionFreeze";
    private const string SpikeClassName = "TimedBomb";
    private const string UltOrbClassName = "UltPointOrb";

    /// <summary>Starts when Clove is back in her body after Not Dead Yet: she is alive again.</summary>
    private const string CloveRevivedEffect = "Buff_Smonk_X_FightingStateTracker";

    /// <summary>Taking an ult orb is a 2.0 s interact hold; the orb actor closes within this window of the hold ending.</summary>
    private const float OrbMatchWindowSeconds = 0.3f;

    /// <summary>An effect removed this soon after a round transition is attributed to it.</summary>
    private const float RoundTransitionWindowSeconds = 0.5f;

    /// <summary>The spike actor appears about 1 s after a plant finishes; allow some slack.</summary>
    private const float PlantToSpikeWindowSeconds = 2.5f;

    private readonly IReplayEventSink _inner;
    private readonly ValorantActorDirectory _actors;
    private readonly Dictionary<(uint Target, int Id), ActiveEffect> _active = [];
    private readonly HashSet<uint> _deadCharacters = [];
    private readonly Dictionary<uint, int> _respawnNumbers = [];
    private ValorantGameplayEffectEnded? _lastPlantInteractionEnded;
    private readonly Dictionary<uint, FVector?> _orbs = [];
    private readonly List<(uint Orb, float Time, int PacketId)> _closedOrbs = [];
    private readonly List<ValorantGameplayEffectEnded> _orbLengthHolds = [];
    private float _lastRoundTransitionSeconds = float.NegativeInfinity;
    private float _lastTimeSeconds;
    private int _lastPacketId;

    public ValorantGameplayEffectEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _actors = new ValorantActorDirectory(netGuidCache);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        _inner.Emit(replayEvent);
        _actors.Observe(replayEvent);
        _lastTimeSeconds = Math.Max(_lastTimeSeconds, replayEvent.TimeSeconds);
        _lastPacketId = replayEvent.PacketId;

        switch (replayEvent)
        {
            case ActorSpawned spawned when _actors.GetClassName(spawned.ActorNetGuid) == SpikeClassName:
                EmitSpikePlanted(spawned);
                break;
            case ActorSpawned spawned when _actors.GetClassName(spawned.ActorNetGuid) == UltOrbClassName:
                _orbs[spawned.ActorNetGuid] = spawned.Location;
                break;
            case ActorClosed closed:
                EndAllOn(closed.ActorNetGuid, closed.TimeSeconds, closed.PacketId, ValorantGameplayEffectEndReason.TargetClosed);
                _deadCharacters.Remove(closed.ActorNetGuid);
                if (_orbs.ContainsKey(closed.ActorNetGuid))
                {
                    OnOrbClosed(closed.ActorNetGuid, closed.TimeSeconds, closed.PacketId);
                }

                break;
            case ValorantKill kill:
                _deadCharacters.Add(kill.Victim.ActorNetGuid);
                break;
            case RpcReceived { Payload: MulticastSectionLifeChangeParameters life } rpc:
                OnLifeChange(rpc.ActorNetGuid, life);
                break;
            case ValorantRoundPhaseChanged phase:
                if (phase.EndsRound)
                {
                    _lastRoundTransitionSeconds = phase.TimeSeconds;
                }

                if (phase.Phase == ValorantRoundPhase.BuyPhaseStarted)
                {
                    _deadCharacters.Clear();
                }

                break;
            case ExportGroupReceived { Payload: AresAbilitySystemComponentDescriptor { ActiveGameplayEffects: ActiveGameplayEffectsDelta delta } } export:
                // The initial effect list, sent when the component is first replicated.
                ApplyDelta(export.ActorNetGuid, export.TimeSeconds, export.PacketId, delta);
                break;
            case RpcReceived { FunctionName: ActiveGameplayEffectsDecoder.FieldName, Payload: ActiveGameplayEffectsDelta delta } rpc:
                ApplyDelta(rpc.ActorNetGuid, rpc.TimeSeconds, rpc.PacketId, delta);
                break;
        }
    }

    /// <summary>
    /// A character comes back to life with a higher respawn number: Sage's Resurrection, Clove's Not Dead Yet (at the
    /// cast), or a respawn in a custom game. A normal death sends no life change.
    /// </summary>
    private void OnLifeChange(uint character, MulticastSectionLifeChangeParameters life)
    {
        var known = _respawnNumbers.TryGetValue(character, out var previous);
        if (!life.AliveOnServer || (known && life.RespawnNumber <= previous))
        {
            return;
        }

        _respawnNumbers[character] = life.RespawnNumber;
        _deadCharacters.Remove(character);
    }

    /// <summary>Ends effects still active when the replay finished.</summary>
    public void Complete()
    {
        foreach (var key in _active.Keys.ToArray())
        {
            End(key, _lastTimeSeconds, _lastPacketId, ValorantGameplayEffectEndReason.ReplayEnded);
        }
    }

    private void ApplyDelta(uint target, float time, int packetId, ActiveGameplayEffectsDelta delta)
    {
        foreach (var id in delta.RemovedIds)
        {
            var reason = time - _lastRoundTransitionSeconds is >= 0 and <= RoundTransitionWindowSeconds
                ? ValorantGameplayEffectEndReason.RoundTransition
                : ValorantGameplayEffectEndReason.Removed;
            End((target, id), time, packetId, reason);
        }

        foreach (var update in delta.Updates)
        {
            var key = (target, update.ReplicationId);
            var name = update.EffectName ?? FallbackName(update.Definition);
            if (_active.TryGetValue(key, out var active))
            {
                if (name is null || name == active.Effect.EffectName)
                {
                    active.RefreshCount++;
                    active.Effect = active.Effect with
                    {
                        DeclaredDuration = update.Duration ?? active.Effect.DeclaredDuration,
                        StackCount = update.StackCount ?? active.Effect.StackCount,
                    };
                    _inner.Emit(new ValorantGameplayEffectRefreshed(time, packetId, active.Effect, active.RefreshCount));
                    continue;
                }

                // The id now holds a different effect: the old one is gone.
                End(key, time, packetId, ValorantGameplayEffectEndReason.Removed);
            }

            if (name is null)
            {
                continue;
            }

            if (name == CloveRevivedEffect)
            {
                _deadCharacters.Remove(target);
            }

            var effect = new ValorantGameplayEffect(
                update.ReplicationId,
                name,
                Classify(name, out var assistCategory),
                assistCategory,
                _actors.Describe(target),
                update.Source?.Instigator is { NetGuid: > 0 } instigator ? _actors.Describe(instigator.NetGuid) : null,
                update.Source?.EffectCauser,
                update.Source?.SourceObject,
                update.Duration,
                update.StackCount,
                update.Source?.ContextFlag,
                time,
                _deadCharacters.Contains(target),
                ValorantAbilities.Find(_actors.GetClassName(update.Source?.SourceObject)) ??
                ValorantAbilities.Find(_actors.GetClassName(update.Source?.EffectCauser)),
                ValorantEffects.Find(name));
            _active[key] = new ActiveEffect(effect);
            _inner.Emit(new ValorantGameplayEffectStarted(time, packetId, effect));
        }
    }

    private void EndAllOn(uint target, float time, int packetId, ValorantGameplayEffectEndReason reason)
    {
        foreach (var key in _active.Keys.Where(key => key.Target == target).ToArray())
        {
            End(key, time, packetId, reason);
        }
    }

    private void End((uint Target, int Id) key, float time, int packetId, ValorantGameplayEffectEndReason reason)
    {
        if (!_active.Remove(key, out var active))
        {
            return;
        }

        var ended = new ValorantGameplayEffectEnded(
            time,
            packetId,
            active.Effect,
            Math.Max(0, time - active.Effect.StartedAtSeconds),
            active.RefreshCount,
            reason);
        if (active.Effect.Kind == ValorantGameplayEffectKind.SpikePlantInteraction)
        {
            _lastPlantInteractionEnded = ended;
        }

        _inner.Emit(ended);
        if (active.Effect.Kind == ValorantGameplayEffectKind.Interaction && ended.ActiveSeconds is > 1.85f and < 2.15f)
        {
            OnOrbLengthHold(ended);
        }
    }

    // The orb's close and the hold's end arrive in either order; whichever comes second completes the pair.
    private void OnOrbClosed(uint orb, float time, int packetId)
    {
        _orbLengthHolds.RemoveAll(hold => time - hold.TimeSeconds > OrbMatchWindowSeconds);
        if (_orbLengthHolds.FirstOrDefault(hold => Math.Abs(hold.TimeSeconds - time) <= OrbMatchWindowSeconds) is { } match)
        {
            _orbLengthHolds.Remove(match);
            EmitOrbTaken(orb, match, time, packetId);
            return;
        }

        _closedOrbs.Add((orb, time, packetId));
    }

    private void OnOrbLengthHold(ValorantGameplayEffectEnded hold)
    {
        _closedOrbs.RemoveAll(orb => hold.TimeSeconds - orb.Time > OrbMatchWindowSeconds);
        var index = _closedOrbs.FindIndex(orb => Math.Abs(orb.Time - hold.TimeSeconds) <= OrbMatchWindowSeconds);
        if (index >= 0)
        {
            var orb = _closedOrbs[index];
            _closedOrbs.RemoveAt(index);
            EmitOrbTaken(orb.Orb, hold, hold.TimeSeconds, hold.PacketId);
            return;
        }

        _orbLengthHolds.Add(hold);
    }

    private void EmitOrbTaken(uint orb, ValorantGameplayEffectEnded hold, float time, int packetId)
    {
        _inner.Emit(new ValorantUltOrbTaken(time, packetId, hold.Effect.Target, orb, _orbs.GetValueOrDefault(orb), hold.ActiveSeconds));
        _orbs.Remove(orb);
    }

    private void EmitSpikePlanted(ActorSpawned spawned)
    {
        ValorantActorRef? planter = null;
        float? interactionSeconds = null;
        if (_lastPlantInteractionEnded is { } ended &&
            spawned.TimeSeconds - ended.TimeSeconds is >= -RoundTransitionWindowSeconds and <= PlantToSpikeWindowSeconds)
        {
            planter = ended.Effect.Target;
            interactionSeconds = ended.ActiveSeconds;
        }
        else if (_active.Values
                     .Where(active => active.Effect.Kind == ValorantGameplayEffectKind.SpikePlantInteraction)
                     .MaxBy(active => spawned.TimeSeconds - active.Effect.StartedAtSeconds) is { } holding)
        {
            planter = holding.Effect.Target;
            interactionSeconds = spawned.TimeSeconds - holding.Effect.StartedAtSeconds;
        }

        _inner.Emit(new ValorantSpikePlanted(
            spawned.TimeSeconds,
            spawned.PacketId,
            spawned.ActorNetGuid,
            spawned.Location,
            planter,
            interactionSeconds));
    }

    /// <summary>
    /// Assist markers named after the agent instead of <c>Buff_Assist_*</c> / <c>Buff_AssistTail_*</c>. Dizzy's blind
    /// follows the same eligible (2 s) → grace window (3 s) pattern as Hush's Flashbulb on Gekko does with
    /// <c>Buff_Assist_BlindLong</c> → <c>Buff_AssistTail_Blind</c> (84e3c0a1 R2 2:03–2:05).
    /// </summary>
    private static readonly Dictionary<string, (ValorantGameplayEffectKind Kind, string Category)> AgentAssistMarkers =
        new(StringComparer.Ordinal)
        {
            ["Buff_Aggrobot_GoopFlash"] = (ValorantGameplayEffectKind.AssistEligible, "Blind"),
            ["Buff_Aggrobot_AssistTail_Blind"] = (ValorantGameplayEffectKind.AssistGraceWindow, "Blind"),
            ["Buff_Iris_E_Assist_Smoke"] = (ValorantGameplayEffectKind.AssistEligible, "Smoke"),
            ["Buff_Iris_X_SonicWave_Deafen_AssistTail"] = (ValorantGameplayEffectKind.AssistGraceWindow, "Deafen"),
        };

    internal static ValorantGameplayEffectKind Classify(string effectName, out string? assistCategory)
    {
        assistCategory = null;
        if (AgentAssistMarkers.TryGetValue(effectName, out var marker))
        {
            assistCategory = marker.Category;
            return marker.Kind;
        }

        if (effectName.StartsWith(AssistTailPrefix, StringComparison.Ordinal))
        {
            assistCategory = effectName[AssistTailPrefix.Length..];
            return ValorantGameplayEffectKind.AssistGraceWindow;
        }

        if (effectName.StartsWith(AssistPrefix, StringComparison.Ordinal))
        {
            assistCategory = effectName[AssistPrefix.Length..];
            return ValorantGameplayEffectKind.AssistEligible;
        }

        return effectName switch
        {
            SpikePlantEffect => ValorantGameplayEffectKind.SpikePlantInteraction,
            InteractionEffect => ValorantGameplayEffectKind.Interaction,
            _ => ValorantGameplayEffectKind.Other,
        };
    }

    private static string? FallbackName(NetObjectReference? definition) =>
        definition is { NetGuid: > 0 } reference ? $"#{reference.NetGuid}" : null;

    private sealed class ActiveEffect(ValorantGameplayEffect effect)
    {
        public ValorantGameplayEffect Effect { get; set; } = effect;

        public int RefreshCount { get; set; }
    }
}
