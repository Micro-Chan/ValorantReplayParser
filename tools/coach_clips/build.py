"""Build small, self-contained coaching clips from the CLI viewer export."""

import json, re, math, base64, struct
from pathlib import Path

HERE = Path(__file__).resolve().parent


def crop(a, rate, start, end, indices):
    rows = []
    tick = 0
    for i in range(0, len(a), 4):
        tick += a[i]
        if tick / rate > end + 1:
            break
        if tick / rate >= start - 1:
            indices.append(i // 4)
            rows.extend([a[i] if rows else tick, *a[i + 1 : i + 4]])
    return rows


def clip(d, refs, ids, me):
    points = [refs[x] for x in ids.split()]
    n = points[0][0]
    if not all(x[0] == n for x in points):
        raise ValueError("Choose one round per clip")
    r = next(r for r in d["rounds"] if r["n"] == n)
    ts = sorted(set(x[1] for x in points))
    start = max(r["buy"], math.floor(ts[0]) - 5)
    end = min(
        d["length"],
        next((x["buy"] for x in d["rounds"] if x["n"] == n + 1), d["length"]),
        math.ceil(ts[-1]) + 2,
    )
    if not start <= ts[0] <= ts[-1] <= end or end - start > 30:
        raise ValueError("Invalid or oversized clip window")
    indices = [[] for track in d["tracks"]]
    c = dict(
        start=start,
        end=end,
        key=ts[0],
        rounds=[r],
        tracks=[
            crop(a, d["rate"], start, end, ix) for a, ix in zip(d["tracks"], indices)
        ],
    )
    # Keep the original spot for each retained sample, rebasing only the spot IDs.
    view = d.get("view")
    if view:
        unique = {}
        players = []
        for samples, encoded in zip(indices, view["players"], strict=True):
            raw = base64.b64decode(encoded)
            remapped = bytearray()
            for i in samples:
                spot = struct.unpack_from("<I", raw, i * 4)[0]
                remapped.extend(struct.pack("<I", unique.setdefault(spot, len(unique))))
            players.append(base64.b64encode(remapped).decode())
        rays = view["rays"]
        profiles = base64.b64decode(view["profiles"])
        selected = b"".join(profiles[s * rays : (s + 1) * rays] for s in unique)
        if len(selected) != len(unique) * rays:
            raise ValueError("Missing view profile")
        c["view"] = dict(
            rays=rays,
            unit=view["unit"],
            fov=view["fov"],
            players=players,
            origins=[v for s in unique for v in view["origins"][2 * s : 2 * s + 2]],
            profiles=base64.b64encode(selected).decode(),
        )
    c["revives"] = [x for x in d.get("revives", []) if r["buy"] <= x[0] <= end]
    for k in ("kills", "plants", "uses"):
        c[k] = [x for x in d[k] if (r["buy"] if k != "uses" else start) <= x[0] <= end]
    for k in ("smokes", "walls"):
        c[k] = [x for x in d[k] if x[0] <= end and x[1] >= start]
    c["marks"] = [[t, next(x[2] for x in points if x[1] == t)] for t in ts]
    for t, i in c["revives"]:
        if start <= t <= end and 0 <= i < len(d["players"]):
            who = d["players"][i]
            side = "Ally" if who["team"] == d["players"][me]["team"] else "Enemy"
            c["marks"].append([t, f"{side} {who['agent']} revived"])
    c["marks"].sort(key=lambda row: row[0])
    return c


def caption(x):
    t = x.split()
    if t[0] == "shared_hit":
        return t[1]+" hit both players"
    if t[0] == "kill":
        return t[1] + " eliminated " + t[3]
    if t[0] == "spike_planted":
        return t[1] + " planted"
    if t[0] == "defuse_attempt":
        return "Spike defused" if "full defuse" in x else "Defuse started"
    if t[0] == "use":
        return t[1] + " used " + t[3]
    if t[0] == "utility_effect":
        return t[5] + " affected " + t[3]
    return "Watch this moment"


def references(text):
    return {
        i: (int(re.match(r"R(\d+)", i)[1]), float(t), caption(desc))
        for i, t, desc in re.findall(r"^- (R\w+) \| ([\d.]+)s \| (.+)$", text, re.M)
    }


def renderer():
    src = (HERE.parent.parent / "src/CliReader/Viewer/viewer.html").read_text(
        encoding="utf8"
    )
    src = src.replace(
        "fan(p, q, live, liveWalls);",
        "if(mode.value!=='self'||p.i===follow)fan(p, q, live, liveWalls);",
    ).replace(
        "if (cones === 'short' || (cones === 'wall' && !p.rays))",
        "if ((mode.value!=='self'||p.i===follow) && (cones === 'short' || (cones === 'wall' && !p.rays)))",
    )
    return (
        src[src.index("const fmt =") : src.index("const TEAM =")]
        + src[src.index("const FOV =") : src.index("let D, P")]
        + src[src.index("const toU =") : src.index("function hud()")],
        src[src.index("P = D.players.map") : src.index("  if (!P.some")],
    )


def parse_cards(text):
    for line in text.splitlines():
        if not line.startswith("["):
            continue
        match = re.fullmatch(r"\[(R[\w ]+)\]\s*(?:\{[A-Z]+\}\s*)?(.+)", line)
        if not match:
            raise ValueError("Expected verified replay citations")
        fields = [x.strip() for x in match[2].split("|")]
        if len(fields) == 2 and all(fields):
            fields.extend(["", ""])
        elif len(fields) != 4 or not all(fields):
            raise ValueError("Expected title and example, optionally followed by both advice and practice")
        yield [match[1], *fields]


def game(d, p, m, refs, lessons):
    if not d["map"]["image"] or not d["map"]["xm"]:
        raise ValueError("Minimap required")
    me = next(
        i for i, x in enumerate(d["players"]) if x["agent"] + " " + x["team"] == p
    )
    won = sum(x.get("win") == p[-1] for x in d["rounds"])
    g = dict(
        name=m,
        rate=d["rate"],
        map=d["map"],
        players=d["players"],
        me=me,
        score=f"{won}–{len(d['rounds'])-won}",
        lessons=[],
    )
    for ids, title, story, tip, practice in lessons:
        if bool(tip.strip()) != bool(practice.strip()):
            raise ValueError("A correction needs both advice and practice")
        c = clip(d, refs, ids, me)
        if not c["tracks"][me]:
            raise ValueError("No player track")
        g["lessons"].append(
            dict(title=title, story=story, tip=tip, practice=practice, clip=c)
        )

    return g


def publish(games, F):
    from highlight_selection import select
    games = [select(g) for g in games]
    F.mkdir(parents=True, exist_ok=True)
    data = json.dumps(games, ensure_ascii=False, separators=(",", ":")).replace(
        "<", r"\u003c"
    )
    (F / "lessons.json").write_text(data, encoding="utf8")
    draw, decode = renderer()
    html = (
        (HERE / "player.html")
        .read_text(encoding="utf8")
        .replace("/*DRAW*/", draw)
        .replace("/*DECODE*/", decode)
        .replace("/*GAMES*/", data)
    )
    (F / "index.html").write_text(html, encoding="utf8")


if __name__ == "__main__":
    import argparse

    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("viewer", type=Path)
    cli.add_argument("review", type=Path)
    cli.add_argument("player")
    cli.add_argument("out", type=Path)
    args = cli.parse_args()
    d = json.loads(args.viewer.read_text(encoding="utf-8-sig"))
    review = args.review.read_text(encoding="utf8")
    publish(
        [
            game(
                d,
                args.player,
                d["map"]["name"],
                references(review),
                parse_cards(review),
            )
        ],
        args.out,
    )
