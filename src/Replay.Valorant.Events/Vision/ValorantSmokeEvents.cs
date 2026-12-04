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
/// One segment of a sight-blocking wall was placed (Phoenix's Blaze and Harbor's High Tide are built point by point while the
/// caster steers them, ~12–25 points a second; Viper's Toxic Screen is placed in one go at the cast). A segment is a
/// vertical strip <see cref="ValorantWallInfo.SegmentLengthCm"/> long, centred on <paramref name="Center"/> along
/// <paramref name="YawDegrees"/>, from just below the point to <see cref="ValorantWallInfo.HeightCm"/> above it. When it
/// stands: <see cref="ValorantVisionWall"/>.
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

/// <summary>Viper switched a Toxic Screen on or off (<c>WallActivated</c> on its manager).</summary>
/// <param name="TimeSeconds">Replay time of the switch.</param>
/// <param name="PacketId">Packet of the update.</param>
/// <param name="Wall">The wall manager actor, resolved to the player who cast it.</param>
/// <param name="Info">Wall kind and its up/down delays.</param>
/// <param name="WallNumber">The manager's wall (see <see cref="ValorantWallSegmentAdded.WallNumber"/>).</param>
/// <param name="Up">True when switched on.</param>
public sealed record ValorantWallToggled(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Wall,
    ValorantWallInfo Info,
    int WallNumber,
    bool Up)
    : ReplayEvent(TimeSeconds, PacketId);

/// <summary>A wall manager closed (its walls are gone).</summary>
/// <param name="TimeSeconds">Replay time the manager closed.</param>
/// <param name="PacketId">Packet of the close.</param>
/// <param name="Wall">The wall manager actor, resolved to the player who cast it.</param>
/// <param name="Info">Wall kind.</param>
public sealed record ValorantWallRemoved(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Wall,
    ValorantWallInfo Info)
    : ReplayEvent(TimeSeconds, PacketId);
