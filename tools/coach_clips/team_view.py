"""Sample team facing and approach routes. Geometry does not establish awareness."""

import math
from itertools import combinations


def difference(a, b):
    return abs((a - b + 180) % 360 - 180)


def error(pose, target):
    x, y, _ = [v - u for u, v in zip(pose["eye"], target["eye"])]
    return difference(pose["yaw"], math.degrees(math.atan2(y, x)))


def team_view(query, n, t, player, target):
    """Store raw samples locally. Send only sustained alignments and route changes."""
    samples, exits = [], []
    previous = {}
    contacts = []
    for tick in range(48, 0, -1):
        ts = round(t - tick / 4, 4)
        if ts < 0:
            continue
        scene = query("scene", round=n, t=ts)
        actors = {k: v for k, v in scene["players"].items() if abs(v["sample"] - ts) <= .1}
        me, enemy = actors.get(player), actors.get(target)
        current = {}
        if enemy:
            for obj in scene.get("obstacles", []):
                if not obj.get("radius") or not obj.get("center"):
                    continue
                key = (obj["ability"], tuple(obj["center"]), obj["radius"])
                d = math.dist(enemy["eye"], obj["center"]) - obj["radius"]
                current[key] = d
                if previous.get(key, 1) <= 0 < d:
                    exits.append([ts, key[0], scene["nearest_callouts"].get(target)])
        previous = current
        if not me or not enemy:
            continue
        group = {}
        for name, pose in actors.items():
            metres = math.dist(me["position"], pose["position"]) / 100
            if name[-1] == player[-1] and metres <= 10:
                group[name] = [round(metres, 1), round(pose["yaw"]) % 360, round(error(pose, enemy))]
        facing = sorted({scene["nearest_callouts"].get(name) for name, pose in actors.items()
                         if name[-1] != player[-1] and scene["nearest_callouts"].get(name)
                         and all(error(actors[who], pose) <= 25 for who in group)})
        samples.append(dict(aligned=facing, t=ts, group=group, place=scene["nearest_callouts"].get(target),
                            geometry=scene.get("geometry", False)))
        # Check the entire team, including potential help from outside the group.
        if tick > 8 or not scene.get("geometry"):
            continue
        for who in actors:
            if who[-1] != player[-1]:
                continue
            sight = query("sight", round=n, t=ts, player=who, target=target)
            if sight.get("potential_contact") is True:
                contacts.append([ts, who])
    return {"samples": samples, "exits": exits, "contacts": contacts}


def summarize(view):
    runs = []
    for s in view["samples"]:
        g = s["group"]
        if len(g) < 2 or any(difference(a[1], b[1]) > 35 for a, b in combinations(g.values(), 2)):
            continue
        if runs and runs[-1][-1]["group"].keys() == g.keys() and s["t"] - runs[-1][-1]["t"] < .26:
            runs[-1].append(s)
        else:
            runs.append([s])
    out = {}
    if view["exits"]:
        out["enemy_smoke_exit"] = view["exits"]
    # Preserve counterexamples, including someone turning to cover the approach.
    runs = [r for r in runs if len(r) >= 4]
    if runs:
        r = max(runs, key=lambda x: (x[-1]["t"], len(x)))
        out["parallel"] = [r[0]["t"], r[-1]["t"]]
        out["group"] = {k: [max(s["group"][k][0] for s in r), r[-1]["group"][k][1],
                            min(s["group"][k][2] for s in r), r[-1]["group"][k][2]] for k in r[0]["group"]}
        out["aligned_areas"] = sorted({a for s in r for a in s["aligned"]})
        out["enemy_area"] = r[-1]["place"]
        out["sampled_contact"] = sorted({name for _, name in view["contacts"]})
        out["geometry"] = all(s["geometry"] for s in r)
    return out


def sustained_gap(view, summary, when):
    """Require a complete final second with no sampled turn back or outside support."""
    if not summary.get("parallel") or summary.get("sampled_contact") or not summary["geometry"]:
        return False
    last = view["samples"][-4:]
    return (
        len(last) == 4
        and when - summary["parallel"][1] <= 1.5
        and all(
            s["geometry"]
            and abs(s["t"] - (when - tick / 4)) < .002
            and s["group"].keys() == summary["group"].keys()
            and all(v[2] > 55 for v in s["group"].values())
            for tick, s in zip(range(4, 0, -1), last)
        )
    )
