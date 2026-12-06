using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Combat;
using Replay.Valorant.Economy;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Economy;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Tests.Combat;

public sealed class ValorantCombatEventEnricherTests
{
    private const uint Cypher = 874;
    private const uint CypherState = 190;
    private const uint Raze = 1378;
    private const uint RazeState = 174;
    private const uint Reyna = 560;
    private const uint ReynaState = 192;
    private const uint Fade = 1480;
    private const uint FadeState = 198;

    [Test]
    public void KillingHit_EmitsDamageThenKillWithAssistsResolved()
    {
        var (enricher, sink) = Create();
        var hit = Point(Raze, attacker: Cypher, dealt: 105, taken: 47.8f, killed: true,
            region: EAresRegionalDamage.RegionalDamage_Headshot, creditState: CypherState,
            assists: [Assist(ReynaState, 1, null), Assist(FadeState, 10, 3301)]);
        enricher.Emit(hit);

        var damage = sink.Events.OfType<ValorantDamageDealt>().Single();
        var kill = sink.Events.OfType<ValorantKill>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.IndexOf(hit), Is.LessThan(sink.Events.IndexOf(damage)));
            Assert.That(sink.Events.IndexOf(damage), Is.LessThan(sink.Events.IndexOf(kill)));
            Assert.That(damage.Victim.Agent, Is.EqualTo("Raze"));
            Assert.That(damage.Attacker!.Subject, Is.EqualTo("cypher-puuid"));
            Assert.That(damage.DamageDealt, Is.EqualTo(105));
            Assert.That(damage.DamageTaken, Is.EqualTo(47.8f));
            Assert.That(damage.Region, Is.EqualTo(EAresRegionalDamage.RegionalDamage_Headshot));
            Assert.That(damage.IsPointDamage, Is.True);
            Assert.That(kill.Killer!.Agent, Is.EqualTo("Cypher"));
            Assert.That(kill.Victim.Subject, Is.EqualTo("raze-puuid"));
            Assert.That(kill.KillCreditPlayerStateNetGuid, Is.EqualTo(CypherState));
            Assert.That(kill.Assists.Select(a => a.Player.Agent), Is.EqualTo(new[] { "Reyna", "Fade" }));
            Assert.That(kill.Assists.Select(a => a.Player.Subject), Is.EqualTo(new[] { "reyna-puuid", "fade-puuid" }));
            Assert.That(kill.Assists[1].AssistType, Is.EqualTo(10));
            Assert.That(kill.Assists[1].AssistingEquippable!.Value.NetGuid, Is.EqualTo(3301));
            Assert.That(kill.FinalHit, Is.SameAs(damage));
        });
    }

    [Test]
    public void DamageIcon_NamesTheGun()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 160, taken: 100, killed: true,
            icon: new NetObjectReference(77, "/Game/Equippables/Guns/Rifles/AK/DmgType_AK.DmgType_AK_C")));

        var source = sink.Events.OfType<ValorantKill>().Single().FinalHit.Source;
        Assert.That(source, Is.EqualTo(new ValorantDamageSource("Vandal", ValorantDamageSourceKind.Gun)));
    }

    [Test]
    public void WithoutIcon_TheEquippableActorNamesTheGun_AndTheCauserTheAbility()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Spawn(5804, "Default__AssaultRifle_ACR_C"));
        enricher.Emit(Spawn(6000, "Default__GameObject_Hunter_4_ExplosiveBolt_Explosion_C"));
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 40, taken: 40, killed: false,
            equippable: new NetObjectReference(5804, null)));
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 75, taken: 60, killed: true,
            causer: new NetObjectReference(6000, null)));

        var sources = sink.Events.OfType<ValorantDamageDealt>().Select(hit => hit.Source?.Label).ToArray();
        Assert.That(sources, Is.EqualTo(new[] { "Phantom", "Shock Bolt (Q)" }));
    }

    [Test]
    public void InstantIcon_NamesNoSource()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Spawn(5804, "Default__AssaultRifle_ACR_C"));
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 1000, taken: 100, killed: true,
            equippable: new NetObjectReference(5804, null),
            icon: new NetObjectReference(78, "/Game/X/DmgType_Instant.DmgType_Instant_C")));

        Assert.That(sink.Events.OfType<ValorantDamageDealt>().Single().Source, Is.Null);
    }

    [Test]
    public void NonLethalHit_EmitsOnlyDamage()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Point(Raze, attacker: Reyna, dealt: 26, taken: 26, killed: false));

        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.OfType<ValorantDamageDealt>().Single().Killed, Is.False);
            Assert.That(sink.Events.OfType<ValorantKill>(), Is.Empty);
        });
    }

    [Test]
    public void DestroyedUtility_IsDamageButNotAKill()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Spawn(9000, "Default__GameObject_Vampire_4_NearsightAOE_Source_C"));
        enricher.Emit(new ValorantActorOwnerObserved(1, 1, 9000, new ActorOwnerReferences(Reyna, Reyna, null)));
        enricher.Emit(Point(9000, attacker: Raze, dealt: 35, taken: 35, killed: true));

        var damage = sink.Events.OfType<ValorantDamageDealt>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(damage.Killed, Is.True);
            Assert.That(damage.Victim.IsPlayerCharacter, Is.False);
            Assert.That(damage.Victim.Agent, Is.EqualTo("Reyna"));
            Assert.That(damage.Victim.Subject, Is.EqualTo("reyna-puuid"));
            Assert.That(sink.Events.OfType<ValorantKill>(), Is.Empty);
        });
    }

    [Test]
    public void ClovePostDeathFormExpiring_IsNotAKill()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Spawn(7000, "Default__Smonk_PostDeath_PC_C"));
        enricher.Emit(Base(7000, killed: true));

        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.OfType<ValorantDamageDealt>().Single().Killed, Is.True);
            Assert.That(sink.Events.OfType<ValorantKill>(), Is.Empty);
        });
    }

    [Test]
    public void AreaDamage_HasNoRegion()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Base(Raze, killed: false));

        var damage = sink.Events.OfType<ValorantDamageDealt>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(damage.IsPointDamage, Is.False);
            Assert.That(damage.Region, Is.Null);
        });
    }

    [Test]
    public void MapObject_IsNamedByItsLevelActorAndBreaksOnTheCappedHit()
    {
        var (enricher, sink) = Create();
        enricher.Emit(PlacedInLevel(2473, "RespawningWallPlate2_2"));
        enricher.Emit(Point(2473, attacker: Raze, dealt: 40, taken: 40, killed: false));
        enricher.Emit(Point(2473, attacker: Reyna, dealt: 40, taken: 24.3f, killed: false));
        enricher.Emit(Point(2473, attacker: Reyna, dealt: 40, taken: 0, killed: false));

        var broken = sink.Events.OfType<ValorantMapObjectBroken>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.OfType<ValorantDamageDealt>().All(d => d.Victim.IsMapObject), Is.True);
            Assert.That(broken.MapObject.ClassName, Is.EqualTo("RespawningWallPlate2_2"));
            Assert.That(broken.Breaker!.Agent, Is.EqualTo("Reyna"));
            Assert.That(broken.FinalHit.DamageTaken, Is.EqualTo(24.3f));
            Assert.That(sink.Events.OfType<ValorantKill>(), Is.Empty);
        });
    }

    [Test]
    public void MapObject_BreaksAgainAfterItComesBack()
    {
        var (enricher, sink) = Create();
        enricher.Emit(PlacedInLevel(2473, "RespawningWallPlate2_2"));
        enricher.Emit(Point(2473, attacker: Raze, dealt: 40, taken: 10, killed: false));
        enricher.Emit(new ValorantRoundPhaseChanged(20, 1, 1, ValorantRoundPhase.BuyPhaseStarted));
        enricher.Emit(Point(2473, attacker: Raze, dealt: 40, taken: 10, killed: false));
        enricher.Emit(Point(2473, attacker: Raze, dealt: 40, taken: 40, killed: false));
        enricher.Emit(Point(2473, attacker: Raze, dealt: 40, taken: 5, killed: false));

        Assert.That(sink.Events.OfType<ValorantMapObjectBroken>().Count(), Is.EqualTo(3));
    }

    [Test]
    public void IndestructibleMapObject_NeverBreaks()
    {
        var (enricher, sink) = Create();
        enricher.Emit(PlacedInLevel(2633, "TimedDoorEvac_822"));
        enricher.Emit(Point(2633, attacker: Raze, dealt: 2497.5f, taken: 0, killed: false));

        Assert.That(sink.Events.OfType<ValorantMapObjectBroken>(), Is.Empty);
    }

    [Test]
    public void Hit_CarriesTheVictimsHealthAndArmorBeforeAndAfter()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 30, taken: 30, killed: false, lifeChanges:
        [
            Section(91, "ShieldDamageSection", 0, 0),
            Section(92, "AttachedDamageSection", 25, 5),
            Section(90, "HealthDamageSection", 80, 70),
        ]));

        var hit = sink.Events.OfType<ValorantDamageDealt>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(hit.VictimBefore, Is.EqualTo(new ValorantVitals(80, 25, 0)));
            Assert.That(hit.VictimAfter, Is.EqualTo(new ValorantVitals(70, 5, 0)));
        });
    }

    [Test]
    public void HitSoakedByTemporaryHealth_TakesHealthAndArmorFromEarlierHits()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 10, taken: 10, killed: false, lifeChanges:
            [Section(92, "AttachedDamageSection", 50, 45), Section(90, "HealthDamageSection", 100, 95)]));
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 20, taken: 20, killed: false, time: 11,
            lifeChanges: [Section(93, "OverhealDamageSection", 30, 10)]));

        var soaked = sink.Events.OfType<ValorantDamageDealt>().Last();
        Assert.Multiple(() =>
        {
            Assert.That(soaked.VictimBefore, Is.EqualTo(new ValorantVitals(95, 45, 30)));
            Assert.That(soaked.VictimAfter, Is.EqualTo(new ValorantVitals(95, 45, 10)));
        });
    }

    [Test]
    public void HitsBetweenTwoAgents_EndingInAKill_AreOneDuelCarryingTheKill()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 40, taken: 40, killed: false, time: 10, lifeChanges:
            [Section(92, "AttachedDamageSection", 50, 24), Section(90, "HealthDamageSection", 100, 86)]));
        enricher.Emit(Point(Cypher, attacker: Raze, dealt: 30, taken: 30, killed: false, time: 10.5f, lifeChanges:
            [Section(82, "HealthDamageSection", 100, 70)]));
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 160, taken: 110, killed: true, time: 11,
            region: EAresRegionalDamage.RegionalDamage_Headshot, lifeChanges:
            [Section(92, "AttachedDamageSection", 24, 0), Section(90, "HealthDamageSection", 86, 0)]));

        var duel = sink.Events.OfType<ValorantDuel>().Single();
        var kill = sink.Events.OfType<ValorantKill>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.IndexOf(duel), Is.GreaterThan(sink.Events.IndexOf(kill)));
            Assert.That(duel.Kill, Is.SameAs(kill));
            Assert.That(duel.StartSeconds, Is.EqualTo(10));
            Assert.That(duel.TimeSeconds, Is.EqualTo(11));
            Assert.That(duel.Opener.Player.Agent, Is.EqualTo("Cypher"));
            Assert.That((duel.Opener.Hits, duel.Opener.Headshots, duel.Opener.Damage), Is.EqualTo((2, 1, 150f)));
            Assert.That(duel.Opener.Start, Is.EqualTo(new ValorantVitals(100, 0, 0)));
            Assert.That(duel.Opener.End, Is.EqualTo(new ValorantVitals(70, 0, 0)));
            Assert.That(duel.Opener.Died, Is.False);
            Assert.That((duel.Other.Hits, duel.Other.Damage), Is.EqualTo((1, 30f)));
            Assert.That(duel.Other.Start, Is.EqualTo(new ValorantVitals(100, 50, 0)));
            Assert.That(duel.Other.Died, Is.True);
            Assert.That(duel.Loser, Is.SameAs(duel.Other));
            Assert.That(kill.KillerVitals, Is.EqualTo(new ValorantVitals(70, 0, 0)));
        });
    }

    [Test]
    public void Duel_WithoutAKill_ClosesAfterAPauseOfMoreThanThreeSeconds()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 26, taken: 26, killed: false, time: 10));
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 26, taken: 26, killed: false, time: 12.5f));
        enricher.Emit(Point(Reyna, attacker: Fade, dealt: 26, taken: 26, killed: false, time: 15));
        Assert.That(sink.Events.OfType<ValorantDuel>(), Is.Empty, "2.5 s after the last hit the duel is still open");

        enricher.Emit(Point(Reyna, attacker: Fade, dealt: 26, taken: 26, killed: false, time: 15.6f));
        var duel = sink.Events.OfType<ValorantDuel>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(duel.Kill, Is.Null);
            Assert.That(duel.Loser, Is.Null);
            Assert.That(duel.TimeSeconds, Is.EqualTo(12.5f));
            Assert.That(duel.Opener.Hits, Is.EqualTo(2));
            Assert.That(duel.Other.Player.Agent, Is.EqualTo("Raze"));
        });
    }

    [Test]
    public void ArmorBoughtThisRound_IsFullUntilTheFirstHit_AndKeptArmorKeepsItsValue()
    {
        var (enricher, sink) = Create();
        var heavy = ValorantShop.Find("HeavyArmorItem")!;
        enricher.Emit(Loadout(Cypher, new ValorantLoadoutItem(heavy, null, BoughtThisRound: true)));
        enricher.Emit(Point(Raze, attacker: Cypher, dealt: 160, taken: 100, killed: true, time: 10));
        Assert.That(sink.Events.OfType<ValorantKill>().Single().KillerVitals, Is.EqualTo(new ValorantVitals(100, 50, 0)));

        enricher.Emit(Point(Cypher, attacker: Reyna, dealt: 30, taken: 30, killed: false, time: 20, lifeChanges:
            [Section(85, "AttachedDamageSection", 50, 30), Section(82, "HealthDamageSection", 100, 90)]));
        enricher.Emit(Loadout(Cypher, new ValorantLoadoutItem(heavy, null, BoughtThisRound: false)));
        enricher.Emit(Point(Fade, attacker: Cypher, dealt: 160, taken: 100, killed: true, time: 40));
        Assert.That(sink.Events.OfType<ValorantKill>().Last().KillerVitals, Is.EqualTo(new ValorantVitals(90, 30, 0)));
    }

    private static ValorantPlayerLoadout Loadout(uint character, ValorantLoadoutItem? armor) =>
        new(0, 1, new ValorantActorRef(character, null, null, true, character, null, null), 800, 0, null, null, armor);

    private static ActorSpawned PlacedInLevel(uint actor, string levelName) =>
        new(0, 1, actor, 1, false, levelName, 0, null, null, 0, null, null, null, null);

    private static (ValorantCombatEventEnricher Enricher, CapturingReplayEventSink Sink) Create()
    {
        var sink = new CapturingReplayEventSink();
        var enricher = new ValorantCombatEventEnricher(sink, new NetGuidCache());
        RegisterPlayer(enricher, Cypher, CypherState, "Default__Gumshoe_PC_C", "cypher-puuid");
        RegisterPlayer(enricher, Raze, RazeState, "Default__Clay_PC_C", "raze-puuid");
        RegisterPlayer(enricher, Reyna, ReynaState, "Default__Vampire_PC_C", "reyna-puuid");
        RegisterPlayer(enricher, Fade, FadeState, "Default__BountyHunter_PC_C", "fade-puuid");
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
        enricher.Emit(new ExportGroupReceived(0, 1, playerState, playerState, 1, true, false, 0,
            descriptor.Path, descriptor.Kind, descriptor.Categories, 0, 0, null, null, null, 0, 0, true, descriptor, 0, []));
    }

    private static ActorSpawned Spawn(uint actor, string archetype) =>
        new(0, 1, actor, 1, true, null, actor + 100_000, $"/Game/X/{archetype.Replace("Default__", "")}.{archetype}",
            null, 0, null, null, null, null);

    private static DamageAssist Assist(uint playerState, byte type, uint? equippable)
    {
        var assist = new DamageAssist
        {
            AssistType = type,
            Assister = new NetObjectReference(playerState, null),
            AssistingEquippableClass = equippable is { } e ? new NetObjectReference(e, "/Game/X/Ability_E.Ability_E_C") : null,
        };
        return assist;
    }

    private static RpcReceived Point(uint victim, uint attacker, float dealt, float taken, bool killed,
        EAresRegionalDamage region = EAresRegionalDamage.RegionalDamage_Normal, uint creditState = 0,
        DamageAssist?[]? assists = null, NetObjectReference? icon = null, NetObjectReference? equippable = null,
        NetObjectReference? causer = null, float time = 10, DamageLifeChangeEvent?[]? lifeChanges = null)
    {
        var parameters = new MulticastNotifyDamagePointParameters
        {
            DamageDealt = dealt,
            DamageTaken = taken,
            DamageKilledTarget = killed,
            EventInstigatorPawn = new NetObjectReference(attacker, null),
            KillCreditPlayerState = new NetObjectReference(creditState, null),
            RegionalDamage = region,
            AssistsList = assists,
            DamageIcon = icon,
            EquippableUsed = equippable,
            DamageCauser = causer ?? default,
            LifeChangeEvents = lifeChanges,
        };
        return Rpc(victim, "MulticastNotifyDamage_Point", parameters, time);
    }

    private static RpcReceived Base(uint victim, bool killed)
    {
        var parameters = new MulticastNotifyDamageBaseParameters
        {
            DamageDealt = 0,
            DamageTaken = 0,
            DamageKilledTarget = killed,
            RegionalDamage = EAresRegionalDamage.RegionalDamage_Invalid_Radial,
        };
        return Rpc(victim, "MulticastNotifyDamage_Base", parameters);
    }

    /// <summary>A section of an agent's health in a damage RPC: <paramref name="pool"/> is <c>HealthDamageSection</c>, ...</summary>
    private static DamageLifeChangeEvent Section(uint section, string pool, float before, float after) => new()
    {
        ChangedComponent = new NetObjectReference(section, "/Game/Maps/X.X:PersistentLevel.Agent_PC_C_1." + pool),
        LifeResult = after,
        DeltaLife = after - before,
        AliveAfterChange = after > 0,
    };

    private static RpcReceived Rpc(uint victim, string name, object parameters, float time = 10) =>
        new(time, 1, victim, victim + 1, 1, "/Script/ShooterGame.DamageableComponent_ClassNetCache", name,
            "/Script/ShooterGame.DamageableComponent:" + name, 1, ExportCategory.Gunplay, 0, 0, true, parameters, 1, []);

    private sealed class CapturingReplayEventSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
