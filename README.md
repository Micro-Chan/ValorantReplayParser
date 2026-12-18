# ValorantReplayParser

![Build](https://github.com/michel-giehl/ValorantReplayParser/actions/workflows/build.yml/badge.svg?branch=main) ![Test](https://github.com/michel-giehl/ValorantReplayParser/actions/workflows/integration.yml/badge.svg?branch=main) [![Quality Gate Status](https://sonarcloud.io/api/project_badges/measure?project=michel-giehl_ValorantReplayParser&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=michel-giehl_ValorantReplayParser)
<a href="https://discord.gg/QSRSfcege7"><img src="https://discordapp.com/api/guilds/764106279752826930/widget.png?style=banner2"/></a>

`ValorantReplayParser` reads VALORANT replay files (`.vrf`) and emits native decoded events and replay metadata. It is a narrow, VALORANT-specific parser, not a general Unreal Engine replay parser.

For repeated offline queries, launch `dotnet src/CliReader/bin/Release/net10.0/CliReader.dll coach-api match.vrf`
after a Release build. Send `{"method":"tools"}` on stdin to discover the [local replay API](docs/COACH_API.md).
Use the same cache directory across matches for player patterns. The [low-token review path](docs/COACH_API.md#low-token-review-path)
summarizes round events and reuses visual findings within a session. The API also supports compact player briefs, paged event windows, 3D sight tests and PNG reconstructions without a model account.

Run `dotnet run -c Release --project src/CliReader -- coach match.vrf --investigate` to review five
moments with replay timestamps, explanations and supporting events. Add `--player "Cypher A"` to focus on one player.

For AI coach integration, use the [coach query guide](docs/COACH.md). The local CLI exports a match index,
a chronological round or a player-focused time window with movement, equipment, shots and potential contacts.

The NuGet release `0.1.0-alpha.3` is experimental. Replay formats and the public API may change as the reverse-engineered format understanding improves. A replay version passing the compatibility checks does not mean every gameplay feature in that replay is decoded. See the [release notes and migration guide](https://github.com/michel-giehl/ValorantReplayParser/blob/main/CHANGELOG.md) before upgrading from `0.1.0-alpha.2`.

## Requirements and installation

The package targets `net10.0`; consumers need the .NET 10 runtime. Building this repository requires the .NET 10 SDK. Install the prerelease with:

```powershell
dotnet add package ValorantReplayParser --version 0.1.0-alpha.3
```

## Read a replay

The default constructor selects the full parse profile and the built-in VALORANT descriptor catalog. Supply an `IReplayEventSink` to receive events. The sink is called synchronously as events are produced:

```csharp
using System;
using System.IO;
using Replay.Models.Errors;
using Replay.Models.Events;
using Replay.Valorant;

var reader = new ValorantReplayReader(eventSink: new ConsoleEventSink());

try
{
    // Open a fresh stream at the start of the replay for each read.
    using var stream = File.OpenRead("path/to/replay.vrf");
    ValorantReplayReadResult result = reader.Read(stream);

    Console.WriteLine($"Read status: {result.Status}");
    Console.WriteLine($"Packets: {result.PacketStats.PacketCount}");

    foreach (var diagnostic in result.Diagnostics)
    {
        Console.Error.WriteLine($"{diagnostic.Code}: {diagnostic.Message}");
    }

    if (result.SuppressedDiagnosticCount > 0)
    {
        Console.Error.WriteLine(
            $"{result.SuppressedDiagnosticCount} additional diagnostics were omitted from the retained list.");
    }
}
catch (ReplayParseException exception)
{
    // Includes invalid replay metadata/version and malformed replay data.
    Console.Error.WriteLine($"Replay could not be parsed: {exception.Message}");
}

sealed class ConsoleEventSink : IReplayEventSink
{
    public void Emit(ReplayEvent replayEvent)
    {
        Console.WriteLine(
            $"{replayEvent.GetType().Name} at {replayEvent.TimeSeconds:0.000}s " +
            $"(packet {replayEvent.PacketId})");
    }
}
```

`Read` returns a detached `ValorantReplayReadResult` containing metadata, packet and bunch statistics, diagnostics, and export-group summaries. It does not retain the input archive or stream, so the result remains usable after those inputs are disposed.

`Status` is `Completed` when no recoverable warnings were recorded and `CompletedWithWarnings` when one or more warnings were recorded. `Diagnostics` retains up to 1,000 structured warnings; `TotalDiagnosticCount` counts all warnings and `SuppressedDiagnosticCount` reports warnings beyond that retained limit. Current warnings identify partial-bunch sequence errors, incomplete partial bunches at end of input, and speculative typed-decoder fallbacks to raw payloads.

Malformed replay structure, invalid required reads, unsupported full-parse versions, and resource-limit violations fail with a `ReplayParseException` subtype. A returned result means the container was traversed under those rules; it does not promise that every known or unknown VALORANT feature was semantically decoded or that the file contains a complete match.

Events are streamed to the sink and are provisional until `Read` returns successfully. If a later parse error occurs, events already emitted cannot be rolled back. If the sink throws, parsing stops and the original sink exception is propagated.

## High-level gameplay events

The event-project split is a breaking change in the current development version. See the [Unreleased migration guide](CHANGELOG.md#unreleased) for package and namespace changes, removed APIs, and the new enrichment lifecycle.

The core parser emits only `ActorSpawned`, `ActorClosed`, `ExportGroupReceived`, `RpcReceived`, and `NetGuidExported`. Movement batches and effect RPC parameters remain native payloads. Object-reference fields, including damage `EquippableUsed`, expose `NetObjectReference` with the recorded `NetGuid` and its `Path` resolved at decode time; an unknown path is null. Nullable reference fields distinguish an absent update (null) from a recorded null object (`NetGuid == 0`).

The separate `Replay.Valorant.Events` project (package `ValorantReplayParser.Events`) owns movement, shot, footstep, flash, nearsight, wall, combat (damage, kills, assists), gameplay-effect (buffs/debuffs) and spike-plant events, their enrichers, and equipment-name resolution. Consumers explicitly wrap their sink:

```csharp
using Replay.Valorant;
using Replay.Valorant.Events;

var events = new ValorantEventEnricher(new ConsoleEventSink());
var reader = new ValorantReplayReader(eventSink: events);
using var stream = File.OpenRead("path/to/replay.vrf");
var result = reader.Read(stream);
events.Complete();
```

Create a fresh enricher for each replay. Call `Complete()` after a successful read to flush deferred events; repeated completion calls have no effect. The enricher forwards native events alongside derived events. Deferred events can have earlier timestamps than events already delivered. GUID exports include native paths and outer GUIDs so enrichment can also run over a previously captured native event stream.

Gameplay-level events resolve actors to players through `ValorantActorRef` (agent display name, player state, PUUID; Prowlers, Boom Bots, cameras and smokes resolve to their owning agent):

- `Combat.ValorantDamageDealt` for every damage notification on any damageable actor, and `Combat.ValorantKill` for agent deaths with killer and the game's assist list.
- `Effects.ValorantGameplayEffectStarted` / `Refreshed` / `Ended` for every buff and debuff (`ActiveGameplayEffects`), with the instigating player, the utility that applied it and the ability or weapon. `ValorantGameplayEffectKind` labels verified meanings: assist eligibility inside enemy utility, the assist grace window after leaving it, and spike plant interactions.
- `Effects.ValorantSpikePlanted` credits the planter when the spike appears.
- `Rounds.ValorantSpikeEvent` tracks the spike on the ground, pickups, drops, plant and defuse starts, the saved
  checkpoint and detonation. `Rounds.ValorantSpikeAttempt` closes each observed hold with its actor, time,
  position, outcome and checkpoint history.

Derived event namespaces now live under `Replay.Valorant.Events`, for example `Replay.Valorant.Events.Combat.ValorantShotReceived` and `Replay.Valorant.Events.Movement.RemoteCharacterMovementReceived`. Wire descriptors remain in `Replay.Valorant`. CLI logging and JSON export opt into enrichment automatically.

## Inventory and economy descriptors

Inventory and economy data arrive as typed payloads on `ExportGroupReceived` and `RpcReceived` events:

- `AresInventoryDescriptor` exposes character and equippable references, active state, correction fields, and 16 named slot references in `EAresItemSlot` order. `GetDecodedItemSlots()` enumerates only references observed in this update, including explicit GUID zero clears.
- `ItemSlotDescriptor.Contents` exposes a single item reference. `MultiItemSlotDescriptor.MultiContents` exposes an `ItemSlotContentsUpdate` containing the declared array `Count` and sparse indexed `Updates`. Omitted indices retain prior values; a reduced count truncates the array, and count zero means a known empty array.
- `PurchasedItemComponentDescriptor` exposes replicated purchase provenance: purchaseable, purchasing player, session flag, and transaction source.

`AresInventoryDescriptor` is in `Replay.Valorant.GameState`; slot and purchase types are in `Replay.Valorant.Inventory`, and economy descriptors are in `Replay.Valorant.Economy`. Select `ExportCategory.Inventory` or `ExportCategory.Economy` in a parse profile to retain the corresponding identity fields too. Payloads represent individual updates. Use `HasDecoded(propertyName)` to distinguish observed properties from defaults; nullable slot references are null when absent from that update, and GUID zero explicitly clears a reference. Use `ExportGroupReceived.IsDeleted` and `ActorClosed` to track removals in consumer-owned state.

`MoneyManagementComponentDescriptor` exposes observed credits, `OwnerExclusivePlayerInfoDescriptor.RoundInfos` exposes sparse round credit/loadout updates, and gun request parameter descriptors expose recorded request fields. Identity joins, merged inventory/economy snapshots, weapon-name resolution, credit deltas, and round buy classification belong to the analyser. The parser retains the wire references and timestamps without inferring when a client finished equipping.

## Metadata-only reads and input ownership

Use `ReadMetadata` to inspect replay metadata without parsing packet payloads. The example reuses the `reader` from the preceding sample:

```csharp
using var metadataStream = File.OpenRead("path/to/replay.vrf");
ValorantReplayMetadata metadata = reader.ReadMetadata(metadataStream);

Console.WriteLine(metadata.FullParseSupportStatus);
Console.WriteLine(metadata.FullParseUnsupportedReason);
```

Metadata parsing can report `UnsupportedVersion`; a full `Read` rejects such a replay early. `ReadMetadata` still throws for malformed metadata. Reopen the file for a later full read: the stream overload reads from its current position, buffers the remaining bytes, and advances the supplied stream to its end. The reader does not dispose the caller's stream. `FBinaryArchive(Stream)` also buffers the remaining stream contents in memory, so replay size contributes to memory use; the partial-bunch limits do not bound this whole-file buffer.

The same reader instance may be reused for sequential reads, but it does not support concurrent or reentrant reads. With the `FBinaryArchive` overloads, the archive must be positioned at the start of the replay for each operation. Supply a new archive positioned at the beginning for a metadata read followed by a full read.

## Parse profiles and support

The default `ParseProfile` enables all currently defined categories and selects all built-in descriptors and fields unless additional filters are set. `ParseProfile.Minimal` sets enabled categories to `None`, which filters out fields and RPCs assigned gameplay categories. Category-neutral fields can still be decoded. It is useful when replay metadata and packet/bunch traversal are needed without categorized gameplay decoding; it is not a lightweight substitute for full semantic parsing and it does not bypass replay-version validation. Other profiles can select categories, export paths, and fields.

The full reader requires replay version `5.3.2`, game network protocol version `0`, Unreal version values `522/1009`, and a registered payload transform for the replay branch. The transform registry currently contains exactly these branches:

- `++Ares-Core+release-11.06`
- `++Ares-Core+release-11.07`
- `++Ares-Core+release-11.08`
- `++Ares-Core+release-11.09`
- `++Ares-Core+release-11.10`
- `++Ares-Core+release-11.11`
- `++Ares-Core+release-12.00`
- `++Ares-Core+release-12.01`
- `++Ares-Core+release-12.02`
- `++Ares-Core+release-12.03`
- `++Ares-Core+release-12.04`
- `++Ares-Core+release-12.05`
- `++Ares-Core+release-12.06`
- `++Ares-Core+release-12.07`
- `++Ares-Core+release-12.08`
- `++Ares-Core+release-12.09`
- `++Ares-Core+release-12.10`
- `++Ares-Core+release-12.11`
- `++Ares-Core+release-13.00`
- `++Ares-Core+release-13.01`
- `++Ares-Core+release-13.02`
- `++Ares-Core+release-13.04`
- `++Ares-Core+release-13.05`
- `++Ares-Core+release-china-13.05`
- `++Ares-Core+release-13.06`
- `++Ares-Core+release-13.08`
- `++Ares-Core+release-13.09`
- `++Ares-Core+release-china-13.09`
- `++Ares-Core+release-13.10`
- `++Ares-Core+release-13.11`
- `++Ares-Core+release-china-13.11`

An unregistered branch or a mismatch in the replay, protocol, or Unreal versions is unsupported. The reader fails early rather than trying a guessed compatibility path. These version checks establish compatibility with the parser's known container and transform layout, not complete gameplay-semantic coverage.
The China 13.05 transform has recovered payload-vector tests; a complete China replay fixture is not included in this repository.
The China 13.09 transform was recovered from a China 13.09 replay by known plaintext and has payload-vector tests; that replay is not included in this repository.
The global 13.08 transform is verified against native executable outputs; a complete 13.08 replay fixture is not included in this repository.
The global 13.11 transform was recovered from a 13.11 replay by known plaintext against 13.10 replays and has payload-vector tests; that replay is not included in this repository.
The China 13.11 transform was recovered from a China 13.11 replay by known plaintext against global 13.11 replays and has payload-vector tests; that replay is not included in this repository.

Within those explicitly supported branches, descriptors and custom decoders may register release boundaries. A boundary applies from that VALORANT release forward until another boundary replaces it. This is intended for known semantic changes such as shifted field handles; it does not make an unknown branch or wire format supported.

`WasDecoded` on emitted export-group and RPC events indicates that the applicable decoder path ran; it is not a completeness guarantee. For decoded descriptor payloads, `HasDecoded(propertyName)` indicates whether that specific property was decoded and assigned. A `RawPayloadFallback` diagnostic means an explicitly speculative typed decoder rolled back and preserved the bounded payload as raw data.

## Custom descriptor catalogs

The `descriptorCatalog` constructor argument replaces the built-in descriptor catalog completely. To add custom descriptors while keeping the built-in VALORANT descriptors, begin with `ValorantDescriptors.CreateCatalog()` and add your descriptors to that catalog before constructing the reader:

```csharp
using Replay.Valorant;
using Replay.Valorant.Descriptors;
using Replay.Models.Descriptors;
using Replay.Models.Replay;

var catalog = ValorantDescriptors.CreateCatalog();
catalog.Add(new ExportGroupDescriptor("/Game/Custom/Example", ExportCategory.Debug));

var legacy = new ExportGroupDescriptor("/Game/Custom/Versioned", ExportCategory.Debug);
var release1305 = new ExportGroupDescriptor("/Game/Custom/Versioned", ExportCategory.Debug);
catalog.Add(
    new VersionedDefinition<ExportGroupDescriptor>(legacy)
        .From(new ReplayReleaseVersion(13, 5), release1305));

var reader = new ValorantReplayReader(descriptorCatalog: catalog);
```

Replace the example descriptors with your implementations and field definitions. `FieldDescriptorBuilder.Decode` and `RpcDescriptorBuilder.Decode` also accept `VersionedDefinition` values for layouts where only the decoder changes. Class-net-cache variants use the corresponding `DescriptorCatalog.Add` overload. Low-level `ExportBindingRegistry` callers must supply a `ReplayReleaseVersion` when a selected definition contains release boundaries; `ValorantReplayReader` derives it from the replay branch automatically.

Starting from `CreateCatalog()` also preserves VALORANT's stable-subobject class paths and path-alias provider. Passing a new empty `DescriptorCatalog` intentionally replaces those defaults too.

## Progress

| Area | Status |
| --- | --- |
| Player Movement | ✔ |
| Agents | ✔ |
| Abilities | 🚧 (buffs/debuffs with sources ✔; per-ability meanings in progress) |
| Gunplay | ✔ (damage, kills, assists ✔) |
| Game State | 🚧 (rounds, spike plants ✔; scoreboard, teams, round winner ❌) |
| World State | ❌ |
| Stable public API | ❌ |

## Projects

- `Replay.Models`: shared models, parse results, constants, context contracts, and parser errors.
- `Replay.Encoding`: byte/bit archives, `FBinaryArchive`, payload transforms, and Oodle decompression.
- `Replay.Unreal`: replay-info, chunk scanning, replay-header parsing, and the replay-container pipeline.
- `Replay.Valorant`: native VALORANT models, export groups, RPCs, and ClassNetCaches.
- `Replay.Valorant.Events`: derived gameplay events, enrichment, and equipment-name resolution.
- `CliReader`: CLI/demo entry point.
- `*.Tests`: NUnit test projects.

## Build and test

```powershell
dotnet build "ValorantReplayParser.sln"
dotnet test "ValorantReplayParser.sln"
```

## CLI

Log decoded replay activity and a parse summary:

```powershell
dotnet run --project "src\CliReader\CliReader.csproj" -- log "C:\path\to\replay.vrf"
```

Export replay events and movement as JSON:

```powershell
dotnet run --project "src\CliReader\CliReader.csproj" -- export "C:\path\to\replay.vrf" --output "C:\path\to\export"
```

Print a round-by-round match timeline (round/spike clock, each team's buy and loadouts, kills with the weapon or ability and assists, each fight with hits and health/armor before and after, what each utility did, a summary per round (first blood, trades, players alive, damage and utility per player, positions), plants, utility destroyed) for checking against the in-game replay viewer. `--all` adds every damage hit, every buff/debuff start and end with who caused it, and internal effects:

```powershell
dotnet run --project "src\CliReader\CliReader.csproj" -- timeline "C:\path\to\replay.vrf" --output "timeline.txt"
```

`--json` writes the same coach view as JSON lines (one object per line, in replay order) for an AI coach or other
programs:

```powershell
dotnet run --project "src\CliReader\CliReader.csproj" -- timeline "C:\path\to\replay.vrf" --json --output "timeline.jsonl"
```

- The first line (`"type":"match"`) gives the map, version, diagnostics and every player once: `name` (`"Jett A"`;
  team A started on defence, B on attack), agent, team and PUUID. Later lines name players only by `name`.
- Every event line has `type`, `t` (replay seconds), `round`, `phase` (`buy`, `live`, `spike`) and `clock` (the round
  timer from 1:40, or the spike timer from 0:45 after a plant; absent in the buy phase).
- An actor that is not the agent itself is its owner's name plus a `<field>_object` (`"player":"Sage B"`,
  `"player_object":"Barrier Orb (C) wall"`). Places are `{"near":"A Site","x":..,"y":..,"z":..}`.
- Types: `buy_phase`; `barrier_drop` (ult points and per-team `economy`: buy type, loadout value, each player's gear and
  credits); `use` (ability, place, `effects`: what it did to whom and for how long); `effect` (abilities that spawn
  nothing); `smoke`, `wall`, `wall_switch`, `reveal`, `last_seen_marker`, `tablet`; `kill` (weapon, hit region, assists,
  `killer_left` health and armor, `fight`, both players' movement, `sight` with map geometry); `fight` (a duel without
  a kill); `utility_destroyed`, `map_object_broken`, `ult_orb`; `spike_planted`, `plant_attempt`, `defuse_attempt`;
  `round_decided`, `round_transition`; `round_summary` (result, kills with first blood, trades and players alive,
  revives, spike, per-player kills, deaths, damage, utility and loadout value, positions at key moments); and a final
  `scoreboard`. `--all` adds `hit`, `ult_points` and `place` (callout region changes).

#### Spike interactions

Follow `spike_ground`, `spike_pickup` and `spike_drop` in order to track possession. The pickup names the new
carrier. A drop names the old carrier and marks `carrier_killed` when the game reports a carrier death. The initial
ground position comes from the round's spike spawn. Subsequent ground positions come from the landed pickup.
An immediate handoff can happen without the spike landing. A round reset ends possession.

`plant_start` and `defuse_start` open holds. `plant_attempt` and `defuse_attempt` close them, with
`started_at`, `ended_at` and `held_s` in replay seconds. A successful plant also emits `spike_planted`.
`defuse_half` records when the game saved the checkpoint. A later attempt can start with `started_from_half`
even if a different player takes over. `last_progress_s` is the last observed progress before the hold closed.
Use `outcome` for completion, since the last update can precede the end by a tick. `spike_exploded` reports
detonation. Partial clips can lack the start of a hold.

`at` uses the latest available carrier position for transfers and plant starts, and the spike position for
completed plants and defuses. `site_index` is the replay's numeric site. Wingman retains its owner in `player`
and appears as `player_object`. The `agent` field disambiguates custom matches with mid-game agent swaps.

#### Ability tracking

Use `timeline --json` for the following records. Text `timeline --all` prints them as `CHARGES`, `RECHARGE`,
`COOLDOWN` and `KIT`. Casts appear as `use` in JSON and `USE` in both text modes.

| JSON type | Meaning |
| --- | --- |
| `ability_charges` | `remaining` for one equipment `actor`. First observation omits `previous`. `inferred: true` marks an empty starting item inferred from its purchase allowance. `temporary_grant` and `bought_this_round` report supporting fields when present on a change. |
| `signature_progress` | Replicated `progress` toward replenishment. Keep it separate from spendable charges. |
| `ability_cooldown` | `active` follows the game flag. `restarted` marks a new timer while active. `duration` is the replicated setting in seconds when known. The timer may stop early. |
| `ability_snapshot` | One player's known resources at `barrier_drop`, `death` or `round_end` (round decision, with transition as fallback). Entries can include charges, cooldown state and start time in replay seconds, signature progress and fractional fuel. |

Track resources by actor within a replay. Missing counts and timers are unknown. One change can cover multiple
charges. A purchase, refund, recall or refill can change the count without a cast. A positive balance does not
guarantee the player can use the ability. Reyna's Devour counter also pays for ordinary Dismiss (`shared_with`).
Headhunter counts rounds and Blade Storm counts daggers. For agent swaps in custom matches, `player` remains the
match roster key. Read `agent` on snapshots and `ability_agent` on actions for the kit in use.

Write a 2D replay page: every player's position (agent minimap icon) and view direction on the minimap, smokes as
circles at their sight-blocking size, kills, an in-game style kill feed with assists, the spike, the kill and utility
feed per round, round jumps, kill jumps and 0.5-16x
playback. The page is one self-contained HTML file; add `#t-<seconds>` to its address to open at a replay time. The
minimap and agent icons come from valorant-api.com (downloaded once and cached; no replay data is sent). With locally
extracted map geometry (`--maps`, default `Documents\ValorantMaps`) each 103° view cone is cut at the first wall at
eye height (180 rays all around per 75 cm spot a player stood on, cut on the page after 3 m over ground the minimap does not
show; only the distances go into the page, never the geometry) and at smokes. `--json` writes only the data
for a page that loads `replay.json`. No player ids are included:

```powershell
dotnet run --project "src\CliReader\CliReader.csproj" -- viewer "C:\path\to\replay.vrf" --output "match.html"
```

JSON schema version 9 writes decoded object references as `{"net_guid": 123, "path": "..."}` in payloads, diagnostic values, and shot fields. Unknown paths are null. Consumers of schema version 8 must update fields that previously contained a GUID number.

Show the full command or subcommand help:

```powershell
dotnet run --project "src\CliReader\CliReader.csproj" -- --help
dotnet run --project "src\CliReader\CliReader.csproj" -- export --help
```

## Useful libraries
- [VRFKit](https://github.com/yakisoba0728/vrfkit) — Rust library for parsing .vrf files.

## Special thanks

- To the folks from [FortniteReplayDecompressor](https://github.com/Shiqan/FortniteReplayDecompressor) for their work and documentation of the replay system.
- GPT 5.5 for reverse engineering VALORANT payload transformation and movement encoding.

## License and disclaimer

This project is distributed under the MIT License; see [LICENSE](LICENSE).

This project is an independent, community-developed tool and is not affiliated with, endorsed by, sponsored by, or approved by Riot Games. VALORANT, Riot Games, and all related trademarks are the property of Riot Games, Inc.
