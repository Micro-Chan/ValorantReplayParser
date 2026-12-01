# Game semantics

What replay data *means* in game. Every entry says how sure we are. **Confirmed** = the user checked it in the replay
viewer. **Data** = shown by parser output but not checked by the user. **Unknown** = still open. Never promote an
entry to Confirmed without the user.

## Agents and asset naming

- Internal codenames → display names: `ValorantAgentNames` (src/Replay.Valorant/Descriptors/Agents). Each agent
  descriptor's `<summary>` also names the agent. E.g. BountyHunter = Fade, Smonk = Clove, Gumshoe = Cypher,
  Nox = Vyse, Clay = Raze, Paprika = Hush, Wushu = Jett, Vampire = Reyna, Terra = Waylay, Sarge = Brimstone.
- Ability slots in asset names: `Q`, `E`, `X` (ultimate) and `4` (= the C key ability), e.g.
  `Pawn_BountyHunter_4_WolfHound` = Fade's Prowler (C), `Ability_E_BountyHunter_ReconDivebomb` = Fade's Haunt (E).
  (Data — slot letters match the cases checked so far.)
- `*_PC` = an agent body. `Smonk_PostDeath_PC` = Clove's post-death form.

## Gameplay effects (buffs/debuffs)

| Effect | Meaning | Status |
|---|---|---|
| `Buff_Assist_<Category>` | Target is inside enemy utility and assist-eligible: a kill on them credits the utility owner | Confirmed (Jett/Raze/Fade in Clove smoke, 8940f8ca R1) |
| `Buff_AssistTail_<Category>` | Grace window after leaving the utility; kills still credit the owner. Smoke = 2.0 s (158/158) | Confirmed |
| Assist effects end when the utility expires too ("left" = left or it ran out) | | Data (R4 smoke end) |
| Assist effects also land on teammates of the caster (e.g. Hush in her own Clove's smoke) | | Data |
| Assist effects land on non-player actors (Prowler, Boom Bot); Prowler kills never give assists | | Confirmed |
| `BombInteractionBuff` | Holding the spike plant key. 4.0 s = full plant. Shorter = released by the player, or cut off by the round transition | Confirmed |
| Many ~0.1 s plant taps in a row (R18 Hush) | Spam-tapping for fun/trolling after the round is decided; no tactical meaning | Confirmed |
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
- Round clock: 1:40 from barrier drop; spike timer 0:45 after plant. Plant takes 4 s.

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
