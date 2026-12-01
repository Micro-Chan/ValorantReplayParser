using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Combat;

namespace Replay.Valorant.Events.Combat;

/// <summary>
/// Turns <c>MulticastNotifyDamage_Base</c> / <c>_Point</c> RPCs into <see cref="ValorantDamageDealt"/> for every
/// damageable actor and <see cref="ValorantKill"/> for agent deaths, with attackers and assisters resolved to players.
/// </summary>
internal sealed class ValorantCombatEventEnricher : IReplayEventSink
{
    private readonly IReplayEventSink _inner;
    private readonly ValorantActorDirectory _actors;

    public ValorantCombatEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _actors = new ValorantActorDirectory(netGuidCache);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        _inner.Emit(replayEvent);
        _actors.Observe(replayEvent);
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
            hit.IsPoint);
        _inner.Emit(damage);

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

    private static Hit Read<T>(DamageParameters<T> parameters, DamageAssist?[]? assists, bool isPoint)
        where T : DamageParameters<T> =>
        new(new DamageFields(
                parameters.DamageDealt,
                parameters.DamageTaken,
                parameters.DamageKilledTarget,
                parameters.EquippableUsed,
                parameters.DamageType,
                parameters.KillCreditPlayerState,
                parameters.RegionalDamage),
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
        EAresRegionalDamage? RegionalDamage);
}
