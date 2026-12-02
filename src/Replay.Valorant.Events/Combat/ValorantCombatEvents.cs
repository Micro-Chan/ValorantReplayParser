using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Combat;

namespace Replay.Valorant.Events.Combat;

/// <summary>One damage instance on any damageable actor: an agent, a Leer, a Boom Bot, a Cypher camera...</summary>
/// <param name="TimeSeconds">Replay time of the hit.</param>
/// <param name="PacketId">Packet the damage notification arrived in.</param>
/// <param name="Victim">What was damaged.</param>
/// <param name="Attacker">The pawn that dealt it, resolved to its player; null when the replay names none.</param>
/// <param name="DamageDealt">Raw damage of the hit before it was capped by remaining health.</param>
/// <param name="DamageTaken">Health actually removed.</param>
/// <param name="Region">Head, body or legs for point damage; null for area damage.</param>
/// <param name="Killed">True when this hit killed or destroyed the victim.</param>
/// <param name="Equippable">The weapon or ability used, when the replay names it.</param>
/// <param name="DamageType">The damage type object, when named.</param>
/// <param name="IsPointDamage">True for <c>MulticastNotifyDamage_Point</c> (bullets), false for area damage.</param>
public sealed record ValorantDamageDealt(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Victim,
    ValorantActorRef? Attacker,
    float DamageDealt,
    float DamageTaken,
    EAresRegionalDamage? Region,
    bool Killed,
    NetObjectReference? Equippable,
    NetObjectReference? DamageType,
    bool IsPointDamage)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>A player credited with an assist on a kill, as listed by the game.</summary>
/// <param name="Player">The assisting player.</param>
/// <param name="AssistType">
/// Raw assist type. Observed: 1 alongside damage assists, 10 alongside Fade's Haunt reveal. Not yet fully mapped.
/// </param>
/// <param name="AssistingEquippable">The ability or weapon credited, when named (e.g. a reveal or flash ability).</param>
public sealed record ValorantKillAssist(
    ValorantActorRef Player,
    byte? AssistType,
    NetObjectReference? AssistingEquippable);

/// <summary>An agent was killed.</summary>
/// <param name="TimeSeconds">Replay time of the killing hit.</param>
/// <param name="PacketId">Packet the killing hit arrived in.</param>
/// <param name="Victim">The killed agent.</param>
/// <param name="Killer">The killing pawn, resolved to its player; null when the replay names none.</param>
/// <param name="KillCreditPlayerStateNetGuid">The player state the game credited with the kill, when sent.</param>
/// <param name="Assists">Assisting players as credited by the game.</param>
/// <param name="FinalHit">The killing hit.</param>
public sealed record ValorantKill(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Victim,
    ValorantActorRef? Killer,
    uint? KillCreditPlayerStateNetGuid,
    IReadOnlyList<ValorantKillAssist> Assists,
    ValorantDamageDealt FinalHit)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>
/// A breakable map object (Haven Garage door panel, Summit wall switch) was broken: the hit that removed its last
/// health. The game does not flag these hits as kills; the breaking hit is the one whose health removed is capped
/// below its damage. Panels come back every round.
/// </summary>
/// <param name="TimeSeconds">Replay time of the breaking hit.</param>
/// <param name="PacketId">Packet the hit arrived in.</param>
/// <param name="MapObject">The object; <see cref="ValorantActorRef.ClassName"/> is its level actor name.</param>
/// <param name="Breaker">Who broke it, when the replay names the attacker.</param>
/// <param name="FinalHit">The breaking hit.</param>
public sealed record ValorantMapObjectBroken(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef MapObject,
    ValorantActorRef? Breaker,
    ValorantDamageDealt FinalHit)
    : ReplayEvent(TimeSeconds, PacketId);
