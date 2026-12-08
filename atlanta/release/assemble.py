#!/usr/bin/env python3
"""Build a deterministic Gates of Georgia core or cumulative updater.

python atlanta/release/assemble.py atlanta/dist OUTPUT_DIR
Only the pinned repository artifacts are accepted; does not touch any install.
"""
from argparse import ArgumentParser
from hashlib import sha256
from json import loads
from pathlib import Path, PurePosixPath
from stat import S_ISLNK
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

PREFIX = "The-Gates-of-Georgia"
INPUTS = (
    ("Atlanta 1864 - Finite Replacements 0.6.4.zip", "24df5b87c1916182080e62655cdb6cc0104992a9e9510d5faef208add4ba3acb"),
    ("Atlanta 1864 - Engineers 0.6.6 Updater.zip", "591fc2583fee6199fd1d607f75577859ee622a623b34d69c46b891481e4c8f32"),
    ("Atlanta 1864 - Resaca 0.6.7 Core Update.zip", "dbb2df2ae0e3f65f43771a603ac9017fb3f22e90efdfcb761694356ca41de1b1"),
    ("Atlanta 1864 - Bridge Trains 0.6.8.zip", "3eeb55d3d6b1d971d8815025848f39a4238051973ef8bc9be31b87199582ba5a"),
    ("Atlanta 1864 - Live Rail Supply 0.6.11.zip", "659123b3ce506b49e2cf1ebee7023fa36651eed4f6b387fdfeca58b356b28de4"),
)
FULL = "Atlanta 1864 - Gates of Georgia 0.6.11 Core.zip"
UPDATE = "Atlanta 1864 - Gates of Georgia 0.6.11 Cumulative.zip"
ATLAS = (
    ("Atlanta 1864 - Resaca Atlas 1 of 4.zip", "6d574f22ac03a7cd337a4b6e96e701b03d80d17145b15cd027faa90c99c81cff"),
    ("Atlanta 1864 - Resaca Atlas 2 of 4.zip", "c84a1d8f7998a1be1ab6fa629847d22d891a0fe26b7b54779c723c6cfd64bb75"),
    ("Atlanta 1864 - Resaca Atlas 3 of 4.zip", "310ab6947b1a5537b075318ea05901e67620c4e5e2963a65399cfbd603f98015"),
    ("Atlanta 1864 - Resaca Atlas 4 of 4.zip", "711bb6cb3f0274b2eac3776f41f655b16c1a50fe21be4088368bdb75acdf9d15"),
    ("Atlanta 1864 - Oostanaula Crossing Art.zip", "7994191785e964d8894af4b3ad636191cbb3bf2c24ef733b311f441a1839be40"),
)
ATLASFULL = "Atlanta 1864 - Resaca Atlas Complete.zip"

def merge(sources, prefix=PREFIX):
    contents = {}
    for path, pinned in sources:
        if sha256(path.read_bytes()).hexdigest() != pinned:
            raise ValueError(f"Verification failed: {path.name}")
        with ZipFile(path) as z:
            found = set()
            for member in z.infolist():
                p = PurePosixPath(member.filename)
                if (p.is_absolute() or ".." in p.parts or "\\" in member.filename or
                        ":" in member.filename or S_ISLNK(member.external_attr >> 16)):
                    raise ValueError(f"Invalid archive path: {member.filename}")
                if member.is_dir() or p.parts[0] != prefix:
                    continue
                name = str(p)
                if name.casefold() in found or member.file_size > 24 * 1024 * 1024:
                    raise ValueError(f"Invalid archive member: {name}")
                found.add(name.casefold())
                contents[name] = z.read(member)
    if len({name.casefold() for name in contents}) != len(contents):
        raise ValueError("Conflicting path casing")
    return contents

def write(output, payload, instructions):
    output.parent.mkdir(parents=True, exist_ok=True)
    with ZipFile(output, "w") as z:
        for name, body in sorted({**payload, "START HERE.txt": instructions.encode()}.items()):
            info = ZipInfo(name, (2026, 12, 8, 0, 0, 0))
            info.create_system = 3
            info.external_attr = 0o100644 << 16
            z.writestr(info, body, compress_type=ZIP_DEFLATED, compresslevel=9)
    with ZipFile(output) as z:
        assert z.testzip() is None
        assert len(z.namelist()) == len(payload)+1
        assert all(z.read(key)==value for key,value in payload.items())
    return f"{sha256(output.read_bytes()).hexdigest()}  {output.name}"

def build(input_dir, output, with_atlas=False):
    paths = [(input_dir/name, sha) for name,sha in INPUTS]
    initial = merge(paths[:1])
    combined = merge(paths)
    delta = merge(paths[1:])
    assert {**initial, **delta} == combined
    assert loads(combined[f"{PREFIX}/Manifest.json"])["modVersion"] == "0.6.11"
    key = f"{PREFIX}/Libraries/Gates.Arrivals.dll"
    assert combined[key] == merge(paths[-1:])[key]
    # Assert we shipped the newer crossing maps; do not inspect player saves.
    maps = [p for p in combined if p.startswith(f"{PREFIX}/Maps/") and p.endswith(".sav")]
    assert len(maps) == 2 and all(combined[p] == merge(paths[2:3])[p] for p in maps)
    assert f"{PREFIX}/Libraries/Gates.Counters.dll" in combined
    for id in (1296, 1297, 1362, 1697, 2303, 2436, 2770, 5148, 5329, 5338, 5394, 5471, 6145, 6484):
        assert f"{PREFIX}/Landscape/Works/{id}.png" in combined, id
    print(f"Verified {len(combined)} core files, both scenarios, two runtime DLLs, and 14 overlay plates.")
    hashes = [
        write(output/FULL,combined,
            "Gates of Georgia 0.6.11 core\nClose Hex of Steel. Extract the mod folder into Mods. Enable it and your existing HarmonyCore.\n"
            "Use a fresh campaign if coming from before 0.6.7; existing 0.6.7+ saves are supported by the gameplay patches.\n"
            "Optional Resaca Atlas is separate. This archive does not include HarmonyCore or Hex of Steel.\n"),
        write(output/UPDATE,delta,
            "Gates of Georgia 0.6.11 cumulative updater\nRequires the full 0.6.4 or later Atlanta core. Close Hex of Steel. Merge into Mods and keep HarmonyCore enabled.\n"
            "No separate 0.6.6 to 0.6.11 patches are needed. Start a fresh campaign if your save predates 0.6.7.\n"
            "Does not replace your optional atlas.\n"),
    ]
    if with_atlas:
        ap = PREFIX+"-Ground"
        terrain = merge([(input_dir/name, sha) for name,sha in ATLAS], ap)
        assert all(f"{ap}/Landscape/ground-{i:02d}.jpg" in terrain for i in range(24))
        assert len([k for k in terrain if "/Crossings/" in k and k.endswith(".png")]) == 7
        assert f"{ap}/Libraries/Gates.Ground.dll" in terrain
        for f in ("Manifest.json","Landscape/layout.txt","Landscape/rails.txt"):
            assert f"{ap}/{f}" in terrain, f
        hashes.append(write(output/ATLASFULL,terrain,
            "Gates of Georgia optional Resaca Atlas\nMerge the folder into Mods and enable it alongside the core and HarmonyCore.\n"
            "Includes all four 0.6.7 atlas parts and latest Oostanaula crossing art. Do not overwrite with an older ground loader.\n"
            "Requires desktop DXT5 and 8192-pixel texture support.\n"))
    (output/"SHA256-GATES-0.6.11.txt").write_text("\n".join(hashes)+"\n")
    print("\n".join(hashes))

if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("archives",type=Path)
    parser.add_argument("output",type=Path)
    parser.add_argument("--atlas",action="store_true",help="also build a unified optional atlas")
    args=parser.parse_args()
    build(args.archives,args.output,args.atlas)
