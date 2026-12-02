# Effect tagging worklist

Every buff/debuff seen in the ten local 13.10 matches, with Claude's guess and one moment to check in the replay
viewer. Fill in **Answer** ("ok", a correction, or "can't tell"). Confirmed results move to GAME_SEMANTICS.md.
Assist effects (`Buff_Assist_*`), plant and interact holds are already settled and left out.

Moments: `match R<round> <clock> (<replay time>)`. Clock = round timer, or `spike m:ss` after a plant. Replay time =
the viewer's readout. Team A started on defence, B on attack. `X's Y` = an effect on a piece of X's utility. "Seen"
counts starts across all ten matches; "Lasts" is the median time active.

## Matches

| Match | Map | Length | Team A | Team B |
|---|---|---|---|---|
| 23658ed5 | Haven | 00:47:05 | Hush (062dedb3), **Chamber (you)**, Omen (d8c825fd), Phoenix (638e6265), Sova (bbd69113) | Clove (3538a4e3), Phoenix (bf41a7e9), Sova (e4ebcad6), Cypher (54d3de42), Jett (31ad03bf) |
| 2d6adab6 | Bind | 00:35:11 | Reyna (1cb0ad19), Clove (9aa733c2), Chamber (d23fc906), Skye (ca6009ac), Hush (3f025e4b) | Reyna (d8c825fd), Skye (2ad2ab1f), **Cypher (you)**, Clove (d30d2355), Raze (2cea332e) |
| 8940f8ca | Lotus | 00:33:59 | **Cypher (you)**, Fade (cd325211), Hush (7d702f47), Clove (59436a66), Reyna (d8c825fd) | Fade (4e8c6013), Raze (501bfcd5), Clove (7b091ccc), Vyse (df741073), Jett (7765a917) |
| a509c5da | Sunset | 00:36:22 | Clove (418a5e55), Sova (585520cf), Raze (d8c825fd), Jett (76d9a2d5), **Cypher (you)** | Jett (30a0c84b), Clove (3de241c9), Yoru (401242f6), Chamber (d3fc4511), Sova (ef33dc9c) |
| cddc7d5b | Sunset | 00:29:42 | Sova (1007047b), Clove (a864199b), Jett (79496eb6), Phoenix (b07f50e6), Vyse (b80a021d) | Jett (418a5e55), **Cypher (you)**, Sova (d683643a), Reyna (d8c825fd), Brimstone (683e1abe) |
| d517eae0 | Corrode? | 00:35:58 | Fade (1866531d), Clove (dbe6dcba), Yoru (683e1abe), Chamber (5063292e), Jett (9a790ab0) | Neon (602a9398), Fade (3002697f), Clove (418a5e55), Reyna (d8c825fd), **Chamber (you)** |
| e6378fc0 | Corrode? | 00:25:23 | Jett (1072d191), **Vyse (you)**, Sova (7240b52c), Reyna (d8c825fd), Clove (d219a825) | Fade (ade2dd33), Clove (8a398b3b), Neon (db0a6755), Veto (b3e8b2d7), Waylay (6e48dba6) |
| ea9ef6ef | ? (internal "Plummet") | 00:26:41 | Waylay (05bf4084), Clove (33586615), Fade (33faab1a), Jett (af692f4a), Chamber (1419974d) | Phoenix (3737e6e4), **Cypher (you)**, Jett (d8c825fd), Fade (3fc72a9c), Clove (418a5e55) |
| ed3de5ec | Sunset | 00:35:41 | Clove (1a6fe9ea), Sova (871935a7), Chamber (34688832), Reyna (7e1aad65), Jett (44fa5250) | **Cypher (you)**, Hush (fc5b747e), Reyna (418a5e55), Clove (d4e7af11), KAY/O (efe63989) |
| fddf5e34 | Corrode? | 00:32:03 | Fade (8739c4ca), Clove (5fbd8747), Reyna (d8c825fd), Waylay (f42ed98a), **Chamber (you)** | Vyse (04873ff2), Fade (7cb62d85), Clove (d7aa89e2), Yoru (25f73459), Sage (4e6866a0) |

## Checks first

| # | What | Moment | Answer |
|---|---|---|---|
| 1 | Skye B (`2ad2ab1f`) Regrowth left click in the buy phase (heal area lasted 0.1 s) | 2d6adab6 R3 buy (3:29) | |
| 2 | Skye A (`ca6009ac`) Regrowth heal on Clove A; Clove A kills Raze B at 26:38 and Skye A gets a heal assist | 2d6adab6 R19 1:32 (26:35) | |
| 3 | Did either Skye use Regrowth any other time in 2d6adab6? Only the two above left a trace | 2d6adab6 | |
| 4 | 2.0 s interact hold by Vyse B with no ult orb disappearing: what was she doing? | fddf5e34 R2 1:27 (2:28) | |

## General

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `BuffSilentDrop` | Dropped from a height silently (walk-key drop), 0.5 s | 5× in 1 match(es); on agent ×5 | 0.5 s (declares 0.5 s) | 8940f8ca R1 1:16.6 (1:08): on Hush A |  |
| `Buff_CannotPickupWeapons` | Utility actors (Prowler, Boom Bot, camera, Seekers) cannot pick up weapons; no gameplay meaning | 170× in 7 match(es); on utility ×170 | while the actor lives | 23658ed5 R3 1:39.1 (3:09): on Cypher B's Spycam (E) camera placed |  |
| `Buff_DelayDeathUltPointReward` | Unknown. On every agent for most of the round; the name says it delays the ult point given for a death | 433× in 10 match(es); on agent ×394, dead body ×39 | 57.5 s | 23658ed5 R1 buy (0:00): on Clove B, by Clove B |  |
| `Buff_Global_CriticalDanger_Infinite` | Target sees a danger warning while being revealed (e.g. Recon Bolt scanning) | 81× in 5 match(es); on agent ×74, utility ×7 | 0.6 s | 23658ed5 R8 1:26.6 (10:10): on Jett B, by Sova B |  |
| `Buff_Global_MapRevealed` | Target revealed on the enemy minimap (Haunt, Recon Bolt, drone dart, camera dart, trips) | 283× in 10 match(es); on agent ×273, utility ×9, dead body ×1 | 0.8 s | 23658ed5 R2 1:22.2 (2:17): on Clove B |  |
| `Buff_MG_FiringRate` | Machine gun (Ares/Odin) fire rate ramping up while firing | 32× in 5 match(es); on agent ×32 | 0.9 s | 8940f8ca R21 buy (32:48): on Clove B, by Clove B |  |
| `Buff_PlasmaArmor_Regening` | Regen Shield armor regenerating | 132× in 10 match(es); on agent ×127, dead body ×5 | 1.2 s | 8940f8ca R2 1:18.7 (2:18): on Cypher A, by Cypher A |  |
| `Buff_PreventUsingLoreItems` | Cannot use cosmetic/lore items for a moment | 1× in 1 match(es); on agent ×1 | 3.3 s | ea9ef6ef R15 buy (19:55): on Clove A, by Clove A |  |
| `Buff_RemoveObject` | Picking up one's own placed utility (trap, camera, wire) | 17× in 6 match(es); on agent ×17 | 1.5 s | 8940f8ca R11 1:32.3 (16:49): on Raze B |  |
| `Buff_Resurrect_OneFrameDurationInvincible` | One-frame invincibility on a revive (Not Dead Yet, Resurrection) | 42× in 10 match(es); on dead body ×42 | 0.0 s (declares 0 s) | 8940f8ca R8 1:13.5 (11:06): on Clove B, by Clove B |  |
| `CanPickupBombBuff` | Player is allowed to pick up the spike (attackers while alive) | 2262× in 10 match(es); on agent ×2220, dead body ×42 | 61.0 s | 23658ed5 R1 buy (0:00): on Phoenix B |  |
| `Debuff_Disabled_OwnerDead` | Utility disabled because its owner died (Cypher camera/trips) | 44× in 8 match(es); on utility ×44 | while the actor lives | 8940f8ca R1 1:05.7 (1:19): on Cypher A's Spycam (E) camera placed, by Cypher A |  |
| `Debuff_GrievousWounds` | On every damage instance, 2 s; probably blocks healing right after taking damage | 1874× in 10 match(es); on agent ×1677, utility ×176, dead body ×21 | 1.6 s (declares 2 s) | 23658ed5 R1 1:30.2 (0:54): on Jett B, by Phoenix A |  |
| `JumpLandSlowGameplayBuff` | Slowed briefly after landing from a jump | 6× in 2 match(es); on agent ×6 | 0.5 s (declares 0.5 s) | 23658ed5 R10 1:02.5 (13:45): on Hush A, by Hush A |  |
| `Debuff_RopeAscender` | On a rope/ascender | 31× in 2 match(es); on agent ×31 via BP_RopeAscender2 | 0.7 s | 8940f8ca R1 buy (0:10): on Reyna A |  |
| `SmokeBombCastingBuff` | Guiding a smoke/projectile while holding the key (Cloudburst, Suspension) | 147× in 9 match(es); on agent ×147 via Cloudburst (C) | 0.3 s | 8940f8ca R4 1:16.5 (5:30): on Jett B, by Jett B |  |
| `Buff_Global_UsingMap` | Looking at the map to target an ability (Omen From the Shadows; tablets?) | 4× in 1 match(es); on agent ×4 via From the Shadows (X) | 2.5 s | 23658ed5 R7 1:39.1 (8:42): on Omen A, by Omen A |  |
| `Buff_Global_Danger_Infinite` | Target sees a danger warning (e.g. Nightfall wave coming) | 119× in 5 match(es); on agent ×109, utility ×9, dead body ×1 via Nightfall (X) | 1.0 s | 8940f8ca R4 1:12.5 (5:34): on Fade B, by Fade A |  |
| `Buff_Overheal_Overhealing` | Overheal being applied (Pick-Me-Up, Devour) | 111× in 10 match(es); on agent ×106, dead body ×5 via Pick-Me-Up (C) | 1.0 s | 8940f8ca R2 1:21.3 (2:15): on Clove B, by Clove B |  |
| `Buff_Overheal_Sustain` | Overheal held (Pick-Me-Up, Devour) | 103× in 10 match(es); on agent ×98, dead body ×5 via Pick-Me-Up (C) | 10.0 s (declares 10 s) | 8940f8ca R2 1:20.3 (2:16): on Clove B, by Clove B |  |
| `Buff_Global_NoAllyDamage` | Utility actor cannot be damaged by its own team | 629× in 10 match(es); on utility ×629 via Prowler (C) | 3.8 s | 23658ed5 R1 1:35.0 (0:50): on Sova B's Owl Drone (C), by Sova B |  |
| `Buff_Global_PossessingOtherActor` | Looking through a remote actor: Cypher camera, Sova drone, Skye dog | 349× in 8 match(es); on agent ×349 via Spycam (E) | 1.7 s | 23658ed5 R1 1:35.0 (0:50): on Sova B, by Sova B |  |
| `Buff_TeleportSickness` | Just used a map teleporter (Bind); 1 s | 17× in 1 match(es); on agent ×17 via TeleporterDefender | 0.1 s (declares 1 s) | 2d6adab6 R2 spike 0:00.0 (3:16): on Reyna A |  |

## Brimstone

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Sarge_X_OrbitalStrikeDamage_Production` | Taking Orbital Strike damage | 3× in 1 match(es); on agent ×3 via Orbital Strike (X) | 0.7 s | cddc7d5b R9 1:19.3 (13:16): on Clove A, by Brimstone B |  |
| `Buff_Sarge_4_SmokeNearsight_Production` | Inside a Sky Smoke: vision blocked | 101× in 1 match(es); on agent ×95, utility ×4, dead body ×2 via Sky Smoke (E) | 1.6 s | cddc7d5b R1 1:28.0 (0:57): on Vyse A, by Brimstone B |  |
| `Buff_Sarge_E_SpeedStim` | Inside Stim Beacon: rapid fire / speed | 60× in 1 match(es); on agent ×60 via Stim Beacon (C) | 2.0 s | cddc7d5b R1 1:28.1 (0:56): on Sova B, by Brimstone B |  |
| `Buff_Sarge_E_SpeedStim_Child_Tail` | Stim Beacon effect lingering 4 s after leaving | 57× in 1 match(es); on agent ×57 via Stim Beacon (C) | 4.0 s (declares 4 s) | cddc7d5b R1 1:27.4 (0:57): on Sova B, by Brimstone B |  |

## Chamber

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Deadeye_E_PreventMovementAndUsing` | Rendezvous teleport in progress | 188× in 7 match(es); on agent ×188 via Rendezvous (E) | 0.1 s | 23658ed5 R1 1:33.7 (0:51): on Chamber A, by Chamber A |  |
| `Debuff_Deadeye_SuppressionSlow` | Trademark slow | 39× in 7 match(es); on agent ×32, utility ×7 via Trademark (C) | 2.0 s | 23658ed5 R1 1:05.2 (1:19): on Chamber A, by Chamber A |  |

## Clove

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Smonk_C_SpeedStim_NoVisuals` | Haste after the Not Dead Yet revive, without the visual | 39× in 10 match(es); on dead body ×39 | 1.3 s (declares 2 s) | 8940f8ca R8 1:11.9 (11:07): on Clove B |  |
| `Buff_Smonk_PostDeathAttributes` | Clove's dead (post-death) form | 319× in 10 match(es); on agent ×319 | 0.8 s | 23658ed5 R1 1:09.7 (1:15): on Clove (dead form), by Clove B |  |
| `Buff_Smonk_X_ReactiveRes_InDeathCastWindow` | Window after dying in which Not Dead Yet can be cast | 53× in 10 match(es); on dead body ×53 | 1.1 s | 8940f8ca R8 1:15.1 (11:04): on Clove A, by Clove A |  |
| `Buff_Smonk_X_ReactiveRes_PreventTeamWipe` | Unknown. ~57 s on Clove; maybe the round cannot end while Not Dead Yet is still possible | 96× in 10 match(es); on agent ×96 | 56.9 s | 8940f8ca R8 buy (10:09): on Clove A, by Clove A |  |
| `Buff_Smonk_X_SuccessStateTracker` | Not Dead Yet succeeded (kill/assist in time) | 15× in 8 match(es); on dead body ×14, agent ×1 | 1.6 s | 8940f8ca R8 1:09.3 (11:10): on Clove B |  |
| `Buff_Smonk_Q_Decay` | Meddle decay (health drained, can regenerate) | 12× in 6 match(es); on agent ×12 via Meddle (Q) | 5.0 s (declares 5 s) | 8940f8ca R4 1:15.9 (5:31): on Fade B, by Clove A |  |
| `Buff_Smonk_X_FightingStateTracker` | Not Dead Yet: timer to get a kill or assist to stay alive | 35× in 10 match(es); on dead body ×35 via Not Dead Yet (X) | 2.2 s | 8940f8ca R8 1:11.3 (11:08): on Clove B, by Clove B |  |
| `Buff_Smonk_X_ReactiveRes_GhostForm` | Not Dead Yet: revived form | 39× in 10 match(es); on dead body ×39 via Not Dead Yet (X) | 2.8 s | 8940f8ca R8 1:13.4 (11:06): on Clove B, by Clove B |  |
| `Buff_Smonk_X_ReactiveRes_Start` | Not Dead Yet cast: revive starting | 39× in 10 match(es); on dead body ×39 via Not Dead Yet (X) | 1.5 s | 8940f8ca R8 1:13.4 (11:06): on Clove B, by Clove B |  |
| `Buff_Smonk_4_TempHealth` | Pick-Me-Up temporary health 9 s | 84× in 10 match(es); on agent ×79, dead body ×5 via Pick-Me-Up (C) | 9.0 s (declares 9 s) | 8940f8ca R2 1:21.3 (2:15): on Clove B, by Clove B | Confirmed (skip) |
| `Buff_Smonk_C_Haste` | Pick-Me-Up haste 3 s | 81× in 10 match(es); on agent ×76, dead body ×5 via Pick-Me-Up (C) | 3.0 s (declares 3 s) | 8940f8ca R2 1:20.6 (2:16): on Clove B, by Clove B | Confirmed (skip) |

## Cypher

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Gumshoe_RecentlyRevealed` | Tagged by the Spycam dart: revealed in pulses | 31× in 6 match(es); on agent ×31 via Spycam (E) | 2.0 s (declares 2 s) | 8940f8ca R11 1:34.4 (16:47): on Raze B, by Cypher A |  |
| `Buff_GumShoe_4_Chained` | Caught by Trapwire: tethered | 18× in 7 match(es); on agent ×16, utility ×2 via Trapwire (C) | 0.7 s | 8940f8ca R6 1:24.8 (8:27): on Raze B, by Cypher A |  |
| `Buff_Gumshoe_TripWire_Zapped` | Trapwire shock (concuss) when it goes off | 15× in 7 match(es); on agent ×13, utility ×2 via Trapwire (C) | 1.0 s (declares 1 s) | 8940f8ca R6 1:24.0 (8:28): on Raze B, by Cypher A |  |

## Fade

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_BountyHunter_E_LeaveTrail` | Leaves a trail after a Haunt reveal (12 s) | 87× in 5 match(es); on agent ×85, utility ×2 via Haunt (E) | 12.0 s (declares 12 s) | 8940f8ca R1 1:18.1 (1:06): on Raze B, by Fade A | Confirmed (skip) |
| `Buff_BountyHunter_E_LoSReveal` | Revealed by the Haunt eye | 97× in 5 match(es); on agent ×95, utility ×2 via Haunt (E) | 0.4 s | 8940f8ca R1 1:18.1 (1:06): on Raze B, by Fade A | Confirmed (skip) |
| `Buff_BountyHunter_Deafen` | Nightfall deafen | 35× in 5 match(es); on agent ×34, dead body ×1 via Nightfall (X) | 5.6 s (declares 8 s) | 8940f8ca R4 1:11.7 (5:35): on Vyse B, by Fade A |  |
| `Buff_BountyHunter_X_Decay` | Nightfall decay | 35× in 5 match(es); on agent ×34, dead body ×1 via Nightfall (X) | 5.6 s (declares 8 s) | 8940f8ca R4 1:11.7 (5:35): on Vyse B, by Fade A |  |
| `Buff_BountyHunter_X_LeaveTrail` | Nightfall trail | 35× in 5 match(es); on agent ×34, dead body ×1 via Nightfall (X) | 5.6 s (declares 8 s) | 8940f8ca R4 1:11.7 (5:35): on Vyse B, by Fade A |  |
| `Buff_BountyHunter_4_IncreasedTagging` | On the Prowler: slowed more by bullets | 219× in 5 match(es); on utility ×219 via Prowler (C) | while the actor lives | 8940f8ca R1 1:17.8 (1:07): on Fade B's Prowler (C), by Fade B |  |
| `Buff_BountyHunter_4_NearSight` | Prowler nearsight on the enemy it hits | 17× in 5 match(es); on agent ×16, utility ×1 via Prowler (C) | 2.8 s (declares 2.8 s) | 8940f8ca R1 1:14.5 (1:10): on Fade A, by Fade B | Confirmed (skip) |
| `Buff_BountyHunter_4_Wolf_SpeedBoost` | Prowler running faster along a trail | 14× in 5 match(es); on utility ×14 via Prowler (C) | 1.8 s | 8940f8ca R2 1:33.4 (2:03): on Fade A's Prowler (C), by Fade A |  |
| `Buff_BountyHunter_4_Wolf_SpeedBoostUntrailed` | Prowler's speed without a trail | 96× in 5 match(es); on utility ×96 via Prowler (C) | 0.5 s | 8940f8ca R1 1:15.4 (1:09): on Fade B's Prowler (C), by Fade B |  |
| `Buff_BountyHunter_Q_Decay` | Seize decay | 63× in 5 match(es); on agent ×62, utility ×1 via Seize (Q) | 4.7 s | 8940f8ca R4 1:20.4 (5:26): on Vyse B, by Fade A |  |
| `Buff_BountyHunter_Q_Paranoia_TetherGrenade` | Held by Seize (cannot leave, deafened) | 63× in 5 match(es); on agent ×62, utility ×1 via Seize (Q) | 4.7 s (declares 5.2 s) | 8940f8ca R4 1:20.4 (5:26): on Vyse B, by Fade A |  |

## Hush

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Global_Concuss` | Concussed by Displacement | 39× in 5 match(es); on agent ×36, utility ×3 via Displacement (E) | 2.6 s | 8940f8ca R7 1:36.9 (9:29): on Raze B, by Hush A |  |
| `Buff_Global_BlockUsables` | During Flow: cannot use other abilities/usables | 80× in 4 match(es); on agent ×80 via Flow (C) | 0.6 s | 8940f8ca R2 1:07.6 (2:29): on Hush A, by Hush A |  |
| `Buff_Paprika_X_BigLevitate` | Suspended by Suspension | 11× in 4 match(es); on agent ×11 via Suspension (X) | 2.3 s (declares 4 s) | 8940f8ca R7 1:33.4 (9:33): on Raze B, by Hush A |  |

## Jett

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Wushu_4_SmokeNearsight` | Inside Cloudburst: vision blocked | 114× in 8 match(es); on agent ×99, dead body ×11, utility ×4 via Cloudburst (C) | 0.8 s | 8940f8ca R6 1:25.0 (8:27): on Raze B, by Jett B |  |
| `Buff_Global_BlockAscenderAndSpikeUse` | During Tailwind dash: cannot use ropes or the spike | 205× in 9 match(es); on agent ×205 via Tailwind (E) | 0.5 s | 8940f8ca R1 1:23.7 (1:01): on Jett B, by Jett B |  |

## KAY/O

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Downed_DeathResist` | Downed during NULL/cmd instead of dying | 3× in 1 match(es); on agent ×3 | 9.5 s | ed3de5ec R5 1:35.9 (6:02): on KAY/O B, by KAY/O B |  |
| `Buff_Downed_PreventSwitching` | Downed: cannot switch weapons | 2× in 1 match(es); on agent ×2 | 4.4 s | ed3de5ec R11 1:30.3 (16:12): on KAY/O B |  |
| `Buff_Grenadier_AllyRechargingUsable` | Ally holding the revive on KAY/O | 1× in 1 match(es); on agent ×1 | 1.5 s | ed3de5ec R11 1:26.7 (16:15): on Cypher B |  |
| `Buff_Grenadier_PoweredDown` | KAY/O downed (powered down) | 2× in 1 match(es); on agent ×2 | 4.4 s | ed3de5ec R11 1:30.3 (16:12): on KAY/O B, by KAY/O B |  |
| `Buff_GrenadierEmpowered` | NULL/cmd active (overloaded, faster fire) | 3× in 1 match(es); on agent ×3 via NULL/cmd (X) | 4.3 s (declares 12 s) | ed3de5ec R5 1:35.9 (6:02): on KAY/O B, by KAY/O B |  |
| `Buff_Grenadier_Reviving` | Downed KAY/O being revived | 1× in 1 match(es); on agent ×1 via NULL/cmd (X) | 1.6 s | ed3de5ec R11 1:25.2 (16:17): on KAY/O B, by KAY/O B |  |
| `Buff_Grenadier_X_Recharging` | Ally reviving downed KAY/O | 1× in 1 match(es); on agent ×1 via NULL/cmd (X) | 1.5 s | ed3de5ec R11 1:26.7 (16:15): on KAY/O B, by KAY/O B |  |
| `Debuff_Grenadier_X_Suppression` | Suppressed by NULL/cmd pulses | 11× in 1 match(es); on agent ×11 via NULL/cmd (X) | 7.3 s (declares 4 s) | ed3de5ec R5 1:36.1 (6:02): on Chamber A, by KAY/O B |  |
| `Debuff_Grenadier_C_SuppressionLong` | Suppressed by ZERO/point (8 s) | 21× in 1 match(es); on agent ×21 via ZERO/point (E) | 8.0 s (declares 8 s) | ed3de5ec R1 1:29.1 (0:55): on Chamber A, by KAY/O B |  |

## Neon

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Sprinter_CrouchSlide` | Slide | 280× in 2 match(es); on agent ×280 via High Gear (E) | 0.6 s | d517eae0 R1 buy (0:03): on Neon B, by Neon B |  |
| `Buff_Sprinter_E_Sprint_SpeedBoost` | High Gear sprinting | 457× in 2 match(es); on agent ×457 via High Gear (E) | 0.8 s | d517eae0 R1 buy (0:03): on Neon B, by Neon B |  |
| `Buff_Sprinter_X_UltimateActive` | Overdrive active | 4× in 2 match(es); on agent ×4 via Overdrive (X) | 6.6 s | d517eae0 R10 1:20.0 (13:10): on Neon B, by Neon B |  |
| `Debuff_Sprinter_SphereShock` | Concussed by Relay Bolt | 20× in 2 match(es); on agent ×16, utility ×4 via Relay Bolt (Q) | 2.5 s (declares 2.5 s) | d517eae0 R3 1:14.5 (4:18): on Clove A, by Neon B |  |

## Omen

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Wraith_X_GlobalTeleport_ArrivingOrDeparting` | From the Shadows: teleporting | 4× in 1 match(es); on agent ×4 via From the Shadows (X) | 1.5 s (declares 3 s) | 23658ed5 R7 1:36.3 (8:45): on Omen A, by Omen A |  |
| `Buff_Wraith_X_GlobalTeleport_CancelForm` | From the Shadows: shade form that can be cancelled | 4× in 1 match(es); on agent ×4 via From the Shadows (X) | 1.6 s | 23658ed5 R7 1:34.8 (8:46): on Omen A, by Omen A |  |
| `Buff_Wraith_X_GlobalTeleport_Skydome_Ally` | From the Shadows: ally screen effect | 20× in 1 match(es); on agent ×20 via From the Shadows (X) | 6.0 s (declares 6 s) | 23658ed5 R7 1:36.3 (8:45): on Hush A, by Omen A |  |
| `Buff_Wraith_X_GlobalTeleport_Skydome_Enemy` | From the Shadows: enemy screen effect (the 'Omen is coming' warning) | 19× in 1 match(es); on agent ×17, utility ×2 via From the Shadows (X) | 6.0 s (declares 6 s) | 23658ed5 R7 1:36.3 (8:45): on Phoenix B, by Omen A |  |
| `Buff_Wraith_Q_NearsightMissile_Nearsight` | Hit by Paranoia: nearsighted | 24× in 1 match(es); on agent ×23, utility ×1 via Paranoia (Q) | 2.3 s (declares 2 s) | 23658ed5 R4 1:18.7 (5:15): on Clove B, by Omen A |  |
| `Buff_Wraith_E_ShortTeleport_Start` | Shrouded Step teleport starting | 22× in 1 match(es); on agent ×22 via Shrouded Step (C) | 0.7 s | 23658ed5 R6 1:19.4 (7:47): on Omen A, by Omen A |  |

## Phoenix

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_HealsFromAllyFlames` | Marks who is healed by Phoenix fire (Phoenix himself), all round | 100× in 3 match(es); on agent ×100 | 61.3 s | 23658ed5 R1 buy (0:00): on Phoenix B, by Phoenix B |  |
| `Buff_Phoenix_X_Death_Production` | Died during Run It Back: returning to the marker | 16× in 3 match(es); on agent ×16 | 1.0 s | 23658ed5 R5 1:24.7 (6:15): on Phoenix A, by Phoenix A |  |
| `Buff_Phoenix_X_SelfRes_Production` | Run It Back active | 16× in 3 match(es); on agent ×16 | 2.4 s | 23658ed5 R5 1:24.7 (6:15): on Phoenix A, by Phoenix A |  |
| `Buff_PreventFiring` | Cannot fire, e.g. during Run It Back's return | 10× in 3 match(es); on agent ×10 | 1.0 s | 23658ed5 R5 1:24.7 (6:15): on Phoenix A, by Phoenix A |  |
| `Buff_Phoenix_Q_FireDamage_NewMolotov` | Burning in Blaze | 20× in 3 match(es); on agent ×20 via Blaze (C) | 0.4 s | 23658ed5 R6 1:20.5 (7:46): on Phoenix B, by Phoenix A |  |
| `Buff_Phoenix_Q_HealingFire_Production` | Phoenix healing in his own Blaze | 17× in 3 match(es); on agent ×17 via Blaze (C) | 8.0 s (declares 8 s) | 23658ed5 R3 1:22.3 (3:26): on Phoenix A, by Phoenix A |  |
| `Buff_Phoenix_4_FireDamage_NewMolotov` | Burning in Hot Hands | 23× in 3 match(es); on agent ×19, utility ×3, dead body ×1 via Hot Hands (E) | 0.8 s | 23658ed5 R2 1:17.6 (2:21): on Clove B, by Phoenix A |  |
| `Buff_Phoenix_4_HealingFire_Production` | Phoenix healing in his own Hot Hands | 13× in 3 match(es); on agent ×13 via Hot Hands (E) | 8.0 s (declares 8 s) | 23658ed5 R1 1:24.1 (1:00): on Phoenix A, by Phoenix A |  |

## Raze

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Clay_E_Expired` | Boom Bot ran out (timed out) | 11× in 3 match(es); on utility ×11 via Boom Bot (C) | while the actor lives | 8940f8ca R1 1:23.5 (1:01): on Raze B's Boom Bot (C), by Raze B |  |
| `Buff_Clay_E_IncreasedTagging` | On the Boom Bot: slowed more by bullets | 25× in 3 match(es); on utility ×25 via Boom Bot (C) | while the actor lives | 8940f8ca R1 1:28.5 (0:56): on Raze B's Boom Bot (C), by Raze B |  |

## Reyna

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Overheal_Healing` | Healing over time (Devour, Empress) | 37× in 6 match(es); on agent ×37 via Devour (Q) | 1.7 s | 8940f8ca R4 1:12.5 (5:34): on Reyna A, by Reyna A |  |
| `Buff_Vampire_E_Escaped_InvisAndInvuln` | Dismiss: invisible and invulnerable | 9× in 5 match(es); on agent ×9 via Dismiss (E) | 0.9 s | 8940f8ca R12 spike 0:29.3 (19:28): on Reyna A, by Reyna A |  |
| `Buff_Vampire_E_Escaped_InvulnOnly` | Dismiss: invulnerable only | 24× in 6 match(es); on agent ×24 via Dismiss (E) | 1.0 s | 8940f8ca R5 spike 0:29.4 (7:16): on Reyna A, by Reyna A |  |
| `Buff_Vampire_X_Frenzy` | Empress active | 43× in 7 match(es); on agent ×43 via Empress (X) | 9.6 s | 8940f8ca R5 spike 0:23.5 (7:21): on Reyna A, by Reyna A |  |
| `Buff_Vampire_4_NearsightAOE_NearSight_Infinite` | Leer nearsight; ends when the Leer is destroyed | 124× in 7 match(es); on agent ×118, utility ×6 via Leer (C) | 0.4 s | 8940f8ca R3 1:34.9 (3:30): on Fade B, by Reyna A | Confirmed (skip) |

## Sage

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Thorne_Q_AllyHeal_v2` | Healed by Sage (ally heal) | 7× in 1 match(es); on agent ×7 via Healing Orb (E) | 5.0 s (declares 5 s) | fddf5e34 R3 1:34.2 (3:28): on Yoru B, by Sage B |  |
| `Buff_Thorne_Q_SelfHeal_v2` | Sage healing herself | 3× in 1 match(es); on agent ×3 via Healing Orb (E) | 5.0 s (declares 5 s) | fddf5e34 R4 1:20.8 (5:31): on Sage B, by Sage B |  |
| `Buff_Thorne_X_ResurrectingPlayer_Invulnerability_Production` | Invulnerable right after being resurrected | 3× in 1 match(es); on dead body ×3 via Resurrection (X) | 2.0 s (declares 2 s) | fddf5e34 R8 0:36.9 (14:15): on Yoru B, by Sage B |  |
| `Buff_Thorne_X_ResurrectingPlayer_Production` | Being resurrected | 3× in 1 match(es); on dead body ×3 via Resurrection (X) | 3.3 s (declares 3.3 s) | fddf5e34 R8 0:36.9 (14:15): on Yoru B, by Sage B |  |
| `Debuff_Thorne_SlowField` | Slow Orb slow | 24× in 1 match(es); on agent ×17, dead body ×4, utility ×3 via Slow Orb (Q) | 1.1 s | fddf5e34 R1 1:12.6 (1:12): on Clove A, by Sage B |  |

## Skye

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Guide_4_Heal` | Healed by Regrowth | 1× in 1 match(es); on agent ×1 via Regrowth (C) | 1.2 s | 2d6adab6 R19 1:31.1 (26:36): on Clove A, by Skye A |  |
| `CanSeeHealthBuff` | Unknown. Starts in the buy phase on each Skye every round and lasts ~60 s; not the Regrowth equip | 64× in 2 match(es); on agent ×64 via Regrowth (C) | 59.2 s | 2d6adab6 R2 buy (1:29): on Skye B, by Skye B |  |
| `Buff_Guide_X_DashSlow` | Seeker hit: short slow | 3× in 1 match(es); on agent ×3 via Seekers (X) | 1.0 s (declares 1 s) | 2d6adab6 R19 1:22.5 (26:45): on Clove B, by Skye A |  |
| `Buff_Guide_X_MovementSlow` | Seeker hit: slow | 3× in 1 match(es); on agent ×3 via Seekers (X) | 5.0 s (declares 5 s) | 2d6adab6 R19 1:22.5 (26:45): on Clove B, by Skye A |  |
| `Buff_Guide_X_Pack_Invisible` | On a Seeker: hidden | 14× in 1 match(es); on utility ×14 via Seekers (X) | 1.9 s | 2d6adab6 R6 1:15.8 (8:53): on Skye A's Seekers (X) seeker, by Skye A |  |
| `Buff_Guide_X_Pack_Nearsight` | Seeker hit: nearsighted | 3× in 1 match(es); on agent ×3 via Seekers (X) | 3.0 s (declares 3 s) | 2d6adab6 R19 1:22.5 (26:45): on Clove B, by Skye A |  |
| `Buff_Guide_X_Pack_SpeedBoost` | On a Seeker: speed | 12× in 1 match(es); on utility ×12 via Seekers (X) | 0.6 s | 2d6adab6 R6 1:14.5 (8:54): on Skye A's Seekers (X) seeker, by Skye A |  |
| `Buff_Guide_Q_PossessableScout_BlockJump` | On the Trailblazer dog: cannot jump | 50× in 1 match(es); on utility ×50 via Trailblazer (Q) | 0.1 s (declares 0.1 s) | 2d6adab6 R1 1:36.8 (0:48): on Skye B's Trailblazer (Q), by Skye B |  |
| `Buff_Guide_Q_PossessableScout_MovementDelay` | Skye frozen briefly when taking control of the dog | 32× in 1 match(es); on agent ×32 via Trailblazer (Q) | 0.2 s (declares 0.2 s) | 2d6adab6 R1 1:30.9 (0:54): on Skye B, by Skye B |  |
| `Buff_Guide_Q_PossessableScout_ScoutConstantNearsight` | On the dog: limited vision | 32× in 1 match(es); on utility ×32 via Trailblazer (Q) | while the actor lives | 2d6adab6 R1 1:37.0 (0:48): on Skye B's Trailblazer (Q), by Skye B |  |
| `Buff_Guide_Q_PossessableScout_SpeedBoost` | On the dog: speed | 32× in 1 match(es); on utility ×32 via Trailblazer (Q) | while the actor lives | 2d6adab6 R1 1:37.0 (0:48): on Skye B's Trailblazer (Q), by Skye B |  |
| `Buff_Guide_Q_PossessableScout_TurnRate` | On the dog: turn speed | 20× in 1 match(es); on utility ×20 via Trailblazer (Q) | while the actor lives | 2d6adab6 R2 1:34.5 (2:03): on Skye B's Trailblazer (Q), by Skye B |  |
| `Buff_Guide_Q_PostHit` | On the dog after it pounced/hit | 13× in 1 match(es); on utility ×13 via Trailblazer (Q) | while the actor lives | 2d6adab6 R2 1:33.8 (2:03): on Skye B's Trailblazer (Q), by Skye B |  |

## Sova

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Hunter_Ult_Revealed` | Hit by Hunter's Fury: revealed | 18× in 5 match(es); on agent ×17, utility ×1 | 1.2 s (declares 1.2 s) | 23658ed5 R8 1:25.6 (10:11): on Omen A, by Sova B |  |
| `Buff_Hunter_X_Ability_LaserCharge` | Hunter's Fury: charging a blast | 50× in 5 match(es); on agent ×50 via Hunter's Fury (X) | 1.0 s | 23658ed5 R8 1:26.6 (10:10): on Sova B, by Sova B |  |
| `Buff_Hunter_X_Ability_LaserMultiCharge_Equipped` | Hunter's Fury equipped | 17× in 5 match(es); on agent ×17 via Hunter's Fury (X) | 5.8 s | 23658ed5 R8 1:27.4 (10:09): on Sova B, by Sova B |  |
| `Buff_Hunter_E_DroneTurnRate` | On the Owl Drone: turning speed | 90× in 5 match(es); on utility ×90 via Owl Drone (C) | while the actor lives | 23658ed5 R1 1:35.0 (0:50): on Sova B's Owl Drone (C), by Sova B |  |
| `Buff_Hunter_E_Drone_MinimapBlind` | On the Owl Drone: no minimap while piloting | 90× in 5 match(es); on utility ×90 via Owl Drone (C) | 0.1 s | 23658ed5 R1 1:35.0 (0:50): on Sova B's Owl Drone (C), by Sova B |  |
| `Buff_Hunter_E_LockedOn` | Tagged by the Owl Drone dart: revealed | 39× in 5 match(es); on agent ×39 via Owl Drone (C) | 3.1 s | 23658ed5 R2 1:23.8 (2:15): on Sova B, by Sova A |  |
| `Buff_Hunter_BoltParent_BoltCharge` | Charging a bolt (Recon/Shock) before firing | 337× in 5 match(es); on agent ×337 via Recon Bolt (E) | 0.8 s | 23658ed5 R1 1:39.7 (0:45): on Sova A, by Sova A |  |

## Veto

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Pine_Q_Deafen` | Caught by Chokehold: deafened | 1× in 1 match(es); on agent ×1 via Chokehold (Q) | 4.4 s | e6378fc0 R5 0:50.3 (8:27): on Jett A, by Veto B |  |
| `Buff_Pine_Q_Decay` | Caught by Chokehold: decay | 1× in 1 match(es); on agent ×1 via Chokehold (Q) | 4.4 s | e6378fc0 R5 0:50.3 (8:27): on Jett A, by Veto B |  |
| `Buff_Pine_4_Immobile` | Crosscut teleport in progress | 12× in 1 match(es); on agent ×12 via Crosscut (C) | 0.8 s | e6378fc0 R7 1:19.1 (11:10): on Veto B, by Veto B |  |
| `Buff_Global_Stim` | Evolution: combat stim | 2× in 1 match(es); on agent ×2 via Evolution (X) | 31.2 s | e6378fc0 R6 0:54.5 (9:50): on Veto B, by Veto B |  |
| `Buff_Pine_X_SelfBuffHoTVers` | Evolution: healing over time | 1× in 1 match(es); on agent ×1 via Evolution (X) | 2.2 s | e6378fc0 R6 0:54.5 (9:50): on Veto B, by Veto B |  |
| `Buff_Pine_X_SelfBuff_Immunity` | Evolution: immune to debuffs | 2× in 1 match(es); on agent ×2 via Evolution (X) | 31.2 s | e6378fc0 R6 0:54.5 (9:50): on Veto B, by Veto B |  |
| `Buff_Pine_Radeater_HadUtilDestroyed` | Interceptor destroyed this player's utility | 4× in 1 match(es); on agent ×4 via Interceptor (E) | 2.0 s (declares 2 s) | e6378fc0 R1 1:15.3 (1:09): on Vyse A, by Veto B |  |

## Vyse

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Nox_PreventFire` | Steel Garden: cannot fire the jammed weapon | 11× in 3 match(es); on agent ×11 | 1.9 s (declares 8 s) | 8940f8ca R8 1:19.0 (11:00): on Reyna A |  |
| `Debuff_Nox_BarbedWire` | Razorvine slow | 21× in 4 match(es); on agent ×18, utility ×3 via Razorvine (C) | 3.6 s | 8940f8ca R4 1:10.8 (5:36): on Clove A, by Vyse B | Confirmed (skip) |
| `Buff_Nox_Wall_TriggeringPlayerAssistTail` | Triggered Shear: kills on this player credit Vyse for 8 s | 31× in 4 match(es); on agent ×31 via Shear (Q) | 8.0 s (declares 8 s) | 8940f8ca R1 1:23.7 (1:01): on Cypher A, by Vyse B |  |
| `Buff_Nox_X_Jammed` | Steel Garden: primary weapon jammed (8 s) | 8× in 3 match(es); on agent ×8 via Steel Garden (X) | 8.0 s | 8940f8ca R8 1:19.0 (11:00): on Reyna A, by Vyse B |  |

## Waylay

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `Buff_Terra_X_DelayedBeam_Cast` | Convergent Paths being cast | 8× in 3 match(es); on agent ×8 via Convergent Paths (X) | 1.0 s (declares 1 s) | e6378fc0 R4 spike 0:38.5 (6:46): on Waylay B, by Waylay B |  |
| `Buff_Terra_X_DelayedBeam_SelfStim` | Convergent Paths: Waylay's speed boost | 8× in 3 match(es); on agent ×8 via Convergent Paths (X) | 6.3 s (declares 7 s) | e6378fc0 R4 spike 0:36.9 (6:48): on Waylay B, by Waylay B |  |
| `Buff_Terra_X_DelayedBeam_Slow` | Hit by Convergent Paths: slowed | 9× in 2 match(es); on agent ×9 via Convergent Paths (X) | 6.0 s (declares 6 s) | e6378fc0 R4 spike 0:36.7 (6:48): on Jett A, by Waylay B |  |
| `Buff_Terra_E_RewindTime_Channeling` | Refract: about to return | 35× in 3 match(es); on agent ×35 via Refract (E) | 0.1 s | e6378fc0 R4 1:24.5 (5:27): on Waylay B, by Waylay B |  |
| `Buff_Terra_E_RewindTime_Rewinding` | Refract: returning to the placed point | 19× in 3 match(es); on agent ×19 via Refract (E) | 0.8 s | e6378fc0 R4 1:24.5 (5:27): on Waylay B, by Waylay B |  |
| `Buff_Terra_C_TimeSlowGrenade_Slow` | Saturate slow | 17× in 3 match(es); on agent ×16, utility ×1 via Saturate (C) | 3.0 s (declares 3 s) | e6378fc0 R10 spike 0:26.8 (16:04): on Jett A, by Waylay B |  |

## Yoru

| Effect | Guess | Seen | Lasts | Check at | Answer |
|---|---|---|---|---|---|
| `BombInteractionBlockEquipping` | Cannot pick up/plant the spike during Dimensional Drift (10 s) | 10× in 3 match(es); on agent ×10 | 10.0 s | a509c5da R5 1:37.0 (6:56): on Yoru B, by Yoru B |  |
| `Buff_Stealth_Beacon` | On the Gatecrash tether | 100× in 3 match(es); on utility ×100 | while the actor lives | a509c5da R2 1:38.6 (1:52): on Yoru B's Gatecrash (E) tether sent, by Yoru B |  |
| `Buff_Stealth_BeaconCloak` | Gatecrash tether hidden from enemies | 100× in 3 match(es); on utility ×100 | 11.6 s | a509c5da R2 1:38.6 (1:52): on Yoru B's Gatecrash (E) tether sent, by Yoru B |  |
| `Buff_Stealth_X_BlockEquip` | Dimensional Drift: cannot equip weapons | 10× in 3 match(es); on agent ×10 | 10.0 s | a509c5da R5 1:37.0 (6:56): on Yoru B, by Yoru B |  |
| `Buff_Stealth_Cloaked` | Dimensional Drift: in the other dimension | 10× in 3 match(es); on agent ×10 via Dimensional Drift (X) | 10.0 s | a509c5da R5 1:37.0 (6:56): on Yoru B, by Yoru B |  |
| `Buff_Stealth_FullCloak` | Dimensional Drift: fully invisible | 10× in 3 match(es); on agent ×10 via Dimensional Drift (X) | 9.1 s | a509c5da R5 1:36.1 (6:57): on Yoru B, by Yoru B |  |
| `Buff_Stealth_Invulnerable` | Dimensional Drift: cannot be hurt | 10× in 3 match(es); on agent ×10 via Dimensional Drift (X) | 9.1 s | a509c5da R5 1:36.1 (6:57): on Yoru B, by Yoru B |  |
| `Buff_Stealth_4_DecoyBuffs` | On the Fakeout decoy | 50× in 3 match(es); on utility ×50 via Fakeout (C) | while the actor lives | a509c5da R3 1:38.2 (3:35): on Yoru B's Fakeout (C), by Yoru B |  |
| `Buff_PreventUsing` | Cannot use abilities/items for a moment (Gatecrash teleport) | 122× in 4 match(es); on agent ×121, dead body ×1 via Gatecrash (E) | 0.0 s | a509c5da R2 1:33.0 (1:58): on Yoru B, by Yoru B |  |
| `Buff_Stealth_E_Expired` | Gatecrash tether expired | 35× in 3 match(es); on utility ×35 via Gatecrash (E) | while the actor lives | a509c5da R7 1:19.7 (10:50): on Yoru B's Gatecrash (E) tether sent, by Yoru B |  |
| `Buff_Stealth_E_Teleport_Start` | Gatecrash teleport starting | 39× in 3 match(es); on agent ×38, dead body ×1 via Gatecrash (E) | 0.5 s | a509c5da R2 1:33.0 (1:58): on Yoru B, by Yoru B |  |
