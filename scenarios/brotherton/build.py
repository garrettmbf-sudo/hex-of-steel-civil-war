#!/usr/bin/env python3
"""Rebuild a separate native scenario from the pinned Chickamauga release."""
import argparse, importlib.util, json, shutil, subprocess, tempfile, hashlib, zipfile, sys
from pathlib import Path
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[1]
OLD="ANA - Chickamauga 1863 - "
NEW="ANA - Brotherton 1863 - "
def run(*args):subprocess.run([str(x) for x in args],check=True)
def change(s,a,b):
    if a not in s:raise ValueError("Missing source anchor: "+a)
    return s.replace(a,b)
def write(p,s):p.write_text(s,encoding="utf-8")
def compile_source(work):
    p=work/"NativeCompiler/Program.cs";s=p.read_text(encoding="utf-8-sig")
    edits=[
    ('var required=new HashSet<string>{"Rossville road","Snodgrass Hill","Ringgold road entry","Jay’s Mill"};','var required=new HashSet<string>{"Brotherton Field","Jay’s Mill Road approach"};'),
    ('const string corridor="Rossville road";','const string corridor="Brotherton Field";'),
    (OLD,NEW),
    ('?"ARMY OF THE CUMBERLAND\nKeep Rossville Road open through round 18. Snodgrass Hill guards the approach; Kelly Field and the crossings shape the battle, but do not replace the road objective. The Confederates move first. Guard the marked wagon depots to sustain ammunition and marching supplies. The rounds are abstract, not clock hours."','?"PALMER’S DIVISION\\nHold Brotherton Field through round 12. Protect Dyer Road Wagon Park. Stewart moves first. Jay’s Mill Road approach is the opposing major objective. Hypothetical isolated division action; abstract rounds."'),
    (':"ARMY OF TENNESSEE\nTake Rossville Road and hold it at the close of round 18. The approaches through Kelly Field and Snodgrass Hill leave more than one way north. Guard the crossings and your own roads. Guard the marked wagon depots to sustain ammunition and marching supplies. The rounds are abstract, not clock hours.");',':"STEWART’S DIVISION\\nCapture Brotherton Field by the close of round 12. Protect Alexander Road Wagon Park. Brown, Clayton and Bate maneuver with Fenner’s battery. Hypothetical isolated division action; abstract rounds.");'),
    ('The army kept its road to Rossville open.','Palmer retained Brotherton Field.'),
    ('The army cut the Union road to Rossville.','Stewart captured Brotherton Field.'),
    ('The army lost its road to Rossville.','Palmer lost Brotherton Field.'),
    ('The Union kept its road to Rossville open.','Palmer retained Brotherton Field.'),
    ('Set(map,"NumberOfTurnsToWin",18);','Set(map,"NumberOfTurnsToWin",12);'),
    ('if(depots.Count!=4)','if(depots.Count!=2)'),
    ('Expected four rear supply sites.','Expected two rear supply sites.'),
    ('PASS: four native supply sources','PASS: two native supply sources'),
    ('Set(map,"turnCount",18)','Set(map,"turnCount",12)'),
    ('Set(map,"turnCount",19)','Set(map,"turnCount",13)'),
    ('18 rounds','12 rounds'),
    ('round 18','round 12'),
    ('round 19','round 13'),
    ('Rossville must start','Brotherton must start'),
    ('both Rossville ownership','both Brotherton ownership'),
    ('Set(u,"Morale",100);','Set(u,"Morale",100); Set(u,"FacingRotation",country==blue?"SOUTH":"NORTH");'),
    ('if(totalEdges<4500||wrongEdges!=0)','if(totalEdges!=1686||wrongEdges!=0)'),
    ('all four crossing hexes','the retained Alexander crossing hex'),
    ('(x*17+y*13)%5<2','((x+16)*17+(y+9)*13)%5<2'),
    ('Set(map,"EventIDs",events.Count);','if(id!=10 || events.Count!=0)throw new InvalidDataException("Expected ten opening units and no arrivals.");\n    Set(map,"EventIDs",events.Count);')]
    # The first two description anchors contain literal C# escape sequences.
    for a,b in edits:
        if a.startswith('?"ARMY') or a.startswith(':"ARMY'):a=a.replace("\n","\\n")
        s=change(s,a,b)
    write(p,s)
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--sdk",type=Path,required=True);p.add_argument("--output",type=Path,required=True);p.add_argument("--native",action="store_true")
    a=p.parse_args();sdk=a.sdk.resolve();out=a.output.resolve()
    if out.exists():raise FileExistsError(out)
    if not (sdk/"Assembly-CSharp.dll").is_file():raise FileNotFoundError(sdk/"Assembly-CSharp.dll")
    release=ROOT/"release/0.9.1"
    spec=importlib.util.spec_from_file_location("pinned_assembly",release/"tools/build-chickamauga-complete.py")
    m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
    files=m.assemble(release/"dist",not a.native);m.audit(files,not a.native)
    with tempfile.TemporaryDirectory(prefix="ana-brotherton-") as td:
        work=Path(td);mod=work/"A-Nation-Asunder"
        for name,b in files.items():
            if "/Maps/" in name or name.lower().endswith(".dll"):continue
            f=work/name;f.parent.mkdir(parents=True,exist_ok=True);f.write_bytes(b)
        (mod/"Maps").mkdir()
        run(sys.executable,HERE/"gog_art.py",mod,work)
        csvpath=mod/"CSV/Units.csv"
        csvtext=csvpath.read_text(encoding="utf-8-sig")
        write(csvpath,change(csvtext,"ANA Fenner’s Louisiana Battery [stewart-battery]","ANA Eufaula Artillery [stewart-battery]"))
        data=work/"tools/Data";data.mkdir(parents=True)
        plan=json.loads((ROOT/"tools/Data/Chickamauga.json").read_text(encoding="utf-8"))
        plan["Units"]=[u for u in plan["Units"] if u["Id"].split("-")[0] in ("palmer","stewart")]
        for u in plan["Units"]:
            if u["Id"]=="stewart-battery":u["Unit"]="ANA Eufaula Artillery [stewart-battery]"
        for c in plan["Cells"]:
            if c.get("Label")!="Brotherton Field":c.pop("Label",None);c.pop("Weight",None)
        cells={c["id"]:c for c in plan["Cells"]};cells["9:23"].update(Label="Jay’s Mill Road approach",Weight=3)
        assert len(plan["Units"])==len({u["NativeHex"] for u in plan["Units"]})==10
        assert all(cells[u["NativeHex"]]["Owner"]==u["Country"] and cells[u["NativeHex"]]["Name"]!="River" for u in plan["Units"])
        source=json.loads((HERE/"source-check.json").read_text(encoding="utf-8"))
        from sector import crop
        plan=crop(plan,source);cells={c["id"]:c for c in plan["Cells"]}
        log={"openingStores":{"ANA Union":55,"ANA Confederacy":55},"sites":source["sites"]}
        for site in log["sites"]:
            c=cells[site["id"]];assert c["Owner"]==site["country"] and c["Name"]=="Road" and "Label" not in c
        write(data/"Chickamauga.json",json.dumps(plan));write(data/"ChickamaugaLogistics.json",json.dumps(log))
        shutil.copytree(ROOT/"tools/NativeCompiler",work/"NativeCompiler",ignore=shutil.ignore_patterns("bin","obj"))
        compile_source(work)
        run("dotnet","run","--project",work/"NativeCompiler","--",sdk,work)
        if not a.native:
            lib=mod/"Libraries";lib.mkdir(exist_ok=True)
            projects=[("Optional-Harmony/FieldDesk","Ana.FieldDesk"),("Optional-Harmony/FieldRules","Ana.FieldRules"),("field-fire/src","Ana.FieldFire"),("landscape-board/src","Ana.Landscape")]
            for path,name in projects:
                dest=work/name;shutil.copytree(ROOT/path,dest,ignore=shutil.ignore_patterns("bin","obj"))
                if name=="Ana.FieldRules":
                    (dest/"CommandRally.cs").unlink(missing_ok=True)
                for cs in dest.glob("*.cs"):
                    s=cs.read_text(encoding="utf-8-sig")
                    if OLD in s:write(cs,s.replace(OLD,NEW))
                if name=="Ana.FieldDesk":
                    shutil.copy2(HERE/"Upright.cs",dest/"Upright.cs")
                    shutil.copy2(HERE/"CounterDock.cs",dest/"CounterDock.cs")
                    f=dest/"FieldDeskMod.cs";s=change(f.read_text(encoding="utf-8"),'const string Corridor = "Rossville road";','const string Corridor = "Brotherton Field";')
                    s=change(s,'InScope(game.map?.ScenarioName) && !game.isFromMapEditor','InScope(game.map?.ScenarioName) && game.map.SizeX==16 && game.map.SizeY==19 && !game.isFromMapEditor')
                    s=change(s,'    Harmony harmony;','    Harmony harmony;\n    readonly BrothertonCounters upright = new BrothertonCounters();')
                    s=change(s,'            Log("hooks registered; cosmetics apply only in the two local ANA Chickamauga scenarios.");','            upright.Start();\n            Log("hooks registered; cosmetics apply only in the two local ANA Brotherton scenarios.");')
                    s=change(s,'        harmony?.UnpatchAll(PatchId);','        upright.Stop();\n        harmony?.UnpatchAll(PatchId);')
                    s=change(s,'!game.isPBEM && !MultiplayerManager','!game.isPBEM && !game.offlinePBEM && !MultiplayerManager')
                    s=change(s,'readonly BrothertonCounters upright = new BrothertonCounters();','readonly BrothertonCounters upright = new BrothertonCounters();\n    readonly CounterDock dock = new CounterDock();')
                    s=change(s,'upright.Start();','upright.Start();\n            dock.Start(() => Icon("wagon"));')
                    s=change(s,'upright.Stop();','dock.Stop();\n        upright.Stop();')
                    write(f,s)
                if name=="Ana.FieldRules":
                    f=dest/"FieldRulesMod.cs";s=f.read_text(encoding="utf-8")
                    s=change(s,"data.map.SizeX==35 && data.map.SizeY==30","data.map.SizeX==16 && data.map.SizeY==19")
                    s=s.replace("InstallRally(harmony);","")
                    # Field Command owns accumulated strain; do not also charge the legacy march-only penalty.
                    s=change(s,'harmony.Patch(exertion, postfix: Hook(nameof(ExertionPostfix)));', '// Persistent Field Command cohesion replaces legacy exertion.')
                    s=change(s,'{ "Rossville road", "McFarland’s Gap", "Ringgold road entry", "Lee and Gordon’s Mills",\n      "Rossville Wagon Park", "McFarland’s Gap Depot", "Ringgold Road Depot", "Mills Wagon Park" }','{ "Dyer Road Wagon Park", "Alexander Road Wagon Park" }')
                    write(f,s)
                if name in ("Ana.FieldFire","Ana.Landscape"):
                    from sector_runtime import adapt
                    adapt(dest,name)
                binout=work/"compiled"/name
                run("dotnet","build",dest/(name+".csproj"),"-c","Release","-o",binout,"-p:HosSdkReferences="+str(sdk))
                shutil.copy2(binout/(name+".dll"),lib/(name+".dll"))
            # Shiloh-inspired unobtrusive grid: user may opt in with the existing marker file.
            field=work/"field";shutil.copytree(HERE/"field",field)
            run("dotnet","run","--project",field/"Tests","--",field/"Runtime")
            fieldout=work/"compiled/Ana.Brotherton.Field"
            run("dotnet","build",field/"Runtime/Gates.Field.csproj","-c","Release","-o",fieldout,"-p:HosSdkReferences="+str(sdk))
            shutil.copy2(fieldout/"Ana.Brotherton.Field.dll",lib/"Ana.Brotherton.Field.dll")
            run("dotnet","run","--project",field/"Preflight","--",fieldout/"Ana.Brotherton.Field.dll",sdk,sdk/"0Harmony.dll",lib/"Ana.FieldDesk.dll")
            for n in ("field-rules.txt","order-of-battle.txt"):shutil.copy2(field/"Runtime"/n,mod/n)
        manifest=mod/"Manifest.json";md=json.loads(manifest.read_text(encoding="utf-8-sig"))
        md.update(modName="A Nation Asunder — Brotherton Field",modVersion="0.7.0",modDescription="Stewart versus Palmer; independent division action candidate.")
        write(manifest,json.dumps(md,indent=2))
        run(sys.executable,HERE/"verify.py",work)
        run(sys.executable,HERE/"sector_proof.py",work)
        run(sys.executable,HERE/"fieldbook.py","--self-test",str(mod/"Maps"),str(HERE/"source-check.json"))
        shutil.copy2(HERE/"fieldbook.py",work/"Field Book.py")
        shutil.copy2(HERE/"PLAYTEST.md",work/"PLAYTEST.md")
        for src,name in [(HERE/"README.md","START HERE.md"),(release/"ART CREDITS.md","ART CREDITS.md"),(HERE/"source-check.json","SOURCE CHECK.json")]:shutil.copy2(src,work/name)
        payload=[f for f in mod.rglob("*") if f.is_file()]+[work/n for n in ("START HERE.md","ART CREDITS.md","SOURCE CHECK.json","NATIVE CHECK.json","GOG ART CHECK.json","Counter proof.png","Field Book.py","Sector proof.png","SECTOR CHECK.json","PLAYTEST.md")]
        hashes={f.relative_to(work).as_posix():hashlib.sha256(f.read_bytes()).hexdigest() for f in payload}
        write(work/"BUILD MANIFEST.json",json.dumps({"profile":"native" if a.native else "full","payload":hashes,"steamPlaythrough":False},indent=2))
        with zipfile.ZipFile(out,"x",zipfile.ZIP_DEFLATED) as z:
            for f in payload+[work/"BUILD MANIFEST.json"]:z.write(f,f.relative_to(work).as_posix())
        with zipfile.ZipFile(out) as z:
            assert z.testzip() is None and all(hashlib.sha256(z.read(n)).hexdigest()==h for n,h in hashes.items())
        print("Built",out,hashlib.sha256(out.read_bytes()).hexdigest())
if __name__=="__main__":main()
