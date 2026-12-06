using Replay.Models.Events;
using Replay.Valorant.Economy;

namespace Replay.Valorant.Events.Economy;

/// <summary>A gun or armor a player carries.</summary>
/// <param name="Item">The shop item (name, slot, cost).</param>
/// <param name="BoughtBy">Who paid for it; differs from the holder when a teammate dropped it.</param>
/// <param name="BoughtThisRound">False when it was kept from an earlier round (survived, or picked up).</param>
public sealed record ValorantLoadoutItem(ValorantShopItem Item, ValorantActorRef? BoughtBy, bool BoughtThisRound);

/// <summary>
/// One player's credits and gear when the barriers drop (the buy phase ends): what the round is played with.
/// Credits come from the player state's <c>MoneyManagementComponent</c>, items from the
/// <c>PurchasedItemComponent</c> of each gun and armor actor and the actor's current owner.
/// </summary>
/// <param name="TimeSeconds">Replay time of the barrier drop.</param>
/// <param name="PacketId">Packet of the barrier drop.</param>
/// <param name="Player">The player.</param>
/// <param name="CreditsAtRoundStart">Credits when the buy phase opened (<c>StartOfRoundMoney</c>).</param>
/// <param name="CreditsLeft">Credits left at the barrier drop.</param>
/// <param name="Primary">The primary weapon held, if any.</param>
/// <param name="Sidearm">The sidearm held, if any.</param>
/// <param name="Armor">The armor worn, if any.</param>
public sealed record ValorantPlayerLoadout(
    float TimeSeconds,
    int PacketId,
    ValorantActorRef Player,
    int? CreditsAtRoundStart,
    int? CreditsLeft,
    ValorantLoadoutItem? Primary,
    ValorantLoadoutItem? Sidearm,
    ValorantLoadoutItem? Armor)
    : ReplayEvent(TimeSeconds, PacketId)
{
    /// <summary>Shop value of everything carried (kept and dropped items included), as buy-type counts use.</summary>
    public int LoadoutValue => (Primary?.Item.Cost ?? 0) + (Sidearm?.Item.Cost ?? 0) + (Armor?.Item.Cost ?? 0);

    /// <summary>Credits spent this buy phase (guns, armor, abilities, drops for teammates), net of sales.</summary>
    public int? Spent => CreditsAtRoundStart - CreditsLeft;
}
