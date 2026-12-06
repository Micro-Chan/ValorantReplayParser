using Replay.Valorant.Abilities;

namespace Replay.Valorant.Combat;

/// <summary>What kind of thing dealt damage.</summary>
public enum ValorantDamageSourceKind
{
    /// <summary>A gun from the buy menu (or the default Classic).</summary>
    Gun,

    /// <summary>The knife.</summary>
    Melee,

    /// <summary>An agent ability, including ability guns (Headhunter, Tour de Force, Overdrive, Blade Storm).</summary>
    Ability,

    /// <summary>The spike detonating.</summary>
    Spike,

    /// <summary>Falling.</summary>
    Fall,

    /// <summary>A map kill volume (falling out of the map).</summary>
    Environment,

    /// <summary>Anything else: a damage type this table does not name, shown by its asset name.</summary>
    Other,
}

/// <summary>The weapon, ability or cause behind a hit.</summary>
/// <param name="Name">Display name: <c>Vandal</c>, <c>Shock Bolt</c>, <c>Spike</c>, or the raw asset name for <see cref="ValorantDamageSourceKind.Other"/>.</param>
/// <param name="Kind">Gun, ability, spike, ...</param>
/// <param name="Ability">The ability (agent, key, name) when <paramref name="Kind"/> is <see cref="ValorantDamageSourceKind.Ability"/>.</param>
public sealed record ValorantDamageSource(string Name, ValorantDamageSourceKind Kind, ValorantAbility? Ability = null)
{
    /// <summary><c>Vandal</c>, or for an ability its name and key: <c>Shock Bolt (Q)</c>.</summary>
    public string Label => Ability?.Label ?? Name;
}

/// <summary>
/// Names the damage type (<c>DmgType_*</c> class) that every damage RPC carries as <c>DamageIcon</c> since 13.10 — the
/// icon the kill feed shows. Ability damage types are tied to a class <see cref="ValorantAbilities"/> already knows, so
/// ability names come from one place. Names checked against 3,600 killing hits in 17 matches and the game's list of
/// damage types (docs/REVERSE_ENGINEERING_NOTES.md "Weapons").
/// </summary>
public static class ValorantDamageSources
{
    private static readonly Dictionary<string, ValorantDamageSource> ByDamageType = Build();

    /// <summary>
    /// The source for a damage type given by short name or path (<c>DmgType_AK</c>, <c>DmgType_AK_C</c>,
    /// <c>/Game/.../DmgType_AK.DmgType_AK_C</c>); null for none, the engine's base <c>DamageType</c> and
    /// <c>DmgType_Instant</c> (objects removed outright: walls, Barrier Mesh, Prowlers).
    /// </summary>
    public static ValorantDamageSource? FromDamageType(string? damageTypePathOrName)
    {
        var name = ShortName(damageTypePathOrName);
        if (name is null || name is "DamageType" or "DmgType_Instant")
        {
            return null;
        }

        if (name.EndsWith("_Console", StringComparison.Ordinal))
        {
            name = name[..^"_Console".Length];
        }

        return ByDamageType.TryGetValue(name, out var source) ? source : new ValorantDamageSource(name, ValorantDamageSourceKind.Other);
    }

    /// <summary>True when <see cref="FromDamageType"/> names the type from its table rather than falling back to the asset name.</summary>
    public static bool IsKnown(string? damageTypePathOrName) =>
        ShortName(damageTypePathOrName) is { } name && ByDamageType.ContainsKey(name);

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

    private static Dictionary<string, ValorantDamageSource> Build()
    {
        var map = new Dictionary<string, ValorantDamageSource>(StringComparer.Ordinal);

        void Gun(string damageType, string name) => map.Add(damageType, new ValorantDamageSource(name, ValorantDamageSourceKind.Gun));

        Gun("DmgType_Glock", "Classic");
        Gun("DmgType_SawedOffShotgun", "Shorty");
        Gun("DmgType_AutomaticPistol", "Frenzy");
        Gun("DmgType_Luger", "Ghost");
        Gun("CompactDmgType", "Bandit");
        Gun("DmgType_Revolver", "Sheriff");
        Gun("DmgType_SubMachineGunVector", "Stinger");
        Gun("DmgType_MP5", "Spectre");
        Gun("DmgType_PumpShotgun", "Bucky");
        Gun("DmgType_AutomaticShotgun", "Judge");
        Gun("DmgType_AssaultRifleBurst", "Bulldog");
        Gun("DmgType_BattleRifle", "Warden");
        Gun("DmgType_DMR", "Guardian");
        Gun("DmgType_ACR", "Phantom");
        Gun("DmgType_AK", "Vandal");
        Gun("DmgType_LeverSniperRifle", "Marshal");
        Gun("DmgType_BoltSniperRifle", "Operator");
        Gun("DmgType_DS", "Outlaw");
        Gun("DmgType_LightMachineGun", "Ares");
        Gun("DmgType_HeavyMachineGun", "Odin");
        Gun("DmgType_HeavyMachineGunPrimaryFire", "Odin");
        map.Add("DmgType_Knife", new ValorantDamageSource("Knife", ValorantDamageSourceKind.Melee));
        map.Add("DmgType_ObjectiveBombPlantExplosion", new ValorantDamageSource("Spike", ValorantDamageSourceKind.Spike));
        map.Add("DmgType_FallDamage", new ValorantDamageSource("Fall", ValorantDamageSourceKind.Fall));
        map.Add("DmgType_Eradication", new ValorantDamageSource("Out of the map", ValorantDamageSourceKind.Environment));

        // Damage type -> a class of the ability in ValorantAbilities. Seen in replays unless marked "game files".
        void Ability(string damageType, string abilityClass)
        {
            var ability = ValorantAbilities.Find(abilityClass)
                ?? throw new InvalidOperationException($"{abilityClass} is not in ValorantAbilities.");
            map.Add(damageType, new ValorantDamageSource(ability.Name, ValorantDamageSourceKind.Ability, ability));
        }

        Ability("DamageType_Gumshoe_4_Tripwire", "Ability_Gumshoe_4_TripWire");
        Ability("DmgType_Aggrobot_PatchDoT", "Ability_Aggrobot_C_ExplodeyPatch");
        Ability("DmgType_Aggrobot_PatchExplosion", "Ability_Aggrobot_C_ExplodeyPatch");
        Ability("DmgType_BountyHunter_Decay_Nightfall", "Ability_BountyHunter_X_WaveForm");
        Ability("DmgType_BountyHunter_Decay_Seize", "Ability_Q_BountyHunter_TetherDivebomb");
        Ability("DmgType_Breach_4_FusionBlast", "Ability_Breach_4_FusionBlast");
        Ability("DmgType_Cashew_E_Missile", "Ability_Cashew_E_Airstrike");
        Ability("DmgType_Cashew_Q_ShellShockGrenade", "Ability_Cashew_Q_ShellShockGrenade");
        Ability("DmgType_Cashew_Q_ShellshockGrenade", "Ability_Cashew_Q_ShellShockGrenade"); // game files (console)
        Ability("DmgType_Cashew_X_Airstrike", "Ability_Cashew_X_Airstrike");
        Ability("DmgType_Clay_4_Projectile_Primary_Explosion", "Ability_Clay_4_ClusterGrenade");
        Ability("DmgType_Clay_4_Projectile_Secondary_Explosion", "Ability_Clay_4_ClusterGrenade");
        Ability("DmgType_Clay_E_Boomba", "Ability_Clay_E_Boomba"); // game files
        Ability("DmgType_Clay_Q_Satchel", "Ability_Clay_Q_Satchel"); // game files
        Ability("DmgType_Clay_X_Rocket", "Ability_Clay_X_RocketLauncher");
        Ability("DmgType_Deadeye_Q_Pistol", "Gun_Deadeye_Q_Pistol");
        Ability("DmgType_Deadeye_Giantslayer", "Gun_Deadeye_X_Giantslayer_Prototype_FireRatePrototype");
        Ability("DmgType_FishingHook", "Ability_Cable_X_FishingHook");
        Ability("DmgType_Grenadier_StickyGrenade", "Ability_Grenadier_Q_BasicSemtex");
        Ability("DmgType_Guide_Q_PossessableScout", "Ability_Guide_Q_PossessableScout");
        Ability("DmgType_Hunter_4_Molotov", "Ability_Hunter_4_BoltExplosive"); // causer: Hunter_4_ExplosiveBolt_Explosion
        Ability("DmgType_Hunter_X_Laser", "Ability_Hunter_X_LaserMulti");
        Ability("DmgType_Killjoy_4_Bees", "Ability_Killjoy_4_RemoteBees_MultiDetonate");
        Ability("DmgType_Turret", "Ability_Killjoy_E_Turret");
        Ability("DmgType_Nox_BarbedWire", "Ability_Nox_BarbedWire");
        Ability("DmgType_OrbitalLaser", "Ability_Sarge_X_OrbitalStrike"); // causer: Sarge_X_OrbitalStrike_Production
        Ability("DmgType_Sarge_X_Orbital", "Ability_Sarge_X_OrbitalStrike"); // game files
        Ability("DmgType_Sarge_Fire", "Ability_Sarge_Q_Molotov_Production"); // game files
        Ability("DmgType_Pandemic_Q_Acid", "Ability_Pandemic_Q_AcidGrenade");
        Ability("DmgType_Phoenix_4_Fire_Production", "Ability_Phoenix_4_Molotov_Production");
        Ability("DmgType_Phoenix_Q_Fire_Production", "Ability_Phoenix_Q_FireballWall_Production");
        Ability("DmgType_Pine_E_RadEater_UtilDestroyer", "Ability_Pine_E_RadEater");
        Ability("DmgType_Pine_Decay_Seize", "Ability_Pine_Q_SeizeTrap"); // game files
        Ability("DmgType_Sequoia_X_ArenaTimeout", "Ability_X_Sequoia_ArenaLineCapture");
        Ability("DmgType_Smonk_Decay_Pulse", "Ability_Q_Smonk_DebuffKnife"); // causer: Smonk_Q_DecayExplosion
        Ability("DmgType_Smonk_X_SelfDamage", "Ability_Smonk_X_ReactiveRes_Engineering");
        Ability("DmgType_Sprinter_4_Tunnel", "Ability_Sprinter_4_Tunnel_Production"); // game files
        Ability("DmgType_Sprinter_X_LightningGun", "Ability_Sprinter_X_LightningGun_Production");
        Ability("DmgType_Wushu_X_Dagger", "Ability_Wushu_X_Dagger_Production");
        Ability("DmgType_Wushu_X_Dagger_Burst", "Ability_Wushu_X_Dagger_Production");
        return map;
    }
}
