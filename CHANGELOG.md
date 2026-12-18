# Release notes

## Unreleased

### Added

- Add independent coaching discovery, deeper searches for sparse losses, and grouped replay examples. Preserve simultaneous spike drops and kills in clip captions.

- Add compact whole-match coaching with replay-derived decisions, local evidence checks and targeted second opinions.

- Keep up to three distinct, evidence-backed highlights per match. Rank them before the final coaching review and keep corrections separate.

- Payload transform for `++Ares-Core+release-china-13.11`, recovered from a China 13.11 replay by known plaintext.

- Review whole rounds including setup, quiet routes, team support, spike recovery and utility. Recheck disputed advice with finer route samples and publish reviewed decisions as playable clips.

- Label conditional single-coach practice suggestions separately from corrections. Check competing threats and distinguish an objection from an abstention.

- Recheck disputed coaching judgments against additional replay evidence, with a bounded second check for conflicting decisions. Separate unresolved discussion clips from verified corrections.

- Coaching now reviews deaths at any player count, compares team facing with enemy approaches and smoke exits, and checks objective intervals before prioritising coverage or spacing.

- Select replay coaching moments with two independent reviews and verified evidence. Separate strengths from corrections, expand comparison clips on demand and jump to a previously occupied angle for practice.

- Query an all-player action timeline with living counts, revivals, linked trades and shot-level damage. Prepare compact coach scans and query detailed evidence through a local stdio bridge.

### Fixed

- Keep the teammate linked to a trade when movement samples are absent. Only describe horizontal aim when a sample exists within 100 ms before the teammate loss.

- Show confirmed revivals in the 2D viewer, lesson clips and coach timelines. Retain the latest death after a player returns and correct overtime round boundaries.

- Coaching clips retain geometry-clipped vision cones, show the live team count and support jumping to a cited moment.

- The 2D viewer now handles repeated overtime buy timestamps and missing round-end events.

### Added

- [Playable coaching lessons](tools/coach_clips/README.md) pair replay clips with advice and practice drills in a standalone mobile report.

- Compact event, contact, shot and inventory queries, session frame recall and same-agent player patterns across cached matches.

- The [local coach API](docs/COACH_API.md) serves repeated JSON Lines requests from a compressed replay
  cache. It exposes 22 queries, including player briefs, event search, state, movement, exchanges,
  world projection, directional visibility, eye-height cones and reconstructed PNG views.

- Coach investigations select and explain objective sequences, trades, opening eliminations, utility effects
  and exchanges. Each review includes both clocks and the event window for follow-up queries.

- The [coach command](docs/COACH.md) exports JSONL match indexes, rounds and player time windows with
  sampled visibility, reveal and sound events, movement, aim offsets and shot damage matches.
- The gameplay stream now exposes `ValorantWeaponChanged` for selection, equip, ammo and reload transitions.

- Spike possession, ground positions, carrier deaths, planting, defusing, checkpoint handoffs and detonations
  in the gameplay event stream and both timelines. Defuses now follow objective messages instead of generic
  interact-key duration. Fixed site decoding when the first plant omits the site argument.

- Ability inventories at barrier drop, death and round decision, with marked starting estimates, signature progress,
  cooldown transitions, temporary grants and sampled fuel. Added Shear, Recon Bolt cooldowns, Headhunter rounds and
  Blade Storm dagger counts. Ability actions now include movement skills, heals and ultimates without cast actors.

- Ability charge observations and changes from equipment and signature resources. Available as
  `ValorantAbilityChargesChanged`, JSON `ability_charges` and text `CHARGES` with `--all`.

- Regen Shield refills: armor rises while the game's refill effect runs (20 per second up to 25, 50 per round), a kept
  Regen Shield starts each round full, and `ValorantVitals.RegenPending` says how much a player still gets back after
  3 s without damage. Timeline fight lines show it for survivors (`(Regen Shield refills 25 after 3 s unhurt)`);
  JSON `regen_pending`.
- `timeline --json`: the coach view as JSON lines for an AI coach. A `match` line names every player once
  (`"Jett A"`, team, PUUID); each event line carries replay time, round, phase and round/spike clock. Kills carry the
  weapon, assists, fight, movement and sightlines; uses carry what the utility did; each round ends with a
  `round_summary`. README lists the line types.
- Round summaries and a coach view of the timeline.
  - `ValorantRoundSummary` per round: result, kills (first blood, trade, players alive after, after the result),
    revives, plant and defuser, per player kills, deaths, damage, utility and loadout, what each utility did to other
    agents (`ValorantUtilityEffect`: blinded, concussed, slowed, healed, ...), and where everyone was 15 s after
    barrier drop, at first contact and at the plant.
  - The timeline prints a `ROUND n SUMMARY` block per round, and USE lines say what the utility did
    (`USE Yoru A Blindside (Q) -> blinded Clove B 1.5s, Hush A 0.6s (own team)`).
  - Effect start/stop lines and generic interact lines are now behind `--all`; effects with no use print as `EFFECT`.
- Health, armor and duels.
  - `ValorantDamageDealt.VictimBefore` / `VictimAfter` (`ValorantVitals`: health, armor, temporary health) from the
    damage RPC's per-section life results.
  - `ValorantKill.KillerVitals`: the killer's health and armor at the kill.
  - `ValorantDuel`: hits between two agents with no pause over 3 s, closed by a death or the round end. It records who
    opened, hits, headshots, damage and weapons per side, and each side's health and armor at the start and end.
  - `ValorantShopItem.ArmorPoints` (Light Armor and Regen Shield 25, Heavy Armor 50).
  - The timeline prints a `fight` line under every kill and a `FIGHT` line for duels without a kill; `hit` lines
    (`--all`) show the victim's health before and after.
- Economy: `ValorantPlayerLoadout` at each barrier drop.
  - Per player: credits at buy start and left, primary, sidearm and armor carried, who paid (drops), kept items.
  - `ValorantShop` holds the 13.11 prices. `ValorantBuyTypes` gives the team buy type (eco / semi-eco / semi-buy /
    full buy).
  - The timeline prints an `economy` block per team under every barrier drop.
- The weapon behind every hit: `ValorantDamageDealt.Source` (`ValorantDamageSource`: name, kind, ability) from the damage
  RPC's `DamageIcon` (13.10+), else the equippable's spawned class or the damage causer's class.
  `ValorantDamageSources` names all guns, the knife, spike, fall, kill volumes and the ability damage types. The
  timeline shows `KILL Vyse A killed Reyna B with Vandal (head)`, and `DESTROYED` / `hit` lines name it too.

- Character buffs and debuffs. Each character's `AbilitiesAndBuffsComponent` subobject now resolves to
  `AresAbilitySystemComponent`, and its `ActiveGameplayEffects` FastArray decodes to `ActiveGameplayEffectsDelta`
  (`ReplicationId`, `Definition`/`EffectName` such as `Buff_Sarge_E_SpeedStim`, `Duration`, `Period`, `StackCount`,
  `Level`, `StartServerWorldTime`, plus removed ids). Deltas arrive as `ActiveGameplayEffects` RPC payloads and, for
  the initial list, as `AresAbilitySystemComponentDescriptor.ActiveGameplayEffects`. Element properties bind by export
  name and the trailing field handle uses the class-net-cache's declared length, so neither is hard-coded. A body that
  does not match falls back to `ValorantRawPayload` with a `RawPayloadFallback` diagnostic instead of failing the read.
  Verified on 12.08 to 13.10 replays with zero diagnostics.
- Effect sources. `ActiveGameplayEffectUpdate.Source` (`GameplayEffectSource`) decodes the effect context: the
  `Instigator` character, the `EffectCauser` actor (smoke, projectile, Prowler) and the `SourceObject` ability or weapon.
  A context outside the observed shape is dropped with a `RawPayloadFallback` diagnostic; the effect still decodes.
- `ValorantEventEnricher` emits `ValorantGameplayEffectStarted`, `ValorantGameplayEffectRefreshed` and
  `ValorantGameplayEffectEnded` for every buff and debuff, with target and instigator resolved to agent, player state
  and PUUID (`ValorantEffectActor`). Effects on Prowlers, Boom Bots and cameras are kept and resolve to their owner.
  `ValorantGameplayEffectKind` classifies meanings verified against the replay viewer: assist eligibility inside enemy
  utility (`Buff_Assist_*`), the assist grace window after leaving it (`Buff_AssistTail_*`, 2 s for smokes) and spike
  plant interactions (`BombInteractionBuff`). Ends report `Removed`, `RoundTransition`, `TargetClosed` or `ReplayEnded`.
- `ValorantSpikePlanted` credits the planter when the spike actor appears after a plant interaction.
- `ValorantAgentNames` maps agent codenames in asset paths to display names (`BountyHunter` → Fade).
- Combat events. `ValorantDamageDealt` for every damage notification on any damageable actor (agents, Leers, Prowlers,
  Boom Bots, cameras, trips) with raw and applied damage, hit region, killed flag and the attacker resolved to its
  player. `ValorantKill` for agent deaths with killer, kill credit and the game's own assist list (`ValorantKillAssist`:
  player, raw assist type, assisting ability such as Fade's Haunt). Clove's post-death form expiring is not a kill.
- `ValorantActorRef` (was `ValorantEffectActor`) is the shared "actor resolved to its player" shape for effects, combat
  and spike events. `ValorantGameplayEffect.TargetWasDead` marks effects that land on a body killed earlier that round.
- `docs/` holds this fork's project status, confirmed game semantics, reverse-engineering notes and working agreement;
  CLAUDE.md points to them.
- CLI `timeline <replay> [--output file] [--all]`: a round-by-round match timeline with round/spike clock, kills and
  assists, plants and plant-key outcomes, utility destroyed, and buffs/debuffs with who caused them. Teams are inferred
  from kills and labelled A (started on defence) / B (started on attack, first planter).
- Ability tagging. `ValorantAbilities` (Replay.Valorant.Abilities) maps ability classes and the actors abilities spawn
  to agent, in-game key and ability name (`ValorantAbility`, e.g. Razorvine (C)) and a role (`Equippable`, `Cast`,
  `Area`, `Part`), for the 20 agents seen in 13.10 replays. Asset slot letters are not the in-game key for every agent
  (Raze's `4_ClusterGrenade` is Paint Shells on E), so the key comes from the table.
- `ValorantGameplayEffect.Ability` names the ability behind a buff or debuff, resolved from its source object or causer.
- `ValorantUtilityUsed`: one event per use of an ability that spawns an actor (thrown, placed or cast utility), with
  the user resolved to agent and PUUID and the spawn location, whether or not the utility affects anyone. Covers
  Cypher trips and cameras, Vyse Shear placed in the buy phase, and Clove smokes cast after death.
- `ValorantUltOrbTaken`: a 2.0 s interact hold ending as an ult orb actor closes; `timeline` prints `ULT ORB` lines.
- `ValorantGameplayEffectKind.Interaction` for `Buff_InteractionFreeze` (interact key held: defusing, ult orbs).
  `timeline` reports defuse holds by the defending team after a plant as released, half saved (3.5 s) or full defuse.
- `timeline` names abilities instead of assets, prints a `USE` line for every utility use, and shows the replay time
  (as on the in-game replay viewer's readout) on every line.
- Teams and round results. `BaseTeamStateDescriptor` decodes each team (starting and current side, wins, loadout
  value) and `BombPlayerStateDescriptor.AssignedTeamState` links players to it. `ValorantEventEnricher` emits
  `ValorantTeamUpdated`, `ValorantPlayerTeamAssigned` and `ValorantRoundDecided` (round number, winner, side and
  outcome at the moment the game decides the round, ~6 s before `MulticastEndRound`). `timeline` labels teams from the
  game state (kill inference remains the fallback) and prints `ROUND n DECIDED` lines with the running score.
- Ability lookup for Astra, Breach, Deadlock, Gekko, Harbor, Iso, Killjoy, Miks, Tejo and Viper (class names from
  13.11 replays), so their casts appear as `ValorantUtilityUsed` and their effects carry the ability. Gekko's
  character (`AggroBot_PC`) now resolves to Gekko.
- Effects on a revived or respawned character are no longer marked as landing on a dead target: a
  `MulticastSectionLifeChange` with a higher `RespawnNumber` clears the dead flag (Sage's Resurrection, Clove's Not
  Dead Yet, custom-game respawns).
- 111 more confirmed effect meanings in `ValorantEffects` (custom-game tagging: Astra, Breach, Deadlock, Harbor,
  Iso, Miks, Sage, Tejo, Veto, Viper, Yoru, Clove; 13.11 matches: Gekko, Fade, Jett, Cypher, Killjoy, Reyna, Skye) and the categories
  `Decay`, `Vulnerable`, `Suppressed`, `Deafened`, `Displaced` and `Blinded`. Agent-named assist markers (Gekko's
  Dizzy, Miks's Waveform and Bassquake) classify as `AssistEligible` / `AssistGraceWindow`.
- Miks's abilities use their game names and keys: M-Pulse (C), Harmonize (Q), Waveform (E), Bassquake (X).
  Harmonize, which spawns no actor, is reported from its buff. Casts whose actor never names an owner (Bassquake,
  Reckoning, KAY/O's NULL/cmd) take the caster from the cast's own effect, so `ValorantUtilityUsed` names the
  player.
- Aim and movement: `ValorantPlayerMovement` for every move (128 Hz) with the player resolved, view yaw and pitch
  (no recoil), movement keys (W/A/S/D from the input direction), walk and crouch flags and crouch progress.
  `ComponentDataStream.Moves` exposes every decoded move, not only the latest. The timeline adds each kill's
  killer and victim movement (speed, keys, crouched, walking, in the air).
- `ValorantKillAssist.Kind` (`ValorantAssistKind`): what earned an assist, damage or the kind of utility (blind,
  reveal, smoke, slow, concuss, ...), from the game's assist type. The timeline tags non-damage assists.
- `viewer` CLI command: a self-contained 2D replay page with players and view directions on the minimap, smokes,
  kills, the spike, kill and utility feeds per round, round and kill jumps and adjustable playback speed. Players
  show the agents' minimap icons (from valorant-api.com, cached); an in-game style kill feed over the map shows killer,
  assisters and victim in team colours; with local map geometry (`--maps`) each 103° view cone reaches the first wall
  at eye height (a 360° profile of 180 rays per spot, so cones turn smoothly), stops at smokes and stops after 3 m
  over ground the minimap does not show.
- Harbor's High Tide and Viper's Toxic Screen also block sight: same segment events, plus `ValorantWallToggled`
  (Viper switching the wall on/off) and `ValorantWallRemoved`; `ValorantVisionWall` says when a wall blocks (timed
  walls from the game files' durations, Toxic Screen 1.0 s after switching on until 1.8 s after switching off). The
  timeline prints `WALL UP` / `WALL DOWN`; the viewer draws High Tide blue and Toxic Screen green.
- Phoenix's Blaze: `ValorantWallSegmentAdded` for every segment of the wall as it is built (where, which way, who
  cast it; `ValorantWalls`). It blocks kill sightlines for 8 s after the last segment
  (`ValorantKillSight.KillerWall`); the timeline prints `WALL` lines and the viewer draws it as a fire line that cuts
  view cones. `ValorantSightlines.Check` now takes any `ValorantSightObstacle` (`ValorantSightSphere`,
  `ValorantSightWall`); `ValorantSightCheck.Sphere` is now `Obstacle`.
- Smokes: `ValorantSmokeDeployed` / `ValorantSmokeEnded` (who cast which smoke, where, for how long) for Brimstone,
  Omen, Clove, Jett, Astra (and Dissipate), Harbor and Miks, with the sight-blocking radius from the game files
  (`ValorantSmokes`). They block kill sightlines (`ValorantKillSight.KillerSmoke`); the timeline prints `SMOKE` lines
  and names the smoke in the `sight` line. Cameras, decoys and creatures no longer count as viewers.
- Line of sight from locally extracted map geometry: `ValorantMapGeometry` (load a map folder, raycast with bullet or
  sight blocker rules), `ValorantSightlines` (eye heights measured from shots), `ValorantMapGeometryLibrary`. With
  `new ValorantEventEnricher(sink, maps)` each kill gets `ValorantKillSightlines`: who could see the killer and the
  victim (a clear line and on screen in the fixed 103° field of view; the line alone and the angle away are kept),
  and when the victim's teammates first saw the killer (3 s trade window). `ValorantSightlines.ViewOffset` places a
  point in a player's view. Timeline `--maps`
  (default: `Documents\ValorantMaps` when it exists) adds a `sight` line under each kill. No game data ships.
- Reveals: `ValorantPlayerRevealed` and `ValorantPlayerRevealEnded` say when a player was shown to other players by an
  ability (Spycam dart, Recon Bolt, Haunt, Neural Theft, ...), to whom, for how long and by which effect, from each
  character's `VisionComponent` (`ShooterCharacterVisionDescriptor`). Chamber's Rendezvous teleport, which shows him to
  everyone for 0.1 s, is flagged `IsTeleport`. `ValorantLastSeenSnapshot` is the "last seen" marker left on the enemy
  minimap when a reveal ends (`MulticastApplyLastSeenMinimapSnapshot`). Timeline `REVEAL` and `LAST SEEN` lines;
  `--all` adds reveal ends and teleports.
- Callouts: `ValorantPlayerRegionChanged` gives each player's callout region as the game tracks it
  (`CalloutRegionTracker`), named from valorant-api.com's map callouts (`ValorantCallouts`; `Nearest` names any
  point). Timeline kill lines show where both players were; tablet targets show their nearest callout; `--all` prints
  every region change.
- Map tablets: `ValorantTabletUsed` for Clove Ruse, Brimstone Sky Smoke and Orbital Strike, Tejo Guided Salvo and
  Armageddon, Miks Waveform and Omen From the Shadows: tablet opened, each marker placed, the confirm with every target
  location, and cancels. Decodes the `MapTargetingState` / `ChooseTeleportSpot_StateComponent` subobjects. The timeline
  prints `TABLET` lines with the targets and the time spent on the map.
- Ult points. `ValorantUltPointsChanged` reports each change of a player's `NumUltimatePoints` with its cause: kill,
  death to an opponent, ult orb, spike plant or defuse, ult used, Clove's death point given at the next round start,
  half-time reset, or the overtime reset to ult cost minus 3. `timeline` prints everyone's points at each barrier
  drop and, with `--all`, every change.
- Scoreboard. `BasicCombatStatsComponent` and `PlayerScoreComponent` subobjects decode (`BasicCombatStatsDescriptor`,
  `PlayerScoreDescriptor`); `ValorantScoreboardUpdated` carries each player's running kills, deaths, assists and combat
  score. `timeline` ends with the final scoreboard (K/D/A, score, ACS), shows the game's kill credit when it differs
  from the killer, and prints spike detonation deaths as such instead of as self-kills.
- Map objects. Level-placed actors (breakable panels, doors, switches) resolve with `ValorantActorRef.IsMapObject` and
  their level name as `ClassName`; `ValorantMapObjectBroken` marks the hit that breaks one (damage taken capped below
  damage dealt, since the game sends no kill flag). `ValorantMapObjects` names them per map (Haven Garage door panels
  and Mid Window panel, Abyss vent doors, Bind doors, Summit wall switches with the wall each one drops) and maps
  codenames to map names. `timeline` prints `BROKEN` lines (e.g. "Mid wall dropped"), names map objects instead of
  `?'s ?`, and shows the map name in its header.
- `ValorantEffects`: confirmed meanings of 72 buffs/debuffs (a category such as Stun, Slow, Nearsight, Reveal, Heal,
  DamageOverTime, AbilityState or Internal, plus a short label), exposed as `ValorantGameplayEffect.Info`. `timeline`
  prints the label next to the asset name and hides effects tagged Internal unless `--all` is given.

### Fixed

- Flash results: a flash hit under 0.1 s of blind is now `turned away` instead of `blinded`, and the blind assist marker
  no longer counts as a blind when the same flash hit that player (the game sends both even for a 0 s hit, which
  happens when the flash pops beside or behind the player's view). The thrower turning away from their own flash is
  left out. `ValorantUtilityEffect.TurnedAwayBelowSeconds`.
- Phoenix's Curveball explodes where its precalculated path (`MulticastSetPath`) is at the stop, not at the throw
  point (its replicated movement ends at the throw).
- Replicated movement locations of projectiles, smokes, zones and weapon drops were 100 times too small (a Blindside
  spawned at x 8498 read 84.98). Location precision is a per-actor setting the replay does not record: ability pawns
  (turrets, Prowlers, Boom Bot, Wingman, decoys) pack two decimals, every other actor whole centimetres (Unreal's
  default). `ReplicatedMovement(rotation, location)` now takes both quantizations (`EVectorQuantization`) and every
  descriptor states them; `PrimitiveDecoders.RepMovement(rotation, location)` replaces `RepMovement` /
  `RepMovementByte` / `RepMovementWithRotation`. Fixes flash and nearsight paths and explosion points
  (`ValorantFlashPathUpdated`, `ValorantFlashExploded`, `ValorantNearsight*`) and the raw export.
- Clove revived by Not Dead Yet is alive again: effects after `Buff_Smonk_X_FightingStateTracker` no longer set
  `TargetWasDead`.

## 0.1.0-alpha.3

Changes since the published `0.1.0-alpha.2` package. This is an experimental .NET 10 release with public API changes.

### Added

- Payload transform for `++Ares-Core+release-china-13.09`.
- Payload transform for `++Ares-Core+release-13.10`.
- Payload transform for `++Ares-Core+release-13.11`, recovered from a 13.11 replay by known plaintext.
- Combat reports decode on 13.10, which added `DamageIcon` after `DamageType` in every combat interaction and moved
  every later handle. `CombatInteractionUpdate.DamageIcon` exposes the new object reference.
- Damage and temporary-death RPCs select the 13.10 damage-response layout, including `DamageIcon` and shifted
  life-change, point-damage, assist, and death fields. Earlier releases retain their existing layouts.
- `ValorantRoundPhaseChanged` precedes each round-boundary RPC, so consumers no longer match RPC names.
- `ActorOwnerReferences.Read` is the one way to read an actor's Owner, Instigator and CreatedByCharacter, and
  `ValorantActorOwnerObserved` precedes each export that names one.
- Player crosshairs. `BombPlayerStateDescriptor.CrosshairSettings` exposes the crosshair members present in an update
  (`CrosshairSettingsUpdate`), `CrosshairSettings` is the merged state, and `ValorantEventEnricher` emits
  `ValorantCrosshairUpdated` with a full snapshot per player state whenever it changes. The struct is replicated as 159
  flattened leaves; `CrosshairWireLayout` describes them and binds them by position relative to the other player-state
  properties, because leaf names repeat and the export table only lists leaves some player sent. Unsent leaves hold the
  class default object: zero/false, white for the colours, black for the outline colour. Decoded on 12.08 to 13.09.
  Two wire orderings exist and a replay is bound with the one whose names match the most exports of its crosshair block
  (`CrosshairWireLayout.Current` for 12.11 to 13.09, `CrosshairWireLayout.Legacy` for 12.08 and 12.10, where
  `bAllowVertScaling` precedes `LineOffset` in every line section and the sniper dot leaves are
  `bUseCustomCenterDotColor`, `CenterDotSize`, `CenterDotOpacity`, `bDisplayCenterDot`). `CrosshairWireLayout.Inspect`
  reports the chosen ordering and every export inside the block whose name fits no leaf; such a leaf is not bound. The
  count reaches consumers as `CrosshairSettingsUpdate.UnmatchedLeafCount` and `ValorantCrosshairUpdated.UnmatchedLeafCount`
  (`IsPartial` when above zero, sticky per player state), so a patch that inserts or reorders a leaf is reported instead
  of silently losing its value.
- `FieldDescriptor.HandleResolver` and `FieldDescriptor.Assigner` (`ExportGroupDescriptor<T>.AddResolvedField`) let a
  descriptor bind a field by a function of the replay export table and route its value to custom code instead of a CLR
  property. `FieldDescriptor.BindingStateResolver` computes per-replay state when the group is bound and passes it to
  the assigner.

### Fixed

- Damage and temporary-death RPCs before 12.10 decode: `FNetworkedDamageResponseData` had no
  `KillCreditPlayerState`, so every later handle sits one lower. 12.10 and 12.11 are unverified.
- RoundResults uses the 12.11 handle layout from 12.09, where 12.09 and 12.10 replays already send it.

### Breaking changes: separate native parsing and gameplay events

These changes describe the event-project refactor in the current development version.

`ValorantReplayReader`, including `CreateDefault`, now emits only native decoded events: `ActorSpawned`, `ActorClosed`, `ExportGroupReceived`, `RpcReceived`, and `NetGuidExported`. Existing readers still compile, but their sinks no longer receive derived movement, shot, flash, nearsight, or wall events automatically. Consumers that only need native decoding can keep using the core package.

#### Package, assembly, and namespace migration

Consumers of derived events must reference the new `Replay.Valorant.Events` project or its `ValorantReplayParser.Events` package. For source consumers, add a project reference to `src/Replay.Valorant.Events/Replay.Valorant.Events.csproj`. For package consumers, use matching parser and Events package versions from a release containing this refactor; adding the Events package brings in the core parser transitively.

The following public types moved from `Replay.Valorant.dll` to `Replay.Valorant.Events.dll`:

| Types | Previous namespace | New namespace |
| --- | --- | --- |
| `ValorantShot`, `ValorantShotReceived`, `ValorantShotFireMode` | `Replay.Valorant.Combat` | `Replay.Valorant.Events.Combat` |
| `ValorantEquippable`, `ValorantEquippableCategory`, `ValorantEquippableResolver` | `Replay.Valorant.Combat` | `Replay.Valorant.Events.Combat` |
| `RemoteCharacterMovementReceived`, `IRemoteCharacterMovementSink` | `Replay.Valorant.Movement` | `Replay.Valorant.Events.Movement` |
| All flash event records and their enums | `Replay.Valorant.Flashes` | `Replay.Valorant.Events.Flashes` |
| All nearsight event records and their enums | `Replay.Valorant.Nearsights` | `Replay.Valorant.Events.Nearsights` |
| All wall event records and their enums | `Replay.Valorant.Walls` | `Replay.Valorant.Events.Walls` |

Update imports and fully qualified type names, then rebuild dependent assemblies. There are no compatibility aliases or type forwarders. Update reflection lookups and persisted assembly-qualified type names if your application uses them. Native descriptors and wire models, including `MovementMove`, `ComponentDataStream`, `RemoteCharacterUpdateBatch`, and `ReplayPlayContinuousEffectAtLocationParameters`, remain in `Replay.Valorant`; do not replace all `Replay.Valorant.*` imports indiscriminately.

#### Opt into gameplay events

Previously, passing your sink directly to `ValorantReplayReader` also enabled the built-in enrichers:

```csharp
var reader = new ValorantReplayReader(eventSink: sink);
var result = reader.Read(stream);
```

To retain derived events, wrap your existing `IReplayEventSink` with the public `ValorantEventEnricher`:

```csharp
using Replay.Valorant;
using Replay.Valorant.Events;

// sink is your existing IReplayEventSink; stream is positioned at replay start.
var events = new ValorantEventEnricher(sink);
var reader = new ValorantReplayReader(eventSink: events);
var result = reader.Read(stream);
events.Complete();
```

- Create a fresh enricher for each replay. The core reader still supports sequential reuse, but an enricher retains replay-specific state and cannot be reused after completion. Create a new reader with the fresh enricher for the next replay.
- Call `Complete()` only after `Read` returns successfully, including a result with recoverable warnings. It flushes deferred flash, nearsight, and wall events. Do not put it in a `finally` block after a failed parse. Keep the downstream sink open until completion finishes.
- Repeated `Complete()` calls have no effect. Calling `Emit` after completion throws `InvalidOperationException`. Consumer exceptions can also propagate from `Complete()`.
- The enricher forwards native events as well as derived events. Pass the full native stream to it and filter at the downstream sink so correlation receives actor, property, RPC, and GUID updates. Parse profiles must still enable the fields needed by the events you consume.
- Treat events as provisional until both reading and completion succeed. Deferred events can have earlier timestamps than events already delivered. Movement and shot events are now derived when their decoded `RpcReceived` reaches the enricher; do not rely on their former position relative to other native events.

The individual enrichers remain implementation details; `ValorantEventEnricher` is the public entry point. CLI logging and JSON export already opt into it.

#### Native payload and decoder API changes

- Fields decoded with `ObjectNetGuid()` now use `Replay.Models.Net.NetObjectReference` (or its nullable form) instead of `uint`. Read `.NetGuid` for the recorded identifier and `.Path` for the full asset path or subobject name resolved from the GUID cache at decode time. Unknown paths are null; previously emitted values are not updated when a later export supplies a path. For nullable fields, null means absent in the decoded update, while `NetGuid == 0` is a recorded null object reference. Inventory slots and `EquippableStateMachineComponentDescriptor.CurrentState` follow this contract.
- `DamageParameters<T>.EquippableUsed` changed from `ValorantEquippable?` to `NetObjectReference?`. `.EquippableUsed?.NetGuid` still returns the identifier; `.Path` exposes the native resolved path. `Name`, `Category`, and `ClassPath` are no longer populated, even when using `ValorantEventEnricher`. Consumers needing equipment names can use the moved `ValorantEquippableResolver` with their own GUID/path cache.
- `ValorantShot.WaitOnReplicationActor`, `FiringPlayerState`, `FiringState`, `EffectEquippable`, and `EffectContainer` now use `NetObjectReference?`. Access their GUIDs through `.NetGuid`; shot correlation still uses the recorded identifiers.
- Diagnostic object-reference values now use `DecodedFieldValueKind.ObjectReference`, `ObjectReferenceValue`, and `DecodedFieldValue.FromObjectReference`, replacing the former `NetGuid` kind, `NetGuidValue`, and `FromNetGuid`. Damage `EquippableUsed` diagnostics also use this representation instead of an equipment object in `ObjectValue`.
- CLI JSON schema version increased from 8 to 9. Decoded object references in payloads, diagnostics, and shot fields now serialize as `{"net_guid": 123, "path": "..."}`; an unknown path is null. Update consumers that expected a GUID number in those fields.
- `ReplayPlayContinuousEffectAtLocationParameters.CreateShot()` and `EmitDecodedEvents(ref FieldDecodeContext)` were removed, and the descriptor no longer implements `IDecodedPayloadEventEmitter`. Consume its native values from `RpcReceived.Payload`, or consume `ValorantShotReceived` through `ValorantEventEnricher`. Shot mapping is internal to the Events project; there is no public replacement factory on the descriptor.
- Remote-character RPC decoding returns a native `RemoteCharacterUpdateBatch` without emitting `RemoteCharacterMovementReceived` as a decoding side effect. Low-level decoder consumers should read that batch directly or pass its enclosing decoded `RpcReceived` through the enricher. Derived movement still selects the latest decoded move for each update with a known character GUID.

#### Additional native GUID events

`NetGuidExported` in `Replay.Models.Events` exposes `NetGuid`, `Path`, and `OuterNetGuid` along with the event timestamp and packet ID. Update exhaustive event switches, event-count expectations, and packet indexing: frame-level GUID exports have `PacketId == -1`; packet-level exports carry their packet ID.

For offline enrichment, retain GUID exports and preserve the native stream's emission order. Consumers maintaining their own `Replay.Encoding.Net.NetGuidCache` can apply each export with `SetNetGuidPath(export.NetGuid, export.Path, new NetworkGuid(export.OuterNetGuid))`, where `NetworkGuid` is in `Replay.Models.Net`. Reset that cache for each replay. The public enricher maintains its own cache automatically.

## 0.1.0-alpha.2

Changes since the published `0.1.0-alpha.1` package (commit `e6f0a888c9fb12b7d47135acae2ddb5102991ba3`). This is an experimental .NET 10 release with public API changes.

### Added

- Payload transforms for the exact global branches 11.06 through 11.11 and 12.00 through 12.09, plus China 13.05. Unknown branches still fail early; global and China transforms are selected separately.
- Typed inventory slot references, sparse multi-item slot updates, purchase provenance, credits, and gun-request RPC parameters. Inventory/economy profiles retain the relevant identity fields.
- Expanded Cypher descriptors for tripwires, camera/darts, cages, and ultimate actors; corrected tripwire and cage export paths.
- Controllable pawn ownership, possession, ability fuel/resources, ammo, radius, cooldown, armor, Spike pickup/drop/explosion, and ground pickup descriptors. Added Phoenix fire/ultimate and Chamber trap/teleporter ownership descriptors.
- Resolved `EffectContainerPath` on decoded continuous and one-shot effect parameters when the GUID cache already contains the referenced path.

### Fixed

- Unknown `FAresPlayerRoundInfo` layouts fail through the documented `ReplayParseException` contract. Parsing remains strict and stops immediately.
- The Encoding package includes the vrfkit and ValCoach notices and license files; package validation checks their presence.
- Catalog payload-creation regression coverage verifies runtime descriptor types and paths, including descriptors with constructor arguments.

### Migration from 0.1.0-alpha.1

- `AresInventoryDescriptor.ItemSlots` changed from writable `ValorantRawPayload?` to a read-only `IReadOnlyList<uint?>` in `EAresItemSlot` order. Use the named slot properties, `GetItemSlot`, or `GetDecodedItemSlots`. Null means absent from this update; zero clears a reference. Merge updates in the consumer.
- `AresPlayerRoundInfo` now has six positional members: `Index`, nullable `RoundNumber`, and the four nullable credit/loadout values. Update constructors and deconstruction. Use `Index` to merge sparse array entries; `RoundNumber` is the separately replicated value and can be absent.
- `AbilityCooldownComponentDescriptor.CooldownSeconds` and `StartTimeStamp` changed from `float` to `double` to match their 64-bit wire values.
- Cypher actor descriptors now share `GumshoeActorDescriptor`. Ownership references and tripwire `Deployed` flags are nullable; `CageTrapAbilityDescriptor.AttachComponent` is a nullable object GUID instead of raw payload, and projectile `ReplicatedMovement` is `FRepMovement?` instead of an ignored integer. Removed ignored role/seed fields, cage ability `RelativeScale3D`, and projectile `HasStopped`; update consumers that referenced them. Use the corrected descriptor paths or `GumshoePaths` for path filters.
- Inventory and purchase data are raw typed descriptor updates. Merged snapshots, identity joins, and semantic analysis belong to the consumer/analyser. The development-only `ValorantInventoryChanged`, `ValorantInventoryRemoved`, and `ValorantItemPurchaseInfoChanged` events were never in published `alpha.1`; their removal is not a migration break from that package.

### Known limitations

- China 13.05 is covered by recovered payload vectors and branch-selection tests. A complete China replay fixture is not included, so full replay validation remains unverified.
- A supported branch establishes container/transform compatibility, not complete gameplay coverage. The public API remains experimental, and input streams are still buffered in memory.
