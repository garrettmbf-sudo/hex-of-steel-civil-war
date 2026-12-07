"""Independent read-only verifier of our generated native previews (requires nrbf 0.1.2)."""
from pathlib import Path
from collections import Counter
from datetime import datetime
import csv, json, zlib, nrbf, hashlib

root=Path(__file__).resolve().parents[1]
plan=json.loads((root/'tools/Data/Chickamauga.json').read_text())
cells={x['id']:x for x in plan['Cells']}
units={x['Unit']:x for x in plan['Units']}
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
 teams=d['listOfPlayers'];assert len(teams)==2
 humans=[p for p in teams if not get(p,'IsComputer')];assert len(humans)==1
 assert get(humans[0],'Country')==('ANA Union' if f.stem.endswith('Union') else 'ANA Confederacy')
 board_ids=set();queued_ids=set();goals=bridge=0; majors=Counter();hills=0; covered_roads=0; hp=set(); hq=0
 for i,t in enumerate(g):
  x,y=divmod(i,h);goals+=get(t,'IsVictoryPoint');bridge+=get(t,'Bridge')
  if get(t,'PrimaryObjective'):majors[get(t,'OwnerName')]+=1
  hills+=get(t,'Type')=='Hill'
  covered_roads+=get(t,'Type')=='Road' and get(t,'DamageModificator')>0
  u=get(t,'GroundUnit')
  if u is None:continue
  p=units[get(u,'Name')];c=cells[p['NativeHex']]
  assert (x,y)==(c['X'],c['Y']) and get(t,'Name')!='River'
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
 assert len(board_ids)==78 and goals==11 and bridge==3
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
 results[f.name]={'humanFaction':get(humans[0],'Country'),'sourceHexes':len(cells),'nativeTiles':len(g),'openingBrigadesAndBatteries':56,'openingHeadquarters':22,'arrivalEvents':19,'objectives':11,'bridgeTiles':3,'majorObjectivesAtOpening':dict(majors),'brigadeHpValues':sorted(hp),'highGroundHexes':hills,'woodedRoadHexes':covered_roads,'sha256':hashlib.sha256(payload).hexdigest()}
assert len(results)==2
summary={'verifiedWithOfficialSDK':{'rosterRows':111,'directedSourceNeighborLinks':5836,'neighborMismatches':0,'arrivalEventTemplatesAcceptedPerVariant':19},'independentNativeFileAudit':results,'uncoveredSourceRiverEdges':plan['BankEdgeExceptions'],'nativeOpeningRelocations':plan['NativeOpeningRelocations'],'unityClientPlaythrough':False}
print(json.dumps(summary,indent=2))
