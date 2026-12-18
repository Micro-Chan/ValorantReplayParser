"""Local tactical evidence. Measurements nominate decisions, never prove player intent."""

from math import dist

from round_review import distance
from team_view import summarize, sustained_gap


def area(name):
    words = (name or "").split()
    return words[0] if words and words[0] in ("A", "B", "C") else None


def analyze(player, packet, record, windows):
    meta, _, scenes = record
    events = packet["events"]
    n = packet["round"]
    samples = [(t, actors, weapon, action) for t, actors, weapon, action in scenes if player in actors]
    kills = [e for e in events if e[3] == "kill" and e[2] and e[4]]
    support = {s[0]: s for s in packet["support"]}
    side = player[-1]
    results = []

    def at(t):
        return next((s for s in reversed(samples) if 0 <= t - s[0] <= 1.01), None)

    def offer(skill, start, end, title, fact, *, plus=False, disputed=True, cues=()):
        a, b = max(meta["live"], start), min(meta["end"], end)
        if not 0 < b - a <= 20 or not any(a-1 <= s[0] <= b for s in samples):
            return
        results.append(dict(round=n, topic=skill, start=a, end=b, title=title, story=fact,
                            positive=plus, review=disputed and not plus, cues=list(cues)))

    for t, count, actor, _, target, place, _ in kills:
        if t not in support or not count:
            continue
        _, location, gap, allies, gun, action = support[t]
        if not location:
            continue
        ours, theirs = map(int, count.split("v"))
        friend_died = target[-1] == side and target != player
        if friend_died and gap <= 10 and gun == "Melee" and actor[-1] != side:
            offer("readiness", t-5, t+1, "Get your gun out before your teammate fights",
                  f"Near {location}, you had your knife out about {gap} metres from "
                  f"{target[:-2]} just before enemy {actor[:-2]} killed them.",
                  cues=[(t-.15, "Knife equipped")])
        if friend_died and actor[-1] != side:
            trade = next((k for k in kills if t < k[0] <= t+3 and k[4] == actor), None)
            if trade and trade[2] == player and trade[0]-t <= 1.2 and player[:-2] in allies:
                offer("trade", t-2, trade[0], "Ready to trade",
                      f"You already had a possible shot at {actor[:-2]} as {target[:-2]} fought. "
                      f"You got the trade {trade[0]-t:.2f} seconds later. Keep that timing.", plus=True)
            if not trade and gap <= 9 and target[:-2] in allies and player[:-2] not in allies:
                follow = next((x for x in kills if t < x[0] <= t+4 and x[2] == actor and x[4] == player), None)
                if follow:
                    offer("support", t-6, follow[0], "Can you fight the same opponent?",
                          f"You were about {gap} metres from {target[:-2]} near {location}. "
                          f"Just before they died, the map shows a possible shot at {actor[:-2]} "
                          f"for them but not for you. That enemy got you {follow[0]-t:.1f} seconds later.")
        if actor == player and target[-1] != side and len(allies) >= 2 and player[:-2] in allies:
            mate = next(a for a in allies if a != player[:-2])
            offer("support", t-4, t+.5, "Give a teammate a second gun",
                  f"You and {mate} both had a possible shot at {target[:-2]} just before you got the kill. "
                  "Look for another angle on the same opponent when a teammate takes a fight.", plus=True)
        if target != player or actor[-1] == side:
            continue
        if gun == "Melee" and action == "equipping" and player[:-2] in allies:
            effects = [e for e in events if e[3] == "utility_effect" and e[4] == player
                       and e[6] and 0 < t-e[0] <= 4]
            context = f"{effects[-1][6]} you. " if effects else ""
            offer("disengage", t-5, t, "When is it safe to switch to your knife?",
                  f"{context}You were drawing your knife near {location} just before {actor[:-2]} killed you. "
                  "The map shows a possible shot at that moment.",
                  cues=[(t-.15, "Drawing knife")])
        if gun and gun != "Melee" and action == "equipping":
            earlier = [s for s in samples if 0 < t-s[0] < 2 and s[2] == "Melee"]
            if earlier:
                offer("readiness", earlier[-1][0]-4, t, "Finish the weapon switch before crossing",
                      f"You had your knife out near {earlier[-1][1][player][0]}. "
                      f"Just before {actor[:-2]} killed you at {location}, you were drawing your {gun}.",
                      disputed=False, cues=[(earlier[-1][0], "Knife out"), (t-.15, f"Drawing {gun}")])
        # Distinguish an actual return to a fight from a flickering sight ray.
        recent = [k for k in kills if 0 < t-k[0] <= 6 and k[2] == player]
        if recent and ours > theirs and not any(a <= t for a, *_ in packet["objectives"]):
            pick = recent[-1]
            if pick[4] != actor and not allies:
                offer("advantage", pick[0]-1, t, "After a pick, who can help you?",
                      f"You got {pick[4][:-2]}. {actor[:-2]} killed you {t-pick[0]:.1f} seconds later. "
                      f"Your team was ahead {count} going into that second fight.")
        if ours - theirs >= 2 and theirs > 0 and not any(a <= t for a, *_ in packet["objectives"]):
            start = at(t-8)
            if start and start[1][player][0] and start[1][player][0] != location:
                origin = start[1][player][0]
                if at(t) and dist(start[1][player][1:4], at(t)[1][player][1:4]) >= 800:
                    nearby = [name[:-2] for name, pose in at(t)[1].items()
                              if name != player and name[-1] == side and distance(pose, at(t)[1][player]) <= 8]
                    help_text = f" {nearby[0]} was already nearby." if nearby else ""
                    offer("advantage", start[0], t, "Which route still needs you?",
                          f"You moved from {origin} to {location}. Your team was ahead {count} "
                          f"just before {actor[:-2]} killed you.{help_text}")
        for w in windows:
            if w["opponent"] != actor or not w.get("team_view") or not any(
                e[0] == w["anchor"] and abs(e[1]-t) < .01 for e in w["events"]
            ):
                continue
            v = w["team_view"]
            group = summarize(v)
            if not sustained_gap(v, group, t):
                continue
            a, b = group["parallel"]
            names = [p[:-2] for p in group["group"] if p != player]
            exits = [e for e in v["exits"] if a-10 <= e[0] <= a]
            lane = group["enemy_area"] or location
            facing = group["aligned_areas"]
            direction = "toward " + facing[0] if len(facing) == 1 else "in nearly the same direction"
            title = f"Who’s covering {lane}?"
            team = ", ".join(["You", *names[:-1]]) + " and " + names[-1]
            story = (f"{team} faced {direction} for {b-a:.1f} seconds. "
                     f"Enemy {actor[:-2]} was off to the side or behind the group near {lane}.")
            cues = [(a, "Watch the friendly view cones")]
            if exits:
                when, _, where = exits[-1]
                story += f" They’d already come through a smoke near {where or lane}."
                cues.append((when, f"Enemy {actor[:-2]} leaves the smoke"))
            offer("coverage", min(x[0] for x in cues), t+1, title, story, cues=cues)

    # Objective responsibility and route changes, also when the player never takes a duel.
    for t, who, event, where in packet["spike"]:
        if not who or not where or who[-1] != side or event != "spike_drop" or t < meta["live"]:
            continue
        if not any(k[4] == who and abs(k[0]-t) < .2 for k in kills):
            continue
        if any(t <= s <= t+6 and kind == "spike_pickup" for s, _, kind, _ in packet["spike"]):
            continue
        before, after = at(t), at(t+6)
        if not before or not after or not before[1][player][0] or not after[1][player][0]:
            continue
        first, last = before[1][player], after[1][player]
        if area(first[0]) == area(where) and first[0] == last[0]:
            continue
        origin = support[t][1] if t in support and support[t][1] else first[0]
        offer("recovery", t-3, t+6, "Who’s going back for the spike?",
              f"{who[:-2]} dropped the spike near {where} while you were near {origin}. "
              f"Six seconds later you were near {last[0]}. No pickup was recorded in between.")

    for t, count, actor, _, target, place, _ in kills:
        site = area(place)
        if not site or not count or player in (actor, target) or t not in support:
            continue
        if area(support[t][1]) == site or support[t][2] < 20 or not at(t) or not at(t+5):
            continue
        nearby = [e for e in kills if t <= e[0] <= t+7 and area(e[5]) == site and e[0] in support]
        if len(nearby) < 3 or not all(support[k[0]][2] >= 20 and player[:-2] not in support[k[0]][3]
                                      for k in nearby):
            continue
        join = next((s for s in samples if t < s[0] <= t+12 and area(s[1][player][0]) == site), None)
        if join and join[0] <= nearby[-1][0]:
            continue
        lag = f" You reached the {site} side about {round(join[0]-t)} seconds later." if join else ""
        offer("rotation", t-3, nearby[-1][0]+1, "Time your route with the fight",
              f"You were near {support[t][1]} during a fight near {place}. "
              f"Across {len(nearby)} eliminations there, the teammate involved was at least 20 metres away each time."
              + lag)
        break

    effects = [e for e in events if e[2] == player and e[3] in ("reveal", "utility_effect")
               and e[4] and e[4][-1] != side]
    for e in effects:
        t, _, _, _, enemy, _, detail = e
        linked = next((k for k in kills if k[2][-1] == side and k[2] != player and k[4] == enemy
                       and 0 < k[0]-t <= 3), None)
        if linked:
            label = detail if e[3] == "utility_effect" else "Reveal"
            effect = (f"Your {label} {enemy[:-2]}" if e[3] == "utility_effect" and label
                      else f"You revealed {enemy[:-2]}")
            offer("utility", t-3, linked[0], "Pair your utility with a teammate",
                  f"{effect}. {linked[2][:-2]} killed that opponent {linked[0]-t:.1f} seconds later. "
                  "Time your utility for when a teammate can follow up.", plus=True)
    for a, b, who, outcome, site in packet["objectives"]:
        if not who or who[-1] != side:
            continue
        revealed = {e[4] for e in effects if a-6 <= e[0] <= b and e[3] == "reveal"}
        if outcome == "full plant" and len(revealed) >= 2:
            offer("information", a-7, b, "Give your team information before the plant finishes",
                  f"Your utility revealed {len(revealed)} opponents just before or during the plant. "
                  "Use that information to divide up the entrances while the spike goes down.", plus=True)
        if outcome == "cancelled" and who == player:
            losses = [k for k in kills if a < k[0] < b-.7 and k[4][-1] == side]
            if losses:
                k = losses[-1]
                offer("plant", a-1, b, "Who takes over while you plant?",
                      f"You started planting before {k[4][:-2]} died. You cancelled {b-k[0]:.1f} seconds "
                      "after their death.")
    # A sustained solo approach after a plant merits a timing check, not an automatic mistake.
    for a, b, who, outcome, site in packet["objectives"]:
        if not who or who[-1] == side or outcome != "full plant":
            continue
        for death in kills:
            t = death[0]
            if death[4] != player or not 2 <= t-b <= 10 or not at(t-.25):
                continue
            approach = [s for s in samples if b <= s[0] < t]
            def alone(people):
                mates = [distance(people[player], pose) for name, pose in people.items()
                         if name != player and name[-1] == side]
                return mates and min(mates) >= 18
            if len(approach) >= 2 and all(alone(s[1]) for s in approach):
                offer("retake", b-1, t, "When will the other route be ready?",
                      f"You died {t-b:.1f} seconds after the plant. On the approach, your "
                      "nearest sampled teammate was at least 18 metres away.")
    return results
