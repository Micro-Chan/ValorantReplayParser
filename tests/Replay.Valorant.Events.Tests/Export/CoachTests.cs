using System.Text.Json;
using CliReader.Timeline;
using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Tests.Export;

public sealed class CoachTests
{
    private sealed class Sink : IReplayEventSink
    {
        public List<ValorantWeaponChanged> Changes { get; } = [];
        public void Emit(ReplayEvent e)
        {
            if (e is ValorantWeaponChanged change) Changes.Add(change);
        }
    }

    [TestCase(false, "InactiveState", ValorantWeaponAction.ReloadInterrupted)]
    [TestCase(true, "InactiveState", ValorantWeaponAction.ReloadInterruptedAfterTransfer)]
    [TestCase(true, "IdleState", ValorantWeaponAction.ReloadCompleted)]
    [TestCase(false, "IdleState", ValorantWeaponAction.ReloadEnded)]
    public void ReloadSeparatesTransferFromStateExit(bool transfer, string exit, ValorantWeaponAction outcome)
    {
        var sink = new Sink();
        var events = new ValorantCombatEventEnricher(sink, new NetGuidCache());
        events.Emit(new ActorSpawned(0, 1, 2, 1, true, null, 101, "/Game/X/Nox_PC_C.Default__Nox_PC_C",
            null, 0, null, null, null, null));
        events.Emit(new ActorSpawned(0, 1, 4, 2, true, null, 103,
            "/Game/Equippables/Guns/Sidearms/BasePistol/BasePistol.BasePistol_C", null, 0, null, null, null, null));
        events.Emit(new ValorantActorOwnerObserved(0, 1, 4, new ActorOwnerReferences(2, null, null)));
        void Update(int t, string path, ExportGroupDescriptor d, string property)
        {
            d.MarkDecoded(property);
            events.Emit(new ExportGroupReceived(t, t, 4, 6, 2, false, false, 0, d.Path, d.Kind, d.Categories,
                0, 0, path, null, null, 0, 0, true, d, 0, []));
        }
        void State(int t, string value) => Update(t, "EquippableStateMachine",
            new EquippableStateMachineComponentDescriptor { CurrentState = new NetObjectReference(8, value) }, "CurrentState");
        void Ammo(int t, int value) => Update(t, "MagazineAmmo",
            new AmmoComponentDescriptor { AuthResourceAmount = value }, "AuthResourceAmount");
        State(1, "EquipState");
        State(2, "IdleState");
        Ammo(3, 5);
        State(4, "ReloadState");
        if (transfer) Ammo(5, 12);
        State(6, exit);
        var ready = sink.Changes.Single(c => c.Action == ValorantWeaponAction.Ready);
        var ended = sink.Changes.Single(c => c.Action == outcome);
        Assert.That(ready.BeganAtSeconds, Is.EqualTo(1));
        Assert.That(ended.BeganAtSeconds, Is.EqualTo(4));
        Assert.That(ended.Magazine, Is.EqualTo(transfer ? 12 : 5));
        Assert.That(ended.Reserve, Is.Null);
        Assert.That(ended.Player.ActorNetGuid, Is.EqualTo(2));
    }

    [Test]
    public void ExactShotJoinKeepsMultipleVictimsAndRejectsAmbiguity()
    {
        var player = new ValorantActorRef(1, null, "Sage", true, 1, 2, "a");
        var shot = new ValorantShot(null, null, null, null, null, null, null, null, null, null, null, null,
            null, null, null, new(2, null), null, [], null, new(3, "Classic", ValorantEquippableCategory.Sidearm, null));
        var fire = new ValorantShotReceived(1, 1, 1, 3, 1, shot);
        var hit = new ValorantDamageDealt(1, 2, player with { ActorNetGuid = 5 }, player, 20, 20, null, false,
            new(3, null), null, true);
        var other = hit with { Victim = player with { ActorNetGuid = 6, IsPlayerCharacter = false } };
        var rows = TimelineJsonWriter.ResolveShots([hit, fire, other, fire with { TimeSeconds = 2 },
            hit with { TimeSeconds = 2, Equippable = new(9, null) }]);
        Assert.That(rows[0].Hits, Has.Length.EqualTo(2));
        Assert.That(rows[0].Outcome, Is.EqualTo("player_damage"));
        Assert.That(rows[1].Outcome, Is.EqualTo("no_recorded_damage"));
        Assert.That(TimelineJsonWriter.ResolveShots([fire, other]).Single().Outcome, Is.EqualTo("object_damage"));
        var duplicate = TimelineJsonWriter.ResolveShots([fire, fire, hit]);
        Assert.That(duplicate.All(r => r.Outcome == "ambiguous" && r.Hits.Length == 0), Is.True);
    }

    [Test]
    public void VectorAnglesAreMeasuredAgainstView()
    {
        var pose = new ValorantPlayerMovement(1, 1, new(1, null, null, true, 1, 2, null), default,
            null, 90, 0, default, false, false, 0, 1);
        var angles = TimelineJsonWriter.Deviations(pose, [new(0, 1, 0), new(1, 0, 0), default]);
        Assert.That(angles[0], Is.EqualTo(0).Within(0.001));
        Assert.That(angles[1], Is.EqualTo(90).Within(0.001));
        Assert.That(angles[2], Is.Null);
    }

    [Test]
    public void WindowIsOrderedBoundedAndUsableWithoutGeometry()
    {
        var path = TimelineJsonWriterTests.Fixture("viper_wall.vrf");
        var output = Path.GetTempFileName();
        try
        {
            Assert.That(TimelineJsonWriter.Coach(path, output, null, 1, 0, 3, null, 16), Is.Zero);
            var rows = File.ReadLines(output).Select(l => JsonSerializer.Deserialize<JsonElement>(l)).ToList();
            Assert.That(rows[1].GetProperty("geometry_available").GetBoolean(), Is.False);
            var times = rows.Skip(2).Select(x => x.GetProperty("t").GetSingle()).ToArray();
            Assert.That(times, Is.Ordered);
            Assert.That(times, Has.All.InRange(0f, 3f));
            var types = rows.Select(x => x.GetProperty("type").GetString()).ToArray();
            Assert.That(types, Does.Contain("movement"));
            Assert.That(types, Does.Contain("weapon"));
            Assert.That(types, Does.Not.Contain("contact_start"));
            Assert.That(TimelineJsonWriter.Coach(path, output, null, 1, 3, 2, null, 16), Is.Not.Zero);
            Assert.That(File.ReadLines(output).Count(), Is.EqualTo(rows.Count));
        }
        finally
        {
            File.Delete(output);
        }
    }
}
