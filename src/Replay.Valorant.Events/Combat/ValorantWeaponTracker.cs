using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Abilities;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Combat;

public enum ValorantWeaponAction
{
    Selected, Equipping, Ready, Stowed, ReloadStarted, AmmoChanged, ReloadCompleted,
    ReloadInterrupted, ReloadInterruptedAfterTransfer, ReloadEnded,
}

/// <summary>Replicated equipment transition. Selection is a request, readiness comes from the item state machine.
/// Ammo remains unknown until observed. BeganAtSeconds is the observed start of the equip or reload.</summary>
public sealed record ValorantWeaponChanged(float TimeSeconds, int PacketId, ValorantActorRef Player,
    uint Item, string Weapon, ValorantWeaponAction Action, int? Magazine, int? Reserve, float? BeganAtSeconds = null)
    : ReplayEvent(TimeSeconds, PacketId);

internal sealed class ValorantWeaponTracker(IReplayEventSink sink, ValorantActorDirectory actors)
{
    private sealed class Item(string name)
    {
        public string Name { get; } = name;
        public int? Magazine;
        public int? Reserve;
        public float? Equip;
        public float? Reload;
        public bool Transferred;
        public bool Active;
        public uint? Holder;
    }

    private readonly Dictionary<uint, Item> _items = [];
    private readonly Dictionary<uint, uint> _selected = [];

    public void Observe(ReplayEvent e)
    {
        switch (e)
        {
            case ActorSpawned spawn:
                if (ValorantEquippableResolver.TryResolve(spawn.ActorNetGuid,
                        [spawn.ReplicationClassPath, spawn.ArchetypePath, spawn.ActorPath], out var weapon) &&
                    weapon.Name is { } name)
                    _items.TryAdd(spawn.ActorNetGuid, new Item(name));
                break;
            case ActorClosed { Reason: ChannelCloseReason.Destroyed } close:
                _items.Remove(close.ActorNetGuid);
                _selected.Remove(close.ActorNetGuid);
                break;
            case ExportGroupReceived { Payload: AresInventoryDescriptor inventory } x:
                Select(x, inventory);
                break;
            case ExportGroupReceived x when x.Payload is AmmoComponentDescriptor or EquippableStateMachineComponentDescriptor:
                if (_items.TryGetValue(x.ActorNetGuid, out var item)) Update(x, item);
                break;
        }
    }

    private void Select(ExportGroupReceived x, AresInventoryDescriptor inventory)
    {
        var character = inventory.Character.NetGuid is > 0 and var id ? id : x.ActorNetGuid;
        var next = inventory.HasDecoded(nameof(inventory.NewCurrentEquippable)) ? inventory.NewCurrentEquippable.NetGuid : 0;
        if (next == 0 && inventory.HasDecoded(nameof(inventory.CurrentEquippable))) next = inventory.CurrentEquippable.NetGuid;
        if (next == 0 || _selected.GetValueOrDefault(character) == next) return;
        var player = actors.Describe(character);
        if (!player.IsPlayerCharacter) return;
        _selected[character] = next;
        _items.TryGetValue(next, out var item);
        var name = item?.Name ?? ValorantAbilities.Find(actors.GetClassName(next))?.Label;
        if (item is not null) item.Holder = character;
        sink.Emit(new ValorantWeaponChanged(x.TimeSeconds, x.PacketId, player, next, name ?? "unknown",
            ValorantWeaponAction.Selected, item?.Magazine, item?.Reserve));
    }

    private void Update(ExportGroupReceived x, Item item)
    {
        var t = x.TimeSeconds;
        void Emit(ValorantWeaponAction action, float? start = null)
        {
            var character = actors.Describe(x.ActorNetGuid).PlayerCharacterNetGuid ?? item.Holder;
            if (character is not { } id) return;
            sink.Emit(new ValorantWeaponChanged(t, x.PacketId, actors.Describe(id), x.ActorNetGuid, item.Name,
                action, item.Magazine, item.Reserve, start));
        }

        if (x.Payload is AmmoComponentDescriptor ammo)
        {
            if (!ammo.HasDecoded(nameof(ammo.AuthResourceAmount))) return;
            var value = ammo.AuthResourceAmount;
            if (x.ObjectPath == "MagazineAmmo")
            {
                if (item.Magazine == value) return;
                if (item.Reload.HasValue && value > item.Magazine) item.Transferred = true;
                item.Magazine = value;
            }
            else if (x.ObjectPath == "ReserveAmmo")
            {
                if (item.Reserve == value) return;
                item.Reserve = value;
            }
            else return;
            Emit(ValorantWeaponAction.AmmoChanged);
            return;
        }

        if (x.ObjectPath != "EquippableStateMachine" || x.Payload is not EquippableStateMachineComponentDescriptor machine ||
            !machine.HasDecoded(nameof(machine.CurrentState)) || machine.CurrentState.Path is not { } state) return;
        if (item.Reload is float reload && state != "ReloadState")
        {
            var outcome = state switch
            {
                "IdleState" or "FiringState" when item.Transferred => ValorantWeaponAction.ReloadCompleted,
                "InactiveState" when item.Transferred => ValorantWeaponAction.ReloadInterruptedAfterTransfer,
                "InactiveState" => ValorantWeaponAction.ReloadInterrupted,
                _ => ValorantWeaponAction.ReloadEnded,
            };
            Emit(outcome, reload);
            item.Reload = null;
        }

        switch (state)
        {
            case "ReloadState" when !item.Reload.HasValue:
                item.Reload = t;
                item.Transferred = false;
                Emit(ValorantWeaponAction.ReloadStarted);
                break;
            case "EquipState" or "ReadyingState" when item.Equip is null:
                item.Active = true;
                item.Equip = t;
                Emit(ValorantWeaponAction.Equipping);
                break;
            case "IdleState" or "FirstAttackIdle" or "FiringState" when item.Equip is not null:
                Emit(ValorantWeaponAction.Ready, item.Equip);
                item.Equip = null;
                break;
            case "InactiveState" when item.Active:
                item.Active = false;
                item.Equip = null;
                Emit(ValorantWeaponAction.Stowed);
                break;
        }
    }
}
