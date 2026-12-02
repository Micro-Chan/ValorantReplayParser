namespace Replay.Valorant.Maps;

/// <summary>What a map object does.</summary>
public enum ValorantMapObjectKind
{
    /// <summary>A panel that blocks bullets until broken and comes back every round (Haven Garage doors).</summary>
    BreakablePanel,

    /// <summary>A shootable or usable switch that moves a door or wall (Summit, Lotus, Sunset).</summary>
    Switch,

    /// <summary>A door or wall that never takes damage: opened by proximity (Bind) or dropped by a switch (Summit).</summary>
    Door,
}

/// <summary>A named object placed in a map.</summary>
/// <param name="Map">Map codename, e.g. <c>Triad</c> (Haven).</param>
/// <param name="ActorName">Level actor name, or a prefix ending in <c>*</c> for every actor that starts with it.</param>
/// <param name="Name">What players call it, e.g. "Garage left door panel".</param>
/// <param name="Kind">What it does.</param>
/// <param name="WhenBroken">What breaking it does to the map, e.g. "Mid wall dropped", when more than the object itself.</param>
public sealed record ValorantMapObject(
    string Map,
    string ActorName,
    string Name,
    ValorantMapObjectKind Kind,
    string? WhenBroken = null);

/// <summary>Map display names and the objects placed in maps (see docs/GAME_SEMANTICS.md).</summary>
public static class ValorantMapObjects
{
    private static readonly Dictionary<string, string> MapNames = new(StringComparer.Ordinal)
    {
        ["Ascent"] = "Ascent", ["Bonsai"] = "Split", ["Canyon"] = "Fracture", ["Duality"] = "Bind",
        ["Foxtrot"] = "Breeze", ["Infinity"] = "Abyss", ["Jam"] = "Lotus", ["Juliett"] = "Sunset",
        ["Pitt"] = "Pearl", ["Plummet"] = "Summit", ["Port"] = "Icebox", ["Rook"] = "Corrode", ["Triad"] = "Haven",
    };

    private static readonly ValorantMapObject[] Objects =
    [
        // Haven: the Garage door panels stop wallbangs at round start; the Mid Window panel (added in 12.00) stops
        // spawn kills through the wall. Each was identified from one shot (441b7788 R1 0:50, R7 9:36, R8 11:07).
        new("Triad", "RespawningWallPlate2_2", "Garage left door panel", ValorantMapObjectKind.BreakablePanel),
        new("Triad", "RespawningWallPlate_7", "Garage right door panel", ValorantMapObjectKind.BreakablePanel),
        new("Triad", "RespawningWallPlate_3", "Mid Window panel", ValorantMapObjectKind.BreakablePanel),

        // Summit: shooting a switch breaks it for the round and drops its wall, which stays closed until the next round.
        new("Plummet", "RespawningPlummetShootable3_UAID_2C58B90EE7EFB27102_1196016197", "Mid wall switch",
            ValorantMapObjectKind.Switch, "Mid wall dropped, closed for the rest of the round"),
        new("Plummet", "RespawningPlummetShootable_UAID_2C58B90EE7EFB27102_1196006193", "A wall switch",
            ValorantMapObjectKind.Switch, "A wall dropped, closed for the rest of the round"),
        new("Plummet", "RespawningPlummetShootable3_UAID_6C0B5E47C55E739602_1917444138", "B wall switch",
            ValorantMapObjectKind.Switch, "B wall dropped, closed for the rest of the round"),
        new("Plummet", "RespawningPlummetShootable*", "wall switch", ValorantMapObjectKind.Switch,
            "its wall dropped, closed for the rest of the round"),
        new("Plummet", "DescentBox*", "droppable wall", ValorantMapObjectKind.Door),

        // Abyss: breakable vent doors (323cb5b5 R2 2:27 and 2:32, Omen A).
        new("Infinity", "RespawningWallPlate_2", "A Heaven vent door", ValorantMapObjectKind.BreakablePanel),
        new("Infinity", "RespawningWallPlate2", "Catwalk vent door", ValorantMapObjectKind.BreakablePanel),

        // Bind: doors that open when a player or object is near; they take no damage and can be wallbanged.
        new("Duality", "TimedDoorEvac_822", "B Short teleporter door", ValorantMapObjectKind.Door),
        new("Duality", "TimedDoorEvac3", "A Showers door", ValorantMapObjectKind.Door),

        // Lotus and Sunset: kinds from the classes; locations unconfirmed.
        new("Jam", "RespawningWallPlate*", "breakable wall", ValorantMapObjectKind.BreakablePanel),
        new("Jam", "Switch_HiddenTemple*", "rotating door switch", ValorantMapObjectKind.Switch),
        new("Juliett", "Switch_BlackMarket*", "door switch", ValorantMapObjectKind.Switch),
    ];

    /// <summary>Every named map object.</summary>
    public static IReadOnlyList<ValorantMapObject> All => Objects;

    /// <summary>The map codename in a level path: <c>/Game/Maps/Triad/Triad</c> becomes <c>Triad</c>.</summary>
    public static string? MapCodename(string? levelPath) =>
        string.IsNullOrEmpty(levelPath) ? null : levelPath[(levelPath.LastIndexOf('/') + 1)..];

    /// <summary>The map's display name, e.g. Haven for <c>Triad</c> or <c>/Game/Maps/Triad/Triad</c>.</summary>
    public static string? MapName(string? mapOrLevelPath) =>
        MapCodename(mapOrLevelPath) is { } code ? MapNames.GetValueOrDefault(code, code) : null;

    /// <summary>The named object for a level actor on a map, or null when it has not been identified.</summary>
    public static ValorantMapObject? Find(string? mapOrLevelPath, string? actorName)
    {
        var map = MapCodename(mapOrLevelPath);
        if (map is null || string.IsNullOrEmpty(actorName))
        {
            return null;
        }

        return Objects.FirstOrDefault(o => o.Map == map && o.ActorName == actorName) ??
               Objects.FirstOrDefault(o => o.Map == map && o.ActorName.EndsWith('*') &&
                                           actorName.StartsWith(o.ActorName[..^1], StringComparison.Ordinal));
    }

    /// <summary>
    /// The object's name, or its level actor name without the editor's <c>_UAID_</c> suffix when not identified.
    /// </summary>
    public static string Describe(string? mapOrLevelPath, string actorName)
    {
        if (Find(mapOrLevelPath, actorName) is { } known)
        {
            return known.Name;
        }

        var uaid = actorName.IndexOf("_UAID_", StringComparison.Ordinal);
        return uaid > 0 ? actorName[..uaid] : actorName;
    }
}
