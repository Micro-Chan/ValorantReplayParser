# CLAUDE.md

VALORANT replay (`.vrf`) parser in C# / .NET 10 (SDK pinned in `global.json`). Reverse-engineered format; narrow and
VALORANT-specific, not a general UE replay parser. README.md covers the public API in depth.

**End goal (this fork):** an AI coach built on parsed replays. Prefer output that explains *who did what to whom, when
and with which ability* over raw wire data, and keep utility usage visible even when it has no scoreboard effect (e.g.
effects on Prowlers, Boom Bots, cameras are kept but marked as non-player targets).

## Repo / git

- `origin` = fork `Micro-Chan/ValorantReplayParser`; `upstream` = `michel-giehl/ValorantReplayParser` (original author).
  Pull new upstream work with `git fetch upstream` and merge/cherry-pick into a branch; keep `main` matching origin.
- `.gitattributes` forces LF and marks `*.vrf` binary. `Directory.Build.props` sets `TreatWarningsAsErrors` — any
  warning breaks the build.
- Commit style: conventional prefixes (`feat:`, `fix:`), body explains the wire-level reason. Notable user-facing
  changes get an entry under `## Unreleased` in `CHANGELOG.md`.

## Build / test / run

```powershell
dotnet build ValorantReplayParser.sln
dotnet test ValorantReplayParser.sln
dotnet test tests/Test.Integration/Test.Integration.csproj      # real replays in tests/Test.Integration/Replays
dotnet run --project src/CliReader/CliReader.csproj -- log    "<file.vrf>"
dotnet run --project src/CliReader/CliReader.csproj -- export "<file.vrf>" --output "<dir>"   # NDJSON/JSON export
```

- Local machine has SDK 10.0.404, not the pinned 10.0.301: `global.json` is edited locally to
  `"rollForward": "latestFeature"` and hidden with `git update-index --skip-worktree global.json`. Never commit that
  change (CI relies on the pin). Undo with `--no-skip-worktree` + `git checkout global.json`.
- Tests: NUnit 4 + NSubstitute; integration tests use Snapshooter (`__snapshots__/`; CI sets `SNAPSHOOTER_STRICT_MODE`).
- Local test replays (full matches, ~50–70 MB, all `++Ares-Core+release-13.10`):
  `C:\Users\user\AppData\Local\VALORANT\Saved\Demos\*.vrf`. Do not copy these into the repo; fixtures in
  `tests/Test.Integration/Replays` are small (~0.5 MB) clips.
- A good "does it work" check: run the CLI `log` on each demo and confirm zero diagnostics / no
  `RawPayloadFallback` warnings.

## Pipeline (high level)

1. `Replay.Unreal/Info` + `Header` — replay info, chunk table, header. `ValorantReplayReader` rejects anything other
   than replay version 5.3.2, UE 522/1009, or a branch without a registered payload transform.
2. `Replay.Unreal/Chunks` → `Packets` → `Bunches` — chunk dispatch, Oodle decompression (`Replay.Encoding/Compression`),
   packet/bunch reading, partial-bunch assembly, actor channels, package map / NetGUID cache.
3. `Replay.Encoding/PayloadEncryption` — per-release XOR/PRNG "seeded transform" de-obfuscating payload bits. One class
   per branch in `VersionedTransforms/`, registered in `PayloadTransformRegistry.CreateDefault()`.
4. `Replay.Unreal/Parsing` — binds export groups / RPCs / ClassNetCaches from the replay's export table to descriptors
   (`ExportBindingRegistry`, `FieldBindingCompiler`) and decodes fields.
5. `Replay.Valorant` — VALORANT descriptors (`Descriptors/ValorantDescriptors.CreateCatalog()` is the root registry;
   agents use internal codenames, e.g. Hunter = Sova, Wraith = Omen, Vampire = Reyna, Sarge = Brimstone; each descriptor's `<summary>` names the agent) plus typed models
   (Combat, Economy, Inventory, Movement, Smokes, Walls, Flashes…).
6. `Replay.Valorant.Events` — enrichers turning native events into gameplay events (rounds, kills, flashes, crosshair…).
7. `CliReader` — `log` and `export` commands.

## Supporting a new VALORANT patch (the usual work)

1. Add `ValorantSeededTransformXX_YY` (constants recovered from the game executable) and register it.
2. Run the CLI on a new-patch replay; look for diagnostics, raw fallbacks and wrong values.
3. Field handles shift when Riot inserts properties. Use release-versioned definitions
   (`VersionedDefinition<T>.From(new ReplayReleaseVersion(major, minor), …)`) so older releases keep their layouts —
   see commit `e97409a` (13.10 `DamageIcon`) for the pattern, with a regression test pinned to a packet.
4. `tests/Replay.Valorant.Tests/TestReleases.Current` is the release the unit tests bind against.
