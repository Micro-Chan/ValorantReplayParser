namespace Replay.Models.Unreal;

/// <summary>
/// Unreal's <c>EVectorQuantization</c>: how precisely a replicated location was packed. The replay does not record it;
/// it is a per-actor setting (<c>FRepMovement::LocationQuantizationLevel</c>), so each descriptor states it.
/// </summary>
public enum EVectorQuantization
{
    /// <summary>Whole centimetres (Unreal's default; VALORANT projectiles, smokes, zones and weapon drops).</summary>
    RoundWholeNumber,

    /// <summary>One decimal.</summary>
    RoundOneDecimal,

    /// <summary>Two decimals (VALORANT ability pawns: turrets, Prowlers, Boom Bot, Wingman, decoys).</summary>
    RoundTwoDecimals,
}
