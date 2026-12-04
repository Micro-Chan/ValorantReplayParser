using Replay.Models.Unreal;

namespace Replay.Valorant.Maps;

/// <summary>A named map callout: the point valorant-api.com gives for it, in world coordinates.</summary>
/// <param name="SuperRegion">Area: <c>A</c>, <c>B</c>, <c>C</c>, <c>Mid</c>, <c>Attacker Side</c>, <c>Defender Side</c>.</param>
/// <param name="Region">Name within the area, e.g. <c>Site</c>, <c>Main</c>, <c>Spawn</c>.</param>
/// <param name="X">World X of the callout's point.</param>
/// <param name="Y">World Y of the callout's point.</param>
/// <param name="Z">World Z of the callout's point.</param>
public sealed record ValorantCallout(string SuperRegion, string Region, double X, double Y, double Z)
{
    /// <summary>Full name, e.g. <c>A Site</c>, <c>Mid Top</c>, <c>Attacker Side Spawn</c>.</summary>
    public string Name => $"{SuperRegion} {Region}";
}

/// <summary>
/// Map callouts. <see cref="RegionName"/> names the game's own callout region (the area the game tracks each player
/// in); <see cref="Nearest"/> names any point by its closest callout, which is an estimate: callouts are single points,
/// not areas.
/// </summary>
public static partial class ValorantCallouts
{
    /// <summary>
    /// The map codename for a codename, a level path (<c>/Game/Maps/Juliett/Juliett</c>) or any level in the map's
    /// folder (<c>/Game/Maps/Triad/Triad_Callout_Volumes</c>): the folder the level is in.
    /// </summary>
    public static string? MapCodename(string? mapOrLevelPath)
    {
        if (string.IsNullOrEmpty(mapOrLevelPath))
        {
            return null;
        }

        var last = mapOrLevelPath.LastIndexOf('/');
        if (last < 0)
        {
            return mapOrLevelPath;
        }

        var folderStart = mapOrLevelPath.LastIndexOf('/', last - 1) + 1;
        return mapOrLevelPath[folderStart..last];
    }

    /// <summary>The callouts of a map, empty when unknown.</summary>
    public static IReadOnlyList<ValorantCallout> ForMap(string? mapOrLevelPath) =>
        MapCodename(mapOrLevelPath) is { } map && PointsByMap.TryGetValue(map, out var points) ? points : [];

    /// <summary>
    /// The callout name of one of the game's callout region actors (e.g. <c>BP_CalloutRegion7</c> on Sunset is
    /// <c>A Alley</c>), or null when that region has not been identified.
    /// </summary>
    public static string? RegionName(string? mapOrLevelPath, string? regionActorName) =>
        regionActorName is not null && MapCodename(mapOrLevelPath) is { } map &&
        RegionsByMap.TryGetValue(map, out var regions) && regions.TryGetValue(regionActorName, out var name)
            ? name
            : null;

    /// <summary>The callout whose point is closest to a location on the floor plan, or null for an unknown map.</summary>
    public static ValorantCallout? Nearest(string? mapOrLevelPath, FVector location) =>
        ForMap(mapOrLevelPath).MinBy(callout =>
            (callout.X - location.X) * (callout.X - location.X) + (callout.Y - location.Y) * (callout.Y - location.Y));
}
