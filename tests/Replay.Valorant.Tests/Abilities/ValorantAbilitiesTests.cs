using Replay.Valorant.Abilities;
using Replay.Valorant.Descriptors.Agents;

namespace Replay.Valorant.Tests.Abilities;

public sealed class ValorantAbilitiesTests
{
    [TestCase("Ability_E_BountyHunter_ReconDivebomb", "Fade", ValorantAbilitySlot.E, "Haunt")]
    [TestCase("Default__Projectile_Nox_BarbedWire_C", "Vyse", ValorantAbilitySlot.C, "Razorvine")]
    [TestCase("/Game/Characters/Smonk/GameObject_Smonk_NewSmoke.GameObject_Smonk_NewSmoke_C", "Clove", ValorantAbilitySlot.E, "Ruse")]
    [TestCase("Ability_Paprika_4_PullBlast", "Hush", ValorantAbilitySlot.C, "Flow")]
    [TestCase("Projectile_Paprika_Q_RedirectFlash_Underhand", "Hush", ValorantAbilitySlot.Q, "Flashbulb")]
    [TestCase("Ability_Paprika_E_RedirectPull", "Hush", ValorantAbilitySlot.E, "Displacement")]
    [TestCase("GameObject_Paprika_X_LevitateZone", "Hush", ValorantAbilitySlot.X, "Suspension")]
    [TestCase("Projectile_C_Grenadier_Flash_Underhand", "KAY/O", ValorantAbilitySlot.C, "FLASH/drive")]
    [TestCase("Projectile_Wraith_4_Smoke", "Omen", ValorantAbilitySlot.E, "Dark Cover")]
    [TestCase("GameObject_Thorne_E_Wall_Fortifying", "Sage", ValorantAbilitySlot.C, "Barrier Orb")]
    [TestCase("Projectile_Thorne_4_SlowFIeld_Production", "Sage", ValorantAbilitySlot.Q, "Slow Orb")]
    [TestCase("Pawn_Guide_Q_PossessableScout", "Skye", ValorantAbilitySlot.Q, "Trailblazer")]
    [TestCase("GameObject_Pine_4_UsableTeleport", "Veto", ValorantAbilitySlot.C, "Crosscut")]
    [TestCase("Projectile_Pine_Q_TrapGrenade", "Veto", ValorantAbilitySlot.Q, "Chokehold")]
    [TestCase("Pawn_Pine_E_RadEater", "Veto", ValorantAbilitySlot.E, "Interceptor")]
    // Asset slot letters are not the in-game keys for these:
    [TestCase("Ability_Clay_4_ClusterGrenade", "Raze", ValorantAbilitySlot.E, "Paint Shells")]
    [TestCase("Pawn_Clay_E_Boomba", "Raze", ValorantAbilitySlot.C, "Boom Bot")]
    [TestCase("Ability_Sarge_4_MapTargetSmoke_Production", "Brimstone", ValorantAbilitySlot.E, "Sky Smoke")]
    [TestCase("Projectile_Phoenix_4_Molotov_Production", "Phoenix", ValorantAbilitySlot.E, "Hot Hands")]
    [TestCase("Pawn_Hunter_E_Drone", "Sova", ValorantAbilitySlot.C, "Owl Drone")]
    public void Find_MapsClassesToTheInGameAbility(string className, string agent, ValorantAbilitySlot slot, string name) =>
        Assert.That(ValorantAbilities.Find(className), Is.EqualTo(new ValorantAbility(agent, slot, name)));

    [TestCase("Debuff_GrievousWounds")]
    [TestCase("AssaultRifle_AK")]
    [TestCase("Smonk_PC")]
    [TestCase("")]
    [TestCase(null)]
    public void Find_ReturnsNullForNonAbilities(string? className) =>
        Assert.That(ValorantAbilities.Find(className), Is.Null);

    [Test]
    public void Roles_TellUsesFromPartsOfThem()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ValorantAbilities.FindObject("Ability_Nox_Wall")!.Role, Is.EqualTo(ValorantAbilityObjectRole.Equippable));
            Assert.That(ValorantAbilities.FindObject("GameObject_Nox_WallTrap")!.Role, Is.EqualTo(ValorantAbilityObjectRole.Cast));
            Assert.That(ValorantAbilities.FindObject("GameObject_Nox_Wall")!.Role, Is.EqualTo(ValorantAbilityObjectRole.Area));
            Assert.That(ValorantAbilities.FindObject("GameObject_Gumshoe_4_TripWire_SecondWire")!.Role, Is.EqualTo(ValorantAbilityObjectRole.Part));
            Assert.That(ValorantAbilities.FindObject("GameObject_Smonk_NewSmoke_PDS")!.Note, Is.EqualTo("smoke cast after death"));
        });
    }

    [Test]
    public void EveryEntry_BelongsToTheAgentItsNameSays()
    {
        var mismatched = ValorantAbilities.All
            .Where(entry => ValorantAgentNames.FromAssetPath(entry.ClassName) is { } agent && agent != entry.Ability.Agent)
            .Select(entry => entry.ClassName);

        Assert.That(mismatched, Is.Empty);
    }

    [Test]
    public void Label_ShowsTheKey()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new ValorantAbility("Vyse", ValorantAbilitySlot.C, "Razorvine").Label, Is.EqualTo("Razorvine (C)"));
            Assert.That(new ValorantAbility("Jett", ValorantAbilitySlot.Passive, "Drift").Label, Is.EqualTo("Drift (passive)"));
        });
    }
}
