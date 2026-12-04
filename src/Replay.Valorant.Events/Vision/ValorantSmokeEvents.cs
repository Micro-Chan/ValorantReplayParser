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
