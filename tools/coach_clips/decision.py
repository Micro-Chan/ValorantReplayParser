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
    return out
