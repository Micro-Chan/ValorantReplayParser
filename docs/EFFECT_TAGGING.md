# Effect tagging worklist

Every buff/debuff still unconfirmed in the 11 local 13.10 matches (139 effects), grouped by replay
so all of them can be checked in 8 replays, one replay at a time. Within a replay the rows are in replay-time
order. Fill in **Answer** ("ok", a correction, or "can't tell"); confirmed results move to GAME_SEMANTICS.md.
Already settled and left out: assist effects (`Buff_Assist_*`), plant and interact holds, and the seven effects
confirmed earlier (Haunt reveal/trail, Prowler nearsight, Pick-Me-Up, Leer, Razorvine slow).

Columns: **Replay time** = the viewer's readout. **Round / clock** = round timer, or `spike m:ss` after a plant.
**Look at** = who has the effect and who caused it (team A started on defence, B on attack; `X's Y` = a piece of X's
utility). **Seen** = starts across all matches. **Lasts** = median time active.

## Matches

| Match | Map | Length | Team A | Team B |
|---|---|---|---|---|
| 23658ed5 | Haven | 00:47:05 | Hush (062dedb3), **Chamber (you)**, Omen (d8c825fd), Phoenix (638e6265), Sova (bbd69113) | Clove (3538a4e3), Phoenix (bf41a7e9), Sova (e4ebcad6), Cypher (54d3de42), Jett (31ad03bf) |
| 2d6adab6 | Bind | 00:35:11 | Reyna (1cb0ad19), Clove (9aa733c2), Chamber (d23fc906), Skye (ca6009ac), Hush (3f025e4b) | Reyna (d8c825fd), Skye (2ad2ab1f), **Cypher (you)**, Clove (d30d2355), Raze (2cea332e) |
| 6ff3b838 | Abyss | 00:44:53 | Reyna (0b89e8fe), Sova (8a15be12), Jett (f63f6ff2), Clove (70b8a597), Cypher (b972910b) | **Cypher (you)**, Chamber (ab64f132), Clove (49b2d509), Jett (b058eb0b), Reyna (418a5e55) |
| 8940f8ca | Lotus | 00:33:59 | **Cypher (you)**, Fade (cd325211), Hush (7d702f47), Clove (59436a66), Reyna (d8c825fd) | Fade (4e8c6013), Raze (501bfcd5), Clove (7b091ccc), Vyse (df741073), Jett (7765a917) |
| a509c5da | Sunset | 00:36:22 | Clove (418a5e55), Sova (585520cf), Raze (d8c825fd), Jett (76d9a2d5), **Cypher (you)** | Jett (30a0c84b), Clove (3de241c9), Yoru (401242f6), Chamber (d3fc4511), Sova (ef33dc9c) |
| cddc7d5b | Sunset | 00:29:42 | Sova (1007047b), Clove (a864199b), Jett (79496eb6), Phoenix (b07f50e6), Vyse (b80a021d) | Jett (418a5e55), **Cypher (you)**, Sova (d683643a), Reyna (d8c825fd), Brimstone (683e1abe) |
| d517eae0 | Corrode | 00:35:58 | Fade (1866531d), Clove (dbe6dcba), Yoru (683e1abe), Chamber (5063292e), Jett (9a790ab0) | Neon (602a9398), Fade (3002697f), Clove (418a5e55), Reyna (d8c825fd), **Chamber (you)** |
| e6378fc0 | Corrode | 00:25:23 | Jett (1072d191), **Vyse (you)**, Sova (7240b52c), Reyna (d8c825fd), Clove (d219a825) | Fade (ade2dd33), Clove (8a398b3b), Neon (db0a6755), Veto (b3e8b2d7), Waylay (6e48dba6) |
| ea9ef6ef | Summit | 00:26:41 | Waylay (05bf4084), Clove (33586615), Fade (33faab1a), Jett (af692f4a), Chamber (1419974d) | Phoenix (3737e6e4), **Cypher (you)**, Jett (d8c825fd), Fade (3fc72a9c), Clove (418a5e55) |
| ed3de5ec | Sunset | 00:35:41 | Clove (1a6fe9ea), Sova (871935a7), Chamber (34688832), Reyna (7e1aad65), Jett (44fa5250) | **Cypher (you)**, Hush (fc5b747e), Reyna (418a5e55), Clove (d4e7af11), KAY/O (efe63989) |
| fddf5e34 | Corrode | 00:32:03 | Fade (8739c4ca), Clove (5fbd8747), Reyna (d8c825fd), Waylay (f42ed98a), **Chamber (you)** | Vyse (04873ff2), Fade (7cb62d85), Clove (d7aa89e2), Yoru (25f73459), Sage (4e6866a0) |

## Checks (answered)

| # | What | Moment | Answer |
|---|---|---|---|
| 1 | Skye B (`2ad2ab1f`) Regrowth left click in the buy phase (heal area lasted 0.1 s) | 2d6adab6 R3 buy (3:29) | yep, it is regrowth heal being cast after equip. Looks like it causes heal area in buy phase, but it cant actually be used in buy phase so nothing will happen anyway. |
| 2 | Skye A (`ca6009ac`) Regrowth heal on Clove A; Clove A kills Raze B at 26:38 and Skye A gets a heal assist | 2d6adab6 R19 1:32 (26:35) | yep, clove is healed so clove's raze kill grants skye a heal assist |
| 3 | Did either Skye use Regrowth any other time in 2d6adab6? Only the two above left a trace | 2d6adab6 | nope lol. both skyes basically wasted an ability the entire game by barely using it i guess? |
| 4 | 2.0 s interact hold by Vyse B with no ult orb disappearing: what was she doing? | fddf5e34 R2 1:27 (2:28) | she cancelled the ult orb pickup right before it completed, because i killed her teammate right in front of her. she got off the ult orb to fire her classic into the smoke i was in. |

## Replay 1 of 8: 2d6adab6 (Bind), 35 effects

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:00 | R1 buy | `Buff_DelayDeathUltPointReward` | on Clove A, by Clove A | Unknown. On every agent for most of the round; the name says it delays the ult point given for a death | 499× in 11 match(es); on agent ×450, dead body ×49 | 57.5 s | ok so because clove already farms ult easily since she fights so aggressive and is rewarded for it, riot made it so clove dying only got an ult point given afterwards, since otherwise she would be able to ult at max-1 points instead which would be insanely broken.|
| 0:48 | R1 1:37.0 | `Buff_CannotPickupWeapons` | on Skye B's Trailblazer (Q), by Skye B via Trailblazer (Q) | Utility actors (Prowler, Boom Bot, camera, Seekers) cannot pick up weapons; no gameplay meaning | 227× in 8 match(es); on utility ×227; from Trailblazer (Q) ×32 | while the actor lives | sounds about right. without this buff we would have the cypher camera pistol bug again. your guess is very likely correct |
| 0:48 | R1 1:37.0 | `Buff_Global_NoAllyDamage` | on Skye B's Trailblazer (Q), by Skye B via Trailblazer (Q) | Utility actor cannot be damaged by its own team | 706× in 11 match(es); on utility ×706; from Prowler (C) ×219, Spycam (E) ×195 | 3.8 s | yep. likely correct. would be seen on fade prowler, raze boombot, cypher camera, chamber trip, cypher trip etc.|
| 0:48 | R1 1:37.0 | `Buff_Global_PossessingOtherActor` | on Skye B, by Skye B via Trailblazer (Q) | Looking through a remote actor: Cypher camera, Sova drone, Skye dog | 450× in 9 match(es); on agent ×450; from Spycam (E) ×308, Owl Drone (C) ×110 | 1.6 s | yup, makes sense. would be seen on gekko ult too but unfortunately i have no replays with a gekko|
| 0:48 | R1 1:36.8 | `Buff_Guide_Q_PossessableScout_BlockJump` | on Skye B's Trailblazer (Q), by Skye B via Trailblazer (Q) | On the Trailblazer dog: cannot jump | 50× in 1 match(es); on utility ×50; from Trailblazer (Q) ×50 | 0.1 s (declares 0.1 s) | more likely blocks the main character from jumping, as skye's dog can jump.|
| 0:48 | R1 1:37.0 | `Buff_Guide_Q_PossessableScout_ScoutConstantNearsight` | on Skye B's Trailblazer (Q), by Skye B via Trailblazer (Q) | On the dog: limited vision | 32× in 1 match(es); on utility ×32; from Trailblazer (Q) ×32 | while the actor lives | correct, the dog is balanced by giving less vision than a sova drone due to nearsight, but balances by being much faster than a sova drone|
| 0:48 | R1 1:37.0 | `Buff_Guide_Q_PossessableScout_SpeedBoost` | on Skye B's Trailblazer (Q), by Skye B via Trailblazer (Q) | On the dog: speed | 32× in 1 match(es); on utility ×32; from Trailblazer (Q) ×32 | while the actor lives | yes, the dog is much faster than the average player speed|
| 0:53 | R1 1:31.7 | `Buff_Clay_E_IncreasedTagging` | on Raze B's Boom Bot (C), by Raze B via Boom Bot (C) | On the Boom Bot: slowed more by bullets | 25× in 3 match(es); on utility ×25; from Boom Bot (C) ×25 | while the actor lives | yes, shooting a boombot significantly slows it down. not very relevant either way even if it means something else|
| 0:54 | R1 1:30.9 | `Buff_Guide_Q_PossessableScout_MovementDelay` | on Skye B, by Skye B via Trailblazer (Q) | Skye frozen briefly when taking control of the dog | 32× in 1 match(es); on agent ×32; from Trailblazer (Q) ×32 | 0.2 s (declares 0.2 s) | probably? doesnt seem very relevant either way but you are probably right|
| 1:08 | R1 1:16.2 | `Buff_Overheal_Overhealing` | on Clove B, by Clove B via Pick-Me-Up (C) | Overheal being applied (Pick-Me-Up, Devour) | 134× in 11 match(es); on agent ×129, dead body ×5; from Pick-Me-Up (C) ×84, Devour (Q) ×34 | 1.0 s | yep, overheal application|
| 1:09 | R1 1:15.2 | `Buff_Overheal_Sustain` | on Clove B, by Clove B via Pick-Me-Up (C) | Overheal held (Pick-Me-Up, Devour) | 122× in 11 match(es); on agent ×117, dead body ×5; from Pick-Me-Up (C) ×95, Devour (Q) ×27 | 10.0 s (declares 10 s) | yeah the overheal has reached the max in that situation and is now being held for a set amount of time before draining away (usually 50 unless damage was taken while overheal was applying, or in the case of reyna less overheal is applied if devour healed the main health bar)|
| 1:29 | R2 buy | `CanSeeHealthBuff` | on Skye B, by Skye B via Regrowth (C) | Unknown. Starts in the buy phase on each Skye every round and lasts ~60 s; not the Regrowth equip | 64× in 2 match(es); on agent ×64; from Regrowth (C) ×45 | 59.2 s | probably means the skye can see teammate health? Not useful or relevant, either way this appeared right when skye bought Regrowth charge from the shop |
| 2:03 | R2 1:34.5 | `Buff_Guide_Q_PossessableScout_TurnRate` | on Skye B's Trailblazer (Q), by Skye B via Trailblazer (Q) | On the dog: turn speed | 20× in 1 match(es); on utility ×20; from Trailblazer (Q) ×20 | while the actor lives | when left clicking while controlling the dog, the dog lunges forward. during the lunge it cannot turn at all. when it lands or hits something or someone it stuns the general area. if it hits an enemy directly it bites them for 30 damage.|
| 2:03 | R2 1:33.8 | `Buff_Guide_Q_PostHit` | on Skye B's Trailblazer (Q), by Skye B via Trailblazer (Q) | On the dog after it pounced/hit | 13× in 1 match(es); on utility ×13; from Trailblazer (Q) ×13 | while the actor lives | probably to mark when the dog pounces? To mark the end of control from skye?|
| 2:04 | R2 1:33.7 | `Buff_Global_Concuss` | on Hush A, by Skye B via Trailblazer (Q) | Concussed by Displacement | 39× in 5 match(es); on agent ×36, utility ×3; from Displacement (E) ×15, Relay Bolt (Q) ×15 | 2.6 s | standard stun effect. applied by neon stun to anyone in the circle, or hush displacement if pulling enemies into each other/a wall |
| 2:22 | R2 1:15.3 | `Buff_Overheal_Healing` | on Reyna B, by Reyna B via Devour (Q) | Healing over time (Devour, Empress) | 50× in 7 match(es); on agent ×50; from Devour (Q) ×39, Empress (X) ×11 | 1.6 s | healing that is applied to main health bar. Because Reyna is unique in that her overheal can heal her main health rather than just being 50 temporary health like Clove's overheal. Reyna heals 50HP as well, just that the 50HP goes to her main health bar first until that hits 100. Past 100 the remnants of the 50HP overheal are applied as temporary overheal shield just like clove.|
| 3:16 | R2 spike 0:00.0 | `Buff_TeleportSickness` | on Reyna A via TeleporterAttacker | Just used a map teleporter (Bind); 1 s | 17× in 1 match(es); on agent ×17; from TeleporterDefender ×15, TeleporterAttacker ×2 | 0.1 s (declares 1 s) | dying to spike explosion induces this buff on the player. Just a marker, probably irrelevant as well unless the coach wants to talk about dying to spike...|
| 4:47 | R3 spike 0:23.8 | `Buff_Vampire_X_Frenzy` | on Reyna B, by Reyna B via Empress (X) | Empress active | 60× in 8 match(es); on agent ×60; from Empress (X) ×60 | 9.6 s | empress active. boosted fire rate, boosted reload speed, autoheal on kill, invisible while dismissing|
| 6:49 | R4 0:22.1 | `Buff_Smonk_X_ReactiveRes_PreventTeamWipe` | on Clove A, by Clove A | Unknown. ~57 s on Clove; maybe the round cannot end while Not Dead Yet is still possible | 111× in 11 match(es); on agent ×111 | 56.4 s | while clove has ult, the team cannot be counted as team wiped until clove ult timer runs out. This is applied once clove gets her ult (reached max ult point)|
| 7:27 | R5 1:39.4 | `Buff_Global_BlockUsables` | on Hush A, by Hush A via Flow (C) | During Flow: cannot use other abilities/usables | 80× in 4 match(es); on agent ×80; from Flow (C) ×80 | 0.6 s | yes, while placing her anchor during that short subsecond delay she is forced to fly towards her anchor. Expires quickly because she can cast her flashbulb and displacement even while still flying through the air (since she retains momentum even after flying past her anchor position in 3d space) |
| 8:44 | R6 1:24.5 | `Buff_Clay_E_Expired` | on Raze B's Boom Bot (C), by Raze B via Boom Bot (C) | Boom Bot ran out (timed out) | 11× in 3 match(es); on utility ×11; from Boom Bot (C) ×11 | while the actor lives | boom bot expired rather than got shot out. |
| 8:53 | R6 1:15.8 | `Buff_Guide_X_Pack_Invisible` | on Skye A's Seekers (X) seeker, by Skye A via Seekers (X) | On a Seeker: hidden | 14× in 1 match(es); on utility ×14; from Seekers (X) ×14 | 1.9 s | seeker is hidden when far from its target|
| 8:54 | R6 1:14.5 | `Buff_Guide_X_Pack_SpeedBoost` | on Skye A's Seekers (X) seeker, by Skye A via Seekers (X) | On a Seeker: speed | 12× in 1 match(es); on utility ×12; from Seekers (X) ×12 | 0.6 s | not sure what this is for. likely just a basic speed boost applied when the Seekers are cast.|
| 13:14 | R9 1:12.4 | `Buff_Smonk_X_ReactiveRes_GhostForm` | on Clove B, by Clove B via Not Dead Yet (X) | Not Dead Yet: revived form | 49× in 11 match(es); on dead body ×49; from Not Dead Yet (X) ×49 | 2.7 s | ghost form, playing revive animation. After this clove will be able to move her ghost.|
| 13:14 | R9 1:12.4 | `Buff_Smonk_X_ReactiveRes_Start` | on Clove B, by Clove B via Not Dead Yet (X) | Not Dead Yet cast: revive starting | 49× in 11 match(es); on dead body ×49; from Not Dead Yet (X) ×49 | 1.5 s | the ult is starting, animation is starting|
| 13:15 | R9 1:10.9 | `Buff_Smonk_C_SpeedStim_NoVisuals` | on Clove B | Haste after the Not Dead Yet revive, without the visual | 49× in 11 match(es); on dead body ×49 | 1.2 s (declares 2 s) | she gets 2 seconds in her ghost form to reposition. Has haste to make repositioning easier. Declares 2s but ends in 1.2s because Clove can exit her ghost form early by pressing her ult key (default X) again.|
| 13:18 | R9 1:08.7 | `Buff_Smonk_X_FightingStateTracker` | on Clove B, by Clove B via Not Dead Yet (X) | Not Dead Yet: timer to get a kill or assist to stay alive | 45× in 11 match(es); on dead body ×45; from Not Dead Yet (X) ×45 | 2.0 s | not sure, but this time on the clock is the exact time Clove died to reyna. Doesnt seem very relevant unless we are missing some info? Might need more examples of this|
| 15:42 | R11 1:16.7 | `Buff_Vampire_E_Escaped_InvisAndInvuln` | on Reyna B, by Reyna B via Dismiss (E) | Dismiss: invisible and invulnerable | 20× in 6 match(es); on agent ×20; from Dismiss (E) ×20 | 1.1 s | invisible dismiss, because reyna is ulted(empress) which buffs her dismiss to become invisible.|
| 24:14 | R17 1:04.3 | `Buff_GumShoe_4_Chained` | on Reyna A, by Cypher B via Trapwire (C) | Caught by Trapwire: tethered | 26× in 8 match(es); on agent ×24, utility ×2; from Trapwire (C) ×26 | 0.7 s | reyna hit a cypher tripwire, which quickly kills momentum|
| 24:15 | R17 1:03.6 | `Buff_Gumshoe_TripWire_Zapped` | on Reyna A, by Cypher B via Trapwire (C) | Trapwire shock (concuss) when it goes off | 20× in 8 match(es); on agent ×18, utility ×2; from Trapwire (C) ×20 | 1.0 s (declares 1 s) | about 700ms after hitting a cypher trip, it zaps the victim. The victim is slowed temporarily, revealed for 1s (sova ping style), and the trip cannot be hit again until it rearms about 2-ish seconds after the zap|
| 25:39 | R18 0:59.1 | `Buff_Smonk_X_SuccessStateTracker` | on Clove B | Not Dead Yet succeeded (kill/assist in time) | 17× in 9 match(es); on dead body ×16, agent ×1 | 2.7 s | ult success, managed to get a kill or damage assist before the timer expires. |
| 26:36 | R19 1:31.1 | `Buff_Guide_4_Heal` | on Clove A, by Skye A via Regrowth (C) | Healed by Regrowth | 1× in 1 match(es); on agent ×1; from Regrowth (C) ×1 | 1.2 s | successfully healed by friendly skye for some health!|
| 26:45 | R19 1:22.5 | `Buff_Guide_X_DashSlow` | on Clove B, by Skye A via Seekers (X) | Seeker hit: short slow | 3× in 1 match(es); on agent ×3; from Seekers (X) ×3 | 1.0 s (declares 1 s) |seeker hit, dashes are temporarily shorter|
| 26:45 | R19 1:22.5 | `Buff_Guide_X_MovementSlow` | on Clove B, by Skye A via Seekers (X) | Seeker hit: slow | 3× in 1 match(es); on agent ×3; from Seekers (X) ×3 | 5.0 s (declares 5 s) |seeker hit, movespeed is temporarily slowed|
| 26:45 | R19 1:22.5 | `Buff_Guide_X_Pack_Nearsight` | on Clove B, by Skye A via Seekers (X) | Seeker hit: nearsighted | 3× in 1 match(es); on agent ×3; from Seekers (X) ×3 | 3.0 s (declares 3 s) | seeker hit, nearsighted|

## Replay 2 of 8: 23658ed5 (Haven), 31 effects

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:00 | R1 buy | `Buff_HealsFromAllyFlames` | on Phoenix B, by Phoenix B | Marks who is healed by Phoenix fire (Phoenix himself), all round | 100× in 3 match(es); on agent ×100 | 61.3 s | just cuz phoenix can only heal himself with his fire. no clue why it lasts 61.3 seconds. |
| 0:00 | R1 buy | `CanPickupBombBuff` | on Phoenix B | Player is allowed to pick up the spike (attackers while alive) | 2552× in 11 match(es); on agent ×2500, dead body ×52 | 61.3 s | welll you are probably correct, marks attackers as able to take the spike since defenders cant|
| 0:45 | R1 1:39.7 | `Buff_Hunter_BoltParent_BoltCharge` | on Sova A, by Sova A via Recon Bolt (E) | Charging a bolt (Recon/Shock) before firing | 387× in 6 match(es); on agent ×387; from Recon Bolt (E) ×210, Shock Bolt (Q) ×177 | 0.8 s | looks right to me? could denote the number of charges since sova can 0 charge 1 charge or 2 charge his dart when he shoots it as well as set it to 0 bounce 1 bounce or 2 bounce. If it only happens once in a while then probably not, if it happens 2-3 times every time a dart is shot, then i might be right|
| 0:50 | R1 1:35.0 | `Buff_Hunter_E_DroneTurnRate` | on Sova B's Owl Drone (C), by Sova B via Owl Drone (C) | On the Owl Drone: turning speed | 110× in 6 match(es); on utility ×110; from Owl Drone (C) ×110 | while the actor lives | correct|
| 0:50 | R1 1:35.0 | `Buff_Hunter_E_Drone_MinimapBlind` | on Sova B's Owl Drone (C), by Sova B via Owl Drone (C) | On the Owl Drone: no minimap while piloting | 110× in 6 match(es); on utility ×110; from Owl Drone (C) ×110 | 0.1 s | not sure what this does, but it definitely does not hide the minimap. Probably just a short imperceptible flicker of the minimap as the control passes from character to drone? |
| 0:51 | R1 1:33.7 | `Buff_Deadeye_E_PreventMovementAndUsing` | on Chamber A, by Chamber A via Rendezvous (E) | Rendezvous teleport in progress | 210× in 8 match(es); on agent ×210; from Rendezvous (E) ×210 | 0.1 s | correct|
| 0:54 | R1 1:30.2 | `Debuff_GrievousWounds` | on Jett B, by Phoenix A | On every damage instance, 2 s; probably blocks healing right after taking damage | 2089× in 11 match(es); on agent ×1879, utility ×182, dead body ×28; from Headhunter (Q) ×33 | 1.5 s (declares 2 s) | correct. ended early cuz jett died|
| 1:00 | R1 1:24.1 | `Buff_Phoenix_4_HealingFire_Production` | on Phoenix A, by Phoenix A via Hot Hands (E) | Phoenix healing in his own Hot Hands | 13× in 3 match(es); on agent ×13; from Hot Hands (E) ×13 | 8.0 s (declares 8 s) | correct, 8s is the time he heals for. Up to 50 hp if im not mistaken. No overheal.|
| 1:19 | R1 1:05.2 | `Debuff_Deadeye_SuppressionSlow` | on Chamber A, by Chamber A via Trademark (C) | Trademark slow | 45× in 8 match(es); on agent ×38, utility ×7; from Trademark (C) ×35, Tour de Force (X) ×10 | 2.0 s | correct. Also applied on the dead body of players killed by chamber's ultimate.|
| 2:15 | R2 1:23.8 | `Buff_Hunter_E_LockedOn` | on Sova B, by Sova A via Owl Drone (C) | Tagged by the Owl Drone dart: revealed | 45× in 6 match(es); on agent ×45; from Owl Drone (C) ×45 | 3.0 s | correct|
| 2:17 | R2 1:22.2 | `Buff_Global_MapRevealed` | on Clove B | Target revealed on the enemy minimap (Haunt, Recon Bolt, drone dart, camera dart, trips) | 312× in 11 match(es); on agent ×302, utility ×9, dead body ×1 | 0.8 s | correct|
| 2:21 | R2 1:17.6 | `Buff_Phoenix_4_FireDamage_NewMolotov` | on Clove B, by Phoenix A via Hot Hands (E) | Burning in Hot Hands | 23× in 3 match(es); on agent ×19, utility ×3, dead body ×1; from Hot Hands (E) ×23 | 0.8 s | correct|
| 3:26 | R3 1:22.3 | `Buff_Phoenix_Q_HealingFire_Production` | on Phoenix A, by Phoenix A via Blaze (C) | Phoenix healing in his own Blaze | 17× in 3 match(es); on agent ×17; from Blaze (C) ×17 | 8.0 s (declares 8 s) | correct|
| 3:37 | R3 1:11.3 | `Debuff_Disabled_OwnerDead` | on Cypher B's Spycam (E) camera placed, by Cypher B | Utility disabled because its owner died (Cypher camera/trips) | 60× in 9 match(es); on utility ×60 | while the actor lives | correct. probably this applies to spycam only, since i see you didnt mention it on trips. If it does apply on trips too then you are full correct i suppose|
| 5:15 | R4 1:18.7 | `Buff_Wraith_Q_NearsightMissile_Nearsight` | on Clove B, by Omen A via Paranoia (Q) | Hit by Paranoia: nearsighted | 24× in 1 match(es); on agent ×23, utility ×1; from Paranoia (Q) ×24 | 2.3 s (declares 2 s) | correct|
| 6:15 | R5 1:24.7 | `Buff_Phoenix_X_Death_Production` | on Phoenix A, by Phoenix A | Died during Run It Back: returning to the marker | 16× in 3 match(es); on agent ×16 | 1.0 s | correct|
| 6:15 | R5 1:24.7 | `Buff_Phoenix_X_SelfRes_Production` | on Phoenix A, by Phoenix A | Run It Back active | 16× in 3 match(es); on agent ×16 | 2.4 s | phoenix ult died. he is returning to his marker and playing a forced animation|
| 6:15 | R5 1:24.7 | `Buff_PreventFiring` | on Phoenix A, by Phoenix A | Cannot fire, e.g. during Run It Back's return | 10× in 3 match(es); on agent ×10 | 1.0 s | correct|
| 7:46 | R6 1:20.5 | `Buff_Phoenix_Q_FireDamage_NewMolotov` | on Phoenix B, by Phoenix A via Blaze (C) | Burning in Blaze | 20× in 3 match(es); on agent ×20; from Blaze (C) ×20 | 0.4 s | correct|
| 7:47 | R6 1:19.4 | `Buff_Wraith_E_ShortTeleport_Start` | on Omen A, by Omen A via Shrouded Step (C) | Shrouded Step teleport starting | 22× in 1 match(es); on agent ×22; from Shrouded Step (C) ×22 | 0.7 s | correct|
| 8:42 | R7 1:39.1 | `Buff_Global_UsingMap` | on Omen A, by Omen A via From the Shadows (X) | Looking at the map to target an ability (Omen From the Shadows; tablets?) | 4× in 1 match(es); on agent ×4; from From the Shadows (X) ×4 | 2.5 s | map targeting ability, used to point omen's ult teleport|
| 8:45 | R7 1:36.3 | `Buff_Wraith_X_GlobalTeleport_ArrivingOrDeparting` | on Omen A, by Omen A via From the Shadows (X) | From the Shadows: teleporting | 4× in 1 match(es); on agent ×4; from From the Shadows (X) ×4 | 1.5 s (declares 3 s) | correct, selected ult location and teleport has begun|
| 8:45 | R7 1:36.3 | `Buff_Wraith_X_GlobalTeleport_Skydome_Ally` | on Hush A, by Omen A via From the Shadows (X) | From the Shadows: ally screen effect | 20× in 1 match(es); on agent ×20; from From the Shadows (X) ×20 | 6.0 s (declares 6 s) | probably just the notification of the ult sound? There isnt any screen effect for allied players|
| 8:45 | R7 1:36.3 | `Buff_Wraith_X_GlobalTeleport_Skydome_Enemy` | on Phoenix B, by Omen A via From the Shadows (X) | From the Shadows: enemy screen effect (the 'Omen is coming' warning) | 19× in 1 match(es); on agent ×17, utility ×2; from From the Shadows (X) ×19 | 6.0 s (declares 6 s) | probably same thing as ally skydome, just notifying enemy with sound cue? But also omen ult smothers the enemy minimap just like fade ult does, so it might be this that marks the enemies for this? Since it is 6s it checks out as the "minimap hide" debuff.|
| 8:46 | R7 1:34.8 | `Buff_Wraith_X_GlobalTeleport_CancelForm` | on Omen A, by Omen A via From the Shadows (X) | From the Shadows: shade form that can be cancelled | 4× in 1 match(es); on agent ×4; from From the Shadows (X) ×4 | 1.6 s | correct|
| 10:09 | R8 1:27.4 | `Buff_Hunter_X_Ability_LaserMultiCharge_Equipped` | on Sova B, by Sova B via Hunter's Fury (X) | Hunter's Fury equipped | 21× in 6 match(es); on agent ×21; from Hunter's Fury (X) ×21 | 5.9 s | correct|
| 10:10 | R8 1:26.6 | `Buff_Global_CriticalDanger_Infinite` | on Jett B, by Sova B | Target sees a danger warning while being revealed (e.g. Recon Bolt scanning) | 97× in 6 match(es); on agent ×89, utility ×8; from Orbital Strike (X) ×4 | 0.6 s | Target has a warning on his screen, usually marking warning that you will be hit by ultimate. In this case it is from the sova ulting, because it doesn't discriminate between ally or foe, anyone in sova ult path will have this danger indicator. There are some other ults that also do this, for example brimstone's ult|
| 10:10 | R8 1:26.6 | `Buff_Hunter_X_Ability_LaserCharge` | on Sova B, by Sova B via Hunter's Fury (X) | Hunter's Fury: charging a blast | 60× in 6 match(es); on agent ×60; from Hunter's Fury (X) ×60 | 1.0 s | correct|
| 10:11 | R8 1:25.6 | `Buff_Hunter_Ult_Revealed` | on Omen A, by Sova B | Hit by Hunter's Fury: revealed | 22× in 6 match(es); on agent ×21, utility ×1 | 1.2 s (declares 1.2 s) | correct|
| 13:45 | R10 1:02.5 | `JumpLandSlowGameplayBuff` | on Hush A, by Hush A | Slowed briefly after landing from a jump | 7× in 3 match(es); on agent ×7 | 0.5 s (declares 0.5 s) | slowed briefly because damage was taken from a high fall|
| 17:13 | R12 spike 0:32.9 | `Buff_Paprika_X_BigLevitate` | on Clove B, by Hush A via Suspension (X) | Suspended by Suspension | 11× in 4 match(es); on agent ×11; from Suspension (X) ×11 | 2.3 s (declares 4 s) | correct|

## Replay 3 of 8: fddf5e34 (Corrode), 21 effects

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:51 | R1 1:33.9 | `Buff_Stealth_Beacon` | on Yoru B's Gatecrash (E) tether placed, by Yoru B | On the Gatecrash tether | 100× in 3 match(es); on utility ×100 | while the actor lives | |
| 0:51 | R1 1:33.9 | `Buff_Stealth_BeaconCloak` | on Yoru B's Gatecrash (E) tether placed, by Yoru B | Gatecrash tether hidden from enemies | 100× in 3 match(es); on utility ×100 | 11.6 s | |
| 0:58 | R1 1:26.2 | `Buff_Stealth_4_DecoyBuffs` | on Yoru B's Fakeout (C), by Yoru B via Fakeout (C) | On the Fakeout decoy | 50× in 3 match(es); on utility ×50; from Fakeout (C) ×50 | while the actor lives | |
| 1:11 | R1 1:13.9 | `Buff_Stealth_E_Expired` | on Yoru B's Gatecrash (E) tether placed, by Yoru B via Gatecrash (E) | Gatecrash tether expired | 35× in 3 match(es); on utility ×35; from Gatecrash (E) ×35 | while the actor lives | |
| 1:12 | R1 1:12.6 | `Debuff_Thorne_SlowField` | on Clove A, by Sage B via Slow Orb (Q) | Slow Orb slow | 24× in 1 match(es); on agent ×17, dead body ×4, utility ×3; from Slow Orb (Q) ×24 | 1.1 s | |
| 2:31 | R2 1:24.2 | `Buff_PlasmaArmor_Regening` | on Chamber A, by Chamber A | Regen Shield armor regenerating | 169× in 11 match(es); on agent ×164, dead body ×5 | 1.2 s | |
| 3:28 | R3 1:34.2 | `Buff_Thorne_Q_AllyHeal_v2` | on Yoru B, by Sage B via Healing Orb (E) | Healed by Sage (ally heal) | 7× in 1 match(es); on agent ×7; from Healing Orb (E) ×7 | 5.0 s (declares 5 s) | |
| 3:30 | R3 1:31.9 | `Buff_Terra_C_TimeSlowGrenade_Slow` | on Fade B's Prowler (C), by Waylay A via Saturate (C) | Saturate slow | 17× in 3 match(es); on agent ×16, utility ×1; from Saturate (C) ×17 | 3.0 s (declares 3 s) | |
| 3:55 | R3 1:07.4 | `Buff_PreventUsing` | on Yoru B, by Yoru B via Gatecrash (E) | Cannot use abilities/items for a moment (Gatecrash teleport) | 122× in 4 match(es); on agent ×121, dead body ×1; from Gatecrash (E) ×111, Dimensional Drift (X) ×10 | 0.0 s | |
| 3:55 | R3 1:07.4 | `Buff_Stealth_E_Teleport_Start` | on Yoru B, by Yoru B via Gatecrash (E) | Gatecrash teleport starting | 39× in 3 match(es); on agent ×38, dead body ×1; from Gatecrash (E) ×39 | 0.5 s | |
| 4:46 | R4 buy | `Buff_MG_FiringRate` | on Chamber A, by Chamber A | Machine gun (Ares/Odin) fire rate ramping up while firing | 32× in 5 match(es); on agent ×32 | 0.9 s | |
| 5:31 | R4 1:20.8 | `Buff_Thorne_Q_SelfHeal_v2` | on Sage B, by Sage B via Healing Orb (E) | Sage healing herself | 3× in 1 match(es); on agent ×3; from Healing Orb (E) ×3 | 5.0 s (declares 5 s) | |
| 8:38 | R5 1:00.3 | `Buff_Nox_PreventFire` | on Reyna A | Steel Garden: cannot fire the jammed weapon | 11× in 3 match(es); on agent ×11 | 1.9 s (declares 8 s) | |
| 10:16 | R6 1:09.8 | `BombInteractionBlockEquipping` | on Yoru B, by Yoru B | Cannot pick up/plant the spike during Dimensional Drift (10 s) | 10× in 3 match(es); on agent ×10 | 10.0 s | |
| 10:16 | R6 1:09.8 | `Buff_Stealth_Cloaked` | on Yoru B, by Yoru B via Dimensional Drift (X) | Dimensional Drift: in the other dimension | 10× in 3 match(es); on agent ×10; from Dimensional Drift (X) ×10 | 10.0 s | |
| 10:16 | R6 1:09.8 | `Buff_Stealth_X_BlockEquip` | on Yoru B, by Yoru B | Dimensional Drift: cannot equip weapons | 10× in 3 match(es); on agent ×10 | 10.0 s | |
| 10:17 | R6 1:08.8 | `Buff_Stealth_FullCloak` | on Yoru B, by Yoru B via Dimensional Drift (X) | Dimensional Drift: fully invisible | 10× in 3 match(es); on agent ×10; from Dimensional Drift (X) ×10 | 9.1 s | |
| 10:17 | R6 1:08.8 | `Buff_Stealth_Invulnerable` | on Yoru B, by Yoru B via Dimensional Drift (X) | Dimensional Drift: cannot be hurt | 10× in 3 match(es); on agent ×10; from Dimensional Drift (X) ×10 | 9.1 s | |
| 12:21 | R7 spike 0:36.2 | `Buff_Resurrect_OneFrameDurationInvincible` | on Clove B, by Clove B | One-frame invincibility on a revive (Not Dead Yet, Resurrection) | 52× in 11 match(es); on dead body ×52 | 0.0 s (declares 0 s) | |
| 14:15 | R8 0:36.9 | `Buff_Thorne_X_ResurrectingPlayer_Invulnerability_Production` | on Yoru B, by Sage B via Resurrection (X) | Invulnerable right after being resurrected | 3× in 1 match(es); on dead body ×3; from Resurrection (X) ×3 | 2.0 s (declares 2 s) | |
| 14:15 | R8 0:36.9 | `Buff_Thorne_X_ResurrectingPlayer_Production` | on Yoru B, by Sage B via Resurrection (X) | Being resurrected | 3× in 1 match(es); on dead body ×3; from Resurrection (X) ×3 | 3.3 s (declares 3.3 s) | |

## Replay 4 of 8: e6378fc0 (Corrode), 13 effects

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:44 | R1 buy | `Buff_Sprinter_E_Sprint_SpeedBoost` | on Neon B, by Neon B via High Gear (E) | High Gear sprinting | 457× in 2 match(es); on agent ×457; from High Gear (E) ×457 | 0.8 s | |
| 1:09 | R1 1:15.3 | `Buff_Pine_Radeater_HadUtilDestroyed` | on Vyse A, by Veto B via Interceptor (E) | Interceptor destroyed this player's utility | 4× in 1 match(es); on agent ×4; from Interceptor (E) ×4 | 2.0 s (declares 2 s) | |
| 1:54 | R2 buy | `Buff_Sprinter_CrouchSlide` | on Neon B, by Neon B via High Gear (E) | Slide | 280× in 2 match(es); on agent ×280; from High Gear (E) ×280 | 0.6 s | |
| 4:15 | R3 1:25.2 | `Debuff_Sprinter_SphereShock` | on Sova A, by Neon B via Relay Bolt (Q) | Concussed by Relay Bolt | 20× in 2 match(es); on agent ×16, utility ×4; from Relay Bolt (Q) ×20 | 2.5 s (declares 2.5 s) | |
| 6:46 | R4 spike 0:38.5 | `Buff_Terra_X_DelayedBeam_Cast` | on Waylay B, by Waylay B via Convergent Paths (X) | Convergent Paths being cast | 8× in 3 match(es); on agent ×8; from Convergent Paths (X) ×8 | 1.0 s (declares 1 s) | |
| 6:48 | R4 spike 0:36.9 | `Buff_Terra_X_DelayedBeam_SelfStim` | on Waylay B, by Waylay B via Convergent Paths (X) | Convergent Paths: Waylay's speed boost | 8× in 3 match(es); on agent ×8; from Convergent Paths (X) ×8 | 6.3 s (declares 7 s) | |
| 8:27 | R5 0:50.3 | `Buff_Pine_Q_Deafen` | on Jett A, by Veto B via Chokehold (Q) | Caught by Chokehold: deafened | 1× in 1 match(es); on agent ×1; from Chokehold (Q) ×1 | 4.4 s | |
| 8:27 | R5 0:50.3 | `Buff_Pine_Q_Decay` | on Jett A, by Veto B via Chokehold (Q) | Caught by Chokehold: decay | 1× in 1 match(es); on agent ×1; from Chokehold (Q) ×1 | 4.4 s | |
| 9:35 | R6 1:09.4 | `Buff_Sprinter_X_UltimateActive` | on Neon B, by Neon B via Overdrive (X) | Overdrive active | 4× in 2 match(es); on agent ×4; from Overdrive (X) ×4 | 6.6 s | |
| 9:50 | R6 0:54.5 | `Buff_Global_Stim` | on Veto B, by Veto B via Evolution (X) | Evolution: combat stim | 2× in 1 match(es); on agent ×2; from Evolution (X) ×2 | 31.2 s | |
| 9:50 | R6 0:54.5 | `Buff_Pine_X_SelfBuffHoTVers` | on Veto B, by Veto B via Evolution (X) | Evolution: healing over time | 1× in 1 match(es); on agent ×1; from Evolution (X) ×1 | 2.2 s | |
| 9:50 | R6 0:54.5 | `Buff_Pine_X_SelfBuff_Immunity` | on Veto B, by Veto B via Evolution (X) | Evolution: immune to debuffs | 2× in 1 match(es); on agent ×2; from Evolution (X) ×2 | 31.2 s | |
| 11:10 | R7 1:19.1 | `Buff_Pine_4_Immobile` | on Veto B, by Veto B via Crosscut (C) | Crosscut teleport in progress | 12× in 1 match(es); on agent ×12; from Crosscut (C) ×12 | 0.8 s | |

## Replay 5 of 8: 8940f8ca (Lotus), 12 effects

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:10 | R1 buy | `Debuff_RopeAscender` | on Reyna A via BP_RopeAscender2 | On a rope/ascender | 180× in 3 match(es); on agent ×180; from BP_RopeAscender4 ×67, BP_RopeAscender6 ×58 | 0.7 s | |
| 0:50 | R1 1:34.2 | `Buff_Smonk_PostDeathAttributes` | on Clove (dead form), by Clove B | Clove's dead (post-death) form | 375× in 11 match(es); on agent ×375 | 0.8 s | |
| 1:01 | R1 1:23.7 | `Buff_Nox_Wall_TriggeringPlayerAssistTail` | on Cypher A, by Vyse B via Shear (Q) | Triggered Shear: kills on this player credit Vyse for 8 s | 31× in 4 match(es); on agent ×31; from Shear (Q) ×31 | 8.0 s (declares 8 s) | |
| 1:07 | R1 1:17.8 | `Buff_BountyHunter_4_IncreasedTagging` | on Fade B's Prowler (C), by Fade B via Prowler (C) | On the Prowler: slowed more by bullets | 219× in 5 match(es); on utility ×219; from Prowler (C) ×219 | while the actor lives | |
| 1:08 | R1 1:16.6 | `BuffSilentDrop` | on Hush A | Dropped from a height silently (walk-key drop), 0.5 s | 5× in 1 match(es); on agent ×5 | 0.5 s (declares 0.5 s) | |
| 1:09 | R1 1:15.4 | `Buff_BountyHunter_4_Wolf_SpeedBoostUntrailed` | on Fade B's Prowler (C), by Fade B via Prowler (C) | Prowler's speed without a trail | 96× in 5 match(es); on utility ×96; from Prowler (C) ×96 | 0.5 s | |
| 2:03 | R2 1:33.4 | `Buff_BountyHunter_4_Wolf_SpeedBoost` | on Fade A's Prowler (C), by Fade A via Prowler (C) | Prowler running faster along a trail | 14× in 5 match(es); on utility ×14; from Prowler (C) ×14 | 1.8 s | |
| 5:34 | R4 1:12.5 | `Buff_Global_Danger_Infinite` | on Fade B, by Fade A via Nightfall (X) | Target sees a danger warning (e.g. Nightfall wave coming) | 119× in 5 match(es); on agent ×109, utility ×9, dead body ×1; from Nightfall (X) ×61, Relay Bolt (Q) ×40 | 1.0 s | |
| 5:35 | R4 1:11.7 | `Buff_BountyHunter_Deafen` | on Vyse B, by Fade A via Nightfall (X) | Nightfall deafen | 35× in 5 match(es); on agent ×34, dead body ×1; from Nightfall (X) ×35 | 5.6 s (declares 8 s) | |
| 5:35 | R4 1:11.7 | `Buff_BountyHunter_X_Decay` | on Vyse B, by Fade A via Nightfall (X) | Nightfall decay | 35× in 5 match(es); on agent ×34, dead body ×1; from Nightfall (X) ×35 | 5.6 s (declares 8 s) | |
| 5:35 | R4 1:11.7 | `Buff_BountyHunter_X_LeaveTrail` | on Vyse B, by Fade A via Nightfall (X) | Nightfall trail | 35× in 5 match(es); on agent ×34, dead body ×1; from Nightfall (X) ×35 | 5.6 s (declares 8 s) | |
| 11:00 | R8 1:19.0 | `Buff_Nox_X_Jammed` | on Reyna A, by Vyse B via Steel Garden (X) | Steel Garden: primary weapon jammed (8 s) | 8× in 3 match(es); on agent ×8; from Steel Garden (X) ×8 | 8.0 s | |

## Replay 6 of 8: ed3de5ec (Sunset), 12 effects

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:55 | R1 1:29.1 | `Debuff_Grenadier_C_SuppressionLong` | on Chamber A, by KAY/O B via ZERO/point (E) | Suppressed by ZERO/point (8 s) | 21× in 1 match(es); on agent ×21; from ZERO/point (E) ×21 | 8.0 s (declares 8 s) | |
| 3:29 | R3 1:24.7 | `Buff_Smonk_Q_Decay` | on KAY/O B, by Clove A via Meddle (Q) | Meddle decay (health drained, can regenerate) | 12× in 6 match(es); on agent ×12; from Meddle (Q) ×12 | 5.0 s (declares 5 s) | |
| 4:27 | R4 1:29.9 | `Buff_Vampire_E_Escaped_InvulnOnly` | on Reyna A, by Reyna A via Dismiss (E) | Dismiss: invulnerable only | 31× in 7 match(es); on agent ×31; from Dismiss (E) ×31 | 1.1 s | |
| 6:02 | R5 1:35.9 | `Buff_Downed_DeathResist` | on KAY/O B, by KAY/O B | Downed during NULL/cmd instead of dying | 3× in 1 match(es); on agent ×3 | 9.5 s | |
| 6:02 | R5 1:35.9 | `Buff_GrenadierEmpowered` | on KAY/O B, by KAY/O B via NULL/cmd (X) | NULL/cmd active (overloaded, faster fire) | 3× in 1 match(es); on agent ×3; from NULL/cmd (X) ×3 | 4.3 s (declares 12 s) | |
| 6:02 | R5 1:36.1 | `Debuff_Grenadier_X_Suppression` | on Chamber A, by KAY/O B via NULL/cmd (X) | Suppressed by NULL/cmd pulses | 11× in 1 match(es); on agent ×11; from NULL/cmd (X) ×11 | 7.3 s (declares 4 s) | |
| 12:52 | R9 1:34.5 | `Buff_Smonk_X_ReactiveRes_InDeathCastWindow` | on Clove B, by Clove B | Window after dying in which Not Dead Yet can be cast | 66× in 11 match(es); on dead body ×66 | 0.9 s | |
| 16:12 | R11 1:30.3 | `Buff_Downed_PreventSwitching` | on KAY/O B | Downed: cannot switch weapons | 2× in 1 match(es); on agent ×2 | 4.4 s | |
| 16:12 | R11 1:30.3 | `Buff_Grenadier_PoweredDown` | on KAY/O B, by KAY/O B | KAY/O downed (powered down) | 2× in 1 match(es); on agent ×2 | 4.4 s | |
| 16:15 | R11 1:26.7 | `Buff_Grenadier_AllyRechargingUsable` | on Cypher B | Ally holding the revive on KAY/O | 1× in 1 match(es); on agent ×1 | 1.5 s | |
| 16:15 | R11 1:26.7 | `Buff_Grenadier_X_Recharging` | on KAY/O B, by KAY/O B via NULL/cmd (X) | Ally reviving downed KAY/O | 1× in 1 match(es); on agent ×1; from NULL/cmd (X) ×1 | 1.5 s | |
| 16:17 | R11 1:25.2 | `Buff_Grenadier_Reviving` | on KAY/O B, by KAY/O B via NULL/cmd (X) | Downed KAY/O being revived | 1× in 1 match(es); on agent ×1; from NULL/cmd (X) ×1 | 1.6 s | |

## Replay 7 of 8: cddc7d5b (Sunset), 8 effects

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:56 | R1 1:28.1 | `Buff_Sarge_E_SpeedStim` | on Sova B, by Brimstone B via Stim Beacon (C) | Inside Stim Beacon: rapid fire / speed | 60× in 1 match(es); on agent ×60; from Stim Beacon (C) ×60 | 2.0 s | |
| 0:56 | R1 1:28.2 | `Buff_Wushu_4_SmokeNearsight` | on Jett B, by Jett B via Cloudburst (C) | Inside Cloudburst: vision blocked | 135× in 9 match(es); on agent ×116, dead body ×15, utility ×4; from Cloudburst (C) ×135 | 0.8 s | |
| 0:56 | R1 1:28.7 | `SmokeBombCastingBuff` | on Jett B, by Jett B via Cloudburst (C) | Guiding a smoke/projectile while holding the key (Cloudburst, Suspension) | 169× in 10 match(es); on agent ×169; from Cloudburst (C) ×155, Suspension (X) ×14 | 0.3 s | |
| 0:57 | R1 1:28.0 | `Buff_Sarge_4_SmokeNearsight_Production` | on Vyse A, by Brimstone B via Sky Smoke (E) | Inside a Sky Smoke: vision blocked | 101× in 1 match(es); on agent ×95, utility ×4, dead body ×2; from Sky Smoke (E) ×101 | 1.6 s | |
| 0:57 | R1 1:27.4 | `Buff_Sarge_E_SpeedStim_Child_Tail` | on Sova B, by Brimstone B via Stim Beacon (C) | Stim Beacon effect lingering 4 s after leaving | 57× in 1 match(es); on agent ×57; from Stim Beacon (C) ×57 | 4.0 s (declares 4 s) | |
| 3:19 | R2 spike 0:23.8 | `Buff_Gumshoe_RecentlyRevealed` | on Phoenix A, by Cypher B via Spycam (E) | Tagged by the Spycam dart: revealed in pulses | 49× in 7 match(es); on agent ×49; from Spycam (E) ×45 | 2.0 s (declares 2 s) | |
| 3:20 | R2 spike 0:22.8 | `Buff_RemoveObject` | on Phoenix A | Picking up one's own placed utility (trap, camera, wire) | 28× in 7 match(es); on agent ×28 | 1.5 s | |
| 13:16 | R9 1:19.3 | `Buff_Sarge_X_OrbitalStrikeDamage_Production` | on Clove A, by Brimstone B via Orbital Strike (X) | Taking Orbital Strike damage | 3× in 1 match(es); on agent ×3; from Orbital Strike (X) ×3 | 0.7 s | |

## Replay 8 of 8: ea9ef6ef (Summit), 7 effects

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:50 | R1 1:34.1 | `Buff_Terra_E_RewindTime_Channeling` | on Waylay A, by Waylay A via Refract (E) | Refract: about to return | 35× in 3 match(es); on agent ×35; from Refract (E) ×35 | 0.1 s | |
| 0:51 | R1 1:34.0 | `Buff_Terra_E_RewindTime_Rewinding` | on Waylay A, by Waylay A via Refract (E) | Refract: returning to the placed point | 19× in 3 match(es); on agent ×19; from Refract (E) ×19 | 0.8 s | |
| 0:56 | R1 1:28.4 | `Buff_Global_BlockAscenderAndSpikeUse` | on Jett B, by Jett B via Tailwind (E) | During a dash (Jett Tailwind, Waylay Lightspeed, ...): cannot use ropes or the spike | 253× in 10 match(es); on agent ×253; from Tailwind (E) ×228, Lightspeed (Q) ×25 | 0.5 s | |
| 1:10 | R1 spike 0:42.1 | `Buff_BountyHunter_Q_Decay` | on Jett B, by Fade A via Seize (Q) | Seize decay | 63× in 5 match(es); on agent ×62, utility ×1; from Seize (Q) ×63 | 4.7 s | |
| 1:10 | R1 spike 0:42.1 | `Buff_BountyHunter_Q_Paranoia_TetherGrenade` | on Jett B, by Fade A via Seize (Q) | Held by Seize (cannot leave, deafened) | 63× in 5 match(es); on agent ×62, utility ×1; from Seize (Q) ×63 | 4.7 s (declares 5.2 s) | |
| 8:29 | R6 spike 0:44.5 | `Buff_Terra_X_DelayedBeam_Slow` | on Fade B, by Waylay A via Convergent Paths (X) | Hit by Convergent Paths: slowed | 9× in 2 match(es); on agent ×9; from Convergent Paths (X) ×9 | 6.0 s (declares 6 s) | |
| 19:55 | R15 buy | `Buff_PreventUsingLoreItems` | on Clove A, by Clove A | Cannot use cosmetic/lore items for a moment | 1× in 1 match(es); on agent ×1 | 3.3 s | |
