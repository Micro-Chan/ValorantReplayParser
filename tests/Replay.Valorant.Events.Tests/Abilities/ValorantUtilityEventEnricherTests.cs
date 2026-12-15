using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Models.Unreal;
using Replay.Valorant.Abilities;
using Replay.Valorant.Events.Abilities;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Tests.Abilities;

public sealed class ValorantUtilityEventEnricherTests
{
    private const uint Vyse = 900;
    private const uint VysePlayerState = 901;
    private const uint Razorvine = 5000;

    [TestCase(false)]
    [TestCase(true)]
    public void Charges_KeepExplicitZeroAndIgnoreSparseUpdatesAndRepeats(bool signature)
    {
        var (enricher, sink) = Create();
        var name = signature ? "Default__Ability_Wushu_E_Dash_C" : "Default__Ability_Wushu_Q_CycloneBoost_C";
        enricher.Emit(Spawn(1, 2, 200, name));
        enricher.Emit(new ValorantActorOwnerObserved(1, 2, 200, new ActorOwnerReferences(Vyse, null, null)));
        foreach (var amount in new int?[] { 1, null, 1, 0, 1 })
        {
            ExportGroupDescriptor descriptor = signature
                ? new SignatureAbilityResourceComponentDescriptor { AuthResourceAmount = amount ?? 0 }
                : new EquipmentChargeComponentDescriptor { AuthResourceAmount = amount ?? 0 };
            descriptor.MarkDecoded(amount.HasValue ? "AuthResourceAmount" : "ChargesBoughtThisRound");
            enricher.Emit(new ExportGroupReceived(2, 3, 200, 201, 1, false, false, 0,
                descriptor.Path, descriptor.Kind, descriptor.Categories, 0, 0, null, null, null, 0, 0, true, descriptor, 1, []));
        }

        var changes = sink.Events.OfType<ValorantAbilityChargesChanged>().ToList();
        Assert.That(changes.Select(c => c.Previous), Is.EqualTo(new int?[] { null, 1, 0 }));
        Assert.That(changes.Select(c => c.Remaining), Is.EqualTo(new[] { 1, 0, 1 }));
        Assert.That(changes[0].Utility.Subject, Is.EqualTo("vyse-puuid"));
        Assert.That(sink.Events.OfType<ValorantUtilityUsed>(), Is.Empty);
    }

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

    [Test]
    public void CastWithNoOwner_TakesTheCasterFromTheCastEffect()
    {
        // Bassquake never names an owner; the cast buff on Miks starts in the same moment.
        var (enricher, sink) = Create();
        var bassquake = ValorantAbilities.Find("GameObject_Iris_X_SonicWave")!;
        enricher.Emit(Spawn(100f, 50, 7000, "Default__GameObject_Iris_X_SonicWave_C"));
        enricher.Emit(Spawn(100.1f, 51, 6000, "Default__AssaultRifle_AK_C"));
        Assert.That(sink.Events.OfType<ValorantUtilityUsed>(), Is.Empty, "waits for the caster");
        enricher.Emit(EffectStarted(100.2f, 52, "Buff_Iris_X_SonicWave_Cast", bassquake));
        enricher.Emit(Spawn(103f, 53, 7001, "Default__GameObject_Iris_X_SonicWave_C"));
        enricher.Emit(Spawn(103.1f, 54, 6001, "Default__AssaultRifle_AK_C"));
        enricher.Emit(Spawn(105f, 55, 6002, "Default__AssaultRifle_AK_C"));

        var used = sink.Events.OfType<ValorantUtilityUsed>().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(used, Has.Count.EqualTo(2));
            Assert.That(used[0].TimeSeconds, Is.EqualTo(100f));
            Assert.That(used[0].Ability.Name, Is.EqualTo("Bassquake"));
            Assert.That(used[0].Utility.ActorNetGuid, Is.EqualTo(7000u));
            Assert.That(used[0].Utility.Subject, Is.EqualTo("vyse-puuid"));
            Assert.That(used[0].Utility.PlayerCharacterNetGuid, Is.EqualTo(Vyse));
            Assert.That(used[1].Utility.Subject, Is.Null, "no cast effect within 1.5 s: emitted without an owner");
        });
    }

    [Test]
    public void HarmonizeBuff_IsOneUsePerCast()
    {
        // Cast on an ally, Miks and the ally get the buff in the same moment; cast alone, only Miks does.
        var (enricher, sink) = Create();
        var harmonize = ValorantAbilities.Find("Ability_Iris_Harmonize")!;
        enricher.Emit(EffectStarted(200f, 60, "Buff_Iris_Harmonize_Empower", harmonize));
        enricher.Emit(EffectStarted(200f, 60, "Buff_Iris_Harmonize_Empower", harmonize));
        enricher.Emit(EffectStarted(220f, 70, "Buff_Iris_Harmonize_Empower", harmonize));
        enricher.Complete();

        var used = sink.Events.OfType<ValorantUtilityUsed>().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(used.Select(u => u.TimeSeconds), Is.EqualTo(new[] { 200f, 220f }));
            Assert.That(used[0].Ability, Is.EqualTo(new ValorantAbility("Miks", ValorantAbilitySlot.Q, "Harmonize")));
            Assert.That(used[0].Utility.Subject, Is.EqualTo("vyse-puuid"));
        });
    }

    private static ValorantGameplayEffectStarted EffectStarted(float time, int packet, string effectName, ValorantAbility ability)
    {
        var caster = new ValorantActorRef(Vyse, "Nox_PC", "Vyse", true, Vyse, VysePlayerState, "vyse-puuid");
        var effect = new ValorantGameplayEffect(1, effectName, ValorantGameplayEffectKind.Other, null, caster, caster, null, null,
            null, null, null, time, false, ability);
        return new ValorantGameplayEffectStarted(time, packet, effect);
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
