# Reverse-engineering notes

Wire-level findings and the techniques that produced them. Verified on 13.10 unless stated.

## Stable subobjects (why data is "unresolved")

Components such as `AbilitiesAndBuffsComponent`, `Usable`, `PlayerScoreComponent`, `MapTargetingState` arrive with no
class NetGUID — only an instance name. `ContentBlockPathResolver` maps instance names to classes through
`catalog.AddSubobjectClassPath(name, classPath)` in `ValorantDescriptors.CreateCatalog()`. Unlisted names are skipped.
To find the class: dump the replay's export table (`ValorantReplayReadResult.ExportGroups`) and look for the class
whose fields match (e.g. `AbilitiesAndBuffsComponent` → `/Script/ShooterGame.AresAbilitySystemComponent`).

## Class-net-cache field handles

A class-net-cache entry header is `SerializeInt(handle, max)` + `IntPacked bits` + body. **`max` is the
class-net-cache export group's declared `NetFieldExportsLength`**, not the number of exported names (13.10:
`AresAbilitySystemComponent_ClassNetCache` declares 37, `ActiveGameplayEffects` is handle 1 → 6-bit handle).
Functions bind by name. The same framing follows a component's RepLayout property stream as a "custom delta"
(`IRepLayoutCustomDeltaPayload`).

## FastArray body (`ActiveGameplayEffects`, also `GroundVolume`)

```
1 bit   mode (1)
int32   ArrayReplicationKey
int32   BaseReplicationKey
int32   removed count, int32 changed count
int32 × removed   removed element ids
per changed element: int32 id, then RepLayout properties (IntPacked handle+1, IntPacked bits, body) until handle 0
```

Element property handles are the **owning component's** export handles (`Def`, `Duration`, `Period`, `StackCount`,
`Level`, `StartServerWorldTime`, `EffectContext`, …) — bind by name per replay, never hard-code.

## Ares effect context (`EffectContext` property)

```
1 bit    valid
8 bits   constant 1
7 bits   presence flags: bit0 Instigator, bit1 EffectCauser (no other bits observed)
object   Instigator (IntPacked NetGUID), object EffectCauser — when present
1 bit    has flag, 1 bit has SourceObject
32 bits  flag (0..3, meaning unknown), object SourceObject (ability or weapon) — when present
```

All ~21,000 contexts in the five local matches consume exactly. Instigator is always an agent body.

## Damage RPCs (`DamageableComponent` class-net-cache)

`MulticastNotifyDamage_Base` (area) / `_Point` (bullets) on the damaged actor's channel: `DamageDealt`, `DamageTaken`,
`DamageKilledTarget`, `EventInstigatorPawn`, `DamagerPlayerState`, `KillCreditPlayerState`, `RegionalDamage`,
`AssistsList` (`DamageAssist`: `AssistType`, `Assister` player state, `AssistingEquippableClass`, `AssistTag`).
`ShooterCharacter:MulticastNotifyKilledEnemy` (killer, killed, multikill level) duplicates kills; Clove's
post-death form expiring is a 0-damage self "kill" without it.

`MulticastSectionLifeChange` (`bAliveOnServer`, `RespawnNumber`, per-section `LifeResult`/`DeltaLife`) arrives when a
character comes back: Sage's Resurrection (as the revive completes), Clove's Not Dead Yet (at the cast) and every
custom-game respawn raise `RespawnNumber` with `bAliveOnServer` true, health 100. A normal death sends none, and the
character actor is reused, so this is the only alive-again signal (`AttachedDamageSectionComponent.bAlive` never
replicates). The effects enricher uses it to clear the dead flag.

Some cast actors never replicate an owner (`GameObject_Iris_X_SonicWave`, `GameObject_Mage_X_TidalWave`, KAY/O's
NULL/cmd): no `ValorantActorOwnerObserved` ever arrives for them. The caster's own cast buff
(`Buff_Iris_X_SonicWave_Cast`, `Buff_Global_SitewideUlt_Cast`) starts within 0.2 s with the caster as instigator,
and KAY/O's NULL/cmd effects 1.1–1.3 s after, so `ValorantUtilityEventEnricher` takes the caster from the first
effect of the same ability within 1.5 s. Miks's Harmonize spawns no actor at all; its use is the start of
`Buff_Iris_Harmonize_Empower` (one use per instigator within 0.5 s: an ally cast starts it on both).

## Clove tablet (not yet in the repo; prototyped)

Subobject `MapTargetingState` on `Ability_Smonk_E_MapTargetSmokeV2` →
`/Game/Characters/States/StateComponent_RangeLimited_MultiMapTargeting.StateComponent_RangeLimited_MultiMapTargeting_C`.
Class-net-cache RPCs: `MulticastClearClickedLocations` (tablet opened, 9 bits), `MulticastRespondToValidSingleMapClick`
(marker placed, 225 bits, `ClickedLocation`), `MulticastRespondToValidMapClick` (confirm; 281 bits = 1 smoke,
513 = 2; `WorldLocation` ×n), `MulticastStopClickedLocationsFXCs` (closed). Property `CursorWorldLocation`.
The tablet ability actor persists across rounds within a half (new actors after side swap).

## Ability casts

- Effect context `SourceObject` = the ability's `Ability_*` actor (spawned once per half per player, or per life for
  passives); for weapons it is the gun. Usually a bare NetGUID: resolve the class through the spawned actor
  (`ValorantActorDirectory.GetClassName(NetObjectReference)`).
- Every use of a throwable/placeable spawns its own actor; its owner (`ValorantActorOwnerObserved`) arrives in the **same
  packet** (841/843 on 8940f8ca; the exceptions are persistent managers: Hush ult proxy manager, Phoenix Blaze manager).
  `ValorantUtilityEventEnricher` emits the use when the packet ends.
- Utility placed in the buy phase (Cypher trips, Vyse Shear) spawns in the buy phase; a Vyse Arc Rose placed in buy
  appears at barrier drop.

## Ability charges

`EquipmentCharge` subobject on ability actors (`EquipmentChargeComponentDescriptor`): `MaxCharges`,
`ChargesBoughtThisRound`, `CurrentTemporaryCharges`, `TotalChargesAllowedToPurchaseThisRound`, plus
`AuthResourceAmount` (current charges). `EquippableStateMachine.CurrentState` shows Equip/MapTargeting/Unequip states.

## Spike

`TimedBomb` actor spawns ~1 s after a completed plant at the plant location; lifetime 45 s = detonation.
Plant key hold = `BombInteractionBuff` on the planter.

## Teams and round results

- `/Script/ShooterGame.BaseTeamState` export table (13.11): `TeamPlayerStates` (×2: array + element),
  `TeamComponent`, `InitialRole`, `TeamRole`, `Wins`, `Points`, `LoadoutValue`, `AverageLoadoutValue`,
  `TeamExclusiveTeamInfo`. `InitialRole`/`TeamRole` are `EAresTeamRole` sent in **3 bits** (`EnumRemainingBits`;
  `EnumByte` runs off the end). The rest are int32. `BombPlayerState.AssignedTeamState` (handle 26 in 13.11) is an
  object reference to the team actor.
- Scoreboard subobjects (instance name = class name): `BasicCombatStatsComponent` (`AggregateKills/Deaths/Assists`,
  int32) and `PlayerScoreComponent` (`Score`, int32), both on the player state. Found by listing unresolved subobjects
  by the NetGUID cache path of `ExportGroupReceived.ObjectNetGuid` (path is null when unresolved). Other big unresolved
  ones on 13.11: `Usable`, `FiniteSpeedMovement`, `AttachedDamageSection`, `PlayspaceComponent`, `MapTargetingState`,
  `CharacterAbilityStatisticsComponent`, `Comp_AbilityStatisticsReplicator`, `PlayerMatchStatsComponent`.
- `BombGameState.RoundResults` (already decoded upstream) carries winner name, winning role and outcome per round;
  each update re-sends changed entries, so dedupe by round number.

## Techniques that worked

- **Scratch console project** (outside the repo) with a `ProjectReference` to `src/Replay.Valorant.Events`: run the
  real reader/enricher on demos and print exactly what you need. Never add throwaway probes to the repo.
- **Override a descriptor from the scratch project**: `ValorantDescriptors.CreateCatalog()` then `catalog.Add(...)`;
  the catalog index keeps the last descriptor per path. A custom `IRpcDecoder` / `IRepLayoutCustomDeltaPayload` can log
  raw bits without touching the repo.
- **Offset scan**: for an unknown blob, read `IntPacked` at every bit offset and flag values that are live actor
  NetGUIDs (from `ActorSpawned`). Real reference fields show up at consistent offsets per blob size.
- **Hypothesis test over all matches**: count fully-consumed vs not, and list the counter-examples. Strict
  "fully consumed, zero leftover bits" is the bar.
- **Fail soft**: typed decoders fall back to `ValorantRawPayload` + `RawPayloadFallback` diagnostic inside a checkpoint;
  a format change must not abort the whole replay read.
