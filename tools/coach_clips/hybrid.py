"""Independent decision discovery, with contextual review and a bounded second search."""
import json

import efficient as base
from round_review import distance


def primary_task(player, name, packets, items, history=()):
    relevant = {v["round"] for v in items.values()}
    return base.request(player, name, [p for p in packets if p["round"] in relevant], items, history=history)



def equipment_state(action):
    # The API exposes the last weapon event. A completed reload can remain there for many seconds.
    return action if action in {"ready", "equipping"} else None


def scan(player, name, packets):
    rounds = {}
    for p in packets:
        def sec(t):
            return round(t-p["live"], 1)
        data = base.summary(p)
        data["contact"] = [[sec(t), place, see, seen, gun] for t, place, see, seen, gun in p["sight"]]
        data["actions"] = [[sec(t), kind, target, detail] for t, _, a, kind, target, _, detail in p["events"]
                           if a == player and kind != "kill" and t >= p["live"]]
        data["returns"] = [[sec(t), a, target] for t, _, a, kind, target, _, _ in p["events"] if kind == "revive"]
        data["incoming"] = [[sec(t), a, kind, detail] for t, _, a, kind, target, _, detail in p["events"]
                            if target == player and kind != "kill" and t >= p["live"]]
        data["switches"] = [[sec(t), gun] for t, gun in p["switch"] if gun == "Melee"]
        data["help"] = [[sec(t), place, gap, shared, gun, equipment_state(action)] for t, place, gap, shared, gun, action in p["support"]
                        if gap <= 12]
        rounds[p["round"]] = {k: v for k, v in data.items() if v}
    return json.dumps(dict(player=player, map=name, rounds=rounds), separators=(",", ":"))


def discoveries(player, packets, rows, items, phase):
    index = {p["round"]: p for p in packets}
    proposals = {}
    skipped = []
    if not isinstance(rows, list):
        raise ValueError("Expected discovery array")
    for row in rows:
        if not isinstance(row, list) or len(row) != 7:
            raise ValueError("Invalid discovery")
        n, stamp, topic, title, story, tip, drill = row
        if (type(n) != int or n not in index or type(stamp) not in (int, float)
                or not all(isinstance(x, str) and x.strip() and len(x) <= 420 for x in row[2:])):
            raise ValueError("Invalid discovery fields")
        p = index[n]
        anchors = [e[0] for e in p["events"] if e[3] == "kill" or e[2] == player]
        anchors.extend(e[1] for e in p["objectives"])
        knives = [t for t, gun in p["switch"] if gun == "Melee"]
        anchors.extend(knives)
        matches = [t for t in anchors if round(t-p["live"], 1) == stamp]
        key = f"{n}.{phase}"
        if not matches or key in items:
            skipped.append(row)
            continue
        t = matches[0]
        a, b = max(p["live"], t-10), min(p["end"], t+5)
        if not a < t <= b or not any(a <= x[0] <= b for x in p["route"]):
            skipped.append(row)
            continue
        cues = [(t, "Knife out")] if t in knives else []
        item = dict(round=n, topic=topic, start=a, end=b, title=title, story=story,
                    positive=False, review=True, cues=cues)
        try:
            base.validate_drafts([[key, tip, drill]], {key:item})
        except ValueError:
            skipped.append(row)
            continue
        items[key] = item
        proposals[key] = [tip, drill]
    return proposals, skipped


def review_task(player, name, packets, records, items, disputed):
    payload = json.loads(base.request(player, name, packets, items, disputed))
    bounds = {}
    for key in disputed:
        item = items[key]
        n = item["round"]
        lo, hi = bounds.get(n, (item["start"], item["end"]))
        bounds[n] = min(lo, item["start"]), max(hi, item["end"])
        payload["decisions"][key].append(item["title"])
    payload["rounds"] = {p["round"]: base.summary(p, bounds[p["round"]]) for p in packets if p["round"] in bounds}
    for meta, _, scenes in records:
        n = meta["n"]
        if n not in bounds:
            continue
        lo, hi = bounds[n]
        for row in payload["rounds"][n].get("support", []):
            row[-1] = equipment_state(row[-1])
        snapshots = []
        for t, people, weapon, action in scenes:
            if not lo-1 <= t <= hi or player not in people:
                continue
            allies = {who[:-2]: pose[0] for who, pose in people.items() if who[-1] == player[-1] and who != player}
            state = [people[player][0], weapon, allies]
            if not snapshots or snapshots[-1][1:] != state:
                snapshots.append([round(t-meta["live"], 1), *state])
        payload["rounds"][n]["samples"] = snapshots
    payload["instructions"] = ("Samples list changes only, [time,our area,weapon,ally areas] once per second, approximate locations. Last decision field is title. Treat every observation and title as an unverified "
        "proposal. Check against the replay including utility effects on the player, time available and alternative "
        "responsibilities. Veto unsupported or misleading claims, unrealistic drills and absolute rules. "
        "Check whether the player had enough time to execute the advice. Current coverage may already be adequate. One sample cannot establish continuous vision. An unknown weapon is not evidence of equipping. Explain votes in 18 words or fewer. Keep at most one per round. Prefer earlier actionable causes.")
    return json.dumps(payload, separators=(",", ":"), ensure_ascii=False)


def combine(player, packets, items, primary, finds):
    drafts = base.validate_drafts(primary, items)
    extra, skipped = discoveries(player, packets, finds, items, "find")
    direct = {items[k]["round"] for k in drafts if not items[k]["positive"] and not items[k]["review"]}
    drafts.update({k: v for k, v in extra.items() if items[k]["round"] not in direct})
    return drafts, skipped


def skill(item):
    # Only group equivalent practical tasks. Similar locations are insufficient.
    topic = item["topic"]
    if topic in ("weapon-readiness", "readiness"):
        return "readiness"
    if topic in ("recovery", "spike-recovery"):
        return "recovery"
    return topic


def choose(items, accepted):
    chosen = {}
    for key in accepted:
        n = items[key]["round"]
        prev = chosen.get(n)
        if prev and not items[prev]["positive"] and not items[key]["positive"]:
            raise ValueError("Competing accepted corrections")
        if not prev or items[prev]["positive"]:
            chosen[n] = key
    return {k: accepted[k] for k in chosen.values()}


def needs_depth(player, packets, items, accepted):
    losses = {p["round"] for p in packets if p["winner"] and p["winner"] != player[-1]}
    wins = sum(p["winner"] == player[-1] for p in packets)
    covered = {skill(items[k]) for k in accepted
               if not items[k]["positive"] and items[k]["round"] in losses}
    return len(losses) - wins >= 5 and len(covered) < 3


def depth_task(player, name, packets, records, windows, items, accepted):
    covered = {items[k]["round"] for k in accepted if not items[k]["positive"]}
    candidates = [p for p in packets if p["winner"] and p["winner"] != player[-1]
                  and p["round"] not in covered]
    payload = json.loads(scan(player, name, candidates))
    payload["instructions"] = (
        "Search the remaining losses for a different, high-impact habit. Focus on the setup before first "
        "contact, exposure while using utility, pressure on an anchor and timing with teammates. No quota. "
        "Do not prescribe changes on ordinary lost duels. Movement is sampled [time,area,weapon,action,nearest "
        "teammate in metres]. Shots [time,speed cm/s,potential contact with final opponent,recorded damage targets] "
        "only cover the last 2.2 seconds before death. Do not infer aim, awareness or the intended target.")
    payload["already_coached"] = sorted({skill(items[k]) for k in accepted if not items[k]["positive"]})
    for p in candidates:
        n = p["round"]
        data = payload["rounds"][str(n)]
        end = next((t for t, _, _, kind, victim, *_ in p["events"] if kind == "kill" and victim == player),
                   p["end"])
        scenes = next(r[2] for r in records if r[0]["n"] == n)
        movement = []
        for t, people, gun, act in scenes:
            if player not in people or not end-10 <= t <= end:
                continue
            pose = people[player]
            gap = min((distance(pose, v) for who, v in people.items()
                       if who != player and who[-1] == player[-1]), default=None)
            movement.append([round(t-p["live"], 1), pose[0], gun, equipment_state(act), gap])
        data["movement"] = movement
        data["shots"] = [[round(t-p["live"], 1), speed, contact, hits]
                         for w in windows if w["anchor"].startswith(f"R{n}E")
                         for t, speed, contact, _, hits in w["shots"] if end-2.21 <= t <= end+.06]
    return json.dumps(payload, separators=(",", ":")), candidates


def group_examples(report):
    groups = {}
    lessons = []
    for card in report["lessons"]:
        topic = skill(card)
        if topic in groups:
            groups[topic].setdefault("examples", []).append(card)
        else:
            lessons.append(card)
            groups[topic] = card
    # Lead with observable contact decisions. Route alternatives depend more heavily on comms.
    lessons.sort(key=lambda card: (skill(card) in {"rotation", "recovery"},
                                   skill(card) != "coverage", not card.get("examples")))
    report["lessons"] = lessons
    report["roundReview"].update(corrections=len(lessons),
                                 examples=sum(len(x.get("examples", [])) for x in lessons))
    return report


def coach(viewer, player, name, packets, records, windows, primary, reviewer, history=()):
    """One blind search and one guided pass, then review. Allow one further search on sparse losses."""
    items = base.catalog(player, packets, records, windows)
    audit = dict(evidence=packets, items=items)

    def ask(stage, task):
        role = "review" if stage.startswith("review") else "find" if stage == "deep" else stage
        provider = reviewer if role == "review" else primary
        audit[stage] = provider(stage, base.system(role), task)
        return audit[stage]

    def check(stage, drafts):
        disputed = base.escalation(items, drafts)
        reviews = ask(stage, review_task(player, name, packets, records, items, disputed)) if disputed else []
        return base.verified_selection(items, drafts, reviews)

    blind = ask("find", scan(player, name, packets))
    guided = ask("primary", primary_task(player, name, packets, items, history)) if items else []
    drafts, skipped = combine(player, packets, items, guided, blind)
    accepted = choose(items, check("review", drafts))
    if needs_depth(player, packets, items, accepted):
        task, subset = depth_task(player, name, packets, records, windows, items, accepted)
        if subset:
            extra, invalid = discoveries(player, subset, ask("deep", task), items, "deep")
            skipped.extend(invalid)
            accepted = choose(items, {**accepted, **check("reviewdeep", extra)})
    audit.update(accepted=accepted, skipped=skipped)
    report = base.render(viewer, player, packets, items, accepted)
    return group_examples(report), audit


def automatic_review(query, prepared, viewer, primary, reviewer, history=()):
    return coach(viewer, *base.prepare_review(query, prepared, viewer), primary, reviewer, history)
