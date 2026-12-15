using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Abilities;

namespace Replay.Valorant.Events.Abilities;

/// <summary>Charge count for one ability actor. Previous is unknown on first observation.
/// A change alone does not establish a cast or that the ability is ready.</summary>
public sealed record ValorantAbilityChargesChanged(
    float TimeSeconds, int PacketId, ValorantActorRef Utility, ValorantAbility Ability, int? Previous, int Remaining)
    : ReplayEvent(TimeSeconds, PacketId)
{
    public bool InferredInitialZero { get; init; }
    public bool TemporaryChargeGranted { get; init; }
    public int? ChargesBoughtThisRound { get; init; }
}

/// <summary>Observed cooldown transition. A new start while active restarts the timer.
/// The game may omit its duration or stop it early.</summary>
public sealed record ValorantAbilityCooldownChanged(
    float TimeSeconds, int PacketId, ValorantActorRef Utility, ValorantAbility Ability,
    bool Active, double? DurationSeconds, bool Restarted) : ReplayEvent(TimeSeconds, PacketId);

/// <summary>Signature recharge progress, separate from spendable charges.</summary>
public sealed record ValorantSignatureProgressChanged(float TimeSeconds, int PacketId, ValorantActorRef Utility,
    ValorantAbility Ability, int Progress) : ReplayEvent(TimeSeconds, PacketId);

/// <summary>One tracked resource. Null means no corresponding observation.</summary>
public sealed record ValorantAbilityBalance(ValorantAbility Ability, uint ActorNetGuid, int? Remaining,
    bool InferredInitialZero, bool? CooldownActive, float? CooldownStartedAt, double? CooldownSeconds,
    int? SignatureProgress, double? Fuel);

public enum ValorantAbilityMoment { BarrierDrop, Death, RoundEnd }

/// <summary>Last known balances at a boundary. A charge is not a guarantee of usability.</summary>
public sealed record ValorantAbilitySnapshot(float TimeSeconds, int PacketId, ValorantActorRef Player,
    ValorantAbilityMoment Moment, IReadOnlyList<ValorantAbilityBalance> Abilities) : ReplayEvent(TimeSeconds, PacketId);

/// <summary>
/// An agent used utility, observed through a spawn, ability action state, or ability-specific effect or spend.
/// </summary>
/// <param name="TimeSeconds">Replay time of the observed action.</param>
/// <param name="PacketId">Packet carrying the action.</param>
/// <param name="Utility">The utility actor, equipment or caster, resolved to the agent who used it.</param>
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
