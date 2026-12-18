"""Compact replay context. Keep all rows locally for audit and clip generation."""

from itertools import groupby


def collect(query, player, rounds):
    rows = []
    for number in rounds:
        cursor = 0
        while True:
            page = query("actions", player=player, round=number, cursor=cursor, limit=100)
            for row in page["items"]:
                if row["id"] != f"R{number}E{cursor}" or row["round"] != number:
                    raise ValueError("Missing or reordered action")
                rows.append(row)
                cursor += 1
            if page["next"] is None:
                break
            if not page["items"] or page["next"] != cursor:
                raise ValueError("Invalid action cursor")
    return rows


def context(rows, player, selective=False):
    lines = [
        "You are coaching " + player + ". Counts before action, your side first. "
        "Each row gives E number, absolute seconds, count, actor, action, victim/detail. "
        "Trade links the latest ally killed by that opponent within 3s. Shared hits list victims and lethal flags."
    ]
    for number, group in groupby(rows, key=lambda e: e["round"]):
        events = list(group)
        if selective and not any(
            (e["type"] == "kill" and e["target"] == player)
            or (e["type"] == "shared_hit" and any(h["victim"] == player for h in e["hits"]))
            or (e["actor"] == player and e["trade"] and e["trade"]["delay"] <= 1)
            or (e["type"] == "revive" and e["actor"] and e["actor"][-1] == player[-1])
            for e in events
        ):
            continue
        lines.append(f"R{number}")
        for e in events:
            kind = e["type"]
            if kind not in (
                "kill",
                "revive",
                "shared_hit",
                "spike_planted",
                "defuse_attempt",
                "round_decided",
            ) and (e["actor"] != player or kind not in ("use", "utility_effect")):
                continue
            tail = e["target"] or e["detail"] or ""
            if e["hits"]:
                tail = str([(h["victim"], h["killed"]) for h in e["hits"]])
            if e["trade"]:
                tail += " trade " + e["trade"]["loss_id"]
            lines.append(
                f"{e['id'].split('E')[1]} {e['t']:.3f} {e['before']} {e['actor'] or ''} {kind} {tail}"
            )
    return "\n".join(lines)


def lesson(rows, player, card):
    """Only build stories for supported two-player shared hits and direct trades."""
    import re

    verdict = card.get("verdict")
    if verdict is not None:
        if verdict not in ("excellent", "decision", "execution"):
            raise ValueError("Omit routine or uncertain plays")
        if verdict == "excellent":
            card = dict(card, tip="", practice="")
        elif not all(card.get(key, "").strip() for key in ("deficiency", "tip", "practice")):
            raise ValueError("Correction needs an observed deficiency, tip and drill")
    index = {x["id"]: x for x in rows}
    if len(index) != len(rows):
        raise ValueError("Duplicate evidence")
    anchor = index[card["anchor"]]
    n, t = anchor["round"], anchor["t"]
    window = [x for x in rows if x["round"] == n and t - 7 <= x["t"] <= t + 2]
    if not anchor["before"] or any(
        re.search(r"R\d+[EU]\d+", card[key]) for key in ("title", "tip", "practice")
    ):
        raise ValueError("Missing count or exposed reference")
    refs = {}

    def label(who):
        if who == player:
            return "you"
        return ("your " if who[-1] == player[-1] else "enemy ") + who[:-2]

    def mark(e, text):
        refs[e["id"]] = (n, e["t"], text[0].upper() + text[1:])

    for e in window:
        if e["type"] == "kill":
            mark(e, f"{label(e['actor'])} eliminated {label(e['target'])}")
        elif e["type"] == "spike_planted":
            mark(e, f"{label(e['actor'])} planted")
        elif e["type"] == "reveal" and e["actor"] == player and e["target"]:
            mark(e, f"You revealed {label(e['target'])}")
        elif e["type"] == "utility_effect" and e["target"] == player and e["detail"]:
            mark(e, e["detail"].replace(" turned away", " - you turned away"))

    if anchor["type"] == "shared_hit":
        victims = {h["victim"] for h in anchor["hits"]}
        if player not in victims or len(victims) != 2:
            raise ValueError("Expected two victims including focus")
        ally = (victims - {player}).pop()
        shooter = anchor["actor"]
        if ally[-1] != player[-1] or shooter[-1] == player[-1]:
            raise ValueError("Expected enemy fire on teammates")
        shared = [
            e
            for e in window
            if e["type"] == "shared_hit"
            and e["actor"] == shooter
            and abs(e["t"] - t) <= 0.5
            and {h["victim"] for h in e["hits"]} == victims
        ]
        if any(h["killed"] is not False for e in shared for h in e["hits"]):
            raise ValueError("Cannot certify nonlethal hit")
        for e in shared:
            mark(e, shooter[:-2] + " hit both players")
        story = ""
        if any(e["type"] == "revive" and e["actor"] == ally and e["t"] < t for e in window):
            story += ally[:-2] + " had already come back to life. "
            loss = next(
                (
                    e
                    for e in reversed(window)
                    if e["type"] == "kill" and e["target"] == ally and e["t"] < t
                ),
                None,
            )
            if loss and loss["actor"] == shooter:
                story = f"{shooter[:-2]} killed {ally[:-2]}, who came back to life. "
        shots = "one shot hit" if len(shared) == 1 else f"{len(shared)} shots each hit"
        story += (
            f"At {anchor['before']}, {shots} both you and {ally[:-2]}. You both survived that damage."
        )
        deaths = [
            e["target"]
            for e in window
            if e["t"] > shared[-1]["t"]
            and e["type"] == "kill"
            and e["actor"] == shooter
            and e["target"] in victims
        ]
        if deaths:
            if deaths == [player, ally]:
                story += f" Enemy {shooter[:-2]} then killed you first and {ally[:-2]} next."
            else:
                story += (
                    f" Enemy {shooter[:-2]} then killed "
                    + ", then ".join(label(x) for x in deaths)
                    + "."
                )
    elif anchor["type"] == "kill" and anchor["actor"] == player and anchor["trade"]:
        trade = anchor["trade"]
        loss = index[trade["loss_id"]]
        if (
            loss not in window
            or loss["type"] != "kill"
            or loss["actor"] != anchor["target"]
            or loss["target"] != trade["teammate"]
            or loss["target"][-1] != player[-1]
            or loss["actor"][-1] == player[-1]
            or not 0 < t - loss["t"] <= 3
            or any(
                e["type"] == "revive" and e["actor"] == loss["actor"] and loss["t"] < e["t"] <= t
                for e in window
            )
        ):
            raise ValueError("Unverified trade")
        story = (
            f"At {loss['before']}, enemy {loss['actor'][:-2]} killed {label(loss['target'])}. "
            f"You took out the same opponent {t - loss['t']:.2f} seconds later, making it {anchor['after']}."
        )
        if any(e["type"] == "revive" and e["actor"] == loss["target"] and e["t"] > t for e in window):
            story += " Your teammate then came back to life."
    else:
        raise ValueError("Unsupported lesson anchor")
    return refs, [" ".join(refs), card["title"], story, card["tip"], card["practice"]]
