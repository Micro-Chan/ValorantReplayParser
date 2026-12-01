using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.AbilitySystem;
using Replay.Valorant.Descriptors;
using Replay.Valorant.Descriptors.Agents;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.GameState;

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
    private const string SpikeClassName = "TimedBomb";

    /// <summary>An effect removed this soon after a round transition is attributed to it.</summary>
    private const float RoundTransitionWindowSeconds = 0.5f;

    /// <summary>The spike actor appears about 1 s after a plant finishes; allow some slack.</summary>
    private const float PlantToSpikeWindowSeconds = 2.5f;

    private readonly IReplayEventSink _inner;
    private readonly PlayerIdentityTracker _players;
    private readonly Dictionary<uint, string> _classNames = [];
    private readonly Dictionary<uint, (uint? Owner, uint? Instigator)> _owners = [];
    private readonly Dictionary<(uint Target, int Id), ActiveEffect> _active = [];
    private ValorantGameplayEffectEnded? _lastPlantInteractionEnded;
    private float _lastRoundTransitionSeconds = float.NegativeInfinity;
    private float _lastTimeSeconds;
    private int _lastPacketId;

    public ValorantGameplayEffectEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _players = new PlayerIdentityTracker(netGuidCache);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        _inner.Emit(replayEvent);
        _lastTimeSeconds = Math.Max(_lastTimeSeconds, replayEvent.TimeSeconds);
        _lastPacketId = replayEvent.PacketId;

        switch (replayEvent)
        {
            case ActorSpawned spawned:
                TrackSpawn(spawned);
                break;
            case ActorClosed closed:
                EndAllOn(closed.ActorNetGuid, closed.TimeSeconds, closed.PacketId, ValorantGameplayEffectEndReason.TargetClosed);
                break;
            case ValorantActorOwnerObserved owner:
                var previous = _owners.GetValueOrDefault(owner.ActorNetGuid);
                _owners[owner.ActorNetGuid] = (
                    owner.References.Owner ?? owner.References.Creator ?? previous.Owner,
                    owner.References.Instigator ?? previous.Instigator);
                break;
            case ValorantRoundPhaseChanged { EndsRound: true } phase:
                _lastRoundTransitionSeconds = phase.TimeSeconds;
                break;
            case ExportGroupReceived export:
                TrackExport(export);
                break;
            case RpcReceived { FunctionName: ActiveGameplayEffectsDecoder.FieldName, Payload: ActiveGameplayEffectsDelta delta } rpc:
                ApplyDelta(rpc.ActorNetGuid, rpc.TimeSeconds, rpc.PacketId, delta);
                break;
        }
    }

    /// <summary>Ends effects still active when the replay finished.</summary>
    public void Complete()
    {
        foreach (var key in _active.Keys.ToArray())
        {
            End(key, _lastTimeSeconds, _lastPacketId, ValorantGameplayEffectEndReason.ReplayEnded);
        }
    }

    private void TrackSpawn(ActorSpawned spawned)
    {
        var className = ShortName(spawned.ArchetypePath ?? spawned.ReplicationClassPath);
        if (className is null)
        {
            return;
        }

        _classNames[spawned.ActorNetGuid] = className;
        if (className == SpikeClassName)
        {
            EmitSpikePlanted(spawned);
        }
    }

    private void TrackExport(ExportGroupReceived export)
    {
        switch (export.Payload)
        {
            case GenericAgentDescriptor agent:
                _players.TrackAgent(export.ActorNetGuid, agent);
                break;
            case BombPlayerStateDescriptor playerState:
                _players.TrackPlayerState(export.ActorNetGuid, playerState);
                break;
            case AresAbilitySystemComponentDescriptor { ActiveGameplayEffects: ActiveGameplayEffectsDelta delta }:
                // The initial effect list, sent when the component is first replicated.
                ApplyDelta(export.ActorNetGuid, export.TimeSeconds, export.PacketId, delta);
                break;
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

            var effect = new ValorantGameplayEffect(
                update.ReplicationId,
                name,
                Classify(name, out var assistCategory),
                assistCategory,
                Describe(target),
                update.Source?.Instigator is { NetGuid: > 0 } instigator ? Describe(instigator.NetGuid) : null,
                update.Source?.EffectCauser,
                update.Source?.SourceObject,
                update.Duration,
                update.StackCount,
                update.Source?.ContextFlag,
                time);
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
    }

    private void EmitSpikePlanted(ActorSpawned spawned)
    {
        ValorantEffectActor? planter = null;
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

    private ValorantEffectActor Describe(uint actor)
    {
        var className = _classNames.GetValueOrDefault(actor);
        var isPlayerCharacter = _players.IsPlayerCharacter(actor) ||
                                (className?.EndsWith("_PC", StringComparison.Ordinal) ?? false);
        uint? character = isPlayerCharacter ? actor : ResolveOwningCharacter(actor);
        var playerState = _players.GetPlayerState(character);
        var agent = ValorantAgentNames.FromAssetPath(className) ??
                    (character is { } c ? ValorantAgentNames.FromAssetPath(_classNames.GetValueOrDefault(c)) : null);
        return new ValorantEffectActor(
            actor,
            className,
            agent,
            isPlayerCharacter,
            character,
            playerState,
            _players.GetSubject(playerState));
    }

    private uint? ResolveOwningCharacter(uint actor)
    {
        var current = actor;
        for (var depth = 0; depth < 8; depth++)
        {
            if (!_owners.TryGetValue(current, out var owner))
            {
                return null;
            }

            var next = _players.ResolveCaster(owner.Owner, owner.Instigator);
            if (next is not { } candidate || candidate == current)
            {
                return null;
            }

            if (_players.IsPlayerCharacter(candidate) ||
                (_classNames.GetValueOrDefault(candidate)?.EndsWith("_PC", StringComparison.Ordinal) ?? false))
            {
                return candidate;
            }

            current = candidate;
        }

        return null;
    }

    internal static ValorantGameplayEffectKind Classify(string effectName, out string? assistCategory)
    {
        assistCategory = null;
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

        return effectName == SpikePlantEffect
            ? ValorantGameplayEffectKind.SpikePlantInteraction
            : ValorantGameplayEffectKind.Other;
    }

    private static string? FallbackName(NetObjectReference? definition) =>
        definition is { NetGuid: > 0 } reference ? $"#{reference.NetGuid}" : null;

    /// <summary><c>/Game/X/Pawn_Foo.Default__Pawn_Foo_C</c> becomes <c>Pawn_Foo</c>.</summary>
    internal static string? ShortName(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        var name = path[(path.LastIndexOfAny(['.', '/']) + 1)..];
        if (name.StartsWith("Default__", StringComparison.Ordinal))
        {
            name = name["Default__".Length..];
        }

        return name.EndsWith("_C", StringComparison.Ordinal) ? name[..^2] : name;
    }

    private sealed class ActiveEffect(ValorantGameplayEffect effect)
    {
        public ValorantGameplayEffect Effect { get; set; } = effect;

        public int RefreshCount { get; set; }
    }
}
