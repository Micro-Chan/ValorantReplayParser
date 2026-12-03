# Effect tagging worklist (round 2)

Every buff/debuff still unconfirmed in the six 13.11 replays you can still watch (111 effects). Round 1 answers
(replays 2d6adab6 and 23658ed5) are in GAME_SEMANTICS.md; 13.10-only effects that no 13.11 replay shows are listed at
the end and wait for a future replay. Fill in **Answer** ("ok", a correction, or "can't tell"); confirmed results move
to GAME_SEMANTICS.md. Assist effects, plant/interact holds and everything already confirmed are left out.

Columns: **Replay time** = the viewer's readout. **Round / clock** = round timer, or `spike m:ss` after a plant.
**Look at** = who has the effect and who caused it (team A started on defence, B on attack; `X's Y` = a piece of X's
utility). **Seen** = starts across the six replays. **Lasts** = median time active.

**Custom game d7a4a708:** two players swapping agents, so names below say who, not which side: **(friend)** =
`d8c825fd` (Clove, Astra, Breach, Deadlock, Harbor, Iso, Miks, Tejo, Veto, Viper), **(you)** = `e13ff3e3` (Cypher,
Sage, Yoru). Players respawn mid-round, and once the round timer runs out the clock stays at `0:00.0` while play goes on.

## Matches

| Match | Map | Length | Team A | Team B |
|---|---|---|---|---|
| d7a4a708 | Breeze | 00:29:17 | your friend (d8c825fd), agents swapped | **you (e13ff3e3)**, agents swapped |
| 84e3c0a1 | Bind | 00:34:50 | Hush (2ff75314), Clove (6676e879), Fade (1857429b), Yoru (d72842e9), Chamber (63eade8a) | Chamber (d8c825fd), Jett (463c1d61), **Cypher (you)**, Clove (c041a4d6), Gekko (418a5e55) |
| 441b7788 | Haven | 00:28:34 | Sova (9256912d), Hush (1ef9ccab), Jett (418a5e55), **Chamber (you)**, Clove (d8c825fd) | Sova (89bd99f6), Killjoy (7bc8ad5c), Reyna (9effe47b), Clove (48aa78f6), Jett (3c304bb7) |
| 1bdffde3 | Summit | 00:35:44 | Chamber (ec54fc43), Hush (16975b64), Fade (701c0a3c), Jett (feebbee6), Clove (ed4f1485) | **Cypher (you)**, Fade (3201f9b3), Phoenix (e4d31e86), Omen (2ab155e9), Reyna (418a5e55) |
| d34d9146 | Bind | 00:28:33 | Chamber (a6e61c9c), Raze (c3030eaa), **Cypher (you)**, Clove (418a5e55), Hush (d8c825fd) | Jett (1789e04b), Chamber (042d8575), Skye (5a302522), Clove (0809a9e4), Reyna (b05625ae) |
| 323cb5b5 | Abyss | 00:26:19 | Chamber (ec54fc43), Yoru (884978a1), Omen (683e1abe), Sova (59691642), Jett (218c46df) | Sova (d8c825fd), Hush (d05420ac), Clove (ec29e870), **Cypher (you)**, Jett (418a5e55) |

## Ability names to check

Added from the asset names. Names in *italics* are guesses I could not settle (Harbor's kit after the rework, Miks).
Check the name and key against the first use.

| Agent | Ability (key) | First use | Uses | Answer |
|---|---|---|---|---|
| Astra | Gravity Well (C) | d7a4a708 R5 0:13.6 (3:51) | 2 | correct|
| Astra | Nova Pulse (Q) | d7a4a708 R5 0:08.2 (3:57) | 2 | correct|
| Astra | Nebula (E) | d7a4a708 R5 1:17.3 (2:48) - Dissipate (fake smoke) | 6 | correct name. But this was a fake smoke, this was not Nebula. Target a star and press F to recall the star, will place a fake smoke on it. Pressing E creates a real smoke. The timestamp given in this one was for a fake smoke, recalled by pressing F on a star|
| Astra | Astral Form / Cosmic Divide (X) | d7a4a708 R5 1:27.8 (2:37) - star placed | 14 | correct|
| Breach | Aftershock (C) | d7a4a708 R6 1:16.0 (5:40) | 4 | correct|
| Breach | Flashpoint (Q) | d7a4a708 R7 0:48.8 (6:46) | 2 | correct|
| Breach | Fault Line (E) | d7a4a708 R6 1:20.7 (5:36) | 3 | correct|
| Breach | Rolling Thunder (X) | d7a4a708 R7 0:23.6 (7:11) | 3 | correct|
| Deadlock | GravNet (C) | d7a4a708 R8 1:27.0 (8:36) | 6 | correct|
| Deadlock | Sonic Sensor (Q) | d7a4a708 R8 0:57.5 (9:06) - sensor placed | 2 | correct|
| Deadlock | Barrier Mesh (E) | d7a4a708 R8 1:22.3 (8:41) | 1 | correct|
| Deadlock | Annihilation (X) | d7a4a708 R8 1:34.0 (8:30) | 7 | correct|
| Gekko | Mosh Pit (C) | 84e3c0a1 R5 0:54.2 (7:42) | 11 | correct|
| Gekko | Wingman (Q) | 84e3c0a1 R5 1:05.5 (7:30) | 13 | correct|
| Gekko | Dizzy (E) | 84e3c0a1 R1 1:15.2 (1:09) | 16 | correct|
| Gekko | Thrash (X) | 84e3c0a1 R8 1:20.4 (11:59) | 2 | correct|
| Harbor | *Storm Surge* (C) | d7a4a708 R11 1:35.6 (11:54) | 2 | correct|
| Harbor | *High Tide* (Q) | d7a4a708 R11 1:13.2 (12:17) | 1 | correct|
| Harbor | *Cove* (E) | d7a4a708 R11 0:55.9 (12:34) | 1 | correct|
| Harbor | *Reckoning* (X) | d7a4a708 R11 0:29.7 (13:00) - no use line; first effect `Buff_Global_SitewideUlt_Cast` | ? | ult name is correct. At 13:00 and 13:09 this ult was used.|
| Iso | Contingency (C) | d7a4a708 R12 1:26.7 (13:40) | 2 | correct|
| Iso | Undercut (Q) | d7a4a708 R12 1:32.8 (13:34) | 2 | correct|
| Iso | Double Tap (E) | d7a4a708 R12 1:37.3 (13:29) - shield up | 5 | correct|
| Iso | Kill Contract (X) | d7a4a708 R12 1:17.3 (13:49) | 6 | correct|
| Killjoy | Nanoswarm (C) | 441b7788 R3 1:28.1 (3:46) | 16 | correct|
| Killjoy | Alarmbot (Q) | 441b7788 R1 1:21.3 (1:03) | 18 | correct|
| Killjoy | Turret (E) | 441b7788 R1 1:37.1 (0:47) | 19 | correct|
| Killjoy | Lockdown (X) | 441b7788 R9 spike 0:40.4 (13:36) | 1 | correct|
| Miks | *Harmonize* (C) | d7a4a708 R13 1:01.8 (16:47) - no use line; first effect `Buff_Iris_Harmonize_Empower` | ? | yes this is harmonize, but the keybind is actually Q. This was used on a teammate(which buffs teammate AND miks). Harmonize was used on self(Miks) at 17:07|
| Miks | *Thumper* (Q) | d7a4a708 R13 1:30.9 (16:18) - concuss shot | 7 | Name is M-Pulse. Key is actually C. When C is pressed, equip M-Pulse. By default Mpulse is in concuss mode. Throwing this will throw out the mpulse bot, when it lands it will pulse 3 times, each pulse concusses players in it including allies. Right clicking after equipping swaps the Mpulse to heal mode and back, when in heal mode throwing it causes it to pulse 3 times after it lands, but instead of stun it heals players inside the radius. Can heal enemies.|
| Miks | *Smoke* (E) | d7a4a708 R13 0:30.7 (17:18) - smoke | 2 | Waveform is the right name.|
| Miks | *Sonic Wave* (X) | d7a4a708 R13 1:37.1 (16:11) - no use line; first effect `Buff_Iris_X_SonicWave_Cast` | ? | Bassquake is the name. Pressing X equips this ability, left clicking will activate the ult, creating a cone in front of Miks. After a casting delay/animation, Miks will clap, causing anyone inside this cone to be pushed back (away from Miks, in direction Miks is looking), slowed and deafened. Can hit allies. |
| Tejo | Stealth Drone (C) | d7a4a708 R14 1:02.4 (20:11) | 4 | correct|
| Tejo | Special Delivery (Q) | d7a4a708 R14 1:12.5 (20:01) | 2 | correct|
| Tejo | Guided Salvo (E) | d7a4a708 R14 1:19.6 (19:54) - missile | 5 | correct|
| Tejo | Armageddon (X) | d7a4a708 R14 1:39.2 (19:34) | 3 | correct|
| Viper | Snake Bite (C) | d7a4a708 R17 1:06.5 (24:57) | 25 | correct|
| Viper | Poison Cloud (Q) | d7a4a708 R17 1:15.1 (24:48) | 2 | correct|
| Viper | Toxic Screen (E) | d7a4a708 R17 1:36.7 (24:27) | 2 | correct|
| Viper | Viper's Pit (X) | d7a4a708 R17 0:54.9 (25:08) | 2 | correct|

## Replay 1 of 6: d7a4a708 (Breeze), 77 effects — done

Answers are in GAME_SEMANTICS.md and the catalog. The ability table above is done too.

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:19 | R1 1:32.3 | `Buff_Smonk_Q_Decay` | on Cypher (you), by Clove (friend) via Meddle (Q) | Meddle decay (health drained, can regenerate) | 9× in 5 replay(s); on agent ×9; from Meddle (Q) ×9 | 5.0 s (declares 5 s) | correct|
| 0:25 | R1 1:25.6 | `Buff_Smonk_PostDeathAttributes` | on Clove (dead form), by Clove (friend) | Clove's dead (post-death) form | 146× in 6 replay(s); on agent ×146 | 0.7 s | probably correct, but likely irrelevant |
| 1:39 | R3 spike 0:14.9 | `Buff_Resurrect_OneFrameDurationInvincible` | on Clove (friend), by Clove (friend) | One-frame invincibility on a revive (Not Dead Yet, Resurrection) | 25× in 6 replay(s); on agent ×25 | 0.0 s (declares 0 s) | probably correct, but likely irrelevant as Clove is invulnerable throughout almost her entire ult animation anyway. She only becomes tangible and shootable when she exits her ghost form. |
| 1:39 | R3 spike 0:15.2 | `Buff_Smonk_X_ReactiveRes_InDeathCastWindow` | on Clove (friend), by Clove (friend) | Window after dying in which Not Dead Yet can be cast | 29× in 6 replay(s); on dead body ×29 | 0.7 s | probably correct, but likely irrelevant |
| 2:19 | R5 buy | `Buff_Rift_HasEquippedTargetingForm` | on Astra, by Astra (friend) via Astral Form / Cosmic Divide (X) | In Astral Form (star placement view) | 8× in 1 replay(s); on agent ×8; from Astral Form / Cosmic Divide (X) ×8 | 11.5 s | no clue. Likely has to do with her astral form or cosmic divide. Almost definitely irrelevant.|
| 2:19 | R5 buy | `Buff_Rift_X_InvisAndIntangible` | on Astra, by Astra (friend) | Astra's body while in Astral Form: invisible and cannot be hit | 1× in 1 replay(s); on agent ×1 | while the actor lives | probably just her astral form specifically being invis and intangible. Since it would be a problem if they could shoot her astral form as it flies around to place stars in the map. Intangible because what if a random shot lands on her i guess?|
| 2:36 | R5 1:29.1 | `Buff_Rift_X_WorldTargeting_BlockJumpAndCrouch` | on Astra (friend), by Astra (friend) via Astral Form / Cosmic Divide (X) | Entering/leaving Astral Form: cannot jump or crouch | 7× in 1 replay(s); on agent ×7; from Astral Form / Cosmic Divide (X) ×7 | 1.8 s | likely correct|
| 3:51 | R5 0:13.6 | `Buff_Global_Danger_Infinite` | on Cypher (you), by Astra (friend) via Gravity Well (C) | Target sees a danger warning (e.g. Nightfall wave coming) | 43× in 3 replay(s); on agent ×39, utility ×4; from Nightfall (X) ×20, GravNet (C) ×6 | 1.0 s | yep. It appears if inside Astra's gravity well, disappears when it ends or if you manage to escape the suck area|
| 3:52 | R5 0:12.4 | `Debuff_Rift_4_Blackhole_JumpReduction` | on Cypher (you), by Astra (friend) via Gravity Well (C) | Pulled by Gravity Well: jump reduced | 2× in 1 replay(s); on agent ×2; from Gravity Well (C) ×2 | 2.0 s | correct, prevents simply jumping out of the suck once the suck begins|
| 3:54 | R5 0:10.4 | `Buff_Rift_4_Blackhole_Fragile` | on Cypher (you), by Astra (friend) via Gravity Well (C) | Gravity Well pull ended: Fragile (takes more damage) | 2× in 1 replay(s); on agent ×2; from Gravity Well (C) ×2 | 2.5 s (declares 2.5 s) | correct, Gravity Well applies vulnerable to any players inside its area when it ends|
| 5:35 | R6 1:21.0 | `Buff_Breach_E_Fissure_Charging` | on Breach (friend), by Breach (friend) via Fault Line (E) | Charging Fault Line (holding the key for range) | 3× in 1 replay(s); on agent ×3; from Fault Line (E) ×3 | 0.3 s | correct |
| 6:32 | R7 1:02.4 | `Buff_Thorne_Q_SelfHeal_v2` | on Sage (you), by Sage (you) via Healing Orb (E) | Sage healing herself | 1× in 1 replay(s); on agent ×1; from Healing Orb (E) ×1 | 5.0 s (declares 5 s) | correct|
| 7:10 | R7 0:24.2 | `Buff_Global_SitewideUlt_Cast` | on Breach (friend), by Breach (friend) via Rolling Thunder (X) | Casting a big area ult (Rolling Thunder, Reckoning): 1 s cast | 5× in 1 replay(s); on agent ×5; from Rolling Thunder (X) ×3, Reckoning (X) ×2 | 1.0 s (declares 1 s) | probably correct. Also probably not very relevant? Idk.|
| 7:16 | R7 0:19.0 | `Buff_Breach_X_Knockup` | on Sage (you), by Breach (friend) via Rolling Thunder (X) | Knocked up by Rolling Thunder (concussed) | 2× in 1 replay(s); on agent ×2; from Rolling Thunder (X) ×2 | 0.5 s (declares 0.5 s) | stun and knockup applied by ult, correct.|
| 8:37 | R8 1:26.3 | `Buff_Cable_4_Netted` | on Sage (you), by Deadlock (friend) via GravNet (C) | Caught by GravNet: forced to crouch until the net is removed | 6× in 1 replay(s); on agent ×6; from GravNet (C) ×6 | 3.4 s | correct, but gravnet also slows movement significantly and weakens jump like astra's gravity well does.|
| 8:38 | R8 1:25.2 | `Buff_RemoveObject` | on Sage (you) | Picking up one's own placed utility (trap, camera, wire) | 25× in 5 replay(s); on agent ×25 | 1.5 s | here it is removing deadlock's gravity net. The others are probably removing stuff like Cypher cam, since I probably tagged a few people with my cam who had to remove the tag? Idk would need other games to check|
| 9:16 | R8 0:47.6 | `Buff_Cable_Q_Concuss_VO_Trigger` | on Sage (you), by Deadlock (friend) via Sonic Sensor (Q) | Concussed by Sonic Sensor (voice-line trigger) | 1× in 1 replay(s); on agent ×1; from Sonic Sensor (Q) ×1 | 3.5 s (declares 3.5 s) | Correct, sage concussed by sonic sensor. Not sure what VO is, maybe its also a simultaneous trigger that tells the game to tell Deadlock to play a voiceline "Sensor tripped"?|
| 9:20 | R8 0:43.9 | `Buff_InCageGhost` | on Sage (you), by Deadlock (friend) via Annihilation (X) | Cocooned by Annihilation, pulled along the line | 6× in 1 replay(s); on agent ×4, utility ×2; from Annihilation (X) ×6 | 7.2 s | correct. The utility x2 is Yoru's clone being caught, most likely.|
| 9:20 | R8 0:43.9 | `Buff_InCageGhost_Blinded` | on Sage (you), by Deadlock (friend) via Annihilation (X) | Cocooned by Annihilation: cannot see | 6× in 1 replay(s); on agent ×4, utility ×2; from Annihilation (X) ×6 | 7.3 s | Correct. |
| 9:20 | R8 0:43.9 | `Buff_InCageGhost_Hide1P` | on Sage (you), by Deadlock (friend) via Annihilation (X) | Cocooned by Annihilation: own first-person view hidden | 6× in 1 replay(s); on agent ×4, utility ×2; from Annihilation (X) ×6 | 7.2 s | probably correct|
| 9:20 | R8 0:43.5 | `Buff_InCageGhost_Invis` | on Sage (you), by Deadlock (friend) via Annihilation (X) | Cocooned by Annihilation: player model hidden inside the cocoon | 6× in 1 replay(s); on agent ×4, utility ×2; from Annihilation (X) ×6 | 6.8 s | probably correct, no reason to morph the model to fit in cocoon when they can just turn it invisible|
| 9:20 | R8 0:43.9 | `Buff_InCageGhost_PreventEquippableDrops` | on Sage (you), by Deadlock (friend) via Annihilation (X) | Cocooned by Annihilation: drops no weapon if killed | 6× in 1 replay(s); on agent ×4, utility ×2; from Annihilation (X) ×6 | 7.2 s | wrong. This prevents the cocooned from dropping any of their guns or the spike|
| 10:40 | R10 1:34.6 | `Buff_Stealth_4_DecoyBuffs` | on Yoru (you)'s Fakeout (C), by Yoru (you) via Fakeout (C) | On the Fakeout decoy | 48× in 3 replay(s); on utility ×48; from Fakeout (C) ×48 | 8.2 s | No clue what this does. It was applied the moment the Fakeout decoy clone was placed by me. Probably irrelevant though.|
| 11:55 | R11 1:34.7 | `Buff_Mage_4_SplashGrenade_Nearsight` | on Yoru (you), by Harbor (friend) via Storm Surge (C) | Hit by Storm Surge: nearsighted | 2× in 1 replay(s); on agent ×2; from Storm Surge (C) ×2 | 2.0 s (declares 2 s) | correct|
| 11:55 | R11 1:34.7 | `Debuff_Mage_Slow` | on Yoru (you), by Harbor (friend) via Storm Surge (C) | Slowed by Storm Surge / Reckoning | 5× in 1 replay(s); on agent ×5; from Reckoning (X) ×3, Storm Surge (C) ×2 | 2.0 s (declares 2 s) | correct|
| 12:21 | R11 1:09.0 | `Debuff_Mage_Q_Slow` | on Yoru (you), by Harbor (friend) via High Tide (Q) | Crossing High Tide: slowed | 8× in 1 replay(s); on agent ×8; from High Tide (Q) ×8 | 0.6 s (declares 0.6 s) | correct|
| 12:21 | R11 1:09.1 | `Debuff_Mage_Slow_Child_Infinite` | on Yoru (you), by Harbor (friend) via High Tide (Q) | Inside High Tide / Reckoning water: slow while inside | 10× in 1 replay(s); on agent ×10; from High Tide (Q) ×8, Reckoning (X) ×2 | 0.1 s | Correct|
| 13:02 | R11 0:28.2 | `Buff_Mage_X_NearsightStrike` | on Yoru (you), by Harbor (friend) via Reckoning (X) | Hit by a Reckoning strike: concussed / nearsighted | 2× in 1 replay(s); on agent ×2; from Reckoning (X) ×2 | 3.0 s (declares 3 s) | Correct|
| 13:29 | R12 1:37.3 | `Buff_Sequoia_E_Invulnerability` | on Iso (friend), by Iso (friend) | Double Tap shield up: blocks one hit | 5× in 1 replay(s); on agent ×5 | 12.0 s | correct|
| 13:29 | R12 1:37.3 | `Buff_Sequoia_E_WreckingBall` | on Iso (friend), by Iso (friend) via Double Tap (E) | Double Tap active: next kill gives a shield | 6× in 1 replay(s); on agent ×6; from Double Tap (E) ×6 | 12.0 s (declares 12 s) | correct|
| 13:34 | R12 1:32.7 | `Buff_Sequoia_Q_Fragile` | on Yoru (you), by Iso (friend) via Undercut (Q) | Hit by Undercut: Fragile (takes more damage) | 2× in 1 replay(s); on agent ×2; from Undercut (Q) ×2 | 4.0 s (declares 4 s) | correct|
| 13:34 | R12 1:32.7 | `Debuff_Suppression` | on Yoru (you), by Iso (friend) via Undercut (Q) | Suppressed: cannot use abilities (Undercut) | 2× in 1 replay(s); on agent ×2; from Undercut (Q) ×2 | 4.0 s (declares 4 s) | correct|
| 13:59 | R12 1:07.4 | `Buff_Sequoia_X_TeleportToArena` | on Yoru (you), by Yoru (you) via Kill Contract (X) | Being pulled into the Kill Contract arena | 16× in 1 replay(s); on agent ×14, utility ×2; from Kill Contract (X) ×16 | 1.0 s |correct |
| 14:00 | R12 1:06.9 | `Buff_Sequoia_X_PersistentArenaBuff` | on Yoru (you), by Iso (friend) via Kill Contract (X) | Inside the Kill Contract arena | 8× in 1 replay(s); on agent ×7, utility ×1; from Kill Contract (X) ×8 | 5.4 s | correct|
| 16:11 | R13 1:37.1 | `Buff_Iris_X_SonicWave_Cast` | on Miks (friend), by Miks (friend) via Sonic Wave (X) | Casting Sonic Wave | 19× in 1 replay(s); on agent ×19; from Sonic Wave (X) ×19 | 1.6 s (declares 1.6 s) | correct|
| 16:13 | R13 1:35.5 | `Buff_Iris_X_SonicWave_Deafen` | on Yoru (you), by Miks (friend) via Sonic Wave (X) | Hit by Sonic Wave: deafened | 13× in 1 replay(s); on utility ×8, agent ×5; from Sonic Wave (X) ×13 | 8.0 s (declares 8 s) | correct|
| 16:13 | R13 1:35.5 | `Buff_Iris_X_SonicWave_Slow` | on Yoru (you), by Miks (friend) via Sonic Wave (X) | Hit by Sonic Wave: slowed | 13× in 1 replay(s); on utility ×8, agent ×5; from Sonic Wave (X) ×13 | 8.0 s (declares 8 s) | correct|
| 16:21 | R13 1:27.5 | `Buff_Iris_X_SonicWave_Deafen_AssistTail` | on Yoru (you), by Miks (friend) via Sonic Wave (X) | Sonic Wave assist window after the deafen | 7× in 1 replay(s); on agent ×5, utility ×2; from Sonic Wave (X) ×7 | 3.0 s (declares 3 s) | probably...? No way to confirm this as assists dont work properly without a 3rd player in the custom. But assists arent that important in the grand scheme of coaching, so technically not very relevant|
| 16:26 | R13 1:22.4 | `Buff_Thumper_HealOverTime` | on Yoru (you), by Miks (friend) via Thumper (Q) | Healed over time by Thumper's heal shot | 2× in 1 replay(s); on agent ×2; from Thumper (Q) ×2 | 2.8 s | correct, m-pulse(C) is healing|
| 16:47 | R13 1:01.8 | `Buff_Iris_Harmonize_Empower` | on Miks (friend), by Miks (friend) via Harmonize (C) | Empowered by Harmonize (8 s) | 10× in 1 replay(s); on agent ×10; from Harmonize (C) ×10 | 8.0 s (declares 8 s) | correct, self buff, grants haste and combat stim (shooting speed up)|
| 17:19 | R13 0:29.4 | `Buff_Iris_E_Assist_Smoke` | on Yoru (you), by Miks (friend) via Smoke (E) | Inside Miks's smoke (assist-eligible) | 6× in 1 replay(s); on agent ×6; from Smoke (E) ×6 | 1.1 s | correct|
| 18:59 | R13 0:00.0 | `BombInteractionBlockEquipping` | on Yoru (you), by Yoru (you) | Cannot pick up/plant the spike during Dimensional Drift (10 s) | 6× in 3 replay(s); on agent ×6 | 9.2 s | correct|
| 18:59 | R13 0:00.0 | `Buff_Stealth_Cloaked` | on Yoru (you), by Yoru (you) via Dimensional Drift (X) | Dimensional Drift: in the other dimension | 6× in 3 replay(s); on agent ×6; from Dimensional Drift (X) ×6 | 9.2 s | cant be seen inside Dimensional Drift|
| 18:59 | R13 0:00.0 | `Buff_Stealth_X_BlockEquip` | on Yoru (you), by Yoru (you) | Dimensional Drift: cannot equip weapons | 6× in 3 replay(s); on agent ×6 | 9.2 s | correct|
| 19:00 | R13 0:00.0 | `Buff_Stealth_FullCloak` | on Yoru (you), by Yoru (you) via Dimensional Drift (X) | Dimensional Drift: fully invisible | 6× in 3 replay(s); on agent ×6; from Dimensional Drift (X) ×6 | 8.2 s | After 1s of putting on mask, Yoru becomes fully invisible|
| 19:00 | R13 0:00.0 | `Buff_Stealth_Invulnerable` | on Yoru (you), by Yoru (you) via Dimensional Drift (X) | Dimensional Drift: cannot be hurt | 6× in 3 replay(s); on agent ×6; from Dimensional Drift (X) ×6 | 8.2 s | After mask is on and fully invis, Yoru cannot be shot at|
| 19:09 | R13 0:00.0 | `Buff_PreventUsing` | on Yoru (you), by Yoru (you) via Dimensional Drift (X) | Cannot use abilities/items for a moment (Gatecrash teleport) | 57× in 3 replay(s); on agent ×57; from Gatecrash (E) ×51, Dimensional Drift (X) ×6 | 0.0 s | Endlag of coming out of ult or TP. Cannot use abilities or items|
| 20:11 | R14 1:02.4 | `Buff_Cashew_4_SpiderBot_SpeedBoost` | on Tejo (friend)'s Stealth Drone (C), by Tejo (friend) via Stealth Drone (C) | Stealth Drone speed | 4× in 1 replay(s); on utility ×4; from Stealth Drone (C) ×4 | while the actor lives | Correct. Stealth drone is fast|
| 20:11 | R14 1:02.4 | `Buff_Cashew_4_Spider_Deploy` | on Tejo (friend), by Tejo (friend) via Stealth Drone (C) | Tejo deploying the Stealth Drone (taking control) | 4× in 1 replay(s); on agent ×4; from Stealth Drone (C) ×4 | 0.3 s | Correct|
| 20:11 | R14 1:02.4 | `Buff_Cashew_4_Spider_Forming` | on Tejo (friend)'s Stealth Drone (C), by Tejo (friend) via Stealth Drone (C) | Stealth Drone forming after deploy | 4× in 1 replay(s); on utility ×4; from Stealth Drone (C) ×4 | 0.3 s (declares 0.3 s) | Correct|
| 20:11 | R14 1:02.4 | `Buff_Cashew_4_Spider_Stealth` | on Tejo (friend)'s Stealth Drone (C), by Tejo (friend) via Stealth Drone (C) | Stealth Drone hidden from enemies | 4× in 1 replay(s); on utility ×4; from Stealth Drone (C) ×4 | while the actor lives | Correct|
| 20:11 | R14 1:02.4 | `Buff_Global_NoSelfDamage` | on Tejo (friend)'s Stealth Drone (C), by Tejo (friend) via Stealth Drone (C) | Utility cannot damage its own owner (Stealth Drone) | 4× in 1 replay(s); on utility ×4; from Stealth Drone (C) ×4 | while the actor lives | Correct|
| 20:11 | R14 1:01.9 | `Buff_Spider_DroneLock` | on Tejo (friend)'s Stealth Drone (C), by Tejo (friend) via Stealth Drone (C) | Stealth Drone locked (cannot move) while pulsing or exploding | 6× in 1 replay(s); on utility ×6; from Stealth Drone (C) ×6 | 0.1 s | Correct|
| 20:12 | R14 1:01.5 | `Buff_Cashew_Q_Spider_MovementDelay` | on Tejo (friend), by Tejo (friend) via Stealth Drone (C) | Tejo frozen briefly when taking control of the drone | 4× in 1 replay(s); on agent ×4; from Stealth Drone (C) ×4 | 0.2 s (declares 0.2 s) | endlag of dropping control of Stealth Drone either it was destroyed or it pulsed to scan and suppress|
| 20:16 | R14 0:57.3 | `Buff_Cashew_4_Suppression` | on Yoru (you), by Tejo (friend) via Stealth Drone (C) | Hit by the Stealth Drone pulse: suppressed and revealed | 1× in 1 replay(s); on agent ×1; from Stealth Drone (C) ×1 | 8.0 s (declares 8 s) | Correct|
| 21:32 | R16 1:29.1 | `Buff_Pine_Q_Deafen` | on Yoru (you), by Veto (friend) via Chokehold (Q) | Caught by Chokehold: deafened | 4× in 1 replay(s); on agent ×4; from Chokehold (Q) ×4 | 4.3 s | Correct|
| 21:32 | R16 1:29.1 | `Buff_Pine_Q_Decay` | on Yoru (you), by Veto (friend) via Chokehold (Q) | Caught by Chokehold: decay | 4× in 1 replay(s); on agent ×4; from Chokehold (Q) ×4 | 4.3 s | Correct|
| 21:36 | R16 1:25.1 | `Buff_Pine_4_Immobile` | on Veto (friend), by Veto (friend) via Crosscut (C) | Crosscut teleport in progress | 8× in 1 replay(s); on agent ×8; from Crosscut (C) ×8 | 0.8 s | Correct|
| 21:49 | R16 1:11.9 | `Buff_Pine_Radeater_HadUtilDestroyed` | on Yoru (you), by Veto (friend) via Interceptor (E) | Interceptor destroyed this player's utility | 3× in 1 replay(s); on agent ×3; from Interceptor (E) ×3 | 2.0 s (declares 2 s) | Correct|
| 21:54 | R16 1:06.5 | `Buff_Stealth_Beacon` | on Yoru (you)'s Gatecrash (E) tether sent, by Yoru (you) | On the Gatecrash tether | 57× in 3 replay(s); on utility ×57 | while the actor lives | Correct|
| 21:54 | R16 1:06.5 | `Buff_Stealth_BeaconCloak` | on Yoru (you)'s Gatecrash (E) tether sent, by Yoru (you) | Gatecrash tether hidden from enemies | 57× in 3 replay(s); on utility ×57 | 10.7 s | Correct|
| 22:10 | R16 0:50.6 | `Buff_Global_Stim` | on Veto (friend), by Veto (friend) via Evolution (X) | Evolution: combat stim | 1× in 1 replay(s); on agent ×1; from Evolution (X) ×1 | while the actor lives | Correct|
| 22:10 | R16 0:50.6 | `Buff_Pine_X_SelfBuff_Immunity` | on Veto (friend), by Veto (friend) via Evolution (X) | Evolution: immune to debuffs | 1× in 1 replay(s); on agent ×1; from Evolution (X) ×1 | while the actor lives | Correct, Veto is immune to utility in ult|
| 22:13 | R16 0:47.3 | `Buff_Pine_X_SelfBuffHoTVers` | on Veto (friend), by Veto (friend) via Evolution (X) | Evolution: healing over time | 6× in 1 replay(s); on agent ×6; from Evolution (X) ×6 | 0.9 s |Correct |
| 24:52 | R17 1:11.1 | `Buff_Global_SmokeNearsight` | on Yoru (you), by Viper (friend) via Poison Cloud (Q) | Inside a smoke: vision blocked (Poison Cloud) | 4× in 1 replay(s); on agent ×3, utility ×1; from Poison Cloud (Q) ×4 | 1.3 s | Correct, nearsighted|
| 24:52 | R17 1:11.1 | `Buff_Pandemic_Nearsight` | on Yoru (you), by Viper (friend) via Poison Cloud (Q) | Inside Poison Cloud: nearsighted | 4× in 1 replay(s); on agent ×3, utility ×1; from Poison Cloud (Q) ×4 | 1.3 s | Correct|
| 24:57 | R17 1:06.1 | `Buff_Pandemic_Acid_Fragile` | on Yoru (you), by Viper (friend) via Snake Bite (C) | In Snake Bite acid: Fragile (takes more damage) | 49× in 1 replay(s); on utility ×34, agent ×15; from Snake Bite (C) ×49 | 1.5 s | Correct, vulnerable|
| 24:57 | R17 1:06.1 | `Buff_Pandemic_Q_AcidDamage` | on Yoru (you), by Viper (friend) via Snake Bite (C) | Standing in Snake Bite acid: taking damage | 83× in 1 replay(s); on utility ×60, agent ×23; from Snake Bite (C) ×83 | 0.9 s | Correct|
| 25:04 | R17 0:59.8 | `Buff_Pandemic_Acid_Fragile_Tail` | on Yoru (you), by Viper (friend) via Snake Bite (C) | Fragile lingering 2 s after leaving Snake Bite | 43× in 1 replay(s); on utility ×28, dead body ×8, agent ×7; from Snake Bite (C) ×43 | 0.2 s (declares 2 s) | Correct|
| 25:08 | R17 0:54.9 | `Buff_Pandemic_X_Casting_Fast` | on Viper (friend), by Viper (friend) via Viper's Pit (X) | Casting Viper's Pit | 2× in 1 replay(s); on agent ×2; from Viper's Pit (X) ×2 | 1.4 s | Correct|
| 25:10 | R17 0:53.8 | `Buff_Pandemic_X_Nearsight_Vision` | on Viper (friend), by Viper (friend) via Viper's Pit (X) | Viper inside her own pit: limited vision (sees enemies outlined) | 4× in 1 replay(s); on agent ×4; from Viper's Pit (X) ×4 | 6.8 s | Correct|
| 25:23 | R17 0:40.0 | `Buff_Pandemic_Decay` | on Yoru (you), by Viper (friend) via Poison Cloud (Q) | Inside Viper's gas: decay (health drained, regenerates later) | 24× in 1 replay(s); on utility ×15, agent ×9; from Toxic Screen (E) ×21, Poison Cloud (Q) ×2 | 2.1 s | Correct|
| 26:05 | R17 0:00.0 | `Buff_Pandemic_X_Smokesite_MinimapVisionDisable` | on Yoru (you), by Viper (friend) via Viper's Pit (X) | Enemy inside Viper's Pit: minimap disabled | 1× in 1 replay(s); on agent ×1; from Viper's Pit (X) ×1 | 5.2 s | Correct|
| 28:02 | R19 1:38.4 | `Debuff_Thorne_SlowField` | on Viper (friend), by Sage (you) via Slow Orb (Q) | Slow Orb slow | 4× in 1 replay(s); on agent ×4; from Slow Orb (Q) ×4 | 2.3 s | Correct|
| 28:15 | R19 1:24.6 | `Buff_Thorne_Q_AllyHeal_v2` | on Viper (friend), by Sage (you) via Healing Orb (E) | Healed by Sage (ally heal) | 3× in 1 replay(s); on agent ×3; from Healing Orb (E) ×3 | 1.9 s (declares 5 s) | Correct|
| 28:44 | R20 1:19.9 | `Buff_Thorne_X_ResurrectingPlayer_Invulnerability_Production` | on Viper (friend), by Sage (you) via Resurrection (X) | Invulnerable right after being resurrected | 1× in 1 replay(s); on agent ×1; from Resurrection (X) ×1 | 2.0 s (declares 2 s) | Correct|
| 28:44 | R20 1:19.9 | `Buff_Thorne_X_ResurrectingPlayer_Production` | on Viper (friend), by Sage (you) via Resurrection (X) | Being resurrected | 1× in 1 replay(s); on agent ×1; from Resurrection (X) ×1 | 3.3 s (declares 3.3 s) | Correct|

## Replay 2 of 6: 84e3c0a1 (Bind), 23 effects — done

Answers are in GAME_SEMANTICS.md and the catalog.

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:48 | R1 1:36.9 | `Buff_Gumshoe_RecentlyRevealed` | on Chamber A, by Cypher B via Spycam (E) | Tagged by the Spycam dart: revealed in pulses | 18× in 4 replay(s); on agent ×18; from Spycam (E) ×17 | 2.0 s (declares 2 s) | Correct|
| 0:50 | R1 1:34.8 | `Buff_Stealth_E_Teleport_Start` | on Yoru A, by Yoru A via Gatecrash (E) | Gatecrash teleport starting | 19× in 2 replay(s); on agent ×19; from Gatecrash (E) ×19 | 0.5 s | Correct|
| 0:56 | R1 1:28.9 | `Buff_BountyHunter_4_IncreasedTagging` | on Fade A's Prowler (C), by Fade A via Prowler (C) | On the Prowler: slowed more by bullets | 88× in 2 replay(s); on utility ×88; from Prowler (C) ×88 | while the actor lives | Correct|
| 0:58 | R1 1:26.3 | `Buff_Global_BlockAscenderAndSpikeUse` | on Jett B, by Jett B via Tailwind (E) | During a dash (Jett Tailwind, Waylay Lightspeed, ...): cannot use ropes or the spike | 109× in 5 replay(s); on agent ×109; from Tailwind (E) ×109 | 0.5 s | Correct|
| 2:01 | R2 1:30.0 | `Buff_BountyHunter_4_Wolf_SpeedBoostUntrailed` | on Fade A's Prowler (C), by Fade A via Prowler (C) | Prowler's speed without a trail | 37× in 2 replay(s); on utility ×37; from Prowler (C) ×37 | 0.3 s | speedboost from seeing an enemy, not from following a trail|
| 2:03 | R2 1:28.3 | `Buff_Aggrobot_GoopFlash` | on Fade A, by Gekko B via Dizzy (E) | Blinded by Dizzy's plasma | 8× in 1 replay(s); on agent ×8; from Dizzy (E) ×8 | 2.0 s (declares 2 s) | Correct|
| 2:05 | R2 1:26.3 | `Buff_Aggrobot_AssistTail_Blind` | on Fade A, by Gekko B via Dizzy (E) | Dizzy blind assist window after the blind | 7× in 1 replay(s); on agent ×7; from Dizzy (E) ×7 | 2.6 s (declares 3 s) | Correct|
| 4:00 | R3 1:25.0 | `SmokeBombCastingBuff` | on Jett B, by Jett B via Cloudburst (C) | Guiding a smoke/projectile while holding the key (Cloudburst, Suspension) | 97× in 5 replay(s); on agent ×97; from Cloudburst (C) ×88, Suspension (X) ×9 | 0.3 s |Correct |
| 4:01 | R3 1:24.4 | `Buff_Wushu_4_SmokeNearsight` | on Jett B, by Jett B via Cloudburst (C) | Inside Cloudburst: vision blocked | 66× in 5 replay(s); on agent ×59, dead body ×4, utility ×3; from Cloudburst (C) ×66 | 0.9 s | Correct|
| 4:05 | R3 1:19.7 | `Buff_Stealth_E_Expired` | on Yoru A's Gatecrash (E) tether placed, by Yoru A via Gatecrash (E) | Gatecrash tether expired | 33× in 2 replay(s); on utility ×33; from Gatecrash (E) ×33 | while the actor lives | Correct|
| 4:06 | R3 1:19.2 | `Buff_BountyHunter_Q_Decay` | on Gekko B, by Fade A via Seize (Q) | Seize decay | 10× in 2 replay(s); on agent ×10; from Seize (Q) ×10 | 2.9 s | Correct|
| 4:06 | R3 1:19.2 | `Buff_BountyHunter_Q_Paranoia_TetherGrenade` | on Gekko B, by Fade A via Seize (Q) | Held by Seize (cannot leave, deafened) | 10× in 2 replay(s); on agent ×10; from Seize (Q) ×10 | 2.9 s (declares 5.2 s) | Correct|
| 7:31 | R5 1:04.9 | `Buff_Aggrobot_SeekerActive` | on Gekko B's Wingman (Q), by Gekko B via Wingman (Q) | On Wingman: active (seeking / carrying out a command) | 8× in 1 replay(s); on utility ×8; from Wingman (Q) ×8 | while the actor lives | Thrown forward. No clue if this also applied when Wingman is rightclicked to plant spike or defuse spike.|
| 7:44 | R5 0:51.9 | `Buff_Aggrobot_Patch_Damage` | on Fade A, by Gekko B via Mosh Pit (C) | Standing in Mosh Pit: taking damage | 7× in 1 replay(s); on agent ×6, utility ×1; from Mosh Pit (C) ×7 | 0.5 s | Correct|
| 10:38 | R7 1:23.0 | `Buff_BountyHunter_Deafen` | on Cypher B, by Fade A via Nightfall (X) | Nightfall deafen | 11× in 2 replay(s); on agent ×11; from Nightfall (X) ×11 | 8.0 s (declares 8 s) | Correctaa|
| 10:38 | R7 1:23.0 | `Buff_BountyHunter_X_Decay` | on Cypher B, by Fade A via Nightfall (X) | Nightfall decay | 11× in 2 replay(s); on agent ×11; from Nightfall (X) ×11 | 8.0 s (declares 8 s) | Correct|
| 10:38 | R7 1:23.0 | `Buff_BountyHunter_X_LeaveTrail` | on Cypher B, by Fade A via Nightfall (X) | Nightfall trail | 11× in 2 replay(s); on agent ×11; from Nightfall (X) ×11 | 8.0 s (declares 8 s) | Correct|
| 10:40 | R7 1:21.0 | `Buff_PlasmaArmor_Regening` | on Gekko B, by Gekko B | Regen Shield armor regenerating | 63× in 5 replay(s); on agent ×63 | 1.2 s | Correct|
| 11:59 | R8 1:21.0 | `Buff_Aggrobot_X_Shark_Deploy` | on Gekko B, by Gekko B via Thrash (X) | Gekko deploying Thrash (taking control) | 2× in 1 replay(s); on agent ×2; from Thrash (X) ×2 | 0.6 s | Correct|
| 11:59 | R8 1:20.4 | `Buff_RollyPolly` | on Gekko B's Thrash (X) | On Thrash: being controlled | 2× in 1 replay(s); on utility ×2 | while the actor lives | Correct|
| 12:03 | R8 1:16.7 | `Buff_Aggrobot_X_RollyDetain` | on Fade A, by Gekko B via Thrash (X) | Caught by Thrash: detained | 2× in 1 replay(s); on agent ×2; from Thrash (X) ×2 | 4.2 s (declares 6 s) | Correct|
| 12:03 | R8 1:16.9 | `Buff_RollyPolly_SharkDive` | on Gekko B's Thrash (X), by Gekko B via Thrash (X) | Thrash lunging | 4× in 1 replay(s); on utility ×4; from Thrash (X) ×2 | 0.2 s | Correct|
| 31:45 | R21 spike 0:23.9 | `Buff_MG_FiringRate` | on Gekko B, by Gekko B | Machine gun (Ares/Odin) fire rate ramping up while firing | 26× in 3 replay(s); on agent ×26 | 1.0 s | Correct|

## Replay 3 of 6: 441b7788 (Haven), 5 effects — done

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 1:05 | R1 1:19.6 | `Buff_Killjoy_Q_Alarmbot_Stealth` | on Killjoy B's Alarmbot (Q), by Killjoy B via Alarmbot (Q) | Alarmbot hidden until an enemy comes close | 19× in 1 replay(s); on utility ×19; from Alarmbot (Q) ×19 | 20.6 s | Correct|
| 1:19 | R1 1:05.1 | `Debuff_Disabled_Range` | on Killjoy B's Turret (E), by Killjoy B | Killjoy's utility disabled: she is out of range | 14× in 1 replay(s); on utility ×14 | 3.4 s | Correct|
| 12:58 | R9 1:23.6 | `Buff_Killjoy_E_Turret_TookDamageRecently` | on Hush A, by Killjoy B via Turret (E) | Shot by the Turret: slowed / tagged | 2× in 1 replay(s); on agent ×2; from Turret (E) ×2 | 1.9 s (declares 2 s) | Correct|
| 13:35 | R9 spike 0:40.9 | `Buff_Killjoy_X_Cast` | on Killjoy B, by Killjoy B via Lockdown (X) | Killjoy placing Lockdown | 1× in 1 replay(s); on agent ×1; from Lockdown (X) ×1 | 0.6 s (declares 0.6 s) | Correct, marks the ult animation 0.6s|
| 16:18 | R11 spike 0:43.1 | `Buff_Killjoy_4_BeeDamage` | on Sova A's Owl Drone (C), by Killjoy B via Nanoswarm (C) | Standing in Nanoswarm: taking damage | 4× in 1 replay(s); on agent ×3, utility ×1; from Nanoswarm (C) ×4 | 0.2 s | Correct|

## Replay 4 of 6: 1bdffde3 (Summit), 3 effects — done

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 6:20 | R4 1:16.5 | `Buff_Vampire_E_Escaped_InvulnOnly` | on Reyna B, by Reyna B via Dismiss (E) | Dismiss: invulnerable only | 5× in 3 replay(s); on agent ×5; from Dismiss (E) ×5 | 1.4 s | Correct|
| 8:52 | R6 spike 0:38.1 | `BuffSilentDrop` | on Hush A | Dropped from a height silently (walk-key drop), 0.5 s | 4× in 1 replay(s); on agent ×4 | 0.5 s (declares 0.5 s) | Hush slid along Drop slide on summit B site, so she lands silently since she stuck to the slide.|
| 9:50 | R7 1:29.1 | `Buff_BountyHunter_4_Wolf_SpeedBoost` | on Fade B's Prowler (C), by Fade B via Prowler (C) | Prowler running faster along a trail | 3× in 1 replay(s); on utility ×3; from Prowler (C) ×3 | 1.1 s | Correct|

## Replay 5 of 6: d34d9146 (Bind), 2 effects — done

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 9:22 | R7 1:29.8 | `Buff_Guide_X_Pack_SpeedBoost` | on Skye B's Seekers (X) seeker, by Skye B via Seekers (X) | On a Seeker: speed | 5× in 1 replay(s); on utility ×5; from Seekers (X) ×5 | 1.2 s | Speedboost applied to a seeker as it has gained line of sight to an enemy|
| 14:14 | R9 spike 0:11.5 | `Buff_Emote_ActiveEmote` | on Skye B, by Skye B | Playing an emote/spray-like animation (5 s declared) | 3× in 1 replay(s); on agent ×3 | 0.1 s (declares 5 s) | irrelevant, emote linked to a weapon skin's finisher effect|

## Replay 6 of 6: 323cb5b5 (Abyss), 1 effects — done

| Replay time | Round / clock | Effect | Look at | Guess | Seen | Lasts | Answer |
|---|---|---|---|---|---|---|---|
| 0:04 | R1 buy | `Debuff_RopeAscender` | on Sova B via BP_RopeAscender6 | On a rope/ascender | 122× in 2 replay(s); on agent ×122; from BP_RopeAscender4 ×50, BP_RopeAscender6 ×41 | 0.6 s | Correct|

## Waiting for a future replay

Unconfirmed 13.10 effects that none of the six 13.11 replays shows:

`Buff_Downed_DeathResist`, `Buff_Downed_PreventSwitching`, `Buff_GrenadierEmpowered`, `Buff_Grenadier_AllyRechargingUsable`, `Buff_Grenadier_PoweredDown`, `Buff_Grenadier_Reviving`, `Buff_Grenadier_X_Recharging`, `Buff_Nox_PreventFire`, `Buff_Nox_Wall_TriggeringPlayerAssistTail`, `Buff_Nox_X_Jammed`, `Buff_PreventUsingLoreItems`, `Buff_Sarge_4_SmokeNearsight_Production`, `Buff_Sarge_E_SpeedStim`, `Buff_Sarge_E_SpeedStim_Child_Tail`, `Buff_Sarge_X_OrbitalStrikeDamage_Production`, `Buff_Sprinter_CrouchSlide`, `Buff_Sprinter_E_Sprint_SpeedBoost`, `Buff_Sprinter_X_UltimateActive`, `Buff_Terra_C_TimeSlowGrenade_Slow`, `Buff_Terra_E_RewindTime_Channeling`, `Buff_Terra_E_RewindTime_Rewinding`, `Buff_Terra_X_DelayedBeam_Cast`, `Buff_Terra_X_DelayedBeam_SelfStim`, `Buff_Terra_X_DelayedBeam_Slow`, `Debuff_Grenadier_C_SuppressionLong`, `Debuff_Grenadier_X_Suppression`, `Debuff_Sprinter_SphereShock`.
