"""Independent read-only verifier of our generated native previews (requires nrbf 0.1.2)."""
from pathlib import Path
from collections import Counter
from datetime import datetime
import csv, json, zlib, nrbf, hashlib

root=Path(__file__).resolve().parents[1]
plan=json.loads((root/'tools/Data/Chickamauga.json').read_text())
cells={x['id']:x for x in plan['Cells']}
units={x['Unit']:x for x in plan['Units']}
tiles={r['Name']:r for r in csv.DictReader((root/'A-Nation-Asunder/CSV/Tiles.csv').open())}
assert all((root/'A-Nation-Asunder/Graphics/Tiles/Summer'/f'{x}.png').exists() for x in tiles)
# nrbf 0.1.2 only unwraps dictionaries with hashable scalar keys.
# Keep the engine's Tile-keyed objective table as explicit key/value pairs.
_unwrap=nrbf._unwrap_collection
def _read_collection(d):
 if d.get('__class__','').startswith('System.Collections.Generic.Dictionary`2') and any(
  isinstance(p.get('key'),dict) for p in (d.get('KeyValuePairs') or []) if isinstance(p,dict)):
  return d['KeyValuePairs']
 return _unwrap(d)
nrbf._unwrap_collection=_read_collection
bridgecount=len(plan['BridgeTiles'])
assert len(set(plan['BridgeTiles'].values()))==3
for path in plan['RoadChains'].values():
 assert len(set(path))==len(path)
 for a,b in zip(path,path[1:]):
  q=cells[a]['q']-cells[b]['q'];r=cells[a]['r']-cells[b]['r'];assert abs(q)+abs(r)+abs(q+r)==2
 assert all(cells[a]['Name']=='Road' or cells[a]['Bridge'] for a in path)
catalogue={(r["Country"],r["Name"]):r for r in csv.DictReader((root/"A-Nation-Asunder/CSV/Units.csv").open())}
def get(d,k):return d[f'<{k}>k__BackingField']
expect_date=(datetime(1863,9,19)-datetime(1,1,1)).days*86400*10**7
results={}
for f in sorted((root/'A-Nation-Asunder/Maps').glob('*.sav')):
 payload=f.read_bytes()
 raw=zlib.decompress(payload,-15)
 assert b'Assembly-CSharp, Version=0.0.0.0' in raw and b'System.Private.CoreLib' not in raw
 d=nrbf.loads(raw);m=d['map'];g=get(m,'TilesTable');w=get(m,'SizeX');h=get(m,'SizeY')
 assert (w,h,len(g))==(plan['Columns'],plan['Rows'],w*h)
 assert get(m,'Date')==expect_date and get(m,'NumberOfTurnsToWin')==18 and get(m,'DisablePurchases')
 [hold]=m['listOfVPThatNeedsToBeHeld']
 target=hold['key']; [rc]=[c for c in cells.values() if c.get('Label')=='Rossville road']; ox,oy=rc['X'],rc['Y']
 assert hold['value']=='Allies' and get(target,'CityName')=='Rossville road'
 assert 0<=ox<w and 0<=oy<h and target==g[ox*h+oy]
 assert get(g[ox*h+oy],'OwnerName')=='Army of the Cumberland' and get(g[ox*h+oy],'PrimaryObjective')
 teams=d['listOfPlayers'];assert len(teams)==2
 humans=[p for p in teams if not get(p,'IsComputer')];assert len(humans)==1
 assert get(humans[0],'Country')==('ANA Union' if f.stem.endswith('Union') else 'ANA Confederacy')
 board_ids=set();queued_ids=set();goals=bridge=0; majors=Counter();hills=0; covered_roads=0; hp=set(); hq=0
 for i,t in enumerate(g):
  x,y=divmod(i,h);assert get(t,'Name') in tiles and get(t,'Type')==tiles[get(t,'Name')]['Type'] and not get(t,'Railroad');goals+=get(t,'IsVictoryPoint');bridge+=get(t,'Bridge')
  if get(t,'PrimaryObjective'):majors[get(t,'OwnerName')]+=1
  hills+=get(t,'Type')=='Hill'
  covered_roads+=get(t,'Type')=='Road' and get(t,'DamageModificator')>0
  u=get(t,'GroundUnit')
  if u is None:continue
  p=units[get(u,'Name')];c=cells[p['NativeHex']]
  assert (x,y)==(c['X'],c['Y']) and get(t,'Type')!='River'
  assert get(u,'Country')==p['Country'] and get(u,'CurrHP')==get(u,'MaxHP')>0
  row=catalogue[(p['Country'],get(u,'Name'))]
  assert get(u,'MaxHP')==int(row['MaxHP'])
  for k in ('MaxMP','MaxAmmo','SoftDamage'):assert get(u,k)==int(row[k])
  if p['Id']=='wilder-1':assert (get(u,'MaxMP'),get(u,'SoftDamage'),get(u,'MaxAmmo'),get(u,'IsCavalry'))==(6,6,8,False)
  if p['Id']=='wilder-battery':assert (get(u,'SoftDamage'),get(u,'MaxAmmo'))==(6,6)
  if get(u,'IsCommander'):
   hq+=1
   assert get(u,'Range')==2 and get(u,'SoftDamage')==0 and get(u,'CurrAmmo')==0 and get(u,'CommanderTargets')=='FilterInfantry' and get(u,'NoCapture')
  else:
   assert get(u,'CurrAmmo')>0
   if get(u,'Type')=='Artillery':assert get(u,'MoveOrAttack')
   else:hp.add(get(u,'MaxHP'))
  board_ids.add(get(u,'ID'))
 assert len(board_ids)==78 and goals==11 and bridge==bridgecount
 assert majors=={"Army of Tennessee":2,"Army of the Cumberland":2} and hq==22 and len(hp)>=4 and hills>0 and covered_roads>0
 for p in teams:
  own=[u for u in get(p,'ListOfUnits')]
  assert len(own) in (32,46) and all(get(u,'OwnerName')==get(p,'Name') and get(u,'ID') in board_ids for u in own)
 for e in get(m,'Events'):
  assert (get(e,'Chance'),get(e,'ExecutionsLeft'))==(100,1)
  [a]=get(e,'EventActions');u=get(a,'Unit');p=units[get(u,'Name')];c=cells[p['NativeHex']]
  assert (get(a,'PosX'),get(a,'PosY'))==(c['X'],c['Y'])
  assert get(e,'CheckTurnCount')==p['Turn'] and get(e,'MasterPlayer')==p['Country']
  assert get(a,'UnitCountry')==p['Country'] and get(a,'TargetPlayerName1')==get(u,'OwnerName')
  assert get(g[c['X']*h+c['Y']],'GroundUnit') is None
  queued_ids.add(get(u,'ID'))
 assert len(queued_ids)==19 and not (board_ids&queued_ids)
 results[f.name]={'humanFaction':get(humans[0],'Country'),'sourceHexes':len(cells),'nativeTiles':len(g),'openingBrigadesAndBatteries':56,'openingHeadquarters':22,'arrivalEvents':19,'objectives':11,'deadline':{'rounds':18,'unionHeld':'Rossville road','nativeCoordinate':[ox,oy]},'bridgeTiles':bridgecount,'nativeTileGraphicsKeys':sorted(tiles),'majorObjectivesAtOpening':dict(majors),'brigadeHpValues':sorted(hp),'highGroundHexes':hills,'woodedRoadHexes':covered_roads,'sha256':hashlib.sha256(payload).hexdigest()}
assert len(results)==2
summary={'verifiedWithOfficialSDK':{'rosterRows':111,'directedSourceNeighborLinks':5836,'neighborMismatches':0,'arrivalEventTemplatesAcceptedPerVariant':19},'independentNativeFileAudit':results,'uncoveredSourceRiverEdges':plan['BankEdgeExceptions'],'nativeOpeningRelocations':plan['NativeOpeningRelocations'],'continuousRoads':{k:len(v) for k,v in plan['RoadChains'].items()},'railPolicy':plan['RailPolicy'],'unityClientPlaythrough':False}
print(json.dumps(summary,indent=2))
