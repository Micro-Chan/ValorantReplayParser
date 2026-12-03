using Replay.Valorant.Abilities;
using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Models.Unreal;
using Replay.Valorant.AbilitySystem;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Tests.Effects;

public sealed class ValorantGameplayEffectEventEnricherTests
{
    private const uint Clove = 770;
    private const uint ClovePlayerState = 771;
    private const uint Jett = 1066;
    private const uint JettPlayerState = 1067;
    private const uint Fade = 666;
    private const uint FadePlayerState = 667;
    private const uint Prowler = 5000;

    [TestCase("Buff_Assist_Smoke", ValorantGameplayEffectKind.AssistEligible, "Smoke")]
    [TestCase("Buff_AssistTail_Blind", ValorantGameplayEffectKind.AssistGraceWindow, "Blind")]
    [TestCase("Buff_Aggrobot_GoopFlash", ValorantGameplayEffectKind.AssistEligible, "Blind")]
    [TestCase("Buff_Aggrobot_AssistTail_Blind", ValorantGameplayEffectKind.AssistGraceWindow, "Blind")]
    [TestCase("Buff_Global_Concuss", ValorantGameplayEffectKind.Other, null)]
    public void Classify_KnowsAgentNamedAssistMarkers(string effectName, ValorantGameplayEffectKind kind, string? category)
    {
        Assert.That(ValorantGameplayEffectEventEnricher.Classify(effectName, out var assistCategory), Is.EqualTo(kind));
        Assert.That(assistCategory, Is.EqualTo(category));
    }

    [Test]
    public void SmokeAssist_StartsRefreshesAndEndsWithPlayersResolved()
    {
        var (enricher, sink) = Create();
        Effects(enricher, 54.9f, Jett, updates: [Effect(2, "Buff_Assist_Smoke_Smonk", Clove)]);
        Effects(enricher, 56.0f, Jett, updates: [new ActiveGameplayEffectUpdate { ReplicationId = 2, StackCount = 1 }]);
        Effects(enricher, 58.9f, Jett, removed: [2]);

        var started = sink.Events.OfType<ValorantGameplayEffectStarted>().Single().Effect;
        var refreshed = sink.Events.OfType<ValorantGameplayEffectRefreshed>().Single();
        var ended = sink.Events.OfType<ValorantGameplayEffectEnded>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(started.EffectName, Is.EqualTo("Buff_Assist_Smoke_Smonk"));
            Assert.That(started.Kind, Is.EqualTo(ValorantGameplayEffectKind.AssistEligible));
            Assert.That(started.AssistCategory, Is.EqualTo("Smoke_Smonk"));
            Assert.That(started.Target.Agent, Is.EqualTo("Jett"));
            Assert.That(started.Target.IsPlayerCharacter, Is.True);
            Assert.That(started.Target.PlayerStateNetGuid, Is.EqualTo(JettPlayerState));
            Assert.That(started.Target.Subject, Is.EqualTo("jett-puuid"));
            Assert.That(started.Instigator!.Agent, Is.EqualTo("Clove"));
            Assert.That(started.Instigator.Subject, Is.EqualTo("clove-puuid"));
            Assert.That(started.SourceObject!.Value.NetGuid, Is.EqualTo(3088));
            Assert.That(refreshed.RefreshCount, Is.EqualTo(1));
            Assert.That(refreshed.Effect.StackCount, Is.EqualTo(1));
            Assert.That(ended.ActiveSeconds, Is.EqualTo(4.0f).Within(0.001f));
            Assert.That(ended.RefreshCount, Is.EqualTo(1));
            Assert.That(ended.Reason, Is.EqualTo(ValorantGameplayEffectEndReason.Removed));
        });
    }

    [Test]
    public void AssistTail_IsAGraceWindow()
    {
        var (enricher, sink) = Create();
        Effects(enricher, 58.9f, Jett, updates: [Effect(3, "Buff_AssistTail_Smoke_Smonk", Clove)]);

        var effect = sink.Events.OfType<ValorantGameplayEffectStarted>().Single().Effect;
        Assert.Multiple(() =>
        {
            Assert.That(effect.Kind, Is.EqualTo(ValorantGameplayEffectKind.AssistGraceWindow));
            Assert.That(effect.AssistCategory, Is.EqualTo("Smoke_Smonk"));
        });
    }

    [Test]
    public void NonPlayerTarget_ResolvesToItsOwner()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Spawn(60, Prowler, "Default__Pawn_BountyHunter_4_WolfHound_C"));
        enricher.Emit(new ValorantActorOwnerObserved(60, 1, Prowler, new ActorOwnerReferences(null, Fade, null)));
        Effects(enricher, 61, Prowler, updates: [Effect(1, "Buff_Assist_Smoke_Smonk", Clove)]);

        var target = sink.Events.OfType<ValorantGameplayEffectStarted>().Single().Effect.Target;
        Assert.Multiple(() =>
        {
            Assert.That(target.IsPlayerCharacter, Is.False);
            Assert.That(target.ClassName, Is.EqualTo("Pawn_BountyHunter_4_WolfHound"));
            Assert.That(target.Agent, Is.EqualTo("Fade"));
            Assert.That(target.PlayerCharacterNetGuid, Is.EqualTo(Fade));
            Assert.That(target.Subject, Is.EqualTo("fade-puuid"));
        });
    }

    [Test]
    public void CompletedPlant_CreditsThePlanterWhenTheSpikeAppears()
    {
        var (enricher, sink) = Create();
        Effects(enricher, 148.4f, Fade, updates: [Effect(5, "BombInteractionBuff", instigator: null)]);
        Effects(enricher, 152.4f, Fade, removed: [5]);
        enricher.Emit(Spawn(152.44f, 7214, "Default__TimedBomb_C", new FVector(6391.3, 26.7, 202.6)));

        var planted = sink.Events.OfType<ValorantSpikePlanted>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.OfType<ValorantGameplayEffectStarted>().Single().Effect.Kind,
                Is.EqualTo(ValorantGameplayEffectKind.SpikePlantInteraction));
            Assert.That(planted.SpikeActorNetGuid, Is.EqualTo(7214));
            Assert.That(planted.Planter!.Subject, Is.EqualTo("fade-puuid"));
            Assert.That(planted.InteractionSeconds, Is.EqualTo(4.0f).Within(0.001f));
            Assert.That(planted.Location, Is.EqualTo(new FVector(6391.3, 26.7, 202.6)));
        });
    }

    [Test]
    public void PlantCutOffByRoundTransition_IsReportedAsSuch()
    {
        var (enricher, sink) = Create();
        Effects(enricher, 274.6f, Fade, updates: [Effect(6, "BombInteractionBuff", instigator: null)]);
        enricher.Emit(new ValorantRoundPhaseChanged(276.9f, 1, 1, ValorantRoundPhase.RoundEnded));
        Effects(enricher, 277.0f, Fade, removed: [6]);

        var ended = sink.Events.OfType<ValorantGameplayEffectEnded>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(ended.Reason, Is.EqualTo(ValorantGameplayEffectEndReason.RoundTransition));
            Assert.That(ended.ActiveSeconds, Is.EqualTo(2.4f).Within(0.001f));
            Assert.That(sink.Events.OfType<ValorantSpikePlanted>(), Is.Empty);
        });
    }

    [Test]
    public void InteractionFreeze_IsAnInteraction()
    {
        var (enricher, sink) = Create();
        Effects(enricher, 1, Jett, updates: [Effect(1, "Buff_InteractionFreeze", instigator: null)]);

        Assert.That(sink.Events.OfType<ValorantGameplayEffectStarted>().Single().Effect.Kind,
            Is.EqualTo(ValorantGameplayEffectKind.Interaction));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TwoSecondHoldEndingAsAnOrbCloses_IsAnUltOrbTaken(bool orbClosesFirst)
    {
        var (enricher, sink) = Create();
        enricher.Emit(Spawn(10, 8000, "Default__UltPointOrb_C", new FVector(100, 200, 50)));
        Effects(enricher, 30.0f, Jett, updates: [Effect(1, "Buff_InteractionFreeze", instigator: null)]);
        var close = new ActorClosed(32.05f, 1, 8000, 1, ChannelCloseReason.Destroyed);
        if (orbClosesFirst)
        {
            enricher.Emit(close);
        }

        Effects(enricher, 32.0f, Jett, removed: [1]);
        if (!orbClosesFirst)
        {
            enricher.Emit(close);
        }

        var taken = sink.Events.OfType<ValorantUltOrbTaken>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(taken.Player.Subject, Is.EqualTo("jett-puuid"));
            Assert.That(taken.OrbActorNetGuid, Is.EqualTo(8000));
            Assert.That(taken.Location, Is.EqualTo(new FVector(100, 200, 50)));
            Assert.That(taken.HoldSeconds, Is.EqualTo(2.0f).Within(0.001f));
        });
    }

    [Test]
    public void OrbClosingWithoutAHold_IsNotTaken()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Spawn(10, 8000, "Default__UltPointOrb_C"));
        Effects(enricher, 30.0f, Jett, updates: [Effect(1, "Buff_InteractionFreeze", instigator: null)]);
        Effects(enricher, 30.1f, Jett, removed: [1]); // a tap
        enricher.Emit(new ActorClosed(30.1f, 1, 8000, 1, ChannelCloseReason.Destroyed));

        Assert.That(sink.Events.OfType<ValorantUltOrbTaken>(), Is.Empty);
    }

    [Test]
    public void CancelledPlant_IsAPlainRemoval()
    {
        var (enricher, sink) = Create();
        Effects(enricher, 667.5f, Fade, updates: [Effect(7, "BombInteractionBuff", instigator: null)]);
        Effects(enricher, 667.6f, Fade, removed: [7]);

        Assert.That(sink.Events.OfType<ValorantGameplayEffectEnded>().Single().Reason,
            Is.EqualTo(ValorantGameplayEffectEndReason.Removed));
    }

    [Test]
    public void InitialEffectListFromTheComponent_IsTracked()
    {
        var (enricher, sink) = Create();
        var component = new Replay.Valorant.Descriptors.AresAbilitySystemComponentDescriptor
        {
            ActiveGameplayEffects = new ActiveGameplayEffectsDelta(1, 0, [], [Effect(9, "CanPickupBombBuff", instigator: null)]),
        };
        enricher.Emit(new ExportGroupReceived(10, 1, Jett, 99, 1, false, false, 0, component.Path, component.Kind,
            component.Categories, 0, 0, null, null, null, 0, 0, true, component, 0, []));

        var effect = sink.Events.OfType<ValorantGameplayEffectStarted>().Single().Effect;
        Assert.Multiple(() =>
        {
            Assert.That(effect.EffectName, Is.EqualTo("CanPickupBombBuff"));
            Assert.That(effect.Kind, Is.EqualTo(ValorantGameplayEffectKind.Other));
            Assert.That(effect.Target.Subject, Is.EqualTo("jett-puuid"));
        });
    }

    [Test]
    public void ReusedIdWithADifferentEffect_EndsTheOldOne()
    {
        var (enricher, sink) = Create();
        Effects(enricher, 1, Jett, updates: [Effect(2, "Buff_Assist_Smoke_Smonk", Clove)]);
        Effects(enricher, 2, Jett, updates: [Effect(2, "Debuff_GrievousWounds", Fade)]);

        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.OfType<ValorantGameplayEffectEnded>().Single().Effect.EffectName,
                Is.EqualTo("Buff_Assist_Smoke_Smonk"));
            Assert.That(sink.Events.OfType<ValorantGameplayEffectStarted>().Select(e => e.Effect.EffectName),
                Is.EqualTo(new[] { "Buff_Assist_Smoke_Smonk", "Debuff_GrievousWounds" }));
        });
    }

    [Test]
    public void TargetClosedAndReplayEnd_EndActiveEffects()
    {
        var (enricher, sink) = Create();
        Effects(enricher, 1, Jett, updates: [Effect(1, "Debuff_GrievousWounds", Fade)]);
        Effects(enricher, 1, Fade, updates: [Effect(1, "Debuff_GrievousWounds", Jett)]);
        enricher.Emit(new ActorClosed(2, 1, Jett, 1, ChannelCloseReason.Destroyed));
        enricher.Complete();

        var reasons = sink.Events.OfType<ValorantGameplayEffectEnded>().ToDictionary(e => e.Effect.Target.ActorNetGuid, e => e.Reason);
        Assert.Multiple(() =>
        {
            Assert.That(reasons[Jett], Is.EqualTo(ValorantGameplayEffectEndReason.TargetClosed));
            Assert.That(reasons[Fade], Is.EqualTo(ValorantGameplayEffectEndReason.ReplayEnded));
        });
    }

    [Test]
    public void EffectOnABodyKilledThisRound_IsMarkedDeadUntilTheNextBuyPhase()
    {
        var (enricher, sink) = Create();
        Effects(enricher, 1, Jett, updates: [Effect(1, "Buff_Assist_Smoke_Smonk", Clove)]);
        enricher.Emit(Kill(334.15f, Jett));
        Effects(enricher, 334.36f, Jett, updates: [Effect(2, "Buff_Assist_Smoke_Smonk", Clove)]);
        enricher.Emit(new ValorantRoundPhaseChanged(347.6f, 1, 1, ValorantRoundPhase.BuyPhaseStarted));
        Effects(enricher, 350, Jett, updates: [Effect(3, "CanPickupBombBuff", instigator: null)]);

        var deadFlags = sink.Events.OfType<ValorantGameplayEffectStarted>().Select(e => e.Effect.TargetWasDead);
        Assert.That(deadFlags, Is.EqualTo(new[] { false, true, false }));
    }

    [Test]
    public void CloveRevivedByNotDeadYet_IsAliveAgain()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Kill(10, Clove));
        Effects(enricher, 11, Clove, updates: [Effect(1, "Buff_Smonk_X_ReactiveRes_GhostForm", Clove)]);
        Effects(enricher, 14, Clove, updates: [Effect(2, "Buff_Smonk_X_FightingStateTracker", Clove)]);
        Effects(enricher, 15, Clove, updates: [Effect(3, "Buff_Global_Concuss", instigator: null)]);

        var deadFlags = sink.Events.OfType<ValorantGameplayEffectStarted>().Select(e => e.Effect.TargetWasDead);
        Assert.That(deadFlags, Is.EqualTo(new[] { true, false, false }));
    }

    [Test]
    public void RevivedOrRespawnedCharacter_IsAliveAgain()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Life(1, Jett, alive: true, respawn: 3));
        enricher.Emit(Kill(10, Jett));
        Effects(enricher, 11, Jett, updates: [Effect(1, "Buff_Global_Concuss", instigator: null)]);
        enricher.Emit(Life(11.5f, Jett, alive: true, respawn: 3)); // re-sent, same life
        Effects(enricher, 12, Jett, updates: [Effect(2, "Buff_Global_Concuss", instigator: null)]);
        enricher.Emit(Life(13, Jett, alive: true, respawn: 4)); // Resurrection
        Effects(enricher, 14, Jett, updates: [Effect(3, "Buff_Global_Concuss", instigator: null)]);

        var deadFlags = sink.Events.OfType<ValorantGameplayEffectStarted>().Select(e => e.Effect.TargetWasDead);
        Assert.That(deadFlags, Is.EqualTo(new[] { true, true, false }));
    }

    private static RpcReceived Life(float time, uint character, bool alive, int respawn) =>
        new(time, 1, character, character + 1, 1, "/Script/ShooterGame.DamageableComponent_ClassNetCache",
            "MulticastSectionLifeChange", "/Script/ShooterGame.DamageableComponent:MulticastSectionLifeChange", 1,
            Replay.Models.Descriptors.ExportCategory.Gunplay, 0, 0, true,
            new Replay.Valorant.Combat.MulticastSectionLifeChangeParameters { AliveOnServer = alive, RespawnNumber = respawn },
            1, []);

    [Test]
    public void ConfirmedEffect_CarriesItsMeaning()
    {
        var (enricher, sink) = Create();
        Effects(enricher, 1, Jett, updates: [Effect(1, "Buff_Global_Concuss", instigator: null), Effect(2, "Buff_Unknown", null)]);

        var infos = sink.Events.OfType<ValorantGameplayEffectStarted>().Select(e => e.Effect.Info?.Category);
        Assert.That(infos, Is.EqualTo(new ValorantEffectCategory?[] { ValorantEffectCategory.Stun, null }));
    }

    private static Replay.Valorant.Events.Combat.ValorantKill Kill(float time, uint victim)
    {
        var victimRef = new ValorantActorRef(victim, "Wushu_PC", "Jett", true, victim, JettPlayerState, "jett-puuid");
        var hit = new Replay.Valorant.Events.Combat.ValorantDamageDealt(time, 1, victimRef, null, 100, 100, null, true,
            null, null, true);
        return new Replay.Valorant.Events.Combat.ValorantKill(time, 1, victimRef, null, null, [], hit);
    }

    [Test]
    public void SourceGivenAsABareNetGuid_ResolvesToTheAbility()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Spawn(0, 3200, "Default__Ability_Smonk_E_MapTargetSmokeV2_C"));
        var update = Effect(2, "Buff_Assist_Smoke_Smonk", Clove) with
        {
            Source = new GameplayEffectSource(new NetObjectReference(Clove, null), null, new NetObjectReference(3200, null), 0),
        };
        Effects(enricher, 54.9f, Jett, updates: [update]);
        Effects(enricher, 55.0f, Jett, updates: [Effect(3, "Buff_Assist_Smoke_Smonk", Clove)]); // unknown source class

        var abilities = sink.Events.OfType<ValorantGameplayEffectStarted>().Select(e => e.Effect.Ability).ToArray();
        Assert.That(abilities, Is.EqualTo(new[] { new Replay.Valorant.Abilities.ValorantAbility("Clove", Replay.Valorant.Abilities.ValorantAbilitySlot.E, "Ruse"), null }));
    }

    [Test]
    public void NativeEventsAreForwardedFirst()
    {
        var (enricher, sink) = Create();
        var rpc = Effects(enricher, 1, Jett, updates: [Effect(1, "Buff_Assist_Smoke_Smonk", Clove)]);

        Assert.Multiple(() =>
        {
            Assert.That(sink.Events[^2], Is.SameAs(rpc));
            Assert.That(sink.Events[^1], Is.TypeOf<ValorantGameplayEffectStarted>());
        });
    }

    private static (ValorantGameplayEffectEventEnricher Enricher, CapturingReplayEventSink Sink) Create()
    {
        var sink = new CapturingReplayEventSink();
        var enricher = new ValorantGameplayEffectEventEnricher(sink, new NetGuidCache());
        RegisterPlayer(enricher, Clove, ClovePlayerState, "Default__Smonk_PC_C", "clove-puuid");
        RegisterPlayer(enricher, Jett, JettPlayerState, "Default__Wushu_PC_C", "jett-puuid");
        RegisterPlayer(enricher, Fade, FadePlayerState, "Default__BountyHunter_PC_C", "fade-puuid");
        sink.Events.Clear();
        return (enricher, sink);
    }

    private static void RegisterPlayer(ValorantGameplayEffectEventEnricher enricher, uint character, uint playerState,
        string archetype, string subject)
    {
        enricher.Emit(Spawn(0, character, archetype));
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

    private static ActorSpawned Spawn(float time, uint actor, string archetype, FVector? location = null) =>
        new(time, 1, actor, 1, true, null, actor + 100_000, $"/Game/X/{archetype.Replace("Default__", "")}.{archetype}",
            null, 0, location, null, null, null);

    private static ActiveGameplayEffectUpdate Effect(int id, string name, uint? instigator) => new()
    {
        ReplicationId = id,
        Definition = new NetObjectReference(4000, $"/Game/X/{name}.Default__{name}_C"),
        Duration = -1,
        StackCount = 1,
        Source = new GameplayEffectSource(
            instigator is { } i ? new NetObjectReference(i, null) : null,
            null,
            new NetObjectReference(3088, "/Game/X/Ability.Default__Ability_C"),
            instigator is null ? null : 0),
    };

    private static RpcReceived Effects(ValorantGameplayEffectEventEnricher enricher, float time, uint target,
        int[]? removed = null, ActiveGameplayEffectUpdate[]? updates = null)
    {
        var rpc = new RpcReceived(time, 1, target, target + 1, 1, ActiveGameplayEffectsDecoder.ComponentPath + "_ClassNetCache",
            ActiveGameplayEffectsDecoder.FieldName, ActiveGameplayEffectsDecoder.ComponentPath + ":ActiveGameplayEffects", 1,
            ExportCategory.Ability, 0, 0, true,
            new ActiveGameplayEffectsDelta(1, 0, removed ?? [], updates ?? []), 1, []);
        enricher.Emit(rpc);
        return rpc;
    }

    private sealed class CapturingReplayEventSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
