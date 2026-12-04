using Replay.Models.Unreal;
using Replay.Valorant.Maps.Geometry;
using Replay.Valorant.Tests.Maps.Geometry;
using Replay.Valorant.Vision;

namespace Replay.Valorant.Tests.Vision;

public sealed class ValorantSmokesTests
{
    [TestCase("Default__GameObject_Smonk_NewSmoke_C", "Clove", "Ruse", 410)]
    [TestCase("/Game/Characters/Smonk/S0/Ability_E/MapTargetSmoke/GameObject_Smonk_NewSmoke_PDS.Default__GameObject_Smonk_NewSmoke_PDS_C", "Clove", "Ruse", 410)]
    [TestCase("Zone_Wraith_4_Smoke_C", "Omen", "Dark Cover", 410)]
    [TestCase("Default__GameObject_Wushu_4_SmokeZone_C", "Jett", "Cloudburst", 335)]
    [TestCase("Default__GameObject_Rift_E_SmokeZone_C", "Astra", "Nebula", 475)]
    [TestCase("Default__GameObject_Mage_E_WorldSmoke_C", "Harbor", "Cove", 460)]
    public void FromClass_FindsTheSmoke(string className, string agent, string ability, double radius)
    {
        var info = ValorantSmokes.FromClass(className);
        Assert.That(info, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(info!.Agent, Is.EqualTo(agent));
            Assert.That(info.Ability, Is.EqualTo(ability));
            Assert.That(info.RadiusCm, Is.EqualTo(radius));
        });
    }

    [TestCase("Default__Ability_Smonk_E_MapTargetSmokeV2_C")] // the ability, not the smoke
    [TestCase("Default__GameObject_Pandemic_4_SmokeZone_C")] // Viper's orb: on/off not modelled
    [TestCase(null)]
    public void FromClass_IgnoresOtherActors(string? className) => Assert.That(ValorantSmokes.FromClass(className), Is.Null);

    [Test]
    public void RadiusAt_WaitsForTheDelayThenGrows()
    {
        var ruse = ValorantSmokes.FromClass("GameObject_Smonk_NewSmoke_C")!; // 1 s delay, 0.75 s to form
        Assert.Multiple(() =>
        {
            Assert.That(ruse.RadiusAt(0.5), Is.Zero);
            Assert.That(ruse.RadiusAt(1.375), Is.EqualTo(205).Within(0.01));
            Assert.That(ruse.RadiusAt(5), Is.EqualTo(410));
        });
    }

    [Test]
    public void Sphere_BlocksASegmentThatPassesThroughIt()
    {
        var smoke = new ValorantSightSphere(new FVector(500, 0, 0), 410);
        Assert.Multiple(() =>
        {
            Assert.That(smoke.Intersects(new FVector(0, 0, 0), new FVector(1000, 0, 0)), Is.True);
            Assert.That(smoke.Intersects(new FVector(0, 400, 0), new FVector(1000, 400, 0)), Is.True);
            Assert.That(smoke.Intersects(new FVector(0, 420, 0), new FVector(1000, 420, 0)), Is.False);
            Assert.That(smoke.Intersects(new FVector(0, 0, 0), new FVector(50, 0, 0)), Is.False, "ends before the smoke");
            Assert.That(smoke.Intersects(new FVector(450, 0, 0), new FVector(2000, 0, 0)), Is.True, "starts inside");
        });
    }

    [Test]
    public void Check_ReportsTheSmokeWhenTheMapIsClear()
    {
        var root = SyntheticMap.TempRoot();
        try
        {
            var folder = SyntheticMap.Write(root, "Test", new Dictionary<string, string> { ["Test_Art"] = "AlwaysLoaded" },
                [new SyntheticMap.Wall("Test_Art", 0, 50000, 0, 1, 1)]); // far away
            var geometry = ValorantMapGeometry.Load(folder);
            var smoke = new ValorantSightSphere(new FVector(1000, 0, 0), 410, "ruse");
            var blocked = ValorantSightlines.Check(geometry, new FVector(0, 0, 0), 0, new FVector(2000, 0, 0), 0, [smoke]);
            var clear = ValorantSightlines.Check(geometry, new FVector(0, 0, 0), 0, new FVector(2000, 2000, 0), 0, [smoke]);
            Assert.Multiple(() =>
            {
                Assert.That(blocked.Visible, Is.False);
                Assert.That(blocked.Blocker, Is.Null);
                Assert.That(blocked.Obstacle?.Tag, Is.EqualTo("ruse"));
                Assert.That(clear.Visible, Is.True);
            });
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
