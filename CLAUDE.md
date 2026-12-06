# CLAUDE.md

VALORANT replay (`.vrf`) parser in C# / .NET 10. Reverse-engineered format; narrow and VALORANT-specific, not a
general UE replay parser. README.md covers the public API.

**End goal (this fork):** the data layer for an AI coach. Prefer output that explains *who did what to whom, when and
with which ability* over raw wire data, and keep utility usage visible even with no scoreboard effect (effects on
Prowlers, Boom Bots, cameras are kept and marked as non-player targets).

## Start here (every new session)

Project knowledge lives in this repo, not in Claude's memory. Before doing anything, read:

1. [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md) — branch state, what is done, open questions, next steps.
2. [docs/WORKING_WITH_THE_USER.md](docs/WORKING_WITH_THE_USER.md) — how verification, git and questions work here.
3. [docs/GAME_SEMANTICS.md](docs/GAME_SEMANTICS.md) — what effects/signals mean, and which facts the user confirmed.
4. [docs/REVERSE_ENGINEERING_NOTES.md](docs/REVERSE_ENGINEERING_NOTES.md) — wire formats found so far and techniques.

Keep those files current: when a fact is confirmed, a question settled or work lands, update them in the same change.

## Repo / git

- `origin` = fork `Micro-Chan/ValorantReplayParser`; `upstream` = `michel-giehl/ValorantReplayParser` (original author).
  Pull upstream work with `git fetch upstream` and merge/cherry-pick into a branch; keep `main` matching origin.
- Work on feature branches. Commit and push (to `origin`, the user's fork) a tested state before starting new changes.
  **Never open pull requests to `upstream`** (michel-giehl): the fork is for the user's own use.
- `.gitattributes` forces LF and marks `*.vrf` binary. `Directory.Build.props` sets `TreatWarningsAsErrors`; public
  records with any `<param>` doc need all params documented (CS1573).
- Commit style: conventional prefixes (`feat:`, `fix:`, `docs:`), body explains the wire-level reason. User-visible
  changes get an entry under `## Unreleased` in `CHANGELOG.md`.

## Build / test / run

```powershell
dotnet build ValorantReplayParser.sln -c Release
dotnet test ValorantReplayParser.sln -c Release
dotnet run --project src/CliReader/CliReader.csproj -c Release -- timeline "<file.vrf>" -o timeline.txt   # human-readable match timeline (--json: JSON lines for the coach)
dotnet run --project src/CliReader/CliReader.csproj -c Release -- viewer "<file.vrf>" -o match.html  # 2D replay page (minimap, players, smokes, walls)
dotnet run --project src/CliReader/CliReader.csproj -c Release -- log    "<file.vrf>"
dotnet run --project src/CliReader/CliReader.csproj -c Release -- export "<file.vrf>" --output "<dir>"
```

- This machine has SDK 10.0.404, not the pinned 10.0.301: `global.json` is edited locally to
  `"rollForward": "latestFeature"` and hidden with `git update-index --skip-worktree global.json`. Never commit that
  change (CI relies on the pin). Undo with `--no-skip-worktree` + `git checkout global.json`.
- Tests: NUnit 4 + NSubstitute; integration tests use Snapshooter (`__snapshots__/`; CI sets `SNAPSHOOTER_STRICT_MODE`).
  Decoder tests build payloads with a local `BitWriter` (see `ActiveGameplayEffectsDecoderTests`).
- Local test matches (full matches, 50–80 MB, `++Ares-Core+release-13.10` and `13.11`):
  `C:\Users\user\AppData\Local\VALORANT\Saved\Demos\*.vrf`. Never copy them into the repo. Fixtures in
  `tests/Test.Integration/Replays` are short 12.08–13.00 clips.
- "Does it still work" check: every demo parses with zero diagnostics (`timeline` header prints the count).
- Throwaway investigation code goes in a scratch console project outside the repo that references
  `src/Replay.Valorant.Events` (technique notes in docs/REVERSE_ENGINEERING_NOTES.md).

## Pipeline (high level)

1. `Replay.Unreal/Info` + `Header` — replay info, chunk table, header. `ValorantReplayReader` rejects anything other
   than replay version 5.3.2, UE 522/1009, or a branch without a registered payload transform.
2. `Replay.Unreal/Chunks` → `Packets` → `Bunches` — chunk dispatch, Oodle decompression, packet/bunch reading, partial
   bunches, actor channels, package map / NetGUID cache. `ContentBlockPathResolver` resolves content blocks to
   classes; stable subobjects need `AddSubobjectClassPath`.
3. `Replay.Encoding/PayloadEncryption` — per-release "seeded transform" de-obfuscating payload bits. One class per
   branch in `VersionedTransforms/`, registered in `PayloadTransformRegistry.CreateDefault()`.
4. `Replay.Unreal/Parsing` — binds export groups / RPCs / class-net-caches from the replay's export table to
   descriptors (`ExportBindingRegistry`, `FieldBindingCompiler`) and decodes fields.
5. `Replay.Valorant` — descriptors (`Descriptors/ValorantDescriptors.CreateCatalog()` is the root registry; agents use
   codenames, see `ValorantAgentNames`) and typed models (Combat, Economy, Inventory, Movement, AbilitySystem, ...).
   `AbilitySystem/` decodes buffs/debuffs (`ActiveGameplayEffectsDecoder`).
6. `Replay.Valorant.Events` — `ValorantEventEnricher` chains enrichers (movement first:
   `Movement/ValorantPlayerMovementEventEnricher` turns each 128 Hz move into view angles and keys) that turn native events into gameplay events.
   `ValorantActorDirectory` resolves any actor to `ValorantActorRef` (agent, player state, PUUID; utility → owner).
   `Rounds/ValorantTeamEventEnricher` (teams, player teams, round decided) feeds
   `Combat/ValorantCombatEventEnricher` (damage, kills, assists, health/armor `ValorantVitals`, duels), which feeds `Effects/ValorantGameplayEffectEventEnricher`
   (buffs/debuffs, spike planted), then `Vision/ValorantSmokeEventEnricher` (smokes, sizes in `Replay.Valorant/Vision/ValorantSmokes`; Blaze, High Tide and Toxic Screen wall segments and switches, `ValorantWalls`, `ValorantVisionWall`), then `Sight/ValorantSightlineEventEnricher` (kill sightlines; needs a `ValorantMapGeometryLibrary`), then `Vision/ValorantVisionEventEnricher` (ability reveals, minimap last-seen markers), then `Abilities/ValorantTabletEventEnricher` (map tablets), then `Abilities/ValorantUtilityEventEnricher` (utility used), then `Rounds/ValorantUltPointEventEnricher` (ult points with a cause), then `Rounds/ValorantRoundSummaryEventEnricher` (one `ValorantRoundSummary` per round, just before the next buy phase), then the consumer.
   `Replay.Valorant/Abilities/ValorantAbilities` is the ability lookup (class → agent, key, name, role).
   `Replay.Valorant/Abilities/ValorantEffects` is the confirmed effect-meaning lookup (`ValorantGameplayEffect.Info`).
   `Replay.Valorant/Maps/ValorantMapObjects` names map objects (panels, switches) and map codenames;
   `Maps/Geometry` loads locally extracted map geometry (never committed) for raycasts and sightlines;
   `Maps/ValorantCallouts` names callout regions and points (`Maps/ValorantPlayerRegionEventEnricher` emits region changes).
7. `CliReader` — `log`, `export`, `timeline` (text `TimelineRunner`; `--json` `TimelineJsonWriter`), `viewer` (`Viewer/ViewerRunner` builds compact JSON; `Viewer/viewer.html`
   is the embedded page template; `Viewer/Minimaps` caches valorant-api.com minimaps and their world->image transform).

## Supporting a new VALORANT patch

1. Add `ValorantSeededTransformXX_YY` (constants recovered from the game executable) and register it.
2. Run `timeline`/`log` on a new-patch replay; look for diagnostics, raw fallbacks and wrong values.
3. Field handles shift when Riot inserts properties. Use release-versioned definitions
   (`VersionedDefinition<T>.From(new ReplayReleaseVersion(major, minor), …)`) so older releases keep their layouts —
   see commit `e97409a` (13.10 `DamageIcon`). Prefer binding by export name (as the effects decoder does).
4. `tests/Replay.Valorant.Tests/TestReleases.Current` is the release the unit tests bind against.
