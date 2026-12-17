# Playable coaching lessons

Use the existing CLI viewer export to build a standalone mobile report and a JSON payload for the frontend. A model supplies short citations and plain language. All media comes from the replay export, with no model calls during rendering.

From the repository root, run the following after a Release build.

~~~sh
dotnet src/CliReader/bin/Release/net10.0/CliReader.dll viewer match.vrf --json --output match.json
python tools/coach_clips/build.py match.json checked.md "Cypher A" output
~~~

Use Python 3.10 or later. Use matching replay data and a verified review for the same player. The verifier should resolve IDs against replay events and supply the evidence list. See synthesis.txt and player_format.txt for the instructions to give the writer. Example checked.md structure with illustrative times:

~~~text
[R7E14 R7E15] {TRADE} Give each other room | Sova got you and Clove together. | Leave room to see past Clove. | Practise at A Link with a friend. Freeze when you step out and check if both of you can see the doorway.

## Replay evidence

- R7E14 | 681.3425s | kill Sova B Cypher A A Site
- R7E15 | 681.522s | kill Sova B Clove A A Site
~~~

The builder rejects missing references, mixed rounds and clips longer than thirty seconds. Each lesson in lessons.json includes a bounded clip with absolute replay seconds and a cropped track per player. Player icons and minimaps are shared across lessons within a game. The HTML uses the viewer's track decoder, interpolation and canvas drawing code. It remaps the retained samples to their original ray profiles and shows both teams. Supply --maps with a matching geometry folder when exporting for wall-clipped cones. Without geometry the player labels the simpler direction display. Living counts use recorded deaths and revivals. Re-export older JSON files to include revivals. This is a reconstruction, not the player's actual field of view. Open index.html in a browser that runs JavaScript.

Use decision.trajectory with a coach API callback and the round digest to sample the approach before contact. Give verified movement facts to investigators and synthesis along with the rules. Player counts in movement facts reflect available live poses. Treat missing poses and uncertain trade access conservatively.

## Preparing a review

Run `python tools/coach_clips/replay_bridge.py path/to/CliReader.dll match.vrf private-cache --prepare new-directory --player "Cypher A"`. The directory contains facts.json for verification, all.txt for a compressed full scan and selected.txt for a second independent review. Both scans omit detail. Use separate private caches for different customers.

For live follow-ups configure an MCP stdio server with the same Python command and first three path arguments, omitting --prepare and --player. Use absolute paths. The host pins the file. The bridge advertises the API schemas and returns PNG attachments as image content. Warm the cache before starting a client with short timeouts.

Ask each reviewer to reconstruct the sequence, check living counts, compare acting with waiting, inspect detailed actions and positions and return action IDs. Compare the findings against the rulebook. Ask the writer for an anchor ID, title, tip and practice. Call review.lesson(actions, player, card) for each supported anchor. Merge its references and pass lessons to build.game with the matching viewer export, then build.publish. The factual story is generated locally. Review the suggested tactics and drills before publication. Never treat a failed query as evidence.
