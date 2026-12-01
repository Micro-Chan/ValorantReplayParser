using Replay.Valorant.Descriptors.Agents;

namespace Replay.Valorant.Tests.Descriptors;

public sealed class ValorantAgentNamesTests
{
    [TestCase("/Game/Characters/BountyHunter/BountyHunter_PC.BountyHunter_PC_C", "Fade")]
    [TestCase("Default__Pawn_BountyHunter_4_WolfHound_C", "Fade")]
    [TestCase("Ability_Q_Smonk_DebuffKnife", "Clove")]
    [TestCase("Smonk_PostDeath_PC", "Clove")]
    [TestCase("Pawn_Gumshoe_E_PossessableCamera", "Cypher")]
    [TestCase("/Game/Characters/Terra/S0/Ability_X/Buff_Terra_X_DelayedBeam_Slow", "Waylay")]
    public void FromAssetPath_FindsTheAgentCodename(string path, string expected) =>
        Assert.That(ValorantAgentNames.FromAssetPath(path), Is.EqualTo(expected));

    [TestCase("Debuff_GrievousWounds")]
    [TestCase("Default__TimedBomb_C")]
    [TestCase("BaseDamageType")] // "Mage" only matches a whole token
    [TestCase("")]
    [TestCase(null)]
    public void FromAssetPath_ReturnsNullWithoutACodename(string? path) =>
        Assert.That(ValorantAgentNames.FromAssetPath(path), Is.Null);

    [Test]
    public void FromCodename_MapsEveryDescriptorFolder()
    {
        var agentFolders = typeof(ValorantAgentNames).Assembly.GetTypes()
            .Select(type => type.Namespace)
            .OfType<string>()
            .Where(ns => ns.StartsWith("Replay.Valorant.Descriptors.Agents.", StringComparison.Ordinal))
            .Select(ns => ns.Split('.')[4])
            .Distinct()
            .ToArray();

        Assert.That(agentFolders, Is.Not.Empty);
        Assert.That(agentFolders.Where(codename => ValorantAgentNames.FromCodename(codename) is null), Is.Empty);
    }
}
