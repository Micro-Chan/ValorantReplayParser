using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Abilities;
using Replay.Valorant.Descriptors.Agents.Wushu;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Abilities;

/// <summary>One instance per replay. Resources belong to persistent equipment, not to individual cast actors.</summary>
internal sealed class ValorantAbilityTracker(IReplayEventSink sink, ValorantActorDirectory actors)
{
    private sealed class Resource(ValorantAbility ability)
    {
        public ValorantAbility Ability { get; } = ability;
        public int? Count;
        public bool Inferred;
        public bool? Active;
        public double? Duration;
        public double? Timestamp;
        public float? Started;
        public int Temporary;
        public int? Progress;
        public double? Fuel;
    }

    private readonly Dictionary<uint, Resource> _resources = [];
    private readonly Dictionary<uint, (float Time, int Packet)> _spawns = [];
    private ValorantRoundPhase? _phase;
    private bool _roundCaptured;
    private readonly Dictionary<uint, double> _characterFuel = [];

    public void Observe(ReplayEvent e)
    {
        switch (e)
        {
            case ActorSpawned spawn when ValorantAbilities.FindObject(actors.GetClassName(spawn.ActorNetGuid))
                is { Role: ValorantAbilityObjectRole.Equippable }:
                _spawns.TryAdd(spawn.ActorNetGuid, (spawn.TimeSeconds, spawn.PacketId));
                break;
            case ActorClosed { Reason: ChannelCloseReason.Destroyed } closed:
                _resources.Remove(closed.ActorNetGuid);
                _characterFuel.Remove(closed.ActorNetGuid);
                _spawns.Remove(closed.ActorNetGuid);
                break;
            case ValorantRoundPhaseChanged phase when _phase != phase.Phase:
                _phase = phase.Phase;
                if (_phase == ValorantRoundPhase.RoundLive)
                {
                    _roundCaptured = false;
                    Snapshot(e, ValorantAbilityMoment.BarrierDrop);
                }
                else if (_phase == ValorantRoundPhase.RoundEnded && !_roundCaptured)
                {
                    Snapshot(e, ValorantAbilityMoment.RoundEnd);
                    _roundCaptured = true;
                }
                break;
            // At overtime resets the old equipment can disappear before MulticastEndRound.
            case ValorantRoundDecided when !_roundCaptured:
                Snapshot(e, ValorantAbilityMoment.RoundEnd);
                _roundCaptured = true;
                break;
            case ValorantKill kill:
                Snapshot(e, ValorantAbilityMoment.Death, kill.Victim);
                break;
            case RpcReceived { WasDecoded: true, Payload: DaggerParameters knives } rpc
                when ValorantAbilities.Find(actors.GetClassName(rpc.ActorNetGuid)) is { Name: "Blade Storm" } blade:
                // The zero-parameter body (9 bits) resets the daggers. A filtered field is not a reset.
                if (knives.HasDecoded(nameof(knives.DaggersRemaining)) || rpc.PayloadBits == 9)
                {
                    var resource = Track(rpc.ActorNetGuid, blade);
                    if (resource.Count != knives.DaggersRemaining)
                    {
                        var previous = resource.Count;
                        resource.Count = knives.DaggersRemaining;
                        sink.Emit(new ValorantAbilityChargesChanged(rpc.TimeSeconds, rpc.PacketId,
                            actors.Describe(rpc.ActorNetGuid), blade, previous, knives.DaggersRemaining));
                    }
                }
                break;
            case ExportGroupReceived { Payload: AbilityFuelComponentDescriptor fuel } x
                when fuel.HasDecoded(nameof(fuel.CurrentFuel)):
                if (actors.GetClassName(x.ActorNetGuid) == "Sprinter_PC")
                    _characterFuel[x.ActorNetGuid] = fuel.CurrentFuel;
                else if (ValorantAbilities.Find(actors.GetClassName(x.ActorNetGuid)) is { Name: "Regrowth" } heal)
                    Track(x.ActorNetGuid, heal).Fuel = fuel.CurrentFuel;
                break;
            case ExportGroupReceived x when x.Payload is EquipmentChargeComponentDescriptor or AbilityGunAmmoResourceDescriptor
                or SignatureAbilityResourceComponentDescriptor or AbilityCooldownComponentDescriptor
                or EquippableStateMachineComponentDescriptor:
                if (ValorantAbilities.FindObject(actors.GetClassName(x.ActorNetGuid))
                    is { Role: ValorantAbilityObjectRole.Equippable } item)
                    ObserveEquipment(x, item.Ability);
                break;
        }
    }

    private Resource Track(uint id, ValorantAbility ability) =>
        _resources.TryGetValue(id, out var existing) ? existing : _resources[id] = new Resource(ability);

    private void ObserveEquipment(ExportGroupReceived x, ValorantAbility ability)
    {
        var id = x.ActorNetGuid;
        if (x.Payload is EquippableStateMachineComponentDescriptor machine)
        {
            if (machine.HasDecoded(nameof(machine.CurrentState)) &&
                Action(ability.Name, machine.CurrentState.Path) is { } action)
                Use(x, ability, action);
            return;
        }

        var resource = Track(id, ability);
        switch (x.Payload)
        {
            case AbilityGunAmmoResourceDescriptor ammo when ability.Name == "Headhunter":
                Charges(x, resource, ammo, ammo.TotalChargesAllowedToPurchaseThisRound, 0, ammo.ChargesBoughtThisRound);
                break;
            case EquipmentChargeComponentDescriptor equipment:
                Charges(x, resource, equipment, equipment.TotalChargesAllowedToPurchaseThisRound,
                    equipment.CurrentTemporaryCharges, equipment.ChargesBoughtThisRound);
                break;
            case SignatureAbilityResourceComponentDescriptor signature:
                if (signature.HasDecoded(nameof(signature.AuthSignatureChargeAmount)) &&
                    resource.Progress != signature.AuthSignatureChargeAmount)
                {
                    resource.Progress = signature.AuthSignatureChargeAmount;
                    sink.Emit(new ValorantSignatureProgressChanged(x.TimeSeconds, x.PacketId, actors.Describe(id),
                        ability, signature.AuthSignatureChargeAmount));
                }
                Charges(x, resource, signature, signature.TotalChargesAllowedToPurchaseThisRound,
                    signature.CurrentTemporaryCharges, signature.ChargesBoughtThisRound);
                break;
            case AbilityCooldownComponentDescriptor cooldown:
                Cooldown(x, resource, cooldown);
                break;
        }
    }

    private void Charges<T>(ExportGroupReceived x, Resource resource, ResourceComponentDescriptor<T> c,
        int limit, int temporary, int bought) where T : ResourceComponentDescriptor<T>
    {
        var granted = false;
        if (c.HasDecoded(nameof(EquipmentChargeComponentDescriptor.CurrentTemporaryCharges)))
        {
            granted = temporary > resource.Temporary;
            resource.Temporary = temporary;
        }

        // The positive purchase allowance alone on a new item is the observed empty-shop baseline.
        // Later deltas with that exact field also occur on carried items and must never clear them.
        var inferred = !c.HasDecoded(nameof(c.AuthResourceAmount));
        if (inferred)
        {
            // 57 bits is the entire single-int block. A field filter can hide a second value in a longer block.
            var emptyShop = x.PayloadBits == 57 && c.DecodedProperties.Count == 1 && limit > 0 &&
                c.HasDecoded(nameof(EquipmentChargeComponentDescriptor.TotalChargesAllowedToPurchaseThisRound));
            if (resource.Count is not null || _phase != ValorantRoundPhase.BuyPhaseStarted ||
                !_spawns.TryGetValue(x.ActorNetGuid, out var spawn) || spawn != (x.TimeSeconds, x.PacketId) ||
                !emptyShop) return;
        }

        var count = inferred ? 0 : c.AuthResourceAmount;
        var previous = resource.Count;
        if (previous == count && resource.Inferred == inferred) return;
        resource.Count = count;
        resource.Inferred = inferred;
        sink.Emit(new ValorantAbilityChargesChanged(x.TimeSeconds, x.PacketId, actors.Describe(x.ActorNetGuid),
            resource.Ability, previous, count)
        {
            InferredInitialZero = inferred,
            TemporaryChargeGranted = granted,
            ChargesBoughtThisRound = c.HasDecoded(nameof(EquipmentChargeComponentDescriptor.ChargesBoughtThisRound))
                ? bought : null,
        });

        // Sage's ally heal may jump straight from targeting to unequip. Both heals spend one orb.
        if (resource.Ability.Name == "Healing Orb" && previous == 1 && count == 0 &&
            _phase == ValorantRoundPhase.RoundLive && !c.HasDecoded(nameof(EquipmentChargeComponentDescriptor.ChargesBoughtThisRound)))
            Use(x, resource.Ability, "orb spent");
    }

    private void Cooldown(ExportGroupReceived x, Resource r, AbilityCooldownComponentDescriptor c)
    {
        var oldDuration = r.Duration;
        if (c.HasDecoded(nameof(c.CooldownSeconds))) r.Duration = c.CooldownSeconds;
        var changedStart = c.HasDecoded(nameof(c.StartTimeStamp)) && r.Timestamp != c.StartTimeStamp;
        if (changedStart) r.Timestamp = c.StartTimeStamp;
        var active = c.HasDecoded(nameof(c.CooldownActive)) ? c.CooldownActive : r.Active;
        if (active is null) return;
        var restart = r.Active == true && active.Value && changedStart;
        if (active == r.Active && !restart && (!active.Value || oldDuration == r.Duration)) return;
        if (active.Value && (r.Active != true || restart)) r.Started = x.TimeSeconds;
        if (!active.Value) r.Started = null;
        r.Active = active;
        sink.Emit(new ValorantAbilityCooldownChanged(x.TimeSeconds, x.PacketId, actors.Describe(x.ActorNetGuid),
            r.Ability, active.Value, r.Duration, restart));
    }

    private void Snapshot(ReplayEvent e, ValorantAbilityMoment moment, ValorantActorRef? victim = null)
    {
        var balances = new Dictionary<uint, Dictionary<ValorantAbility, ValorantAbilityBalance>>();
        foreach (var (id, r) in _resources)
        {
            if (r.Count is null && r.Active is null && r.Fuel is null && r.Progress is null) continue;
            if (actors.Describe(id).PlayerStateNetGuid is not { } state ||
                victim is not null && victim.PlayerStateNetGuid != state) continue;
            var player = victim ?? actors.DescribePlayerState(state);
            if (player.Agent is { } agent && agent != r.Ability.Agent) continue;
            if (!balances.TryGetValue(state, out var kit)) balances[state] = kit = [];
            var fuel = r.Fuel;
            if (r.Ability.Name == "High Gear" && player.PlayerCharacterNetGuid is { } character &&
                _characterFuel.TryGetValue(character, out var energy)) fuel = energy;
            kit[r.Ability] = new ValorantAbilityBalance(r.Ability, id, r.Count, r.Inferred, r.Active,
                r.Started, r.Active == true ? r.Duration : null, r.Progress, fuel);
        }

        foreach (var (state, kit) in balances)
            sink.Emit(new ValorantAbilitySnapshot(e.TimeSeconds, e.PacketId, victim ?? actors.DescribePlayerState(state),
                moment, kit.Values.OrderBy(b => b.Ability.Slot).ThenBy(b => b.Ability.Name, StringComparer.Ordinal).ToArray()));
    }

    private void Use(ExportGroupReceived x, ValorantAbility ability, string action) =>
        sink.Emit(new ValorantUtilityUsed(x.TimeSeconds, x.PacketId, actors.Describe(x.ActorNetGuid), ability, action, null));

    // Select one commitment state per action. Re-equips, targeting, priming and secondary dash legs are not casts.
    private static string? Action(string ability, string? state) => (ability, state) switch
    {
        ("Updraft", "ApplyForceModuleState") => "boost",
        ("Lightspeed", "DoubleDash_First_ForceModuleState") => "dash",
        ("Tailwind", "State_Dashing") => "dash",
        ("High Gear", "Slide_State_Sliding") => "slide",
        ("High Gear", "Sprint_State_Sprinting") => "sprint",
        ("Pick-Me-Up", "UseMachineState_ApplyBuff") => "activated",
        ("Shrouded Step", "StartTeleportAndCheckDestination_TeleportStart") => "teleport started",
        ("Devour", "UnequipDelay") => "heal activated",
        ("Dismiss", "InvulnOnlyBuff") => "invulnerable",
        ("Dismiss", "InvisAndInvulnBuff") => "invisible and invulnerable",
        ("Empress", "TimedState_CastDelay") => "activated",
        ("Dimensional Drift", "CloakState_StartCloakApplyBuff") => "cloak started",
        ("Blade Storm", "FirstEquipDelayState") => "first equip",
        ("Overdrive" or "Tour de Force", "TimedState_SummonCommit") => "summoned",
        ("Evolution", "UltActiveState") => "activated",
        ("Resurrection", "EQSState") => "revival started",
        ("Not Dead Yet", "ResurrectCeremonyState") => "revival started",
        ("Hunter's Fury", "LaserActiveTimedState") => "laser activated",
        _ => null,
    };
}
