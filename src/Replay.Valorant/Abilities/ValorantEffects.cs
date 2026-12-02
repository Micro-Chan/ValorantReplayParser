namespace Replay.Valorant.Abilities;

/// <summary>What kind of thing a gameplay effect is.</summary>
public enum ValorantEffectCategory
{
    /// <summary>Concussed / stunned.</summary>
    Stun,

    /// <summary>Movement slowed or held (Razorvine, Trapwire tether, Seeker hit).</summary>
    Slow,

    /// <summary>Vision limited (Prowler, Leer, Seeker hit).</summary>
    Nearsight,

    /// <summary>Position revealed to the enemy (Haunt, trails).</summary>
    Reveal,

    /// <summary>Health restored.</summary>
    Heal,

    /// <summary>Temporary health above 100.</summary>
    Overheal,

    /// <summary>Faster movement.</summary>
    Haste,

    /// <summary>Taking damage over time (burning in a molly).</summary>
    DamageOverTime,

    /// <summary>An ability is active on its owner (Empress, Not Dead Yet, looking through a camera).</summary>
    AbilityState,

    /// <summary>A state worth knowing that is neither a debuff nor a buff (holds an ult, used a teleporter).</summary>
    Status,

    /// <summary>Engine bookkeeping or a property of a utility actor; no coaching value on its own.</summary>
    Internal,
}

/// <summary>The meaning of one gameplay effect, as confirmed with the user (see docs/GAME_SEMANTICS.md).</summary>
/// <param name="EffectName">Effect asset name, e.g. <c>Buff_Global_Concuss</c>.</param>
/// <param name="Category">What kind of effect it is.</param>
/// <param name="Label">Short meaning for timelines, e.g. "concussed".</param>
public sealed record ValorantEffectInfo(string EffectName, ValorantEffectCategory Category, string Label);

/// <summary>Lookup of confirmed gameplay effect meanings by effect asset name.</summary>
public static class ValorantEffects
{
    private static readonly Dictionary<string, ValorantEffectInfo> ByName = Build()
        .ToDictionary(info => info.EffectName, StringComparer.Ordinal);

    /// <summary>Every known effect.</summary>
    public static IReadOnlyCollection<ValorantEffectInfo> All => ByName.Values;

    /// <summary>The meaning of an effect, or null when it has not been confirmed yet.</summary>
    public static ValorantEffectInfo? Find(string? effectName) =>
        effectName is not null && ByName.TryGetValue(effectName, out var info) ? info : null;

    private static IEnumerable<ValorantEffectInfo> Build()
    {
        static ValorantEffectInfo E(string name, ValorantEffectCategory category, string label) => new(name, category, label);
        const ValorantEffectCategory Stun = ValorantEffectCategory.Stun, Slow = ValorantEffectCategory.Slow,
            Nearsight = ValorantEffectCategory.Nearsight, Reveal = ValorantEffectCategory.Reveal,
            Heal = ValorantEffectCategory.Heal, Overheal = ValorantEffectCategory.Overheal,
            Haste = ValorantEffectCategory.Haste, Burn = ValorantEffectCategory.DamageOverTime, Ability = ValorantEffectCategory.AbilityState,
            Status = ValorantEffectCategory.Status, Internal = ValorantEffectCategory.Internal;

        // Shared
        yield return E("Buff_Global_Concuss", Stun, "concussed");
        yield return E("Buff_Global_MapRevealed", Reveal, "revealed on the map");
        yield return E("Buff_Global_PossessingOtherActor", Ability, "controlling a remote actor (camera, drone, dog)");
        yield return E("Buff_Global_BlockUsables", Internal, "cannot use abilities");
        yield return E("Buff_Global_NoAllyDamage", Internal, "utility immune to its own team");
        yield return E("Buff_CannotPickupWeapons", Internal, "utility cannot pick up weapons");
        yield return E("Buff_Overheal_Overhealing", Overheal, "overheal being applied");
        yield return E("Buff_Overheal_Sustain", Overheal, "overheal held before draining");
        yield return E("Buff_Overheal_Healing", Heal, "healing over time");
        yield return E("Buff_TeleportSickness", Status, "just used a map teleporter");
        yield return E("Buff_Global_UsingMap", Ability, "targeting on the map");
        yield return E("Buff_Global_CriticalDanger_Infinite", Status, "danger warning: in an ult's path");
        yield return E("Buff_PreventFiring", Internal, "cannot fire");
        yield return E("Debuff_Disabled_OwnerDead", Status, "utility disabled: owner died");
        yield return E("Debuff_GrievousWounds", Internal, "just took damage (heal block)");
        yield return E("CanPickupBombBuff", Internal, "can pick up the spike");
        yield return E("JumpLandSlowGameplayBuff", Slow, "landing slow after fall damage");

        // Chamber
        yield return E("Buff_Deadeye_E_PreventMovementAndUsing", Ability, "Rendezvous teleport");
        yield return E("Debuff_Deadeye_SuppressionSlow", Slow, "slowed by Trademark / Tour de Force");

        // Clove
        yield return E("Buff_Smonk_4_TempHealth", Overheal, "Pick-Me-Up temporary health");
        yield return E("Buff_Smonk_C_Haste", Haste, "Pick-Me-Up haste");
        yield return E("Buff_DelayDeathUltPointReward", Internal, "Clove's death gives its ult point late");
        yield return E("Buff_Smonk_X_ReactiveRes_PreventTeamWipe", Status, "Clove holds her ult: team not wiped yet");
        yield return E("Buff_Smonk_X_ReactiveRes_Start", Ability, "Not Dead Yet cast");
        yield return E("Buff_Smonk_X_ReactiveRes_GhostForm", Ability, "Not Dead Yet ghost form");
        yield return E("Buff_Smonk_C_SpeedStim_NoVisuals", Haste, "Not Dead Yet ghost haste");
        yield return E("Buff_Smonk_X_FightingStateTracker", Ability, "Not Dead Yet: revived, 10 s to get a kill or assist");
        yield return E("Buff_Smonk_X_SuccessStateTracker", Ability, "Not Dead Yet succeeded");

        // Cypher
        yield return E("Buff_GumShoe_4_Chained", Slow, "tethered by a Trapwire");
        yield return E("Buff_Gumshoe_TripWire_Zapped", Slow, "Trapwire zap: slowed and revealed");

        // Fade
        yield return E("Buff_BountyHunter_E_LoSReveal", Reveal, "revealed by Haunt");
        yield return E("Buff_BountyHunter_E_LeaveTrail", Reveal, "leaving a Fade trail");
        yield return E("Buff_BountyHunter_4_NearSight", Nearsight, "nearsighted by a Prowler");

        // Hush
        yield return E("Buff_Paprika_X_BigLevitate", Stun, "suspended by Suspension");

        // Omen
        yield return E("Buff_Wraith_Q_NearsightMissile_Nearsight", Nearsight, "nearsighted by Paranoia");
        yield return E("Buff_Wraith_E_ShortTeleport_Start", Ability, "Shrouded Step teleport");
        yield return E("Buff_Wraith_X_GlobalTeleport_ArrivingOrDeparting", Ability, "From the Shadows teleporting");
        yield return E("Buff_Wraith_X_GlobalTeleport_CancelForm", Ability, "From the Shadows shade form (cancellable)");
        yield return E("Buff_Wraith_X_GlobalTeleport_Skydome_Ally", Status, "From the Shadows cue (ally)");
        yield return E("Buff_Wraith_X_GlobalTeleport_Skydome_Enemy", Status, "From the Shadows warning (enemy; probably minimap hidden)");

        // Phoenix
        yield return E("Buff_HealsFromAllyFlames", Internal, "Phoenix: healed by his own fire");
        yield return E("Buff_Phoenix_4_HealingFire_Production", Heal, "Phoenix healing in Hot Hands");
        yield return E("Buff_Phoenix_Q_HealingFire_Production", Heal, "Phoenix healing in Blaze");
        yield return E("Buff_Phoenix_4_FireDamage_NewMolotov", Burn, "burning in Hot Hands");
        yield return E("Buff_Phoenix_Q_FireDamage_NewMolotov", Burn, "burning in Blaze");
        yield return E("Buff_Phoenix_X_Death_Production", Ability, "Run It Back: died");
        yield return E("Buff_Phoenix_X_SelfRes_Production", Ability, "Run It Back: returning to the marker");

        // Raze
        yield return E("Buff_Clay_E_IncreasedTagging", Internal, "Boom Bot slowed more by bullets");
        yield return E("Buff_Clay_E_Expired", Status, "Boom Bot timed out");

        // Reyna
        yield return E("Buff_Vampire_4_NearsightAOE_NearSight_Infinite", Nearsight, "nearsighted by Leer");
        yield return E("Buff_Vampire_X_Frenzy", Ability, "Empress active");
        yield return E("Buff_Vampire_E_Escaped_InvisAndInvuln", Ability, "Dismiss during Empress: invisible and invulnerable");

        // Sova
        yield return E("Buff_Hunter_BoltParent_BoltCharge", Ability, "charging a bolt");
        yield return E("Buff_Hunter_E_DroneTurnRate", Internal, "Owl Drone turn rate");
        yield return E("Buff_Hunter_E_Drone_MinimapBlind", Internal, "Owl Drone control handover");
        yield return E("Buff_Hunter_E_LockedOn", Reveal, "tagged by an Owl Drone dart");
        yield return E("Buff_Hunter_X_Ability_LaserMultiCharge_Equipped", Ability, "Hunter's Fury equipped");
        yield return E("Buff_Hunter_X_Ability_LaserCharge", Ability, "Hunter's Fury charging a blast");
        yield return E("Buff_Hunter_Ult_Revealed", Reveal, "revealed by Hunter's Fury");

        // Skye
        yield return E("CanSeeHealthBuff", Status, "Skye holds Regrowth (sees ally health)");
        yield return E("Buff_Guide_4_Heal", Heal, "healed by Regrowth");
        yield return E("Buff_Guide_Q_PossessableScout_SpeedBoost", Internal, "Trailblazer dog speed");
        yield return E("Buff_Guide_Q_PossessableScout_ScoutConstantNearsight", Internal, "Trailblazer dog limited vision");
        yield return E("Buff_Guide_Q_PossessableScout_BlockJump", Internal, "Trailblazer dog cannot jump");
        yield return E("Buff_Guide_Q_PossessableScout_TurnRate", Ability, "Trailblazer pounce (cannot turn)");
        yield return E("Buff_Guide_Q_PostHit", Status, "Trailblazer pounce landed; the dog ends");
        yield return E("Buff_Guide_Q_PossessableScout_MovementDelay", Internal, "Skye held still as control returns from the dog");
        yield return E("Buff_Guide_X_Pack_Invisible", Internal, "Seeker hidden (far from its target)");
        yield return E("Buff_Guide_X_MovementSlow", Slow, "Seeker hit: slowed");
        yield return E("Buff_Guide_X_DashSlow", Slow, "Seeker hit: shorter dashes");
        yield return E("Buff_Guide_X_Pack_Nearsight", Nearsight, "Seeker hit: nearsighted");

        // Vyse
        yield return E("Debuff_Nox_BarbedWire", Slow, "slowed by Razorvine");
    }
}
