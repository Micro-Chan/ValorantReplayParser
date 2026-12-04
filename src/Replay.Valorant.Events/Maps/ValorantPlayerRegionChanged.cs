using Replay.Models.Events;

namespace Replay.Valorant.Events.Maps;

/// <summary>
/// A player's character moved into another callout region, as the game itself tracks it
/// (<c>CalloutRegionTrackingComponent.CurrentRegion</c>): the area name the game shows for where a player is.
/// </summary>
/// <param name="TimeSeconds">Replay time of the change.</param>
/// <param name="PacketId">Packet the change arrived in.</param>
/// <param name="Player">The character, resolved to its player.</param>
/// <param name="RegionActor">The game's region actor (e.g. <c>BP_CalloutRegion7</c>), or null outside every region.</param>
/// <param name="Callout">The region's callout name (e.g. <c>A Alley</c>), or null outside every region or when the region has not been identified.</param>
public sealed record ValorantPlayerRegionChanged(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Player,
    string? RegionActor,
    string? Callout)
    : ReplayEvent(TimeSeconds, PacketId);
