using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Abilities;
using Replay.Valorant.Combat;
using Replay.Valorant.Events.Rounds;

namespace Replay.Valorant.Events.Combat;

/// <summary>
/// Turns <c>MulticastNotifyDamage_Base</c> / <c>_Point</c> RPCs into <see cref="ValorantDamageDealt"/> for every
/// damageable actor and <see cref="ValorantKill"/> for agent deaths, with attackers and assisters resolved to players.
/// Also emits <see cref="ValorantMapObjectBroken"/> when a breakable map object loses its last health.
/// </summary>
internal sealed class ValorantCombatEventEnricher : IReplayEventSink
{
    private readonly IReplayEventSink _inner;
    private readonly ValorantActorDirectory _actors;
    private readonly HashSet<uint> _brokenMapObjects = [];

    public ValorantCombatEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _actors = new ValorantActorDirectory(netGuidCache);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        _inner.Emit(replayEvent);
        _actors.Observe(replayEvent);
        if (replayEvent is ValorantRoundPhaseChanged { Phase: ValorantRoundPhase.BuyPhaseStarted })
        {
            _brokenMapObjects.Clear();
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

        var damage = new ValorantDamageDealt(
            rpc.TimeSeconds,
            rpc.PacketId,
            _actors.Describe(rpc.ActorNetGuid),
            hit.AttackerPawn is { } pawn ? _actors.Describe(pawn) : null,
            hit.Parameters.DamageDealt,
            hit.Parameters.DamageTaken,
            hit.IsPoint ? hit.Parameters.RegionalDamage : null,
            hit.Parameters.DamageKilledTarget,
            hit.Parameters.EquippableUsed is { NetGuid: > 0 } equippable ? equippable : null,
            hit.Parameters.DamageType is { NetGuid: > 0 } damageType ? damageType : null,
            hit.IsPoint,
            Source(hit.Parameters));
        _inner.Emit(damage);
        if (damage.Victim.IsMapObject)
        {
            OnMapObjectHit(damage);
            return;
        }

        // Clove's post-death form (Smonk_PostDeath_PC) is also "killed", for 0 damage by herself, when it expires.
        // That is not a kill; it stays visible as a ValorantDamageDealt.
        if (!damage.Killed || !damage.Victim.IsPlayerCharacter ||
            (damage.Victim.ClassName?.Contains("PostDeath", StringComparison.Ordinal) ?? false))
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
        _inner.Emit(new ValorantKill(
            rpc.TimeSeconds,
            rpc.PacketId,
            damage.Victim,
            damage.Attacker,
            hit.Parameters.KillCreditPlayerState.NetGuid is > 0 and var credit ? (uint?)credit : null,
            assists,
            damage));
    }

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
            assists,
            isPoint,
            parameters.EventInstigatorPawn.NetGuid is > 0 and var pawn ? (uint?)pawn : null);

    private sealed record Hit(DamageFields Parameters, DamageAssist?[]? Assists, bool IsPoint, uint? AttackerPawn);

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
