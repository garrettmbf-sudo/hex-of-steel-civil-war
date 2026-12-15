"""Read-only Brotherton battle return. Python 3 + nrbf==0.1.2.
Default: own-side report only. --reveal-both exposes opponent strength; use after battle.
Native hit points are game strength, not confirmed individual casualties."""
import argparse, copy, hashlib, json, sys, zlib
from pathlib import Path
import nrbf
old=nrbf._unwrap_collection
def unwrap(d):
    if d.get("__class__","").startswith("System.Collections.Generic.Dictionary"+chr(96)+"2") and any(isinstance(p.get("key"),dict) for p in d.get("KeyValuePairs") or [] if isinstance(p,dict)):
        return d["KeyValuePairs"]
    return old(d)
nrbf._unwrap_collection=unwrap
def prop(o,k,default=None):
    return o.get("<"+k+">k__BackingField",o.get(k,default))
def need(condition,message):
    if not condition:raise ValueError(message)
def load(path):
    raw=Path(path).read_bytes()
    # Limit decompression; this tool never executes .NET serialized objects.
    dec=zlib.decompressobj(-15)
    b=dec.decompress(raw,64*1024*1024)
    need(dec.eof and not dec.unused_data and not dec.unconsumed_tail,"Unexpected or oversized native save stream")
    d=nrbf.loads(b)
    return d,hashlib.sha256(raw).hexdigest()
TITLES={"ANA - Brotherton 1863 - Union","ANA - Brotherton 1863 - Confederate"}
SIDES={"ANA Union","ANA Confederacy"}
def index(d):
    m=d["map"];title=prop(m,"ScenarioName");w=prop(m,"SizeX");h=prop(m,"SizeY")
    need(title in TITLES and (w,h)==(16,19),"Not a supported Brotherton map")
    board=prop(m,"TilesTable");need(len(board)==w*h,"Incomplete board")
    formations={};objectives={}
    for i,t in enumerate(board):
        u=prop(t,"GroundUnit");label=prop(t,"CityName")
        if label in {"Brotherton Field","Jay’s Mill Road approach","Dyer Road Wagon Park","Alexander Road Wagon Park"}:
            need(label not in objectives,"Duplicate objective")
            objectives[label]=prop(t,"OwnerName")
        if not u:continue
        uid=prop(u,"ID");key=prop(u,"Name");country=prop(u,"Country")
        hp=prop(u,"CurrHP");maximum=prop(u,"MaxHP")
        need(isinstance(uid,int) and uid not in formations and country in SIDES and
             isinstance(hp,int) and isinstance(maximum,int) and 0<=hp<=maximum and maximum>0,
             "Unexpected unit, ID or strength")
        formations[uid]={"id":uid,"key":key,"country":country,"hp":hp,"maxHP":maximum,
          "hex":[i//h,i%h],"ammo":prop(u,"CurrAmmo"),"morale":prop(u,"Morale"),
          "movement":prop(u,"CurrMP"),"autonomy":prop(u,"CurrAutonomy"),
          "entrenchment":prop(u,"EntrenchmentLevel")}
    need(len(objectives)==4,"Missing registered objective")
    players=d["listOfPlayers"]
    humans=[prop(p,"Country") for p in players if not prop(p,"IsComputer")]
    need(len(humans)==1 and humans[0] in SIDES,"Not a supported single-player save")
    return {"title":title,"round":prop(m,"turnCount"),"side":humans[0],"formations":formations,"objectives":objectives}
def make_return(opening,current,source,reveal=False):
    o=index(opening);c=index(current)
    need(o["title"]==c["title"] and o["side"]==c["side"],"Opening and save variants differ")
    need(isinstance(c["round"],int) and c["round"]>=o["round"],"Save predates opening")
    expected={u["name"]:u for u in source["units"]}
    need(len(o["formations"])==len(expected)==10 and {x["key"] for x in o["formations"].values()}==set(expected),"Opening roster differs")
    need(all(x["hp"]==x["maxHP"] and x["hex"]==expected[x["key"]]["native"] for x in o["formations"].values()),"Opening file must be the untouched starting map")
    for uid,v in c["formations"].items():
        need(uid in o["formations"],"Unexpected added formation")
        p=o["formations"][uid]
        need(all(v[k]==p[k] for k in ("key","country","maxHP")),"Formation identity or maximum strength changed")
    rows=[]
    for uid,start in sorted(o["formations"].items()):
        if not reveal and start["country"]!=o["side"]:continue
        end=c["formations"].get(uid)
        row={"id":uid,"name":start["key"].split(" [")[0].removeprefix("ANA "),
          "country":start["country"],"openingHP":start["hp"],
          "status":"on board" if end else "not on board — fate unconfirmed",
          "currentHP":end["hp"] if end else None,"netHPReduction":start["hp"]-end["hp"] if end else None}
        if end:row.update({k:end[k] for k in ("hex","ammo","morale","movement","autonomy","entrenchment")})
        rows.append(row)
    totals={}
    for country in sorted({r["country"] for r in rows}):
        own=[r for r in rows if r["country"]==country]
        totals[country]={"openingHP":sum(r["openingHP"] for r in own),
          "observedOnBoardHP":sum(r["currentHP"] for r in own if r["currentHP"] is not None),
          "confirmedNetHPReductionOnBoard":sum(r["netHPReduction"] for r in own if r["netHPReduction"] is not None),
          "notOnBoard":sum(r["currentHP"] is None for r in own)}
    # Other objectives' ownership may be fogged, so default report shows no control readback.
    return {"scenario":c["title"],"nativeRound":c["round"],"reportScope":"both armies, includes hidden information" if reveal else "player formations only",
      "formations":rows,"totals":totals,"objectiveControl":c["objectives"] if reveal else None,
      "notes":["Native HP measures game strength, not killed or wounded men.","Absent formations are not assumed killed, captured or routed.","Net reduction is not cumulative losses if replacements occurred.","Control snapshot is not a declared native victory result."]}
def test(maps,source):
    spec=json.loads(source.read_text(encoding="utf-8"))
    for f in sorted(maps.glob("*.sav")):
        d,h=load(f);baseline=copy.deepcopy(d)
        normal=make_return(d,d,spec)
        need(len(normal["formations"])==5 and normal["objectiveControl"] is None,"Own-side scope leaked")
        allr=make_return(d,d,spec,True)
        need(len(allr["formations"])==10 and all(v["confirmedNetHPReductionOnBoard"]==0 for v in allr["totals"].values()),"Opening totals")
        m=d["map"];tiles=prop(m,"TilesTable")
        my=[t for t in tiles if prop(t,"GroundUnit") and prop(prop(t,"GroundUnit"),"Country")==index(d)["side"]]
        u=prop(my[0],"GroundUnit")
        u["<CurrHP>k__BackingField"]-=1
        my[1]["<GroundUnit>k__BackingField"]=None
        r=make_return(baseline,d,spec)
        s=next(iter(r["totals"].values()))
        need(s["confirmedNetHPReductionOnBoard"]==1 and s["notOnBoard"]==1,"Synthetic strength/missing fixture")
        need(r==make_return(baseline,d,spec),"Non-deterministic report")
        u["<ID>k__BackingField"]=9999
        try:make_return(baseline,d,spec)
        except ValueError:pass
        else:raise AssertionError("Foreign formation accepted")
        print("PASS: field book",f.name,"opening, own-side scope, damage, missing formation, foreign ID rejection, deterministic readback")
if __name__=="__main__":
    if len(sys.argv)>1 and sys.argv[1]=="--self-test":
        test(Path(sys.argv[2]),Path(sys.argv[3]));sys.exit(0)
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("opening",type=Path);p.add_argument("save",type=Path)
    p.add_argument("--source",type=Path,default=Path(__file__).with_name("SOURCE CHECK.json"))
    p.add_argument("--reveal-both",action="store_true");p.add_argument("--output",type=Path)
    a=p.parse_args()
    source=json.loads(a.source.read_text(encoding="utf-8"))
    o,oh=load(a.opening);c,ch=load(a.save);r=make_return(o,c,source,a.reveal_both)
    r.update(openingSHA256=oh,saveSHA256=ch)
    report=json.dumps(r,indent=2,ensure_ascii=False)
    if a.output:
        with a.output.open("x",encoding="utf-8") as f:f.write(report+"\n")
    else:print(report)
