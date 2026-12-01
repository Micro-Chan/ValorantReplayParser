using Replay.Models.Events;
using Replay.Models.Net;

namespace Replay.Valorant.Events.Effects;

/// <summary>What a gameplay effect means, where that meaning has been verified against the replay viewer.</summary>
public enum ValorantGameplayEffectKind
{
    /// <summary>Not yet classified; use <see cref="ValorantGameplayEffect.EffectName"/>.</summary>
    Other,

    /// <summary>
    /// <c>Buff_Assist_*</c>: the target is inside enemy utility. A kill on the target while it is active credits the
    /// utility's owner with an assist.
    /// </summary>
    AssistEligible,

    /// <summary>
    /// <c>Buff_AssistTail_*</c>: the grace window after leaving enemy utility during which a kill still credits an
    /// assist (2 s for smokes).
    /// </summary>
    AssistGraceWindow,

    /// <summary><c>BombInteractionBuff</c>: the target is holding the spike plant key. A full plant takes 4 s.</summary>
    SpikePlantInteraction,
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

/// <summary>An actor involved in a gameplay effect, resolved to its player where possible.</summary>
/// <param name="ActorNetGuid">The actor's NetGUID.</param>
/// <param name="ClassName">Short archetype name, e.g. <c>BountyHunter_PC</c> or <c>Pawn_BountyHunter_4_WolfHound</c>.</param>
/// <param name="Agent">Agent display name the actor belongs to, e.g. <c>Fade</c>, when its name reveals it.</param>
/// <param name="IsPlayerCharacter">True for an agent body; false for Prowlers, Boom Bots, cameras and similar.</param>
/// <param name="PlayerCharacterNetGuid">
/// The agent body responsible: the actor itself for a player character, otherwise its owning character when known.
/// </param>
/// <param name="PlayerStateNetGuid">The responsible player's state, when known.</param>
/// <param name="Subject">The responsible player's PUUID, when known.</param>
public sealed record ValorantEffectActor(
    uint ActorNetGuid,
    string? ClassName,
    string? Agent,
    bool IsPlayerCharacter,
    uint? PlayerCharacterNetGuid,
    uint? PlayerStateNetGuid,
    string? Subject);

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
public sealed record ValorantGameplayEffect(
    int ReplicationId,
    string EffectName,
    ValorantGameplayEffectKind Kind,
    string? AssistCategory,
    ValorantEffectActor Target,
    ValorantEffectActor? Instigator,
    NetObjectReference? EffectCauser,
    NetObjectReference? SourceObject,
    float? DeclaredDuration,
    int? StackCount,
    uint? ContextFlag,
    float StartedAtSeconds);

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
    ValorantEffectActor? Planter,
    float? InteractionSeconds)
    : ReplayEvent(TimeSeconds, PacketId);
