using Replay.Valorant.Abilities;
using Replay.Valorant.Combat;

namespace Replay.Valorant.Tests.Combat;

public sealed class ValorantDamageSourcesTests
{
    [TestCase("DmgType_AK", "Vandal", ValorantDamageSourceKind.Gun)]
    [TestCase("Default__DmgType_ACR_C", "Phantom", ValorantDamageSourceKind.Gun)]
    [TestCase("/Game/X/CompactDmgType.CompactDmgType_C", "Bandit", ValorantDamageSourceKind.Gun)]
    [TestCase("DmgType_HeavyMachineGunPrimaryFire", "Odin", ValorantDamageSourceKind.Gun)]
    [TestCase("DmgType_Knife", "Knife", ValorantDamageSourceKind.Melee)]
    [TestCase("DmgType_ObjectiveBombPlantExplosion", "Spike", ValorantDamageSourceKind.Spike)]
    [TestCase("DmgType_FallDamage", "Fall", ValorantDamageSourceKind.Fall)]
    [TestCase("DmgType_Eradication", "Out of the map", ValorantDamageSourceKind.Environment)]
    [TestCase("DmgType_Hunter_4_Molotov", "Shock Bolt (Q)", ValorantDamageSourceKind.Ability)]
    [TestCase("DmgType_Wushu_X_Dagger_Burst", "Blade Storm (X)", ValorantDamageSourceKind.Ability)]
    [TestCase("DmgType_Deadeye_Q_Pistol_Console", "Headhunter (Q)", ValorantDamageSourceKind.Ability)]
    [TestCase("DmgType_Phoenix_Q_Fire_Production", "Blaze (C)", ValorantDamageSourceKind.Ability)]
    [TestCase("DmgType_OrbitalLaser", "Orbital Strike (X)", ValorantDamageSourceKind.Ability)]
    [TestCase("DmgType_Pandemic_Decay", "DmgType_Pandemic_Decay", ValorantDamageSourceKind.Other)]
    public void Names(string damageType, string label, ValorantDamageSourceKind kind)
    {
        var source = ValorantDamageSources.FromDamageType(damageType);
        Assert.Multiple(() =>
        {
            Assert.That(source!.Label, Is.EqualTo(label));
            Assert.That(source.Kind, Is.EqualTo(kind));
        });
    }

    [TestCase(null)]
    [TestCase("/Script/Engine.DamageType")]
    [TestCase("DmgType_Instant_C")]
    public void NamesNothing(string? damageType) =>
        Assert.That(ValorantDamageSources.FromDamageType(damageType), Is.Null);

    [Test]
    public void AbilityCarriesItsAgent() =>
        Assert.That(ValorantDamageSources.FromDamageType("DmgType_Clay_X_Rocket")!.Ability,
            Is.EqualTo(new ValorantAbility("Raze", ValorantAbilitySlot.X, "Showstopper")));
}
