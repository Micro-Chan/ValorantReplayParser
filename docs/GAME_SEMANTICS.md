# Game semantics

## Local evidence queries

The API samples the latest observed live pose at or before a time. At an elimination timestamp,
a shot query can still use the victim's final pose while a subsequent state query records death.
A sight query requires a single visible point (head or chest) to be both projected on screen and
unobstructed. The horizontal cone ignores pitch. The overhead reconstruction is omniscient.
See [the API contract](COACH_API.md) for field definitions and limits.

## Equipment and perception

See the [coach event guide](COACH.md) for query semantics. Magazine transfer and reload exit are separate.
Inactivity during reload indicates interruption, including a distinct case after ammunition moved. It cannot
establish whether the player intended to cancel. Treat missing damage, line of sight and sound emission
as independent observations. None establishes a player's intent or awareness.

What replay data *means* in game. Every entry says how sure we are. **Confirmed** = the user checked it in the replay
viewer. **Data** = shown by parser output but not checked by the user. **Unknown** = still open. Never promote an
entry to Confirmed without the user.

## Agents and asset naming

- Internal codenames → display names: `ValorantAgentNames` (src/Replay.Valorant/Descriptors/Agents). Each agent
  descriptor's `<summary>` also names the agent. E.g. BountyHunter = Fade, Smonk = Clove, Gumshoe = Cypher,
  Nox = Vyse, Clay = Raze, Paprika = Hush, Wushu = Jett, Vampire = Reyna, Terra = Waylay, Sarge = Brimstone.
- Ability slots in asset names: `Q`, `E`, `X` (ultimate) and `4` (often the C key), e.g.
  `Pawn_BountyHunter_4_WolfHound` = Fade's Prowler (C). **The asset letter is not always the in-game key**: Raze
  `4_ClusterGrenade` = Paint Shells (E) and `E_Boomba` = Boom Bot (C); Brimstone `4_MapTargetSmoke` = Sky Smoke (E);
  Phoenix `4_Molotov` = Hot Hands (E), `Q_FireballWall` = Blaze (C), `E_FlareCurve` = Curveball (Q); Sova
  `E_DeployDrone` = Owl Drone (C), `4_BoltExplosive` = Shock Bolt (Q), `Q_RevealBolt` = Recon Bolt (E). Keys come from
  `ValorantAbilities`, never from the asset name.
- Map codenames (`/Game/Maps/<Name>`), confirmed by the user: Duality = Bind, Infinity = Abyss, Jam = Lotus,
  Juliett = Sunset, Plummet = Summit (newest map), Rook = Corrode, Triad = Haven.
- `*_PC` = an agent body. `Smonk_PostDeath_PC` = Clove's post-death form.

## Abilities (`Replay.Valorant/Abilities/ValorantAbilities.cs`)

How abilities show up (Data, all ten 13.10 matches):

- Every effect's `SourceObject` is the ability's `Ability_*` class (the held "equippable"), so effects name their ability.
- Each use spawns its own actor (projectile, trap, smoke) with the owner resolved in the same packet: that spawn is
  the cast moment (`ValorantUtilityUsed`). Utility with no effect on anyone is visible this way (trips, cameras, Shear).
- `Ability_*` actors spawn once per half (or per life for passives / Clove's post-death kit), not per use.
- **Replay evidence, 2026-12-15.** Updraft, Lightspeed, Dimensional Drift and Blade Storm expose action states.
  In 1bdffde3 Jett A spends Tailwind at 51.17 s but dashes at 54.38 s. Across 17 files, 436 primes and 337
  dashes. A prime alone is not a dash. Count the first leg of Lightspeed and the first equip of Blade Storm once.
- Reyna's Devour is the shared counter. In 1bdffde3 at 380.58 s Dismiss enters `InvulnOnlyBuff` and the
  Devour amount falls to one. Empress Dismiss at 1044.40 s enters `InvisAndInvulnBuff` without that spend.
  Count Devour from its own action state. Do not treat every counter decrease as a heal.
- Cooldowns can coexist with another available charge. Clove A's Ruse in 1bdffde3 starts a cooldown at
  49.49 s with one charge left. At 163.14 s a temporary charge arrives and the running timer restarts.
  Snapshot values describe recorded resources, not whether targeting or activation would succeed.

Ability names and keys. Hush: names and behaviour stated by the user; the asset-to-ability mapping is Data. Veto: from
launch guides (web). Others: Data (names from general game knowledge), **awaiting the user's check**. No replays yet for
Astra, Breach, Deadlock, Gekko, Harbor, Iso, Killjoy, Miks, Tejo, Viper (not in the lookup).

| Agent | C | Q | E | X |
|---|---|---|---|---|
| Brimstone | Stim Beacon | Incendiary | Sky Smoke | Orbital Strike |
| Chamber | Trademark | Headhunter | Rendezvous | Tour de Force |
| Clove | Pick-Me-Up | Meddle | Ruse | Not Dead Yet |
| Cypher | Trapwire | Cyber Cage | Spycam | Neural Theft |
| Fade | Prowler | Seize | Haunt | Nightfall |
| Hush | Flow (`4_PullBlast`; anchor, Hush is pulled to it) | Flashbulb (`Q_RedirectFlash`, steerable) | Displacement (`E_RedirectPull`, pulls enemies to its centre) | Suspension (`X_FullBendPop`, steerable, levitates) |
| Jett | Cloudburst | Updraft | Tailwind | Blade Storm |
| KAY/O | FLASH/drive | FRAG/ment | ZERO/point | NULL/cmd |
| Neon | Fast Lane | Relay Bolt | High Gear | Overdrive |
| Omen | Shrouded Step (`E_ShortTeleport`) | Paranoia | Dark Cover (`4_Smoke`) | From the Shadows |
| Phoenix | Blaze | Curveball | Hot Hands | Run It Back |
| Raze | Boom Bot | Blast Pack | Paint Shells | Showstopper |
| Reyna | Leer | Devour | Dismiss | Empress |
| Sage | Barrier Orb (`E_Wall`) | Slow Orb (`4_SlowField`) | Healing Orb (`Q_Heal`) | Resurrection |
| Skye | Regrowth | Trailblazer | Guiding Light | Seekers |
| Sova | Owl Drone | Shock Bolt | Recon Bolt | Hunter's Fury |
| Veto | Crosscut (`4_UsableTP`) | Chokehold (`Q_SeizeTrap`) | Interceptor (`E_RadEater`) | Evolution |
| Vyse | Razorvine | Shear | Arc Rose | Steel Garden |
| Waylay | Saturate | Lightspeed | Refract | Convergent Paths |
| Yoru | Fakeout | Blindside | Gatecrash | Dimensional Drift |

Object meanings worth knowing (Data unless stated):

| Object | Meaning | Status |
|---|---|---|
| `GameObject_Smonk_NewSmoke` | One Ruse smoke cloud (15 s) | Data |
| `GameObject_Smonk_NewSmoke_PDS` | Ruse smoke cast after Clove died (7 s); 8940f8ca R1: Clove B dies 1:34, smoke 1:29 | Data |
| `Ability_Smonk_E_PostDeath` etc. | Clove's post-death kit, spawned on every Clove death; not a cast | Data |
| `GameObject_Gumshoe_4_TripWire` + `_SecondWire` | One Trapwire (two anchors); often placed in the buy phase | Data |
| `Projectile_Gumshoe_Q_CageTrap` → `Zone_Gumshoe_Q_Cage` | Cage thrown → cage activated (7 s) | Data |
| `GameObject_Gumshoe_Q_CageTrap` | A placed cage waiting to be activated (8940f8ca R5 7:20 → zone 7:31, R10 14:28 → 15:20) | Confirmed |
| `GameObject_Nox_WallTrap` → `GameObject_Nox_Wall` | Shear placed (often in buy) → wall raised | Data |
| `Projectile_Nox_BarbedWire` → `GameObject_Nox_BarbedWire` → `Patch_Nox_BarbedWire` | Razorvine thrown → nest waiting → vines activated. Destroyed before activation = no patch (8940f8ca R2 2:39, 2:42 shot by Hush A) | Data (behaviour Confirmed) |
| `GameObject_Nox_StealthingTrap_Flash_2` | Arc Rose. Placed in the buy phase → appears at barrier drop. Gone = destroyed (8940f8ca R3 3:25, destroyed while flashing) | Confirmed (R3) |
| `GameObject_Guide_4_Heal_AOE` | Skye Regrowth left click (the heal). It also spawns in the buy phase, where Regrowth cannot be used and nothing happens (2d6adab6 R3 3:29 Skye B; R19 26:35 Skye A) | Confirmed |
| `GameObject_Vampire_Q_Heal_HealPool_High` | Reyna soul orb after a kill | Data |
| `GameObject_Vampire_Q_Heal_HealPool_AutoActivate` | Orb from a kill during Empress (8940f8ca R12 19:27, R17 27:19) | Data |
| `Path_BountyHunter_Trail` | Trail left by an enemy revealed by Fade | Data |

## Gameplay effects (buffs/debuffs)

| Effect | Meaning | Status |
|---|---|---|
| `Buff_Assist_<Category>` | Target is inside enemy utility and assist-eligible: a kill on them credits the utility owner | Confirmed (Jett/Raze/Fade in Clove smoke, 8940f8ca R1) |
| `Buff_AssistTail_<Category>` | Grace window after leaving the utility; kills still credit the owner. Smoke = 2.0 s (158/158) | Confirmed |
| Assist effects end when the utility expires too ("left" = left or it ran out) | | Data (R4 smoke end) |
| Assist effects also land on teammates of the caster (e.g. Hush in her own Clove's smoke) | | Data |
| `Buff_Assist_Heal` on an ally healed by Skye Regrowth: the ally's kill credits Skye (2d6adab6 R19 26:36 heal, 26:38 Clove A kill, Skye A assist via Regrowth) | | Confirmed |
| Assist effects land on non-player actors (Prowler, Boom Bot); Prowler kills never give assists | | Confirmed |
| `BombInteractionBuff` | Holding the spike plant key. 4.0 s = full plant. Shorter = released by the player, or cut off by the round transition | Confirmed |
| Many ~0.1 s plant taps in a row (R18 Hush) | Spam-tapping for fun/trolling after the round is decided; no tactical meaning | Confirmed |
| `Buff_InteractionFreeze` | Interact key held (`ValorantGameplayEffectKind.Interaction`). After a plant, by the defending team = defusing (8940f8ca R12 Cypher A taps 19:40, 19:41, full defuse from 19:45) | Confirmed (defuse) |
| `Buff_InteractionFreeze` of 2.0 s | Taking an ult orb (`ValorantUltOrbTaken`): every 2.0 s hold ends within 0.3 s of an `UltPointOrb` actor closing (44/44 in 3 matches); orbs nobody takes close at round end | Confirmed (2 s = orb pickup time in game) |
| `Debuff_GrievousWounds` | On every damage instance, 2 s, instigator = shooter, source = weapon: heal block after taking damage (ends early on death): players cannot heal through damage, which would change time-to-kill | Confirmed by the user |
| `Buff_BountyHunter_E_LoSReveal` + `Buff_Global_MapRevealed` + `Buff_BountyHunter_E_LeaveTrail` | Fade Haunt reveal + trail (trail ends early when the target dies) | Confirmed (R1 Raze) |
| `Buff_BountyHunter_4_NearSight` | Fade Prowler nearsight | Confirmed (R1) |
| `Buff_Smonk_4_TempHealth`, `Buff_Smonk_C_Haste`, `Buff_Overheal_*` via `Ability_Smonk_BFArmor_Reactive` | Clove Pick-Me-Up: temp health 9 s, haste 3 s | Confirmed (R2, R3) |
| `Buff_Vampire_4_NearsightAOE_NearSight_Infinite` | Reyna Leer nearsight; ends when the Leer is destroyed | Confirmed (R3: Raze 40 + Vyse 35 damage destroyed it) |
| `Debuff_Nox_BarbedWire` | Vyse Razorvine slow; affects teammates' utility too (Raze Boom Bot) | Confirmed (R1) |
| Everything in `ValorantEffects` (`src/Replay.Valorant/Abilities/ValorantEffects.cs`) | Confirmed meaning + category; see below | Confirmed |
| Everything else | See `ValorantGameplayEffectKind.Other`; being tagged with the user in docs/EFFECT_TAGGING.md | Unknown |

### Confirmed in the effect worklist, replay 1 (2d6adab6, Bind)

The code catalog is `ValorantEffects`; these are the user's explanations behind it.

| Effect | Meaning |
|---|---|
| `Buff_Global_Concuss` | Standard stun/concuss: Neon Relay Bolt, Hush Displacement (pulling enemies into each other or a wall), Skye dog pounce |
| `Buff_Global_PossessingOtherActor` | Controlling a remote actor: Cypher camera, Sova drone, Skye dog (also Gekko ult, no replay) |
| `Buff_Global_NoAllyDamage`, `Buff_CannotPickupWeapons` | Properties of utility actors (Prowler, Boom Bot, camera, trips, dog); the latter prevents the old Cypher-camera pistol bug |
| `Buff_Global_BlockUsables` | Hush Flow: the sub-second forced pull; she can cast Flashbulb/Displacement again while still flying |
| `Buff_Overheal_Overhealing` / `_Sustain` | Overheal being applied / held at its maximum (normally 50, less if damaged while applying or if Devour first healed health) before draining |
| `Buff_Overheal_Healing` | Reyna Devour/Empress heal: health first up to 100, the rest becomes overheal |
| `Buff_TeleportSickness` | Just used a Bind teleporter (17/17, all with a teleporter source; 2d6adab6 R2 3:16 Reyna A teleported as the spike went off) |
| `Buff_DelayDeathUltPointReward` | **Clove only** (499/499): her death gives its ult point late, so she cannot die at max−1 and ult at once |
| `Buff_Smonk_X_ReactiveRes_PreventTeamWipe` | Clove has her ult ready: her team is not counted as wiped while it can still be used |
| `Buff_Smonk_X_ReactiveRes_Start` → `_GhostForm` → `Buff_Smonk_C_SpeedStim_NoVisuals` | Not Dead Yet: cast animation → ghost form → 2 s haste to reposition (ends early if X is pressed again) |
| `Buff_Smonk_X_FightingStateTracker` | Clove back in her body (~0.6 s after ghost form ends) with 10 s to get a kill or damage assist. Ends on success, on death, or at 10.0 s (data, all 11 matches). Clove counts as alive again from here (the server already marks her alive at the cast: `MulticastSectionLifeChange`) |
| `Buff_Smonk_X_SuccessStateTracker` | Not Dead Yet succeeded; starts the moment the fighting tracker ends |
| `Buff_Vampire_X_Frenzy` | Empress: faster fire rate and reload, heal on kill, invisible Dismiss |
| `Buff_Vampire_E_Escaped_InvisAndInvuln` | Dismiss during Empress: invisible and invulnerable |
| `Buff_GumShoe_4_Chained` | Hit a Cypher Trapwire: tethered, momentum killed |
| `Buff_Gumshoe_TripWire_Zapped` | ~0.7 s after the tether: zap, slowed and revealed for 1 s; the trip rearms ~2 s later |
| `Buff_Clay_E_IncreasedTagging` / `Buff_Clay_E_Expired` | Boom Bot slowed more by bullets / timed out rather than shot |
| `CanSeeHealthBuff` | Skye holds a Regrowth charge (starts when she buys it; sees ally health) |
| `Buff_Guide_4_Heal` | Healed by Skye Regrowth |
| Trailblazer: `_SpeedBoost`, `_ScoutConstantNearsight` | Dog is much faster than a player but nearsighted (vs Sova drone) |
| Trailblazer: `_TurnRate` | Left-click pounce: the dog lunges and cannot turn. 20 pounces of 32 dogs |
| Trailblazer: `Buff_Guide_Q_PostHit` | The pounce landed; the dog closes ≤0.1 s later and a concuss follows on a hit (data) |
| Trailblazer: `_BlockJump` | On the dog, 0.1 s right after it deploys and as a pounce lands (data; not on Skye) |
| Trailblazer: `_MovementDelay` | On Skye for 0.2 s as the dog ends and control returns to her (data) |
| Seekers: `_Pack_Invisible` | Seeker hidden while far from its target |
| Seekers: `_MovementSlow`, `_DashSlow`, `_Pack_Nearsight` | Seeker hit: slowed 5 s, shorter dashes 1 s, nearsighted 3 s |
| `Buff_Guide_X_Pack_SpeedBoost` | Seeker speeding up on line of sight to an enemy (confirmed in round 2) |

### Confirmed in the effect worklist, replay 2 (23658ed5, Haven)

| Effect | Meaning |
|---|---|
| `CanPickupBombBuff` | Attackers may pick up the spike (defenders cannot) |
| `Buff_HealsFromAllyFlames` | Phoenix only heals from his own fire; on him all round |
| `Buff_Phoenix_4_/Q_HealingFire_Production` | Phoenix healing in his own Hot Hands / Blaze: 8 s, up to ~50 HP, no overheal |
| `Buff_Phoenix_4_/Q_FireDamage_NewMolotov` | Burning in Hot Hands / Blaze (category `DamageOverTime`) |
| `Buff_Phoenix_X_Death_Production`, `_SelfRes_Production`, `Buff_PreventFiring` | Phoenix died during Run It Back: forced animation returning him to the marker, cannot fire |
| `Buff_Hunter_BoltParent_BoltCharge` | Sova charging a Recon/Shock Bolt: one per dart (387 charges vs 373 bolts; the extra are cancelled), ends as it fires. Whether the hold time gives the 0/1/2 charge bars is parked: holds spread evenly from 0.1 to ~1.5 s with no clusters (13.11 replays) |
| `Buff_Hunter_E_DroneTurnRate` | Owl Drone turn rate |
| `Buff_Hunter_E_Drone_MinimapBlind` | 0.1 s as control passes to the drone; does **not** hide the minimap |
| `Buff_Hunter_E_LockedOn` | Tagged by the Owl Drone dart (revealed 3 s) |
| `Buff_Hunter_X_Ability_LaserMultiCharge_Equipped` / `_LaserCharge` / `Buff_Hunter_Ult_Revealed` | Hunter's Fury equipped / charging a blast / hit and revealed |
| `Buff_Global_CriticalDanger_Infinite` | Danger warning on screen: standing in an ult's path (Sova ult hits allies and enemies alike; Brimstone ult too) |
| `Buff_Global_MapRevealed` | Revealed on the enemy minimap |
| `Buff_Deadeye_E_PreventMovementAndUsing` | Chamber Rendezvous teleport |
| `Debuff_Deadeye_SuppressionSlow` | Chamber Trademark slow; also on bodies of players killed by Tour de Force |
| `Debuff_Disabled_OwnerDead` | Utility disabled because its owner died: Cypher cameras (58) and Veto Interceptor (2); never trips |
| `Buff_Wraith_Q_NearsightMissile_Nearsight` | Nearsighted by Omen Paranoia |
| `Buff_Wraith_E_ShortTeleport_Start` | Omen Shrouded Step teleport |
| `Buff_Global_UsingMap` | Map-targeting an ability (Omen From the Shadows); likely the same for the other tablets (`ValorantTabletUsed` now gives the tablet directly) |
| `Buff_Wraith_X_GlobalTeleport_ArrivingOrDeparting` / `_CancelForm` | From the Shadows: location chosen and teleport begun / shade form that can be cancelled |
| `Buff_Wraith_X_GlobalTeleport_Skydome_Ally` | From the Shadows cue for allies (sound only; no screen effect) |
| `Buff_Wraith_X_GlobalTeleport_Skydome_Enemy` | From the Shadows warning for enemies, 6 s: once the teleport starts their minimap is hidden for about 6 s (confirmed) |
| `JumpLandSlowGameplayBuff` | Brief slow after taking fall damage |
| `Buff_Paprika_X_BigLevitate` | Suspended by Hush Suspension |

### Confirmed in the effect worklist round 2, replay 1 (d7a4a708, Breeze custom game)

The user's friend swapped agents with admin cheats while the user played Cypher, Sage and Yoru. Labels and categories
are in `ValorantEffects`; new categories `Decay`, `Vulnerable`, `Suppressed`, `Deafened`, `Displaced`.

**Ability names (all 40 checked).** As in `ValorantAbilities`, except Miks: **C M-Pulse** (equip, throw a bot that
pulses three times; concuss mode by default, right click swaps to heal mode; both modes hit allies and enemies, so it
can heal enemies), **Q Harmonize** (on Miks, or on an ally, which buffs the ally *and* Miks: haste and combat stim),
**E Waveform** (smoke), **X Bassquake** (equip, left click: a cone in front of Miks; after the cast Miks claps and
everyone in the cone, allies too, is pushed away from Miks in the direction he looks, slowed and deafened). Astra's
fake smoke is **Dissipate**: recalling a star with F leaves a fake smoke; E makes a real Nebula. Deadlock's Barrier
Mesh really was used once.

**Vision-blocking walls (user, 2026-12-05).** Phoenix's **Blaze** is a steerable wall like Harbor's High Tide, only
shorter: its shape is a path the player curves while casting, not a fixed line. Deadlock's **Barrier Mesh does not
block vision**, so it never cuts a sightline or view cone. Blaze is modelled (2026-12-05): it stands **8 s** (wiki;
the replay's Blaze healing buff also lasts 8.0 s) after its last segment, 13.7–20 m long in 1bdffde3 (wiki: up to
~21 m), built in ~0.5 s. Confirmed by the user in the viewer (2026-12-05): 1bdffde3 R3 0:41.4, Phoenix B's Blaze
runs straight from A Art to A Cave as parsed; the two points ~4 m higher are where it goes over a box (segment
heights follow what the wall runs over). **Blaze and High Tide follow set durations; the caster dying does not drop
them early** (user, 2026-12-05). High Tide stands 15 s after its last point; Viper's Toxic Screen goes up 1.0 s after
she switches it on and stops blocking 1.8 s after she switches it off (game files; matches the assist effects in
d7a4a708 R17 to 0.2 s). Confirmed by the user in the viewer (2026-12-06): d7a4a708 R11 High Tide path (loop, with a
break) and R17 Toxic Screen switch times. Still to model as sight blockers: Astra Cosmic Divide, Sage Barrier Orb (the physical-wall
enricher already has its ends), Neon Fast Lane.

| Effect | Meaning |
|---|---|
| `Buff_Smonk_Q_Decay` | Clove Meddle decay |
| `Buff_Smonk_PostDeathAttributes`, `Buff_Smonk_X_ReactiveRes_InDeathCastWindow`, `Buff_Resurrect_OneFrameDurationInvincible` | Clove's dead form / window to cast Not Dead Yet after dying / one-frame invincibility on a revive. Irrelevant: Clove is untouchable for almost all of her ult until she leaves ghost form |
| `Buff_Global_Danger_Infinite` | Danger warning while inside Astra's Gravity Well pull area; ends when the well ends or the player escapes the pull (Nightfall, GravNet and Sonic Sensor give it too: confirmed, many abilities warn) |
| `Debuff_Rift_4_Blackhole_JumpReduction` | Gravity Well pull: jump reduced so you cannot just jump out |
| `Buff_Rift_4_Blackhole_Fragile` | Gravity Well end: everyone inside is vulnerable |
| `Buff_Rift_HasEquippedTargetingForm`, `Buff_Rift_X_InvisAndIntangible`, `_WorldTargeting_BlockJumpAndCrouch` | Astral Form bookkeeping: the astral form cannot be seen or shot; irrelevant |
| `Buff_Breach_E_Fissure_Charging` | Charging Fault Line |
| `Buff_Global_SitewideUlt_Cast` | Casting Rolling Thunder / Reckoning |
| `Buff_Breach_X_Knockup` | Rolling Thunder: knocked up and stunned |
| `Buff_Cable_4_Netted` | Caught by GravNet: forced crouch, much slower, jump reduced, until removed |
| `Buff_RemoveObject` | Removing something stuck on you: a GravNet net, or an enemy pulling out Cypher's Spycam dart (confirmed: 1bdffde3 R15 22:42 Hush A after the user's dart) |
| `Buff_Cable_Q_Concuss_VO_Trigger` | Sonic Sensor tripped; the concuss itself is `Buff_Global_Concuss` (starts together), so this is probably the voice-line trigger |
| `Buff_InCageGhost` (+ `_Blinded`, `_Hide1P`, `_Invis`) | Annihilation cocoon: pulled along the line, cannot see, body hidden. Also catches Yoru's Fakeout clone |
| `Buff_InCageGhost_PreventEquippableDrops` | Cocooned players drop nothing: no guns, **no spike** |
| `Buff_Stealth_4_DecoyBuffs` | On the Fakeout clone as it is placed; meaning unknown, irrelevant |
| `Buff_Stealth_Cloaked` → `_FullCloak` / `_Invulnerable`, `_X_BlockEquip`, `BombInteractionBlockEquipping` | Dimensional Drift: unseen; after 1 s with the mask on, fully invisible and cannot be shot; no weapons, no spike |
| `Buff_PreventUsing` | End lag after Gatecrash or Dimensional Drift: no abilities or items |
| `Buff_Stealth_Beacon` / `_BeaconCloak` | On the Gatecrash tether / tether hidden |
| Harbor `Buff_Mage_4_SplashGrenade_Nearsight`, `Debuff_Mage_Slow`, `Debuff_Mage_Q_Slow`, `_Slow_Child_Infinite`, `Buff_Mage_X_NearsightStrike` | Storm Surge nearsight + slow; High Tide crossing slow; in Harbor's water; hit by a Reckoning strike: nearsighted (confirmed, not a stun) |
| Iso `Buff_Sequoia_E_WreckingBall` / `_E_Invulnerability` | Double Tap active / shield up |
| Iso `Buff_Sequoia_Q_Fragile` + `Debuff_Suppression` | Undercut: vulnerable and suppressed |
| Iso `Buff_Sequoia_X_TeleportToArena` / `_PersistentArenaBuff` | Pulled into / inside the Kill Contract arena |
| Miks `Buff_Iris_X_SonicWave_Cast`, `_Deafen`, `_Slow`, `_Deafen_AssistTail` | Bassquake cast; deafened and slowed 8 s; assist window (unchecked: assists need a third player) |
| Miks `Buff_Thumper_HealOverTime` | Healed by M-Pulse in heal mode |
| Miks `Buff_Iris_Harmonize_Empower` | Harmonize: haste and combat stim |
| Miks `Buff_Iris_E_Assist_Smoke` | Inside Waveform |
| Sage `Buff_Thorne_Q_SelfHeal_v2` / `_AllyHeal_v2`, `Debuff_Thorne_SlowField` | Healing Orb on herself / an ally; Slow Orb |
| Sage `Buff_Thorne_X_ResurrectingPlayer_Production` / `_Invulnerability_Production` | Being resurrected / invulnerable 2 s after |
| Tejo `Buff_Cashew_4_Spider_*`, `Buff_Spider_DroneLock`, `Buff_Global_NoSelfDamage` | Stealth Drone deploy, forming, hidden, fast, locked while pulsing, cannot hurt Tejo |
| Tejo `Buff_Cashew_Q_Spider_MovementDelay` | Tejo's end lag as control returns from the drone (destroyed or pulsed) |
| Tejo `Buff_Cashew_4_Suppression` | Stealth Drone pulse: suppressed and revealed |
| Veto `Buff_Pine_Q_Deafen` / `_Q_Decay` | Chokehold: deafened and decayed |
| Veto `Buff_Pine_4_Immobile` | Crosscut teleport |
| Veto `Buff_Pine_Radeater_HadUtilDestroyed` | Interceptor destroyed this player's utility |
| Veto `Buff_Global_Stim`, `Buff_Pine_X_SelfBuff_Immunity`, `_SelfBuffHoTVers` | Evolution: combat stim, immune to utility, healing over time |
| Viper `Buff_Global_SmokeNearsight` + `Buff_Pandemic_Nearsight` | Nearsighted inside Poison Cloud |
| Viper `Buff_Pandemic_Q_AcidDamage`, `_Acid_Fragile`, `_Acid_Fragile_Tail` | Snake Bite: damage, vulnerable, vulnerable for 2 s after leaving |
| Viper `Buff_Pandemic_Decay` | Decay in Viper's gas (Toxic Screen, Poison Cloud) |
| Viper `Buff_Pandemic_X_Casting_Fast`, `_X_Nearsight_Vision`, `_X_Smokesite_MinimapVisionDisable` | Casting Viper's Pit; Viper's own vision in her pit; enemy minimap disabled inside it |

### Confirmed in the effect worklist round 2, replay 2 (84e3c0a1, Bind)

| Effect | Meaning |
|---|---|
| `Buff_Gumshoe_RecentlyRevealed` | Tagged by Cypher's Spycam dart: revealed in pulses |
| `Buff_Stealth_E_Teleport_Start` / `Buff_Stealth_E_Expired` | Yoru Gatecrash teleport / tether expired |
| `Buff_Global_BlockAscenderAndSpikeUse` | During a dash (Jett Tailwind): no ropes, no spike |
| `SmokeBombCastingBuff` / `Buff_Wushu_4_SmokeNearsight` | Guiding a smoke while holding the key (Cloudburst, Suspension) / nearsighted inside Cloudburst |
| `Buff_BountyHunter_4_IncreasedTagging` | Prowler slowed more by bullets |
| `Buff_BountyHunter_4_Wolf_SpeedBoostUntrailed` | Prowler speeds up on **seeing an enemy**, not from following a trail |
| `Buff_BountyHunter_Q_Paranoia_TetherGrenade` + `_Q_Decay` | Held by Seize (deafened) and decayed |
| `Buff_BountyHunter_Deafen`, `_X_Decay`, `_X_LeaveTrail` | Nightfall: deafened, decayed, leaving a trail (8 s) |
| `Buff_Aggrobot_GoopFlash` / `_AssistTail_Blind` | Blinded by Dizzy. Like other flashes, the blind itself is not an effect: these are the game's assist markers (eligible 2 s → grace window 3 s, the same pattern as Hush's Flashbulb `Buff_Assist_BlindLong` → `Buff_AssistTail_Blind` on Gekko at 2:05), so they classify as `AssistEligible` / `AssistGraceWindow` [Blind]; the user's reading. Miks's `Buff_Iris_E_Assist_Smoke` and `_SonicWave_Deafen_AssistTail` likewise |
| `Buff_Aggrobot_SeekerActive` | Wingman thrown forward. A Wingman sent to defuse is assumed to behave like a plant send (no example yet). **Not** on a Wingman sent to plant: in 84e3c0a1 all 8 thrown Wingmen have it and none of the 5 sent to plant (10:35, 12:14, 13:48, 15:19, 18:13, each followed by `SPIKE PLANTED by Gekko B's Wingman`); the user confirmed the 12:14 send. A Wingman use without it is a plant (or defuse) send |
| `Buff_Aggrobot_Patch_Damage` | Burning in Mosh Pit |
| `Buff_Aggrobot_X_Shark_Deploy`, `Buff_RollyPolly`, `Buff_RollyPolly_SharkDive`, `Buff_Aggrobot_X_RollyDetain` | Thrash: Gekko deploying it, being controlled, lunging, target detained |
| `Buff_PlasmaArmor_Regening` | Regen Shield regenerating |
| `Buff_MG_FiringRate` | Machine gun (Ares/Odin) fire rate ramping up while firing |

### Confirmed in the effect worklist round 2, replays 3–6 (441b7788, 1bdffde3, d34d9146, 323cb5b5)

| Effect | Meaning |
|---|---|
| `Buff_Killjoy_Q_Alarmbot_Stealth` | Alarmbot hidden until an enemy comes close |
| `Debuff_Disabled_Range` | Killjoy's utility disabled: she is out of range |
| `Buff_Killjoy_E_Turret_TookDamageRecently` | Shot by the Turret: slowed |
| `Buff_Killjoy_X_Cast` | Lockdown placing animation, 0.6 s |
| `Buff_Killjoy_4_BeeDamage` | Burning in Nanoswarm |
| `Buff_Vampire_E_Escaped_InvulnOnly` | Dismiss outside Empress: invulnerable only |
| `BuffSilentDrop` | Silent landing: Hush slid down the drop slide on Summit B site and stuck to it (1bdffde3 R6) |
| `Buff_BountyHunter_4_Wolf_SpeedBoost` | Prowler running faster along a trail (`_SpeedBoostUntrailed` is the boost on seeing an enemy) |
| `Buff_Guide_X_Pack_SpeedBoost` | Seeker speeding up once it has line of sight to an enemy |
| `Buff_Emote_ActiveEmote` | Weapon-skin finisher emote; irrelevant |
| `Debuff_RopeAscender` | On a rope |

Replays 3–8 of the worklist were recorded on an older patch and can no longer be watched; their effects stay open
until they come up again in new replays.

## Scoreboard

Subobjects of each `BombPlayerState`: `BasicCombatStatsComponent` (`AggregateKills`, `AggregateDeaths`,
`AggregateAssists`) and `PlayerScoreComponent` (`Score`; ACS = score ÷ rounds) → `ValorantScoreboardUpdated`.
Checked against the parser's own kill events: **150/150 player lines match** in all 15 local matches once the game's
rules below are applied. ACS confirmed by the user against the end screen (441b7788: Hush 280, Killjoy 148).

- **Spike detonation deaths do not count as deaths.** They arrive as a self-kill with no kill credit at `spike 0:00.0`
  (timeline: `KILL  spike detonation killed X`).
- **Other self-inflicted deaths do count**, including Not Dead Yet expiring (Clove dies when the 10 s run out).
- **Kill credit** (`ValorantKill.KillCreditPlayerStateNetGuid`) can name an enemy for a self-inflicted death after
  enemy damage; the scoreboard gives that enemy the kill (6ff3b838 R8 Chamber B → Sova A, R13 Clove B → Clove A).
- Kills by a player's utility (Skye's Trailblazer dog) count for the player.

## Ult points

`BombPlayerState.NumUltimatePoints` is the game's own count → `ValorantUltPointsChanged` with a cause. Every change in
16 matches gets a cause (0 unknown). d7a4a708 is not a normal match: points jump straight to full again and again.

| Cause | Points | Status |
|---|---|---|
| Kill (to the credited player) | +1 | Confirmed |
| Death credited to an opponent | +1 | Confirmed |
| Self-inflicted death with no enemy credit (fall, own utility, spike) | none | Confirmed |
| Ult orb taken | +1 | Confirmed |
| Spike planted / defused | +1 to the planter / defuser | Confirmed |
| Kill while the killer's ult is active (Sova Hunter's Fury, Raze Showstopper) | none: an active ult stays at max charge until it is used up | Confirmed |
| Clove's death | +1 at the **next round's start**, not at death (`Buff_DelayDeathUltPointReward`) | Data |
| Clove after Not Dead Yet | still gains: her kills give points, a second death gives its point at the next round start | Confirmed (441b7788 R8: Clove A ults 11:14, kills Sova B 11:18 → 1, dies to Killjoy B → starts R9 with 2) |
| Ult used | points → 0 | Data |
| Half-time (round 13 start) | everyone → 0 | Data |
| Each overtime round start | everyone set to ult cost − 3 (cost 7 → 4, cost 8 → 5), up or down | Confirmed |

Overtime is taken to be every round after 24 (competitive rules).

## Map objects

Objects placed in the level (not spawned) arrive as static actors with no class, only a level actor name
(`ValorantActorRef.IsMapObject`, `ClassName` = that name). Names are stable per map across 13.10 and 13.11. Display
names live in `ValorantMapObjects` (`src/Replay.Valorant/Maps/`). The game never flags a break as a kill: the
breaking hit is the one whose health removed is capped below the damage dealt (`ValorantMapObjectBroken`).

| Map | Level actor | Meaning | Status |
|---|---|---|---|
| Haven | `RespawningWallPlate2_2` | Garage left door panel (left from outside). Blocks wallbangs until broken; 400 HP; back every round | Confirmed (441b7788 R1 0:50 Reyna B Bandit 39 dmg; R7 9:41 Hush A breaks it) |
| Haven | `RespawningWallPlate_7` | Garage right door panel | Confirmed (441b7788 R7 9:36 Killjoy B) |
| Haven | `RespawningWallPlate_3` | Mid Window panel (added in 12.00 against spawn wallbangs) | Confirmed (441b7788 R8 11:07 Hush A through a Reyna Leer) |
| Summit | `RespawningPlummetShootable3_UAID_2C58…` (125 HP) | Mid wall switch. Shot out = broken for the round; the Mid wall drops and stays closed until the next round | Confirmed (1bdffde3 R1 0:51 Clove A) |
| Summit | `RespawningPlummetShootable3_UAID_6C0B…` | B wall switch | Confirmed (1bdffde3 R1 0:58, R3 4:28 Reyna B) |
| Summit | `RespawningPlummetShootable_UAID_2C58…` | A wall switch | Confirmed (1bdffde3 R3 4:42 Phoenix B) |
| Summit | `DescentBox_v5/v9/v12` | The droppable walls; never take damage | Data |
| Abyss | `RespawningWallPlate_2` (120 HP) | A Heaven vent door (the closer one) | Confirmed (323cb5b5 R2 2:27 Omen A) |
| Abyss | `RespawningWallPlate2` (120 HP) | Catwalk vent door | Confirmed (323cb5b5 R2 2:32 Omen A, from inside the vent) |
| Lotus | `RespawningWallPlate_2` (400 HP), `Switch_HiddenTemple*` | Breakable wall; rotating door switches. Locations unconfirmed (13.10 only) | Data |
| Sunset | `WindowShieldA3` (500 HP), `Switch_BlackMarket*` | Breakable shield; door switch. Unconfirmed (13.10 only) | Data |
| Bind | `TimedDoorEvac_822` | B Short teleporter door: opens when a player or object is near, takes no damage, can be wallbanged | Confirmed (d34d9146) |
| Bind | `TimedDoorEvac3` | A Showers door (same behaviour) | Confirmed (d34d9146 R18 27:16 Clove B) |

- Killjoy Nanoswarm hits a panel for 0.5 per tick while players take 1 per tick: half damage to objects (441b7788 R15
  21:16–21:21, 225 ticks on the Garage left door panel; Killjoy equips 21:14, throws and triggers 21:15). Confirmed.
- The spike explosion deals 2497.5 to every map object in range; indestructible ones take 0.

## Game rules the user has stated

- Damage assist: ≥50 damage to the victim, **or** 10–49 damage if the victim dies within 3 s of it.
- Clove Pick-Me-Up becomes usable for a window after Clove gets a kill **or an assist** (damage assists count).
- Friendly damage from utility is reduced by a ratio (measure it from damage events rather than assume ~30%).
- Most abilities cannot be used during the buy phase. Clove can open her tablet in the buy phase but cannot confirm.
- Taking an ult orb is a 2 s interact hold. Releasing just before it completes leaves a ~2.0 s hold with no orb taken
  (fddf5e34 R2 2:28: Vyse B let go to shoot), so an orb pickup needs the orb actor to close, not just the hold length.
- Round clock: 1:40 from barrier drop; spike timer 0:45 after plant. Plant takes 4 s.
- Defuse has two stages: holding 3.5 s saves 50%; from then on 3.5 s more finishes it (7 s from zero). Taps can be any
  length; releasing the key draws the weapon after a short delay.
- Cypher Cyber Cage and Vyse Razorvine are placed, then activated at any later point. Cages are not destructible;
  Razorvine is.
- Vyse Arc Rose stays after flashing; the flash then has a 20 s cooldown. Picking the rose up does not reset that
  cooldown. If the rose is destroyed at any point, the cooldown becomes 45 s.
- Flashes (user, 2026-12-06; the replay data agrees, REVERSE_ENGINEERING_NOTES "Flash blind time"): how long a flash
  blinds depends on where it pops relative to the player's view. In view: the full blind. Popping right behind them:
  barely anything. Out of view: 0 s. A flash that pops behind a wall or corner edge (e.g. a Curveball popping just
  before the player peeks the edge) does not flash them at all: no flash hit, not a 0 s hit. Viper has no nearsight
  projectile: her smoke orb, once activated, nearsights players inside it.
- Flash outcomes in the round summary: `blinded <s>` when the game gave at least 0.1 s of blind, `turned away` below
  that (the game still sends the hit and its blind assist marker, so a marker alone does not mean the flash worked).
  The thrower turning away from their own flash is left out; the thrower blinding themselves is kept. Confirmed by
  the user on three 84e3c0a1 flashes (2026-12-08; PROJECT_STATUS open question 12).

## Round signals

**Observed spike interactions (2026-12-15).** The game's checkpoint signal is authoritative. In 2d6adab6
R3 Hush A starts at replay 4:44.913, saves half at 4:48.390 (reported progress 3.469 s), then dies at
4:50.070. Reyna A starts from half at 4:51.321 and finishes at 4:54.821. In R2 two short defuse attempts
end before the spike explodes. A generic interaction after planting does not identify a defuse.
In 84e3c0a1 R7 Gekko B hands the spike to Wingman at 10:35.537. Wingman starts planting at 10:37.641
and completes at 10:41.641. The handoff is a drop and pickup on one tick. The item removal when the
plant succeeds is not a new loose spike.

| Signal | Meaning | Status |
|---|---|---|
| `ClientResetRound` | Buy phase starts | Data |
| `ClientBuyPhaseEnd` | Barriers drop; clock = 1:40 − (t − this) | Confirmed (clock matched the viewer) |
| `MulticastEndRound` | Round transition, **~6–7 s after** the round was decided | Confirmed (R3: kill 4:30, signal 4:36) |
| `BombGameState.RoundResults` entry | **The round is decided** (`ValorantRoundDecided`): arrives within ~0.5 s of the winning kill / defuse / detonation, with winner name (Blue/Red), winning side and outcome | Data (441b7788: R1 last kill 1:29 → 1:29.8, R2 defuse 2:57 → 2:57.7, R3 last kill 4:21 → 4:21.5) |
| Surrender | Every remaining round is recorded at once as won by surrender (13.01 fixture clips) | Data |

## Teams

`BombPlayerState.AssignedTeamState` → `BaseTeamState` actor (`InitialRole`, `TeamRole`, `Wins`, `Points`,
`LoadoutValue`, `AverageLoadoutValue`). Timeline letters: **A = started on defence, B = started on attack**. The game's
teams match the old kill inference in all 15 local matches. Round winners map to a team through the winning side and
each team's current `TeamRole` (sides swap after round 12 and in overtime).

## Combat data

- `DamageDealt` = raw hit; `DamageTaken` = health actually removed. Region: head/body/legs for point damage.
- Assist list on the killing hit: assisters are player states. `AssistType` is the kind of assist
  (`ValorantKillAssist.Kind`): the user's split is damage vs non-damage (reveal, stun, flash, smoke, heal, ...), and the
  value says which. Mapped from the credited ability in 16 matches: 1 damage (604 with no ability, plus damaging
  abilities), 2 resurrection, 3 heal (Regrowth), 4 stim (Stim Beacon), 5 detain (Thrash, Suspension), 6 blind (flashes,
  Leer, Prowler, Dizzy, Seekers, Paranoia), 7 concuss (Relay Bolt, Trailblazer, Hush pull), 9 decay (Meddle), 10 reveal
  (Haunt, Recon Bolt, Nightfall, Neural Theft, Spycam, Owl Drone), 12 slow (Razorvine, Trademark, Cyber Cage, Time
  Slow), 13 suppression (KAY/O), 14 smoke, 15 Vyse Steel Garden / Shear (unnamed). 8 and 11 not seen.
- Weapon per hit (`ValorantDamageDealt.Source`, `ValorantDamageSources`): the game's damage icon names the gun or
  ability (Vandal, Shock Bolt (Q), Spike, Fall, Out of the map). Ability guns count as abilities (Headhunter, Tour de
  Force, Blade Storm, Overdrive). Clove's Not Dead Yet running out is a self-kill "with Not Dead Yet (X)".
- Holding Regrowth leaves no trace (user); only the heal area (left click) shows.
- Economy (`ValorantPlayerLoadout` at each barrier drop): credits at buy start and left, primary, sidearm and armor
  carried, who paid for each item (a drop) and whether it was kept from an earlier round.
  - Team buy type (`ValorantBuyTypes`) is by summed loadout value, using vlr.gg's bands: eco <5k, semi-eco 5–10k,
    semi-buy 10–20k, full buy 20k+.
  - Rounds 1 and 13 are pistol rounds.
  - Confirmed by the user (2026-12-06): the bands, and 84e3c0a1 R4 (Hush A paid for Fade A's Vandal; Team B
    semi-eco, four Sheriffs and a Spectre).
- Health and armor (`ValorantVitals`): health 100; armor is Light Armor 25, Heavy Armor 50, Regen Shield 25 (refills
  from a 50-point reserve after a short delay; [patch 9.10](https://playvalorant.com/en-us/news/game-updates/valorant-patch-notes-9-10)).
  Temporary health (Clove's Pick-Me-Up overheal) sits on top and is hit first. Armor kept from the last round keeps its
  damage, except Regen Shield, which starts every round full with a fresh 50-point reserve (data: 98 of 98 kept shields).
  Regen Shield refill (data, 17 demos; the user pointed it out on 84e3c0a1 R3 Fade A): 3.0 s after the last damage the
  game starts `Buff_PlasmaArmor_Regening`; armor rises 20 per second up to 25 (1.24 s from empty) and the effect ends;
  damage cuts it short. No round refilled more than 50, and no refill started once 50 was spent. The timeline adds
  `(Regen Shield refills N after 3 s unhurt)` to a survivor's fight result; JSON `regen_pending`.
- Round summary (`ValorantRoundSummary`), our definitions:
  - A death is traded when a teammate of the victim kills the killer within 3 s (the same window as the kill
    sightlines). First blood is the round's first kill of an enemy.
  - Deaths count as the scoreboard counts them: revived deaths count, spike detonations do not (some detonations carry
    a kill credit). Kills count for the player the game credited. Checked: all 160 players of the 16 competitive demos
    match the final scoreboard.
  - What utility did: the effect's own meaning (`ValorantEffects`) or the game's assist marker (`Blind`/`BlindLong`
    blinded, `Concuss`, `Slow_Level`, `Heal`, `Resurrection`); smoke and reveal markers are left to SMOKE/REVEAL
    lines. Own buffs are left out.
- Duels (`ValorantDuel`): the hits two agents land on each other with no pause over 3 s; a death or the round end
  closes one. The 3 s gap is our choice, not a game rule.
- 23658ed5 (Haven) ending 15–15 after round 30 was a draw (user).
- Utility is damageable and appears as damage/destroyed events: Leers, Prowlers, Haunt eyes, Cypher cameras and trips,
  Vyse wires, Boom Bots.

## Effect-context flag (unknown, parked)

`GameplayEffectSource.ContextFlag`, values 0–3. Facts: constant per utility instance (1178/1178); present on many
agents' utility (smokes, flashes, Cypher cage/trips, Sova darts, Yoru decoys); always 0 on one-shot abilities and
Clove's post-death smoke; rises with cast order within a round in ~93% of (caster, round, ability) groups, including
same-tick double casts. Ruled out with data on 8940f8ca: buy-phase tablet use (R4: Clove B opened in buy → 0, Clove A
did not → 1), per-round cast count alone (fails R4 Clove A 1,2; R6 Clove A 1; R12 Clove B 1,2), missing charges (both
had 2/2), active smoke count, tablet sessions before the cast.

## Reveals

`ValorantPlayerRevealed` / `ValorantPlayerRevealEnded`: a player shown to other players by an ability, with the viewers
and the reveal effect behind it (instigator, ability). `ValorantLastSeenSnapshot`: the "last seen" marker the enemy
minimap keeps after a reveal ends (position and facing). From the replay, not yet checked by the user: reveals come in
the ability's own rhythm (Spycam dart 1.25 s pulses about every 2 s; Neural Theft two 4 s reveals).
`IsTeleport` marks Chamber's Rendezvous teleport, which shows him to all ten players for 0.1 s: teammates see it too,
so it is not an enemy reveal (meaning unconfirmed). Ordinary line of sight is not in the replay.

## Line of sight

`ValorantKillSightlines` (with local map geometry): at each kill, which living players saw the killer and the victim,
and when (within 3 s) each of the victim's teammates first saw the killer: the trade chance. "Saw" = a clear line
**and** the target on screen. A clear line alone is not seeing: in 84e3c0a1 R1 1:23.8 Chamber B had a clear line to
Yoru but faced B Short, fighting Hush and Fade (user, 2026-12-04), so the line is kept separately with how far away
they looked; a Clove smoke also blocked that line (user): the one Clove A put near B Window at 1:32.8, centred ~7.5 m
from Chamber and ~0.5 m off the line, which the parser now reports. On screen = inside VALORANT's fixed field of view, 103° horizontal on 16:9 (no setting changes it), so
≈70.5° vertical, around the view yaw/pitch from movement (yaw confirmed by the same kill: Yoru looked toward B Elbow,
where Jett stood). "Clear" = eye to the target's head or chest crosses nothing drawn (foliage counts) and no smoke.
Smokes (`ValorantSmokeDeployed` / `ValorantSmokeEnded`, timeline `SMOKE`) are spheres with the game files' sight-blocking
radius, growing from nothing while they form: Brimstone, Omen, Clove, Miks 4.1 m; Harbor Cove 4.6 m; Astra Nebula and
Dissipate 4.75 m; Jett Cloudburst 3.35 m. (Published: Brimstone and Astra 4.1 m, Clove 4.72 m, Harbor and Jett 4.5 m
(gameriv.com); the 13.11 files are used.) Being inside a smoke blocks every line through it. Viper's Poison Cloud and
the ability walls are not modelled yet. Cameras, decoys and other controlled actors are not viewers. Smokes, ability walls,
and doors and breakable walls by their state are not modelled yet. Buy-phase spawn barriers are left out on purpose:
no two barriers face each other, so no one can see an enemy the instant they drop (user, 2026-12-04). Eye heights are measured from
shots (76 cm standing, 58 cm crouched above the character position).

## Map tablets

Tablet abilities (user, 2026-12-04, plus what the replays show): Clove Ruse (E), Brimstone Sky Smoke (E) and Orbital
Strike (X), Tejo Guided Salvo (E) and Armageddon (X), Omen From the Shadows (X); Miks Waveform (E) also uses one.
`ValorantTabletUsed` gives open, each marker, the confirm with every target, and cancels (closed without confirming).
Coachable: time spent on the map, repeated cancels, how many smokes per confirm. Armageddon (user, 2026-12-04): a fixed-size strip (length and
width always the same); the first tablet point is where it starts, the second only gives the direction. The blasts hit
along the rectangle from its start to its end. Repeated hits on one player in d7a4a708 R14
were the user running along with the blasts. Published (2026-12-04): 60 damage per tick, windup ~2.6 s
([Liquipedia](https://liquipedia.net/valorant/Tejo)) or 3.08 s = 0.33 activation + 2.75 windup
([VALORANT wiki](https://wiki.playvalorant.com/en-us/Armageddon)), max length 30 m (Liquipedia), 12 m × 32 m in
16 segments of 0.25 s ([Neuralboost](https://neuralboost.gg/blog/valorant-tejo-guide-guided-salvo-armageddon-and-the-195-damage-missile)),
max deploy distance 52.5 m and 9 ult points (VALORANT wiki). Replay agrees: in R14 1:39.6 (replay 19:34) the
second point was 6.3 m away and blasts still ran past it.

## Overlapping coverage

Before correcting spacing after a shared hit, check who watched each live route. A smoke can hide a player who crossed earlier. Check the space on the near side before holding the edge. A teammate occupied by a fight, a defuse or a plant can change which angle needs help. Similar headings alone do not establish a mistake. Review what the player could have known at that moment.

## Coach evidence, 2026-12-16

A retained charge observation requires a known positive opening balance, the same balance at first live death and no recorded cast between barrier drop and that death. Review placement and timing before drawing a coaching conclusion. Group by round side and opening quantity.

## Replay life tracking, 2026-12-17

A confirmed revival starts a new life. A post-death smoke alone does not imply a revival. A burst that damages several players does not establish that one shot hit them all. Use individual shot hits and each hit’s killed flag.
