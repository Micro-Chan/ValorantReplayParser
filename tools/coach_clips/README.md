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

The builder rejects missing references, mixed rounds and clips longer than thirty seconds. Each lesson in lessons.json includes a bounded clip with absolute replay seconds and a cropped track per player. Player icons and minimaps are shared across lessons within a game. The HTML uses the viewer's track decoder, interpolation and canvas drawing code. It omits vision rays and shows both teams. This is a reconstruction, not the player's actual field of view. Open index.html in a browser that runs JavaScript.
