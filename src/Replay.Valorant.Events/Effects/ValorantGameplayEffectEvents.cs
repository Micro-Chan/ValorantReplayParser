using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Abilities;

namespace Replay.Valorant.Events.Effects;

/// <summary>What a gameplay effect means, where that meaning has been verified against the replay viewer.</summary>
public enum ValorantGameplayEffectKind
{
    /// <summary>Not yet classified; use <see cref="ValorantGameplayEffect.EffectName"/>.</summary>
    Other,

    /// <summary>
    /// <c>Buff_Assist_*</c>: the target is affected by someone's utility (inside an enemy smoke, flashed, or healed by an
    /// ally's Regrowth). A kill on or by the target while it is active credits the utility's owner with an assist.
    /// </summary>
    AssistEligible,

    /// <summary>
    /// <c>Buff_AssistTail_*</c>: the grace window after leaving enemy utility during which a kill still credits an
    /// assist (2 s for smokes).
    /// </summary>
    AssistGraceWindow,

    /// <summary><c>BombInteractionBuff</c>: the target is holding the spike plant key. A full plant takes 4 s.</summary>
    SpikePlantInteraction,

    /// <summary>
    /// <c>Buff_InteractionFreeze</c>: the target is holding the interact key, e.g. defusing (3.5 s saves half, 7 s from
    /// zero is a full defuse) or taking an ult orb (holds of 2.0 s, before any plant).
    /// </summary>
    Interaction,
}

/// <summary>Why an effect stopped.</summary>
public enum ValorantGameplayEffectEndReason
{
    /// <summary>The server removed the effect.</summary>
    Removed,

    /// <summary>The effect was removed at the same moment as a round transition, e.g. a plant cut off by round end.</summary>
    RoundTransition,

    /// <summary>The target actor was destroyed or closed while the effect was active.</summary>
    TargetClosed,

    /// <summary>The replay ended while the effect was active.</summary>
    ReplayEnded,
}

/// <summary>One gameplay effect (buff or debuff) on one actor.</summary>
/// <param name="ReplicationId">FastArray id of the effect on its target; unique per target while active.</param>
/// <param name="EffectName">Effect asset name, e.g. <c>Buff_BountyHunter_E_LeaveTrail</c>.</param>
/// <param name="Kind">Verified meaning, or <see cref="ValorantGameplayEffectKind.Other"/>.</param>
/// <param name="AssistCategory">For assist effects, the utility category from the name, e.g. <c>Smoke_Smonk</c> or <c>Slow</c>.</param>
/// <param name="Target">Who the effect is on.</param>
/// <param name="Instigator">The character responsible for it, when the effect context named one.</param>
/// <param name="EffectCauser">The actor that applied it (smoke, projectile, Prowler), when named.</param>
/// <param name="SourceObject">The ability or weapon it came from, when named.</param>
/// <param name="DeclaredDuration">Duration the effect declared in seconds; -1 means until removed.</param>
/// <param name="StackCount">Stack count, when sent.</param>
/// <param name="ContextFlag">Unidentified 0/1 value from the effect context.</param>
/// <param name="StartedAtSeconds">Replay time the effect was first seen.</param>
/// <param name="TargetWasDead">
/// True when the target had already been killed this round, e.g. a body lying in a smoke. Not a real gameplay effect.
/// </param>
/// <param name="Ability">
/// The agent ability behind the effect, from <paramref name="SourceObject"/> or <paramref name="EffectCauser"/>; null
/// for weapons, the spike and effects with no source.
/// </param>
/// <param name="Info">The confirmed meaning of <paramref name="EffectName"/>, or null when not yet tagged.</param>
public sealed record ValorantGameplayEffect(
    int ReplicationId,
    string EffectName,
    ValorantGameplayEffectKind Kind,
    string? AssistCategory,
    ValorantActorRef Target,
    ValorantActorRef? Instigator,
    NetObjectReference? EffectCauser,
    NetObjectReference? SourceObject,
    float? DeclaredDuration,
    int? StackCount,
    uint? ContextFlag,
    float StartedAtSeconds,
    bool TargetWasDead,
    ValorantAbility? Ability = null,
    ValorantEffectInfo? Info = null);

/// <summary>A gameplay effect was applied to an actor.</summary>
public sealed record ValorantGameplayEffectStarted(float TimeSeconds, int PacketId, ValorantGameplayEffect Effect)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>An active effect was re-sent, e.g. its duration was refreshed or its stack count changed.</summary>
public sealed record ValorantGameplayEffectRefreshed(
    float TimeSeconds,
    int PacketId,
    ValorantGameplayEffect Effect,
    int RefreshCount)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>A gameplay effect stopped.</summary>
/// <param name="TimeSeconds">Replay time the effect stopped.</param>
/// <param name="PacketId">Packet the removal arrived in.</param>
/// <param name="Effect">The effect as last seen.</param>
/// <param name="ActiveSeconds">Replay time between start and end.</param>
/// <param name="RefreshCount">How many times the effect was re-sent while active.</param>
/// <param name="Reason">Why it stopped.</param>
public sealed record ValorantGameplayEffectEnded(
    float TimeSeconds,
    int PacketId,
    ValorantGameplayEffect Effect,
    float ActiveSeconds,
    int RefreshCount,
    ValorantGameplayEffectEndReason Reason)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>
/// The spike was planted: the spike actor appeared shortly after a plant interaction finished.
/// </summary>
/// <param name="TimeSeconds">Replay time the spike actor appeared.</param>
/// <param name="PacketId">Packet the spike actor arrived in.</param>
/// <param name="SpikeActorNetGuid">The planted spike actor.</param>
/// <param name="Location">Where the spike was planted.</param>
/// <param name="Planter">The player whose plant interaction finished just before; null when none was seen.</param>
/// <param name="InteractionSeconds">How long the planter held the interaction.</param>
public sealed record ValorantSpikePlanted(
    float TimeSeconds,
    int PacketId,
    uint SpikeActorNetGuid,
    Replay.Models.Unreal.FVector? Location,
    ValorantActorRef? Planter,
    float? InteractionSeconds)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>
/// A player took an ult orb: a 2.0 s interact hold ended as the orb actor closed. Orbs nobody takes close at round end
/// without one.
/// </summary>
/// <param name="TimeSeconds">Replay time the orb was taken.</param>
/// <param name="PacketId">Packet of whichever arrived last, the hold's end or the orb's close.</param>
/// <param name="Player">Who took it.</param>
/// <param name="OrbActorNetGuid">The orb actor.</param>
/// <param name="Location">Where the orb was.</param>
/// <param name="HoldSeconds">How long the interact key was held.</param>
public sealed record ValorantUltOrbTaken(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Player,
    uint OrbActorNetGuid,
    Replay.Models.Unreal.FVector? Location,
    float HoldSeconds)
    : ReplayEvent(TimeSeconds, PacketId);
