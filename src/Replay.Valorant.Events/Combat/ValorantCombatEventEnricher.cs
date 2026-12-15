using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Abilities;
using Replay.Valorant.AbilitySystem;
using Replay.Valorant.Combat;
using Replay.Valorant.Descriptors;
using Replay.Valorant.Events.Economy;
using Replay.Valorant.Events.Rounds;

namespace Replay.Valorant.Events.Combat;

/// <summary>
/// Turns <c>MulticastNotifyDamage_Base</c> / <c>_Point</c> RPCs into <see cref="ValorantDamageDealt"/> for every
/// damageable actor and <see cref="ValorantKill"/> for agent deaths, with attackers and assisters resolved to players.
/// Also emits <see cref="ValorantMapObjectBroken"/> when a breakable map object loses its last health, tracks every
/// agent's health and armor (<see cref="ValorantVitals"/>) and groups hits between two agents into
/// <see cref="ValorantDuel"/>s.
/// </summary>
internal sealed class ValorantCombatEventEnricher : IReplayEventSink
{
    private readonly IReplayEventSink _inner;
    private readonly ValorantActorDirectory _actors;
    private readonly ValorantWeaponTracker _weapons;
    private readonly HashSet<uint> _brokenMapObjects = [];
    private readonly ValorantVitalsTracker _vitals = new();
    private readonly ValorantDuelTracker _duels;

    /// <summary>The game's Regen Shield refill effect, by target and FastArray id while it runs.</summary>
    private const string RegenShieldRefillEffect = "Buff_PlasmaArmor_Regening";
    private readonly HashSet<(uint Target, int Id)> _refills = [];

    public ValorantCombatEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _actors = new ValorantActorDirectory(netGuidCache);
        _weapons = new ValorantWeaponTracker(inner, _actors);
        _duels = new ValorantDuelTracker(_vitals.Current);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        _inner.Emit(replayEvent);
        _actors.Observe(replayEvent);
        _weapons.Observe(replayEvent);
        _vitals.SetTime(replayEvent.TimeSeconds);
        if (_duels.HasOpen)
        {
            EmitAll(_duels.Expire(replayEvent.TimeSeconds, replayEvent.PacketId));
        }

        switch (replayEvent)
        {
            case ValorantRoundPhaseChanged { Phase: ValorantRoundPhase.BuyPhaseStarted or ValorantRoundPhase.RoundEnded } phase:
                EmitAll(_duels.CloseAll(phase.PacketId));
                if (phase.Phase == ValorantRoundPhase.BuyPhaseStarted)
                {
                    _brokenMapObjects.Clear();
                }

                return;
            case ValorantPlayerLoadout { Player.PlayerCharacterNetGuid: { } character } loadout:
                _vitals.OnLoadout(character, loadout.Armor);
                return;
            case ExportGroupReceived { Payload: AresAbilitySystemComponentDescriptor { ActiveGameplayEffects: ActiveGameplayEffectsDelta delta } } export:
                OnEffects(export.ActorNetGuid, export.TimeSeconds, delta);
                return;
            case RpcReceived { FunctionName: ActiveGameplayEffectsDecoder.FieldName, Payload: ActiveGameplayEffectsDelta delta } effectsRpc:
                OnEffects(effectsRpc.ActorNetGuid, effectsRpc.TimeSeconds, delta);
                return;
            case RpcReceived { WasDecoded: true, Payload: MulticastSectionLifeChangeParameters life } lifeRpc:
                _vitals.Apply(lifeRpc.ActorNetGuid, Changes(life.LifeChanges?.OfType<object>().Select(Entry)), isHit: false);
                return;
            case RpcReceived { WasDecoded: true, Payload: MulticastNotifyHealParameters heal } healRpc:
                _vitals.Apply(healRpc.ActorNetGuid, Changes(heal.LifeChanges?.OfType<object>().Select(Entry)), isHit: false);
                return;
            case RpcReceived { WasDecoded: true, Payload: MulticastNotifyOverhealDecayParameters decay } decayRpc:
                _vitals.Apply(decayRpc.ActorNetGuid, Changes(decay.LifeChanges?.OfType<object>().Select(Entry)), isHit: false);
                return;
        }

        if (replayEvent is not RpcReceived { WasDecoded: true } rpc)
        {
            return;
        }

        var hit = rpc.Payload switch
        {
            MulticastNotifyDamagePointParameters point => Read(point, point.AssistsList, isPoint: true),
            MulticastNotifyDamageBaseParameters area => Read(area, area.AssistsList, isPoint: false),
            _ => null,
        };
        if (hit is null)
        {
            return;
        }

        var sections = Changes(hit.LifeChanges?.OfType<object>().Select(Entry));
        var victim = _actors.Describe(rpc.ActorNetGuid);
        var isAgent = victim.IsPlayerCharacter && !(victim.ClassName?.Contains("PostDeath", StringComparison.Ordinal) ?? false);
        // A hit lists every section only when it reaches health; one soaked by temporary health lists only that pool,
        // so the other pools come from the tracker.
        var before = ValorantSectionChange.Sum(sections, before: true) ??
                     (isAgent ? ValorantSectionChange.Overlay(_vitals.Current(victim.ActorNetGuid), sections, before: true) : null);
        if (sections.Count > 0)
        {
            _vitals.Apply(victim.ActorNetGuid, sections, isHit: true);
        }

        var after = ValorantSectionChange.Sum(sections, before: false) ??
                    (isAgent ? ValorantSectionChange.Overlay(_vitals.Current(victim.ActorNetGuid), sections, before: false) : null);
        var damage = new ValorantDamageDealt(
            rpc.TimeSeconds,
            rpc.PacketId,
            victim,
            hit.AttackerPawn is { } pawn ? _actors.Describe(pawn) : null,
            hit.Parameters.DamageDealt,
            hit.Parameters.DamageTaken,
            hit.IsPoint ? hit.Parameters.RegionalDamage : null,
            hit.Parameters.DamageKilledTarget,
            hit.Parameters.EquippableUsed is { NetGuid: > 0 } equippable ? equippable : null,
            hit.Parameters.DamageType is { NetGuid: > 0 } damageType ? damageType : null,
            hit.IsPoint,
            Source(hit.Parameters),
            before,
            after);
        if (isAgent && damage.Attacker?.PlayerCharacterNetGuid is { } attacker && attacker != victim.ActorNetGuid)
        {
            _duels.OnHit(damage, _actors.Describe(attacker), victim);
        }

        _inner.Emit(damage);
        if (damage.Victim.IsMapObject)
        {
            OnMapObjectHit(damage);
            return;
        }

        // Clove's post-death form (Smonk_PostDeath_PC) is also "killed", for 0 damage by herself, when it expires.
        // That is not a kill; it stays visible as a ValorantDamageDealt.
        if (!damage.Killed || !isAgent)
        {
            return;
        }

        var assists = (hit.Assists ?? [])
            .Where(assist => assist?.Assister is { NetGuid: > 0 })
            .Select(assist => new ValorantKillAssist(
                _actors.DescribePlayerState(assist!.Assister!.Value.NetGuid),
                assist.AssistType,
                assist.AssistingEquippableClass is { NetGuid: > 0 } equippable ? equippable : null))
            .ToArray();
        var killerCharacter = damage.Attacker?.PlayerCharacterNetGuid;
        var kill = new ValorantKill(
            rpc.TimeSeconds,
            rpc.PacketId,
            damage.Victim,
            damage.Attacker,
            hit.Parameters.KillCreditPlayerState.NetGuid is > 0 and var credit ? (uint?)credit : null,
            assists,
            damage,
            killerCharacter is { } k && k != damage.Victim.ActorNetGuid ? _vitals.Current(k) : null);
        _inner.Emit(kill);
        EmitAll(_duels.OnDeath(damage.Victim.ActorNetGuid, kill, rpc.PacketId));
    }

    /// <summary>Closes the duels still open when the replay ends.</summary>
    public void Complete() => EmitAll(_duels.CloseAll(0));

    /// <summary>Starts and ends Regen Shield refills from the agent's gameplay effects.</summary>
    private void OnEffects(uint target, float timeSeconds, ActiveGameplayEffectsDelta delta)
    {
        foreach (var id in delta.RemovedIds)
        {
            if (_refills.Remove((target, id)))
            {
                _vitals.EndRefill(target, timeSeconds);
            }
        }

        foreach (var update in delta.Updates)
        {
            var key = (target, update.ReplicationId);
            if (update.EffectName == RegenShieldRefillEffect)
            {
                if (_refills.Add(key))
                {
                    _vitals.StartRefill(target, timeSeconds);
                }
            }
            else if (update.EffectName is not null && _refills.Remove(key))
            {
                _vitals.EndRefill(target, timeSeconds); // the id now holds another effect
            }
        }
    }

    private static (NetObjectReference Component, float Result, float Delta) Entry(object change) => change switch
    {
        DamageLifeChangeEvent d => (d.ChangedComponent, d.LifeResult, d.DeltaLife),
        SectionLifeChangeEvent l => (l.ChangedComponent, l.LifeResult, l.DeltaLife),
        HealLifeChangeEvent h => (h.ChangedComponent, h.LifeResult, h.DeltaLife),
        _ => default,
    };

    private void EmitAll(IReadOnlyList<ReplayEvent> events)
    {
        foreach (var replayEvent in events)
        {
            _inner.Emit(replayEvent);
        }
    }

    /// <summary>Section values of a damage, heal or life-change RPC, for agent pools the tracker knows.</summary>
    private List<ValorantSectionChange> Changes(IEnumerable<(NetObjectReference Component, float Result, float Delta)>? entries) =>
        (entries ?? [])
        .Where(entry => entry.Component.NetGuid > 0)
        .Select(entry => (entry, pool: ValorantSectionChange.PoolOf(_actors.GetClassName(entry.Component))))
        .Where(x => x.pool is not null)
        .Select(x => new ValorantSectionChange(x.entry.Component.NetGuid, x.pool!.Value, x.entry.Result - x.entry.Delta, x.entry.Result))
        .ToList();

    /// <summary>
    /// The damage icon (a <c>DmgType_*</c> class, 13.10+) names guns and abilities; older releases and hits without
    /// one fall back to the equippable actor's class (a gun or ability gun) and then the damage causer's class
    /// (an ability actor). Neither fallback is used when the icon is <c>DmgType_Instant</c> or the engine default.
    /// </summary>
    private ValorantDamageSource? Source(DamageFields hit)
    {
        var icon = _actors.GetClassName(hit.DamageIcon);
        if (ValorantDamageSources.FromDamageType(icon) is { } named)
        {
            return named;
        }

        if (icon is not null)
        {
            return null;
        }

        foreach (var className in new[] { _actors.GetClassName(hit.EquippableUsed), _actors.GetClassName(hit.DamageCauser) })
        {
            if (className is null)
            {
                continue;
            }

            if (ValorantEquippableResolver.TryResolve(0, ["Default__" + className + "_C"], out var gun) && gun.Name is { } gunName)
            {
                return new ValorantDamageSource(gunName, gun.Category switch
                {
                    ValorantEquippableCategory.Melee => ValorantDamageSourceKind.Melee,
                    ValorantEquippableCategory.Ability => ValorantDamageSourceKind.Ability,
                    _ => ValorantDamageSourceKind.Gun,
                }, gun.Category == ValorantEquippableCategory.Ability ? ValorantAbilities.Find(className) : null);
            }

            if (ValorantAbilities.Find(className) is { } ability)
            {
                return new ValorantDamageSource(ability.Name, ValorantDamageSourceKind.Ability, ability);
            }
        }

        return null;
    }

    /// <summary>Health removed below the damage dealt means the hit took the object's last health.</summary>
    private void OnMapObjectHit(ValorantDamageDealt hit)
    {
        var target = hit.Victim.ActorNetGuid;
        if (hit.DamageTaken <= 0)
        {
            return; // indestructible (doors, switches hit by the spike) or already broken
        }

        if (hit.DamageTaken >= hit.DamageDealt - 0.01f)
        {
            _brokenMapObjects.Remove(target); // took full damage, so it is standing (again)
            return;
        }

        if (_brokenMapObjects.Add(target))
        {
            _inner.Emit(new ValorantMapObjectBroken(hit.TimeSeconds, hit.PacketId, hit.Victim, hit.Attacker, hit));
        }
    }

    private static Hit Read<T>(DamageParameters<T> parameters, DamageAssist?[]? assists, bool isPoint)
        where T : DamageParameters<T> =>
        new(new DamageFields(
                parameters.DamageDealt,
                parameters.DamageTaken,
                parameters.DamageKilledTarget,
                parameters.EquippableUsed,
                parameters.DamageType,
                parameters.KillCreditPlayerState,
                parameters.RegionalDamage,
                parameters.DamageIcon,
                parameters.DamageCauser),
            parameters.LifeChangeEvents,
            assists,
            isPoint,
            parameters.EventInstigatorPawn.NetGuid is > 0 and var pawn ? (uint?)pawn : null);

    private sealed record Hit(DamageFields Parameters, DamageLifeChangeEvent?[]? LifeChanges, DamageAssist?[]? Assists, bool IsPoint, uint? AttackerPawn);

    /// <summary>The fields shared by both damage RPC parameter types.</summary>
    private sealed record DamageFields(
        float DamageDealt,
        float DamageTaken,
        bool DamageKilledTarget,
        NetObjectReference? EquippableUsed,
        NetObjectReference DamageType,
        NetObjectReference KillCreditPlayerState,
        EAresRegionalDamage? RegionalDamage,
        NetObjectReference? DamageIcon,
        NetObjectReference DamageCauser);
}
