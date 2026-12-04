using Replay.Valorant.Events.Combat;

namespace Replay.Valorant.Events.Tests.Combat;

public sealed class ValorantKillAssistTests
{
    [TestCase((byte)1, ValorantAssistKind.Damage)]
    [TestCase((byte)6, ValorantAssistKind.Blind)]
    [TestCase((byte)10, ValorantAssistKind.Reveal)]
    [TestCase((byte)14, ValorantAssistKind.Smoke)]
    [TestCase((byte)8, ValorantAssistKind.Unknown)]
    [TestCase(null, ValorantAssistKind.Unknown)]
    public void Kind_ComesFromTheAssistType(byte? type, ValorantAssistKind kind)
    {
        var player = new ValorantActorRef(1, "Sarge_PC", "Brimstone", true, 1, 2, "puuid");
        Assert.That(new ValorantKillAssist(player, type, null).Kind, Is.EqualTo(kind));
    }
}
