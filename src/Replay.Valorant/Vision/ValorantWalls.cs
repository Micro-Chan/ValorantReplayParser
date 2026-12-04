namespace Replay.Valorant.Vision;

/// <summary>A wall kind that blocks sight: who casts it and how long it stands.</summary>
/// <param name="ClassName">The wall manager actor's class, e.g. <c>GameObject_Phoenix_Q_FlameWallManager_Production_C</c>.</param>
/// <param name="Agent">Agent display name.</param>
/// <param name="Ability">Ability display name.</param>
/// <param name="Key">Ability key: C, Q, E or X.</param>
/// <param name="DurationSeconds">How long the wall stands after its last segment is placed.</param>
/// <param name="SegmentLengthCm">Length of one segment along the wall (the spacing of its points), in cm.</param>
/// <param name="HeightCm">Height of the wall above a segment's point, in cm.</param>
public sealed record ValorantWallInfo(
    string ClassName,
    string Agent,
    string Ability,
    char Key,
    double DurationSeconds,
    double SegmentLengthCm,
    double HeightCm);

/// <summary>
/// Walls that block sight and are built point by point (<c>MulticastAddSmokeScreenPoint</c> on the wall manager).
/// Phoenix's Blaze is steerable like Harbor's High Tide, only shorter (user, 2026-12-05); it stands 8 s (wiki).
/// Viper's Toxic Screen, Harbor's High Tide and Astra's Cosmic Divide are not decoded yet; Deadlock's Barrier Mesh
/// does not block sight.
/// </summary>
public static class ValorantWalls
{
    /// <summary>Phoenix Blaze (C).</summary>
    public static readonly ValorantWallInfo Blaze = new(
        "GameObject_Phoenix_Q_FlameWallManager_Production_C", "Phoenix", "Blaze", 'C',
        DurationSeconds: 8, SegmentLengthCm: 125, HeightCm: 450);

    /// <summary>Every known wall kind.</summary>
    public static IReadOnlyList<ValorantWallInfo> Kinds { get; } = [Blaze];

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
