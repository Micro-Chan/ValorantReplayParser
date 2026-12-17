"""Conservative publication for reviewed windows. A judge never supplies player-facing facts."""

from packets import shortlist


def validate(votes, ids):
    by_id = {}
    if not isinstance(votes, list):
        raise TypeError("Expected an array of votes")
    for row in votes:
        if isinstance(row, list) and len(row) == 5 and row[4] == "":
            row = row[:4]
        if not isinstance(row, list) or len(row) != 4 or not all(isinstance(x, str) for x in row):
            raise ValueError("Expected four strings per vote")
        key, verdict, skill, reason = row
        if key not in ids or key in by_id:
            raise ValueError("Unknown or repeated anchor")
        if verdict not in {"plus", "fix", "ask", "skip"}:
            raise ValueError("Unsupported verdict")
        if not skill and verdict == "skip":
            skill = "other"
        if skill not in {"trade", "spacing", "exposure", "utility", "mechanics", "other"}:
            raise ValueError("Unsupported skill")
        if verdict in ("plus", "fix") and not reason.strip():
            raise ValueError("Missing reason")
        by_id[key] = (verdict, skill)
    if set(by_id) != set(ids):
        raise ValueError("Incomplete assessment")
    return by_id


def verified_skill(item, player, left, right):
    verdict = left[0]
    skills = {left[1], right[1]}
    if right[0] != verdict:
        return None
    evidence = item["evidence"]
    if verdict == "plus" and skills == {"trade"}:
        delay = evidence.get("trade_seconds")
        if item["focus_action"] == "kill" and delay is not None and 0 < delay <= 1.2:
            return "trade"
    if verdict == "plus" and item["focus_action"] == "kill":
        if skills == {"utility"} and evidence.get("same_target_reveal"):
            return "reveal"
        if skills == {"mechanics"} and evidence.get("previous_kill_seconds_ago"):
            return "followup"
    if verdict != "fix" or item["focus_action"] != "death":
        return None
    ally = item.get("ally")
    separation = [x for x in item.get("separation_deg", []) if x is not None]
    if (
        skills == {"spacing"}
        and ally
        and ally[-1] == player[-1]
        and any(evidence.get("both_in_view_at_hit", []))
        and len(separation) >= 2
        and separation[-1] < separation[0]
    ):
        return "spacing"
    planter = item["planted_by"]
    our_count, enemy_count = map(int, item["before"].split("v"))
    if (
        skills <= {"exposure", "utility"}
        and planter
        and planter[-1] == player[-1]
        and our_count > enemy_count
        and "blocked_then_contact" in evidence
        and any(
            "Spycam" in (name or "") and 0 < item["time"] - t <= 1
            for t, name in evidence.get("ability_during_possible_contact", [])
        )
    ):
        return "camera"
    return None


def choose(windows, player, first, second):
    items = shortlist(windows, player)
    ids = {x["anchor"] for x in items}
    if len(ids) != len(items):
        raise ValueError("Duplicate windows")
    left, right = validate(first, ids), validate(second, ids)
    selected = {}
    pending = []
    for item in items:
        key = item["anchor"]
        skill = verified_skill(item, player, left[key], right[key])
        if skill is None:
            if left[key][0] != "skip" or right[key][0] != "skip":
                pending.append(key)
            continue
        # Prefer corroborated patterns, then faster trades. Do not pad with weaker repeats.
        evidence = item["evidence"]
        rank = (
            -len(evidence.get("other_postplant_exposures", [])),
            evidence.get("trade_seconds", 0),
            key,
        )
        if skill not in selected or rank < selected[skill][0]:
            selected[skill] = (rank, item)
    return {k: v[1] for k, v in selected.items()}, pending


def render(viewer, name, facts, packets, first, second):
    """Publish only independently supported, replay-verifiable examples."""
    from build import clip, game

    if (facts["match"], facts["player"]) != (packets["match"], packets["player"]):
        raise ValueError("Wrong match or focus")
    player = packets["player"]
    windows = packets["windows"]
    if viewer["map"]["name"] != name:
        raise ValueError("Viewer map mismatch")
    labels = [p["agent"] + " " + p["team"] for p in viewer["players"]]
    if len(set(labels)) != len(labels) or player not in labels:
        raise ValueError("Ambiguous player label")
    selected, pending = choose(windows, player, first, second)
    db = {e["id"]: e for e in facts["actions"]}
    indexed = {w["anchor"]: w for w in windows}
    if len(indexed) != len(windows) or len(db) != len(facts["actions"]):
        raise ValueError("Duplicate replay facts")
    refs, cards, related, comparisons = {}, [], {}, {}

    def markers(anchor):
        window = indexed[anchor]
        ids = []
        for key, t, count, actor, kind, target, detail in window["events"]:
            row = db[key]
            if (
                row["round"] != db[anchor]["round"]
                or abs(t - row["t"]) > 0.001
                or (actor, target, kind, count)
                != (row["actor"], row["target"], row["type"], row["before"])
            ):
                raise ValueError("Mismatched window events")
            if (
                kind == "kill"
                and actor in labels
                and target in labels
                and not any(
                    abs(k[0] - row["t"]) <= 0.011
                    and k[1] == labels.index(actor)
                    and k[2] == labels.index(target)
                    for k in viewer["kills"]
                )
            ):
                raise ValueError("Viewer kill does not match replay")
            if (
                kind == "revive"
                and actor in labels
                and not any(
                    abs(life[0] - row["t"]) <= 0.011 and life[1] == labels.index(actor)
                    for life in viewer.get("revives", [])
                )
            ):
                raise ValueError("Missing viewer revival")
            expected_detail = (
                [[h["victim"], h["killed"]] for h in row["hits"]] if row["hits"] else row["detail"]
            )
            if kind == "shared_hit":
                detail = [list(hit) for hit in detail]
            if detail != expected_detail:
                raise ValueError("Action detail changed")

            def label(who):
                if who == player:
                    return "you"
                return ("your " if who[-1] == player[-1] else "enemy ") + who[:-2]

            if kind == "kill" and actor and target:
                text = f"{label(actor)} eliminated {label(target)}"
            elif kind == "shared_hit" and actor and any(h["victim"] == player for h in row["hits"]):
                text = f"{label(actor)} hit multiple players"
            elif kind == "spike_planted" and actor:
                text = f"{label(actor)} planted"
            elif kind == "use" and actor == player and detail and "Spycam" in detail:
                text = "You used Spycam"
            elif kind == "reveal" and actor == player and target:
                text = "You revealed " + label(target)
            elif kind == "utility_destroyed" and target == player and actor:
                text = label(actor) + " destroyed your utility"
            elif kind == "utility_effect" and target == player and "turned away" in (detail or ""):
                text = "You turned away from the flash"
            else:
                continue
            ids.append(key)
            refs[key] = (row["round"], row["t"], text[0].upper() + text[1:])
        if anchor not in ids:
            raise ValueError("Missing clip anchor")
        return " ".join(ids)

    for skill in ("spacing", "trade", "camera"):
        if skill not in selected:
            continue
        item = selected[skill]
        anchor = item["anchor"]
        event = db[anchor]
        opponent = item["opponent"][:-2]
        ally = (item.get("ally") or "")[:-2]
        ev = item["evidence"]
        ids = markers(anchor)
        tip = drill = ""
        if skill == "trade":
            if not event["trade"]:
                raise ValueError("Missing trade link")
            loss = db[event["trade"]["loss_id"]]
            delay = event["t"] - loss["t"]
            if (
                loss["actor"] != event["target"]
                or loss["target"] != item["ally"]
                or event["actor"] != player
                or not 0 < delay <= 1.2
                or any(
                    x["round"] == event["round"]
                    and loss["t"] < x["t"] < event["t"]
                    and x["type"] == "revive"
                    and x["actor"] == event["target"]
                    for x in facts["actions"]
                )
                or abs(delay - ev["trade_seconds"]) > 0.001
                or loss["round"] != event["round"]
            ):
                raise ValueError("Trade not supported by loss")
            flash = any(
                x[4] == "utility_effect"
                and x[5] == player
                and x[1] <= loss["t"]
                and "turned away" in (x[6] or "")
                for x in indexed[anchor]["events"]
            )
            tagged = any(
                x[4] == "reveal"
                and x[3] == player
                and x[5] == item["opponent"]
                and "Spycam" in (x[6] or "")
                and x[1] <= loss["t"]
                for x in indexed[anchor]["events"]
            )
            title = "Ready to help " + ally
            story = ""
            if flash:
                title = "You dodged the flash and stayed in the fight"
                story = "You turned away from the flash. "
            angles = item.get("separation_deg", [])
            if tagged and ev.get("last_horizontal_offset_before_loss", 180) <= 1:
                title = "You were ready for the trade"
                story = (
                    f"Your camera tagged the enemy {opponent}. "
                    f"Your aim was already lined up as your {ally} took the fight. "
                )
            elif angles and angles[-1] is not None and angles[-1] > 5:
                story += f"You and {ally} were covering the same opponent from different angles. "
            story += (
                f"You got the enemy {opponent} "
                f"{delay:.2f} seconds after your teammate fell. That left you in a {event['after']}."
            )
        elif skill == "spacing":
            title = f"Give {opponent} two angles to worry about"
            revived = any(
                x[4] == "revive" and x[3] == item["ally"] and x[1] < event["t"]
                for x in indexed[anchor]["events"]
            )
            story = f"{ally} had come back to life. " if revived else ""
            targets = {player, item["ally"]}
            kills = [
                r
                for r in indexed[anchor]["events"]
                if r[4] == "kill"
                and r[3] == item["opponent"]
                and r[5] in targets
                and r[1] >= item["time"]
            ]
            nonlethal = any(
                r[4] == "shared_hit"
                and r[3] == item["opponent"]
                and {h[0] for h in r[6]} >= targets
                and all(h[1] is False for h in r[6])
                for r in indexed[anchor]["events"]
            )

            story += (
                f"At {event['before']}, you and {ally} lined up from {opponent}'s point of view. "
                f"One shot hit both of you."
            )
            if (
                nonlethal
                and [r[5] for r in kills] == [player, item["ally"]]
                and kills[0][1] < kills[1][1]
            ):
                story += f" You both survived that shot. {opponent} then killed you, followed by {ally}."
            tip = (
                f"Stay close enough to help {ally}. If you're looking over their shoulder, "
                f"move sideways behind cover before stepping out. Make {opponent} move their aim between you."
            )
            option = ev.get("earlier_eye_position_clear_at_shot")
            if (
                option
                and option["separation_deg"] > option["at_hit_deg"]
                and option["prior"] < option["shot"]
            ):
                ref = anchor + "_position"
                refs[ref] = (event["round"], option["prior"], "Compare your earlier angle")
                ids += " " + ref
                comparisons[len(cards)] = {
                    "prior": option["prior"],
                    "shot": option["shot"],
                    "opponent": labels.index(item["opponent"]),
                    "ally": labels.index(item["ally"]),
                }
                tip = (
                    f"Tap ‘Compare your earlier angle’. Try that spot in a custom game. "
                    f"The replay suggests you had room to stop there and still cover "
                    f"where {opponent} fired from, without lining up with {ally}."
                )
            drill = (
                f"In a custom game, pick two spots near {(item.get('site') or 'the fight').lstrip('~')} with a friend. Check them from the enemy's side. "
                "Pass if you have to move your aim sideways between the spots and both players can fire back "
                "within one step. Find three pairs that pass."
            )
        else:
            origin = item.get("near", {}).get(item["opponent"])
            if not origin:
                continue
            title = f"Check {origin} before using your camera"
            story = (
                f"Your team was up {event['before']} with the spike planted. "
                f"When you used your camera, you were likely visible from {origin}. "
                f"{opponent} killed you {event['t'] - ev['ability_during_possible_contact'][-1][0]:.2f} seconds later."
            )
            tip = (
                f"Choose where you'll go after planting. If {origin} is still a threat, "
                "keep your gun out until you reach cover, then use your camera."
            )
            drill = (
                f"Have a friend hold {origin} in a custom game. Plant, move to cover and use the camera. "
                "Try five times. Pass if your friend loses sight of you before you use the camera on four tries."
            )
            for key in ev.get("other_postplant_exposures", []):
                other = db[key]
                if other["round"] == event["round"]:
                    continue
                line = f"Earlier, your team was up {other['before']} after planting. "
                previous = indexed[key]
                lost = next(
                    (
                        x
                        for x in reversed(previous["events"])
                        if x[4] == "utility_destroyed" and x[5] == player and x[1] < other["t"] and x[3]
                    ),
                    None,
                )
                if lost and any(
                    x[4] == "use" and x[3] == player and "Spycam" in (x[6] or "") and x[1] < lost[1]
                    for x in previous["events"]
                ):
                    line += (
                        f"{lost[3][:-2]} destroyed your utility. "
                        f"{other['actor'][:-2]} caught you from {origin} "
                        f"{other['t'] - lost[1]:.2f} seconds later. "
                        "This time the danger came after the camera check."
                    )
                else:
                    line += f"{other['actor'][:-2]} also caught you from {origin}."
                related[len(cards)] = (markers(key), line)
                break
        cards.append([ids, title, story, tip, drill])
    result = game(viewer, player, name, refs, cards)
    for i, comparison in comparisons.items():
        result["lessons"][i]["clip"]["comparison"] = comparison
    for i, (ids, story) in related.items():
        result["lessons"][i]["related"] = {"story": story, "clip": clip(viewer, refs, ids, result["me"])}
    result["highlights"] = []
    for skill in ("reveal", "followup"):
        item = selected.get(skill)
        if not item:
            continue
        anchor = item["anchor"]
        event = db[anchor]
        opponent = item["opponent"][:-2]
        history = [db[row[0]] for row in indexed[anchor]["events"] if row[1] < item["time"]]
        history = [x for x in history if x["actor"] == player]
        if skill == "reveal":
            tag = next(
                (
                    x
                    for x in reversed(history)
                    if x["type"] == "reveal" and x["target"] == event["target"]
                ),
                None,
            )
            if not tag or not tag["detail"] or not 0 < event["t"] - tag["t"] <= 3:
                continue
            ability = tag["detail"].split(" (")[0]
            title = f"Quick follow-up on {ability}"
            repeated = any(
                x["type"] == "reveal"
                and x["target"] == event["target"]
                and x["detail"] == tag["detail"]
                and x["t"] < tag["t"]
                for x in history
            )
            lead = (
                f"Your {ability} revealed the enemy {opponent} again. "
                if repeated
                else f"Your {ability} revealed the enemy {opponent}. "
            )
            if any(
                x["type"] == "utility_effect"
                and x["target"] == event["target"]
                and "slowed" in (x["detail"] or "")
                and abs(x["t"] - tag["t"]) < 0.01
                for x in history
            ):
                lead = f"Your {ability} revealed and slowed the enemy {opponent}. "
            story = (
                lead + f"You got the kill {event['t'] - tag['t']:.2f} seconds later, "
                f"taking the round from {event['before']} to {event['after']}."
            )
        else:
            prior = next(
                (
                    x
                    for x in reversed(history)
                    if x["type"] == "kill"
                    and x["target"]
                    and x["target"][-1] != player[-1]
                    and x["target"] != event["target"]
                ),
                None,
            )
            if not prior or not 0 < event["t"] - prior["t"] <= 1:
                continue
            title = "Quick follow-up"
            story = (
                f"You got {prior['target'][:-2]}, then {opponent} just "
                f"{event['t'] - prior['t']:.2f} seconds later. "
                f"That took your team from {prior['before']} to {event['after']}."
            )
        revived = next(
            (
                x
                for x in indexed[anchor]["events"]
                if x[4] == "revive" and x[3] == event["target"] and x[1] > event["t"]
            ),
            None,
        )
        if revived:
            story += f" {opponent} came back to life {revived[1] - event['t']:.2f} seconds later."
        ids = markers(anchor)
        result["highlights"].append(
            {"title": title, "story": story, "clip": clip(viewer, refs, ids, result["me"])}
        )
    return result, pending


if __name__ == "__main__":
    import argparse
    import json
    from pathlib import Path

    from build import publish

    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("prepared", type=Path)
    cli.add_argument("viewer", type=Path)
    cli.add_argument("first_votes", type=Path)
    cli.add_argument("second_votes", type=Path)
    cli.add_argument("output", type=Path)
    args = cli.parse_args()

    def load(path):
        return json.loads(path.read_text(encoding="utf-8-sig"))

    view = load(args.viewer)
    report, pending = render(
        view,
        view["map"]["name"],
        load(args.prepared / "facts.json"),
        load(args.prepared / "windows.json"),
        load(args.first_votes),
        load(args.second_votes),
    )
    publish([report], args.output)
    print(json.dumps({"omitted_for_review": pending}))
