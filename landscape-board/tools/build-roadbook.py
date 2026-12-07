"""Build route and landmark readouts from the existing registered scenario."""
import json
import sys
from pathlib import Path

board = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))
cells = {c["id"]: c for c in board["Cells"]}
roads = {}
for name, chain in board["RoadChains"].items():
    for node in chain:
        roads.setdefault(node, []).append(name)

def packed(c):
    return c["X"] * board["Rows"] + c["Y"]

def csharp(s):
    return json.dumps(s, ensure_ascii=False)

lines = [
    "// Generated from tools/Data/Chickamauga.json by build-roadbook.py.",
    "using System.Collections.Generic;",
    "",
    "public sealed partial class LandscapeMod",
    "{",
    "    static readonly Dictionary<int,string> RoadNames = new Dictionary<int,string> {",
]
for node in sorted(roads, key=lambda i: packed(cells[i])):
    lines.append(f"        [{packed(cells[node])}] = {csharp(' / '.join(roads[node]))},")
lines.extend(("    };", "    static readonly Dictionary<int,string> GroundLandmarks = new Dictionary<int,string> {"))
for c in sorted(cells.values(), key=packed):
    if c.get("Label"):
        lines.append(f"        [{packed(c)}] = {csharp(c['Label'])},")
lines.extend(("    };", "}", ""))
Path(sys.argv[2]).write_text("\n".join(lines), encoding="utf-8")
