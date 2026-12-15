using Replay.Models.Events;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.Maps.Geometry;
using Replay.Valorant.Vision;

namespace Replay.Valorant.Events.Sight;

/// <summary>Advance in replay order before querying the current set of vision blockers.</summary>
public sealed class ValorantVisionObstacles
{
    private readonly Dictionary<uint, ValorantSmokeDeployed> _smokes = [];
    private readonly Dictionary<(uint Manager, int Number), ValorantVisionWall> _walls = [];

    public void Observe(ReplayEvent e)
    {
        switch (e)
        {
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
            case ValorantRoundPhaseChanged { Phase: ValorantRoundPhase.BuyPhaseStarted }:
                _smokes.Clear();
                _walls.Clear();
                break;
        }
    }

    /// <summary>
    /// Smokes up at <paramref name="time"/>, at their size then (growing while they form), and the segments placed by
    /// then of every wall standing then (<see cref="ValorantVisionWall.StandsAt"/>).
    /// </summary>
    public List<ValorantSightObstacle>? At(float time)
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
}
