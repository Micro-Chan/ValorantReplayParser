using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Models.Unreal;
using Replay.Valorant.Abilities;
using Replay.Valorant.Descriptors.Agents;
using Replay.Valorant.Events.Abilities;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Tests.Abilities;

public sealed class ValorantTabletEventEnricherTests
{
    private const uint Brimstone = 900;
    private const uint BrimstonePlayerState = 901;
    private const uint SkySmoke = 5000;

    [Test]
    public void OpenMarkersAndConfirm_BecomeTabletEventsForThePlayer()
    {
        var (enricher, sink) = Create();
        var first = new FVector(14, -3496, 210);
        var second = new FVector(2355, -4173, 410);
        enricher.Emit(Rpc(53.2f, MapTargetingPaths.Opened, null));
        enricher.Emit(Rpc(54.4f, MapTargetingPaths.MarkerPlaced, new MapTargetingMarkerParameters { ClickedLocation = first }));
        enricher.Emit(Rpc(55.0f, MapTargetingPaths.MarkerPlaced, new MapTargetingMarkerParameters { ClickedLocation = second }));
        enricher.Emit(Rpc(55.0f, MapTargetingPaths.Confirmed, new MapTargetingConfirmedParameters
        {
            WorldLocation = [new MapTargetingLocation { Location = first }, new MapTargetingLocation { Location = second }],
        }));
        enricher.Emit(Rpc(55.0f, MapTargetingPaths.Closed, null));

        var tablet = sink.Events.OfType<ValorantTabletUsed>().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(tablet.Select(t => t.Action), Is.EqualTo(new[]
            {
                ValorantTabletAction.Opened, ValorantTabletAction.MarkerPlaced, ValorantTabletAction.MarkerPlaced,
                ValorantTabletAction.Confirmed,
            }), "a close right after a confirm is not a cancel");
            Assert.That(tablet[1].Locations, Is.EqualTo(new[] { first }));
            Assert.That(tablet[3].Locations, Is.EqualTo(new[] { first, second }));
            Assert.That(tablet[3].Ability, Is.EqualTo(ValorantAbilities.Find("Ability_Sarge_4_MapTargetSmoke_Production")));
            Assert.That(tablet.All(t => t.Player.Subject == "brimstone-puuid"), Is.True);
        });
    }

    [Test]
    public void CloseWithoutConfirm_IsACancel()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Rpc(152.0f, MapTargetingPaths.Opened, null));
        enricher.Emit(Rpc(153.6f, MapTargetingPaths.Closed, null));

        Assert.That(sink.Events.OfType<ValorantTabletUsed>().Select(t => t.Action),
            Is.EqualTo(new[] { ValorantTabletAction.Opened, ValorantTabletAction.Cancelled }));
    }

    [TestCase("MapTargetingState", MapTargetingPaths.Component)]
    [TestCase("ChooseTeleportSpot_StateComponent", MapTargetingPaths.TeleportComponent)]
    public void BothTabletSubobjects_AreRegisteredWithTheirRpcs(string subobject, string component)
    {
        var catalog = Replay.Valorant.Descriptors.ValorantDescriptors.CreateCatalog();
        Assert.Multiple(() =>
        {
            Assert.That(catalog.SubobjectClassPaths[subobject], Is.EqualTo(component));
            Assert.That(catalog.ClassNetCacheDescriptors.Single(d => d.Path == component + "_ClassNetCache")
                .FunctionFields.Select(f => f.Name).ToList(), Has.Count.EqualTo(4));
            Assert.That(catalog.ExportGroupDescriptors.Any(d => d.Path == component), Is.True);
        });
    }

    private static (ValorantTabletEventEnricher Enricher, CapturingSink Sink) Create()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantTabletEventEnricher(sink, new NetGuidCache());
        enricher.Emit(Spawn(Brimstone, "Default__Sarge_PC_C"));
        var descriptor = new BombPlayerStateDescriptor
        {
            SpawnedCharacter = new NetObjectReference(Brimstone, null),
            Subject = "brimstone-puuid",
        };
        descriptor.MarkDecoded(nameof(BombPlayerStateDescriptor.SpawnedCharacter));
        descriptor.MarkDecoded(nameof(BombPlayerStateDescriptor.Subject));
        enricher.Emit(new ExportGroupReceived(0, 1, BrimstonePlayerState, BrimstonePlayerState, 1, true, false, 0,
            descriptor.Path, descriptor.Kind, descriptor.Categories, 0, 0, null, null, null, 0, 0, true, descriptor, 0, []));
        enricher.Emit(Spawn(SkySmoke, "Default__Ability_Sarge_4_MapTargetSmoke_Production_C"));
        enricher.Emit(new ValorantActorOwnerObserved(0, 1, SkySmoke, new ActorOwnerReferences(Brimstone, null, null)));
        sink.Events.Clear();
        return (enricher, sink);
    }

    private static ActorSpawned Spawn(uint actor, string archetype) =>
        new(0, 1, actor, 1, true, null, actor + 100_000, $"/Game/X/{archetype.Replace("Default__", "")}.{archetype}",
            null, 0, null, null, null, null);

    private static RpcReceived Rpc(float time, string function, object? payload) => new(
        time, 10, SkySmoke, SkySmoke, 7, MapTargetingPaths.Component + "_ClassNetCache", function[(function.LastIndexOf(':') + 1)..],
        function, 0, ExportCategory.Ability, 0, 0, true, payload, 0, []);

    private sealed class CapturingSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
