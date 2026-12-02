# Game semantics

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
- Not visible yet (no spawn, no effect): Jett Updraft, Waylay Lightspeed, Yoru Dimensional Drift activation, Jett
  Blade Storm (only its dagger damage). Candidate signal: ability charge counts (`EquipmentCharge`).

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
| `Debuff_GrievousWounds` | On every damage instance, 2 s, instigator = shooter, source = weapon. Probably heal block | Data only |
| `Buff_BountyHunter_E_LoSReveal` + `Buff_Global_MapRevealed` + `Buff_BountyHunter_E_LeaveTrail` | Fade Haunt reveal + trail (trail ends early when the target dies) | Confirmed (R1 Raze) |
| `Buff_BountyHunter_4_NearSight` | Fade Prowler nearsight | Confirmed (R1) |
| `Buff_Smonk_4_TempHealth`, `Buff_Smonk_C_Haste`, `Buff_Overheal_*` via `Ability_Smonk_BFArmor_Reactive` | Clove Pick-Me-Up: temp health 9 s, haste 3 s | Confirmed (R2, R3) |
| `Buff_Vampire_4_NearsightAOE_NearSight_Infinite` | Reyna Leer nearsight; ends when the Leer is destroyed | Confirmed (R3: Raze 40 + Vyse 35 damage destroyed it) |
| `Debuff_Nox_BarbedWire` | Vyse Razorvine slow; affects teammates' utility too (Raze Boom Bot) | Confirmed (R1) |
| Everything else | See `ValorantGameplayEffectKind.Other`; to be tagged with the user | Unknown |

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

## Round signals

| Signal | Meaning | Status |
|---|---|---|
| `ClientResetRound` | Buy phase starts | Data |
| `ClientBuyPhaseEnd` | Barriers drop; clock = 1:40 − (t − this) | Confirmed (clock matched the viewer) |
| `MulticastEndRound` | Round transition, **~6–7 s after** the round was decided | Confirmed (R3: kill 4:30, signal 4:36) |

## Combat data

- `DamageDealt` = raw hit; `DamageTaken` = health actually removed. Region: head/body/legs for point damage.
- Assist list on the killing hit: assisters are player states. `AssistType` 1 seen with damage assists, 10 with Fade
  Haunt (`AssistingEquippableClass` = the ability). Other values unknown.
- Utility is damageable and appears as damage/destroyed events: Leers, Prowlers, Haunt eyes, Cypher cameras and trips,
  Vyse wires, Boom Bots.

## Effect-context flag (unknown, parked)

`GameplayEffectSource.ContextFlag`, values 0–3. Facts: constant per utility instance (1178/1178); present on many
agents' utility (smokes, flashes, Cypher cage/trips, Sova darts, Yoru decoys); always 0 on one-shot abilities and
Clove's post-death smoke; rises with cast order within a round in ~93% of (caster, round, ability) groups, including
same-tick double casts. Ruled out with data on 8940f8ca: buy-phase tablet use (R4: Clove B opened in buy → 0, Clove A
did not → 1), per-round cast count alone (fails R4 Clove A 1,2; R6 Clove A 1; R12 Clove B 1,2), missing charges (both
had 2/2), active smoke count, tablet sessions before the cast.
