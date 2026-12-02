using Replay.Valorant.Maps;

namespace Replay.Valorant.Tests.Maps;

public sealed class ValorantMapObjectsTests
{
    [TestCase("/Game/Maps/Triad/Triad", "RespawningWallPlate2_2", "Garage left door panel")]
    [TestCase("Triad", "RespawningWallPlate_7", "Garage right door panel")]
    [TestCase("Triad", "RespawningWallPlate_3", "Mid Window panel")]
    [TestCase("Plummet", "RespawningPlummetShootable3_UAID_2C58B90EE7EFB27102_1196016197", "Mid wall switch")]
    [TestCase("Plummet", "RespawningPlummetShootable3_UAID_6C0B5E47C55E739602_1917444138", "B wall switch")]
    [TestCase("Plummet", "RespawningPlummetShootable_UAID_2C58B90EE7EFB27102_1196006193", "A wall switch")]
    [TestCase("Infinity", "RespawningWallPlate_2", "A Heaven vent door")]
    [TestCase("Duality", "TimedDoorEvac3", "A Showers door")]
    public void Describe_NamesIdentifiedObjects(string map, string actor, string name) =>
        Assert.That(ValorantMapObjects.Describe(map, actor), Is.EqualTo(name));

    [Test]
    public void Describe_FallsBackToTheLevelNameWithoutTheEditorId() =>
        Assert.That(ValorantMapObjects.Describe("Infinity", "Thing_UAID_2C58B90EE7EFB27102_1196006193"), Is.EqualTo("Thing"));

    [Test]
    public void SummitSwitch_SaysWhichWallDrops() =>
        Assert.That(ValorantMapObjects.Find("Plummet", "RespawningPlummetShootable3_UAID_2C58B90EE7EFB27102_1196016197")!.WhenBroken,
            Does.StartWith("Mid wall dropped"));

    [Test]
    public void SameActorNameOnAnotherMap_IsNotConfused() =>
        Assert.That(ValorantMapObjects.Find("/Game/Maps/Infinity/Infinity", "RespawningWallPlate_3"), Is.Null);

    [TestCase("/Game/Maps/Triad/Triad", "Haven")]
    [TestCase("Plummet", "Summit")]
    [TestCase("NewMap", "NewMap")]
    public void MapName_TranslatesCodenames(string map, string name) =>
        Assert.That(ValorantMapObjects.MapName(map), Is.EqualTo(name));
}
