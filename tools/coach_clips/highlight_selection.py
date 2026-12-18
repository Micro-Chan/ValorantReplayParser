"""Choose a short, varied set of replay-supported strengths."""


def strength(card):
    return not card.get("tip") and not card.get("discussion")


def score(packet, player, start, end, independent):
    """Use replay events in the decision window, never the final score or K/D."""
    events = [e for e in packet["events"] if start <= e[0] <= end]
    effects = {e[4] for e in events if e[2] == player and e[3] in ("reveal", "utility_effect")
               and e[4] and e[4][-1] != player[-1]}
    shared = any(start <= t <= end and player[:-2] in allies and len(allies) > 1
                 for t, _, _, allies, *_ in packet["support"])
    objective = any(start <= t <= end for t, *_ in packet["spike"]) or any(
        a <= end and b >= start for a, b, *_ in packet["objectives"])
    return 3 * independent + min(2, len(effects)) + 2 * shared + objective


def select(report):
    """Preserve every correction and discussion. Prefer different skills and rounds."""
    report = report.copy()
    positives = [x for x in report["lessons"] if strength(x)] + report.get("highlights", [])
    report["lessons"] = [x for x in report["lessons"] if not strength(x)]
    occupied = {x["clip"]["rounds"][0]["n"] for x in report["lessons"]}
    chosen, topics = [], set()
    for card in sorted(positives, key=lambda x: -x.get("strengthScore", 0)):
        n = card["clip"]["rounds"][0]["n"]
        topic = card.get("topic")
        if n in occupied or (topic and topic in topics):
            continue
        if len(chosen) == 2 and card.get("strengthScore", 0) < 3:
            break
        chosen.append(card)
        topics.add(topic)
        occupied.add(n)
        if len(chosen) == 3:
            break
    report["highlights"] = chosen
    if "roundReview" in report:
        meta = report["roundReview"] = report["roundReview"].copy()
        meta["highlights"] = len(chosen)
        meta["added"] = sum(bool(c.get("topic")) for c in report["lessons"] + chosen)
    return report
