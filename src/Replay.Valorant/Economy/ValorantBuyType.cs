namespace Replay.Valorant.Economy;

/// <summary>How much a team bought, by the summed shop value of all five loadouts.</summary>
public enum ValorantBuyType
{
    /// <summary>Under 5,000.</summary>
    Eco,

    /// <summary>5,000 to under 10,000.</summary>
    SemiEco,

    /// <summary>10,000 to under 20,000.</summary>
    SemiBuy,

    /// <summary>20,000 or more.</summary>
    FullBuy,
}

/// <summary>
/// Team buy type from team loadout value, using the bands vlr.gg uses for match economy pages (eco 0–5k, semi-eco
/// 5–10k, semi-buy 10–20k, full buy 20k+). Pistol rounds are not classified here.
/// </summary>
public static class ValorantBuyTypes
{
    /// <summary>The buy type for a team's summed loadout value.</summary>
    public static ValorantBuyType FromTeamLoadoutValue(int value) => value switch
    {
        < 5000 => ValorantBuyType.Eco,
        < 10000 => ValorantBuyType.SemiEco,
        < 20000 => ValorantBuyType.SemiBuy,
        _ => ValorantBuyType.FullBuy,
    };

    /// <summary><c>eco</c>, <c>semi-eco</c>, <c>semi-buy</c>, <c>full buy</c>.</summary>
    public static string Label(this ValorantBuyType type) => type switch
    {
        ValorantBuyType.Eco => "eco",
        ValorantBuyType.SemiEco => "semi-eco",
        ValorantBuyType.SemiBuy => "semi-buy",
        _ => "full buy",
    };
}
