using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Events.Maps;
using Replay.Valorant.Maps;

namespace Replay.Valorant.Events.Tests.Maps;

public sealed class ValorantPlayerRegionEventEnricherTests
{
    private const uint Character = 900;
    private const uint Alley = 7000;

    [Test]
    public void RegionChanges_AreEmittedOnceWithTheCalloutName()
    {
        var cache = new NetGuidCache();
        cache.SetNetGuidPath(7002, "/Game/Maps/Juliett/Juliett_CalloutVolumes", new NetworkGuid(0));
        cache.SetNetGuidPath(7001, "PersistentLevel", new NetworkGuid(7002));
        cache.SetNetGuidPath(Alley, "BP_CalloutRegion7", new NetworkGuid(7001));
        var sink = new CapturingSink();
        var enricher = new ValorantPlayerRegionEventEnricher(sink, cache);

        enricher.Emit(Tracker(10f, Alley));
        enricher.Emit(Tracker(10.5f, Alley)); // unchanged
        enricher.Emit(Tracker(12f, 0));

        var changes = sink.Events.OfType<ValorantPlayerRegionChanged>().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(changes.Select(c => c.TimeSeconds), Is.EqualTo(new[] { 10f, 12f }));
            Assert.That(changes[0].RegionActor, Is.EqualTo("BP_CalloutRegion7"));
            Assert.That(changes[0].Callout, Is.EqualTo("A Alley"));
            Assert.That(changes[0].Player.ActorNetGuid, Is.EqualTo(Character));
            Assert.That(changes[1].RegionActor, Is.Null, "left every region");
            Assert.That(changes[1].Callout, Is.Null);
        });
    }

    private static ExportGroupReceived Tracker(float time, uint region)
    {
        var tracker = new CalloutRegionTrackingDescriptor { CurrentRegion = new NetObjectReference(region, null) };
        tracker.MarkDecoded(nameof(CalloutRegionTrackingDescriptor.CurrentRegion));
        return new ExportGroupReceived(time, 5, Character, 901, 3, false, false, 0, tracker.Path, tracker.Kind,
            tracker.Categories, 0, 0, "CalloutRegionTracker", null, null, 41, 41, true, tracker, 1, []);
    }

    private sealed class CapturingSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
