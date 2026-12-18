"""One primary review, targeted tactical review, locally verified facts and clip rendering."""

from collections import Counter
import json
from pathlib import Path
import re

from round_review import collect_rounds, enrich, round_packet, markers
from tactical import analyze
from highlight_selection import score, select
from build import game


def catalog(player, packets, records, windows):
    items = {}
    for packet, record in zip(packets, records, strict=True):
        n = packet["round"]
        if n != record[0]["n"]:
            raise ValueError("Round mismatch")
        for i, item in enumerate(analyze(player, packet, record, windows)):
            items[f"{n}.{i+1}"] = item
    return items


def summary(packet, span=None):
    live = packet["live"]
    def sec(t):
        return round(t-live, 1)

    def inside(t):
        return not span or span[0]-3 <= t <= span[1]+2

    route = []
    for t, place, _, mate, _ in packet["route"]:
        if not inside(t):
            continue
        if span:
            route.append([sec(t), place, mate])
        elif not route or route[-1][1] != place:
            route.append([sec(t), place])
    events = [[sec(t), count, a, b, place] for t, count, a, kind, b, place, _ in packet["events"]
              if kind == "kill" and inside(t)]
    obj = [[sec(a), sec(b), who, result, place] for a,b,who,result,place in packet["objectives"]
           if not span or (a <= span[1]+2 and b >= span[0]-3)]
    data = dict(path=route, kills=events, objectives=obj)
    if span:
        for key in ("support", "switch", "pressure", "sight", "spike"):
            data[key] = [[sec(t), *values] for t, *values in packet[key] if inside(t)]
        data["angles"] = [[who, [sec(t) for t in v["parallel"]], v["group"], v["aligned_areas"],
                           v["enemy_area"], v["sampled_contact"],
                           [[sec(t), kind, area] for t, kind, area in v.get("enemy_smoke_exit", [])]]
                          for who, v in packet["angles"] if v["parallel"][0] <= span[1] and v["parallel"][1] >= span[0]]
        data["utility"] = [[sec(t), a, k, b, detail] for t, _, a, k, b, _, detail in packet["events"]
                           if inside(t) and k in ("use","reveal","utility_effect","utility_destroyed","revive")]
    return {k:v for k,v in data.items() if v}


def request(player, name, packets, items, drafts=None, history=()):
    index = {p["round"]:p for p in packets}
    payload = {"player":player, "map":name, "rounds":{}, "decisions":{}}
    if drafts is None:
        payload["rounds"] = {n:summary(p) for n,p in index.items()}
        # One occurrence per round. These are patterns to investigate, not confirmed mistakes.
        seen = Counter(topic for _,topic in {(x["round"],x["topic"]) for x in items.values() if not x["positive"]})
        payload["recurring"] = {topic:n for topic,n in sorted(seen.items()) if n > 1}
        if history:
            payload["prior_confirmed_topics"] = dict(Counter(history))
    for key, x in items.items():
        if drafts is not None and key not in drafts:
            continue
        n = x["round"]
        packet = index[n]
        times = [round(x[t]-packet["live"], 1) for t in ("start","end")]
        row = ["plus" if x["positive"] else x["topic"], *times, x["story"]]
        if drafts is None and not x["positive"]:
            # Preserve available help and other responsibilities at the decision.
            row.append([[round(t-packet["live"], 1), mate] for t, _, _, mate, _ in packet["route"]
                        if x["start"]-1 <= t <= x["end"]])
        if drafts is not None:
            row.extend(drafts[key])
            payload["rounds"][n] = summary(packet,(x["start"], x["end"]))
        payload["decisions"][key] = row
    return json.dumps(payload, separators=(",", ":"), ensure_ascii=False)


def validate_drafts(raw, items):
    chosen, used = {}, set()
    if not isinstance(raw, list):
        raise ValueError("Expected an array of recommendations")
    for row in raw:
        if not isinstance(row, list) or len(row) != 3 or not all(isinstance(v,str) for v in row):
            raise ValueError("Invalid selection")
        key, tip, drill = row
        if key not in items or key in chosen or items[key]["round"] in used:
            raise ValueError("Unknown, repeated or competing reference")
        if items[key]["positive"]:
            if tip or drill:
                raise ValueError("Advice on positive play")
        elif (not tip.strip() or not drill.strip() or max(len(tip),len(drill)) > 420
              or re.search(r"R\d+[ETU]\d+|\d+:\d\d|\b\d+v\d+\b", tip+" "+drill, re.I)):
            raise ValueError("Invalid advice or exposed reference")
        chosen[key] = [tip, drill]
        used.add(items[key]["round"])
    return chosen


def escalation(items, drafts):
    return {key:v for key,v in drafts.items() if items[key]["review"] and not items[key]["positive"]}


def system(stage):
    return (Path(__file__).parent / ("lean_"+stage+".txt")).read_text(encoding="utf8")


def verified_selection(items, drafts, reviews):
    required = escalation(items, drafts)
    verdicts = {}
    if not isinstance(reviews, list):
        raise ValueError("Expected review array")
    for row in reviews:
        if not isinstance(row, list) or len(row) != 3 or not all(isinstance(x, str) for x in row):
            raise ValueError("Invalid review format")
        key, verdict, why = row
        if key not in required or key in verdicts or verdict not in ("keep", "veto") or not why.strip():
            raise ValueError("Invalid review")
        verdicts[key] = verdict
    if verdicts.keys() != required.keys():
        raise ValueError("Missing review")
    return {k: v for k, v in drafts.items() if verdicts.get(k) != "veto"}


def verify_events(viewer, packets):
    labels = [x["agent"] + " " + x["team"] for x in viewer["players"]]
    # Environmental deaths can have different killer encodings in the viewer.
    kills = {(round(t, 2), labels[a], labels[b]) for t, a, b, *_ in viewer["kills"]
             if a is not None and b is not None and a >= 0 and b >= 0}
    if len(packets) != len(viewer["rounds"]):
        raise ValueError("Round count mismatch")
    for packet in packets:
        for t, _, a, kind, b, *_ in packet["events"]:
            if kind == "kill" and a and b and a[-1] != b[-1] and not any(
                    (round(t+delta, 2), a, b) in kills for delta in (-.01, 0, .01)):
                # Independent clock rounding can differ by one centisecond.
                raise ValueError("Unmatched elimination")


def render(viewer, player, packets, items, selected):
    index = {p["round"]: p for p in packets}
    refs, cards = {}, []
    for key, advice in selected.items():
        item = items[key]
        n, start, end = item["round"], item["start"], item["end"]
        packet = index[n]
        if not packet["live"] <= start < end <= packet["end"] or end-start > 20:
            raise ValueError("Invalid clip bounds")
        points = dict(markers(packet, player, start, end))
        for t, cue in item["cues"]:
            if not start <= t <= end:
                raise ValueError("Marker outside decision")
            if points.get(t) in (None, "Watch your team’s positions", "Check the map again"):
                points[t] = cue
            else:
                points[t] += " · " + cue
        keys = []
        for j, (ts, text) in enumerate(sorted(points.items())):
            ref = f"R{n}P{j}"
            keys.append(ref)
            refs[ref] = (n, ts, text)
        cards.append([" ".join(keys), item["title"], item["story"], *advice])
    report = game(viewer, player, viewer["map"]["name"], refs, cards)
    for card, key in zip(report["lessons"], selected, strict=True):
        item = items[key]
        card["topic"] = topic = item["topic"]
        card["clip"]["wide"] = topic in {"rotation", "advantage", "retake", "recovery"}
        if item["positive"]:
            card["strengthScore"] = score(index[item["round"]], player, item["start"], item["end"], False)
    fixes = sum(not items[k]["positive"] for k in selected)
    report["roundReview"] = dict(rounds=len(packets), corrections=fixes)
    return select(report)


def prepare_review(query, prepared, viewer):
    facts = json.loads((prepared / "facts.json").read_text(encoding="utf8"))
    windows = json.loads((prepared / "windows.json").read_text(encoding="utf8"))
    info = query("overview")
    player, name = facts["player"], viewer["map"]["name"]
    if (facts["match"] != windows["match"] or facts["match"] != info["match"]
            or player != windows["player"] or info["map"] != name or info["diagnostics"]):
        raise ValueError("Wrong replay or player, or diagnostic errors")
    actions = facts["actions"]
    records = collect_rounds(query, player, viewer, actions)
    packets = [round_packet(query, player, actions, rec) for rec in records]
    verify_events(viewer, packets)
    enrich(query, player, actions, records, packets, windows["windows"])
    return player, name, packets, records, windows["windows"]


def automatic_review(query, prepared, viewer, primary, reviewer, history=()):
    """Call each provider at most once. Return the player report and separate private evidence."""
    player, name, packets, records, windows = prepare_review(query, prepared, viewer)
    items = catalog(player, packets, records, windows)
    task = request(player, name, packets, items, history=history)
    drafts = validate_drafts(primary(system("primary"), task), items) if items else {}
    disputed = escalation(items, drafts)
    reviews = reviewer(system("review"), request(player, name, packets, items, disputed)) if disputed else []
    accepted = verified_selection(items, drafts, reviews)
    return render(viewer, player, packets, items, accepted), dict(
        evidence=packets, items=items, drafts=drafts, reviews=reviews, accepted=accepted)
