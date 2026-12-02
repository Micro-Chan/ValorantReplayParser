using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Tests.Rounds;

public sealed class ValorantTeamEventEnricherTests
{
    private const uint Defenders = 326;
    private const uint Attackers = 54;

    [Test]
    public void PartialTeamUpdates_AreMerged()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Team(0, Defenders, initial: AresTeamRole.Defender, role: AresTeamRole.Defender));
        enricher.Emit(Team(90, Defenders, wins: 1));

        var last = sink.Events.OfType<ValorantTeamUpdated>().Last().Team;
        Assert.That(last, Is.EqualTo(new ValorantTeam(Defenders, AresTeamRole.Defender, AresTeamRole.Defender, 1, 0, 0)));
    }

    [Test]
    public void Player_IsAssignedOnceTeamAndSubjectAreKnown()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Player(0, 50, team: Attackers, subject: null));
        enricher.Emit(Player(1, 50, team: null, subject: "sova-puuid"));
        enricher.Emit(Player(2, 50, team: Attackers, subject: "sova-puuid"));

        var assigned = sink.Events.OfType<ValorantPlayerTeamAssigned>().ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(assigned.Select(a => a.Subject), Is.EqualTo(new[] { null, "sova-puuid" }));
            Assert.That(assigned.All(a => a.TeamNetGuid == Attackers), Is.True);
        });
    }

    [Test]
    public void RoundResult_NamesTheTeamPlayingTheWinningSide_Once()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Team(0, Defenders, initial: AresTeamRole.Defender, role: AresTeamRole.Defender));
        enricher.Emit(Team(0, Attackers, initial: AresTeamRole.Attacker, role: AresTeamRole.Attacker));
        enricher.Emit(Results(89.8f, new AresRoundResult(0, "Blue", AresTeamRole.Defender, AresRoundOutcome.Elimination)));
        enricher.Emit(Results(90.5f, new AresRoundResult(0, "Blue", AresTeamRole.Defender, AresRoundOutcome.Elimination)));

        var decided = sink.Events.OfType<ValorantRoundDecided>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(decided.RoundNumber, Is.EqualTo(1));
            Assert.That(decided.TimeSeconds, Is.EqualTo(89.8f));
            Assert.That(decided.WinningTeamNetGuid, Is.EqualTo(Defenders));
            Assert.That(decided.WinningTeamName, Is.EqualTo("Blue"));
            Assert.That(decided.Outcome, Is.EqualTo(AresRoundOutcome.Elimination));
        });
    }

    [Test]
    public void UndecidedRoundEntry_IsIgnored()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Results(5, new AresRoundResult(0, null, AresTeamRole.None, null)));

        Assert.That(sink.Events.OfType<ValorantRoundDecided>(), Is.Empty);
    }

    [Test]
    public void ScoreboardComponents_MergeIntoOneLinePerPlayer()
    {
        var (enricher, sink) = Create();
        enricher.Emit(Player(0, 50, team: Attackers, subject: "sova-puuid"));
        var kills = new BasicCombatStatsDescriptor { AggregateKills = 1 };
        kills.MarkDecoded(nameof(kills.AggregateKills));
        enricher.Emit(Export(54, 50, kills));
        var score = new PlayerScoreDescriptor { Score = 250 };
        score.MarkDecoded(nameof(score.Score));
        enricher.Emit(Export(54, 50, score));
        var deaths = new BasicCombatStatsDescriptor { AggregateDeaths = 1 };
        deaths.MarkDecoded(nameof(deaths.AggregateDeaths));
        enricher.Emit(Export(60, 50, deaths));

        var last = sink.Events.OfType<ValorantScoreboardUpdated>().Last();
        Assert.Multiple(() =>
        {
            Assert.That(sink.Events.OfType<ValorantScoreboardUpdated>().Count(), Is.EqualTo(3));
            Assert.That((last.Kills, last.Deaths, last.Assists, last.Score), Is.EqualTo((1, 1, 0, 250)));
            Assert.That(last.Subject, Is.EqualTo("sova-puuid"));
        });
    }

    private static (ValorantTeamEventEnricher Enricher, CapturingSink Sink) Create()
    {
        var sink = new CapturingSink();
        return (new ValorantTeamEventEnricher(sink), sink);
    }

    private static ExportGroupReceived Team(float time, uint team, AresTeamRole? initial = null, AresTeamRole? role = null,
        int? wins = null)
    {
        var descriptor = new BaseTeamStateDescriptor();
        if (initial is { } i) { descriptor.InitialRole = i; descriptor.MarkDecoded(nameof(descriptor.InitialRole)); }
        if (role is { } r) { descriptor.TeamRole = r; descriptor.MarkDecoded(nameof(descriptor.TeamRole)); }
        if (wins is { } w) { descriptor.Wins = w; descriptor.MarkDecoded(nameof(descriptor.Wins)); }
        return Export(time, team, descriptor);
    }

    private static ExportGroupReceived Player(float time, uint playerState, uint? team, string? subject)
    {
        var descriptor = new BombPlayerStateDescriptor();
        if (team is { } t)
        {
            descriptor.AssignedTeamState = new NetObjectReference(t, null);
            descriptor.MarkDecoded(nameof(descriptor.AssignedTeamState));
        }

        if (subject is not null)
        {
            descriptor.Subject = subject;
            descriptor.MarkDecoded(nameof(descriptor.Subject));
        }

        return Export(time, playerState, descriptor);
    }

    private static ExportGroupReceived Results(float time, params AresRoundResult[] results)
    {
        var descriptor = new BombGameStateDescriptor { RoundResults = new AresRoundResultsUpdate(results.Length, results) };
        descriptor.MarkDecoded(nameof(descriptor.RoundResults));
        return Export(time, 7, descriptor);
    }

    private static ExportGroupReceived Export(float time, uint actor, ExportGroupDescriptor descriptor) =>
        new(time, 1, actor, actor, 1, true, false, 0, descriptor.Path, descriptor.Kind, descriptor.Categories, 0, 0,
            null, null, null, 0, 0, true, descriptor, 0, []);

    private sealed class CapturingSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
