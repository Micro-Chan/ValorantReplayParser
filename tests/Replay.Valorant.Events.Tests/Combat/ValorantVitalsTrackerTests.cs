using Replay.Valorant.Economy;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Economy;

namespace Replay.Valorant.Events.Tests.Combat;

public sealed class ValorantVitalsTrackerTests
{
    private const uint Fade = 7;
    private const uint HealthSection = 1;
    private const uint ArmorSection = 2;

    [Test]
    public void RegenShield_RefillsTwentyPerSecond_WhileTheGameShowsItsRefillEffect()
    {
        var vitals = WithRegenShield();
        Hit(vitals, 10, health: (100, 85), armor: (25, 0));
        Assert.That(vitals.Current(Fade), Is.EqualTo(new ValorantVitals(85, 0, 0, RegenPending: 25)));

        vitals.StartRefill(Fade, 13);
        vitals.SetTime(13.5f);
        Assert.That(vitals.Current(Fade), Is.EqualTo(new ValorantVitals(85, 10, 0, RegenPending: 15)));

        vitals.EndRefill(Fade, 14.25f);
        vitals.SetTime(20);
        Assert.That(vitals.Current(Fade), Is.EqualTo(new ValorantVitals(85, 25, 0, RegenPending: 0)));
    }

    [Test]
    public void RegenShield_ReserveOfFiftyRunsOut_AndComesBackFullNextRound()
    {
        var vitals = WithRegenShield();
        foreach (var start in new[] { 10f, 20f })
        {
            Hit(vitals, start, health: (100, 100), armor: (25, 0));
            vitals.StartRefill(Fade, start + 3);
            vitals.EndRefill(Fade, start + 4.25f);
        }

        Hit(vitals, 30, health: (100, 90), armor: (25, 0));
        Assert.That(vitals.Current(Fade), Is.EqualTo(new ValorantVitals(90, 0, 0, RegenPending: 0)), "reserve spent");

        vitals.OnLoadout(Fade, new ValorantLoadoutItem(ValorantShop.Find("PlasmaArmorItem")!, null, BoughtThisRound: false));
        Assert.That(vitals.Current(Fade), Is.EqualTo(new ValorantVitals(90, 25, 0, RegenPending: 0)), "kept shield is full again");
        Hit(vitals, 100, health: (100, 100), armor: (25, 5));
        Assert.That(vitals.Current(Fade).RegenPending, Is.EqualTo(20));
    }

    [Test]
    public void RegenShield_HitDuringARefill_GivesTheExactArmor_AndUsesThePartOfTheReserveAlreadyRefilled()
    {
        var vitals = WithRegenShield();
        Hit(vitals, 10, health: (100, 100), armor: (25, 0));
        vitals.StartRefill(Fade, 13);
        vitals.SetTime(13.5f);
        Hit(vitals, 13.5f, health: (100, 95), armor: (10, 0));
        vitals.EndRefill(Fade, 13.5f);

        Assert.That(vitals.Current(Fade), Is.EqualTo(new ValorantVitals(95, 0, 0, RegenPending: 25)));
        vitals.StartRefill(Fade, 16.5f);
        vitals.EndRefill(Fade, 17.75f);
        Hit(vitals, 30, health: (95, 95), armor: (25, 0));
        Assert.That(vitals.Current(Fade).RegenPending, Is.EqualTo(15), "50 - 10 - 25");
    }

    [Test]
    public void OtherArmor_HasNoRefill()
    {
        var vitals = new ValorantVitalsTracker();
        vitals.OnLoadout(Fade, new ValorantLoadoutItem(ValorantShop.Find("LightArmorItem")!, null, BoughtThisRound: true));
        Hit(vitals, 10, health: (100, 90), armor: (25, 0));
        vitals.StartRefill(Fade, 13);
        vitals.EndRefill(Fade, 14.25f);
        Assert.That(vitals.Current(Fade), Is.EqualTo(new ValorantVitals(90, 0, 0)));
    }

    private static ValorantVitalsTracker WithRegenShield()
    {
        var vitals = new ValorantVitalsTracker();
        vitals.OnLoadout(Fade, new ValorantLoadoutItem(ValorantShop.Find("PlasmaArmorItem")!, null, BoughtThisRound: true));
        return vitals;
    }

    private static void Hit(ValorantVitalsTracker vitals, float time, (float Before, float After) health, (float Before, float After) armor)
    {
        vitals.SetTime(time);
        vitals.Apply(Fade, [
            new ValorantSectionChange(HealthSection, ValorantVitalsPool.Health, health.Before, health.After),
            new ValorantSectionChange(ArmorSection, ValorantVitalsPool.Armor, armor.Before, armor.After),
        ], isHit: true);
    }
}
