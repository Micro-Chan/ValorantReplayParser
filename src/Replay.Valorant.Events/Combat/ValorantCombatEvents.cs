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
/// <param name="Source">
/// The gun, ability or cause (spike, fall), from the hit's damage icon (13.10+), else the equippable's or the damage
/// causer's class; null when the replay names none (e.g. Clove's own Not Dead Yet running out on some hits).
/// </param>
/// <param name="VictimBefore">The victim's health, armor and temporary health just before the hit, from the hit itself.</param>
/// <param name="VictimAfter">The victim's health, armor and temporary health after the hit.</param>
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
    bool IsPointDamage,
    ValorantDamageSource? Source = null,
    ValorantVitals? VictimBefore = null,
    ValorantVitals? VictimAfter = null)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>
/// What earned an assist: damage, or the kind of utility (a non-damage assist). Values are the game's own assist type,
/// mapped from the abilities credited with each in 16 matches (docs/GAME_SEMANTICS.md "Assists").
/// </summary>
public enum ValorantAssistKind
{
    /// <summary>Not sent, or a value not seen yet (8, 11, above 15).</summary>
    Unknown = 0,

    /// <summary>Damage (weapons, and damaging abilities such as Showstopper or Hunter's Fury).</summary>
    Damage = 1,

    /// <summary>Resurrected the killer (Sage).</summary>
    Resurrection = 2,

    /// <summary>Healed the killer (Regrowth).</summary>
    Heal = 3,

    /// <summary>Stimmed the killer (Stim Beacon).</summary>
    Stim = 4,

    /// <summary>Held the victim in place (Thrash, Suspension).</summary>
    Detain = 5,

    /// <summary>Blinded or nearsighted the victim (flashes, Leer, Prowler, Dizzy, Seekers, Paranoia).</summary>
    Blind = 6,

    /// <summary>Concussed the victim (Relay Bolt, Trailblazer, Hush's pull).</summary>
    Concuss = 7,

    /// <summary>Decayed the victim (Meddle).</summary>
    Decay = 9,

    /// <summary>Revealed the victim (Haunt, Recon Bolt, Nightfall, Neural Theft, Spycam, Owl Drone).</summary>
    Reveal = 10,

    /// <summary>Slowed the victim (Razorvine, Trademark, Cyber Cage).</summary>
    Slow = 12,

    /// <summary>Suppressed the victim (KAY/O).</summary>
    Suppression = 13,

    /// <summary>Smoked the victim (Ruse, Dark Cover, Cloudburst, Sky Smoke).</summary>
    Smoke = 14,

    /// <summary>Vyse Steel Garden or Shear; meaning not settled.</summary>
    VyseDisarmOrWall = 15,
}

/// <summary>A player credited with an assist on a kill, as listed by the game.</summary>
/// <param name="Player">The assisting player.</param>
/// <param name="AssistType">Raw assist type; read it through <see cref="Kind"/>.</param>
/// <param name="AssistingEquippable">The ability or weapon credited, when named (e.g. a reveal or flash ability).</param>
public sealed record ValorantKillAssist(
    ValorantActorRef Player,
    byte? AssistType,
    NetObjectReference? AssistingEquippable)
{
    /// <summary>What earned the assist: damage, or the kind of utility.</summary>
    public ValorantAssistKind Kind => AssistType is { } type && Enum.IsDefined(typeof(ValorantAssistKind), (int)type)
        ? (ValorantAssistKind)type
        : ValorantAssistKind.Unknown;
}

/// <summary>An agent was killed.</summary>
/// <param name="TimeSeconds">Replay time of the killing hit.</param>
/// <param name="PacketId">Packet the killing hit arrived in.</param>
/// <param name="Victim">The killed agent.</param>
/// <param name="Killer">The killing pawn, resolved to its player; null when the replay names none.</param>
/// <param name="KillCreditPlayerStateNetGuid">The player state the game credited with the kill, when sent.</param>
/// <param name="Assists">Assisting players as credited by the game.</param>
/// <param name="FinalHit">The killing hit.</param>
/// <param name="KillerVitals">The killer's health, armor and temporary health at the kill; null for self-kills and unknown killers.</param>
public sealed record ValorantKill(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Victim,
    ValorantActorRef? Killer,
    uint? KillCreditPlayerStateNetGuid,
    IReadOnlyList<ValorantKillAssist> Assists,
    ValorantDamageDealt FinalHit,
    ValorantVitals? KillerVitals = null)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>One player's part in a <see cref="ValorantDuel"/>.</summary>
/// <param name="Player">The agent.</param>
/// <param name="Hits">Hits this player landed on the other (guns and abilities).</param>
/// <param name="Headshots">Of those, hits to the head.</param>
/// <param name="Damage">Health and armor this player removed from the other.</param>
/// <param name="Sources">Guns and abilities this player hit with, in first-use order (labels such as <c>Vandal</c>, <c>Shock Bolt (Q)</c>).</param>
/// <param name="Start">Health, armor and temporary health when the duel started (before the first hit this player took).</param>
/// <param name="End">Health, armor and temporary health after the duel's last hit; zero health when the player died.</param>
/// <param name="Died">True when this player died as the duel ended (to the other, or to someone else).</param>
public sealed record ValorantDuelSide(
    ValorantActorRef Player,
    int Hits,
    int Headshots,
    float Damage,
    IReadOnlyList<string> Sources,
    ValorantVitals Start,
    ValorantVitals End,
    bool Died);

/// <summary>
/// The damage two agents dealt each other in one exchange: hits between them with no gap over
/// <see cref="GapSeconds"/>, ended by that gap, a death of either, or the round ending. Emitted when it ends.
/// </summary>
/// <param name="TimeSeconds">Replay time the duel ended (its last hit, or the death).</param>
/// <param name="PacketId">Packet of the event that closed it.</param>
/// <param name="StartSeconds">Replay time of the first hit.</param>
/// <param name="Opener">The side that landed the first hit.</param>
/// <param name="Other">The other side; it may have landed no hits.</param>
/// <param name="Kill">The kill that ended it, when one of the two killed the other.</param>
public sealed record ValorantDuel(
    float TimeSeconds,
    int PacketId,
    float StartSeconds,
    ValorantDuelSide Opener,
    ValorantDuelSide Other,
    ValorantKill? Kill)
    : ReplayEvent(TimeSeconds, PacketId)
{
    /// <summary>Longest pause between hits inside one duel.</summary>
    public const float GapSeconds = 3;

    /// <summary>The side that died, if either did.</summary>
    public ValorantDuelSide? Loser => Opener.Died ? Opener : Other.Died ? Other : null;
}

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
