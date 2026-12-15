# Replay queries for the AI coach

Use the [persistent local API](COACH_API.md) for repeated queries or on-demand images.
The commands below produce standalone exports.

Run from the repository root. Each invocation parses one local replay and emits JSON Lines.
Omit `-o` for standard output. The match header contains player identifiers, so keep exports private.

```sh
dotnet run -c Release --project src/CliReader -- coach match.vrf -o index.jsonl
dotnet run -c Release --project src/CliReader -- coach match.vrf --round 9 -o round.jsonl
dotnet run -c Release --project src/CliReader -- coach match.vrf --round 9 --from 827 --to 836 --player "Chamber B" --hz 32 -o window.jsonl
```

1. Read `match`, `scoreboard` and one `round_index` per round. Use the team suffix from the roster.
   The index includes buy start, barrier drop, end, outcome, plant, kills, player totals and counts of
   resolved shot events. These include buy and post-decision activity within the round.
2. Supply a one-based round for a `match` and `query` header followed by chronological events. This includes
   the normal timeline, equipment, shots, sound sources, reveal viewers and potential contact changes.
3. Use either time bound for detail. Both are inclusive absolute replay seconds, clipped to that round.
   For an event at 832.78 s, a two-second lead and a one-second tail use `--from 830.78 --to 833.78`.
   Unknown players, missing rounds and disjoint windows return a nonzero exit status.
   Player focus limits equipment, detailed shots, movement, aim and contact observers. Other players'
   shots remain sound sources. Shared timeline events and perception effects remain available.
   Existing timeline rows can summarize later outcomes, so this is a retrospective API.

## Automatic investigations

```sh
dotnet run -c Release --project src/CliReader -- coach match.vrf --investigate --player "Cypher A" --limit 5 -o review.jsonl
```

Omit the player to scan both teams. Supply `--round` to restrict the search. The default limit is five,
with a range of 1 to 25. Time bounds are reserved for follow-up queries. This mode runs locally using
deterministic rules. It makes no model calls and assigns no performance score.

The match header is followed by an `investigation_index` with candidate counts and zero or more
`investigation` rows in selection order. Each row includes the focal player, replay and game clocks,
an explanation, the triggering event under `anchor`, nearby actions under `context` and supporting
observations under `evidence`. To inspect movement, use the row's round, player and window bounds
in a normal coach query without `--investigate`.

The search includes objective holds, enemy kills, recorded sensory effects and nonlethal exchanges.
It favors underrepresented kinds, then different rounds, then interrupted objective holds and trades
or openings. Earlier events break ties. A three-second exclusion around selected events reduces duplicates.
The results are a sample. Candidate counts can include related events and do not measure mistake frequency.

The window starts three seconds before the action or exchange and usually ends three seconds after it.
Defuses follow the first matching attempt through round end, including later attempts by teammates.
Context may include later outcomes. Shot counts cover the focal player's window through the anchor,
including shots at other targets. Modeled contact timing is sample-dependent. A player can be blinded
during geometric contact. The explanation cannot establish their attention, motive or reaction time.

## Reading the event stream

- Times `t` are replay seconds. Use the query bounds and round number to join rows. The query
  retains finer time precision than the human timeline. Rows with equal times have no implied causal order.
- `weapon` uses the item actor ID. Selection is a request. Equipping and ready are observed state transitions.
  Subtract `began_at_seconds` from the transition time for the observed duration. A missing ready or reload
  end stays open. Magazine and reserve can change independently at one time. Apply all updates at that time.
  `equipment_snapshot` carries the last observed active item within this round into a window.
  `last_selection` is a separate request without a matching active item. Either may be absent.
- `shot` includes fire mode, burst index, reported ammo, rotation, projectile vectors, damage matches,
  latest pose and enemy offsets. A shot may affect multiple targets. `player_damage` takes precedence
  over `object_damage`. `no_recorded_damage` is only a possible miss. `ambiguous` means multiple shots
  could claim the same damage. The shot count excludes effects without both shooter and item IDs.
- `movement` records native movement samples. Horizontal speed and velocity are in cm/s, coordinates in cm,
  view angles in degrees. `view_deviation_deg` measures each projectile against sampled view direction.
  It includes timing differences, recoil and spread. A zero vector gives null. There is no inferred
  accuracy penalty, grounded flag or intent.
- `aim` samples live enemy positions, signed head offsets and clear lines. Horizontal is positive right,
  vertical positive up. On-screen tests the head or chest in the standard field of view. Positions are
  the latest available at or before the query time, up to one second old. Inspect sample times for gaps.
- `contact_start` and `contact_end` are directional, sampled geometric opportunities. Default 16 Hz,
  adjustable from 1 to 128. Brief contacts can fall between samples. `at_boundary` means the target was
  already in view on the first sample. `first_in_query` is scoped to the requested interval.
  An end with reason `query_boundary` means observation stopped. Death and missing poses have separate reasons.
  The model uses local map geometry and supported smoke and wall events. Supply `--maps` or use
  Documents/ValorantMaps. Without geometry, clear lines are null and contact rows are absent.
  Unmodelled blockers, changed map assets, zoom and sensory effects can change actual visibility.
- Inspect `perception_effect` for recorded blind, nearsight and deafening intervals. `reveal_viewers`,
  `reveal_snapshot`, `reveal_end` and `last_seen_marker` describe replicated information.
  Ordinary minimap updates and the player's attention cannot be reconstructed completely.
- `sound` reports footsteps and jump events with source locations when available. Focused shots carry
  their own locations. Emissions do not establish which players heard them.
