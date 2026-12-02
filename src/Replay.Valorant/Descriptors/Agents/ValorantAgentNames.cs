namespace Replay.Valorant.Descriptors.Agents;

/// <summary>Maps VALORANT internal agent codenames, as used in asset paths, to display names.</summary>
public static class ValorantAgentNames
{
    private static readonly Dictionary<string, string> DisplayNames = new(StringComparer.Ordinal)
    {
        ["Aggrobot"] = "Gekko",
        ["BountyHunter"] = "Fade",
        ["Breach"] = "Breach",
        ["Cable"] = "Deadlock",
        ["Cashew"] = "Tejo",
        ["Clay"] = "Raze",
        ["Deadeye"] = "Chamber",
        ["Grenadier"] = "KAY/O",
        ["Guide"] = "Skye",
        ["Gumshoe"] = "Cypher",
        ["Hunter"] = "Sova",
        ["Iris"] = "Miks",
        ["Killjoy"] = "Killjoy",
        ["Mage"] = "Harbor",
        ["Nox"] = "Vyse",
        ["Pandemic"] = "Viper",
        ["Paprika"] = "Hush",
        ["Phoenix"] = "Phoenix",
        ["Pine"] = "Veto",
        ["Rift"] = "Astra",
        ["Sarge"] = "Brimstone",
        ["Sequoia"] = "Iso",
        ["Smonk"] = "Clove",
        ["Sprinter"] = "Neon",
        ["Stealth"] = "Yoru",
        ["Terra"] = "Waylay",
        ["Thorne"] = "Sage",
        ["Vampire"] = "Reyna",
        ["Wraith"] = "Omen",
        ["Wushu"] = "Jett",
    };

    /// <summary>Other spellings of a codename seen in asset names: Gekko's character is <c>AggroBot_PC</c>.</summary>
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
    {
        ["AggroBot"] = "Gekko",
    };

    /// <summary>All known codenames and their display names.</summary>
    public static IReadOnlyDictionary<string, string> ByCodename => DisplayNames;

    /// <summary>Display name for a codename such as <c>BountyHunter</c>, or null when unknown.</summary>
    public static string? FromCodename(string codename) => DisplayNames.GetValueOrDefault(codename);

    /// <summary>
    /// Finds the agent an asset belongs to from its path or name, e.g.
    /// <c>/Game/Characters/BountyHunter/BountyHunter_PC.BountyHunter_PC_C</c>,
    /// <c>Default__Pawn_BountyHunter_4_WolfHound_C</c> or <c>Ability_Q_Smonk_DebuffKnife</c>.
    /// </summary>
    /// <returns>The display name, or null when no codename appears as an underscore- or slash-delimited token.</returns>
    public static string? FromAssetPath(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        foreach (var token in path.Split(['/', '.', '_'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (DisplayNames.TryGetValue(token, out var name) || Aliases.TryGetValue(token, out name))
            {
                return name;
            }
        }

        return null;
    }
}
