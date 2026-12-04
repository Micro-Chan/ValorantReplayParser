using Replay.Models.Unreal;
using Replay.Valorant.Maps;

namespace Replay.Valorant.Tests.Maps;

public sealed class ValorantCalloutsTests
{
    [TestCase("/Game/Maps/Juliett/Juliett", "Juliett")]
    [TestCase("/Game/Maps/Juliett/Juliett_CalloutVolumes", "Juliett")]
    [TestCase("/Game/Maps/Triad/Triad_Callout_Volumes", "Triad")]
    [TestCase("/Game/Maps/HURM/HURM_Alley/HURM_Alley", "HURM_Alley")]
    [TestCase("Duality", "Duality")]
    public void MapCodename_IsTheLevelsFolder(string path, string map) =>
        Assert.That(ValorantCallouts.MapCodename(path), Is.EqualTo(map));

    [TestCase("/Game/Maps/Duality/Duality_CalloutVolumes", "CalloutRegion_BathHouse", "A Bath")]
    [TestCase("/Game/Maps/Triad/Triad_Callout_Volumes", "CalloutRegion_A_Short", "A Sewer")]
    [TestCase("/Game/Maps/Rook/Rook", "BP_CalloutRegion_TopMId", "Mid Top")]
    [TestCase("/Game/Maps/Plummet/Plummet", "BP_CalloutRegion_C_9", "Attacker Side Spawn")]
    [TestCase("/Game/Maps/Juliett/Juliett", "BP_CalloutRegion7", "A Alley")]
    public void RegionName_NamesTheGamesRegion(string map, string region, string name) =>
        Assert.That(ValorantCallouts.RegionName(map, region), Is.EqualTo(name));

    [Test]
    public void RegionName_IsNullForUnidentifiedRegions() =>
        Assert.Multiple(() =>
        {
            Assert.That(ValorantCallouts.RegionName("/Game/Maps/Juliett/Juliett", "BP_CalloutRegion3"), Is.Null);
            Assert.That(ValorantCallouts.RegionName("/Game/Maps/Nowhere/Nowhere", "BP_CalloutRegion7"), Is.Null);
        });

    [Test]
    public void Nearest_TakesTheClosestCalloutPoint() =>
        Assert.Multiple(() =>
        {
            Assert.That(ValorantCallouts.Nearest("/Game/Maps/Juliett/Juliett", new FVector(950, 3150, 0))?.Name, Is.EqualTo("A Site"));
            Assert.That(ValorantCallouts.Nearest("/Game/Maps/Nowhere/Nowhere", new FVector(0, 0, 0)), Is.Null);
        });
}
