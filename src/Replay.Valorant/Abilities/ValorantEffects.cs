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

    /// <summary>Health drained temporarily; it regenerates afterwards (Meddle, Viper's gas, Chokehold).</summary>
    Decay,

    /// <summary>Vulnerable: takes more damage (Snake Bite, Undercut, Gravity Well).</summary>
    Vulnerable,

    /// <summary>Suppressed: cannot use abilities (Undercut, Stealth Drone).</summary>
    Suppressed,

    /// <summary>Deafened: cannot hear (Bassquake, Chokehold).</summary>
    Deafened,

    /// <summary>Moved or held against their will (Gravity Well pull, Annihilation cocoon).</summary>
    Displaced,

    /// <summary>Blinded (Dizzy). The effect is the game's assist marker for the blind, like <c>Buff_Assist_Blind</c>.</summary>
    Blinded,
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
            Status = ValorantEffectCategory.Status, Internal = ValorantEffectCategory.Internal,
            Decay = ValorantEffectCategory.Decay, Vulnerable = ValorantEffectCategory.Vulnerable,
            Suppressed = ValorantEffectCategory.Suppressed, Deafened = ValorantEffectCategory.Deafened,
            Displaced = ValorantEffectCategory.Displaced, Blinded = ValorantEffectCategory.Blinded;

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
        yield return E("Buff_Global_Danger_Infinite", Status, "danger warning: inside an ability's area");
        yield return E("Buff_Global_SitewideUlt_Cast", Ability, "casting a sitewide ult (Rolling Thunder, Reckoning)");
        yield return E("Buff_Global_NoSelfDamage", Internal, "utility cannot damage its owner");
        yield return E("Buff_Global_SmokeNearsight", Nearsight, "nearsighted inside a smoke");
        yield return E("Buff_Global_Stim", Ability, "combat stim (faster fire rate)");
        yield return E("Debuff_Suppression", Suppressed, "suppressed");
        yield return E("Buff_RemoveObject", Status, "removing utility stuck on them (GravNet, Spycam dart)");
        yield return E("Buff_PreventUsing", Internal, "cannot use abilities or items (end of a teleport)");
        yield return E("Buff_Resurrect_OneFrameDurationInvincible", Internal, "one-frame invincibility on a revive");
        yield return E("BombInteractionBlockEquipping", Internal, "cannot pick up or plant the spike");
        yield return E("Buff_Global_BlockAscenderAndSpikeUse", Internal, "dashing: cannot use ropes or the spike");
        yield return E("Buff_PlasmaArmor_Regening", Status, "Regen Shield regenerating");
        yield return E("Buff_MG_FiringRate", Internal, "machine gun fire rate ramping up");
        yield return E("BuffSilentDrop", Internal, "landing silently (slid down a drop slide)");
        yield return E("Buff_Emote_ActiveEmote", Internal, "weapon-skin finisher emote");
        yield return E("Debuff_RopeAscender", Status, "on a rope");

        // Astra
        yield return E("Buff_Rift_HasEquippedTargetingForm", Internal, "Astra targeting in Astral Form");
        yield return E("Buff_Rift_X_InvisAndIntangible", Internal, "Astral Form: invisible and cannot be hit");
        yield return E("Buff_Rift_X_WorldTargeting_BlockJumpAndCrouch", Internal, "entering or leaving Astral Form: cannot jump or crouch");
        yield return E("Debuff_Rift_4_Blackhole_JumpReduction", Displaced, "pulled by Gravity Well (jump reduced)");
        yield return E("Buff_Rift_4_Blackhole_Fragile", Vulnerable, "vulnerable after Gravity Well");

        // Breach
        yield return E("Buff_Breach_E_Fissure_Charging", Ability, "charging Fault Line");
        yield return E("Buff_Breach_X_Knockup", Stun, "knocked up and concussed by Rolling Thunder");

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
        yield return E("Buff_Smonk_Q_Decay", Decay, "decayed by Meddle");
        yield return E("Buff_Smonk_PostDeathAttributes", Internal, "Clove's dead form");
        yield return E("Buff_Smonk_X_ReactiveRes_InDeathCastWindow", Internal, "just died: Not Dead Yet can still be cast");

        // Cypher
        yield return E("Buff_GumShoe_4_Chained", Slow, "tethered by a Trapwire");
        yield return E("Buff_Gumshoe_TripWire_Zapped", Slow, "Trapwire zap: slowed and revealed");
        yield return E("Buff_Gumshoe_RecentlyRevealed", Reveal, "tagged by the Spycam dart: revealed in pulses");

        // Deadlock
        yield return E("Buff_Cable_4_Netted", Slow, "caught by GravNet: crouched, slowed, jump reduced until removed");
        yield return E("Buff_Cable_Q_Concuss_VO_Trigger", Internal, "Sonic Sensor tripped (voice line; the concuss is separate)");
        yield return E("Buff_InCageGhost", Displaced, "cocooned by Annihilation, pulled along the line");
        yield return E("Buff_InCageGhost_Blinded", Internal, "cocooned: cannot see");
        yield return E("Buff_InCageGhost_Hide1P", Internal, "cocooned: first-person view hidden");
        yield return E("Buff_InCageGhost_Invis", Internal, "cocooned: body hidden inside the cocoon");
        yield return E("Buff_InCageGhost_PreventEquippableDrops", Internal, "cocooned: drops no weapons or spike");

        // Fade
        yield return E("Buff_BountyHunter_E_LoSReveal", Reveal, "revealed by Haunt");
        yield return E("Buff_BountyHunter_E_LeaveTrail", Reveal, "leaving a Fade trail");
        yield return E("Buff_BountyHunter_4_NearSight", Nearsight, "nearsighted by a Prowler");
        yield return E("Buff_BountyHunter_4_IncreasedTagging", Internal, "Prowler slowed more by bullets");
        yield return E("Buff_BountyHunter_4_Wolf_SpeedBoostUntrailed", Internal, "Prowler speeding up on seeing an enemy");
        yield return E("Buff_BountyHunter_Q_Paranoia_TetherGrenade", Displaced, "held by Seize (deafened)");
        yield return E("Buff_BountyHunter_Q_Decay", Decay, "decayed by Seize");
        yield return E("Buff_BountyHunter_Deafen", Deafened, "deafened by Nightfall");
        yield return E("Buff_BountyHunter_X_Decay", Decay, "decayed by Nightfall");
        yield return E("Buff_BountyHunter_X_LeaveTrail", Reveal, "leaving a Nightfall trail");
        yield return E("Buff_BountyHunter_4_Wolf_SpeedBoost", Internal, "Prowler running faster along a trail");

        // Gekko
        yield return E("Buff_Aggrobot_GoopFlash", Blinded, "blinded by Dizzy");
        yield return E("Buff_Aggrobot_AssistTail_Blind", Internal, "Dizzy blind assist window");
        yield return E("Buff_Aggrobot_SeekerActive", Internal, "Wingman thrown forward (not on plant or defuse sends)");
        yield return E("Buff_Aggrobot_Patch_Damage", Burn, "burning in Mosh Pit");
        yield return E("Buff_Aggrobot_X_Shark_Deploy", Ability, "deploying Thrash");
        yield return E("Buff_RollyPolly", Internal, "Thrash being controlled");
        yield return E("Buff_RollyPolly_SharkDive", Internal, "Thrash lunging");
        yield return E("Buff_Aggrobot_X_RollyDetain", Displaced, "detained by Thrash");

        // Harbor
        yield return E("Buff_Mage_4_SplashGrenade_Nearsight", Nearsight, "nearsighted by Storm Surge");
        yield return E("Debuff_Mage_Slow", Slow, "slowed by Storm Surge / Reckoning");
        yield return E("Debuff_Mage_Q_Slow", Slow, "slowed crossing High Tide");
        yield return E("Debuff_Mage_Slow_Child_Infinite", Internal, "inside Harbor's water");
        yield return E("Buff_Mage_X_NearsightStrike", Nearsight, "hit by a Reckoning strike");

        // Hush
        yield return E("Buff_Paprika_X_BigLevitate", Stun, "suspended by Suspension");

        // Iso
        yield return E("Buff_Sequoia_E_WreckingBall", Ability, "Double Tap active");
        yield return E("Buff_Sequoia_E_Invulnerability", Ability, "Double Tap shield up");
        yield return E("Buff_Sequoia_Q_Fragile", Vulnerable, "vulnerable from Undercut");
        yield return E("Buff_Sequoia_X_TeleportToArena", Ability, "pulled into the Kill Contract arena");
        yield return E("Buff_Sequoia_X_PersistentArenaBuff", Status, "inside the Kill Contract arena");

        // Jett
        yield return E("SmokeBombCastingBuff", Ability, "guiding a smoke (Cloudburst, Suspension)");
        yield return E("Buff_Wushu_4_SmokeNearsight", Nearsight, "nearsighted inside Cloudburst");

        // Killjoy
        yield return E("Buff_Killjoy_Q_Alarmbot_Stealth", Internal, "Alarmbot hidden until an enemy comes close");
        yield return E("Debuff_Disabled_Range", Status, "Killjoy utility disabled: she is out of range");
        yield return E("Buff_Killjoy_E_Turret_TookDamageRecently", Slow, "shot by the Turret: slowed");
        yield return E("Buff_Killjoy_X_Cast", Ability, "placing Lockdown (0.6 s animation)");
        yield return E("Buff_Killjoy_4_BeeDamage", Burn, "burning in Nanoswarm");

        // Miks
        yield return E("Buff_Iris_X_SonicWave_Cast", Ability, "casting Bassquake");
        yield return E("Buff_Iris_X_SonicWave_Deafen", Deafened, "deafened by Bassquake");
        yield return E("Buff_Iris_X_SonicWave_Slow", Slow, "slowed by Bassquake");
        yield return E("Buff_Iris_X_SonicWave_Deafen_AssistTail", Internal, "Bassquake assist window");
        yield return E("Buff_Thumper_HealOverTime", Heal, "healed by M-Pulse");
        yield return E("Buff_Iris_Harmonize_Empower", Haste, "Harmonize: haste and combat stim");
        yield return E("Buff_Iris_E_Assist_Smoke", Status, "inside Waveform");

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
        yield return E("Buff_Vampire_E_Escaped_InvulnOnly", Ability, "Dismiss: invulnerable");

        // Sage
        yield return E("Buff_Thorne_Q_SelfHeal_v2", Heal, "Sage healing herself");
        yield return E("Buff_Thorne_Q_AllyHeal_v2", Heal, "healed by Sage");
        yield return E("Debuff_Thorne_SlowField", Slow, "slowed by Slow Orb");
        yield return E("Buff_Thorne_X_ResurrectingPlayer_Production", Ability, "being resurrected");
        yield return E("Buff_Thorne_X_ResurrectingPlayer_Invulnerability_Production", Ability, "invulnerable after resurrection");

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
        yield return E("Buff_Guide_X_Pack_SpeedBoost", Internal, "Seeker speeding up on seeing an enemy");

        // Tejo
        yield return E("Buff_Cashew_4_Spider_Deploy", Ability, "deploying the Stealth Drone");
        yield return E("Buff_Cashew_4_SpiderBot_SpeedBoost", Internal, "Stealth Drone speed");
        yield return E("Buff_Cashew_4_Spider_Forming", Internal, "Stealth Drone forming");
        yield return E("Buff_Cashew_4_Spider_Stealth", Internal, "Stealth Drone hidden from enemies");
        yield return E("Buff_Spider_DroneLock", Internal, "Stealth Drone locked while pulsing or exploding");
        yield return E("Buff_Cashew_Q_Spider_MovementDelay", Internal, "Tejo held still as control returns from the drone");
        yield return E("Buff_Cashew_4_Suppression", Suppressed, "suppressed and revealed by the Stealth Drone");

        // Veto
        yield return E("Buff_Pine_Q_Deafen", Deafened, "deafened by Chokehold");
        yield return E("Buff_Pine_Q_Decay", Decay, "decayed by Chokehold");
        yield return E("Buff_Pine_4_Immobile", Ability, "Crosscut teleport");
        yield return E("Buff_Pine_Radeater_HadUtilDestroyed", Status, "Interceptor destroyed their utility");
        yield return E("Buff_Pine_X_SelfBuff_Immunity", Ability, "Evolution: immune to utility");
        yield return E("Buff_Pine_X_SelfBuffHoTVers", Heal, "Evolution: healing over time");

        // Viper
        yield return E("Buff_Pandemic_Q_AcidDamage", Burn, "burning in Snake Bite");
        yield return E("Buff_Pandemic_Acid_Fragile", Vulnerable, "vulnerable in Snake Bite");
        yield return E("Buff_Pandemic_Acid_Fragile_Tail", Vulnerable, "vulnerable just after leaving Snake Bite");
        yield return E("Buff_Pandemic_Decay", Decay, "decayed by Viper's gas");
        yield return E("Buff_Pandemic_Nearsight", Nearsight, "nearsighted in Viper's gas");
        yield return E("Buff_Pandemic_X_Casting_Fast", Ability, "casting Viper's Pit");
        yield return E("Buff_Pandemic_X_Nearsight_Vision", Ability, "Viper in her pit: limited vision, enemies outlined");
        yield return E("Buff_Pandemic_X_Smokesite_MinimapVisionDisable", Status, "minimap disabled in Viper's Pit");

        // Vyse
        yield return E("Debuff_Nox_BarbedWire", Slow, "slowed by Razorvine");

        // Yoru
        yield return E("Buff_Stealth_4_DecoyBuffs", Internal, "on the Fakeout decoy");
        yield return E("Buff_Stealth_Beacon", Internal, "on the Gatecrash tether");
        yield return E("Buff_Stealth_BeaconCloak", Internal, "Gatecrash tether hidden from enemies");
        yield return E("Buff_Stealth_Cloaked", Ability, "Dimensional Drift: in the other dimension");
        yield return E("Buff_Stealth_FullCloak", Ability, "Dimensional Drift: fully invisible");
        yield return E("Buff_Stealth_Invulnerable", Ability, "Dimensional Drift: cannot be shot");
        yield return E("Buff_Stealth_X_BlockEquip", Internal, "Dimensional Drift: cannot equip weapons");
        yield return E("Buff_Stealth_E_Teleport_Start", Ability, "Gatecrash teleport");
        yield return E("Buff_Stealth_E_Expired", Internal, "Gatecrash tether expired");
    }
}
