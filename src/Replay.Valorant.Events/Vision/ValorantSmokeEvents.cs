using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Vision;

namespace Replay.Valorant.Events.Vision;

/// <summary>A smoke appeared (its actor spawned at its final position; it starts blocking sight after the delay).</summary>
/// <param name="TimeSeconds">Replay time the smoke actor spawned.</param>
/// <param name="PacketId">Packet of the spawn.</param>
/// <param name="Smoke">The smoke actor, resolved to the player who cast it.</param>
/// <param name="Info">Kind, radius and timings.</param>
/// <param name="Location">Centre of the smoke.</param>
public sealed record ValorantSmokeDeployed(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Smoke,
    ValorantSmokeInfo Info,
    FVector Location)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>A smoke ended (its actor closed).</summary>
/// <param name="TimeSeconds">Replay time the smoke actor closed.</param>
/// <param name="PacketId">Packet of the close.</param>
/// <param name="Smoke">The smoke actor, resolved to the player who cast it.</param>
/// <param name="Info">Kind, radius and timings.</param>
/// <param name="Location">Centre of the smoke.</param>
/// <param name="DeployedAtSeconds">Replay time the smoke actor spawned.</param>
public sealed record ValorantSmokeEnded(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Smoke,
    ValorantSmokeInfo Info,
    FVector Location,
    float DeployedAtSeconds)
    : ReplayEvent(TimeSeconds, PacketId)
{
    /// <summary>How long the smoke actor existed, in seconds.</summary>
    public float DurationSeconds => TimeSeconds - DeployedAtSeconds;
}

/// <summary>
/// One segment of a sight-blocking wall was placed (walls such as Phoenix's Blaze are built point by point while the
/// caster steers them, ~25 points a second). A segment is a vertical strip <see cref="ValorantWallInfo.SegmentLengthCm"/>
/// long, centred on <paramref name="Center"/> along <paramref name="YawDegrees"/>, from just below the point to
/// <see cref="ValorantWallInfo.HeightCm"/> above it. The wall stands until
/// <see cref="ValorantWallInfo.DurationSeconds"/> after its last segment.
/// </summary>
/// <param name="TimeSeconds">Replay time the segment was placed.</param>
/// <param name="PacketId">Packet of the placement.</param>
/// <param name="Wall">The wall manager actor, resolved to the player who cast it.</param>
/// <param name="Info">Wall kind, duration and size.</param>
/// <param name="WallNumber">Counts the walls of one manager (one per cast), from 1.</param>
/// <param name="Center">Centre of the segment (the point placed).</param>
/// <param name="YawDegrees">Direction the wall runs at this segment (world yaw, 0 = +X).</param>
public sealed record ValorantWallSegmentAdded(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Wall,
    ValorantWallInfo Info,
    int WallNumber,
    FVector Center,
    double YawDegrees)
    : ReplayEvent(TimeSeconds, PacketId)
{
    /// <summary>The two ends of the segment at the point's height.</summary>
    public (FVector Start, FVector End) Ends
    {
        get
        {
            var half = Info.SegmentLengthCm / 2;
            double a = YawDegrees * Math.PI / 180, dx = Math.Cos(a) * half, dy = Math.Sin(a) * half;
            return (new FVector(Center.X - dx, Center.Y - dy, Center.Z), new FVector(Center.X + dx, Center.Y + dy, Center.Z));
        }
    }
}
