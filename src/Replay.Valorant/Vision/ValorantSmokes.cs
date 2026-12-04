namespace Replay.Valorant.Vision;

/// <summary>A smoke kind: who casts it and the sphere that blocks sight.</summary>
/// <param name="ClassName">The smoke actor's class, e.g. <c>GameObject_Smonk_NewSmoke_C</c>.</param>
/// <param name="Agent">Agent display name.</param>
/// <param name="Ability">Ability display name.</param>
/// <param name="Key">Ability key: C, Q, E or X.</param>
/// <param name="RadiusCm">Radius of the sight-blocking sphere in cm (100 = 1 m).</param>
/// <param name="DelaySeconds">Time from the actor spawning until the smoke starts to form.</param>
/// <param name="ExpandSeconds">Time the smoke takes to grow to full size once it starts.</param>
/// <param name="IsFake">Astra's Dissipate: a fake smoke that blocks sight for about 2 s.</param>
/// <param name="IsPostDeath">Clove's Ruse cast while dead (Not Dead Yet not used): shorter.</param>
public sealed record ValorantSmokeInfo(
    string ClassName,
    string Agent,
    string Ability,
    char Key,
    double RadiusCm,
    double DelaySeconds,
    double ExpandSeconds,
    bool IsFake = false,
    bool IsPostDeath = false)
{
    /// <summary>
    /// Sight-blocking radius <paramref name="secondsSinceSpawn"/> after the actor spawned: 0 before the smoke forms,
    /// growing linearly to <see cref="RadiusCm"/>. The shrink at the end is not modelled (the actor closes).
    /// </summary>
    public double RadiusAt(double secondsSinceSpawn)
    {
        var forming = secondsSinceSpawn - DelaySeconds;
        if (forming <= 0)
        {
            return 0;
        }

        return ExpandSeconds <= 0 || forming >= ExpandSeconds ? RadiusCm : RadiusCm * forming / ExpandSeconds;
    }
}

/// <summary>
/// Sight-blocking smokes, from the 13.11 game files: each smoke actor has a <c>VisionBlockingSphere</c> (radius 1,
/// scaled to the size in cm) and <c>SmokeDelayTime</c> / <c>SmokeExpandDuration</c> settings; the shared parent
/// <c>GameObject_NewSmokeZone_Parent</c> gives 410 cm, 0.5 s and 0.5 s to smokes that don't override them. Each smoke
/// is an actor spawned at its final position and closed when it ends. Viper's Poison Cloud (an orb switched on and
/// off) and walls (Toxic Screen, Blaze, High Tide, Astral Divide) are not covered.
/// </summary>
public static class ValorantSmokes
{
    private static readonly ValorantSmokeInfo[] All =
    [
        new("GameObject_Smonk_NewSmoke_C", "Clove", "Ruse", 'E', 410, 1, 0.75),
        new("GameObject_Smonk_NewSmoke_PDS_C", "Clove", "Ruse", 'E', 410, 1, 0.75, IsPostDeath: true),
        new("GameObject_Sarge_4_Smoke_ProductionNEW_C", "Brimstone", "Sky Smoke", 'E', 410, 1, 0.75),
        new("Zone_Wraith_4_Smoke_C", "Omen", "Dark Cover", 'E', 410, 0.3, 0.5),
        new("GameObject_Wushu_4_SmokeZone_C", "Jett", "Cloudburst", 'C', 335, 0, 0.6),
        new("GameObject_Rift_E_SmokeZone_C", "Astra", "Nebula", 'E', 475, 0, 0.75),
        new("GameObject_Rift_E_SmokeZone_Fake_C", "Astra", "Dissipate", 'E', 475, 0, 0.75, IsFake: true),
        new("GameObject_Mage_E_WorldSmoke_C", "Harbor", "Cove", 'E', 460, 0.5, 0.5),
        new("GameObject_Iris_E_Smoke_C", "Miks", "Waveform", 'E', 410, 1, 0.75),
    ];

    private static readonly Dictionary<string, ValorantSmokeInfo> ByClass = All.ToDictionary(s => s.ClassName, StringComparer.Ordinal);

    /// <summary>Every smoke kind.</summary>
    public static IReadOnlyList<ValorantSmokeInfo> Kinds => All;

    /// <summary>
    /// The smoke for an actor class: a short name (<c>GameObject_Smonk_NewSmoke_C</c>, optionally with
    /// <c>Default__</c>) or a full object path; null when it is not a smoke.
    /// </summary>
    public static ValorantSmokeInfo? FromClass(string? classNameOrPath)
    {
        if (string.IsNullOrEmpty(classNameOrPath))
        {
            return null;
        }

        var name = classNameOrPath[(classNameOrPath.LastIndexOf('.') + 1)..];
        if (name.StartsWith("Default__", StringComparison.Ordinal))
        {
            name = name["Default__".Length..];
        }

        return ByClass.GetValueOrDefault(name);
    }
}
