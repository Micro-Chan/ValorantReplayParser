"""Compact decision windows. Inputs are replay facts, never model summaries."""

import math

from team_view import summarize, sustained_gap, team_view


def candidates(rows, player):
    for e in rows:
        if e["type"] != "kill" or player not in (e["actor"], e["target"]):
            continue
        if not e["before"] or not e["actor"] or not e["target"] or e["actor"][-1] == e["target"][-1]:
            continue
        if e["target"] == player:
            # A missing responsibility can matter at any score.
            yield e
        elif e["actor"] == player:
            # Include prompt conversions of player utility and fast successive eliminations.
            recent = [
                x
                for x in rows
                if x["round"] == e["round"] and 0 < e["t"] - x["t"] <= 3 and x["actor"] == player
            ]
            setup = any(x["type"] == "reveal" and x["target"] == e["target"] for x in recent)
            chain = any(
                x["type"] == "kill" and e["t"] - x["t"] <= 1 and x["target"] != e["target"]
                for x in recent
            )
            if setup or chain or (e["trade"] and e["trade"]["delay"] <= 1.2):
                yield e


def snapshot(players, player, target, mate=None):
    me = players.get(player)
    them = players.get(target)
    ally = players.get(mate)
    if not me or not them:
        return None

    def angle(a, b):
        x, y, *_ = [v - u for u, v in zip(a["position"], b["position"])]
        return math.degrees(math.atan2(y, x))

    def delta(a, b):
        return round(abs((a - b + 180) % 360 - 180), 1)

    return [
        round(math.dist(me["position"], them["position"]) / 100, 1),
        delta(me["yaw"], angle(me, them)),
        delta(angle(them, ally), angle(them, me)) if ally else None,
        me["keys"],
        me["crouching"],
    ]


def earlier_angle(query, n, rows, player, target, mate, when):
    """Reproject actual prior eye positions into the shot scene. Never infer path safety."""
    if not mate or mate[-1] != player[-1]:
        return None
    hit = next(
        (
            r
            for r in rows
            if r["type"] == "shared_hit"
            and r["actor"] == target
            and 0 <= when - r["t"] <= 1.5
            and {player, mate} <= {h["victim"] for h in r["hits"]}
        ),
        None,
    )
    if hit is None:
        return None
    t = hit["t"]
    scene = query("scene", round=n, t=t)
    actors = scene["players"]
    if not scene.get("geometry") or any(p not in actors for p in (player, target, mate)):
        return None
    for who in (player, mate):
        sight = query("sight", round=n, t=t, player=target, target=who)
        if sight.get("potential_contact") is not True:
            return None
    at_hit = snapshot(actors, player, target, mate)[2]
    best = None
    for delta in (0.5, 0.75, 1, 1.25, 1.5):
        prior = round(t - delta, 4)
        if prior < 0 or any(
            r["type"] == "revive" and r["actor"] == player and prior <= r["t"] <= t for r in rows
        ):
            continue
        pose = query("scene", round=n, t=prior)["players"].get(player)
        if not pose or abs(pose["sample"] - prior) > 0.1:
            continue
        angle = snapshot({**actors, player: pose}, player, target, mate)[2]
        if angle <= at_hit or (best and angle <= best["separation_deg"]):
            continue
        ray = query("project", round=n, t=t, player=target, point=pose["eye"])
        if ray.get("clear") is not True:
            continue
        best = {
            "prior": prior,
            "shot": t,
            "separation_deg": angle,
            "at_hit_deg": at_hit,
            "distance_m": round(math.dist(pose["position"], actors[player]["position"]) / 100, 1),
        }
    return best


def packet(rows, player, e, query):
    n, t = e["round"], e["t"]
    target = e["actor"] if e["target"] == player else e["target"]
    events = [x for x in rows if x["round"] == n and t - 7 <= x["t"] <= t + 2]
    mate = e["trade"]["teammate"] if e["actor"] == player and e["trade"] else None
    shared = [
        h["victim"]
        for x in events
        if x["type"] == "shared_hit"
        and x["actor"] == target
        and any(z["victim"] == player for z in x["hits"])
        for h in x["hits"]
        if h["victim"] != player
    ]
    if shared and not mate:
        mate = shared[0]
    pivot = t - e["trade"]["delay"] if e["actor"] == player and e["trade"] else t
    frames = {}
    angles = {}
    positions = []
    callouts = {}
    if mate:
        angles["ally"] = mate
    for offset in (-1, -0.2, -0.05):
        ts = round(pivot + offset, 4)
        scene = query("scene", round=n, t=ts)
        callouts[ts] = {who: scene["nearest_callouts"].get(who) for who in (player, target, mate) if who}
        actors = scene["players"]
        if player in actors:
            positions.append(actors[player]["position"])
        if mate in actors and player in actors and target in actors:
            angles[ts] = round(math.dist(actors[mate]["position"], actors[player]["position"]) / 100, 1)
        frames[ts] = snapshot(scene["players"], player, target, mate)
    exposure = []
    if scene.get("geometry"):
        for observer, subject in ((target, player), (target, mate)):
            if not subject:
                continue
            vis = query(
                "intervals",
                round=n,
                player=observer,
                target=subject,
                hz=32,
                limit=100,
                **{"from": max(pivot - 1.5, 0), "to": t},
            )
            exposure.append(
                [
                    observer,
                    subject,
                    [[round(z["first"], 3), round(z["last"], 3), z["status"]] for z in vis["items"]],
                ]
            )
    shots = []
    cursor = 0
    while True:
        data = query(
            "exchange",
            round=n,
            player=player,
            target=target,
            cursor=cursor,
            limit=100,
            **{"from": max(t - 2.2, 0), "to": t + 0.05},
        )
        for x in data["items"]:
            if x["shooter"] != player:
                continue
            sight = x.get("sight") or {}
            speed = x.get("speed_cm_s")
            shots.append(
                [
                    round(x["t"], 3),
                    round(speed) if speed is not None else None,
                    sight.get("potential_contact"),
                    x["outcome"],
                    [h.get("victim") for h in x["hits"] if h.get("is_player_character")],
                ]
            )
        cursor = data["next"]
        if cursor is None:
            break
    planted = next(
        (x["actor"] for x in rows if x["round"] == n and x["type"] == "spike_planted" and x["t"] <= t),
        None,
    )
    facts = []
    for x in events:
        if x["type"] in (
            "kill",
            "revive",
            "shared_hit",
            "spike_planted",
            "plant_attempt",
            "defuse_attempt",
        ) or (
            player in (x["actor"], x["target"])
            and x["type"] in ("reveal", "utility_destroyed", "utility_effect", "use")
        ):
            facts.append(
                [
                    x["id"],
                    round(x["t"], 3),
                    x["before"],
                    x["actor"],
                    x["type"],
                    x["target"],
                    [(h["victim"], h["killed"]) for h in x["hits"]] if x["hits"] else x["detail"],
                ]
            )
    return {
        "team_view": team_view(query, n, t, player, target),
        "attempts": [
            [x["type"], x.get("player"), x.get("started_at"), x.get("ended_at"), x.get("outcome")]
            for x in query("events", round=n, types=["plant_attempt", "defuse_attempt"], limit=100)["items"]
            if (x.get("started_at") or x["t"]) <= t and x["t"] >= t - 12
        ],
        "earlier_angle": earlier_angle(query, n, events, player, target, mate, t),
        "anchor": e["id"],
        "place": e["place"],
        "opponent": target,
        "ally": mate,
        "planted_by": planted,
        "events": facts,
        "frames": frames,
        "shots": shots,
        "ally_distance_m": angles,
        "nearest": callouts,
        "visibility": exposure,
        "trade_delay_s": round(e["trade"]["delay"], 3) if e["trade"] else None,
        "displacement_m": round(math.dist(positions[0], positions[-1]) / 100, 1)
        if len(positions) > 1
        else None,
    }


def brief(window, player):
    """Summarise a window without exposing raw samples or treating missing sight as cover."""
    e = next(row for row in window["events"] if row[0] == window["anchor"])
    ours = e[3] == player
    target = window["opponent"]
    frames = [(float(t), v) for t, v in window["frames"].items() if v]
    contact = {}
    for observer, subject, spans in window["visibility"]:
        if observer == target:
            contact[subject] = [[a, b] for a, b, status in spans if status == "contact"]
    actions = []
    for ident, t, count, actor, kind, victim, detail in window["events"]:
        if kind == "kill":
            actions.append([t, count, actor, "killed", victim])
        elif kind in (
            "utility_effect",
            "reveal",
            "use",
            "revive",
            "shared_hit",
            "spike_planted",
            "plant_attempt",
            "defuse_attempt",
            "utility_destroyed",
        ):
            actions.append([t, actor, kind, victim, detail])
    result = {
        "anchor": e[0],
        "time": e[1],
        "before": e[2],
        "focus_action": "kill" if ours else "death",
        "opponent": target,
        "site": window["place"],
        "planted_by": window["planted_by"],
        "events": actions,
        "enemy_contact": contact or None,
    }
    if window.get("team_view"):
        summary = summarize(window["team_view"])
        if summary:
            result["team_view"] = summary
    if window.get("attempts"):
        result["attempts"] = window["attempts"]
    if ours and window["trade_delay_s"] is not None:
        result["our_trade_s"] = window["trade_delay_s"]
    if window["ally"] and not frames:
        # The loss record identifies the teammate even if no pose survived.
        result["ally"] = window["ally"]
    if frames:
        result["near"] = list(window["nearest"].values())[-1] if window["nearest"] else {}
        result["aim_error_deg"] = [v[1] for _, v in frames]
        if window["ally"]:
            result["ally"] = window["ally"]
            result["separation_deg"] = [v[2] for _, v in frames]
        result["moved_m"] = window["displacement_m"]
    if window["shots"]:
        result["shots"] = {
            "total": len(window["shots"]),
            "damage_to_opponent": sum(target in s[4] for s in window["shots"]),
        }
    return result


def signals(window, player):
    """Only emit observations that can be recomputed from this window."""
    target = window["opponent"]
    ally = window["ally"]
    e = next(row for row in window["events"] if row[0] == window["anchor"])
    us = e[3] == player
    spans = {who: intervals for observer, who, intervals in window["visibility"] if observer == target}

    def status(who, t):
        return next((s for a, b, s in spans.get(who, []) if a <= t <= b), None)

    out = {}
    if window.get("team_view"):
        view = window["team_view"]
        if sustained_gap(view, summarize(view), e[1]):
            out["sustained_gap"] = True
    if window.get("earlier_angle"):
        out["earlier_eye_position_clear_at_shot"] = window["earlier_angle"]
    first_contact = next((a for a, b, s in spans.get(player, []) if s == "contact"), None)
    if first_contact is not None and any(
        b < first_contact and s == "blocked" for a, b, s in spans[player]
    ):
        out["blocked_then_contact"] = first_contact
    shared = [
        r
        for r in window["events"]
        if r[4] == "shared_hit"
        and r[3] == target
        and r[1] <= e[1]
        and {player, ally} <= {h[0] for h in r[6]}
    ]
    if shared:
        out["shared_shots"] = len(shared)
        out["both_in_view_at_hit"] = [
            all(status(p, r[1]) == "contact" for p in (player, ally)) for r in shared
        ]
    if us and window["trade_delay_s"] is not None:
        out["trade_seconds"] = window["trade_delay_s"]
        loss_at = e[1] - window["trade_delay_s"]
        recent = [
            (float(t), v) for t, v in window["frames"].items() if v and 0 < loss_at - float(t) <= 0.1
        ]
        if recent:
            out["last_horizontal_offset_before_loss"] = max(recent, key=lambda x: x[0])[1][1]
    if us:
        reveals = [
            r
            for r in window["events"]
            if r[3] == player and r[4] == "reveal" and r[5] == target and 0 < e[1] - r[1] <= 3
        ]
        if reveals:
            out["same_target_reveal"] = [reveals[-1][6], round(e[1] - reveals[-1][1], 3)]
        previous = [
            r
            for r in window["events"]
            if r[3] == player and r[4] == "kill" and r[5] != target and 0 < e[1] - r[1] <= 1
        ]
        if previous:
            out["previous_kill_seconds_ago"] = round(e[1] - previous[-1][1], 3)
    uses = [
        r
        for r in window["events"]
        if r[3] == player and r[4] == "use" and r[1] <= e[1] and status(player, r[1]) == "contact"
    ]
    if uses:
        out["ability_during_possible_contact"] = [[r[1], r[6]] for r in uses]
    return out


def shortlist(windows, player):
    """Cross-reference deaths after planting from the same approximate direction."""
    groups = {}
    results = []
    for w in windows:
        item = brief(w, player)
        item["evidence"] = signals(w, player)
        results.append(item)
        planter = w["planted_by"]
        origin = item.get("near", {}).get(w["opponent"])
        if (
            item["focus_action"] == "death"
            and planter
            and planter[-1] == player[-1]
            and origin
            and item["site"]
            and "blocked_then_contact" in item["evidence"]
        ):
            groups.setdefault((item["site"], origin), []).append(item)
    for items in groups.values():
        if len(items) >= 2:
            for item in items:
                item["evidence"]["other_postplant_exposures"] = [x["anchor"] for x in items if x != item]
    return results
