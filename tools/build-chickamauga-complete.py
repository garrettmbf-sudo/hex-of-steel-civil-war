#!/usr/bin/env python3
"""Assemble the tested Chickamauga components without rewriting native saves."""
import argparse
import csv
import hashlib
import io
import json
from pathlib import Path, PurePosixPath
import wave
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

MOD = "A-Nation-Asunder/"
COMPONENTS = {
    "Painted Atlas 0.8 - 1 Core.zip": "e68ddb438163b899b0fe5949322114f8fcf0cbd6a6117ce280f564d068b04322",
    "Painted Atlas 0.8 seam fix - A.zip": "955f5ed93130c2ed47231bdc73e03941e1fd2bab98342a040913f2c54ccf90be",
    "Painted Atlas 0.8 seam fix - B.zip": "07761bda804d2819b6436c0efda034820c3d0c4b388bcfa69cb270d705a1ba1f",
    "Painted Atlas 0.8 seam fix - C.zip": "9880bdca7ac505ab8940e07a040d1298960cbd4a05ad9593535ef0d0e37af4d6",
    "Chickamauga - Field Logistics Update.zip": "bbad803b257b77c99cc046f5270bd743d92dc30bd83c677275741577942e24a7",
    "Chickamauga Landscape Board - Add-on.zip": "358b595c42a98067db33576f11f70870cab3fa0e22fee0e7ebda0f7d1d60086e",
    "Chickamauga - Field Fire Add-on.zip": "7beb2c57752ef3b9e87243485a2b0a8ae07042ec1216ac317e9c4ff6e5c14d89",
    "Chickamauga 0.9.1 - Combat Update.zip": "5a64b2aa2577820c73ce210f68011bf9f6c5596c14e1b4daf74ee41a1f83430b",
}
MAPS = {MOD + f"Maps/ANA - Chickamauga 1863 - {side}.sav"
        for side in ("Union", "Confederate")}
LIBRARIES = {"Ana.FieldDesk.dll", "Ana.FieldRules.dll", "Ana.Landscape.dll", "Ana.FieldFire.dll"}


def digest(data):
    return hashlib.sha256(data).hexdigest()


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


def members(path, expected):
    data = path.read_bytes()
    require(digest(data) == expected, f"Wrong version or damaged download: {path.name}")
    with ZipFile(io.BytesIO(data)) as archive:
        ordinary = [info.filename for info in archive.infolist() if not info.is_dir()]
        for name in ordinary:
            p = PurePosixPath(name)
            require(p.as_posix() == name and not p.is_absolute() and ".." not in p.parts
                    and "\\" not in name and ":" not in name, f"Not a portable path: {name!r}")
        require(len({n.casefold() for n in ordinary}) == len(ordinary), "Duplicate ZIP paths")
        return {name: archive.read(name) for name in ordinary}


def audit(files, enhanced):
    def table(name):
        return list(csv.DictReader(io.StringIO(files[MOD + f"CSV/{name}.csv"].decode("utf-8-sig"))))
    tiles, units = table("Tiles"), table("Units")
    require(len(tiles) == 114 and len({t["Name"] for t in tiles}) == 114,
            "Expected 114 corrected atlas tiles")
    require(len(units) == 111 and len({(u["Country"],u["Name"]) for u in units}) == 111,
            "Expected the full conversion roster")
    for t in tiles:
        path = MOD + f'Graphics/Tiles/{t["Season"]}/{t["Name"]}.png'
        require(files.get(path,b"").startswith(b"\x89PNG\r\n\x1a\n"), f"Missing/invalid tile: {path}")
        if t["Bridge"] == "true":
            require(t["Type"] == "Bridge" and t["MPCost"] == "2", f"Invalid bridge type: {path}")
    clips = set()
    for u in units:
        path = MOD + f'Graphics/Units/{u["Country"]}/{u["Name"]}.png'
        require(files.get(path,b"").startswith(b"\x89PNG\r\n\x1a\n"), f"Missing/invalid counter: {path}")
        for kind in ("Movement","Attack"):
            clips.add(MOD + f'Sounds/{kind}/{u[kind+"Sound"]}.wav')
    require(len(clips)==9, "Expected nine unique native sound references")
    for clip in clips:
        with wave.open(io.BytesIO(files[clip]), "rb") as w:
            require(w.getnframes()>0, f"Empty sound: {clip}")
    require({n for n in files if n.startswith(MOD+"Maps/")} == MAPS, "Wrong native scenarios")
    dlls = {n for n in files if n.lower().endswith(".dll")}
    require(dlls == ({MOD+"Libraries/"+n for n in LIBRARIES} if enhanced else set()),
            "Missing Harmony DLL or unexpected extra DLL")
    for dll in dlls:
        require(files[dll].startswith(b"MZ"), f"Invalid assembly file: {dll}")
    landscape = MOD+"Landscape/Chickamauga Landscape.jpg"
    require((landscape in files)==enhanced, "Landscape art and DLL must ship together")
    return {"nativeMaps": len(MAPS), "tileDefinitions": len(tiles), "units": len(units),
            "soundClips": len(clips), "harmonyModules": len(dlls),
            "assetBindings": len(tiles)+len(units)+2*len(units)}


def assemble(dist, enhanced):
    groups = [members(dist/name, sha) for name, sha in COMPONENTS.items()]
    core, *terrain, logistics, landscape, fire, combat = groups
    files = {p: b for p,b in core.items() if p.startswith(MOD)}
    seams = {}
    for group in terrain:
        require(len(group)==38 and all(p.startswith(MOD+"Graphics/Tiles/Summer/")
                    and p.endswith(".png") for p in group), "Wrong terrain pack contents")
        require(not seams.keys() & group.keys(), "Terrain packs overlap")
        seams.update(group)
    require(not files.keys() & seams.keys(), "Corrected variants shadow the core texture set")
    files.update(seams)
    require(set(p for p in logistics if p.startswith(MOD)) == MAPS, "Wrong logistics overlay")
    for p in MAPS:
        require(p in files and files[p]!=logistics[p], f"Expected newer logistics map: {p}")
        files[p] = logistics[p]
    if enhanced:
        for group,name in ((core,"Ana.FieldDesk.dll"), (logistics,"Ana.FieldRules.dll")):
            files[MOD+"Libraries/"+name] = group["Optional-Harmony/Libraries/"+name]
        for group,expected in ((landscape,{MOD+"Libraries/Ana.Landscape.dll",
                      MOD+"Landscape/Chickamauga Landscape.jpg"}),(fire,{MOD+"Libraries/Ana.FieldFire.dll"})):
            overlay = {p:b for p,b in group.items() if p.startswith(MOD)}
            require(set(overlay)==expected and not files.keys() & overlay.keys(), "Unexpected add-on overlay")
            files.update(overlay)
        updated = {p:b for p,b in combat.items() if p.startswith(MOD)}
        expected = {MOD+"Libraries/"+n for n in ("Ana.FieldRules.dll","Ana.FieldFire.dll")}
        require(set(updated) == expected and all(p in files for p in updated), "Wrong combat overlay")
        require(all(files[p]!=updated[p] for p in updated),"Combat patch did not update both DLLs")
        files.update(updated)
    p = MOD + "Manifest.json"
    manifest = json.loads(files[p])
    manifest.update(modVersion="0.9.1",
        modDescription="Chickamauga 1863: native Union and Confederate scenarios, corrected Painted Atlas, and Field Logistics"
                        + (" with optional HarmonyCore-backed interface, landscape, command and artillery sight." if enhanced else "."))
    files[p] = (json.dumps(manifest, indent=2)+"\n").encode()
    return files


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dist", type=Path, default=Path("dist"))
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--native", action="store_true", help="No Harmony DLLs or Landscape painting")
    args = parser.parse_args()
    require(not args.output.exists(), "Output already exists; choose a new filename")
    root = Path(__file__).resolve().parents[1]
    files = assemble(args.dist, not args.native)
    stats = audit(files, not args.native)
    payload = {p:digest(b) for p,b in sorted(files.items())}
    files["START HERE.md"] = (root/"dist/Chickamauga 0.9.1 install.md").read_bytes()
    files["ART CREDITS.md"] = (root/"tools/Art/CREDITS.md").read_bytes()
    files["RELEASE-MANIFEST.json"] = (json.dumps({
        "profile":"native" if args.native else "full",
        "componentSha256":COMPONENTS, "checks":stats, "payloadSha256":payload,
        "verification":"Package and asset bindings. Not a Steam client playthrough.",
    }, indent=2)+"\n").encode()
    with ZipFile(args.output, "x", compression=ZIP_DEFLATED, compresslevel=6) as out:
        for p,b in sorted(files.items()):
            entry=ZipInfo(p,(2026,12,7,0,0,0))
            entry.compress_type=ZIP_DEFLATED
            out.writestr(entry,b)
    with ZipFile(args.output) as out:
        require(out.testzip() is None,"Output ZIP failed CRC read-back")
        require(set(out.namelist())==set(files), "Output file list mismatch")
        require(all(digest(out.read(p))==h for p,h in payload.items()),"Output hash mismatch")
    print(json.dumps({"file": args.output.name, "sha256": digest(args.output.read_bytes()),
                      "bytes":args.output.stat().st_size, **stats}, indent=2))


if __name__ == "__main__":
    main()
