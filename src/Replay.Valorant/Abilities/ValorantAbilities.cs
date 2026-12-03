using Replay.Valorant.Descriptors.Agents;

namespace Replay.Valorant.Abilities;

/// <summary>The key an ability is bound to in game. Asset names use their own slot letters, which do not always match.</summary>
public enum ValorantAbilitySlot
{
    /// <summary>The C key ability (asset names often say <c>4</c>).</summary>
    C,

    /// <summary>The Q key ability.</summary>
    Q,

    /// <summary>The E key (signature) ability.</summary>
    E,

    /// <summary>The ultimate.</summary>
    X,

    /// <summary>A passive.</summary>
    Passive,
}

/// <summary>One agent ability as the player knows it.</summary>
/// <param name="Agent">Agent display name, e.g. <c>Vyse</c>.</param>
/// <param name="Slot">In-game key.</param>
/// <param name="Name">In-game ability name, e.g. <c>Razorvine</c>.</param>
public sealed record ValorantAbility(string Agent, ValorantAbilitySlot Slot, string Name)
{
    /// <summary>Name and key, e.g. <c>Razorvine (C)</c>.</summary>
    public string Label => Slot == ValorantAbilitySlot.Passive ? $"{Name} (passive)" : $"{Name} ({Slot})";
}

/// <summary>What an actor or asset class is to its ability.</summary>
public enum ValorantAbilityObjectRole
{
    /// <summary>
    /// The ability item the player holds (<c>Ability_*</c>). Spawned once per half or per life, not per use. Effects name
    /// it as their source.
    /// </summary>
    Equippable,

    /// <summary>Appears once per use: the thrown projectile, the placed trap, the smoke. Its spawn is the cast moment.</summary>
    Cast,

    /// <summary>The working area or result of a use: a smoke zone, a slow patch, an explosion, a raised wall.</summary>
    Area,

    /// <summary>A secondary piece of one use (the second trip wire anchor, Paint Shells bomblets, a reveal trail).</summary>
    Part,
}

/// <summary>An asset class tied to an ability.</summary>
/// <param name="ClassName">Short class name, e.g. <c>Projectile_Nox_BarbedWire</c>.</param>
/// <param name="Ability">The ability.</param>
/// <param name="Role">What the class is to the ability.</param>
/// <param name="Note">What the object is, when it is more specific than the ability, e.g. <c>cast after death</c>.</param>
public sealed record ValorantAbilityObject(string ClassName, ValorantAbility Ability, ValorantAbilityObjectRole Role, string? Note);

/// <summary>
/// Maps ability classes and the actors abilities spawn to the agent, key and in-game name. Covers the agents seen in
/// 13.10 and 13.11 replays; see docs/GAME_SEMANTICS.md for which entries the user has confirmed.
/// </summary>
public static class ValorantAbilities
{
    private static readonly Dictionary<string, ValorantAbilityObject> ByClass = Build();

    /// <summary>Every known ability class and spawned object.</summary>
    public static IReadOnlyCollection<ValorantAbilityObject> All => ByClass.Values;

    /// <summary>
    /// Finds a class by short name or path, e.g. <c>Ability_Nox_BarbedWire</c>,
    /// <c>Default__Projectile_Nox_BarbedWire_C</c> or <c>/Game/Characters/Nox/Projectile_Nox_BarbedWire.Projectile_Nox_BarbedWire_C</c>.
    /// </summary>
    public static ValorantAbilityObject? FindObject(string? classNameOrPath) =>
        ShortName(classNameOrPath) is { } name ? ByClass.GetValueOrDefault(name) : null;

    /// <summary>The ability a class belongs to, whatever its role.</summary>
    public static ValorantAbility? Find(string? classNameOrPath) => FindObject(classNameOrPath)?.Ability;

    private static string? ShortName(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        var name = path[(path.LastIndexOfAny(['.', '/']) + 1)..];
        if (name.StartsWith("Default__", StringComparison.Ordinal))
        {
            name = name["Default__".Length..];
        }

        return name.EndsWith("_C", StringComparison.Ordinal) ? name[..^2] : name;
    }

    private static Dictionary<string, ValorantAbilityObject> Build()
    {
        var map = new Dictionary<string, ValorantAbilityObject>(StringComparer.Ordinal);
        const ValorantAbilitySlot C = ValorantAbilitySlot.C, Q = ValorantAbilitySlot.Q, E = ValorantAbilitySlot.E,
            X = ValorantAbilitySlot.X, P = ValorantAbilitySlot.Passive;

        var brimstone = new AgentKit(map, "Sarge", "Stim Beacon", "Incendiary", "Sky Smoke", "Orbital Strike");
        brimstone.Equippable(C, "Ability_Sarge_E_SpeedStim");
        brimstone.Equippable(Q, "Ability_Sarge_Q_Molotov_Production");
        brimstone.Equippable(E, "Ability_Sarge_4_MapTargetSmoke_Production");
        brimstone.Equippable(X, "Ability_Sarge_X_OrbitalStrike");
        brimstone.Cast(C, "Projectile_Sarge_E_SpeedStim");
        brimstone.Area(C, "GameObject_Sarge_E_SpeedStim");
        brimstone.Cast(Q, "Projectile_Sarge_Q_Molotov_Production");
        brimstone.Area(Q, "Patch_Sarge_Q_Molotov_Production");
        brimstone.Cast(E, "GameObject_Sarge_4_Smoke_ProductionNEW", "smoke");
        brimstone.Part(E, "GameObject_Sarge_4_SmokeManager_Production");
        brimstone.Cast(X, "GameObject_Sarge_X_OrbitalStrike_Production");

        var chamber = new AgentKit(map, "Deadeye", "Trademark", "Headhunter", "Rendezvous", "Tour de Force");
        chamber.Equippable(C, "Ability_Deadeye_4_Trap");
        chamber.Equippable(Q, "Ability_Deadeye_Q_Pistol", "Gun_Deadeye_Q_Pistol");
        chamber.Equippable(E, "Ability_Deadeye_E_Teleporter_Tethers");
        chamber.Equippable(X, "Ability_Deadeye_X_Giantslayer_Prototype_DanPrototype", "Gun_Deadeye_X_Giantslayer_Prototype_FireRatePrototype");
        chamber.Cast(C, "GameObject_Deadeye_E_Trap", "trap placed");
        chamber.Part(C, "Projectile_Deadeye_4_Trap_Dart");
        chamber.Area(C, "Patch_Deadeye_E_Slow_Large", "trap triggered");
        chamber.Cast(E, "GameObject_Deadeye_E_Teleporter_Tether", "anchor placed");

        var clove = new AgentKit(map, "Smonk", "Pick-Me-Up", "Meddle", "Ruse", "Not Dead Yet");
        clove.Equippable(C, "Ability_Smonk_BFArmor_Reactive");
        clove.Equippable(Q, "Ability_Q_Smonk_DebuffKnife");
        clove.Equippable(E, "Ability_Smonk_E_MapTargetSmokeV2", "Ability_Smonk_E_PostDeath");
        clove.Equippable(X, "Ability_Smonk_X_ReactiveRes_Engineering", "Ability_Smonk_X_PostDeath_ReactiveResStart");
        clove.Cast(Q, "Projectile_Smonk_DecayNade");
        clove.Area(Q, "GameObject_Smonk_Q_DecayExplosion");
        clove.Cast(E, "GameObject_Smonk_NewSmoke", "smoke");
        clove.Cast(E, "GameObject_Smonk_NewSmoke_PDS", "smoke cast after death");

        var cypher = new AgentKit(map, "Gumshoe", "Trapwire", "Cyber Cage", "Spycam", "Neural Theft");
        cypher.Equippable(C, "Ability_Gumshoe_4_TripWire");
        cypher.Equippable(Q, "Ability_Gumshoe_Q_CageTrap");
        cypher.Equippable(E, "Ability_Gumshoe_E_Camera", "Ability_Gumshoe_E_Camera_Dart", "Ability_Gumshoe_E_UnpossessCamera");
        cypher.Equippable(X, "Ability_Gumshoe_X_InterrogateV2");
        cypher.Cast(C, "GameObject_Gumshoe_4_TripWire");
        cypher.Part(C, "GameObject_Gumshoe_4_TripWire_SecondWire", "second anchor");
        cypher.Cast(Q, "Projectile_Gumshoe_Q_CageTrap");
        cypher.Area(Q, "Zone_Gumshoe_Q_Cage");
        cypher.Part(Q, "GameObject_Gumshoe_Q_CageTrap", "cage waiting to be activated");
        cypher.Cast(E, "Pawn_Gumshoe_E_PossessableCamera", "camera placed");
        cypher.Cast(E, "Projectile_Gumshoe_E_CameraTrackingDart", "tracking dart fired");
        cypher.Part(E, "GameObject_RemovableObject_GumshoeTrackingDart", "tracking dart stuck");
        cypher.Cast(X, "GameObject_Gumshoe_X_InterrogateHat");

        var fade = new AgentKit(map, "BountyHunter", "Prowler", "Seize", "Haunt", "Nightfall", passive: "Terror Trail");
        fade.Equippable(C, "Ability_BountyHunter_4_WolfHoundBendable");
        fade.Equippable(Q, "Ability_Q_BountyHunter_TetherDivebomb");
        fade.Equippable(E, "Ability_E_BountyHunter_ReconDivebomb");
        fade.Equippable(X, "Ability_BountyHunter_X_WaveForm");
        fade.Equippable(P, "Ability_BountyHunter_Passive");
        fade.Cast(C, "Pawn_BountyHunter_4_WolfHound");
        fade.Cast(Q, "Projectile_Q_BountyHunter_TetherGrenade_SphereExpansion");
        fade.Area(Q, "GameObject_Q_BountyHunter_Tether_SphereExpansion");
        fade.Cast(E, "Projectile_E_BountyHunter_Divebomb");
        fade.Area(E, "GameObject_BountyHunter_E_LoSReveal_Source_Reactivate", "eye revealing");
        fade.Cast(X, "GameObject_BountyHunter_X_WaveForm");
        fade.Part(P, "Path_BountyHunter_Trail", "trail left by a revealed enemy");

        var hush = new AgentKit(map, "Paprika", "Flow", "Flashbulb", "Displacement", "Suspension", passive: "Telekinesis");
        hush.Equippable(C, "Ability_Paprika_4_PullBlast");
        hush.Equippable(Q, "Ability_Paprika_Q_RedirectFlash");
        hush.Equippable(E, "Ability_Paprika_E_RedirectPull");
        hush.Equippable(X, "Ability_Paprika_X_FullBendPop", "Actor_Paprika_X_ForceModuleProxy", "GameObject_Paprika_X_ForceProxyManager");
        hush.Equippable(P, "Ability_Paprika_Passive_Telekinesis");
        hush.Cast(C, "GameObject_Paprika_4_PullBlast", "anchor");
        hush.Cast(Q, "Projectile_Paprika_Q_RedirectFlash");
        hush.Cast(Q, "Projectile_Paprika_Q_RedirectFlash_Underhand", "underhand");
        hush.Cast(E, "Projectile_Paprika_E_RedirectPull");
        hush.Cast(E, "Projectile_Paprika_E_RedirectPull_Underhand", "underhand");
        hush.Area(E, "GameObject_Paprika_E_RedirectPullArea");
        hush.Cast(X, "Projectile_Paprika_X_FullBendPop");
        hush.Area(X, "GameObject_Paprika_X_LevitateZone");

        var kayo = new AgentKit(map, "Grenadier", "FLASH/drive", "FRAG/ment", "ZERO/point", "NULL/cmd");
        kayo.Equippable(C, "Ability_Grenadier_C_Flash");
        kayo.Equippable(Q, "Ability_Grenadier_Q_BasicSemtex");
        kayo.Equippable(E, "Ability_E_Grenadier_EMPKnife");
        kayo.Equippable(X, "Ability_Grenadier_X_OverloadPulse");
        kayo.Cast(C, "Projectile_C_Grenadier_Flash");
        kayo.Cast(C, "Projectile_C_Grenadier_Flash_Underhand", "underhand");
        kayo.Cast(Q, "Projectile_Grenadier_Q_SemtexBasic");
        kayo.Cast(E, "Projectile_Grenadier_E_SuppressionBlade");
        kayo.Area(E, "Gameobject_Grenadier_E_SuppressionPulse", "suppression pulse");
        kayo.Cast(X, "Gameobject_Grenadier_X_UltPulseManager");
        kayo.Part(X, "Gameobject_Grenadier_X_UltPulse", "pulse");
        kayo.Part(X, "Grenadier_Recharge_Usable", "revive point while downed");
        kayo.Part(X, "Item_Grenadier_X_RechargeUsable", "revive point while downed");

        var omen = new AgentKit(map, "Wraith", "Shrouded Step", "Paranoia", "Dark Cover", "From the Shadows");
        omen.Equippable(C, "Ability_Wraith_E_ShortTeleport");
        omen.Equippable(Q, "Ability_Wraith_Q_NearsightMissile");
        omen.Equippable(E, "Ability_Wraith_4_Smoke");
        omen.Equippable(X, "Ability_Wraith_X_GlobalTeleport");
        omen.Cast(Q, "Projectile_Wraith_Q_NearsightMissile");
        omen.Part(Q, "GameObject_Wraith_Q_NearsightMissile_TrajectoryWarning");
        omen.Cast(E, "Projectile_Wraith_4_Smoke");
        omen.Area(E, "Zone_Wraith_4_Smoke", "smoke");
        omen.Cast(X, "Intention_Wraith_X_GlobalTeleport", "teleport started");

        var sage = new AgentKit(map, "Thorne", "Barrier Orb", "Slow Orb", "Healing Orb", "Resurrection");
        sage.Equippable(C, "Ability_Thorne_E_Wall_Fortifying");
        sage.Equippable(Q, "Ability_Thorne_4_SlowField_Production");
        sage.Equippable(E, "Ability_Thorne_Q_Heal_Production_New");
        sage.Equippable(X, "Ability_Thorne_X_Resurrect_Production");
        sage.Cast(C, "GameObject_Thorne_E_Wall_Fortifying");
        sage.Part(C, "GameObject_Thorne_E_Wall_Segment_Fortifying", "wall segment");
        sage.Cast(Q, "Projectile_Thorne_4_SlowFIeld_Production");
        sage.Area(Q, "Patch_Thorne_4_SlowField_Production");

        var skye = new AgentKit(map, "Guide", "Regrowth", "Trailblazer", "Guiding Light", "Seekers");
        skye.Equippable(C, "Ability_Guide_4_Heal");
        skye.Equippable(Q, "Ability_Guide_Q_PossessableScout", "Ability_Guide_Q_PossessableScout_ScoutAbilities");
        skye.Equippable(E, "Ability_Guide_E_HawkFlash");
        skye.Equippable(X, "Ability_Guide_X_Pack", "Equippable_Guide_X_Pack_Attack");
        skye.Cast(C, "GameObject_Guide_4_Heal_AOE", "heal (left click)");
        skye.Cast(Q, "Pawn_Guide_Q_PossessableScout");
        skye.Cast(E, "Projectile_Guide_E_HawkFlash");
        skye.Area(E, "GameObject_Guide_E_HawkFlash_FlashSource", "flash popped");
        skye.Cast(X, "Pawn_Guide_X_Pack", "seeker");

        var veto = new AgentKit(map, "Pine", "Crosscut", "Chokehold", "Interceptor", "Evolution");
        veto.Equippable(C, "Ability_Pine_4_UsableTP");
        veto.Equippable(Q, "Ability_Pine_Q_SeizeTrap");
        veto.Equippable(E, "Ability_Pine_E_RadEater");
        veto.Equippable(X, "Ability_Pine_X_SelfBuffVers_Engineering");
        veto.Cast(C, "GameObject_Pine_4_UsableTeleport", "vortex placed");
        veto.Cast(Q, "Projectile_Pine_Q_TrapGrenade");
        veto.Part(Q, "GameObject_Pine_Q_SeizeTrap", "trap placed");
        veto.Area(Q, "GameObject_Pine_Q_Tether_SphereExpansion", "trap triggered");
        veto.Cast(E, "Projectile_Pine_E_RadEaterSpawner");
        veto.Area(E, "Pawn_Pine_E_RadEater", "interceptor");

        var jett = new AgentKit(map, "Wushu", "Cloudburst", "Updraft", "Tailwind", "Blade Storm", passive: "Drift");
        jett.Equippable(C, "Ability_Wushu_4_Smoke");
        jett.Equippable(Q, "Ability_Wushu_Q_CycloneBoost");
        jett.Equippable(E, "Ability_Wushu_E_Dash");
        jett.Equippable(X, "Ability_Wushu_X_Dagger_Production");
        jett.Equippable(P, "Ability_Wushu_Passive_Glide");
        jett.Cast(C, "Projectile_Wushu_4_Smoke");
        jett.Area(C, "GameObject_Wushu_4_SmokeZone");

        var neon = new AgentKit(map, "Sprinter", "Fast Lane", "Relay Bolt", "High Gear", "Overdrive", passive: "Energy");
        neon.Equippable(C, "Ability_Sprinter_4_Tunnel_Production");
        neon.Equippable(Q, "Ability_Sprinter_Q_GroundStrike_Production");
        neon.Equippable(E, "Ability_Sprinter_E_Sprint_Production");
        neon.Equippable(X, "Ability_Sprinter_X_LightningGun_Production", "Gun_Sprinter_X_HeavyLightningGun_Production");
        neon.Equippable(P, "Ability_Sprinter_Passive");
        neon.Cast(C, "GameObject_Sprinter_4_Tunnel");
        neon.Cast(Q, "Projectile_Sprinter_4_GroundStrike");
        neon.Area(Q, "GameObject_Sprinter_Q_ElectricSphere");

        var phoenix = new AgentKit(map, "Phoenix", "Blaze", "Curveball", "Hot Hands", "Run It Back");
        phoenix.Equippable(C, "Ability_Phoenix_Q_FireballWall_Production");
        phoenix.Equippable(Q, "Ability_Phoenix_E_FlareCurve_Production");
        phoenix.Equippable(E, "Ability_Phoenix_4_Molotov_Production");
        phoenix.Equippable(X, "Ability_Phoenix_X_SelfRes_Production");
        phoenix.Equippable(P, "Ability_Phoenix_Passive");
        phoenix.Cast(C, "Projectile_Phoenix_Q_FlameWall_ThroughWall");
        phoenix.Area(C, "GameObject_Phoenix_Q_FlameWallManager_Production");
        phoenix.Cast(Q, "Projectile_Phoenix_E_FlareCurve_Synced", "curved left");
        phoenix.Cast(Q, "Projectile_Phoenix_E_FlareCurve_Synced_Right", "curved right");
        phoenix.Cast(E, "Projectile_Phoenix_4_Molotov_Production");
        phoenix.Area(E, "Patch_Phoenix_MolotovFire");
        phoenix.Cast(X, "GameObject_Phoenix_X_ResTarget_Production", "respawn marker");

        var raze = new AgentKit(map, "Clay", "Boom Bot", "Blast Pack", "Paint Shells", "Showstopper");
        raze.Equippable(C, "Ability_Clay_E_Boomba");
        raze.Equippable(Q, "Ability_Clay_Q_Satchel");
        raze.Equippable(E, "Ability_Clay_4_ClusterGrenade");
        raze.Equippable(X, "Ability_Clay_X_RocketLauncher");
        raze.Cast(C, "Pawn_Clay_E_Boomba");
        raze.Cast(Q, "Projectile_Clay_Q_Satchel_Arming");
        raze.Area(Q, "GameObject_Clay_Q_Explosion", "detonation");
        raze.Cast(E, "Projectile_Clay_4_Projectile_Primary");
        raze.Part(E, "Projectile_Clay_4_Projectile_SecondarySpawner");
        raze.Part(E, "Projectile_Clay_4_Projectile_Secondary", "bomblet");
        raze.Cast(X, "Projectile_Clay_X_Rocket");

        var reyna = new AgentKit(map, "Vampire", "Leer", "Devour", "Dismiss", "Empress", passive: "Soul Harvest");
        reyna.Equippable(C, "Ability_Vampire_4_NearsightAoE");
        reyna.Equippable(Q, "Ability_Vampire_Q_Heal");
        reyna.Equippable(E, "Ability_Vampire_E_Escape");
        reyna.Equippable(X, "Ability_Vampire_X_Frenzy");
        reyna.Equippable(P, "Ability_Vampire_Passive");
        reyna.Cast(C, "Projectile_Vampire_4_NearsightAoE");
        reyna.Area(C, "GameObject_Vampire_4_NearsightAOE_Source", "eye");
        reyna.Part(P, "GameObject_Vampire_Q_Heal_HealPool_High", "soul orb");
        reyna.Part(P, "GameObject_Vampire_Q_Heal_HealPool_AutoActivate", "soul orb (auto-activate, unidentified)");

        var sova = new AgentKit(map, "Hunter", "Owl Drone", "Shock Bolt", "Recon Bolt", "Hunter's Fury");
        sova.Equippable(C, "Ability_Hunter_E_DeployDrone", "Ability_Hunter_E_Drone_Abilities");
        sova.Equippable(Q, "Ability_Hunter_4_BoltExplosive");
        sova.Equippable(E, "Ability_Hunter_Q_RevealBolt_Signature");
        sova.Equippable(X, "Ability_Hunter_X_LaserMulti");
        sova.Cast(C, "Pawn_Hunter_E_Drone");
        sova.Part(C, "GameObject_Hunter_E_Drone_RevealDart", "drone dart");
        sova.Cast(Q, "Projectile_Hunter_4_ExplosiveBolt");
        sova.Area(Q, "GameObject_Hunter_4_ExplosiveBolt_Explosion");
        sova.Cast(E, "Projectile_Hunter_Q_RevealBolt");
        sova.Area(E, "GameObject_Hunter_Q_SonarBolt");
        sova.Part(E, "GameObject_Hunter_Q_SonarPing", "scan pulse");

        var vyse = new AgentKit(map, "Nox", "Razorvine", "Shear", "Arc Rose", "Steel Garden");
        vyse.Equippable(C, "Ability_Nox_BarbedWire");
        vyse.Equippable(Q, "Ability_Nox_Wall");
        vyse.Equippable(E, "Ability_Nox_FlashTrap");
        vyse.Equippable(X, "Ability_Nox_DisarmPulse");
        vyse.Cast(C, "Projectile_Nox_BarbedWire");
        vyse.Part(C, "GameObject_Nox_BarbedWire", "nest waiting to be activated");
        vyse.Area(C, "Patch_Nox_BarbedWire", "vines activated");
        vyse.Cast(Q, "GameObject_Nox_WallTrap", "placed");
        vyse.Area(Q, "GameObject_Nox_Wall", "wall raised");
        vyse.Cast(E, "GameObject_Nox_StealthingTrap_Flash_2");
        vyse.Cast(X, "Gameobject_Nox_DisarmPulse");

        var waylay = new AgentKit(map, "Terra", "Saturate", "Lightspeed", "Refract", "Convergent Paths");
        waylay.Equippable(C, "Ability_Terra_C_TimeSlowGrenade");
        waylay.Equippable(Q, "Ability_Terra_Q_DoubleDash");
        waylay.Equippable(E, "Ability_Terra_E_RewindTime");
        waylay.Equippable(X, "Ability_Terra_X_DelayedBeam");
        waylay.Cast(C, "Projectile_Terra_C_TimeSlowGrenade");
        waylay.Area(C, "GameObject_Terra_C_TimeSlowGrenade_Explosion");
        waylay.Cast(E, "GameObject_Terra_E_RewindTime_RewindTarget", "return point placed");
        waylay.Part(E, "Projectile_Terra_E_RewindTime_ForObservers");
        waylay.Cast(X, "GameObject_Terra_X_DelayedBeam_Beam");

        var yoru = new AgentKit(map, "Stealth", "Fakeout", "Blindside", "Gatecrash", "Dimensional Drift");
        yoru.Equippable(C, "Ability_Stealth_4_Decoy");
        yoru.Equippable(Q, "Ability_Stealth_Q_BounceFlash");
        yoru.Equippable(E, "Ability_Stealth_E_Teleport");
        yoru.Equippable(X, "Ability_Stealth_X_Cloak_Equip");
        yoru.Cast(C, "Pawn_Stealth_4_Decoy_V2");
        yoru.Part(C, "GameObject_Stealth_DecoySpawner");
        yoru.Cast(Q, "Projectile_Stealth_Q_BounceFlash");
        yoru.Cast(E, "Pawn_Stealth_E_TeleporterMoving_FakeTP", "tether sent");
        yoru.Part(E, "Pawn_Stealth_E_TeleporterStationary_FakeTP", "tether placed");

        // Agents first seen in 13.11 (custom game d7a4a708, Gekko from 84e3c0a1, Killjoy from 441b7788). Keys follow
        // the in-game binds, which do not always match the asset slot (Viper's Snake Bite is Q_AcidGrenade).
        var astra = new AgentKit(map, "Rift", "Gravity Well", "Nova Pulse", "Nebula", "Astral Form / Cosmic Divide");
        astra.Equippable(C, "Ability_Rift_4_BlackHole", "Ability_Rift_4_BlackHole_WorldTargeting");
        astra.Equippable(Q, "Ability_Rift_Q_FlashBurst", "Ability_Rift_Q_FlashBurst_WorldTargeting");
        astra.Equippable(E, "Ability_Rift_E_TransformRift_Smoke", "Ability_Rift_E_TransformRift_Smoke_WorldTargeting");
        astra.Equippable(X, "Ability_Rift_X_PlaceMarkers_WorldTargeting_GlobalWall", "Ability_Rift_X_WorldTargetingStart",
            "Ability_Rift_X_WorldTargeting_Unpossess", "Ability_Rift_X_WorldTargeting_EquipSlotOnSpawnedCharacter_Melee",
            "Ability_Rift_X_WorldTargeting_EquipSlotOnSpawnedCharacter_Secondary", "Ability_Rift_Passive_RiftCharges");
        astra.Cast(X, "GameObject_Rift_X_Markers", "star placed");
        astra.Cast(C, "GameObject_Rift_4_BlackHole");
        astra.Cast(Q, "GameObject_Rift_Q_FlashBurst");
        astra.Cast(E, "GameObject_Rift_E_SmokeZone", "smoke");
        astra.Cast(E, "GameObject_Rift_E_SmokeZone_Fake", "Dissipate: star recalled with F, fake smoke");
        astra.Cast(X, "GameObject_Rift_X_GlobalWall", "Cosmic Divide wall");

        var breach = new AgentKit(map, "Breach", "Aftershock", "Flashpoint", "Fault Line", "Rolling Thunder");
        breach.Equippable(C, "Ability_Breach_4_FusionBlast");
        breach.Equippable(Q, "Ability_Breach_Q_Flash");
        breach.Equippable(E, "Ability_Breach_E_Fissure");
        breach.Equippable(X, "Ability_Breach_X_Shockwave");
        breach.Cast(C, "Projectile_Breach_4_FusionBlast");
        breach.Area(C, "GameObject_Breach_4_FusionBlast");
        breach.Cast(Q, "Projectile_Breach_Q_ThroughWalls_Flash");
        breach.Cast(E, "GameObject_Breach_E_SweetSpotFissure");
        breach.Cast(X, "GameObject_Breach_X_Shockwave");

        var deadlock = new AgentKit(map, "Cable", "GravNet", "Sonic Sensor", "Barrier Mesh", "Annihilation");
        deadlock.Equippable(C, "Ability_Cable_4_NetToss");
        deadlock.Equippable(Q, "Ability_Cable_Q_SoundSensor");
        deadlock.Equippable(E, "Ability_Cable_E_CableJam");
        deadlock.Equippable(X, "Ability_Cable_X_FishingHook");
        deadlock.Cast(C, "Projectile_Cable_4_NetToss");
        deadlock.Area(C, "Patch_Cable_4_NetToss");
        deadlock.Part(C, "GameObject_Cable_4_RemovableNet", "net on a player");
        deadlock.Cast(Q, "GameObject_StealthingTrap_SoundSensor", "sensor placed");
        deadlock.Area(Q, "GameObject_SoundSensor_SweetSpotFissure", "sensor triggered");
        deadlock.Cast(E, "Projectile_CableJam_InAir");
        deadlock.Part(E, "GameObject_CableJamRoot");
        deadlock.Part(E, "GameObject_CableJam_CableDeployer_Precomputed");
        deadlock.Part(E, "GameObject_MotherNode");
        deadlock.Part(E, "GameObject_Spline");
        deadlock.Cast(X, "Actor_FishingHook");
        deadlock.Part(X, "GameObject_FishingHook_BouncingTrajectoryWarning");
        deadlock.Part(X, "GameObject_FishingHook_EndOfTrajectoryWarning");
        deadlock.Area(X, "GameObject_FishingHook_CageSphere", "cocoon");

        var gekko = new AgentKit(map, "Aggrobot", "Mosh Pit", "Wingman", "Dizzy", "Thrash", passive: "Reclaim");
        gekko.Equippable(C, "Ability_Aggrobot_C_ExplodeyPatch");
        gekko.Equippable(Q, "Ability_Q_Aggrobot_SeekerNade");
        gekko.Equippable(E, "Ability_E_Aggrobot_DiscTurret");
        gekko.Equippable(X, "Ability_Aggrobot_X_RollyExplosion", "Ability_Pawn_Aggrobot_RollyExplodey");
        gekko.Equippable(P, "Ability_AggroBot_Passive");
        gekko.Cast(C, "Projectile_Aggrobot_C_ExplodeyPatch");
        gekko.Area(C, "Patch_Aggrobot_C_ExplodeyPatch");
        gekko.Cast(Q, "Pawn_Aggrobot_SeekerNade");
        gekko.Cast(E, "Projectile_E_Aggrobot_OrbSpawner");
        gekko.Part(E, "Projectile_E_Aggrobot_DiscTurret_PowerWave", "plasma blast");
        gekko.Part(E, "Projectile_Aggrobot_Zamboni_Rocket");
        gekko.Cast(X, "Pawn_Aggrobot_RollyPolly");
        gekko.Part(C, "GameObject_Aggrobot_Reclaim_Orb_ExplodeyPatch", "globule to reclaim");
        gekko.Part(Q, "GameObject_Aggrobot_Reclaim_Orb_SeekerNade", "globule to reclaim");
        gekko.Part(Q, "GameObject_Aggrobot_Reclaim_Orb_SeekerNadePlantSuccessful", "globule to reclaim after a plant");
        gekko.Part(E, "GameObject_Aggrobot_Reclaim_Orb_Turret", "globule to reclaim");
        gekko.Part(X, "GameObject_Aggrobot_X_Reclaim_Orb", "globule to reclaim");

        var harbor = new AgentKit(map, "Mage", "Storm Surge", "High Tide", "Cove", "Reckoning");
        harbor.Equippable(C, "Ability_Mage_4_SplashGrenade");
        harbor.Equippable(Q, "Ability_Mage_Q_Wall");
        harbor.Equippable(E, "Ability_Mage_E_WorldSmoke");
        harbor.Equippable(X, "Ability_Mage_X_Wave");
        harbor.Cast(C, "Projectile_Mage_4_SplashGrenade");
        harbor.Area(C, "GameObject_Mage_4_SplashGrenade");
        harbor.Cast(Q, "Projectile_Mage_Q_Wall");
        harbor.Area(Q, "GameObject_Mage_Q_WallManager", "wall");
        harbor.Cast(E, "Projectile_Mage_E_WorldSmoke");
        harbor.Area(E, "GameObject_Mage_E_WorldSmoke", "smoke");
        harbor.Cast(X, "GameObject_Mage_X_TidalWave");
        harbor.Part(X, "GameObject_Mage_X_TidalWave_Chunk");

        var iso = new AgentKit(map, "Sequoia", "Contingency", "Undercut", "Double Tap", "Kill Contract");
        iso.Equippable(C, "Ability_Sequoia_4_Wave");
        iso.Equippable(Q, "Ability_Sequoia_Q_FragileMissilePrototypeEquipped");
        iso.Equippable(E, "Ability_Sequoia_E_WreckingBall", "Ability_Sequoia_Passive");
        iso.Equippable(X, "Ability_X_Sequoia_ArenaLineCapture", "Equippable_Sequoia_X_ArenaTeleport");
        iso.Cast(C, "GameObject_Sequoia_4_MovingCover");
        iso.Cast(Q, "Projectile_Sequoia_Q_FragileMissile");
        iso.Part(Q, "GameObject_Sequoia_Q_FragileMissile_TrajectoryWarning");
        iso.Cast(E, "GameObject_Sequoia_E_Shield", "shield up");
        iso.Part(E, "GameObject_Sequoia_E_Orb", "orb to shoot for the shield");
        iso.Cast(X, "GameObject_Sequoia_X_LineCapture");
        iso.Part(X, "Actor_Sequoia_X_StandardArena");
        iso.Part(X, "ChildActor_GEN_VARIABLE_GameObject_Sequoia_X_ArenaCover_C_CAT");
        iso.Part(X, "Cover2_GEN_VARIABLE_GameObject_Sequoia_X_ArenaCover_C_CAT");
        iso.Part(X, "Cover3_GEN_VARIABLE_GameObject_Sequoia_X_ArenaCover_C_CAT");

        var killjoy = new AgentKit(map, "Killjoy", "Nanoswarm", "Alarmbot", "Turret", "Lockdown");
        killjoy.Equippable(C, "Ability_Killjoy_4_RemoteBees_MultiDetonate");
        killjoy.Equippable(Q, "Ability_Killjoy_Q_Alarmbot");
        killjoy.Equippable(E, "Ability_Killjoy_E_Turret", "Ability_Killjoy_E_TurretAttack");
        killjoy.Equippable(X, "Ability_Killjoy_X_Bomb");
        killjoy.Cast(C, "Projectile_Killjoy_4_RemoteBees_MultiDetonate");
        killjoy.Area(C, "GameObject_Killjoy_4_BeeSwarm_Damage", "swarm active");
        killjoy.Cast(Q, "Pawn_Killjoy_Q_StealthAlarmbot");
        killjoy.Cast(E, "Pawn_Killjoy_E_Turret");
        killjoy.Cast(X, "GameObject_Killjoy_X_Bomb");

        // Miks: M-Pulse throws a bot that pulses three times, concussing (default) or healing (right click swaps); both
        // modes hit allies and enemies. Harmonize spawns no actor: its use comes from the buff it gives Miks.
        var miks = new AgentKit(map, "Iris", "M-Pulse", "Harmonize", "Waveform", "Bassquake");
        miks.Equippable(C, "Ability_Iris_Thumper");
        miks.Equippable(Q, "Ability_Iris_Harmonize");
        miks.Equippable(E, "Ability_Iris_E_MT_Smoke_Production");
        miks.Equippable(X, "Ability_Iris_X_SonicWave");
        miks.Cast(C, "Projectile_Thumper_Concuss", "concuss mode");
        miks.Area(C, "GameObject_Thumper_Concuss");
        miks.Part(C, "GameObject_Thumper_ConcussPulse", "pulse");
        miks.Cast(C, "Projectile_Thumper_Heal", "heal mode");
        miks.Area(C, "GameObject_Thumper_Heal");
        miks.Cast(E, "GameObject_Iris_E_Smoke", "smoke");
        miks.Cast(X, "GameObject_Iris_X_SonicWave");

        var tejo = new AgentKit(map, "Cashew", "Stealth Drone", "Special Delivery", "Guided Salvo", "Armageddon");
        tejo.Equippable(C, "Ability_Cashew_4_Spider_LockOn", "Ability_Cashew_4_Spider_Abilities_SelfDestruct");
        tejo.Equippable(Q, "Ability_Cashew_Q_ShellShockGrenade");
        tejo.Equippable(E, "Ability_Cashew_E_Airstrike");
        tejo.Equippable(X, "Ability_Cashew_X_Airstrike");
        tejo.Cast(C, "Pawn_Cashew_4_Spider_LockOn");
        tejo.Area(C, "GameObject_Cashew_4_SonarPing", "drone pulse");
        tejo.Cast(Q, "Projectile_Cashew_Q_ShellShockGrenade");
        tejo.Part(Q, "Projectile_Cashew_Q_ShellShockGrenade_Bounce", "bounced");
        tejo.Area(Q, "GameObject_Cashew_Q_ShellShockGrenade");
        tejo.Cast(E, "AIPawn_Cashew_E_SeekingTargetMissile", "missile");
        tejo.Part(E, "GameObject_Cashew_E_MapMissileMarker", "target marked");
        tejo.Part(E, "GameObject_Cashew_E_MapMissileMarker_SecondRocket", "second target marked");
        tejo.Part(E, "GameObject_Cashew_E_AirStrikeMortar");
        tejo.Area(E, "GameObject_Cashew_E_Explosion");
        tejo.Cast(X, "GameObject_Cashew_X_SegmentManager");
        tejo.Part(X, "GameObject_Cashew_X_Segment");

        var viper = new AgentKit(map, "Pandemic", "Snake Bite", "Poison Cloud", "Toxic Screen", "Viper's Pit", passive: "Fuel");
        viper.Equippable(C, "Ability_Pandemic_Q_AcidGrenade");
        viper.Equippable(Q, "Ability_Pandemic_4_SmokeGrenade");
        viper.Equippable(E, "Ability_Pandemic_E_SmokeScreen");
        viper.Equippable(X, "Ability_Pandemic_X_SmokeSite_New");
        viper.Equippable(P, "Ability_Pandemic_Passive");
        viper.Cast(C, "Projectile_Pandemic_Q_AcidGrenade");
        viper.Area(C, "Patch_Pandemic_AcidMolotov_NewMolotov");
        viper.Cast(Q, "Projectile_Pandemic_4_SmokeGrenade");
        viper.Area(Q, "GameObject_Pandemic_4_SmokeZone", "cloud");
        viper.Cast(E, "Projectile_Pandemic_E_SmokeScreen_NoCollision");
        viper.Area(E, "GameObject_Pandemic_E_SmokeScreenManager", "wall");
        viper.Cast(X, "Patch_Pandemic_X_Circular");

        return map;
    }

    private sealed class AgentKit
    {
        private readonly Dictionary<string, ValorantAbilityObject> _map;
        private readonly Dictionary<ValorantAbilitySlot, ValorantAbility> _abilities = [];

        public AgentKit(Dictionary<string, ValorantAbilityObject> map, string codename, string c, string q, string e, string x,
            string? passive = null)
        {
            _map = map;
            var agent = ValorantAgentNames.FromCodename(codename) ??
                        throw new ArgumentException($"Unknown agent codename {codename}.", nameof(codename));
            _abilities[ValorantAbilitySlot.C] = new ValorantAbility(agent, ValorantAbilitySlot.C, c);
            _abilities[ValorantAbilitySlot.Q] = new ValorantAbility(agent, ValorantAbilitySlot.Q, q);
            _abilities[ValorantAbilitySlot.E] = new ValorantAbility(agent, ValorantAbilitySlot.E, e);
            _abilities[ValorantAbilitySlot.X] = new ValorantAbility(agent, ValorantAbilitySlot.X, x);
            if (passive is not null)
            {
                _abilities[ValorantAbilitySlot.Passive] = new ValorantAbility(agent, ValorantAbilitySlot.Passive, passive);
            }
        }

        public void Equippable(ValorantAbilitySlot slot, params string[] classNames)
        {
            foreach (var className in classNames)
            {
                Add(slot, className, ValorantAbilityObjectRole.Equippable, null);
            }
        }

        public void Cast(ValorantAbilitySlot slot, string className, string? note = null) =>
            Add(slot, className, ValorantAbilityObjectRole.Cast, note);

        public void Area(ValorantAbilitySlot slot, string className, string? note = null) =>
            Add(slot, className, ValorantAbilityObjectRole.Area, note);

        public void Part(ValorantAbilitySlot slot, string className, string? note = null) =>
            Add(slot, className, ValorantAbilityObjectRole.Part, note);

        private void Add(ValorantAbilitySlot slot, string className, ValorantAbilityObjectRole role, string? note)
        {
            var ability = _abilities.TryGetValue(slot, out var known)
                ? known
                : _abilities[slot] = new ValorantAbility(_abilities[ValorantAbilitySlot.C].Agent, slot, "Passive");
            _map.Add(className, new ValorantAbilityObject(className, ability, role, note));
        }
    }
}
