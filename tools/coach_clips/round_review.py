"""Round-wide decision evidence. All published timestamps refer to the replay clock."""

import json
import math
from pathlib import Path


def collect_rounds(query, player, viewer, actions):
    """Sample live poses throughout the round, independently of combat anchors."""
    rounds = []
    for meta in viewer["rounds"]:
        n = meta["n"]
        end = next((a["t"] for a in actions if a["round"] == n and a["type"] == "round_decided"),
                   meta.get("end", viewer["length"]))
        attempts = query("events", round=n, types=["plant_attempt", "defuse_attempt"], limit=100)
        if attempts.get("next") is not None:
            raise ValueError("Incomplete objective history")
        scenes = []
        for j in range(math.ceil(end - meta["live"])):
            t = round(meta["live"] + j, 2)
            s = query("scene", round=n, t=t)
            actors = {name: [s["nearest_callouts"].get(name), *pose["position"], round(pose["yaw"])]
                      for name, pose in s["players"].items() if abs(pose["sample"] - t) < .12}
            if player in actors:
                eq = query("state", round=n, player=player, t=t).get("equipment") or {}
                scenes.append([t, actors, eq.get("weapon"), eq.get("action")])
        rounds.append([dict(meta, end=end), attempts["items"], scenes])
    return rounds


def distance(a, b):
    return round(math.dist(a[1:4], b[1:4]) / 100)


def round_packet(query, player, rows, record):
    meta, attempts, scenes = record
    n, live = meta["n"], meta["live"]
    events, route, support = [], [], []
    for i, (t, people, weapon, action) in enumerate(scenes):
        friends = sorted((distance(people[player], pose), name[:-2], pose[0])
                         for name, pose in people.items() if name != player and name[-1] == player[-1])
        if i % 4 == 0 or i == len(scenes)-1:
            route.append([t, people[player][0], weapon, friends[0] if friends else None,
                          [x[2] for x in friends[1:]]])
    for row in rows:
        if row["round"] != n or row["t"] > meta["end"] + .01:
            continue
        kind, actor, target, t = (row[k] for k in ("type", "actor", "target", "t"))
        if kind in ("kill", "revive", "spike_planted") or (
            kind in ("reveal", "utility_destroyed", "utility_effect", "spike_pickup", "spike_drop", "use")
            and player in (actor, target)
        ):
            events.append([round(t, 2), row["before"], actor, kind, target, row["place"],
                           row["detail"] if kind != "kill" else None])
        if kind != "kill" or not actor or not target or actor[-1] != player[-1] and target[-1] != player[-1]:
            continue
        friendly, enemy = (actor, target) if actor[-1] == player[-1] else (target, actor)
        ts = round(t-.15, 4)
        scene = query("scene", round=n, t=ts)
        actors = scene["players"]
        if not scene.get("geometry") or any(
            who not in actors or abs(actors[who]["sample"]-ts) > .12 for who in (player, friendly, enemy)
        ):
            continue
        allies = []
        for name, pose in actors.items():
            if name[-1] == player[-1] and abs(pose["sample"]-ts) <= .12:
                sight = query("sight", player=name, target=enemy, round=n, t=ts)
                if sight.get("potential_contact") is True:
                    allies.append(name[:-2])
        gear = query("state", round=n, player=player, t=ts).get("equipment") or {}
        support.append([round(t, 2), scene["nearest_callouts"].get(player),
                        round(math.dist(actors[player]["position"], actors[friendly]["position"])/100),
                        allies, gear.get("weapon"), gear.get("action")])
    objective = [[a["started_at"], a["ended_at"], a.get("player"), a.get("outcome"),
                  (a.get("at") or {}).get("near")] for a in attempts]
    return dict(round=n, live=live, end=meta["end"], winner=meta.get("win"), route=route,
                events=events, objectives=objective, support=support)


def instruction(player, map_name, packets):
    base = Path(__file__).parent
    return (base / "rounds.txt").read_text(encoding="utf8") + "\nCoach " + player + " on " + map_name + "\n" + json.dumps(packets, separators=(",", ":"))


def enrich(query, player, actions, records, packets, windows):
    """Reconstruct the spike route and check competing fights throughout the player's life."""
    from team_view import summarize
    for packet, (meta, attempts, scenes) in zip(packets, records, strict=True):
        n = meta["n"]
        if packet["round"] != n:
            raise ValueError("Round order mismatch")
        packet["spike"] = [[round(e["t"], 2), e["actor"], e["type"], e["place"]]
                           for e in actions if e["round"] == n and e["type"] in ("spike_pickup", "spike_drop")]
        packet["angles"] = []
        for window in windows:
            if window["anchor"].split("E")[0] != f"R{n}":
                continue
            view = summarize(window["team_view"])
            if "parallel" in view:
                packet["angles"].append([window["opponent"], view])
        contacts, draws = [], []
        previous = None
        for t, people, weapon, action in scenes:
            seen, threats = [], []
            for enemy in people:
                if enemy[-1] == player[-1]:
                    continue
                for a, b, group in ((player, enemy, seen), (enemy, player, threats)):
                    ray = query("sight", round=n, t=t, player=a, target=b)
                    if ray.get("potential_contact") is True:
                        group.append(enemy[:-2])
            if seen or threats:
                contacts.append([t, people[player][0], seen, threats, weapon])
            if previous and weapon and previous != weapon and "Melee" in (previous, weapon):
                draws.append([t, weapon])
            if weapon:
                previous = weapon
        packet["sight"] = contacts
        packet["switch"] = draws
        packet["pressure"] = [[round(e["t"], 2), e["actor"], e["type"], e["target"], e["detail"]]
                              for e in actions if e["round"] == n and e["type"] in ("utility_effect", "reveal")
                              and player not in (e["actor"], e["target"]) and e["t"] <= meta["end"]]
    return packets


def writer_task(player, map_name, packets):
    return "Coach " + player + " on " + map_name + "\n" + json.dumps(packets, separators=(",", ":"))


def candidates(packets, drafts):
    """Do not let a fabricated or out-of-round clip reach the player."""
    import re
    index = {r["round"]: r for r in packets}
    if len(drafts) != 2 or len(index) != len(packets):
        raise ValueError("Expected two reviews of unique rounds")
    eligible = []
    for reviewer, draft in enumerate(drafts):
        if sorted(draft["reviewed"]) != sorted(index):
            raise ValueError("Incomplete round review")
        seen = set()
        for card in draft["cards"]:
            if not isinstance(card, list) or len(card) != 9:
                raise ValueError("Invalid card")
            n, verdict, skill, a, b, title, story, change, drill = card
            if n not in index or n in seen:
                raise ValueError("Unexpected round")
            seen.add(n)
            r = index[n]
            if verdict not in {"fix", "plus"} or skill not in {
                "timing", "rotate", "utility", "coverage", "objective", "space", "readiness"
            }:
                continue
            if not all(isinstance(x, str) and len(x) <= 480 for x in card[5:]):
                continue
            if not title.strip() or not story.strip() or re.search(r"R\d+[EUT]\d+|\d+:\d\d", " ".join(card[5:])):
                continue
            if any(bool(s.strip()) != (verdict == "fix") for s in (change, drill)):
                continue
            if not (r["live"] - .1 <= a < b <= r["end"] + .1 and 1.95 <= b-a <= 16.05):
                continue
            if not any(a-1 <= t <= b+1 for t, *_ in r["route"]):
                continue
            eligible.append((reviewer, card))
    return sorted(eligible, key=lambda x: (x[1][0], x[1][3], x[1][5]))


def audit_task(player, map_name, packets, proposals):
    keep = {card[0] for _, card in proposals}
    return writer_task(player, map_name, {
        "rounds": [r for r in packets if r["round"] in keep],
        "drafts": [[i, *card] for i, (_, card) in enumerate(proposals)],
    })


def grades(proposals, votes):
    if len(votes) != 2:
        raise ValueError("Expected both reviewers")
    pairs = []
    for rows in votes:
        by_id = {}
        for row in rows:
            if not isinstance(row, list) or len(row) != 3:
                raise ValueError("Expected [id, decision, explanation]")
            i, vote, why = row
            if (type(i) is not int or i in by_id or vote not in ("keep", "veto", "unsure")
                    or not isinstance(why, str) or not why.strip()):
                raise ValueError("Invalid review")
            by_id[i] = vote
        if set(by_id) != set(range(len(proposals))):
            raise ValueError("Incomplete verification")
        pairs.append(by_id)
    return [(a, pairs[1][i]) for i, a in sorted(pairs[0].items())]


def disputed(packets, proposals, votes):
    labels = grades(proposals, votes)
    accepted = {card[0] for (_, card), pair in zip(proposals, labels)
                if card[1] == "fix" and pair == ("keep", "keep")}
    ids = {card[0] for (_, card), pair in zip(proposals, labels)
           if card[1] == "fix" and "keep" in pair and card[0] not in accepted}
    return [p for p in packets if p["round"] in ids]


def revision_task(player, map_name, packets, proposals, votes, records):
    """Give each flagged round one revision, with finer movements and counterevidence."""
    selected = disputed(packets, proposals, votes)
    active = {p["round"] for p in selected}
    checks = [{row[0]: row[1:] for row in v} for v in votes]
    feedback = [[card, checks[0][i], checks[1][i]] for i, (_, card) in enumerate(proposals)
                if card[0] in active and card[1] == "fix"]
    detail = {}
    for meta, _, scenes in records:
        n = meta["n"]
        if n not in active:
            continue
        times = [(card[3]-2, card[4]+1) for card, *_ in feedback if card[0] == n]
        detail[n] = [[t, people[player][0], gear, state,
                      [[who[:-2], pose[0], distance(people[player], pose)] for who, pose in people.items()
                       if who != player and who[-1] == player[-1]]]
                     for t, people, gear, state in scenes if any(a <= t <= b for a, b in times)]
    return writer_task(player, map_name, {"rounds": selected, "disputes": feedback, "detail": detail})


def objections(duel_audit):
    """Do not override a concrete objection about the same decision in a wider clip."""
    if not duel_audit:
        return []
    review, second, extra, final = duel_audit["stages"]
    latest = {}
    for votes in (second, final):
        for i, rows in enumerate(votes):
            for key, verdict, skill, _ in rows:
                latest[key, i] = (verdict, skill)
    times = {c["item"]["anchor"]: c["item"]["time"] for c in review["cases"]}
    return [(times[key], skill) for (key, _), (vote, skill) in latest.items() if vote == "object"]


def markers(packet, player, start, end):
    marks = {}

    def add(t, text):
        marks[t] = f"{marks[t]} · {text}" if t in marks else text

    def name(who):
        if who == player:
            return "You"
        return ("Your " if who[-1] == player[-1] else "Enemy ") + who[:-2]

    for t, _, actor, kind, target, _, detail in packet["events"]:
        if kind == "kill" and actor and target:
            victim = "you" if target == player else name(target)
            add(t, f"{name(actor)} eliminated {victim}")
        elif actor == player and kind == "use":
            add(t, "You used " + (detail or "utility").split(" (")[0])
        elif actor == player and target and kind in {"reveal", "utility_effect"}:
            add(t, ("Revealed " if kind == "reveal" else (detail or "Effect") + " · ") + name(target))
        elif target == player and actor and kind == "utility_destroyed":
            add(t, f"{name(actor)} destroyed your utility")
        elif target == player and kind == "utility_effect" and detail:
            add(t, f"{detail} you")
    for t, who, kind, place in packet["spike"]:
        if who:
            add(t, name(who) + (" dropped" if kind == "spike_drop" else " picked up") + " the spike")
    for a, b, actor, outcome, _ in packet["objectives"]:
        if actor:
            add(b, name(actor) + " · " + outcome)
    points = [(t, text) for t, text in sorted(marks.items()) if start <= t <= end]
    if not points or points[0][0]-start > .1:
        points.insert(0, (start, "Watch your team’s positions"))
    if end - points[-1][0] > .1:
        points.append((end, "Check the map again"))
    return points


def publish_rounds(viewer, player, packets, passes, base_report=None, duel_audit=None):
    """Merge accepted round cards without replacing existing verified fight corrections."""
    from build import game
    from copy import deepcopy
    from highlight_selection import score, select

    rounds = {p["round"]: p for p in packets}
    if set(rounds) != {r["n"] for r in viewer["rounds"]}:
        raise ValueError("Viewer rounds do not match evidence")
    report = game(viewer, player, viewer["map"]["name"], {}, [])
    if base_report:
        for field in ("name", "me", "score", "players", "rate"):
            if base_report[field] != report[field]:
                raise ValueError("Incompatible prior report")
        report = deepcopy(base_report)
    prior = {c["clip"]["rounds"][0]["n"] for c in report["lessons"] if c["tip"]}
    blocked = objections(duel_audit)
    choices, nominations = {}, {}
    for proposals, votes in passes:
        for (author, card), pair in zip(proposals, grades(proposals, votes), strict=True):
            n, verdict, skill, start, end, title, story, change, drill = card
            if pair != ("keep", "keep") or n in prior:
                continue
            if any(start-.5 <= t <= end+.5 and skill == category for t, category in blocked):
                continue
            if verdict == "plus":
                nominations.setdefault((n, skill), set()).add(author)
            # Prefer a correction, then the more concise card. Never combine incompatible proposals.
            rank = (verdict != "fix", len(story)+len(change)+len(drill), title)
            if n not in choices or rank < choices[n][0]:
                choices[n] = rank, card
    covered = set(choices) | prior
    report["lessons"] = [x for x in report["lessons"]
                         if x["tip"] or x["clip"]["rounds"][0]["n"] not in covered]
    report["highlights"] = [x for x in report.get("highlights", [])
                            if x["clip"]["rounds"][0]["n"] not in covered]
    refs, cards, topics = {}, [], []
    for _, row in sorted(choices.values(), key=lambda pair: (pair[1][1] != "fix", pair[1][0])):
        n, verdict, skill, a, b, *words = row
        keys = []
        for j, (ts, text) in enumerate(markers(rounds[n], player, a, b)):
            key = f"R{n}P{j}"
            keys.append(key)
            refs[key] = (n, ts, text)
        cards.append([" ".join(keys), *words])
        topics.append(skill)
    fresh = game(viewer, player, report["name"], refs, cards)["lessons"]
    for entry, skill in zip(fresh, topics, strict=True):
        entry["topic"] = skill
        entry["clip"]["wide"] = skill in {"timing", "rotate", "space", "objective"}
        if entry["tip"]:
            report["lessons"].append(entry)
        else:
            n = entry["clip"]["rounds"][0]["n"]
            _, row = choices[n]
            entry["strengthScore"] = score(rounds[n], player, row[3], row[4],
                                           len(nominations[n, skill]) > 1)
            report["highlights"].append(entry)
    report["lessons"].sort(key=lambda x: (not x["tip"], x.get("qualified", False)))
    report["roundReview"] = dict(rounds=len(rounds), added=len(fresh),
                                  corrections=sum(bool(x["tip"]) and not x.get("qualified")
                                                  for x in report["lessons"]),
                                  highlights=len(report["highlights"]) +
                                  sum(not x["tip"] and not x.get("discussion") for x in report["lessons"]))
    return select(report)


def final_task(player, map_name, packets, report, records):
    """Recheck selected new text with higher-frequency routes and both objective clocks."""
    cards = [c for c in report["lessons"] + report["highlights"] if c.get("topic")]
    items = []
    for card in cards:
        clip = card["clip"]
        n = clip["rounds"][0]["n"]
        r = next(x for x in packets if x["round"] == n)
        _, _, scenes = next(x for x in records if x[0]["n"] == n)
        path = [[t, people[player][0], w, act,
                 [[who[:-2], pose[0], distance(people[player], pose)]
                  for who, pose in people.items() if who[-1] == player[-1] and who != player]]
                for t, people, w, act in scenes if clip["start"] <= t <= clip["end"]]
        items.append(dict(card={k: card[k] for k in ("title", "story", "tip", "practice")},
                          data=r, path=path, clip=[clip["start"], clip["end"]]))
    return writer_task(player, map_name, items)


def final_check(report, votes):
    """A specific objection blocks the card. No unreviewed text edits."""
    cards = [c for c in report["lessons"] + report["highlights"] if c.get("topic")]
    ids = {c["clip"]["rounds"][0]["n"] for c in cards}
    if len(ids) != len(cards) or len(votes) != 2:
        raise ValueError("Invalid selection")
    rejected = set()
    for rows in votes:
        seen = set()
        for n, verdict, why in rows:
            if type(n) is not int or n in seen or n not in ids or verdict not in ("pass", "reject") or not why:
                raise ValueError("Invalid final review")
            seen.add(n)
            if verdict == "reject":
                rejected.add(n)
        if seen != ids:
            raise ValueError("Incomplete final review")
    for key in ("lessons", "highlights"):
        report[key] = [c for c in report[key]
                       if not c.get("topic") or c["clip"]["rounds"][0]["n"] not in rejected]
    meta = report["roundReview"]
    meta["added"] -= len(rejected)
    meta["corrections"] = sum(bool(c["tip"]) and not c.get("qualified") for c in report["lessons"])
    meta["highlights"] = len(report["highlights"]) + sum(
        not c["tip"] and not c.get("discussion") for c in report["lessons"])
    return report


def automatic_round_review(query, prepared, viewer, reviewers, base_report=None, duel_audit=None):
    """Two independent callbacks (stage, system, task) returning parsed JSON, without provider coupling."""
    if len(reviewers) != 2 or reviewers[0] is reviewers[1]:
        raise ValueError("Two independent reviewers required")
    facts = json.loads((prepared / "facts.json").read_text(encoding="utf8"))
    windows = json.loads((prepared / "windows.json").read_text(encoding="utf8"))
    info = query("overview")
    player, m = facts["player"], viewer["map"]["name"]
    if (facts["match"] != windows["match"] or facts["match"] != info["match"]
            or player != windows["player"] or info["map"] != m or info["diagnostics"]):
        raise ValueError("Wrong replay or player, or diagnostic errors")
    if not base_report and duel_audit:
        raise ValueError("Missing duel report")
    if base_report and not duel_audit:
        raise ValueError("Missing duel audit")
    if duel_audit:
        from resolution import fingerprint
        if duel_audit["stages"][0]["source"] != fingerprint(windows, *duel_audit["initial"]):
            raise ValueError("Stale duel audit")
    actions = facts["actions"]
    records = collect_rounds(query, player, viewer, actions)
    packets = [round_packet(query, player, actions, rec) for rec in records]
    enrich(query, player, actions, records, packets, windows["windows"])
    audit = {"evidence": packets}

    def ask(stage, system_names, task):
        system = "\n".join((Path(__file__).parent / f"round_{name}.txt").read_text(encoding="utf8")
                           for name in system_names)
        audit[stage] = [call(stage, system, task) for call in reviewers]
        return audit[stage]

    drafts = ask("writer", ["writer"], writer_task(player, m, packets))
    proposals = candidates(packets, drafts)
    votes = ask("audit", ["audit"], audit_task(player, m, packets, proposals)) if proposals else [[], []]
    passes = [(proposals, votes)]
    selected = disputed(packets, proposals, votes)
    if selected:
        revised = ask("revise", ["writer", "revise"],
                      revision_task(player, m, packets, proposals, votes, records))
        retry = [row for row in candidates(selected, revised) if row[1][1] == "fix"]
        if retry:
            passes.append((retry, ask("recheck", ["audit"], audit_task(player, m, selected, retry))))
    report = publish_rounds(viewer, player, packets, passes, base_report, duel_audit)
    if report["roundReview"]["added"]:
        checks = ask("final", ["final"], final_task(player, m, packets, report, records))
        final_check(report, checks)
    return report, audit
