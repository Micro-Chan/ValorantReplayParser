# Working with the user

How this project is run. Follow it in every session.

## Roles

- The user knows VALORANT deeply (ability behaviour, assist rules, timings) and verifies parser output by watching
  demos in the in-game replay viewer. They play in the test matches (Cypher, Team A, in 8940f8ca).
- Claude does the reverse engineering, code and data analysis.

## Use the data before asking

The user expects Claude to look things up in parser output first. Before asking "did X die / plant / get a kill?",
check `ValorantKill`, `ValorantDamageDealt`, `ValorantSpikePlanted`, effects and the `timeline` command. Ask only for
what the replay cannot answer (on-screen visuals, intent).

**Look game rules up online first** (user, 2026-12-04): ability behaviour, sizes, damage, timings and costs are
published (wiki.playvalorant.com, Liquipedia, patch notes on playvalorant.com). Search before asking the user or
guessing, compare the published numbers with the replay data, and cite the source in the docs. Ask the user only when
sources disagree or say nothing, and say what was found.

## Verification requests

- Reference moments by **round number + in-game clock** (1:40 countdown from barrier drop; spike timer after a plant)
  **and the replay time** (the replay viewer's total-time readout, e.g. 19:43). The `timeline` CLI prints both; its
  replay time matches the viewer.
- **Say what the parser concluded and why, then ask** (user, 2026-12-04): "the map geometry says Gekko had no line to
  Yoru, blocked by `Floor_2_Garden`; is that right?", not a bare "Was Gekko unable to see Yoru?". A bare question
  reads as Claude's belief, and the claim lets the user add context (smokes, where players looked).
- **Only ask about replays the viewer can still open**: the in-game viewer plays only the current patch's replays
  (13.11 as of 2026-12-04; older local demos are 13.10). Check the timeline header's version before asking.
- Give a short numbered list of concrete checks: round, clock, who (agent + team letter), what to look for.
- Use the team labels from PROJECT_STATUS.md (A = started on defence, B = started on attack).
- Separate confirmed facts from inferences. Record confirmed facts in GAME_SEMANTICS.md with the evidence (match,
  round, clock).

## Git workflow

- Feature branches; `main` stays equal to upstream-tracked `origin/main`.
- **No pull requests to upstream** (user, 2026-12-04): the fork `Micro-Chan/ValorantReplayParser` is the user's own;
  pushing to it is fine, merging into michel-giehl's repo is not.
- **Commit and push a tested state before starting a new change** (build + full `dotnet test` green, demos still parse
  with zero diagnostics). Conventional commit prefixes, body explains the wire-level reason.
- Update CHANGELOG.md `## Unreleased` for user-visible changes, and the docs in this folder when facts change.
- `global.json` is locally modified and hidden with `--skip-worktree`; never commit it (see CLAUDE.md).

## Where knowledge lives

Project knowledge belongs in this repository (CLAUDE.md and `docs/`), not in Claude's private memory, so a new chat can
pick up from the repo alone. When something is learned or decided, write it here.
