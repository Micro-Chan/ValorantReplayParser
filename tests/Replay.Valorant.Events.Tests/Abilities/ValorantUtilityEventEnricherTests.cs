using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Models.Unreal;
using Replay.Valorant.Abilities;
using Replay.Valorant.Events.Abilities;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Tests.Abilities;

public sealed class ValorantUtilityEventEnricherTests
{
    private const uint Vyse = 900;
    private const uint VysePlayerState = 901;
    private const uint Razorvine = 5000;

    [Test]
    public void CastSpawn_IsEmittedAtTheEndOfItsPacketWithTheOwnerResolved()
    {
        var (enricher, sink) = Create();
        var spawn = Spawn(55.6f, 40, Razorvine, "Default__Projectile_Nox_BarbedWire_C", new FVector(1, 2, 3));
        var owner = new ValorantActorOwnerObserved(55.6f, 40, Razorvine, new ActorOwnerReferences(Vyse, null, null));
        var nextPacket = Spawn(55.7f, 41, 6000, "Default__AssaultRifle_AK_C");
        enricher.Emit(spawn);
        enricher.Emit(owner);
        enricher.Emit(nextPacket);

        var used = sink.Events.OfType<ValorantUtilityUsed>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(sink.Events, Is.EqualTo(new ReplayEvent[] { spawn, owner, used, nextPacket }));
            Assert.That(used.TimeSeconds, Is.EqualTo(55.6f));
            Assert.That(used.Ability, Is.EqualTo(new ValorantAbility("Vyse", ValorantAbilitySlot.C, "Razorvine")));
            Assert.That(used.Utility.ActorNetGuid, Is.EqualTo(Razorvine));
            Assert.That(used.Utility.IsPlayerCharacter, Is.False);
            Assert.That(used.Utility.Subject, Is.EqualTo("vyse-puuid"));
            Assert.That(used.Location, Is.EqualTo(new FVector(1, 2, 3)));
        });
    }

    [Test]
    public void FrameLevelEvents_DoNotEndThePacket()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Spawn(55.6f, 40, Razorvine, "Default__Projectile_Nox_BarbedWire_C"));
        enricher.Emit(new NetGuidExported(55.6f, -1, 7000, "/Game/X/Thing", 0));
        enricher.Emit(new ValorantActorOwnerObserved(55.6f, 40, Razorvine, new ActorOwnerReferences(Vyse, null, null)));
        enricher.Complete();

        Assert.That(sink.Events.OfType<ValorantUtilityUsed>().Single().Utility.Subject, Is.EqualTo("vyse-puuid"));
    }

    [TestCase("Default__Patch_Nox_BarbedWire_C")] // area of a use
    [TestCase("Default__Ability_Nox_BarbedWire_C")] // the held ability
    [TestCase("Default__AssaultRifle_AK_C")]
    public void NonCastSpawns_AreNotUses(string archetype)
    {
        var (enricher, sink) = Create();
        enricher.Emit(Spawn(10, 40, Razorvine, archetype));
        enricher.Complete();

        Assert.That(sink.Events.OfType<ValorantUtilityUsed>(), Is.Empty);
    }

    private static (ValorantUtilityEventEnricher Enricher, CapturingSink Sink) Create()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantUtilityEventEnricher(sink, new NetGuidCache());
        enricher.Emit(Spawn(0, 1, Vyse, "Default__Nox_PC_C"));
        var descriptor = new BombPlayerStateDescriptor
        {
            SpawnedCharacter = new NetObjectReference(Vyse, null),
            Subject = "vyse-puuid",
        };
        descriptor.MarkDecoded(nameof(BombPlayerStateDescriptor.SpawnedCharacter));
        descriptor.MarkDecoded(nameof(BombPlayerStateDescriptor.Subject));
        enricher.Emit(new ExportGroupReceived(0, 1, VysePlayerState, VysePlayerState, 1, true, false, 0,
            descriptor.Path, descriptor.Kind, descriptor.Categories, 0, 0, null, null, null, 0, 0, true, descriptor, 0, []));
        sink.Events.Clear();
        return (enricher, sink);
    }

    private static ActorSpawned Spawn(float time, int packet, uint actor, string archetype, FVector? location = null) =>
        new(time, packet, actor, 1, true, null, actor + 100_000, $"/Game/X/{archetype.Replace("Default__", "")}.{archetype}",
            null, 0, location, null, null, null);

    private sealed class CapturingSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
