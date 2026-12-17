"""Read-only stdio bridge for a single host-selected replay. No provider credentials."""
import argparse
import json
import subprocess
import sys
from pathlib import Path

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
            reply["result"] = dict(protocolVersion=req["params"]["protocolVersion"],
                                   capabilities=dict(tools={}), serverInfo=dict(name="replay", version="1"))
        elif method == "tools/list":
            reply["result"] = {"tools": [
                dict(name=m["name"], description=m["description"], inputSchema=m["parameters"])
                for m in methods.values()
            ]}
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
                            images.append(dict(type="image", mimeType="image/png", data=item.pop("base64")))
                reply["result"] = {"content": [text(data), *images]}
            except (KeyError, TypeError, ValueError) as error:
                reply["result"] = {"isError": True, "content": [text(str(error))]}
        elif method == "ping":
            reply["result"] = {}
        else:
            reply["error"] = dict(code=-32601, message="Method not found")
        print(json.dumps(reply), flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("dll")
    parser.add_argument("replay")
    parser.add_argument("cache")
    parser.add_argument("--prepare", type=Path)
    parser.add_argument("--player")
    opts = parser.parse_args()
    cmd = ["dotnet", opts.dll, "coach-api", opts.replay, "--cache", opts.cache]
    with subprocess.Popen(cmd, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                          text=True, encoding="utf8") as process:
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
        data = dict(match=info["match"], player=opts.player, actions=rows)
        (opts.prepare / "facts.json").write_text(json.dumps(data), encoding="utf8")
        for name, selective in (("all", False), ("selected", True)):
            (opts.prepare / (name + ".txt")).write_text(context(rows, opts.player, selective), encoding="utf8")


if __name__ == "__main__":
    main()
