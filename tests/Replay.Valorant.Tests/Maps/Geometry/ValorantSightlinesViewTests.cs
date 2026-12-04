using Replay.Models.Unreal;
using Replay.Valorant.Maps.Geometry;

namespace Replay.Valorant.Tests.Maps.Geometry;

public sealed class ValorantSightlinesViewTests
{
    private static readonly FVector Eye = new(0, 0, 0);

    [Test]
    public void VerticalFieldOfView_Is70Point5AtSixteenByNine() =>
        Assert.That(ValorantSightlines.VerticalFieldOfView, Is.EqualTo(70.53).Within(0.01));

    [TestCase(0, 0, 1000, 0, 0, 0, true)]       // straight ahead
    [TestCase(0, 0, 1000, 1200, 0, 50.2, true)] // 50° right: inside 51.5°
    [TestCase(0, 0, 1000, 1300, 0, 52.4, false)] // 52° right: outside
    [TestCase(90, 0, 0, 1000, 0, 0, true)]      // yaw 90 looks along +Y
    [TestCase(0, 0, -1000, 0, 0, 180, false)]   // behind
    [TestCase(0, 0, 1000, 0, 800, 38.7, false)] // 39° up: outside ~35°
    [TestCase(0, 40, 1000, 0, 800, 1.3, true)]  // looking up at it
    public void ViewOffset_UsesTheFixedFieldOfView(double yaw, double pitch, double x, double y, double z, double offCentre, bool onScreen)
    {
        var view = ValorantSightlines.ViewOffset(Eye, yaw, pitch, new FVector(x, y, z));
        Assert.Multiple(() =>
        {
            Assert.That(view.OffCentre, Is.EqualTo(offCentre).Within(0.1));
            Assert.That(view.OnScreen, Is.EqualTo(onScreen));
        });
    }

    [Test]
    public void ViewOffset_RightIsPositiveAndUpIsPositive()
    {
        var view = ValorantSightlines.ViewOffset(Eye, 0, 0, new FVector(1000, 100, 100));
        Assert.Multiple(() =>
        {
            Assert.That(view.Horizontal, Is.GreaterThan(0));
            Assert.That(view.Vertical, Is.GreaterThan(0));
        });
    }
}
