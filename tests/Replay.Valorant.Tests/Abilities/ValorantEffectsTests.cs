using Replay.Valorant.Abilities;

namespace Replay.Valorant.Tests.Abilities;

public sealed class ValorantEffectsTests
{
    [TestCase("Buff_Global_Concuss", ValorantEffectCategory.Stun)]
    [TestCase("Debuff_Nox_BarbedWire", ValorantEffectCategory.Slow)]
    [TestCase("Buff_Guide_X_Pack_Nearsight", ValorantEffectCategory.Nearsight)]
    [TestCase("Buff_Smonk_X_FightingStateTracker", ValorantEffectCategory.AbilityState)]
    [TestCase("Buff_DelayDeathUltPointReward", ValorantEffectCategory.Internal)]
    public void Find_ReturnsTheCategory(string effectName, ValorantEffectCategory category) =>
        Assert.That(ValorantEffects.Find(effectName)!.Category, Is.EqualTo(category));

    [TestCase("Buff_Assist_Smoke_Smonk")]
    [TestCase("buff_global_concuss")]
    [TestCase("")]
    [TestCase(null)]
    public void Find_ReturnsNullForUntaggedEffects(string? effectName) =>
        Assert.That(ValorantEffects.Find(effectName), Is.Null);

    [Test]
    public void EveryEntry_HasALabel() =>
        Assert.That(ValorantEffects.All.Where(info => string.IsNullOrWhiteSpace(info.Label)), Is.Empty);
}
