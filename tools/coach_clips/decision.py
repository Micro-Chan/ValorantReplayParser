"""Decision evidence computed from recorded samples, shared by collector and verifier."""

import math


def context(scene, sight, player, target):
    players = scene["players"]
    if player not in players or target not in players:
        return None
    me = players[player]

    def gap(p):
        return round(math.dist(me["position"], players[p]["position"]) / 100, 1)

    mates = {p: gap(p) for p in players if p != player and p[-1] == player[-1]}
    allies = len(mates) + 1
    offset = sight["head"]["offset"]
    return dict(
        t=scene["t"],
        sampled_alive=f"{allies}v{len(players)-allies}",
        xy_cm=[round(x) for x in me["position"][:2]],
        teammates_m=mates,
        target=target,
        target_m=gap(target),
        yaw=round(me["yaw"], 1),
        target_right_deg=round(offset["horizontal"], 1),
        contact=sight["potential_contact"],
    )


def trajectory(call, n, player, target, events, end):
    # Select decision boundaries and a short lead-in, never future samples.
    kills = [
        e["t"] for e in events if e["type"] == "kill" and end - 6 < e["t"] < end - 0.15
    ]
    times = sorted(
        set(
            [end - 2.5, end - 1, end - 0.35, end - 0.16, end - 0.06]
            + [t + 0.04 for t in kills[-3:]]
        )
    )
    out = {}
    for t in times:
        scene = call("scene", round=n, t=t)
        if not {player, target} <= scene["players"].keys():
            continue
        sight = call("sight", round=n, t=t, player=player, target=target)
        out[f"R{n}M{int(t*1000)}"] = context(scene, sight, player, target)
    out.update(trade_windows(call, n, player, events, end))
    return out


def window_fact(query, response):
    contacts = [
        [r["first"], r["last"]] for r in response["items"] if r["status"] == "contact"
    ]
    return dict(
        t=query["from"],
        until=query["to"],
        observer=query["player"],
        target=query["target"],
        possible_contact=contacts,
    )


def trade_windows(call, n, player, events, end):
    # Look for a teammate death followed by the player's trade, including when
    # the player then dies to somebody else and the normal inspection misses it.
    kills = [e for e in events if e["type"] == "kill" and end - 8 <= e["t"] <= end]
    for hit in reversed(kills):
        if hit["killer"] != player:
            continue
        opponent = hit["victim"]
        loss = next(
            (
                e
                for e in reversed(kills)
                if e["killer"] == opponent
                and e["victim"] != player
                and e["victim"][-1] == player[-1]
                and 0 < hit["t"] - e["t"] <= 3
            ),
            None,
        )
        if not loss:
            continue
        pairs = [(player, opponent), (loss["victim"], opponent)]
        reply = next(
            (e for e in kills if e["victim"] == player and 0 < e["t"] - hit["t"] <= 2),
            None,
        )
        if reply:
            pairs.append((reply["killer"], player))
        out = {}
        for i, (who, other) in enumerate(pairs):
            q = {
                "round": n,
                "player": who,
                "target": other,
                "hz": 32,
                "limit": 100,
                "from": max(0, loss["t"] - 1.5),
                "to": reply["t"] if i == 2 else hit["t"],
            }
            result = call("intervals", **q)
            if result.get("next") is None:
                out[window_id(q)] = window_fact(q, result)
        return out
    return {}


def window_id(q):
    # Stable across the two reviewers and different inspection targets.
    import hashlib

    key = f"{q['player']}|{q['target']}|{q['from']}|{q['to']}"
    return f"R{q['round']}W" + hashlib.sha256(key.encode()).hexdigest()[:8].upper()
