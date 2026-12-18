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

Ask each reviewer to reconstruct the sequence, check living counts, compare acting with waiting, inspect detailed actions and positions and return action IDs. Compare the findings against the rulebook. Apply selection.txt before writing. Include the anchor ID, title and verdict. For excellent moments omit advice and practice. For decision or execution mistakes include the verified deficiency, tip and practice. Routine and uncertain moments should be dropped. A review may have zero cards. Call review.lesson(actions, player, card) for each supported anchor. Merge its references and pass lessons to build.game with the matching viewer export, then build.publish. The factual story is generated locally. Review the suggested tactics and drills before publication. Never treat a failed query as evidence.

## Dual review and automatic clips

After building the Release CLI, export a matching viewer JSON with geometry. For each replay run the following from the repository root.

~~~sh
python tools/coach_clips/replay_bridge.py path/to/CliReader.dll match.vrf private-cache --prepare prepared --player "Cypher A" --packets
python tools/coach_clips/quality.py prepared match.json first.json second.json report
~~~

Between those commands give prepared/judge.txt independently to two reviewers. Store their four-string vote arrays in first.json and second.json. Supply only votes generated for this exact preparation. The scripts do not contact providers. Keep prepared files private. Use the same read-only bridge for follow-ups. The host can request more evidence for omitted anchors separately.

The local scan considers all enemy-caused deaths with known pre-fight counts, trades within 1.2 seconds, kills within three seconds of a reveal on that enemy, and successive eliminations within one second. These are retrieval heuristics. The parser still exposes all other actions. Each clip needs two matching assessments of a supported skill and replay corroboration. Unknown anchors, duplicates or partial vote sets fail validation. Disagreement, weak evidence and unsupported skills stay out of the report. The command prints IDs held for further review. A match can yield no lessons.

For each candidate, the bridge samples up to 12 seconds at 4 Hz. The full team_view stays in windows.json. Reviewers see nearby players when everyone within 10 m of the focus faces within 35 degrees of each other over at least four consecutive samples. They also get any recorded smoke exits by the opponent and relevant plant and defuse intervals. An exit requires consecutive inside and outside eye samples against the same active volume. Position labels are approximate. The last two seconds include possible sight for any friendly player, even outside the group. Use the bridge for finer checks. Timestamps on attempt events may mark completion or cancellation. Use the interval start to assess what was already happening.

Coverage takes precedence over a shared hit when the group leaves another direction unchecked. Automatic publication requires two coverage votes, a recent alignment, matching membership and geometry for the last four samples, offsets above 55 degrees for each member at those samples, and no sampled friendly contact in the final two seconds. Related objective attempts or revivals go to review. These thresholds filter candidates. They are not gameplay rules. Short gaps, missing poses, movement behind cover and the limits of sampled sight make it impossible to infer intent or guaranteed safety.

The publisher supports spacing when simultaneous exposure and shared damage are confirmed, post-plant Spycam exposure while ahead, quick trades, reveal follow-ups and rapid second kills. Comparable post-plant deaths can be opened within a lesson. Timing, count transitions and names come from the replay. The advice is selected from local templates. A suggested earlier angle uses actual prior eye samples projected into the later shot scene. It establishes neither that an earlier shot was possible at the time nor that the alternative was safe. The geometry remains approximate. Never treat a sight ray as proof of attention.

Run the Python checks with `python -m unittest discover -s tools/coach_clips`.

## Automatic disagreement review

Use resolution.automatic_review(query, prepared, viewer, reviewers) after preparing packets. The query is the same host-pinned coach API callback as packet(). Pass the prepared directory as a Path and the parsed viewer export. Each of two independent reviewer callbacks takes a stage and prompt and returns the decoded vote array. The caller supplies model transport. Keep original responses and token receipts private.

    report, audit = automatic_review(query, prepared, viewer, [first, second])
    publish([report], output)

The initial stage uses judge.txt. The evidence stage revisits unresolved windows, including ask votes, using weapon transitions, active effects, competing player sight and bidirectional intervals. The tie stage inspects other opponents for substantive splits. Empty follow-ups cost no calls. The latest pair supersedes earlier votes. The publisher checks anchor sets and source fingerprints and generates supported cards locally. Agreement on an unsupported claim cannot publish a correction. A split about turning away during a fight may produce a neutral discussion when another threat is corroborated. It carries no drill. Other unresolved cases stay private. The returned audit contains all stages, including original model text. Store separately from the public report.

Counts on the report describe candidates and investigations. They do not measure mistakes or model accuracy. Equipment observations are sampled at 5 Hz. Sight intervals are geometric estimates at 64 Hz. Neither establishes what someone knew. Tests include missing votes, disagreement, evidence checks and neutral discussions.

### Single-coach suggestions

The evidence and tie stages distinguish an explicit abstention (insufficient evidence to endorse, no concrete objection) from an objection (a competing explanation or contradiction). Legacy skip votes never count as an explicit abstention. The same reviewer must recommend the same skill before and after the competing-threat check. If the peer explicitly abstains in that check, the publisher can offer conditional practice for coverage, weapon readiness, crossing or disengaging. The player sees “Worth trying” and a separate suggestion count. These labels express reviewer agreement and evidence requirements, not calibrated probabilities.

The publisher requires complete competing-opponent samples, no immediate competing sight, and skill-specific evidence. Active objective attempts, revivals and relevant impairments suppress suggestions. A verified correction takes priority over a suggestion for the same skill. A concrete objection can still yield a neutral discussion without advice. Never use withheld or objected votes to manufacture a correction.

## Whole-round review

Use round_review.automatic_round_review with the pinned coach API, prepared packet directory, matching viewer export, and two independent reviewer callbacks. Each callback accepts (stage, system_prompt, task) and returns decoded JSON. Run after automatic_review to include duel cards and respect earlier objections. Alternatively omit both optional arguments to inspect the round-only product.

    from build import publish
    from round_review import automatic_round_review
    report, audit = automatic_round_review(query, prepared, viewer, reviewers, duel_report, duel_audit)
    publish([report], output)

The host pays for up to five calls per reviewer and match. Writer covers every round, audit checks the anonymous proposals, revise and recheck address split recommendations, and final checks the remaining cards with higher-frequency paths. Empty stages are skipped. The exploratory five-second and support scans are excluded from this sequence. Keep all audit payloads private. Provider calls are the host's responsibility.

The local sampler follows the player every second while a fresh pose exists, retains pre-round setup and objective intervals, and checks support near eliminations independently of candidate selection. The model receives approximate route snapshots every four seconds and sampled geometric contacts. Neither lack of sight nor separation proves that support was impossible. Unopposed claims of intent are still hypotheses. Round facts, advice and practice text are model-authored and receive two votes plus final review. These checks cannot guarantee truth. All time markers come from replay actions or bounded window endpoints. Prior verified corrections take priority. At most one new card per round is selected, preferring corrections and then shorter wording. Optional examples are collapsed. The returned roundReview counts are separate from the prior duel review.

### Highlight selection

Each writer nominates at most three positives. The local selector ranks accepted examples before the final review. It gives three points for both coaches independently nominating the same skill in a round, two for shared sight at a fight, one per distinct opponent affected by utility (up to two), and one for overlap with spike activity. Show at most one per skill and round. A third example needs at least three points. These are display heuristics, not confidence estimates. Corrections and discussions take priority. Fewer examples can survive verification.

### Compact whole-match review

Use the same prepared facts, windows, geometry viewer and query callback as automatic_round_review. From this directory call

~~~python
from efficient import automatic_review
from build import publish

report, audit = automatic_review(query, prepared, viewer, primary, reviewer)
publish([report], output_directory)
~~~

Both provider callbacks take (system_text, request_json) and return a parsed JSON list. Supply optional history as previously confirmed topic strings for this player. No history is inferred from other players. Keep audit private. It contains complete packets, the local candidate catalog, drafts, veto reasons and accepted references. Use the existing coach API for deeper queries by round and time. No provider credentials or raw replays are embedded in the report.

The local analyzer uses sampled gear, angles and smoke exits, support at fights, movement with a lead, objective attempts, recovery, utility and rotation timing. It proposes moments for review. Repeated observations count once per round per skill. The primary sees route changes and elimination timelines, selects references and writes changes and drills. Local code owns the factual text, clips and markers. Only selected ambiguous corrections go to the reviewer with expanded context. Clear weapon draw events and highlights bypass that call. Malformed or incomplete votes fail closed and a veto removes the recommendation. Local checks verify event identity, timing, source consistency and selection format. They cannot prove tactical alternatives or catch every inaccurate sentence. A missed local candidate cannot appear in this mode.

### Hybrid review

Call hybrid.automatic_review with the compact inputs. Provider callbacks now take (stage, system_text, request_json) and return parsed JSON. Start an independent conversation per call. Use the same build.publish for the resulting reports. Keep the audit separate.

- The primary provider searches every round without the parser shortlist in find. A separate primary call covers only rounds with local candidates. Time anchors must match a replay event, knife switch or objective end. Unmatched references are recorded privately and skipped.
- The reviewer checks new proposals and ambiguous local advice together in review. Its input includes teammates, pressure, gear and actual sight samples. The compact direct weapon-draw case still takes precedence. Conflicting accepted corrections for one round fail validation.
- With a loss margin of at least five rounds and fewer than three distinct correction topics in lost rounds, deep scans the remaining losses once. It includes the last ten seconds of movement and available shot evidence near death. A separate reviewdeep checks any new proposals. These thresholds bound cost and do not impose a quota.
- One lesson can contain several examples with separate timestamps and playable clips. The player sees one practice drill and can expand each comparison. A correction displaces a highlight in the same round. Raw packet data and all coach API queries remain available.
- Last weapon events are not transition timestamps. Suppress persistent completion and ammo labels in hybrid prompts. A one-second sample cannot establish continuous visibility or player intent.

Run python -m unittest discover -s tools/coach_clips from the repository root.
