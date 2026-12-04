using Replay.Models.Unreal;
using Replay.Valorant.Maps.Geometry;
using Replay.Valorant.Vision;

namespace Replay.Valorant.Tests.Vision;

public sealed class ValorantWallsTests
{
    [Test]
    public void FromClass_FindsBlaze_ByNameOrPath()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ValorantWalls.FromClass("GameObject_Phoenix_Q_FlameWallManager_Production_C"), Is.SameAs(ValorantWalls.Blaze));
            Assert.That(ValorantWalls.FromClass(
                "/Game/Characters/Phoenix/S0/Ability_Q/Production/GameObject_Phoenix_Q_FlameWallManager_Production.GameObject_Phoenix_Q_FlameWallManager_Production_C"),
                Is.SameAs(ValorantWalls.Blaze));
            Assert.That(ValorantWalls.FromClass("GameObject_Phoenix_Q_FlameWallManager_Production_C_ClassNetCache"), Is.Null);
            Assert.That(ValorantWalls.FromClass(null), Is.Null);
            Assert.That(ValorantWalls.Blaze.DurationSeconds, Is.EqualTo(8));
            Assert.That(ValorantWalls.FromClass("GameObject_Mage_Q_WallManager_C"), Is.SameAs(ValorantWalls.HighTide));
            Assert.That(ValorantWalls.FromClass("GameObject_Pandemic_E_SmokeScreenManager_C"), Is.SameAs(ValorantWalls.ToxicScreen));
            Assert.That(ValorantWalls.HighTide.DurationSeconds, Is.EqualTo(15));
            Assert.That(ValorantWalls.ToxicScreen.Toggled, Is.True);
        });
    }

    [Test]
    public void SightWall_BlocksLinesThatCrossIt_WithinItsHeight()
    {
        var wall = new ValorantSightWall(new FVector(500, -100, 0), new FVector(500, 100, 0), -150, 450);
        Assert.Multiple(() =>
        {
            Assert.That(wall.Intersects(new FVector(0, 0, 100), new FVector(1000, 0, 100)), Is.True);
            Assert.That(wall.Intersects(new FVector(0, 300, 100), new FVector(1000, 300, 100)), Is.False, "passes beside it");
            Assert.That(wall.Intersects(new FVector(0, 0, 100), new FVector(400, 0, 100)), Is.False, "stops short");
            Assert.That(wall.Intersects(new FVector(0, 0, 600), new FVector(1000, 0, 600)), Is.False, "above it");
            Assert.That(wall.Intersects(new FVector(0, 0, 100), new FVector(0, 1000, 100)), Is.False, "parallel");
        });
    }
}
