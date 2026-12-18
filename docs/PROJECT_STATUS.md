# Project status and handoff

Last updated: 2026-12-19. Read this first in a new session, then [GAME_SEMANTICS.md](GAME_SEMANTICS.md),
[REVERSE_ENGINEERING_NOTES.md](REVERSE_ENGINEERING_NOTES.md) and [WORKING_WITH_THE_USER.md](WORKING_WITH_THE_USER.md).
Update this file whenever work lands or a question is settled.

## Hybrid review (December 19)

Use hybrid.automatic_review for the optional discovery mode. The most recent two losses produced eight lessons with ten correction clips and four highlights. All six previous correction rounds remain represented. The extra search added a supported Cypher anchor exposure in the sparse loss. Estimates with observed caching were $0.430 and $0.292. The compact option is still cheaper. A last-event label such as reload_completed may be several seconds old. Do not present it as a current transition. Two repeatedly reviewed games do not measure accuracy on unseen matches. See tools/coach_clips/README.md for the callback contract.

## Compact coaching (December 19)

The optional efficient.automatic_review pipeline uses one primary call per match with candidates and at most one focused review. The original independent review and parser APIs remain available. Confirmed on two losses over 35 rounds with fresh provider responses and exact payload checks against regenerated evidence. The final run used 45,343 input and 4,273 output tokens across both games, estimated $0.305 vs $4.839 for the prior full pipeline. Five of six correction rounds overlapped. Corrode gained a second spike recovery case. Abyss lost the numbers advantage card because the proposed alternative assumed a route was open. Only one correction survived on Abyss. Investigate coverage on sparse games before replacing the full review. Preserve smoke exits and shared facing intervals in review prompts.

## Whole-round analysis (December 18)

See tools/coach_clips/round_review.py and the adjacent README. Two competitive losses covered all 35 rounds. The four-session writer and audit were followed by a bounded revision, recheck and final verification across both coaches. The prior automated duel artifacts were reused. Combined publication yielded six corrections and eleven optional examples. Duel-only publication previously had two corrections and one discussion. The new round stages cost an estimated USD 3.667 total, or USD 4.839 including the previous duel calls. Two exploratory trials brought the cost of new calls alone to USD 5.401. In-sample results on familiar matches do not establish general accuracy. The next efficiency question is how much overlapping context can be removed from the independent checks without weakening verification.

## Confidence review (December 18)

The new abstain and object verdicts permit conditional, replay-supported single-reviewer suggestions. In a fresh automated rerun of the same two losses, 22 of 31 windows needed review and five escalated. No suggestion qualified. With the same votes, disabling the new path produced identical reports. The two Corrode corrections were team coverage and late weapon draw. Abyss produced a discussion and zero corrections. The controlled suggestion test passed, but a positive case in a real unseen match remains unverified. The combined estimate was USD 1.172.

## Disagreement review (December 18)

The provider-neutral entry is resolution.automatic_review in tools/coach_clips. On the two competitive losses, the 31 candidates yielded 19 rechecks and three escalations. Automatic publication gave two corrections and one strength on Corrode and one unresolved discussion on Abyss. Equivalent inference cost was USD 1.178 total versus USD 0.461 for the earlier compact run including its retry. No human card edits. Two familiar matches are insufficient to establish general quality.

## Team coverage review (December 18)

The coaching bridge now includes sampled teammate headings, smoke exits and objective start and end times. The two-loss trial covered 30 deaths in 31 compact candidates. Both independent reviewers initially identified the overlooked side lane on Corrode. Automatic publication confirmed the coverage example and one trade on Corrode, with no automatic lessons on Abyss. The broader edited review required manual verification. This is a regression test on familiar matches. For retrieval limits and publication conditions see tools/coach_clips/README.md.

## Selective coaching (December 18)

Use tools/coach_clips/replay_bridge.py with --prepare and --packets. Send judge.txt to each reviewer, then run quality.py using both vote sets and the corresponding viewer export. The bridge still exposes native evidence on demand. A confirmed strength has no drill. Corrections need evidence of a specific deficiency. Unresolved cases stay out of the report. The earlier-angle comparison is a projection of a real route sample into a later scene, never proof of safety.

The two benchmark matches yielded 16 selected windows across 52 rounds. In three input orders, two reviewers and local verification produced the same four main lessons and three optional highlights, plus one related clip. Average equivalent inference cost was around USD 0.125 per match at the trial rates. Results are in-sample. Test unseen games before claiming general accuracy. Unsupported skills and missing geometry limit coverage. See tools/coach_clips/README.md for publication and tests.

## Action review (December 17)

The coach API now derives life counts, direct trades and shared shot victims before filtering. See COACH_API.md and tools/coach_clips/review.py. Two long replay trials covered 52 rounds and 3,528 action records. Astra saw a compressed match scan and Opus saw selected rounds. Both queried detailed evidence. The structured card builder currently covers nonlethal two-teammate hits and direct trades. Advice still needs review, especially named cover and inferred alternatives.

## Goal

This fork (`Micro-Chan/ValorantReplayParser`, upstream `michel-giehl/ValorantReplayParser`) is the data layer for an
**AI coach**. Output should explain *who did what to whom, when, and with which ability*, keep utility usage visible
even when it has no scoreboard effect, and eventually support mechanics coaching (aim, crosshair placement).

## Where things are

- `feat/coach-evidence` adds compact summaries, frame reuse and cross-match patterns. The Lotus trial reduced three groups of raw JSON responses from 130,122 to 7,723 proxy tokens (o200k_base). Release tests passed 3,706 with nine skipped.
- `feat/coach-api` provides the [local evidence API](COACH_API.md). The host supplies a replay path
  and reads the tool catalog over standard I/O. Replay indexes persist per CLI build. Geometry loads
  lazily and render responses include PNG bytes encoded as base64. No model or provider integration.
  Verified 84e3c0a1 R9 at 832.65 s across state, sight, exchange and both render modes.
  Release tests passed 3,703 with nine optional checks skipped.

- `feat/coach-reviews` adds local [automatic investigations](COACH.md#automatic-investigations).
  The CLI selects moments and gathers evidence for an AI coach. Explanations use deterministic rules.
  In 8940f8ca R12 the first Cypher A defuse release at replay 19:40.3 (spike 0:17.6) leads to a
  second tap, an elimination of Clove B and a completed defuse at replay 19:52.5 (spike 0:05.4).

- `feat/coach-investigation` adds [coach queries](COACH.md) for steps 3 to 6. Verified 17 local match
  indexes with zero diagnostics, 375 rounds, 2,761 kills and 55,366 resolved shots. The opening rounds
  agreed with the index for all 1,960 shots, each with a movement sample. Geometry checks included
  1bdffde3 R1 Fade B and 84e3c0a1 R9 Chamber B. Potential contact is geometric. Actual perception,
  ordinary minimap updates and isolated accuracy penalties remain unknown.

- `feat/ability-tracking` extends `feat/ability-charges`. The timeline includes action states, inferred shop
  baselines, cooldowns, signature progress and inventories at barrier drop, death and the round result.
  Missing timer durations and missing resources stay unknown. No general readiness prediction.
  Release verification on 2026-12-15 passed 3,682 tests with nine optional replay checks skipped. All 17
  local matches parsed with zero diagnostics. In 375 rounds there were 3,574 snapshots at each of barrier
  drop and round result, plus 2,761 death snapshots. The custom two-player match is included.
  All 462 non-buy decreases for Updraft, Lightspeed, High Gear, Pick-Me-Up, Shrouded Step, Healing Orb
  and Devour matched an action by that player within 0.5 s (including Dismiss for Devour's shared pool).
  This checks timeline consistency. Healing Orb uses the spend itself, so its match is not independent evidence.
- `feat/spike-interactions` extends `feat/ability-tracking`. The 17 local matches contain 375 round spawns,
  729 spike pickups, 498 gameplay drops (221 carrier deaths), 340 plant attempts, 214 completed plants,
  119 defuse attempts, 56 saved checkpoints and 55 completed defuses. All 55 defusers match round summaries.
  Of 726 drop messages, 214 are plant removals and 14 are round resets. See REVERSE_ENGINEERING_NOTES for
  the time and location sources. Next planned area is weapon state, pending a separate request.

- **Personal fork (2026-12-04):** push to `origin` (the user's fork) as usual; never open pull requests to upstream.
- Branch `feat/abilities-and-buffs-component` (pushed to origin earlier), on top of upstream `main` (13.10 support):
  - `98bf89f` decode `AbilitiesAndBuffsComponent` / `ActiveGameplayEffects` (buffs and debuffs)
  - `8c91ea2` CLAUDE.md
  - `e56ac9f` effect sources (effect context), gameplay effect events, spike planted, agent names
  - `538b596` damage/kill/assist events, dead-target flag, `timeline` CLI
  - then: documentation (this folder)
- Branch `feat/ability-tags` (off the branch above): ability lookup, `ValorantUtilityUsed`, timeline ability names and
  replay time column, `ValorantEffects` catalog. Upstream `0.1.0-alpha.3` (13.11 transform) merged in 2026-12-02;
  `main` matches upstream.
- Local test matches: `C:\Users\user\AppData\Local\VALORANT\Saved\Demos\*.vrf`, eleven full 13.10 matches (five added
  2026-12-02 for Veto, Skye, KAY/O, Sage, Omen; 6ff3b838 on Abyss) and four 13.11 matches (1bdffde3 Summit, 323cb5b5
  Abyss, 441b7788 Haven with Killjoy, d34d9146 Bind, 84e3c0a1 Bind with Gekko, and **d7a4a708**: a Breeze custom game
  with admin cheats where the user's friend `d8c825fd` swapped through Clove, Astra, Breach, Deadlock, Harbor, Iso, Miks,
  Tejo, Veto and Viper while the user `e13ff3e3` played Cypher, Sage and Yoru; players respawn mid-round and ult points
  refill, so it is for tagging, not for match statistics). The user can no longer open 13.10 replays in the client, so only
  13.11 matches can be checked against the viewer now. Do not commit
  them. The one the user has verified against the replay viewer is **8940f8ca** (Lotus/`Jam`, 21 rounds, 33:59):

  | Team A (started on defence) | Team B (started on attack) |
  |---|---|
  | Reyna `d8c825fd`, Clove `59436a66`, Cypher `e13ff3e3` (the user), Hush `7d702f47`, Fade `cd325211` | Jett `7765a917`, Vyse `df741073`, Clove `7b091ccc`, Raze `501bfcd5`, Fade `4e8c6013` |

- See a match the way the user does: `dotnet run --project src/CliReader/CliReader.csproj -c Release -- timeline <vrf> -o out.txt`

## Done (all verified: full test suite green, zero diagnostics on every local replay 12.08–13.11)

| Area | What | Verified how |
|---|---|---|
| Buffs/debuffs | `ActiveGameplayEffects` FastArray decoded (class-net-cache deltas + initial list on the component) | 21k+ updates, 0 leftover bits |
| Effect source | Effect context: Instigator, EffectCauser, SourceObject, unknown flag | all ~21,000 contexts in 5 matches decode exactly |
| Effect events | Started/Refreshed/Ended with target + instigator resolved to agent/PUUID; non-player targets resolve to owner | user cross-checked 8940f8ca R1–R4 |
| Effect meanings | Assist zone, assist grace window, spike plant interaction (see GAME_SEMANTICS) | confirmed by the user |
| Aim and movement | `ValorantPlayerMovement` every tick: view yaw/pitch, WASD keys, walk, crouch, crouch progress | yaw vs 3,346 shots median 0.02°; key directions fall on 8 WASD octants; walk speed 405; 100% of moves resolved |
| Spike planted | TimedBomb appears at plant completion and the start RPC identifies the planter | 214 plants including five by Wingman |
| Combat | `ValorantDamageDealt`, `ValorantKill` with game assist list | user-confirmed kills R1/R2 match exactly |
| Dead targets | `TargetWasDead` on effects landing on bodies; cleared by a revive or respawn (`MulticastSectionLifeChange` with a higher `RespawnNumber`) | R4 Raze body in smoke; Sage Resurrection and custom-game respawns in d7a4a708 |
| CLI | `timeline` command | used for all checks above |
| Ability lookup | `ValorantAbilities`: class → agent, key, name, role for 30 agents (Astra, Breach, Deadlock, Gekko, Harbor, Iso, Killjoy, Miks, Tejo, Viper added from 13.11); effects carry `Ability` | the 40 new-agent abilities confirmed by the user (Miks renamed: M-Pulse C, Harmonize Q, Waveform E, Bassquake X); older agents' names still to check |
| Utility used | `ValorantUtilityUsed` per cast actor, owner resolved in the spawn packet; owner-less casts (Bassquake, Reckoning, NULL/cmd) take the caster from the ability's first effect within 1.5 s; Harmonize from its buff | 4,438 uses in 10 matches, all owned, 0 diagnostics |
| Defuse | Objective start, checkpoint, stop and completion RPCs plus timed spike progress | 119 attempts, including 21 starts from half |
| Ult orbs | `ValorantUltOrbTaken` = 2.0 s interact hold + orb actor closing | 153 in 10 matches; 1 unmatched 2.0 s hold (fddf5e34 R2) |
| Ult points | `ValorantUltPointsChanged` from `NumUltimatePoints` with a cause; timeline prints points at each barrier drop | every change in 16 matches has a cause (0 unknown); rules confirmed by the user |
| Replay time | timeline column matches the replay viewer's readout | user: R12 Cypher defuse ~19:43, data 19:40–19:45 |

## Open questions (do not guess; settle with data and/or the user)

1. **Effect-context flag** (`GameplayEffectSource.ContextFlag`, 0–3). Constant per utility instance; rises with cast
   order within a round in ~93% of cases. Ruled out: buy-phase tablet use, per-round count alone, missing charges,
   active-smoke count, tablet sessions. Parked by agreement; keep raw. Details in GAME_SEMANTICS.
2. ~~Assist type values~~ — done: `ValorantKillAssist.Kind` (damage or the utility kind; GAME_SEMANTICS "Combat
   data"). The user's damage-assist rule: ≥50 damage, or 10–49 if the victim dies within 3 s.
3. ~~Round-deciding moment~~ — done: `ValorantRoundDecided` from `BombGameState.RoundResults` (GAME_SEMANTICS).
4. ~~Teams~~ — done: `BaseTeamState` decoded; `ValorantTeamUpdated`, `ValorantPlayerTeamAssigned`. Open: 23658ed5
   (Haven) ends 15–15 after round 30: a draw (user). No draw event yet.
5. ~~`Debuff_GrievousWounds`~~ — confirmed heal block after damage.
6. ~~`EquippableUsed` / `DamageType`~~ — settled (2026-12-06): `EquippableUsed` is a path-less gun actor NetGUID named by
   its spawn; `DamageIcon` names gun or ability on every hit (13.10+); `DamageType` is always 0
   (REVERSE_ENGINEERING_NOTES "Weapons").
7. **Ability names/keys** for all agents except Hush: proposed in GAME_SEMANTICS, user to confirm.
8. **Effect tagging, round 2**: docs/EFFECT_TAGGING.md lists the 111 effects still unconfirmed in the six watchable
   13.11 replays (77 in the custom game d7a4a708, 23 in 84e3c0a1, the rest in four more), plus a table of ability
   names for the ten agents added in 13.11, and the 27 13.10-only effects that wait for a future replay. Round 1
   (replays 2d6adab6 and 23658ed5, 72 effects) is in the catalog. Built from `timeline --all` output of each replay:
   aggregate every `+ effect` line, drop confirmed names (`ValorantEffects`) and assist categories, give each effect
   to the custom game if it shows there, else 84e3c0a1, else the replay where it is most common. Answers go into
   GAME_SEMANTICS and the `ValorantEffects` catalog. **Round 2 is done** (all six replays, 111 effects, plus the ability
   table; 183 effects in the catalog). Only the 27 13.10-only effects remain, waiting for a replay that shows them. A use line without a team letter
   means the caster did not resolve; the round-2 worklist script missed such lines, so check for them.
   Omen `Skydome_Enemy` = minimap hidden ~6 s (confirmed). Sova bolt charge level parked (no clusters in hold time).
   **Ability names**: docs/ABILITY_NAMES.md lists the 19 original agents' names and keys for the user to check.
9. ~~Regrowth equip~~ — holding it leaves no trace (user).
10. **Map objects**: Haven, Abyss, Bind and Summit named (GAME_SEMANTICS "Map objects"); Lotus and Sunset objects
    need a 13.11 replay. `MapDoorDescriptor` (door state, `IsAlive`) exists but is not registered and the
    actors' export groups arrive under their level names, so door/switch state is not decoded yet.
11. **Friendly fire ratio**: read it from damage events (attacker and victim on the same team) instead of looking it up.
12. ~~Flash hit duration~~ — settled (2026-12-06): it is the blind time the game gave, set by the angle between the
    player's view and the pop (0 out of view); flashes blocked by a wall produce no hit (the user's rule, matched by
    the data). Summary outcome `blinded <s>` or `turned away` (< 0.1 s). REVERSE_ENGINEERING_NOTES "Flash blind time".
    User-checked (2026-12-08, 84e3c0a1): R3 Hush flash blinded Cypher B 0.6 s, Clove A turned away; R8 Hush flash
    turned away Cypher B and Gekko B; R8 Yoru Blindside blinded Clove B 1.5 s, Chamber B 1.4 s, Hush A 0.6 s.
    Open: about half of the players with a clear line to a pop in view got no hit (smokes? the 60° edge?).

## Next steps (agreed order)

1. **Tag abilities with the user** — lookup and `ValorantUtilityUsed` done; settle open questions 7–9, then name
   ability-specific effects (`Buff_Nox_X_Jammed` = Steel Garden disarm, ...) with a `ValorantGameplayEffectKind` where it
   helps the coach. Updraft and Lightspeed now use their first movement action state.
2. ~~Decode teams properly and add a round-result event at the real deciding moment~~ — done.
3. ~~Decode the map tablets~~ — done (2026-12-04): `ValorantTabletUsed` (opened, marker placed, confirmed with every
   target, cancelled) for Clove, Brimstone (E and X), Tejo (E and X), Miks Waveform and Omen ult; timeline `TABLET`
   lines with targets and time on the map. Targets carry the nearest callout. Not yet: the cursor trace (`CursorWorldLocation`).
3b. **Callouts** — done (2026-12-04): `ValorantPlayerRegionChanged` (the game's own callout region per player, named
   from valorant-api.com), `ValorantCallouts.Nearest` for any point; timeline kill lines show both players' places,
   tablet targets their nearest callout. Open: 5 Sunset and 3 Breeze regions unnamed (REVERSE_ENGINEERING_NOTES
   "Callouts"), waiting for a
   Sunset / Breeze match on the current patch for the user to check.
3c. **Reveals** — done (2026-12-04): `ValorantPlayerRevealed` / `ValorantPlayerRevealEnded` from `VisionComponent`
   (who was shown to whom, for how long, by which ability; Chamber teleports flagged) and `ValorantLastSeenSnapshot`
   (enemy minimap marker after a reveal). Timeline `REVEAL` and `LAST SEEN` lines. Line of sight is not in the replay;
   the next idea is sightlines learned from hits (REVERSE_ENGINEERING_NOTES "Vision").
3d. **Map geometry** — extracted (2026-12-04, 13.11) for all 13 maps to `C:\Users\user\Documents\ValorantMaps`
   (outside the repo; never commit it or anything built from it). Read-only extraction (REVERSE_ENGINEERING_NOTES
   "Map geometry").
3e. **Line of sight** — done (2026-12-04): `ValorantMapGeometry` (triangles + BVH raycast, bullet and sight blocker
   rules), `ValorantSightlines` (eye heights from shots), `ValorantKillSightlines` per kill (who saw the killer and the
   victim; victim's teammates' trade line within 3 s). Timeline `sight` line under each kill when `--maps` (default
   `Documents\ValorantMaps`) exists. Checked against ~2,850 real hits and minimap viewsheds (REVERSE_ENGINEERING_NOTES
   "Line of sight"). "Sees" also needs the target on screen (fixed 103° × 70.5° field of view, view yaw/pitch
   from movement); a clear line while looking elsewhere is kept as `HasLineToKiller` with the angle away. Checked by
   the user in the viewer: 84e3c0a1 R1 1:23.8 (Yoru A kills Jett B) — Yoru looked toward B Elbow (replay: 241°, Jett
   at 240°, Elbow at 246°), Chamber B faced B Short toward Hush/Fade (replay: 103°, Yoru 103° off screen), Gekko B was
   at B Link (blocked). The user added that a Clove smoke blocked Chamber's line too (Clove A Ruse near B Window,
   1:32.8). Smokes block sight (2026-12-04): `ValorantSmokes` (sizes from the game files), `ValorantSmokeDeployed` /
   `Ended`, timeline `SMOKE`; the Chamber line now reads "no sight: Clove A's Ruse smoke". Cameras, decoys and
   creatures no longer count as viewers (they had produced duplicate players). Not yet: Viper's Poison Cloud (on/off
   not decoded), ability walls other than Blaze (Viper, Harbor, Astra, Sage, Neon), doors/breakable walls by state.
   **Blaze** done (2026-12-05): `ValorantWallSegmentAdded` per point of the wall manager's
   `MulticastAddSmokeScreenPoint` (`ValorantWalls`; 44 of 44 Blaze casts across all demos have a wall), blocks
   kill sightlines (`KillerWall`; 23658ed5 R8: Sova A's trade line blocked by Phoenix A's Blaze), timeline `WALL`,
   viewer fire line that cuts cones. User-checked: 1bdffde3 R3 wall path matches the game (the high points are a box). Viper's Toxic Screen uses the same RPC (descriptor already in the repo, plus
   `ProjectileLocation`, `ValveDistance`, `CreatingProjectile`). **Toxic Screen and High Tide** done (2026-12-05,
   d7a4a708): same segment events, `ValorantWallToggled` (Viper on/off) and `ValorantWallRemoved`;
   `ValorantVisionWall` says when a wall blocks; timeline `WALL UP` / `WALL DOWN`; viewer draws blue (High Tide) and
   green (Toxic Screen; faint when off). User-checked (2026-12-06): d7a4a708 R11 High Tide loop with its gap and R17
   Toxic Screen on/off times match the game. **TODO (shelved by the user, 2026-12-06):** Astra Cosmic Divide, Vyse
   Shear, Neon Fast Lane and Sage Barrier Orb as sight blockers. **Smokes paused** (user,
   2026-12-04; away from the PC). User-checked (2026-12-08): 84e3c0a1 R9 round clock 0:58.3 (replay
   13:52), Chamber B kills Yoru A near A Lamps; the parser says Clove A's line to Chamber B ran through Clove B's
   Ruse smoke near A Site (placed 1:08.1) and Cypher B had the kill in view. Confirmed. Buy-phase barriers need no modelling (user, 2026-12-04: no two barriers face each other,
   so nobody can see an enemy the moment they drop).
3f. **2D replay viewer** — first version (2026-12-04): `CliReader viewer` writes a self-contained HTML page (players
   with view cones at 8 samples/s, smokes as circles growing while they form, kills, spike, per-round kill and utility
   feeds, round/kill jumps, 0.5-16x speed, zoom/pan/pinch, follow a player, `#t-<seconds>` links). Private demo of
   84e3c0a1 published as a claude.ai artifact (slug e0c7cf60-8c3b-428c-806c-b70146da4e19) for the user's phone. Not
   yet: wall smokes (Viper Toxic Screen, Harbor High Tide, Astra Cosmic Divide: each a manager actor whose shape is not
   decoded; only in d7a4a708), Viper's Poison Cloud on/off, other utility (mollies, walls, traps), health/economy,
   loading several replays. 2026-12-05 (user asks): agent minimap icons instead of letters (valorant-api.com
   `minimapPortrait`, 64 px, cached in LocalAppData/ValorantReplayParser/agents); view cones reach the first wall
   (25 level rays at eye height per sample from the local geometry, one byte each in 25 cm units, ≤63.75 m; smokes
   cut on the page; doors and ability walls not included; page grows to ~7 MB); in-game style kill feed top right of
   the map with assist icons, team-coloured. Second private artifact: 1bdffde3 (Summit), slug
   557f7156-ba1a-43c7-bc94-57ffd04c336f. User: cones "warp very weirdly around map terrain". Probe (1500 Summit samples): rays mostly
   stop on real walls (2% stop early on slopes, some on DynDoor overhead doors); the warping was drawing: per-sample
   25-ray fans snapped every 1/8 s while the aim turned smoothly, and 4.3° gaps cut wall corners. Now: a 360° profile
   of 180 rays per 75 cm spot (eye height level, ~14.5k spots per match), the page takes the 103° slice around the
   interpolated yaw and stops a ray after 3 m over transparent minimap (rays at eye height pass over low walls,
   railings, drops and out to the scenery).
4. Scoreboard — K/D/A and combat score done (`ValorantScoreboardUpdated`, timeline SCOREBOARD block). Not yet:
   `PlayerMatchStatsComponent.KillData` (per-kill list; the kill events already cover it), `Comp_AbilityStatisticsReplicator`
   (per-cast ability stats; a cross-check only), generic `Usable` interactions. Spike holds use the objective events.
   Ult points and per-player economy are implemented.
5. Aim/mechanics: **parsed** — `ValorantPlayerMovement` per 128 Hz tick: view yaw/pitch, WASD keys, walk, crouch,
   position, velocity (REVERSE_ENGINEERING_NOTES "Movement"; yaw checked against every shot, pitch gap = recoil).
   Timeline kill lines show both players' movement. To build on it: recoil per shot, crosshair placement vs enemy
   head height, flick/reaction time, counter-strafing at the shot. The user has not checked kill-line movement in the
   viewer yet.

6. **Timeline for the coach** (agreed with the user 2026-12-06, in this order; branch `feat/timeline-coach`):
   1. ~~Weapon on kills and damage~~ — done (2026-12-06): `ValorantDamageDealt.Source` from the damage icon (fallbacks:
      equippable spawn, damage causer); timeline `KILL ... with Vandal (head)`, also on `DESTROYED` and `hit` lines.
      2,756 of 2,761 kills named across 17 demos (the rest are spike detonations).
   2. ~~Economy per round~~ — done (2026-12-06): `ValorantPlayerLoadout` (`Economy/ValorantEconomyEventEnricher`,
      prices in `Replay.Valorant/Economy/ValorantShop`), timeline `economy` block under each barrier drop. Team buy type
      uses vlr.gg's bands (eco <5k, semi-eco <10k, semi-buy <20k, full); bands and the 84e3c0a1 R4 drop confirmed by
      the user.
   3. ~~Health/armor and duels~~ — done (2026-12-06): `ValorantDamageDealt.VictimBefore/VictimAfter`,
      `ValorantKill.KillerVitals`, `ValorantDuel` (combat enricher; `ValorantVitalsTracker`, `ValorantDuelTracker`).
      Timeline: a `fight` line under each kill and `FIGHT` lines for duels without a kill. User-checked (2026-12-08,
      84e3c0a1): R1 1:19.9 Clove A kills Cypher B (4 Classic hits for 100; Clove left 90 hp + 5 armor) and R3 1:17
      Fade A left on 8 hp. The user noted Fade's Regen Shield would have refilled 25: modelled since 2026-12-08
      (`ValorantVitals.RegenPending`, refills from `Buff_PlasmaArmor_Regening`; REVERSE_ENGINEERING_NOTES "Health and
      armor"). Open: Heavy Armor that comes back at 50 mid-match (61 hits).
   4. ~~Round summary and coach view~~ — done (2026-12-06): `ValorantRoundSummary`
      (`Rounds/ValorantRoundSummaryEventEnricher`, last in the chain): result, kills with first blood, trades (3 s),
      players alive after each kill, revives, plant and defuser, per player kills/deaths/damage/utility/loadout, what
      each utility did (`ValorantUtilityEffect`), and positions at 15 s after barrier drop, first contact and the plant.
      Kills and deaths match the game's scoreboard for all 160 players of the 16 competitive demos. Timeline: a
      `ROUND n SUMMARY` block per round; USE lines end with what the utility did (`-> blinded Jett B 1.5s`); effect
      on/off lines and generic interact lines moved behind `--all`; effects with no use print as `EFFECT` lines.
      Timelines are about a third shorter. User-checked (2026-12-08): 84e3c0a1 R8 summary (result, first blood and
      trade, Cypher B 3 kills / 320 damage, Gekko B's plant) matches the game.
   5. ~~Machine-readable feed~~ — done (2026-12-06): `timeline --json` (`CliReader/Timeline/TimelineJsonWriter`), the
      coach view as JSON lines; players named once in the `match` line, then by `"Agent T"`. Kill, use and summary
      counts match the text timeline on every demo. About 465 KB for a 23-round match (twice the text; kills' fight and
      sight blocks are a third of it).
   Later: a draw event, the shelved walls.

## Still missing (measured 2026-12-03)

Undecoded on 13.11 (84e3c0a1; class-net-cache blocks whose RPCs decode are not counted): **1.1% of export-group bits,
13% of updates**. The previously missing `Comp_BombEvents_C.BombPlantCancelRPC` now binds by handle.
Largest undecoded groups: `Usable`, `FiniteSpeedMovement`, weapon property groups (`AssaultRifle_AK_C`, `BasePistol_C`: ammo,
reload state), `Comp_AbilityStatisticsReplicator`, `HealthDamageSection`/`ShieldDamageSection`, `PersonalizationComponent` (skins),
`PlayerMatchStatsComponent`, RNG and equip-transition bookkeeping.

Health and armor come from the damage RPCs, not `AresAttributeSet` (its values never replicate; see
docs/REVERSE_ENGINEERING_NOTES.md "Health and armor").

Remaining from this list: weapon in hand (equippable state), ammo from shots.
Economy now feeds loadouts and explicit charge counts feed `ValorantAbilityChargesChanged`.

The JSON `export` writes none of this fork's events (kills, damage, effects, utility, ult points, teams, scoreboard,
`ValorantPlayerMovement`); `timeline` shows them as text and `timeline --json` as JSON lines (no per-tick movement).

## Skipped-data picture (before this work: 13.9% of export-group updates, 2.6% of bits)

- ~70% of skipped updates are **stable subobjects referenced by instance name only** whose name is not in
  `ValorantDescriptors.CreateCatalog()`'s `AddSubobjectClassPath` list (e.g. `Usable`, `PlayerScoreComponent`,
  `FiniteSpeedMovement`, `MapTargetingState`, `PersonalizationComponent`). The class definitions exist in the replay's
  export table, so these are decodable.
- ~30% resolve to a class without a descriptor (per-weapon class-net-caches, RNG sync, equip transitions, missions).

## Replay life tracking, 2026-12-17

The viewer and coach query paths now handle repeated deaths with a confirmed revival. Validated seven revivals on Sunset and ten on Abyss, including backward scrubbing.

## December 19 update

Merged upstream China 13.11 replay support on feat/coach-evidence. The full Release suite passed 3,717 with 9 skipped, and 17 local demos parsed without diagnostics. Highlight selection now runs before final verification. Replaying the stored approvals retained three Abyss highlights and two Corrode highlights with all six corrections unchanged. The two final verification prompts together shrank from 79,647 to 47,370 characters per reviewer. No new inference was billed for that comparison.
