using Replay.Models.Unreal;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.Vision;

namespace Replay.Valorant.Events.Tests.Vision;

public sealed class ValorantVisionWallTests
{
    private static readonly ValorantActorRef Manager = new(700, "Manager_C", "Viper", false, 30, 130, null);

    [Test]
    public void TimedWall_StandsFromItsFirstSegment_UntilItsDurationAfterTheLast()
    {
        var wall = new ValorantVisionWall(ValorantWalls.HighTide);
        wall.Add(Segment(10f, ValorantWalls.HighTide));
        wall.Add(Segment(12.5f, ValorantWalls.HighTide));
        Assert.Multiple(() =>
        {
            Assert.That(wall.StandsAt(9.9f), Is.False);
            Assert.That(wall.StandsAt(11f), Is.True);
            Assert.That(wall.StandsAt(27.4f), Is.True);
            Assert.That(wall.StandsAt(27.6f), Is.False);
            Assert.That(wall.Standing(100f), Is.EqualTo(new[] { (10f, 27.5f) }));
        });
    }

    [Test]
    public void ToggledWall_FollowsItsSwitches_WithTheGameDelays()
    {
        // d7a4a708 R17: placed 1467.25, on 1469.02, off 1471.59, on 1476.76 (effects: 1470.2–1473.4, from 1478.0).
        var wall = new ValorantVisionWall(ValorantWalls.ToxicScreen);
        wall.Add(Segment(1467.25f, ValorantWalls.ToxicScreen));
        wall.Add(Toggle(1469.02f, true));
        wall.Add(Toggle(1471.59f, false));
        wall.Add(Toggle(1476.76f, true));
        var spans = wall.Standing(1500f);
        Assert.Multiple(() =>
        {
            Assert.That(spans, Has.Count.EqualTo(2));
            Assert.That(spans[0].From, Is.EqualTo(1470.02f).Within(0.01));
            Assert.That(spans[0].To, Is.EqualTo(1473.39f).Within(0.01));
            Assert.That(spans[1].From, Is.EqualTo(1477.76f).Within(0.01));
            Assert.That(spans[1].To, Is.EqualTo(1500f));
            Assert.That(wall.StandsAt(1469.5f), Is.False, "rising");
            Assert.That(wall.StandsAt(1472.5f), Is.True, "dissolving");
            Assert.That(wall.StandsAt(1475f), Is.False);
        });

        wall.Remove(1480f);
        Assert.That(wall.Standing(1500f)[^1].To, Is.EqualTo(1480f));
    }

    private static ValorantWallSegmentAdded Segment(float time, ValorantWallInfo info) =>
        new(time, 1, Manager, info, 1, new FVector(0, 0, 0), 0);

    private static ValorantWallToggled Toggle(float time, bool up) =>
        new(time, 1, Manager, ValorantWalls.ToxicScreen, 1, up);
}
