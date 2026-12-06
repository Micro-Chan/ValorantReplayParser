using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Economy;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Inventory;

namespace Replay.Valorant.Events.Economy;

/// <summary>
/// Emits <see cref="ValorantPlayerLoadout"/> for every player at each barrier drop. Tracks credits per player state,
/// and per gun or armor actor its shop item, buyer, purchase round and direct owner (a character while carried, a
/// pickup actor while on the ground).
/// </summary>
internal sealed class ValorantEconomyEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache) : IReplayEventSink
{
    private readonly ValorantActorDirectory _actors = new(netGuidCache);
    private readonly Dictionary<uint, Money> _money = [];
    private readonly Dictionary<uint, Item> _items = [];
    private int _round;

    public void Emit(ReplayEvent replayEvent)
    {
        _actors.Observe(replayEvent);
        switch (replayEvent)
        {
            case ValorantRoundPhaseChanged { Phase: ValorantRoundPhase.BuyPhaseStarted }:
                _round++;
                break;
            case ValorantRoundPhaseChanged { Phase: ValorantRoundPhase.RoundLive } live:
                inner.Emit(replayEvent);
                EmitLoadouts(live);
                return;
            case ExportGroupReceived { Payload: MoneyManagementComponentDescriptor money } export:
                var current = _money.GetValueOrDefault(export.ActorNetGuid);
                _money[export.ActorNetGuid] = new Money(money.Money ?? current.Credits, money.StartOfRoundMoney ?? current.AtRoundStart);
                break;
            case ExportGroupReceived { Payload: PurchasedItemComponentDescriptor purchase } export:
                var item = Track(export.ActorNetGuid);
                if (item is not null && purchase.PurchasingPlayerState is { NetGuid: > 0 } buyer)
                {
                    item.Buyer = buyer.NetGuid;
                    item.Round = _round;
                }

                break;
            case ValorantActorOwnerObserved { References.Owner: { } owner } observed:
                if (Track(observed.ActorNetGuid) is { } owned)
                {
                    owned.Owner = owner;
                }

                break;
            case ActorClosed { Reason: ChannelCloseReason.Destroyed } closed:
                // Sold, or gone with the round. A dormant channel keeps its item.
                _items.Remove(closed.ActorNetGuid);
                break;
        }

        inner.Emit(replayEvent);
    }

    /// <summary>The shop item behind a gun or armor actor, created on first sight; null for other actors.</summary>
    private Item? Track(uint actor)
    {
        if (_items.TryGetValue(actor, out var known))
        {
            return known;
        }

        if (ValorantShop.Find(_actors.GetClassName(actor)) is not { } shopItem)
        {
            return null;
        }

        var item = new Item(shopItem);
        _items[actor] = item;
        return item;
    }

    private void EmitLoadouts(ValorantRoundPhaseChanged live)
    {
        var carried = new Dictionary<uint, List<Item>>();
        foreach (var item in _items.Values)
        {
            if (item.Owner is not { } owner)
            {
                continue;
            }

            var holder = _actors.Describe(owner);
            if (holder.IsPlayerCharacter && holder.PlayerStateNetGuid is { } state)
            {
                (carried.TryGetValue(state, out var list) ? list : carried[state] = []).Add(item);
            }
        }

        foreach (var (state, money) in _money.OrderBy(pair => pair.Key))
        {
            var items = carried.GetValueOrDefault(state) ?? [];
            ValorantLoadoutItem? In(ValorantShopSlot slot) =>
                items.Where(item => item.ShopItem.Slot == slot).MaxBy(item => item.ShopItem.Cost) is { } held
                    ? new ValorantLoadoutItem(held.ShopItem,
                        held.Buyer is { } buyer ? _actors.DescribePlayerState(buyer) : null,
                        held.Round == _round)
                    : null;

            inner.Emit(new ValorantPlayerLoadout(live.TimeSeconds, live.PacketId, _actors.DescribePlayerState(state),
                money.AtRoundStart, money.Credits,
                In(ValorantShopSlot.Primary), In(ValorantShopSlot.Sidearm), In(ValorantShopSlot.Armor)));
        }
    }

    private readonly record struct Money(int? Credits, int? AtRoundStart);

    private sealed class Item(ValorantShopItem shopItem)
    {
        public ValorantShopItem ShopItem { get; } = shopItem;
        public uint? Buyer { get; set; }
        public int Round { get; set; } = -1;
        public uint? Owner { get; set; }
    }
}
