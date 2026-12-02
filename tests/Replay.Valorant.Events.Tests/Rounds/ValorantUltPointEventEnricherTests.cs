using Replay.Models.Events;
using Replay.Valorant.Combat;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Tests.Rounds;

public sealed class ValorantUltPointEventEnricherTests
{
    private const uint Sova = 50;
    private const uint Clove = 318;

    [Test]
    public void KillAndDeath_GiveTheKillerAndTheVictimAPoint()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Points(0, Sova, 2));
        enricher.Emit(Points(0, Clove, 3));
        enricher.Emit(Kill(60, killer: Sova, victim: Clove));
        enricher.Emit(Points(60, Sova, 3));
        enricher.Emit(Points(60, Clove, 4));
        enricher.Complete();

        var changes = sink.Events.OfType<ValorantUltPointsChanged>().Where(c => c.TimeSeconds == 60).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(changes.Select(c => (c.PlayerStateNetGuid, c.PreviousPoints, c.Points, c.Cause)), Is.EqualTo(new[]
            {
                (Sova, 2, 3, ValorantUltPointCause.Kill),
                (Clove, 3, 4, ValorantUltPointCause.Death),
            }));
            Assert.That(changes[0].Subject, Is.EqualTo("sova-puuid"));
        });
    }

    [Test]
    public void OrbRecognisedAfterThePoint_IsStillTheCause()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Points(68.9f, Sova, 1));
        enricher.Emit(new ValorantUltOrbTaken(69.0f, 1, Ref(Sova), 900, null, 2.0f));
        enricher.Emit(Phase(80, ValorantRoundPhase.RoundEnded));

        Assert.That(sink.Events.OfType<ValorantUltPointsChanged>().Single().Cause, Is.EqualTo(ValorantUltPointCause.UltOrb));
    }

    [Test]
    public void PlantDefuseAndUltUse_AreNamed()
    {
        var (enricher, sink) = Create();
        enricher.Emit(new ValorantSpikePlanted(159, 1, 700, null, Ref(Sova), 4.0f));
        enricher.Emit(Points(159, Sova, 4));
        enricher.Emit(Points(177.5f, Clove, 5));
        enricher.Emit(new ValorantRoundDecided(177.7f, 1, 2, "Blue", AresTeamRole.Defender, AresRoundOutcome.Defuse, 1));
        enricher.Emit(Points(200, Sova, 0));
        enricher.Complete();

        Assert.That(sink.Events.OfType<ValorantUltPointsChanged>().Select(c => c.Cause), Is.EqualTo(new[]
        {
            ValorantUltPointCause.SpikePlanted, ValorantUltPointCause.SpikeDefused, ValorantUltPointCause.UltUsed,
        }));
    }

    [Test]
    public void RoundStartChanges_AreLateDeathPointsHalfTimeAndOvertime()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Phase(0, ValorantRoundPhase.BuyPhaseStarted));
        enricher.Emit(Points(50, Clove, 1));
        enricher.Emit(Phase(100,ValorantRoundPhase.BuyPhaseStarted));
        enricher.Emit(Points(100.1f, Clove, 2));
        enricher.Emit(new ValorantRoundDecided(1000, 1, 12, "Blue", AresTeamRole.Defender, AresRoundOutcome.Elimination, 1));
        enricher.Emit(Phase(1010, ValorantRoundPhase.BuyPhaseStarted));
        enricher.Emit(Points(1010, Clove, 0));
        enricher.Emit(Points(1500, Clove, 7));
        enricher.Emit(new ValorantRoundDecided(2000, 1, 24, "Red", AresTeamRole.Attacker, AresRoundOutcome.Elimination, 2));
        enricher.Emit(Phase(2010, ValorantRoundPhase.BuyPhaseStarted));
        enricher.Emit(Phase(2010, ValorantRoundPhase.BuyPhaseStarted)); // sent twice
        enricher.Emit(Points(2010, Clove, 5));
        enricher.Complete();

        var changes = sink.Events.OfType<ValorantUltPointsChanged>().Where(c => c.TimeSeconds >= 100).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(changes.Select(c => c.Cause), Is.EqualTo(new[]
            {
                ValorantUltPointCause.LateDeathReward, ValorantUltPointCause.HalfTimeReset, ValorantUltPointCause.Unknown,
                ValorantUltPointCause.OvertimeReset,
            }));
            Assert.That(changes.Select(c => c.RoundNumber), Is.EqualTo(new[] { 2, 13, 13, 25 }));
        });
    }

    [Test]
    public void FirstCountOfZero_IsNotAChange()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Points(0, Sova, 0));
        enricher.Complete();

        Assert.That(sink.Events.OfType<ValorantUltPointsChanged>(), Is.Empty);
    }

    private static (ValorantUltPointEventEnricher Enricher, CapturingSink Sink) Create()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantUltPointEventEnricher(sink);
        enricher.Emit(Subject(Sova, "sova-puuid"));
        enricher.Emit(Subject(Clove, "clove-puuid"));
        return (enricher, sink);
    }

    private static ValorantActorRef Ref(uint playerState) =>
        new(playerState + 1000, "Hunter_PC_C", "Sova", true, playerState + 1000, playerState, null);

    private static ValorantKill Kill(float time, uint killer, uint victim)
    {
        var hit = new ValorantDamageDealt(time, 1, Ref(victim), Ref(killer), 150, 100, EAresRegionalDamage.RegionalDamage_Headshot,
            true, null, null, true);
        return new ValorantKill(time, 1, Ref(victim), Ref(killer), killer, [], hit);
    }

    private static ValorantRoundPhaseChanged Phase(float time, ValorantRoundPhase phase) => new(time, 1, 7, phase);

    private static ExportGroupReceived Subject(uint playerState, string subject)
    {
        var descriptor = new BombPlayerStateDescriptor { Subject = subject };
        descriptor.MarkDecoded(nameof(descriptor.Subject));
        return Export(0, playerState, descriptor);
    }

    private static ExportGroupReceived Points(float time, uint playerState, int points)
    {
        var descriptor = new BombPlayerStateDescriptor { NumUltimatePoints = points };
        descriptor.MarkDecoded(nameof(descriptor.NumUltimatePoints));
        return Export(time, playerState, descriptor);
    }

    private static ExportGroupReceived Export(float time, uint actor, BombPlayerStateDescriptor descriptor) =>
        new(time, 1, actor, actor, 1, true, false, 0, descriptor.Path, descriptor.Kind, descriptor.Categories, 0, 0,
            null, null, null, 0, 0, true, descriptor, 0, []);

    private sealed class CapturingSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
