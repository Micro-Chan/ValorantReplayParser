# Reverse-engineering notes

## Indexed evidence

In 84e3c0a1 R9, Vandal actor 19710 began equipping at 831.77875 s in the same update that
stowed Headhunter actor 24706. Only a stow of the active item clears equipment. At 832.65 s the
Vandal is equipping with 18/50. Chamber B has a clear projected line to Yoru A near A Lamps.
Clove A is offscreen and Ruse intersects that line. The 832.77875 s shot still has Yoru's pose.

In the Viper wall fixture at 2.00443 s, two Astra movement samples share a timestamp.
One has a zero world position. The API retains the non-origin sample when both are present.
This is a lookup heuristic for coincident samples, not evidence that the origin is always invalid.

## Review windows

A sampled contact can close at the exact anchor timestamp because deaths precede contact sampling.
Keep that preceding interval in the explanation when the closing reason is death. In 8940f8ca R11
Cypher A's contact with Raze B closed at 1012.9949, the elimination time. A contact that had already
ended earlier cannot establish a clear line at the elimination. For defuses, repeated releases may
belong to one objective sequence. Follow the round to resolution and retain each attempt separately.

## Equipment and coach windows (2026-12-16)

Track inventory selection on the character and state on the item actor, which can change owners.
Read decoded AuthResourceAmount independently on MagazineAmmo and ReserveAmmo. Only the
EquippableStateMachine object's CurrentState path drives equip and reload transitions.
In 1bdffde3 R1 item 1706 entered ReloadState at 51.6320 with 5/36, changed to 12/29 at 52.7806
and reached IdleState at 53.3900. Preserve the transfer even if InactiveState comes next.

Join shot effects to damage by exact replay time, firing player state and equippable actor, independent
of packet ordering. In 1bdffde3 R1, Fade B matched at 48.6238 and 48.7966, with no match at 48.9451.
Sort backdated movement before sampling. Apply deaths after same-time shots and before contact checks.
The shared obstacle tracker handles smoke growth and wall toggles for both kill and interval queries.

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

## Weapons (what dealt a hit)

Checked 2026-12-06 on all 17 demos (13.10/13.11). Each damage RPC carries four candidate fields:

| Field | What it holds | Use |
|---|---|---|
| `DamageIcon` (13.10+) | A `DmgType_*` class, the kill-feed icon, e.g. `DmgType_AK` = Vandal, `DmgType_Hunter_4_Molotov` = Sova's Shock Bolt (its causer is `GameObject_Hunter_4_ExplosiveBolt_Explosion`). | Primary. Present on every killing hit except Clove dying to her own Not Dead Yet (some hits, causer = Clove) and a few with no causer. |
| `EquippableUsed` | A NetGUID of the gun or ability-gun actor, with no path. Its `ActorSpawned` archetype names it (`AssaultRifle_ACR_C`, `Ability_Wushu_X_Dagger_Production_C`). 0 for projectile and creature kills (Shock Bolt, Paint Shells, Trailblazer). | Fallback 1. It "looked empty" (open question 6) only because it has no path. |
| `DamageCauser` | The actor that hit: ability actors (`GameObject_Sarge_X_OrbitalStrike_Production`), the character for guns. | Fallback 2. |
| `DamageType` | Always 0 on these releases. | — |

- `DmgType_Instant` removes objects outright (Thorne wall segments, Barrier Mesh, Shear, Prowlers) and the engine's
  base `DamageType` appears on hits with no kill, so neither names a source.
- `DmgType_Eradication` = a map kill volume (`BP_PlayerKillVolume`).
- The game's full list of 104 damage types came from the read-only dumper (`find` `DmgType`, `DamageType_`).
  `ValorantDamageSources` names every gun type and every ability type tied to a known ability. Unknown types keep
  their asset name.
- Cross-check against the killer's last shot (`ValorantShot.Equippable`), 84e3c0a1: every kill within 1.5 s of a shot
  agrees with the spawned equippable.
- Result over the 17 demos: 2,756 of 2,761 timeline kills name a source. The other 5 are spike detonations.

## Economy

Checked 2026-12-06 on 84e3c0a1 and all 17 demos.

- **Credits.** `MoneyManagementComponent` is a component on the `BombPlayerState`:
  - `Money` is the live balance and updates at every buy, ability buys included (e.g. -100 / -200 steps).
  - `StartOfRoundMoney` arrives just after the buy phase opens.
  - `TotalMoneyGranted` counts credits earned.
  - Fields are sent only when they change.
- **Guns and armor.** Each is an actor. Its `PurchasedItemComponent` has `Purchaseable` (the `*Purchase` class),
  `PurchasingPlayerState` (who paid) and `PurchasableTransactionSource` (`OtherGrant` for the free Classic).
- **Who carries an item.** The item actor's owner (`ValorantActorOwnerObserved`): the character while carried, a
  pickup actor while on the ground. A buyer different from the holder means a drop.
- **Sales.** A sold item's channel closes as `Destroyed`. Channels can also close for `Dormancy`, which keeps the item.
- **Kept items.** Items kept from last round keep their actor and buyer.
- **Prices.** Read-only dump of every `*Purchase` / `*Purchasable` asset's `Cost` (13.11):
  - Classic is free, Shorty 300, Frenzy 450, Ghost 500, Bandit 600, Sheriff 800.
  - Stinger 1100, Spectre 1600, Bucky 850, Judge 1850, Bulldog 2050, Guardian 2250.
  - Phantom, Vandal and Warden 2900; Marshal 950, Outlaw 2400, Operator 4700, Ares 1600, Odin 3200.
  - Light Armor 400, Regen Shield (`PlasmaArmorItem`) 650, Heavy Armor 1000.
- **Validation.**
  - 2,349 of 2,578 gun kills use a gun in the killer's barrier-drop loadout. The rest are mid-round pickups: only 1
    of them comes before the round's first death.
  - In the custom game d7a4a708 only 2 players have money data.

## Health and armor

Checked 2026-12-06 on 84e3c0a1 and all 17 demos.

- **`AresAttributeSet` carries no values.** Its `Health`/`Shield`/... fields never replicate (1,171 updates in 84e3c0a1,
  all empty). Neither does the armor item's `MaximumAmount`, nor `MulticastNotifySetLife` on armor sections.
- **Damage RPCs carry everything.** `LifeChangeEvents` lists each damage section of the victim with `LifeResult` (after)
  and `DeltaLife` (after - before):
  - `HealthDamageSection`: health.
  - `AttachedDamageSection`: the armor item's section (first seen at 50 or 25 on 2,549 sections). This is armor.
  - `ShieldDamageSection`: always 0 on 13.11.
  - `OverhealDamageSection`: temporary health (Clove's Pick-Me-Up), hit first.
  - A hit that reaches health lists every section, so the victim's values before and after the hit need no tracking.
    A hit soaked by temporary health lists only that section.
- **Other changes.** `MulticastNotifyHeal` (Health or Overheal sections, never armor), `MulticastNotifyOverhealDecay`,
  and `MulticastSectionLifeChange` (each round start and revive: health 100, overheal 0; armor not listed).
- **Armor between hits** is not on the wire. `ValorantVitalsTracker` keeps the last value seen per section; armor never
  hit is the full value of the loadout's armor at barrier drop; armor kept from last round keeps its last value
  (154 of 208 sections hit in two rounds came back at the same value).
- **Validation.** First hit on each player per round, 17 demos: armor matched that rule on 2,995 of 3,057; the 62 others
  were higher (Regen Shield refills, some kept armor refilled). Health was 100 on 3,051.
- **Regen Shield refills** (2026-12-08). Not in the armor sections until the next hit, but the agent's
  `ActiveGameplayEffects` carry `Buff_PlasmaArmor_Regening` (declared duration -1) while it refills: it starts
  3.00-3.01 s after the last hit (a few 2.4-2.9 s, likely damage the probe did not count), runs 1.24-1.25 s for a
  full 25, and the next hit's armor before matched min(25 - armor, 20 x seconds active) on every refill that ended
  on its own. Refills cut short by damage sometimes read 0 on the next hit (the interrupting hit took it); the hit
  then gives the exact value anyway. Kept Regen Shields read 25 on their first hit of the next round 98 of 98 times,
  and per-round refills never passed 50 (without a per-round reset they would have three times). The combat enricher
  reads the effect itself (it runs before the effect enricher). With this, the tracker's armor matched the wire on
  9,852 of 9,913 hits that list armor; all 61 others are Heavy Armor read back at 50 (an unmodelled refill: picked up
  or re-bought armor).

## Round summary (what utility did)

- An effect belongs to the `ValorantUtilityUsed` whose actor is the effect's `EffectCauser`, else to the caster's
  latest use of the same ability. The use's actor can arrive after the first effect (Dizzy's blind marker 0.1 s
  before the Dizzy actor), so effects are matched when the round closes, allowing a use up to 1 s later.
- Flash hits (`ValorantFlashPlayerHit`) name the flash actor (`FlashActorNetGuid`), which is the use's actor.
  `InitialDurationSeconds` is the blind time the game gave (see "Flash blind time"); under 0.1 s the summary says
  `turned away`, and the blind assist marker for the same flash and player is dropped.
- Sage's Healing Orb and other abilities that spawn no actor have no `ValorantUtilityUsed`; their effects print as
  `EFFECT` lines.
- A buy phase can follow the last one within 5 s in custom games (d7a4a708 rounds 9 and 10), so a buy phase after a
  round result always starts a new round.

## Flash blind time

`ValorantFlashPlayerHit.InitialDurationSeconds` is the blind the game gave that player, set by where the flash popped
relative to their view (2026-12-06, 17 demos, 394 hits on other players with map geometry; explosion point vs the
player's eye and view direction from movement at the pop):

| Angle off view centre | Hits at 0 s | Mean blind |
|---|---|---|
| 0–60° | 0% | 1.55 s (up to the ability's maximum: 2.25 Skye/KAY/O, 2.0 Vyse, 1.5 Phoenix/Yoru/Hush) |
| 60–90° | 45% | 0.29 s |
| 90°+ | 88% | 0.04 s (0 or 0.04–0.06 s) |

Distance barely matters in view (1.4–1.6 s from 5 to 30 m). A wall between the pop and the player means no hit at all:
of players looking toward a pop (< 60°) within 30 m, 51–81% got a hit with a clear line and 0–4% with a wall between
(Vyse 13%, through hanging vines). Why about half of the clear-line players got no hit is open (smokes are not in the
check; the soft edge starts inside 60°). Players who flashed themselves: 96 hits, 70 at 0 s.

**Explosion points.** Flash projectiles' movement is whole centimetres ("Replicated movement precision"; before that fix
every projectile flash read near the map origin). Phoenix's Curveball (`FlareCurve_Synced`) replicates no movement after
the throw: the server sends the whole curve once as `PrecalculatedProjectileMovementComponent.MulticastSetPath` (16
points, elapsed seconds + location + velocity, ~0.64 s), and `MulticastStopProjectile` comes ~0.60 s after the throw.
The explosion point is that path at the stop time; the last replicated sample is the throw point. With it, Curveballs
behave like every other flash (clear line 61% hit, wall 0%; before: 16% and 23%, no better than chance).

## Map tablets (`MapTargetingStateComponent`)

Every tablet is a blueprint subclass of the native `/Script/ShooterGame.MapTargetingStateComponent`, carried as a
stable subobject of the ability actor (which persists across rounds within a half; new actors after the side swap):

| Subobject name | Class | Abilities |
|---|---|---|
| `MapTargetingState` | `/Game/Characters/States/StateComponent_RangeLimited_MultiMapTargeting.StateComponent_RangeLimited_MultiMapTargeting_C` | Clove Ruse (also after death), Brimstone Sky Smoke and Orbital Strike, Tejo Guided Salvo and Armageddon, Miks Waveform |
| `ChooseTeleportSpot_StateComponent` | `/Game/Characters/States/ChooseMapLocationOnNavMesh_StateComponent.ChooseMapLocationOnNavMesh_StateComponent_C` | Omen From the Shadows |

Both have the same layout. Property handle 2 `CursorWorldLocation` (FVector, double; where the cursor points while the
map is open). Class-net-cache RPCs, bound by name (handles 1/3/4/5 on 13.10–13.11):

- `MulticastClearClickedLocations`: tablet opened (no parameters).
- `MulticastRespondToValidSingleMapClick`: one marker placed; `ClickedLocation` (FVector, double; 225 bits).
- `MulticastRespondToValidMapClick`: confirm; `WorldLocation` is a RepLayout dynamic array (handle 0) whose elements
  carry handle 1 `WorldLocation` (FVector). 281 bits for one target, 513 for two. Armageddon always sends two: the start and
  the aim direction, not the end (see below); a Guided Salvo confirm holds one or two missiles.

Armageddon geometry (d7a4a708, 3 casts): `GameObject_Cashew_X_SegmentManager` spawns exactly on the first point, then
`GameObject_Cashew_X_Segment` explosions spawn on the line toward the second point, 100 units after the start and then
every 200 units, one every ~0.25 s, starting ~2.3 s after the confirm. The strike has a fixed size (user); the second
point only sets the direction, so blasts run past it when it is close (cast 1: second point 629 units away, blasts up
to ~1,100). Every Armageddon hit (fresh positions, same tick)
was within 450 units of the line: 8–19 units for a player standing on it, up to 444 units in cast 3. Tablet coordinates
are the same world space as player positions. Published numbers agree: 60 damage per tick, ~2.6–3.08 s windup
(measured: segment manager +0.3 s, first blast +2.6 s), segments a quarter second apart (measured 0.25 s, 2 m apart),
a strip ~12 m wide (hits up to 4.4 m off the line fit a 6 m half-width), max length 30–32 m, max deploy distance
52.5 m (sources in GAME_SEMANTICS "Map tablets"). Segments spawning only near the recording player are probably
network relevancy, so the replay need not hold every blast.
- `MulticastStopClickedLocationsFXCs`: closed. Also sent right after every confirm, so a close with no confirm since
  the open is a cancel.

Confirmed targets match the existing use events exactly (cddc7d5b: Sky Smoke 39/39, Orbital Strike 3/3, Ruse 34/34;
d7a4a708: Guided Salvo 5 missiles from 4 confirms). Every tablet RPC in the 17 local demos decodes and resolves to a
player. A few (6–24 per match) 9-bit `MapTargetingState` property updates still arrive undecoded (not investigated; no
RPC is lost). `ValorantTabletEventEnricher` turns the RPCs into `ValorantTabletUsed`.

## Callouts (`CalloutRegionTracker`)

Every character carries a stable subobject `CalloutRegionTracker` → `/Script/ShooterGame.CalloutRegionTrackingComponent`,
property handle 2 `CurrentRegion` (object NetGUID; 0 = outside every region). Updates are 41 bits (region set), 33 or 9
bits; all decode. The region is a level actor of `/Game/Maps/<map>/<map>_CalloutVolumes` (Haven:
`Triad_Callout_Volumes`); its outer chain is the only naming the replay carries. Bind, Haven, Abyss and Corrode name
their actors (`CalloutRegion_A_Site`, `InfinityCallout_BNest`, `BP_CalloutRegion_AYard`); Breeze, Lotus, Sunset and
Summit use numbers (`BP_CalloutRegion12`, `BP_CalloutRegion_C_9`).

Display names come from [valorant-api.com/v1/maps](https://valorant-api.com/v1/maps): per map, one point per callout
(`superRegionName`, `regionName`, world `location`; same world space as the replay, checked: at round start players
are nearest their spawn). The API lists one callout per region actor but not which actor, and its order is not the
actor-name order on Haven, Corrode and Abyss. So each region was matched to an API callout from where players stood
while the game had them in it: every 32nd move of every player in the 17 local demos, nearest API point, then a
one-to-one assignment maximising the vote (Hungarian algorithm). Checked on the named maps: Bind, Haven and Abyss all
match their actor names (Haven `A_Short` = API "A Sewer", `C_Short` = "C Garage"; Bind `B_Lobby` = "B Fountain");
Corrode's three mid regions came out rotated and were set from their names. Fixed by evidence: Summit `C_9` is
95% buy-phase time = Attacker Side Spawn (the API's point for it is ~6 km from where players spawn), `C_1` = Mid Top.
Left unnamed (two readings fit; every local Sunset demo is 13.10, which the viewer no longer opens, so the check
waits for a 13.11+ Sunset match): Sunset `BP_CalloutRegion3`, `5`, `11`, `15`, `16`; Breeze `9`, `11`, `12`
(only one custom game). The table is generated into `src/Replay.Valorant/Maps/ValorantCalloutData.cs` (scratch scripts:
fetch the API, dump `region<TAB>x<TAB>y` per sampled move with a probe on `ValorantPlayerRegionChanged` +
`ValorantPlayerMovement`, vote, assign, write C#).

`ValorantCallouts.Nearest` names any point by the closest API point: an estimate (callouts are points, not areas);
the timeline marks it "near" / "~".

## Vision (`VisionComponent`, last-seen snapshot)

Every character carries a stable subobject `VisionComponent` → `/Script/ShooterGame.ShooterCharacterVisionComponent`:
handle 1 `bIsActive` (bool), handle 2 `VisibleCharacterOverrides` (RepLayout dynamic array, element handle 3 = object
NetGUID of a character; entries can be null). The list is on the **viewer** and names the characters it is forced to
see. It changes only ~1,300 times in a full match, so it is not line of sight: it is ability reveals. Seen in the 17
local demos (every reveal matched to the reveal effect on the target at that moment): Spycam dart pulses (1.25 s to the
whole team, about every 2 s), Neural Theft (two 4 s reveals), Recon Bolt, Owl Drone dart, Haunt, Trapwire, Nightfall, Stealth
Drone; Yoru's Fakeout decoy is revealed like a player. Chamber's Rendezvous teleport shows him to all ten players,
teammates included, for 0.1 s at the moment `Buff_Deadeye_E_PreventMovementAndUsing` starts (183 times, no exception).
2 of ~800 reveals found no cause (a one-viewer reveal of Reyna next to a Hunter's Fury, one Phoenix reveal).

The viewers' updates for one reveal share a replay time but often arrive in different packets, so
`ValorantVisionEventEnricher` holds a reveal start until time moves on, then reports every viewer and the cause.

`ShooterCharacter:MulticastApplyLastSeenMinimapSnapshot` (agent `*_PC_C_ClassNetCache`, handle 8 on 13.11, bound by
name): `SnapshotLocation` FVector, `SnapshotFacing` FVector (horizontal unit vector; 192 bits, not a float). Sent
0.3–1.5 s after a reveal of that character ends (0–10 per match): the "last seen" marker on the enemy minimap.
Ordinary spotting does not send it. Line of sight itself is not in the replay; working it out needs map geometry or
sightlines learned from hits.

## Map geometry (local only)

The game's level files hold every map's geometry, and it is in the replay's world space (no conversion: grounded
players sit ~90 cm, the capsule half-height, above an exported floor on all 8 maps with local replays). Extracted
2026-12-04 for 13.11 into `C:\Users\user\Documents\ValorantMaps` (format in its README; extractor in `_extractor`).
How: CUE4Parse opens `C:\Riot Games\VALORANT\live\ShooterGame\Content\Paks` read-only (`EGame.GAME_Valorant`, the community AES key, Oodle from CUE4Parse's
download). Packages use unversioned properties, so a `.usmap` is required: valorant-api.com publishes one per patch
(`/v1/version` → `mappingsUrl`). Never dump mappings from the running game (Vanguard). The game folder's file sizes
and timestamps were compared before and after: unchanged. Each map is a persistent level streaming ~30–45 sublevels:
`_BVPawn` / `_BVProjectile` (blueprint blocking volumes; their cube mesh comes from the class template),
`_Greybox*`, `_Art_*`, mode variants. valorant-api's Sunset callout points all have a placeholder z = -200.

## Line of sight

`ValorantShot.Location` is the shooter's eye: 76 cm above a standing character's position, 58 cm when crouched (the
position is the capsule centre; grounded players sit ~90 cm above the floor). Shot `Rotation` includes recoil, so each
hit gives the real bullet path. The damage report arrives ~0.24 s after its shot; use the victim's position at shot
time.

Which components block (`ValorantMapComponent`): only sublevels the persistent level streams `AlwaysLoaded` (plus the
spike-mode one) exist in a round; `Dynamic` ones are other modes, `_Greybox`, `_GreyboxReference`, `_FortCollins`
(test layouts) and `_SpawnBarrier`. Not blocking: `_BVPawn`/`_BVProjectile` volumes, gameplay helpers by actor class
(kill/trigger/blocking volumes, `SpawnBarrier*` (buy phase), `SoundBarrier`, spike site outline/volume, POIs, spawners,
rope thresholds), `*NavMesh_Targeting*` meshes, no-collision meshes in `_Gameplay`. Bullets also skip no-collision
meshes; sight keeps them (foliage).

Validation (scratch probes, 17 local demos, 9 maps): 2,847 bullet hits (kills excluded: their damage is capped by
health). The eye-to-victim bullet path is blocked for 11% of hits; of those 63% did reduced damage (wallbangs through
boxes and thin walls), against 7% of unblocked hits; ~4% of all hits are blocked with full damage (aim-point guesses,
Summit's dynamic doors). Random pairs of real player spots: 93–94% blocked (Bind, Haven). 720-ray viewsheds drawn on
the valorant-api minimaps (Bind A/B site, Haven mid) follow the walls.

Field of view: VALORANT's is fixed at 103° horizontal on 16:9 (≈70.5° vertical). The movement view yaw follows UE
(0 = +X, 90 = +Y): in 84e3c0a1 R1 Yoru's yaw at his kill was 1° from the bearing to Jett, and Jett had Yoru 10° left
of centre. Only agent bodies (`ValorantActorRef.IsPlayerCharacter`) count as viewers: Cypher cameras, Yoru's decoy and
fake teleporter, Gekko's creatures and Prowlers also send `ValorantPlayerMovement`.

## Minimap transform

valorant-api.com `/v1/maps` gives each map's minimap (`displayIcon`) and the world->image transform used by the
viewer: image u = world y * `xMultiplier` + `xScalarToAdd`, v = world x * `yMultiplier` + `yScalarToAdd` (0-1 across
the image; |xMultiplier| = |yMultiplier|, so angles are kept). A view yaw w (world direction (cos w, sin w)) points
along atan2(cos w * yMultiplier, sin w * xMultiplier) on screen. Checked on 84e3c0a1 R1: Yoru's cone points at Jett.

## Smokes

Each smoke is its own actor, spawned (`ActorSpawned.Location`) at its final centre and closed when it ends; the owner
arrives right after the spawn (`ValorantActorOwnerObserved`). Classes and sizes (`ValorantSmokes`) come from the 13.11
blueprints (read-only CUE4Parse dump of the `.uasset`s, same setup as the map extractor): every smoke derives from
`/Game/Characters/Global/Smoke/GameObject_NewSmokeZone_Parent`, whose `VisionBlockingSphere` (SphereComponent, radius
1) is scaled to the radius in cm (parent 410), plus `SmokeDelayTime` / `SmokeExpandDuration` / `SmokeDuration` on the
CDO (parent 0.5 / 0.5 / 15). Overrides: Jett `GameObject_Wushu_4_SmokeZone` 335 (0 / 0.6 / 2.5), Astra
`GameObject_Rift_E_SmokeZone` and `_Fake` (Dissipate, 1.75 s) 475, Harbor `GameObject_Mage_E_WorldSmoke` 460 (19.25 s),
Omen `Zone_Wraith_4_Smoke` 410 (0.3 / – / 14.7), Brimstone `GameObject_Sarge_4_Smoke_ProductionNEW` 410 (1 / 0.75 /
19.25), Clove `GameObject_Smonk_NewSmoke` 410 (1 / 0.75 / 13.5; `_PDS` = cast while dead, 5.5), Miks
`GameObject_Iris_E_Smoke` 410 (16.25). Actor lifetimes in replays match: Clove 15.0 s (7.0 dead), Brimstone 20.75,
Omen 16.0, Jett 3.0, Harbor 20.2, Miks 18.2, Astra 15.5 (fake 2.24). The `HollowVisionBlockingSphere` mesh (hidden,
scale ≈0.026) is the rendering shell, not the size. Viper's Poison Cloud (`GameObject_Pandemic_4_SmokeZone`, 470) is
one actor for the whole time the orb is down (130 s seen); on/off is not in a decoded property (only effect-manager
updates), so it is left out.

## Walls (Phoenix Blaze)

Blaze is one persistent manager actor per Phoenix (`GameObject_Phoenix_Q_FlameWallManager_Production_C`, export
fields `Owner`, `Instigator` and two unnamed handles) plus a `Projectile_Phoenix_Q_FlameWall_ThroughWall` per cast. The
wall itself arrives as the manager's class-net-cache RPC `MulticastAddSmokeScreenPoint` (handle 1; handle 0 is
`BeginBuildingWall`), one per segment, ~25 a second while it is built: parameters `249` (normalized quaternion, yaw =
the direction the wall runs), `Translation` (segment centre, ~1 m above the ground), `Scale3D` (1, 1, 1). 657 bits,
fully consumed on every call (94/94 in 1bdffde3, also on 13.10). Points are 125 cm apart (a dropped call leaves a
gap); a wall is 11–16 points. The end is not sent: the wall stands 8 s after its last point. Viper's Toxic Screen
manager (`GameObject_Pandemic_E_SmokeScreenManager_C`, one per cast) has the same RPC with three more parameters
(`ProjectileLocation`, `ValveDistance`, `CreatingProjectile`; 993 bits): the whole line is placed at the cast, points
200 cm apart at a fixed height. Its `WallActivated` / `CurrentFuelLevel` properties are sent only when they change
(the descriptor fields are nullable: reading a missing bool as false invents switches). Harbor's High Tide manager
(`GameObject_Mage_Q_WallManager_C`, one per cast) sends `MulticastAddAnchor` with Blaze's three parameters (657
bits), points ~200 cm apart along the projectile's path while Harbor steers it, ~12 a second; a stretch with no
points (1.1 s in d7a4a708 R11) is a gap, not wall. Game-file class defaults (read-only CUE4Parse dump): Blaze
`WallDuration` 8; High Tide `WallDuration` 15; Toxic Screen `WallDelay` 1.0, `WallDeactivationDelay` 0.8,
`DissolveTime` 1.0. All three carry the actor tag `VisionBlockingUtility`.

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

### Resource and action tracking (2026-12-15)

- Empty starting shop item is an **inference**. Require a new equipment actor in buy phase, same time and packet
  as its spawn, 57 payload bits, and only a positive `TotalChargesAllowedToPurchaseThisRound` decoded. This
  excludes longer updates where a parse profile filtered out the count. A later explicit zero clears the inference.
  In the initial probe 813 of 835 purchase-only first observations next reported 1 or 2 during buy, 22 never
  reported an amount. The final decoder also includes Shear and Headhunter. Headhunter's gun ammo component
  exports the same two purchase fields and amount. All 46 observed first explicit Headhunter amounts were 1.
- Vyse Shear uses `EquipmentChargeComp`, Sova Recon Bolt uses `Comp_Ability_CooldownComponent1`.
  CooldownActive is sparse. A new StartTimeStamp while active means a restart, but alone cannot start an
  inactive timer. Store the replay observation time separately from the game world timestamp. Keep duration
  unknown until sent. Read signature progress from AuthSignatureChargeAmount, never as an extra charge.
- Blade Storm's `Comp_Wushu_X_DaggerResource` sends `Multicast Update Daggers`, function handle 0.
  Parameter 0 is DaggersRemaining (Int32). A 9-bit parameter body means zero, a 57-bit body carries the value.
  In 1bdffde3 R5 the count is 5 at 435.065 s, still 5 at 437.673, then 4, 3, 2, 1 and 0 by 469.924.
- Action evidence lives in `ValorantAbilityTracker.Action`. Count Updraft's ApplyForceModuleState, Lightspeed's
  first force state, Jett's actual dash, and the first Blade Storm equip. Devour's UnequipDelay and Dismiss's
  invulnerability states give separate actions despite their shared resource. Healing Orb uses its observed
  live 1-to-0 spend. In fddf5e34 Sage B enters EQSState at 855.194, 1233.182 and 1922.492 s, each followed by
  a Resurrection effect. These are observed mappings, not guarantees for future patches.
- Take the end inventory on the result event. In 23658ed5 R24 the result is at 2168.84 s but the next buy
  reset precedes the transition at 2175.83 s. The final round can lack the transition entirely.

2026-12-15 — Both EquipmentCharge and SignatureAbilityResource send sparse deltas. Only read
`AuthResourceAmount` when `HasDecoded` is true. Track by ability actor across buy phases. In 84e3c0a1,
Updraft actor 592 goes to 1 at 330.69 s and sends only purchase bookkeeping at 386.59 s.
Gatecrash actor 1010 sends signature progress alone at 61.24 s and a count of 1 with temporary charges
at 63.24 s. Do not add temporary charges to the replicated amount. For Clove B at 53.41 s
(R1 1:31.6), two Ruse spawns accompany one count update from 2 to 0.
In 1bdffde3 Jett A's Updraft changes from 1 to 0 at R5 1:38.6 (replay 7:16.17, actor 1116).
Register the equipment actors themselves to resolve owners. Missing registrations for Blaze, Curveball,
FLASH/drive, Cove, High Tide and Storm Surge originally left 451 observations without a team label.

`EquipmentCharge` subobject on ability actors (`EquipmentChargeComponentDescriptor`): `MaxCharges`,
`ChargesBoughtThisRound`, `CurrentTemporaryCharges`, `TotalChargesAllowedToPurchaseThisRound`, plus
`AuthResourceAmount` (current charges). `EquippableStateMachine.CurrentState` shows Equip/MapTargeting/Unequip states.

## Spike

In 17 matches all 214 `TimedBomb` spawns share a timestamp with BombPlantedRPC, about four seconds after
BombPlantStartRPC. Bind the start parameters by handle (0 planter, 1 site), completed plant (0 location,
1 planter, 2 site), and cancel (0 site). The default site omits its argument, leaving a 9-bit cancel.
Binding by name can miss the first non-default value. In 2d6adab6 the first plant omits the site, then
the second at 151.260 s has site 1 in both the RPC and TimedBomb.PlantedAtSite.

BombPickedUpRPC and BombDroppedRPC carry character NetGUIDs including Wingman. Filter the carried item
removals at the planted actor spawn and round boundary. Defer drops through the timestamp, flushing first
for a same-tick handoff. BombEquippable spawns once per round. Later EquippableGroundPickup actors point
back via MyEquippable. The drop location is the carrier's last observed position, not the landing point.

BombDefuseStartRPC opens the hold. Checkpoint number 1 saves half, and the running DefuseProgress sample
can be below 3.5 at that moment. DefuserKilled, Defused and Exploded take priority over a following Stop.
Clear half at the next plant or round transition. The last hold in 6ff3b838 starts at 2692.191 s with
no completion or cancellation before recording ends after the round result. Treat it as cut off.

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

## Replicated movement precision (`FRepMovement`)

`FRepMovement` packs its location with `WritePackedVector<Scale>`; the "scaled" bit in the header is set for any scale,
so the stream does not say which scale was used. It is the actor's `LocationQuantizationLevel` (Unreal default
`RoundWholeNumber`), a class setting. Measured (2026-12-06) on all 17 13.10/13.11 demos and the 7 fixtures, 84 classes,
two independent checks: first movement update vs the `ActorSpawned` location, and displacement per second vs the
replicated linear velocity:

- every `Pawn_` / `AIPawn_` class (Fade Prowler, Killjoy turret and Alarmbot, Raze Boom Bot, Gekko Wingman, Skye seeker,
  Yoru decoy and tether, Tejo missile, Veto interceptor): **two decimals** (`RoundTwoDecimals`), 16–22 bits;
- every other class (projectiles, smoke and zone actors, `EquippablePickupProjectile` weapon drops): **whole
  centimetres** (`RoundWholeNumber`), 9–17 bits. Read as two decimals they were exactly 100 times too small (spawn ratio
  100.00, velocity ratio 0.01); after the fix both ratios are 1.00 for every class.

Velocity is whole numbers for all of them (unchanged). Every `.ReplicatedMovement(rotation, location)` call states
both; a new actor class must be measured the same way (scratch probe: spawn ratio and velocity ratio per class).

## Movement (`ReplaysClientReceiveRemoteCharacterUpdatesSingleArrayNoAutonomous`)

The remote-character RPC carries, per character, a component stream of up to 16 moves (upstream decoder,
`ComponentDataStream`). Meanings found on 84e3c0a1 (2.43 M moves) and checked on 441b7788 and 2d6adab6 (13.10):

- One move per server tick (128 Hz); `Timestamp` is a per-character move counter (+1 per move), not a clock. 99% of
  updates hold one move; bursts of up to 16 come after gaps. Batched moves are timed back from the update by their
  counter; arrival jitter can put that up to 0.1 s before a move that arrived alone, so times are clamped per character.
- `Yaw`/`Pitch` (16-bit each, ×360/65536) are the **view** (control rotation). Yaw: world yaw, 0 = +X, clockwise from
  above. Pitch: positive up, stored 0–360 (355 = 5° down). Against all 3,346 shots, shot yaw − view yaw: median 0.02°,
  88% within 1°. Shot pitch − view pitch grows with `BurstShotNumber` (0.4° shot 1, 0.8° shot 2, 2.0° shot 3, 3.0°,
  4.1°, 5.1°, 6.3°, ~6.7° from shot 7): the shot rotation includes recoil, the view does not.
- `RotationInput` (the decoder's name) is the **movement input**: a world-space vector of length 0.5 while a key is held,
  0 otherwise. Relative to the view yaw it falls only on 0°, ±45°, ±90°, ±135°, 180° = W, W+D/W+A, D/A, S+D/S+A, S
  (+90° = right, since yaw grows clockwise).
- Header byte 1 (decoder: `RotationYawMultiplier`) is **input flags**: `0x10` walk (moving speed p90 405 vs 675
  running), `0x02` crouch (position drops ~0.6/tick on entering, rises on leaving; combined p90 274). Seen values only
  0, 2, 16, 18.
- The optional byte is **crouch progress**: present while crouched or transitioning, ramps ~22 per tick 0→255 into the
  crouch and back down standing up; position Z follows it. Absent = standing.
- `Velocity.Z` is non-zero only in the air (jump: +476 falling to −707 before landing).
- Still unknown: `Flag48` (97.5% set), header bytes 2–3 (`MovementState` always 0, `UnusedByte`), variant 0 moves
  (none in 13.10/13.11 replays), `InputStateComponent` / `PlayerDiscrepancyDetectionComponent` (headers only in
  replays: no fire/ability input bits).

`ValorantPlayerMovementEventEnricher` turns every move into `ValorantPlayerMovement` (player resolved, view angles,
keys, walk, crouch). It resolves 100% of moves to the 10 players in normal matches.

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

## Coach evidence, 2026-12-16

Lotus 8940f8ca, Cypher A, rounds 16 through 21 reproduced two Cyber Cage charges at opening and death with no intervening live cast. Across the replay collection the same account appears on both teams. Join by hashed account GUID and agent, then read the side from each round role.

## Replay life tracking, 2026-12-17

Sunset a509c5da R7 has a first Clove A death at 675.12726, a live transition at 676.2216 and a second death at 681.522. Use RoundSummary.Revives, not the rounded ultimate cast time. The shot at 681.25586 damaged two players without killing either.
