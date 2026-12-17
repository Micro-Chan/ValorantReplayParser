# Local replay evidence API v1

A host launches one child process per replay and exchanges newline-delimited JSON through standard
input and output. No server, provider SDK, model or account is required. The host controls file paths
at launch. Queries use the selected replay, except that `patterns` compares compatible match summaries in the
same cache directory. Give each customer a separate cache directory. Keep the process open across
follow-up questions.

```powershell
dotnet build -c Release
dotnet src/CliReader/bin/Release/net10.0/CliReader.dll coach-api "match.vrf"
```

Optional `--maps <folder>` selects a geometry extraction root. The default is Documents/ValorantMaps
when present. Optional `--cache <folder>` selects a local cache directory. Launch the built DLL
directly for machine use so that build messages never enter the response stream.

## Contract

Send one JSON object per line. Each response is one object with the optional string `id` echoed
and either `result` or `error`. Invalid queries can be corrected in the same session. An invalid
JSON envelope may yield a null id. EOF closes the process. Startup errors go to stderr.
The command accepts up to 16,384 characters per request. The following lines can be pasted in order.

```jsonl
{"id":"a","method":"tools"}
{"id":"b","method":"overview"}
{"id":"c","method":"scoreboard"}
```

`tools` returns the version and a list of methods with descriptions and JSON Schema parameter objects.
A host can take a listed name and add it as `method` alongside the matching parameters and a correlation id.
Use the schema locally. Only send the relevant tools and requested evidence to a future model.
There is no automatic model execution, billing, telemetry or remote upload.

Times are absolute replay seconds, inclusive. Choose round bounds and player labels from `overview`.
Team A started on defense and B on attack where the game supplied team assignments. Clips with
missing team assignments may have only agent labels. Ambiguous labels can combine multiple actors.
A paged response contains `items` and `next`. Repeat the same request with `cursor` set to `next`
until it is null. The default limit is 20 items, maximum 100. A row limit does not enforce a token
budget. A host should measure serialized size before forwarding evidence.

## Low-token review path

Start with `brief`, then ask for the smallest relevant piece of evidence. These examples are
for Cypher A on Lotus. The raw methods below remain available for verification.

```jsonl
{"method":"digest","round":21,"player":"Cypher A","from":2025,"to":2029}
{"method":"inventory","player":"Cypher A","ability":"Cyber Cage (Q)","limit":40}
{"method":"intervals","round":21,"player":"Cypher A","target":"Fade B","from":2026,"to":2027.3,"hz":32}
{"method":"shots","round":21,"player":"Cypher A","target":"Fade B","from":2026,"to":2027.3}
{"method":"visual","round":21,"player":"Cypher A","t":2027,"view":"pov"}
{"method":"recall","frame":"replace-with-returned-frame-id"}
{"method":"patterns","player":"Cypher A","ability":"Cyber Cage (Q)"}
```

- `digest` projects a timeline onto a few fields. The default includes utility, reveals, kills
  and spike interactions. Player focus retains team kills, round decisions and objective context.
  Use `events` for full detail, including assumptions behind inferred balances.
- `inventory` lists barrier-drop balances, observed use times through the first live death
  or round result, and first-death balances. Use the exact ability label including the slot.
  Null values mean unknown or no applicable death.
- `intervals` merges adjacent `history` samples with the same status and head blocker.
  First and last are inclusive sample times. Missing poses and unavailable geometry remain separate
  from occlusion. The first head offset is in degrees. `shots` keeps individual shot outcomes,
  matched player victims and directional geometric contact. Use `exchange` for full details.
- `visual` returns `facts` plus a separate PNG `attachment` on first request. Repeating the
  exact round, player, timestamp and view returns facts only. Mutual means both players have
  potential geometric contact. Scene utility can be outside the frame. Keep only the facts in
  conversation history after inspecting the image. The host controls any resubmission of old messages.
  `recall` returns those facts by frame ID. The session retains 128 frames in insertion order,
  without retaining the PNGs. Use `render` to explicitly request pixels again.
- `patterns` aggregates same-account, same-agent rounds across all indexed matches in this
  cache, including the current one. It uses hashed account identifiers internally, matches across
  team changes, separates actual attacking and defending roles and deduplicates match IDs with
  file hashes as fallback. The host selects the corpus. Queue and patch are not filtered automatically.
  Older archives without a compatible summary must be indexed once with this build.
  Omit the ability filter for opening deaths, trades and post-plant counts alongside ability metrics.
  Examples use the local match reference from `overview`.
- Eligible rounds require a positive known opening balance and a known first-death balance.
  An observation requires equal counts and no recorded use between barrier drop and death.
  `repeated` means observed in at least two matches. `by_start` separates opening quantities.
  Neither repeated observations nor unused charges alone establish mistakes or ability readiness.

## Small initial requests

Start with `overview` and `brief`. Use `moments` to drill into candidate records across rounds.
The brief follows the existing candidate rules, including first matching defuse attempts. It can
omit significant actions. The full event timeline remains available regardless of candidate selection.
The examples below use a Chamber B engagement in round 9 on Bind. Substitute times and names for
other matches.

```jsonl
{"method":"brief","player":"Chamber B","limit":40}
{"method":"moments","player":"Chamber B","types":["trade","opening"],"limit":5}
{"method":"catalog","round":9}
{"method":"events","round":9,"from":827,"to":836,"types":["kill","use","plant_attempt"]}
{"method":"state","round":9,"player":"Chamber B","t":832.65}
{"method":"movement","round":9,"player":"Chamber B","from":832.6,"to":832.8,"limit":5}
{"method":"exchange","round":9,"player":"Chamber B","target":"Yoru A","from":832.6,"to":833}
```

- `catalog` gives counts by event type. `events` defaults to the lower-volume timeline. Explicitly
  request `round_summary`, `shot`, `weapon`, `sound`, `ability_snapshot`, `ability_charges`,
  `ability_cooldown` or `signature_progress` for those streams. Player filtering matches exact
  labels anywhere in a row. Omit it to retain team and environmental context.
- `utility_effect` stores individual round effects. Inspect `reveal`, `reveal_end` and
  `last_seen_marker` separately from ordinary line of sight. Sound sources do not establish hearing.
- `state` returns the latest live pose, last observed equipment update for the active item,
  ability snapshot, later or earlier observations and timed effects. Compare timestamps before
  combining observations. Selection alone cannot establish readiness. Null data means unknown.
- `movement` returns native poses, one per player label and timestamp. If simultaneous samples
  include a world-origin placeholder, a non-origin sample wins. A pose expires after one second,
  on death, or when a revival invalidates the previous body.
- `exchange` includes every resolved shot by either participant within the interval. Inspect
  actual victims in `hits`. The paired sightline uses the last live pose including same-time
  movement before a same-time death. For raw projectile data request `shot` events.
- All evidence is retrospective. Some timeline rows include subsequent outcomes, and positions
  include opponents hidden from the player. Do not treat these as known to the player.

## Spatial evidence and images

```jsonl
{"method":"scene","round":9,"t":832.65}
{"method":"sight","round":9,"t":832.65,"player":"Chamber B","target":"Yoru A"}
{"method":"history","round":9,"from":832.4,"to":832.9,"player":"Chamber B","target":"Yoru A","hz":16}
{"method":"project","round":9,"t":832.65,"player":"Chamber B","point":[10602,-24,375]}
{"method":"cone","round":9,"t":832.65,"player":"Chamber B"}
{"method":"render","round":9,"t":832.65,"player":"Chamber B","view":"pov"}
{"method":"render","round":9,"t":832.65,"player":"Chamber B","view":"overhead"}
```

Positions use Unreal XYZ centimetres with Z up. Velocity is cm/s. Angles are degrees.
Yaw zero faces +X. Standard projection uses 103 degrees horizontal and 16:9. Normalized
screen coordinates run from top left (0,0) to bottom right (1,1). Offscreen points have null U/V.

- `scene` provides all recent live poses, approximate nearest callouts and active smoke spheres
  and wall segments. Callouts approximate locations in XY and can be wrong across floors.
- `sight` tests each head and chest point independently for projection and occlusion.
  `potential_contact` requires the same point to be in frame and clear. The query is directional.
  `history` samples at 1–128 Hz, default 16. Missing poses produce gaps. `project` tests a chosen point.
  Geometry absence leaves clear lines and potential contact null. Sight blockers use the existing
  static map and supported vision utility. Scoped zoom, sensory impairment, some dynamic blockers
  and actual player attention are outside this model.
- `cone` traces 25 horizontal rays across the field of view at eye height, up to 300 metres.
  It clips to the nearest static surface or supported smoke or wall. The cone ignores pitch.
- `render` returns a 480 by 270 PNG, its legend and machine-readable marker coordinates.
  Decode the `base64` field locally into image bytes. Never feed the encoded string as text.
  POV is a depth reconstruction with markers for geometrically visible samples. Overhead is
  omniscient, centered on the observer, with a gold horizontal view fan and 20 cm pixels.
  It projects downward from eye height and can obscure stacked floors. Neither image reproduces
  game textures, HUD, lighting or exact character silhouettes. Both render modes and `cone`
  require the map. Request successive timestamps for a sequence.

## Storage and privacy

The first launch hashes and parses the replay, then writes a compressed archive via a temporary
file in the cache directory. Subsequent launches reuse it for the same replay and CLI build.
The default is the operating system's local application data directory under
`ValorantReplayParser/coach`. The index and a single round of tracks are kept in memory between
requests. Map geometry loads on demand and stays in memory for the session.

Treat cache files as private replay data. They can contain actor metadata. API player references
use agent and team labels and omit the match header's PUUID roster. Do not upload the archive.
Cache entries persist until removed. Close the process before removing an obsolete entry.
The next launch rebuilds a missing entry.

## Replay life tracking, 2026-12-17

The events, catalog and digest queries expose revive records at the life transition time. A player-filtered digest retains all players’ revivals alongside all kills so consumers can track team counts. Rebuild older viewer JSON to populate the revives array.

## All-player actions

Send `{"method":"actions","round":7,"player":"Cypher A","limit":100}`. Player sets the perspective for living counts. All actors remain visible. Use absolute `from` and `to`, optional `types`, and follow `next` as `cursor` until null. The service computes state before applying filters. The IDs are local to the actions stream for that replay and parser version. Do not mix them with digest IDs.

Each record includes a round, replay seconds, type, actor, target, detail, optional approximate place and before/after counts. Counts start from the roster and become unknown on ambiguous labels or inconsistent transitions. A shot and its kill can share a timestamp. Use the kill row for the count transition. A trade links the most recent teammate loss to the same enemy within three seconds. This measures timing only. A shared_hit means one shot record references multiple distinct player victims. Inspect individual killed flags. Multiple victims do not establish multiple deaths, exact bullet paths or player intent.

Actions omits misses and most high-volume streams. Request events with explicit types for raw timeline rows, shots with a player and target, movement for native samples, scene for positions and visual for reconstructed views. Use inventory for charges. See tools/coach_clips/README.md for the local bridge.
