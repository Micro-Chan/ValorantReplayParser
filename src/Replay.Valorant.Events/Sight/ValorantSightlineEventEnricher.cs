using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.Vision;
using Replay.Valorant.Maps;
using Replay.Valorant.Maps.Geometry;

namespace Replay.Valorant.Events.Sight;

/// <summary>
/// Emits <see cref="ValorantKillSightlines"/> for each kill when map geometry is available for the replay's map.
/// Tracks positions from <see cref="ValorantPlayerMovement"/>, teams from <see cref="ValorantPlayerTeamAssigned"/>
/// and deaths per round.
/// </summary>
internal sealed class ValorantSightlineEventEnricher(IReplayEventSink inner, ValorantMapGeometryLibrary? maps) : IReplayEventSink
{
    /// <summary>A player whose last move is older than this is not counted (left, or no longer replicated).</summary>
    private const float StaleSeconds = 1f;

    private readonly Dictionary<uint, ValorantPlayerMovement> _moves = [];
    private readonly Dictionary<uint, uint> _teamByPlayerState = [];
    private readonly HashSet<uint> _dead = [];
    private readonly List<Pending> _pending = [];
    private readonly Dictionary<uint, ValorantSmokeDeployed> _smokes = [];
    private readonly Dictionary<(uint Manager, int Number), ValorantVisionWall> _walls = [];
    private ValorantMapGeometry? _geometry;
    private bool _mapResolved;

    public void Emit(ReplayEvent replayEvent)
    {
        inner.Emit(replayEvent);
        if (maps is null)
        {
            return;
        }

        switch (replayEvent)
        {
            case NetGuidExported exported when !_mapResolved && IsLevel(exported.Path):
                _mapResolved = true;
                _geometry = maps.Get(exported.Path);
                break;
            // Only agent bodies: cameras, decoys, Prowlers and Gekko's creatures send movement too.
            case ValorantPlayerMovement { Player.IsPlayerCharacter: true } move:
                _moves[move.Player.ActorNetGuid] = move;
                Advance(move);
                break;
            case ValorantSmokeDeployed smoke:
                _smokes[smoke.Smoke.ActorNetGuid] = smoke;
                break;
            case ValorantSmokeEnded ended:
                _smokes.Remove(ended.Smoke.ActorNetGuid);
                break;
            case ValorantWallSegmentAdded segment:
                Wall(segment.Wall.ActorNetGuid, segment.WallNumber, segment.Info).Add(segment);
                break;
            case ValorantWallToggled toggled:
                Wall(toggled.Wall.ActorNetGuid, toggled.WallNumber, toggled.Info).Add(toggled);
                break;
            case ValorantWallRemoved removed:
                foreach (var ((manager, _), wall) in _walls)
                {
                    if (manager == removed.Wall.ActorNetGuid)
                    {
                        wall.Remove(removed.TimeSeconds);
                    }
                }

                break;
            case ValorantPlayerTeamAssigned team:
                _teamByPlayerState[team.PlayerStateNetGuid] = team.TeamNetGuid;
                break;
            case ValorantRoundPhaseChanged { Phase: ValorantRoundPhase.BuyPhaseStarted }:
                FlushAll();
                _dead.Clear();
                _smokes.Clear();
                _walls.Clear();
                break;
            case ValorantKill kill when _geometry is not null && kill.Killer is { } killer &&
                                        killer.ActorNetGuid != kill.Victim.ActorNetGuid && // not self-kills (spike, falls)
                                        _moves.TryGetValue(killer.ActorNetGuid, out var killerMove) &&
                                        _moves.TryGetValue(kill.Victim.ActorNetGuid, out var victimMove):
                _dead.Add(kill.Victim.ActorNetGuid);
                Start(kill, killerMove, victimMove);
                break;
            case ValorantKill kill:
                _dead.Add(kill.Victim.ActorNetGuid);
                break;
        }

        if (_pending.Count > 0 && _pending[0].Kill.TimeSeconds + ValorantKillSightlines.TradeWindowSeconds < replayEvent.TimeSeconds)
        {
            FlushDue(replayEvent.TimeSeconds);
        }
    }

    /// <summary>Emits kills whose trade window is still open (the replay ended).</summary>
    public void Complete() => FlushAll();

    private void Start(ValorantKill kill, ValorantPlayerMovement killerMove, ValorantPlayerMovement victimMove)
    {
        var victimTeam = TeamOf(kill.Victim);
        var smokes = Obstacles(kill.TimeSeconds);
        var players = new List<PlayerSight>();
        foreach (var move in _moves.Values)
        {
            var guid = move.Player.ActorNetGuid;
            if (guid == killerMove.Player.ActorNetGuid || guid == victimMove.Player.ActorNetGuid || _dead.Contains(guid) ||
                kill.TimeSeconds - move.TimeSeconds > StaleSeconds || IsDeadForm(move.Player))
            {
                continue;
            }

            var lineToKiller = ValorantSightlines.Check(
                _geometry!, move.Position, move.CrouchAmount, killerMove.Position, killerMove.CrouchAmount, smokes);
            var lineToVictim = ValorantSightlines.Check(
                _geometry!, move.Position, move.CrouchAmount, victimMove.Position, victimMove.CrouchAmount, smokes);
            var killerInView = ValorantSightlines.ViewOffset(
                move.Position, move.CrouchAmount, move.ViewYaw, move.ViewPitch, killerMove.Position, killerMove.CrouchAmount);
            var victimInView = ValorantSightlines.ViewOffset(
                move.Position, move.CrouchAmount, move.ViewYaw, move.ViewPitch, victimMove.Position, victimMove.CrouchAmount);
            var seesKiller = lineToKiller.Visible && killerInView.OnScreen;
            var isVictimTeammate = victimTeam is not null && TeamOf(move.Player) == victimTeam;
            players.Add(new PlayerSight(move.Player, move.Position, seesKiller, lineToVictim.Visible && victimInView.OnScreen,
                isVictimTeammate && seesKiller ? 0f : null,
                lineToKiller.Visible ? null : MeshName(lineToKiller.Blocker), isVictimTeammate,
                lineToKiller.Visible, lineToVictim.Visible, killerInView.OffCentre,
                lineToKiller.Obstacle?.Tag as ValorantSmokeDeployed, lineToKiller.Obstacle?.Tag as ValorantWallSegmentAdded));
        }

        _pending.Add(new Pending(kill, killerMove.Position, victimMove.Position, players));
    }

    /// <summary>On each move inside a trade window: does a victim's teammate now see the killer?</summary>
    private void Advance(ValorantPlayerMovement move)
    {
        foreach (var pending in _pending)
        {
            if (move.TimeSeconds - pending.Kill.TimeSeconds > ValorantKillSightlines.TradeWindowSeconds)
            {
                continue;
            }

            var killerGuid = pending.Kill.Killer!.ActorNetGuid;
            foreach (var player in pending.Players)
            {
                if (!player.IsVictimTeammate || player.FirstSawKillerAfter is not null || _dead.Contains(player.Player.ActorNetGuid) ||
                    _dead.Contains(killerGuid))
                {
                    continue;
                }

                // Check when either the teammate or the killer moved, using both latest positions.
                var guid = move.Player.ActorNetGuid;
                if (guid != player.Player.ActorNetGuid && guid != killerGuid)
                {
                    continue;
                }

                // On screen first (cheap), then the raycast.
                if (_moves.TryGetValue(player.Player.ActorNetGuid, out var mine) && _moves.TryGetValue(killerGuid, out var theirs) &&
                    ValorantSightlines.ViewOffset(mine.Position, mine.CrouchAmount, mine.ViewYaw, mine.ViewPitch, theirs.Position, theirs.CrouchAmount).OnScreen &&
                    ValorantSightlines.Check(
                        _geometry!, mine.Position, mine.CrouchAmount, theirs.Position, theirs.CrouchAmount, Obstacles(move.TimeSeconds)).Visible)
                {
                    player.FirstSawKillerAfter = move.TimeSeconds - pending.Kill.TimeSeconds;
                }
            }
        }
    }

    private void FlushDue(float now)
    {
        while (_pending.Count > 0 && _pending[0].Kill.TimeSeconds + ValorantKillSightlines.TradeWindowSeconds < now)
        {
            Emit(_pending[0]);
            _pending.RemoveAt(0);
        }
    }

    private void FlushAll()
    {
        foreach (var pending in _pending)
        {
            Emit(pending);
        }

        _pending.Clear();
    }

    private void Emit(Pending pending) =>
        inner.Emit(new ValorantKillSightlines(
            pending.Kill.TimeSeconds,
            pending.Kill.PacketId,
            pending.Kill,
            pending.KillerPosition,
            pending.VictimPosition,
            pending.Players.Select(p => new ValorantKillSight(
                p.Player, p.Position, p.SeesKiller, p.SeesVictim, p.FirstSawKillerAfter, p.KillerBlocker,
                p.HasLineToKiller, p.HasLineToVictim, p.KillerOffCentre, p.KillerSmoke, p.KillerWall)).ToList()));

    /// <summary>
    /// Smokes up at <paramref name="time"/>, at their size then (growing while they form), and the segments placed by
    /// then of every wall standing then (<see cref="ValorantVisionWall.StandsAt"/>).
    /// </summary>
    private List<ValorantSightObstacle>? Obstacles(float time)
    {
        List<ValorantSightObstacle>? spheres = null;
        foreach (var wall in _walls.Values)
        {
            if (!wall.StandsAt(time))
            {
                continue;
            }

            foreach (var segment in wall.Segments.Where(s => s.TimeSeconds <= time))
            {
                var (start, end) = segment.Ends;
                (spheres ??= []).Add(new ValorantSightWall(start, end, segment.Center.Z - WallBelowPointCm,
                    segment.Center.Z + segment.Info.HeightCm, segment));
            }
        }

        foreach (var smoke in _smokes.Values)
        {
            var radius = smoke.Info.RadiusAt(time - smoke.TimeSeconds);
            if (radius > 0)
            {
                (spheres ??= []).Add(new ValorantSightSphere(smoke.Location, radius, smoke));
            }
        }

        return spheres;
    }

    private ValorantVisionWall Wall(uint manager, int number, ValorantWallInfo info)
    {
        if (!_walls.TryGetValue((manager, number), out var wall))
        {
            _walls[(manager, number)] = wall = new ValorantVisionWall(info);
        }

        return wall;
    }

    /// <summary>How far a wall reaches below its points (they sit about 1 m above the ground).</summary>
    private const double WallBelowPointCm = 150;

    /// <summary>A post-death form (Clove's Not Dead Yet body) is a separate actor; it is not a living player.</summary>
    private static bool IsDeadForm(ValorantActorRef player) =>
        player.ClassName?.Contains("PostDeath", StringComparison.Ordinal) == true;

    private uint? TeamOf(ValorantActorRef player) =>
        player.PlayerStateNetGuid is { } state && _teamByPlayerState.TryGetValue(state, out var team) ? team : null;

    private static string? MeshName(ValorantMapHit? hit)
    {
        if (hit is null)
        {
            return null;
        }

        var path = hit.Component.MeshPath;
        var dot = path.LastIndexOf('.');
        return dot >= 0 ? path[(dot + 1)..] : path;
    }

    /// <summary>The persistent level, e.g. <c>/Game/Maps/Duality/Duality</c>.</summary>
    private static bool IsLevel(string? path) =>
        path is not null && path.StartsWith("/Game/Maps/", StringComparison.Ordinal) && path.Count(c => c == '/') == 4 &&
        ValorantCallouts.MapCodename(path) is { } codename && path.EndsWith("/" + codename, StringComparison.OrdinalIgnoreCase);

    private sealed record Pending(ValorantKill Kill, FVector KillerPosition, FVector VictimPosition, List<PlayerSight> Players);

    private sealed class PlayerSight(
        ValorantActorRef player, FVector position, bool seesKiller, bool seesVictim, float? firstSawKillerAfter,
        string? killerBlocker, bool isVictimTeammate, bool hasLineToKiller, bool hasLineToVictim, double killerOffCentre,
        ValorantSmokeDeployed? killerSmoke, ValorantWallSegmentAdded? killerWall)
    {
        public ValorantActorRef Player { get; } = player;
        public FVector Position { get; } = position;
        public bool SeesKiller { get; } = seesKiller;
        public bool SeesVictim { get; } = seesVictim;
        public float? FirstSawKillerAfter { get; set; } = firstSawKillerAfter;
        public string? KillerBlocker { get; } = killerBlocker;
        public bool IsVictimTeammate { get; } = isVictimTeammate;
        public bool HasLineToKiller { get; } = hasLineToKiller;
        public bool HasLineToVictim { get; } = hasLineToVictim;
        public double KillerOffCentre { get; } = killerOffCentre;
        public ValorantSmokeDeployed? KillerSmoke { get; } = killerSmoke;
        public ValorantWallSegmentAdded? KillerWall { get; } = killerWall;
    }
}
