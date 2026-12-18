"""Evidence-based second review of unresolved coaching votes."""

import hashlib
import json
from pathlib import Path

from packets import shortlist
from quality import choose


def fingerprint(*args):
    data = json.dumps(args, sort_keys=True, separators=(",", ":"), allow_nan=False)
    return hashlib.sha256(data.encode()).hexdigest()


def detail(query, n, item, player):
    opponent, t = item["opponent"], item["time"]
    start = max(0, t - 3)
    equipment, effects, views = [], set(), []
    for tick in range(15, 0, -1):
        ts = round(t - tick / 5, 4)
        if ts < 0:
            continue
        state = query("state", player=player, round=n, t=ts)
        eq = state.get("equipment") or {}
        key = [eq.get("weapon"), eq.get("action")]
        if not equipment or equipment[-1][1:] != key:
            equipment.append([ts, *key])
        effects.update(x["outcome"] for x in state.get("effects", []) if x.get("outcome"))
        if tick not in (10, 6, 3, 1):
            continue
        scene = query("scene", round=n, t=ts)
        people = scene["players"]
        if not scene.get("geometry") or any(
            p not in people or abs(people[p]["sample"] - ts) > .1 for p in (player, opponent)
        ):
            continue
        other, help_at, threats = [], [], []
        for who, pose in people.items():
            if who in (player, opponent) or abs(pose["sample"] - ts) > .1:
                continue

            def sees(a, b):
                return query("sight", round=n, t=ts, player=a, target=b).get("potential_contact") is True

            if who[-1] == player[-1]:
                if sees(who, opponent):
                    help_at.append(who)
            else:
                if sees(player, who):
                    other.append(who)
                if sees(who, player):
                    threats.append(who)
        views.append([ts, other, help_at, threats])

    def intervals(a, b):
        result = query("intervals", round=n, player=a, target=b, hz=64, limit=100,
                       **{"from": start, "to": t})
        if result.get("next") is not None:
            return []
        return [[x["first"], x["last"], x["status"],
                 (x.get("head_blocker") or "").split("/")[-1][:24]] for x in result["items"]]

    return dict(gear=equipment, effects=sorted(effects), competing=views,
                outgoing=intervals(player, opponent), incoming=intervals(opponent, player))


def prepare(query, packets, first, second):
    windows = packets["windows"]
    player = packets["player"]
    _, pending = choose(windows, player, first, second)
    if query("overview")["match"] != packets["match"]:
        raise ValueError("Different replay")
    reasons = [{r[0]: r[1:4] for r in votes} for votes in (first, second)]
    cases = []
    for item, window in zip(shortlist(windows, player), windows, strict=True):
        anchor = item["anchor"]
        if anchor not in pending:
            continue
        item["evidence"].pop("earlier_eye_position_clear_at_shot", None)
        item["evidence"].pop("sustained_gap", None)
        n = int(anchor[1:].split("E")[0])
        cases.append(dict(item=item, initial=[r[anchor] for r in reasons],
                          shots=window["shots"], **detail(query, n, item, player)))
    return dict(source=fingerprint(packets, first, second), player=player, cases=cases)


def prompt(review):
    base = Path(__file__).parent
    rules = (base / "selection.txt").read_text(encoding="utf8")
    instructions = (base / "resolve.txt").read_text(encoding="utf8")
    return rules + "\n" + instructions + "\nCoach " + review["player"] + ".\n" + json.dumps(
        review["cases"], separators=(",", ":"))

CATEGORIES = {"coverage", "readiness", "crossing", "disengage", "repeat", "plant",
              "spacing", "utility", "trade", "mechanics", "other"}


def decisions(rows, cases):
    ids = {c["item"]["anchor"] for c in cases}
    result = {}
    for row in rows:
        if not isinstance(row, list) or len(row) != 4 or not all(isinstance(s, str) for s in row):
            raise ValueError("Expected four strings per decision")
        anchor, verdict, skill, reason = row
        if (anchor in result or anchor not in ids or verdict not in {"skip", "plus", "fix", "object", "abstain"}
                or skill not in CATEGORIES or not reason.strip()):
            raise ValueError("Invalid decision")
        result[anchor] = (verdict, skill)
    if result.keys() != ids:
        raise ValueError("Missing decision")
    return result


def splits(review, votes):
    a, b = [decisions(v, review["cases"]) for v in votes]
    result = []
    for case in review["cases"]:
        key = case["item"]["anchor"]
        if a[key] != b[key] and {a[key][0], b[key][0]} & {"fix", "plus"}:
            result.append(case)
    return result


def confidence(pair, prior):
    """Only explicit, informed non-objection can support a single-coach suggestion."""
    verdicts = {v for v, _ in pair}
    if not verdicts & {"fix", "plus"}:
        return "withheld"
    if pair[0] == pair[1]:
        return "agreement"
    if verdicts == {"fix", "abstain"} and prior:
        # The same coach must stand by the same remedy after both see the dispute.
        i = next(i for i, vote in enumerate(pair) if vote[0] == "fix")
        if prior[i] == pair[i] and prior[1-i][0] in {"abstain", "object", "skip"}:
            return "qualified"
    return "unresolved"


def investigate(query, review, votes):
    """One bounded escalation. Supply competing opponents and objective context to both judges."""
    import math

    result = []
    player = review["player"]
    for case in splits(review, votes):
        item = case["item"]
        key, t = item["anchor"], item["time"]
        n = int(key[1:].split("E")[0])
        others = {}
        for dt in (1.5, .75, .4, .2, .05):
            ts = round(t - dt, 4)
            scene = query("scene", round=n, t=ts)
            us = scene["players"].get(player)
            if not us or abs(us["sample"] - ts) > .1 or not scene.get("geometry"):
                continue
            for who, pose in scene["players"].items():
                if who[-1] == player[-1] or who == item["opponent"] or abs(pose["sample"] - ts) > .1:
                    continue
                data = others.setdefault(who, {"positions": []})
                data["positions"].append([ts, scene["nearest_callouts"].get(who),
                                          round(math.dist(us["eye"], pose["eye"]) / 100, 1)])
        for who, data in others.items():
            for a, b, name in ((player, who, "outgoing"), (who, player, "incoming")):
                spans = query("intervals", round=n, player=a, target=b, hz=64, limit=100,
                              **{"from": max(t - 2, 0), "to": t})
                data[name] = [[s["first"], s["last"], s["status"]] for s in spans["items"]]
                if spans.get("next") is not None:
                    data[name] = None
        reasons = [next(r[1:] for r in v if r[0] == key) for v in votes]
        result.append(dict(case, other_enemies=others, initial=reasons))
    return dict(source=fingerprint(review, votes), player=player, cases=result)


def check_stage(review, votes, source, expected):
    if review["source"] != source or len(votes) != 2:
        raise ValueError("Stale evidence or missing reviewer")
    cases = review["cases"]
    if [c["item"]["anchor"] for c in cases] != expected:
        raise ValueError("Wrong dispute set")
    return [decisions(v, cases) for v in votes]


def reconcile(packets, original, review, votes, extra, final):
    """Never count repeated opinions as independent votes. Only the latest pair decides."""
    player = packets["player"]
    _, pending = choose(packets["windows"], player, *original)
    a, b = check_stage(review, votes, fingerprint(packets, *original), pending)
    disputed = [c["item"]["anchor"] for c in splits(review, votes)]
    x, y = check_stage(extra, final, fingerprint(review, votes), disputed)
    if review["player"] != player or extra["player"] != player:
        raise ValueError("Wrong player")
    cases = {c["item"]["anchor"]: c for c in review["cases"]}
    for item, window in zip(shortlist(packets["windows"], player), packets["windows"], strict=True):
        if item["anchor"] in cases:
            item["evidence"].pop("sustained_gap", None)
            item["evidence"].pop("earlier_eye_position_clear_at_shot", None)
            case = cases[item["anchor"]]
            if item != case["item"] or case["shots"] != window["shots"]:
                raise ValueError("Changed replay facts")
    for c in extra["cases"]:
        key = c["item"]["anchor"]
        if any(c[k] != v for k, v in cases[key].items() if k != "initial"):
            raise ValueError("Changed case")
        cases[key] = c
    result = {}
    for key, case in cases.items():
        left, right = (x[key], y[key]) if key in x else (a[key], b[key])
        status = confidence([left, right], [a[key], b[key]] if key in x else None)
        result[key] = dict(status=status, pair=[left, right], case=case, escalated=key in x)
    return result


def supported_card(case, player, skill, uncertain=False):
    """Return a factual lesson or a neutral comparison, never model-authored text."""
    item = case["item"]
    if item["focus_action"] != "death":
        return None
    attempts = item.get("attempts", [])
    # An enemy plant elsewhere does not explain a late weapon draw before it started.
    if attempts and (skill != "readiness" or any(
        len(a) != 5 or a[0] != "plant_attempt" or not a[1] or a[1][-1] == player[-1] or a[2] is None
        for a in attempts
    )):
        return None
    t, opponent = item["time"], item["opponent"]
    name = opponent[:-2]
    area = item.get("near", {}).get(player) or item.get("site")
    contacts = [(a, b) for a, b, status, _ in case["incoming"] if status == "contact" and t-.06 <= b <= t+.01]
    if not contacts or not area or any('nearsight' in x.lower() or "blind" in x.lower()
                                      for x in case["effects"]):
        return None
    start, end = contacts[-1]
    if end - start < .12:
        return None
    if skill == "readiness" and not uncertain:
        gear = case["gear"]
        if len(gear) < 2:
            return None
        switch, weapon, action = gear[-1]
        if attempts and min(a[2] for a in attempts) <= start:
            return None
        prior = gear[-2][1]
        if (prior == "Melee" and weapon and weapon not in ("Melee", "Spike") and action == "equipping"
                and switch - start > .25 and not case["shots"] and gear[-2][0] <= start
                and any(a <= start + .03 and b >= switch and status == "contact"
                        for a, b, status, _ in case["outgoing"])):
            cover = [a for a, b, status, _ in case["incoming"]
                     if status == "blocked" and b-a >= .4 and 0 <= start-b <= .04]
            if not cover:
                return None
            return (
                [(cover[-1], "The sightline is blocked"), (start, f"{name} gets a possible shot"),
                 (switch, f"Drawing the {weapon}")],
                "Get your gun out before the opening",
                f"Near {area}, you still had your knife out when the angle opened. "
                f"You were drawing your {weapon} while {name} had a possible shot. You died without firing.",
                f"Use the last stretch behind cover to pull out your {weapon}. "
                "If you need the speed, run with your knife until just before the corner.",
                f"Run the same route near {area} five times in a custom game. Pick a spot to switch. "
                "Count how often you can fire the moment the opening comes into view.",
            )
        if (not prior or prior in ("Melee", "Spike") or weapon != "Melee"
                or not start-.8 <= switch <= start):
            return None
        if not any(s[0] < switch for s in case["shots"]) or any(s[0] > switch for s in case["shots"]):
            return None
        return (
            [(switch, "Knife out"), (start, f"{name} gets a possible shot")],
            "Keep your gun out until you’re clear",
            f"At {area}, you switched from your {prior} to your knife. "
            f"Less than a second later, enemy {name} had a line on you. You had your knife out just before you died.",
            "The extra speed can help you escape. If you still have an opening to cross, "
            "keep your gun ready until a wall blocks the fight.",
            f"In a custom game, repeat the exit at {area} five times. Have a friend peek at different "
            "times. Count how often you can fire straight away without switching back.",
        )
    if skill == "disengage":
        turns = [(a, b) for a, b, status, _ in case["outgoing"]
                 if status == "off_screen" and start <= a and b >= end-.03 and b-a >= .12]
        if not turns:
            return None
        turn = turns[-1][0]
        hits = [s[0] for s in case["shots"] if opponent in s[4] and start <= s[0] < turn]
        if not hits:
            return None
        points = [(hits[-1], f"You hit {name}"), (turn, f"{name} moves outside your view")]
        story = (f"You hit {name} at {area}. For about {end-turn:.1f} seconds after {name} left "
                 "your view, you were still in their line of fire.")
        if uncertain:
            # A second live angle can make this a defensible choice. No blame or drill.
            for who, info in case.get("other_enemies", {}).items():
                for a, b, status in info.get("outgoing") or []:
                    if status == "contact" and turn < a < t:
                        points.append((a, f"Possible sight of {who[:-2]}"))
                        return (points, "Two threats at once", story +
                                f" {who[:-2]} was also briefly in your view just before you died, according to the map. Pause after the hit. "
                                f"Could you keep {name} in view while moving, or did you need to check "
                                f"{who[:-2]} immediately? The replay can’t tell us what you heard.", "", "")
            return None
        return (points, "Keep the fight in view as you move", story,
                "If you’re backing out, move sideways and keep aiming at the opponent until cover "
                "breaks the sightline. Turn sooner if another threat needs your attention.",
                f"Have a friend hold the angle at {area}. Fire and move behind cover five times. "
                "Count how often the wall blocks their view before you turn.")
    if skill == "crossing" and not uncertain:
        angles = item.get("aim_error_deg", [])
        origin = item.get("near", {}).get(opponent)
        if (end-start < .6 or not origin or len(angles) < 3 or min(angles) < 60 or case["shots"]
                or (item.get("moved_m") or 0) < 1 or any(o or threats for _, o, _, threats in case["competing"])):
            return None
        return ([(start, f"Possible sight from {origin}")], "Check the opening before crossing",
                f"Near {area}, {name} had a possible shot from {origin} for about {end-start:.1f} "
                "seconds. You were facing away and didn’t fire.",
                f"Check {origin} before stepping out. If you have to cover another entrance, "
                "ask a teammate to take this one.",
                f"Repeat the crossing at {area} five times with a friend holding {origin}. "
                "Count how often you’re aiming there when they first see you.")
    return None


def automatic_review(query, prepared, viewer, reviewers):
    """Run two independent callables accepting (stage, text), returning vote arrays."""
    from quality import render

    if len(reviewers) != 2 or reviewers[0] is reviewers[1]:
        raise ValueError("Two independent reviewers required")

    def load(name):
        return json.loads((prepared / name).read_text(encoding="utf8"))

    facts, packets = load("facts.json"), load("windows.json")
    if query("overview")["match"] != packets["match"]:
        raise ValueError("Wrong replay")
    initial = [judge("initial", (prepared / "judge.txt").read_text(encoding="utf8"))
               for judge in reviewers]
    review = prepare(query, packets, *initial)

    def ask(stage, evidence):
        if not evidence["cases"]:
            return [[], []]
        task = prompt(evidence)
        if stage == "tie":
            task = ("Final independent check. Initial contains two disputed judgments. Other_enemies "
                    "provides positions [seconds,approximate area,metres from focus] and sight intervals "
                    "to test alternatives. Evaluate the player perspective, hidden threats and objective "
                    "demands. Prioritize what can be practiced. Explicitly object to a misleading recommendation. "
                    "No tools. Return JSON only.\n") + task
        return [judge(stage, task) for judge in reviewers]

    second = ask("evidence", review)
    extra = investigate(query, review, second)
    final = ask("tie", extra)
    stages = (review, second, extra, final)
    report, pending = render(viewer, viewer["map"]["name"], facts, packets, *initial, resolution=stages)
    audit = dict(initial=initial, stages=stages, pending=pending)
    return report, audit


def qualified_card(case, player, skill):
    """An optional practice suggestion needs complete evidence and no visible competing fight."""
    item = case["item"]
    others = case.get("other_enemies")
    if (item["focus_action"] != "death" or item.get("attempts") or others is None
            or len(others) != int(item["before"].split("v")[1]) - 1
            or len(case["competing"]) != 4 or any(o or threats for _, o, _, threats in case["competing"])
            or any(e[2] == "revive" for e in item["events"])
            or any(x in effect.lower() for effect in case["effects"]
                   for x in ("blind", "nearsight", "displaced", "stun", "concuss"))):
        return None
    t = item["time"]
    for enemy in others.values():
        for direction in ("incoming", "outgoing"):
            spans = enemy.get(direction)
            if not spans or spans[-1][1] < t - .04 or spans[0][0] > t - 1:
                return None
            if any(right[0] - left[1] > .04 for left, right in zip(spans, spans[1:])):
                return None
            if any(b > t - 1 and (status == "contact" or
                   (status not in {"blocked", "off_screen"} and a < t - .04))
                   for a, b, status in spans):
                return None
    if skill == "coverage":
        team = item.get("team_view", {})
        group = team.get("group", {})
        origin = item.get("near", {}).get(item["opponent"])
        friends = [p[:-2] for p in group if p != player]
        if (player not in group or not friends or not origin or not team.get("geometry")
                or team.get("sampled_contact") != [] or t-team["parallel"][1] > .51
                or any(v[2] < 55 for v in group.values())
                or any(len(x) > 3 and x[3] == "killed" and 0 < t-x[0] < 1 for x in item["events"])
                or not any(s == "contact" and b-a >= .4 and b >= t-.05
                           for a, b, s, _ in case["incoming"])):
            return None
        return ([(team["parallel"][0], "Compare your team’s view cones")],
                f"Who can check {origin}?",
                f"You and {friends[0]} faced roughly the same way. Enemy {item['opponent'][:-2]} "
                f"had a possible shot from near {origin} while both of you faced away.",
                f"If {friends[0]} can hold the fight ahead alone and nobody has cleared {origin}, "
                "call that you’ll check it. Stay together if your teammate still needs help.",
                "Pause as the cones line up. On your next five group pushes, count how often you "
                "agree who checks the side entrance before moving.")
    if skill not in {"readiness", "disengage", "crossing"}:
        return None
    card = supported_card(case, player, skill)
    if not card:
        return None
    points, _, story, tip, drill = card
    if skill == "readiness" and case["gear"][-1][1] != "Melee":
        return points, "Could you draw your gun sooner?", story, "If the route allows it, " + tip[0].lower() + tip[1:], drill
    title, condition = {
        "readiness": ("When is it safe to switch?", "Try this if you have time to leave with your gun out."),
        "disengage": ("Could you keep the opponent in view?", "Try this when no second angle needs immediate attention."),
        "crossing": ("Which opening needs a check?", "Try this if the lane hasn’t already been cleared."),
    }[skill]
    return points, title, story, condition + " " + tip, drill
