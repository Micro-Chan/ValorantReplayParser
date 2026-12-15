using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Valorant.Abilities;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Abilities;

/// <summary>
/// Emits <see cref="ValorantUtilityUsed"/> when an actor that marks one use of an ability spawns
/// (<see cref="ValorantAbilityObjectRole.Cast"/>). The owner arrives in the same packet as the spawn, so the event is
/// emitted when that packet is complete: just before the first event of the next packet.
/// </summary>
/// <remarks>
/// Some cast actors never name an owner (Miks's Bassquake, Harbor's Reckoning, KAY/O's NULL/cmd). Their caster is
/// taken from an effect of the same ability that starts within <see cref="CastMatchSeconds"/> with a player as
/// instigator (the cast buff on the caster; KAY/O's effects come 1.1–1.3 s after NULL/cmd), so such a use is emitted
/// up to that long after it happened. Abilities that spawn no actor at all are taken from the effect they put on the
/// caster (<see cref="UseEffects"/>).
/// </remarks>
internal sealed class ValorantUtilityEventEnricher : IReplayEventSink
{
    private const float CastMatchSeconds = 1.5f;

    /// <summary>A cast of several targets at once starts one effect per target; starts this close are one use.</summary>
    private const float SameUseSeconds = 0.5f;

    /// <summary>Effects whose start is one use of the ability behind them; the instigator is the caster.</summary>
    private static readonly HashSet<string> UseEffects = new(StringComparer.Ordinal)
    {
        // Miks Harmonize: on Miks, and on the ally too when cast on one.
        "Buff_Iris_Harmonize_Empower",
    };

    private readonly IReplayEventSink _inner;
    private readonly ValorantActorDirectory _actors;
    private readonly Dictionary<uint, int> _charges = [];
    private readonly List<(ActorSpawned Spawned, ValorantAbilityObject Object)> _pending = [];
    private readonly List<ValorantUtilityUsed> _unowned = [];
    private readonly List<(float Time, ValorantAbility Ability, ValorantActorRef Caster)> _recentCasters = [];
    private readonly Dictionary<(string Caster, ValorantAbility Ability), float> _lastEffectUse = [];

    public ValorantUtilityEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _actors = new ValorantActorDirectory(netGuidCache);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        // Frame-level events (PacketId -1) can arrive between a packet's events; they do not end the packet.
        if (_pending.Count > 0 && replayEvent.PacketId >= 0 &&
            (replayEvent.PacketId != _pending[0].Spawned.PacketId || replayEvent.TimeSeconds != _pending[0].Spawned.TimeSeconds))
        {
            Flush();
        }

        ExpireUnowned(replayEvent.TimeSeconds);
        _actors.Observe(replayEvent);
        _inner.Emit(replayEvent);
        if (replayEvent is ExportGroupReceived export)
        {
            // Sparse deltas: a purchase-limit or signature-progress update may omit the count.
            int? amount = export.Payload switch
            {
                EquipmentChargeComponentDescriptor c when c.HasDecoded(nameof(c.AuthResourceAmount)) => c.AuthResourceAmount,
                SignatureAbilityResourceComponentDescriptor c when c.HasDecoded(nameof(c.AuthResourceAmount)) => c.AuthResourceAmount,
                _ => null,
            };
            if (amount is int count && ValorantAbilities.Find(_actors.GetClassName(export.ActorNetGuid)) is { } ability)
            {
                int? previous = _charges.TryGetValue(export.ActorNetGuid, out var last) ? last : null;
                if (previous != count)
                {
                    _charges[export.ActorNetGuid] = count;
                    _inner.Emit(new ValorantAbilityChargesChanged(export.TimeSeconds, export.PacketId,
                        _actors.Describe(export.ActorNetGuid), ability, previous, count));
                }
            }
        }

        if (replayEvent is ActorSpawned spawned &&
            ValorantAbilities.FindObject(_actors.GetClassName(spawned.ActorNetGuid)) is { Role: ValorantAbilityObjectRole.Cast } utility)
        {
            _pending.Add((spawned, utility));
        }
        else if (replayEvent is ValorantGameplayEffectStarted started)
        {
            OnEffectStarted(started);
        }
    }

    /// <summary>Emits uses still waiting for the end of their packet or for their caster.</summary>
    public void Complete()
    {
        Flush();
        foreach (var used in _unowned)
        {
            _inner.Emit(used);
        }

        _unowned.Clear();
    }

    private void Flush()
    {
        foreach (var (spawned, utility) in _pending)
        {
            var used = new ValorantUtilityUsed(
                spawned.TimeSeconds,
                spawned.PacketId,
                _actors.Describe(spawned.ActorNetGuid),
                utility.Ability,
                utility.Note,
                spawned.Location);
            if (used.Utility.Subject is not null)
            {
                _inner.Emit(used);
            }
            else if (FindCaster(used) is { } caster)
            {
                _inner.Emit(WithCaster(used, caster));
            }
            else
            {
                _unowned.Add(used);
            }
        }

        _pending.Clear();
    }

    private void OnEffectStarted(ValorantGameplayEffectStarted started)
    {
        var effect = started.Effect;
        if (effect is not { Ability: { } ability, Instigator: { Subject: { } subject } caster })
        {
            return;
        }

        _recentCasters.RemoveAll(entry => started.TimeSeconds - entry.Time > CastMatchSeconds);
        _recentCasters.Add((started.TimeSeconds, ability, caster));

        var waiting = _unowned.FindIndex(used => used.Ability == ability);
        if (waiting >= 0)
        {
            _inner.Emit(WithCaster(_unowned[waiting], caster));
            _unowned.RemoveAt(waiting);
        }

        if (UseEffects.Contains(effect.EffectName) &&
            !(_lastEffectUse.TryGetValue((subject, ability), out var last) && started.TimeSeconds - last <= SameUseSeconds))
        {
            _lastEffectUse[(subject, ability)] = started.TimeSeconds;
            _inner.Emit(new ValorantUtilityUsed(started.TimeSeconds, started.PacketId, caster, ability, null, null));
        }
    }

    private ValorantActorRef? FindCaster(ValorantUtilityUsed used) => _recentCasters
        .Where(entry => entry.Ability == used.Ability && Math.Abs(entry.Time - used.TimeSeconds) <= CastMatchSeconds)
        .OrderBy(entry => Math.Abs(entry.Time - used.TimeSeconds))
        .Select(entry => entry.Caster)
        .FirstOrDefault();

    private void ExpireUnowned(float now)
    {
        for (var i = 0; i < _unowned.Count; i++)
        {
            if (now - _unowned[i].TimeSeconds > CastMatchSeconds)
            {
                _inner.Emit(_unowned[i]);
                _unowned.RemoveAt(i--);
            }
        }
    }

    private static ValorantUtilityUsed WithCaster(ValorantUtilityUsed used, ValorantActorRef caster) => used with
    {
        Utility = used.Utility with
        {
            Agent = used.Utility.Agent ?? caster.Agent,
            PlayerCharacterNetGuid = caster.IsPlayerCharacter ? caster.ActorNetGuid : caster.PlayerCharacterNetGuid,
            PlayerStateNetGuid = caster.PlayerStateNetGuid,
            Subject = caster.Subject,
        },
    };
}
