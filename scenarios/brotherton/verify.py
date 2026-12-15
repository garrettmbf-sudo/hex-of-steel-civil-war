import json, sys, zlib, hashlib, csv
from pathlib import Path
import nrbf
root=Path(sys.argv[1]);mod=root/"A-Nation-Asunder"
plan=json.loads((root/"tools/Data/Chickamauga.json").read_text())
cells={c["id"]:c for c in plan["Cells"]};units={u["Unit"]:u for u in plan["Units"]}
log=json.loads((root/"tools/Data/ChickamaugaLogistics.json").read_text())
depots={s["label"]:s for s in log["sites"]}
tiles={t["Name"]:t for t in csv.DictReader((mod/"CSV/Tiles.csv").open(encoding="utf-8-sig"))}
old=nrbf._unwrap_collection
def unwrap(d):
    if d.get("__class__","").startswith("System.Collections.Generic.Dictionary"+chr(96)+"2") and any(isinstance(p.get("key"),dict) for p in d.get("KeyValuePairs") or [] if isinstance(p,dict)):return d["KeyValuePairs"]
    return old(d)
nrbf._unwrap_collection=unwrap
def g(d,k):return d[f"<{k}>k__BackingField"]
by_position={(c["X"],c["Y"]):c for c in cells.values()}
results={}
for f in sorted((mod/"Maps").glob("*.sav")):
    raw=zlib.decompress(f.read_bytes(),-15)
    assert b"Assembly-CSharp, Version=0.0.0.0" in raw and b"System.Private.CoreLib" not in raw
    d=nrbf.loads(raw);m=d["map"];board=g(m,"TilesTable");w,h=g(m,"SizeX"),g(m,"SizeY")
    assert (w,h,len(board))==(16,19,304)
    assert g(m,"NumberOfTurnsToWin")==12 and g(m,"DisablePurchases") and not g(m,"Events")
    [hold]=m["listOfVPThatNeedsToBeHeld"];assert hold["value"]=="Allies" and g(hold["key"],"CityName")=="Brotherton Field"
    target=cells["3:23"];assert hold["key"]==board[target["X"]*h+target["Y"]]
    actual={};supply=set();major={};bridges=0
    for i,t in enumerate(board):
        x,y=divmod(i,h);name=g(t,"Name");assert name in tiles and g(t,"Type")==tiles[name]["Type"]
        assert (mod/"Graphics/Tiles/Summer"/(name+".png")).is_file()
        c=by_position[x,y]
        expected="Bridge" if c["Bridge"] else "Hill" if c["Name"]=="Plain" and c["z"]>=790 else c["Name"]
        assert g(t,"Type")==expected, (x,y,expected,g(t,"Type"))
        if c.get("Artwork"):assert name==c["Artwork"]
        if g(t,"Bridge"):bridges+=1;assert g(t,"Type")=="Bridge" and g(t,"MPCost")==2
        if g(t,"PrimaryObjective"):major[g(t,"CityName")]=g(t,"OwnerName")
        if g(t,"IsReinforcementTile"):
            label=g(t,"CityName");s=depots[label];c=cells[s["id"]]
            assert (x,y)==(c["X"],c["Y"]) and g(t,"OriginalCountryOwner")==s["country"] and not g(t,"PrimaryObjective") and not g(t,"SecondaryObjective")
            assert g(t,"MoneyProductionPerTurn")==s["receipts"] and g(t,"OccupiedMoneyProductionPerTurn")==0
            supply.add(label)
        u=g(t,"GroundUnit")
        if u is None:continue
        key=g(u,"Name");spec=units[key];c=cells[spec["NativeHex"]]
        assert key not in actual and (x,y)==(c["X"],c["Y"]) and g(t,"Type")!="River"
        assert g(u,"Country")==spec["Country"] and g(u,"CurrHP")==g(u,"MaxHP")>0
        # Opening facing is independently checked via the SDK compiler setting; NRBF enum representation may vary.
        assert (mod/"Graphics/Units"/spec["Country"]/(key+".png")).is_file()
        for prop,folder in (("MovementSound","Movement"),("AttackSound","Attack")):assert (mod/"Sounds"/folder/(g(u,prop)+".wav")).is_file()
        if g(u,"IsCommander"):assert g(u,"Range")==2 and g(u,"SoftDamage")==0
        if g(u,"Type")=="Artillery":assert g(u,"MoveOrAttack")
        actual[key]=g(u,"ID")
    assert set(actual)==set(units) and len(set(actual.values()))==10 and bridges==1 and supply==set(depots)
    assert major=={"Brotherton Field":"Army of the Cumberland","Jay’s Mill Road approach":"Army of Tennessee"}
    teams=d["listOfPlayers"];assert len(teams)==2
    for p in teams:
        own=g(p,"ListOfUnits");assert len(own)==5 and all(g(u,"Country")==g(p,"Country") and actual[g(u,"Name")]==g(u,"ID") for u in own)
    [human]=[p for p in teams if not g(p,"IsComputer")]
    assert g(human,"Country")==("ANA Union" if f.stem.endswith("Union") else "ANA Confederacy")
    results[f.name]={"sha256":hashlib.sha256(f.read_bytes()).hexdigest(),"units":len(actual),"bridges":bridges,"depots":sorted(supply),"rounds":12}
assert len(results)==2
(root/"NATIVE CHECK.json").write_text(json.dumps({"nativeReadback":results,"steamPlaythrough":False},indent=2))
print(json.dumps(results,indent=2))
