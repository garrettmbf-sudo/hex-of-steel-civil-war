#!/usr/bin/env python3
"""Offline audit for Vicksburg arrival routing and shipping packages."""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import zlib
from collections import deque
from pathlib import Path, PurePosixPath
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[2]
UNION = {3949, 3881, 3371}
CONFEDERATE = {1956, 357, 3553}
CITY_ID = 1702
BOARD_SIZE = 63 * 73
MOD_DLL = "ANA-Vicksburg/Libraries/Ana.VicksSiege.dll"
FULL_DLL = "Optional-Harmony/Libraries/Ana.VicksSiege.dll"
COUNTRIES = {"us": "ANA Union", "cs": "ANA Confederacy"}
# Native enum values used by the pinned authoring SDK.
TURN_COUNT = 1
SPAWN_UNIT = 4
PATCH_DOCUMENTS = (
    ("ARRIVALS.md", "Arrival-Checks.txt"),  # 0.5
    ("RELIEF.md", "Relief-Checks.txt"),       # 0.6
)


def require(condition: bool, message: str) -> None:
    if not condition:
        raise ValueError(message)


def graph_from(path: Path) -> tuple[int, set[int], dict[int, set[int]], int]:
    lines = path.read_text(encoding="utf-8").splitlines()
    require(bool(lines), "empty corridor graph")
    header = [int(value) for value in lines[0].split(",")]
    require(len(header) == 5, "corridor header must name the city and four depots")
    city, *depots = header
    require(len(set(header)) == 5, "duplicate city or depot")
    graph: dict[int, set[int]] = {}
    seen_edges: set[tuple[int, int]] = set()
    for line_number, line in enumerate(lines[1:], start=2):
        if not line:
            continue
        values = [int(value) for value in line.split(",")]
        require(len(values) == 2, f"invalid edge on line {line_number}")
        a, b = values
        require(0 <= a < BOARD_SIZE and 0 <= b < BOARD_SIZE and a != b,
                f"invalid edge on line {line_number}")
        edge = (min(a, b), max(a, b))
        require(edge not in seen_edges, f"duplicate edge on line {line_number}")
        seen_edges.add(edge)
        graph.setdefault(a, set()).add(b)
        graph.setdefault(b, set()).add(a)
    require(len(graph) == 385, f"expected 385 authored route nodes, found {len(graph)}")
    require(len(seen_edges) == 397, f"expected 397 authored route edges, found {len(seen_edges)}")
    return city, set(depots), graph, len(seen_edges)


def reachable(graph: dict[int, set[int]], start: int, closed: set[int] | None = None) -> set[int]:
    closed = closed or set()
    seen = {start}
    queue = deque([start])
    while queue:
        current = queue.popleft()
        for nxt in graph.get(current, ()):
            if nxt not in closed and nxt not in seen:
                seen.add(nxt)
                queue.append(nxt)
    return seen


def audit_schedule(path: Path, graph: dict[int, set[int]], city: int) -> dict[str, int]:
    rows = [line.split("|") for line in path.read_text(encoding="utf-8").splitlines() if line]
    require(len(rows) == 27, f"expected 27 arrival records, found {len(rows)}")
    require(all(len(row) == 5 for row in rows), "malformed arrival record")
    city_reachable = reachable(graph, city)
    names: set[str] = set()
    sides = {"us": UNION, "cs": CONFEDERATE}
    for row in rows:
        name, side, origin, due, candidates_raw = row
        require(name.startswith("ANA ") and name not in names, f"duplicate or invalid name: {name}")
        names.add(name)
        require(side in sides, f"invalid side for {name}")
        require(0 <= int(origin) < BOARD_SIZE, f"invalid original event coordinate for {name}")
        require(2 <= int(due) <= 70, f"invalid arrival round for {name}")
        candidates = [int(value) for value in candidates_raw.split(",")]
        require(candidates and len(candidates) == len(set(candidates)), f"duplicate candidates for {name}")
        require(all(candidate in sides[side] for candidate in candidates),
                f"{name} has an entry belonging to the other army")
        require(all(candidate in graph for candidate in candidates),
                f"{name} references an entry outside the authored corridor graph")
        require(all(candidate in city_reachable for candidate in candidates),
                f"{name} has a landing or muster point without a road path to Vicksburg")
        require(all(graph[candidate] for candidate in candidates),
                f"{name} has a disconnected entry point")
    counts = {side: sum(row[1] == side for row in rows) for side in sides}
    require(counts == {"us": 18, "cs": 9}, f"unexpected side split: {counts}")
    return counts


def audit_verification(path: Path) -> int:
    data = json.loads(path.read_text(encoding="utf-8"))
    campaigns = {name: row for name, row in data.items() if "Campaign" in name}
    require(len(campaigns) == 2, "verification must contain both Campaign sides")
    for name, row in campaigns.items():
        require(row["cells"] == 4599 and row["arrivals"] == 27,
                f"wrong map or arrival count in {name}")
        require(row["roads"] == 397 and row["railEdges"] == 61,
                f"route counts changed in {name}")
        require(re.fullmatch(r"[a-f0-9]{64}", row["sha256"]) is not None, f"invalid save digest in {name}")
    return len(campaigns)


def native_field(record: dict, name: str):
    return record.get(f"<{name}>k__BackingField", record.get(name))


def read_native_save(blob: bytes) -> dict:
    # Parse the NRBF data; never instantiate .NET objects from the save.
    import nrbf

    original = nrbf._unwrap_collection

    def unwrap(record):
        # Tile-keyed dictionaries cannot become Python dicts (keys are records).
        if record.get("__class__", "").startswith("System.Collections.Generic.Dictionary`2"):
            pairs = record.get("KeyValuePairs", [])
            if any(isinstance(pair.get("key"), dict) for pair in pairs if isinstance(pair, dict)):
                return pairs
        return original(record)

    nrbf._unwrap_collection = unwrap
    try:
        return nrbf.loads(zlib.decompress(blob, -15))
    finally:
        nrbf._unwrap_collection = original


def audit_native_campaigns(
    full_path: Path, schedule: Path, verification: Path, patch: dict | None,
) -> int:
    expected = {
        name: (COUNTRIES[side], int(due), int(origin))
        for name, side, origin, due, _ in
        (line.split("|") for line in schedule.read_text(encoding="utf-8").splitlines() if line)
    }
    hashes = json.loads(verification.read_text(encoding="utf-8"))
    total = 0
    f = native_field
    with ZipFile(full_path) as package:
        require(package.testzip() is None, "full mod archive CRC check failed")
        if patch is not None:
            require(hashlib.sha256(package.read(FULL_DLL)).hexdigest() == patch["dllSha256"],
                    "full mod and update packages contain different siege DLLs")
        for side in ("Union", "Confederacy"):
            title = "ANA - Vicksburg 1863 - Campaign - " + (
                "Union" if side == "Union" else "Confederate"
            )
            entry = f"ANA-Vicksburg/Maps/{title}.sav"
            require(package.namelist().count(entry) == 1, f"{title}: missing or duplicate campaign")
            blob = package.read(entry)
            require(hashlib.sha256(blob).hexdigest() == hashes[title]["sha256"],
                    f"{title}: save digest does not match Verification.json")
            raw = read_native_save(blob)
            board = raw["map"]
            require(f(board, "ScenarioName") == title, f"{title}: native title mismatch")
            require((f(board, "SizeX"), f(board, "SizeY")) == (63, 73),
                    f"{title}: native map dimensions changed")
            humans = [f(player, "Country") for player in raw["listOfPlayers"]
                      if not f(player, "IsComputer")]
            require(humans == ["ANA " + side], f"{title}: wrong selectable side")
            seen = set()
            for event in f(board, "Events"):
                actions = f(event, "EventActions")
                require(len(actions) == 1, f"{title}: expected one action per arrival")
                action = actions[0]
                name = f(action, "UnitName")
                require(name in expected and name not in seen,
                        f"{title}: foreign or duplicate native arrival: {name}")
                prefix = f(event, "Name")
                require(isinstance(prefix, str) and prefix.startswith("Arrival: "),
                        f"{title}: runtime event prefix missing for {name}")
                due = f(event, "CheckTurnCount")
                gate = f(event, "DontCheckBeforeTurnCount")
                require(f(event, "CheckType") == TURN_COUNT and 0 <= gate <= due,
                        f"{title}: wrong turn trigger or retry gate for {name}")
                require(f(action, "Type") == SPAWN_UNIT and f(action, "Processed") is False,
                        f"{title}: {name} is not an unprocessed spawn action")
                x, y = f(action, "PosX"), f(action, "PosY")
                require(0 <= x < 63 and 0 <= y < 73, f"{title}: out-of-bounds arrival: {name}")
                actual = (f(action, "UnitCountry"), due, x * 73 + y)
                require(actual == expected[name],
                        f"{title}: native arrival differs for {name}: "
                        f"country, round, hex {actual!r}; expected {expected[name]!r}")
                require((f(event, "ExecutionsLeft"), f(event, "MaxExecutions"), f(event, "Chance"))
                        == (1, 1, 100), f"{title}: {name} is not a guaranteed one-shot arrival")
                require(f(f(action, "Unit"), "Name") == name,
                        f"{title}: arrival action and unit name disagree for {name}")
                seen.add(name)
            require(seen == expected.keys(), f"{title}: missing arrivals: {sorted(expected.keys() - seen)}")
            total += len(seen)
    return total


def audit_patch(root: Path, patch_path: Path) -> dict[str, object]:
    with ZipFile(patch_path) as archive:
        require(archive.testzip() is None, "update archive CRC check failed")
        names = [info.filename for info in archive.infolist() if not info.is_dir()]
        require(len(names) == len(set(names)), "duplicate paths in update archive")
        files = set(names)
        docs = next((pair for pair in PATCH_DOCUMENTS if files == {MOD_DLL, *pair}), None)
        require(docs is not None, f"unexpected update files: {sorted(files)}")
        note, checks = docs
        dll = archive.read(MOD_DLL)
        require(dll[:2] == b"MZ", "update DLL has no PE header")
        require(archive.read(note) == (root / "vicksburg" / note).read_bytes(),
                "update note differs from the branch source")
        require(archive.read(checks) == (root / "vicksburg" / checks).read_bytes(),
                "check report differs from the branch source")
    return {
        "bytes": patch_path.stat().st_size,
        "sha256": hashlib.sha256(patch_path.read_bytes()).hexdigest(),
        "dllBytes": len(dll),
        "dllSha256": hashlib.sha256(dll).hexdigest(),
        "crc": "pass",
    }


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=ROOT, help="repository root")
    parser.add_argument("--patch-zip", type=Path,
                        help="optional 0.5 update archive to validate")
    parser.add_argument("--full-zip", type=Path,
                        help="validate actual native events in both packaged campaign saves")
    args = parser.parse_args()
    root = args.root.resolve()
    city, depots, graph, edge_count = graph_from(root / "vicksburg/siege/Siege/corridors.txt")
    require(city == CITY_ID, f"expected Vicksburg node {CITY_ID}, found {city}")
    connected = reachable(graph, city)
    require(depots <= connected, "one or more named rear depots cannot reach Vicksburg")
    exits = graph[city]
    require(len(exits) == 3, f"expected three registered city exits, found {len(exits)}")
    require(not depots & reachable(graph, city, exits),
            "closing all registered city exits did not isolate the rear depots")
    side_counts = audit_schedule(root / "vicksburg/siege/Siege/arrivals.txt", graph, city)
    verified_campaigns = audit_verification(root / "vicksburg/Verification.json")
    package = None
    if args.patch_zip:
        package = audit_patch(root, args.patch_zip.resolve())
    result = {
        "status": "PASS",
        "corridorNodes": len(graph),
        "corridorEdges": edge_count,
        "city": city,
        "cityExits": len(exits),
        "rearDepotsReachable": len(depots),
        "arrivals": {"total": 27, **side_counts},
        "campaignSavesChecked": verified_campaigns,
    }
    if args.full_zip:
        result["nativeArrivalEventsChecked"] = audit_native_campaigns(
            args.full_zip.resolve(), root / "vicksburg/siege/Siege/arrivals.txt",
            root / "vicksburg/Verification.json", package,
        )
    if package:
        result["updatePackage"] = package
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
