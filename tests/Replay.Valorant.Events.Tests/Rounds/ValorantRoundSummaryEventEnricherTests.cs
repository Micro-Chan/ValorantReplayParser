using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Abilities;
using Replay.Valorant.Combat;
using Replay.Valorant.Events.Abilities;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Maps;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Tests.Rounds;

public sealed class ValorantRoundSummaryEventEnricherTests
{
    private const uint AttackTeam = 1;
    private const uint DefenceTeam = 2;
    private static readonly ValorantActorRef Raze = Agent(101, 11, "Clay_PC", "Raze");
    private static readonly ValorantActorRef Jett = Agent(102, 12, "Wushu_PC", "Jett");
    private static readonly ValorantActorRef Sage = Agent(201, 21, "Thorne_PC", "Sage");
    private static readonly ValorantActorRef Omen = Agent(202, 22, "Wraith_PC", "Omen");

    [Test]
    public void Round_IsSummedUpBeforeTheNextBuyPhase()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantRoundSummaryEventEnricher(sink);
        var round = Round(out var grenade, out var firstBlood, out var trade, out var last);
        foreach (var replayEvent in round)
        {
            enricher.Emit(replayEvent);
        }

        var nextBuy = Phase(40, ValorantRoundPhase.BuyPhaseStarted);
        enricher.Emit(nextBuy);

        var summary = sink.Events.OfType<ValorantRoundSummary>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.IndexOf(summary), Is.LessThan(sink.Events.IndexOf(nextBuy)));
            Assert.That(summary.Round, Is.EqualTo(1));
            Assert.That(summary.LiveSeconds, Is.EqualTo(10));
            Assert.That(summary.Result!.Outcome, Is.EqualTo(AresRoundOutcome.Elimination));

            Assert.That(summary.Kills.Select(k => k.Kill), Is.EqualTo(new[] { firstBlood, trade, last }));
            Assert.That(summary.FirstBlood!.Kill, Is.SameAs(firstBlood));
            Assert.That(summary.Kills[0].TradedBy, Is.SameAs(trade), "Omen killed Raze 1 s after Raze killed Sage");
            Assert.That(summary.Kills[1].IsTrade, Is.True);
            Assert.That(summary.Kills[1].TradedBy, Is.Null, "Jett killed Omen 13 s later: too late to trade Raze");
            Assert.That(summary.Kills.Select(k => (k.AttackersAlive, k.DefendersAlive)), Is.EqualTo(new[] { (2, 1), (1, 1), (1, 0) }));
            Assert.That(summary.Kills.Any(k => k.AfterRoundDecided), Is.False);

            var raze = summary.Players.Single(p => p.Player.Agent == "Raze");
            Assert.That((raze.Role, raze.Kills, raze.Deaths, raze.Died, raze.DeathTraded), Is.EqualTo((AresTeamRole.Attacker, 1, 1, true, false)));
            Assert.That(raze.DamageDealt, Is.EqualTo(150));
            Assert.That(raze.Utility, Is.EqualTo(new[] { grenade.Ability.Label }));
            Assert.That(summary.Players.Single(p => p.Player.Agent == "Sage").DeathTraded, Is.True);

            var effect = summary.UtilityEffects.Single();
            Assert.That(effect.Use, Is.SameAs(grenade));
            Assert.That((effect.Target.Agent, effect.Outcome, effect.OnEnemy, effect.Seconds), Is.EqualTo(("Sage", "concussed", true, 2.5f)));
            Assert.That(effect.Caster!.Agent, Is.EqualTo("Raze"));

            Assert.That(summary.Snapshots.Select(s => s.Moment), Is.EqualTo(new[] { "first contact", "15s after barrier drop" }));
            Assert.That(summary.Snapshots[0].Places.Select(p => (p.Player.Agent, p.Callout)),
                Is.EquivalentTo(new[] { ("Raze", "A Main"), ("Jett", "A Main"), ("Sage", "A Site"), ("Omen", "A Site") }));
            Assert.That(summary.Snapshots[1].Places.Select(p => p.Player.Agent), Is.EquivalentTo(new[] { "Jett", "Omen" }));
        });
    }

    [Test]
    public void SpikeDetonation_IsNotADeathOnTheScoreboard_AndARevivedPlayerIsNotDead()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantRoundSummaryEventEnricher(sink);
        foreach (var replayEvent in Setup())
        {
            enricher.Emit(replayEvent);
        }

        enricher.Emit(Phase(10, ValorantRoundPhase.RoundLive));
        enricher.Emit(Kill(20, Sage, Raze, 150));
        enricher.Emit(new RpcReceived(25, 1, Sage.ActorNetGuid, 0, 0, "", "MulticastSectionLifeChange", "", 0, default, 0, 0, true,
            new MulticastSectionLifeChangeParameters { AliveOnServer = true, RespawnNumber = 2 }, 0, []));
        var spike = new ValorantDamageSource("Spike", ValorantDamageSourceKind.Spike);
        enricher.Emit(Kill(60, Omen, Omen, 100, spike, credit: 22));
        enricher.Complete();

        var summary = sink.Events.OfType<ValorantRoundSummary>().Single();
        var sage = summary.Players.Single(p => p.Player.Agent == "Sage");
        var omen = summary.Players.Single(p => p.Player.Agent == "Omen");
        Assert.Multiple(() =>
        {
            Assert.That(summary.Revives.Select(r => (r.TimeSeconds, r.Player.Agent)), Is.EqualTo(new[] { (25f, "Sage") }));
            Assert.That((sage.Deaths, sage.Died), Is.EqualTo((1, false)));
            Assert.That((omen.Deaths, omen.Died), Is.EqualTo((0, true)));
            Assert.That(summary.Kills[1].DefendersAlive, Is.EqualTo(1), "Sage is back up when Omen dies");
        });
    }

    /// <summary>
    /// A flash hit carries the blind time the game gave: in front of the player it is a blind with seconds, beside or
    /// behind them (0 s) the player turned away. The game's blind assist marker for the same flash adds nothing.
    /// </summary>
    [Test]
    public void FlashHits_AreBlindsWithTheirTime_OrTurnedAway()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantRoundSummaryEventEnricher(sink);
        foreach (var replayEvent in Setup())
        {
            enricher.Emit(replayEvent);
        }

        const uint flashActor = 6000;
        var blindside = ValorantAbilities.Find("Projectile_Stealth_Q_BounceFlash")!;
        var use = new ValorantUtilityUsed(12, 1, new ValorantActorRef(flashActor, "Projectile_Stealth_Q_BounceFlash_C", "Raze", false,
            Raze.ActorNetGuid, Raze.PlayerStateNetGuid, Raze.Subject), blindside, null, null);
        enricher.Emit(Phase(10, ValorantRoundPhase.RoundLive));
        enricher.Emit(use);
        enricher.Emit(FlashHit(12.6f, flashActor, Sage, 1.4f));
        enricher.Emit(FlashHit(12.6f, flashActor, Omen, 0f));
        foreach (var target in new[] { Sage, Omen })
        {
            var marker = new ValorantGameplayEffect(8, "AssistEligible_Blind", ValorantGameplayEffectKind.AssistEligible, "Blind", target, Raze,
                new NetObjectReference(flashActor, null), null, 5, null, null, 12.6f, false, blindside);
            enricher.Emit(new ValorantGameplayEffectStarted(12.6f, 1, marker));
        }

        enricher.Complete();

        var effects = sink.Events.OfType<ValorantRoundSummary>().Single().UtilityEffects;
        Assert.That(effects.Select(e => (e.Target.Agent, e.Outcome, e.Seconds)),
            Is.EquivalentTo(new (string?, string, float?)[] { ("Sage", "blinded", 1.4f), ("Omen", "turned away", null) }));
        Assert.That(effects, Has.All.Matches<ValorantUtilityEffect>(e => ReferenceEquals(e.Use, use)));
    }

    private static Replay.Valorant.Events.Flashes.ValorantFlashPlayerHit FlashHit(float time, uint flashActor, ValorantActorRef target, float seconds) =>
        new(time, 1, flashActor, Replay.Valorant.Events.Flashes.ValorantFlashKind.YoruBlindside, target.ActorNetGuid, target.PlayerStateNetGuid,
            target.Subject, seconds, 1, 1, null, flashActor, null, Replay.Valorant.Events.Flashes.ValorantFlashHitCorrelation.CausingProjectile,
            Replay.Valorant.Events.Flashes.ValorantFlashDurationSource.BlindManagerInitialDuration);

    private static IEnumerable<ReplayEvent> Setup()
    {
        yield return new ValorantTeamUpdated(0, 1, new ValorantTeam(AttackTeam, AresTeamRole.Attacker, AresTeamRole.Attacker, 0, 0, 0));
        yield return new ValorantTeamUpdated(0, 1, new ValorantTeam(DefenceTeam, AresTeamRole.Defender, AresTeamRole.Defender, 0, 0, 0));
        foreach (var (player, team) in new[] { (Raze, AttackTeam), (Jett, AttackTeam), (Sage, DefenceTeam), (Omen, DefenceTeam) })
        {
            yield return new ValorantPlayerTeamAssigned(0, 1, player.PlayerStateNetGuid!.Value, player.Subject, team);
        }

        yield return Phase(0, ValorantRoundPhase.BuyPhaseStarted);
        foreach (var (player, callout) in new[] { (Raze, "A Main"), (Jett, "A Main"), (Sage, "A Site"), (Omen, "A Site") })
        {
            yield return new ValorantPlayerRegionChanged(1, 1, player, "Region", callout);
        }
    }

    private static IEnumerable<ReplayEvent> Round(out ValorantUtilityUsed grenade, out ValorantKill firstBlood,
        out ValorantKill trade, out ValorantKill last)
    {
        var ability = ValorantAbilities.Find("Ability_Clay_4_ClusterGrenade")!;
        grenade = new ValorantUtilityUsed(12, 1, new ValorantActorRef(5000, "GameObject_Clay_4", "Raze", false, Raze.ActorNetGuid,
            Raze.PlayerStateNetGuid, Raze.Subject), ability, null, null);
        var concuss = new ValorantGameplayEffect(7, "Buff_Global_Concuss", ValorantGameplayEffectKind.Other, null, Sage, Raze,
            new NetObjectReference(5000, null), null, 2.5f, null, null, 12.5f, false, ability,
            new ValorantEffectInfo("Buff_Global_Concuss", ValorantEffectCategory.Stun, "concussed"));
        firstBlood = Kill(16, Sage, Raze, 100);
        trade = Kill(17, Raze, Omen, 100);
        last = Kill(30, Omen, Jett, 100);
        return Setup().Concat(new ReplayEvent[]
        {
            Phase(10, ValorantRoundPhase.RoundLive),
            grenade,
            new ValorantGameplayEffectStarted(12.5f, 1, concuss),
            new ValorantGameplayEffectEnded(15, 1, concuss, 2.5f, 0, ValorantGameplayEffectEndReason.Removed),
            Hit(15, Sage, Raze, 50, killed: false),
            firstBlood.FinalHit,
            firstBlood,
            trade,
            last,
            new ValorantRoundDecided(30.1f, 1, 1, "Red", AresTeamRole.Attacker, AresRoundOutcome.Elimination, AttackTeam),
        });
    }

    private static ValorantKill Kill(float time, ValorantActorRef victim, ValorantActorRef killer, float damage,
        ValorantDamageSource? source = null, uint? credit = null) =>
        new(time, 1, victim, killer, credit ?? killer.PlayerStateNetGuid, [], Hit(time, victim, killer, damage, killed: true, source));

    private static ValorantDamageDealt Hit(float time, ValorantActorRef victim, ValorantActorRef attacker, float damage, bool killed,
        ValorantDamageSource? source = null) =>
        new(time, 1, victim, attacker, damage, damage, null, killed, null, null, true, source);

    private static ValorantRoundPhaseChanged Phase(float time, ValorantRoundPhase phase) => new(time, 1, 0, phase);

    private static ValorantActorRef Agent(uint character, uint state, string className, string agent) =>
        new(character, className, agent, true, character, state, "puuid-" + agent);

    private sealed class CapturingSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];

        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
