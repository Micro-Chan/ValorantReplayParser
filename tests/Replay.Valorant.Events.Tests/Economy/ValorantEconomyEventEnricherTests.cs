using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Economy;
using Replay.Valorant.Events.Economy;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.GameState;
using Replay.Valorant.Inventory;

namespace Replay.Valorant.Events.Tests.Economy;

public sealed class ValorantEconomyEventEnricherTests
{
    private const uint Cypher = 874;
    private const uint CypherState = 190;
    private const uint Reyna = 560;
    private const uint ReynaState = 192;

    [Test]
    public void BarrierDrop_ReportsCreditsAndCarriedGear()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Phase(ValorantRoundPhase.BuyPhaseStarted, 0));
        Item(enricher, 1608, "BasePistol", CypherState, Cypher);
        enricher.Emit(Phase(ValorantRoundPhase.RoundLive, 30));
        enricher.Emit(Phase(ValorantRoundPhase.RoundEnded, 100));

        enricher.Emit(Phase(ValorantRoundPhase.BuyPhaseStarted, 110));
        enricher.Emit(Money(CypherState, money: 3900, start: 3900));
        enricher.Emit(Money(ReynaState, money: 5000, start: 5000));
        Item(enricher, 5804, "AssaultRifle_AK", ReynaState, Cypher); // Reyna drops Cypher a Vandal
        Item(enricher, 5900, "HeavyArmorItem", CypherState, Cypher);
        Item(enricher, 5950, "AssaultRifle_ACR", ReynaState, owner: 9999); // left on the ground
        Item(enricher, 5960, "LugerPistol", CypherState, Cypher);
        enricher.Emit(new ActorClosed(120, 1, 5960, 7, ChannelCloseReason.Destroyed)); // sold
        enricher.Emit(Money(CypherState, money: 2900, start: null));
        enricher.Emit(Money(ReynaState, money: 2100, start: null));
        enricher.Emit(Phase(ValorantRoundPhase.RoundLive, 140));

        var loadouts = sink.Events.OfType<ValorantPlayerLoadout>().Where(l => l.TimeSeconds == 140).ToArray();
        var cypher = loadouts.Single(l => l.Player.Agent == "Cypher");
        var reyna = loadouts.Single(l => l.Player.Agent == "Reyna");
        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.OfType<ValorantPlayerLoadout>().Count(l => l.TimeSeconds == 30), Is.EqualTo(1),
                "round 1: only Cypher's credits were known");
            Assert.That(cypher.Primary!.Item.Name, Is.EqualTo("Vandal"));
            Assert.That(cypher.Primary.BoughtBy!.Agent, Is.EqualTo("Reyna"));
            Assert.That(cypher.Primary.BoughtThisRound, Is.True);
            Assert.That(cypher.Sidearm!.Item.Name, Is.EqualTo("Classic"));
            Assert.That(cypher.Sidearm.BoughtThisRound, Is.False);
            Assert.That(cypher.Armor!.Item.Name, Is.EqualTo("Heavy Armor"));
            Assert.That(cypher.CreditsAtRoundStart, Is.EqualTo(3900));
            Assert.That(cypher.CreditsLeft, Is.EqualTo(2900));
            Assert.That(cypher.Spent, Is.EqualTo(1000));
            Assert.That(cypher.LoadoutValue, Is.EqualTo(3900));
            Assert.That(reyna.Primary, Is.Null);
            Assert.That(reyna.Spent, Is.EqualTo(2900));
        });
    }

    [TestCase(4999, ValorantBuyType.Eco)]
    [TestCase(5000, ValorantBuyType.SemiEco)]
    [TestCase(19999, ValorantBuyType.SemiBuy)]
    [TestCase(20000, ValorantBuyType.FullBuy)]
    public void BuyType(int value, ValorantBuyType expected) =>
        Assert.That(ValorantBuyTypes.FromTeamLoadoutValue(value), Is.EqualTo(expected));

    private static void Item(IReplayEventSink enricher, uint actor, string itemClass, uint buyer, uint owner)
    {
        enricher.Emit(Spawn(actor, $"Default__{itemClass}_C"));
        var purchase = new PurchasedItemComponentDescriptor { PurchasingPlayerState = new NetObjectReference(buyer, null) };
        enricher.Emit(Export(actor, purchase));
        enricher.Emit(new ValorantActorOwnerObserved(1, 1, actor, new ActorOwnerReferences(owner, null, null)));
    }

    private static ExportGroupReceived Money(uint playerState, int? money, int? start) =>
        Export(playerState, new MoneyManagementComponentDescriptor { Money = money, StartOfRoundMoney = start });

    private static ValorantRoundPhaseChanged Phase(ValorantRoundPhase phase, float time) => new(time, 1, 5, phase);

    private static (ValorantEconomyEventEnricher Enricher, CapturingReplayEventSink Sink) Create()
    {
        var sink = new CapturingReplayEventSink();
        var enricher = new ValorantEconomyEventEnricher(sink, new NetGuidCache());
        RegisterPlayer(enricher, Cypher, CypherState, "Default__Gumshoe_PC_C", "cypher-puuid");
        RegisterPlayer(enricher, Reyna, ReynaState, "Default__Vampire_PC_C", "reyna-puuid");
        enricher.Emit(Money(CypherState, money: 800, start: 800));
        sink.Events.Clear();
        return (enricher, sink);
    }

    private static void RegisterPlayer(IReplayEventSink enricher, uint character, uint playerState, string archetype,
        string subject)
    {
        enricher.Emit(Spawn(character, archetype));
        var descriptor = new BombPlayerStateDescriptor
        {
            SpawnedCharacter = new NetObjectReference(character, null),
            Subject = subject,
        };
        descriptor.MarkDecoded(nameof(BombPlayerStateDescriptor.SpawnedCharacter));
        descriptor.MarkDecoded(nameof(BombPlayerStateDescriptor.Subject));
        enricher.Emit(Export(playerState, descriptor));
    }

    private static ExportGroupReceived Export(uint actor, ExportGroupDescriptor descriptor) =>
        new(0, 1, actor, actor, 1, true, false, 0, descriptor.Path, descriptor.Kind, descriptor.Categories, 0, 0, null,
            null, null, 0, 0, true, descriptor, 0, []);

    private static ActorSpawned Spawn(uint actor, string archetype) =>
        new(0, 1, actor, 1, true, null, actor + 100_000, $"/Game/X/{archetype.Replace("Default__", "")}.{archetype}",
            null, 0, null, null, null, null);

    private sealed class CapturingReplayEventSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
