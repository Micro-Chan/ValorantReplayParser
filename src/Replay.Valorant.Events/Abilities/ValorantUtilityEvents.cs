using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Abilities;

namespace Replay.Valorant.Events.Abilities;

/// <summary>Explicit replicated charge count for one ability actor. Previous is unknown on first observation.
/// A change alone does not establish a cast or that the ability is ready.</summary>
public sealed record ValorantAbilityChargesChanged(
    float TimeSeconds, int PacketId, ValorantActorRef Utility, ValorantAbility Ability, int? Previous, int Remaining)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>
/// An agent used a piece of utility: the actor one use of an ability creates (thrown projectile, placed trap, smoke)
/// appeared. Emitted for every use, whether or not it later affects anyone.
/// </summary>
/// <param name="TimeSeconds">Replay time the utility actor appeared.</param>
/// <param name="PacketId">Packet the actor arrived in.</param>
/// <param name="Utility">The utility actor, resolved to the agent who used it.</param>
/// <param name="Ability">The ability used.</param>
/// <param name="Note">What the actor is, when more specific than the ability, e.g. <c>smoke cast after death</c>.</param>
/// <param name="Location">Where the actor appeared.</param>
public sealed record ValorantUtilityUsed(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Utility,
    ValorantAbility Ability,
    string? Note,
    FVector? Location)
    : ReplayEvent(TimeSeconds, PacketId);
