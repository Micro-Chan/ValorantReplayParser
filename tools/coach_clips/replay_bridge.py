"""Read-only stdio bridge for a single host-selected replay. No provider credentials."""

import argparse
import json
import subprocess
import sys
from pathlib import Path

from packets import candidates, packet, shortlist
from review import collect, context


def text(data):
    return {"type": "text", "text": json.dumps(data, separators=(",", ":"))}


def serve(query):
    methods = {m["name"]: m for m in query("tools")["methods"]}
    for line in sys.stdin:
        req = json.loads(line)
        if "id" not in req:
            continue
        method = req["method"]
        reply = {"jsonrpc": "2.0", "id": req["id"]}
        if method == "initialize":
            reply["result"] = {
                "protocolVersion": req["params"]["protocolVersion"],
                "capabilities": {"tools": {}},
                "serverInfo": {"name": "replay", "version": "1"},
            }
        elif method == "tools/list":
            reply["result"] = {
                "tools": [
                    {"name": m["name"], "description": m["description"], "inputSchema": m["parameters"]}
                    for m in methods.values()
                ]
            }
        elif method == "tools/call":
            try:
                name = req["params"]["name"]
                args = req["params"].get("arguments", {})
                if name not in methods:
                    raise ValueError("Unknown tool")
                data = query(name, **args)
                images = []
                if isinstance(data, dict):
                    for item in (data.get("attachment") or {}, data):
                        if "base64" in item:
                            images.append(
                                {"type": "image", "mimeType": "image/png", "data": item.pop("base64")}
                            )
                reply["result"] = {"content": [text(data), *images]}
            except (KeyError, TypeError, ValueError) as error:
                reply["result"] = {"isError": True, "content": [text(str(error))]}
        elif method == "ping":
            reply["result"] = {}
        else:
            reply["error"] = {"code": -32601, "message": "Method not found"}
        print(json.dumps(reply), flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("dll")
    parser.add_argument("replay")
    parser.add_argument("cache")
    parser.add_argument("--prepare", type=Path)
    parser.add_argument("--player")
    parser.add_argument(
        "--packets", action="store_true", help="Include compact decision windows during preparation"
    )
    opts = parser.parse_args()
    if opts.packets and not opts.prepare:
        parser.error("--packets requires --prepare")
    cmd = ["dotnet", opts.dll, "coach-api", opts.replay, "--cache", opts.cache]
    with subprocess.Popen(
        cmd, stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True, encoding="utf8"
    ) as process:

        def query(method, **args):
            process.stdin.write(json.dumps(dict(method=method, **args)) + "\n")
            process.stdin.flush()
            result = json.loads(process.stdout.readline())
            if "error" in result:
                raise ValueError(result["error"])
            return result["result"]

        if opts.prepare is None:
            serve(query)
            return
        info = query("overview")
        if opts.player not in info["players"] or info["diagnostics"]:
            raise ValueError("Choose a roster label and check replay diagnostics")
        rows = collect(query, opts.player, (r["round"] for r in info["rounds"]))
        opts.prepare.mkdir(parents=True, exist_ok=False)
        data = {"match": info["match"], "player": opts.player, "actions": rows}
        (opts.prepare / "facts.json").write_text(json.dumps(data), encoding="utf8")
        notes = {}
        if opts.packets:
            windows = [packet(rows, opts.player, e, query) for e in candidates(rows, opts.player)]
            payload = {"player": opts.player, "match": info["match"], "windows": windows}
            compact = shortlist(windows, opts.player)
            for item in compact:
                # Keep hypothetical projections for the clip, outside the initial decision review.
                item["evidence"].pop("earlier_eye_position_clear_at_shot", None)
                item["evidence"].pop("sustained_gap", None)
                item["events"] = [ev for ev in item["events"] if ev[0] <= item["time"] + 1.5]
            notes = {item["anchor"]: {key: item[key] for key in ("team_view", "attempts") if key in item}
                     for item in compact if "team_view" in item or "attempts" in item}
            base = Path(__file__).parent
            rules = [(base / f).read_text(encoding="utf8") for f in ("selection.txt", "evaluate.txt")]
            review = f"Coach {opts.player}.\n" + json.dumps(compact, separators=(",", ":"))
            review += ("\nFor this audit, include every anchor exactly once, even routine or uncertain plays. "
                       "Use skip or ask for these. Return " + str(len(compact)) + " rows in total.")
            (opts.prepare / "judge.txt").write_text("\n".join([*rules, review]), encoding="utf8")
            (opts.prepare / "windows.json").write_text(
                json.dumps(payload, separators=(",", ":")), encoding="utf8"
            )
        for name, selective in (("all", False), ("selected", True)):
            (opts.prepare / (name + ".txt")).write_text(
                context(rows, opts.player, selective)
                + ("\n" + rules[0] + "\n" + json.dumps(notes, separators=(",", ":")) if notes else ""),
                encoding="utf8",
            )


if __name__ == "__main__":
    main()
