namespace Replay.Valorant.Vision;

/// <summary>A wall kind that blocks sight: who casts it and when it stands.</summary>
/// <param name="ClassName">The wall manager actor's class, e.g. <c>GameObject_Phoenix_Q_FlameWallManager_Production_C</c>.</param>
/// <param name="Agent">Agent display name.</param>
/// <param name="Ability">Ability display name.</param>
/// <param name="Key">Ability key: C, Q, E or X.</param>
/// <param name="DurationSeconds">
/// How long the wall stands after its last segment is placed (game files: <c>WallDuration</c>); null for a wall the
/// caster turns on and off (<paramref name="Toggled"/>). The caster dying does not end it early (user, 2026-12-05).
/// </param>
/// <param name="SegmentLengthCm">Length of one segment along the wall (the spacing of its points), in cm.</param>
/// <param name="HeightCm">Height of the wall above a segment's point, in cm.</param>
/// <param name="Toggled">The wall goes up and down with the manager's <c>WallActivated</c> (Viper).</param>
/// <param name="UpDelaySeconds">Toggled walls: time from switching on until it blocks sight (<c>WallDelay</c>).</param>
/// <param name="DownDelaySeconds">
/// Toggled walls: time from switching off until it stops blocking (<c>WallDeactivationDelay</c> + <c>DissolveTime</c>).
/// </param>
public sealed record ValorantWallInfo(
    string ClassName,
    string Agent,
    string Ability,
    char Key,
    double? DurationSeconds,
    double SegmentLengthCm,
    double HeightCm,
    bool Toggled = false,
    double UpDelaySeconds = 0,
    double DownDelaySeconds = 0);

/// <summary>
/// Walls that block sight and are built point by point (<c>MulticastAddSmokeScreenPoint</c> on the wall manager).
/// Phoenix's Blaze is steerable like Harbor's High Tide, only shorter (user, 2026-12-05). Durations and delays are the
/// managers' class defaults in the 13.11 game files. Astra's Cosmic Divide is not decoded yet; Deadlock's Barrier Mesh
/// does not block sight.
/// </summary>
public static class ValorantWalls
{
    /// <summary>Phoenix Blaze (C).</summary>
    public static readonly ValorantWallInfo Blaze = new(
        "GameObject_Phoenix_Q_FlameWallManager_Production_C", "Phoenix", "Blaze", 'C',
        DurationSeconds: 8, SegmentLengthCm: 125, HeightCm: 450);

    /// <summary>Harbor High Tide (Q): segments ~2 m apart along the path Harbor steers (<c>MulticastAddAnchor</c>).</summary>
    public static readonly ValorantWallInfo HighTide = new(
        "GameObject_Mage_Q_WallManager_C", "Harbor", "High Tide", 'Q',
        DurationSeconds: 15, SegmentLengthCm: 200, HeightCm: 600);

    /// <summary>
    /// Viper Toxic Screen (E): a straight line of segments 2 m apart, placed at the cast; it blocks sight while Viper
    /// has it on (1 s after switching on, until 1.8 s after switching off).
    /// </summary>
    public static readonly ValorantWallInfo ToxicScreen = new(
        "GameObject_Pandemic_E_SmokeScreenManager_C", "Viper", "Toxic Screen", 'E',
        DurationSeconds: null, SegmentLengthCm: 200, HeightCm: 800, Toggled: true, UpDelaySeconds: 1.0, DownDelaySeconds: 1.8);

    /// <summary>Every known wall kind.</summary>
    public static IReadOnlyList<ValorantWallInfo> Kinds { get; } = [Blaze, HighTide, ToxicScreen];

    /// <summary>The wall kind for a manager class name or path, or null.</summary>
    public static ValorantWallInfo? FromClass(string? classNameOrPath)
    {
        if (string.IsNullOrEmpty(classNameOrPath))
        {
            return null;
        }

        var name = classNameOrPath[(classNameOrPath.LastIndexOfAny(['.', '/']) + 1)..];
        if (!name.EndsWith("_C", StringComparison.Ordinal))
        {
            name += "_C";
        }

        return Kinds.FirstOrDefault(k => string.Equals(k.ClassName, name, StringComparison.Ordinal));
    }
}
