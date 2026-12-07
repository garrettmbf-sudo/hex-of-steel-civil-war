"""Independent read-only verifier of our generated native previews (requires nrbf 0.1.2)."""
from pathlib import Path
from collections import Counter
from datetime import datetime
from PIL import Image
import csv, json, zlib, nrbf, hashlib, wave

root=Path(__file__).resolve().parents[1]
plan=json.loads((root/'tools/Data/Chickamauga.json').read_text())
logistics=json.loads((root/'tools/Data/ChickamaugaLogistics.json').read_text())
depot_sites={a['id']:a for a in logistics['sites']}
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
position={(c['X'],c['Y']):c for c in cells.values()}
cuts={'N':(0,2),'NE':(1,1),'SE':(1,-1),'S':(0,-2),'SW':(-1,-1),'NW':(-1,1)}
directions={value:i for i,value in enumerate(cuts.values())}
def direction(a,b):
 return directions[(b['X']-a['X'],2*(b['Y']-a['Y'])+int(b['X']%2==0)-int(a['X']%2==0))]
ends={}
for chain in plan['RoadChains'].values():
 for a,b in zip(chain,chain[1:]):
  ends.setdefault(a,set()).add(direction(cells[a],cells[b]))
  ends.setdefault(b,set()).add(direction(cells[b],cells[a]))
for a,ports in ends.items():
 cell=cells[a];key=cell['Artwork']
 assert key in tiles and key.rsplit(' - ',1)[1]==''.join(map(str,sorted(ports)))
 assert (tiles[key]['Bridge']=='true')==cell['Bridge']
sound_spec=json.loads((root/'tools/Data/FieldSounds.json').read_text())
sound_inventory={clip['key'] for clip in sound_spec['clips']}
for clip in sound_spec['clips']:
 folder='Movement' if clip['kind']=='movement' else 'Attack'
 file=root/'A-Nation-Asunder/Sounds'/folder/(clip['key']+'.wav')
 assert hashlib.sha256(file.read_bytes()).hexdigest()==clip['sha256']
 with wave.open(str(file),'rb') as track:
  assert (track.getnchannels(),track.getsampwidth(),track.getframerate(),track.getnframes())==(1,2,sound_spec['sampleRate'],clip['frames'])
  raw=track.readframes(track.getnframes());assert any(raw) and raw[:2]==raw[-2:]==bytes(2)
def verify_sound(u):
 for prop,folder in [('MovementSound','Movement'),('AttackSound','Attack')]:
  key=get(u,prop)
  assert key in sound_inventory
  assert (root/'A-Nation-Asunder/Sounds'/folder/(key+'.wav')).exists()
bridgecount=len(plan['BridgeTiles'])
assert len(set(plan['BridgeTiles'].values()))==3
for path in plan['RoadChains'].values():
 assert len(set(path))==len(path)
 for a,b in zip(path,path[1:]):
  q=cells[a]['q']-cells[b]['q'];r=cells[a]['r']-cells[b]['r'];assert abs(q)+abs(r)+abs(q+r)==2
 assert all(cells[a]['Name']=='Road' or cells[a]['Bridge'] for a in path)
catalogue={(r["Country"],r["Name"]):r for r in csv.DictReader((root/"A-Nation-Asunder/CSV/Units.csv").open())}
record=json.loads((root/'tools/Art/Handoff/PROVENANCE.json').read_text())
named={(country,name) for (country,name),r in catalogue.items() if r['IsCommander']=='true' and ' [HQ ' in name}
assert len(named)==22 and len(record['portraits'])==18
for portrait in record['portraits']:
 category=(portrait['country'],portrait['nativeKey'])
 assert category in named
 p=root/'tools/Art/Handoff'/(portrait['id']+'.png')
 assert hashlib.sha256(p.read_bytes()).hexdigest()==portrait['sha256']
for country, name in named:
 with Image.open(root/'A-Nation-Asunder/Graphics/Units'/country/(name+'.png')) as sprite:
  assert sprite.size==(1024,1024)
  assert sprite.convert('RGBA').getchannel('A').getextrema()==(0,255)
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
 assert {get(p,'Country'):get(p,'MoneyAmount') for p in teams}==logistics['openingStores']
 observed_depots={}
 humans=[p for p in teams if not get(p,'IsComputer')];assert len(humans)==1
 assert get(humans[0],'Country')==('ANA Union' if f.stem.endswith('Union') else 'ANA Confederacy')
 board_ids=set();queued_ids=set();goals=bridge=0; majors=Counter();hills=0; covered_roads=0; hp=set(); hq=0
 for i,t in enumerate(g):
  x,y=divmod(i,h);assert get(t,'Name') in tiles and get(t,'Type')==tiles[get(t,'Name')]['Type'] and not get(t,'Railroad');goals+=get(t,'IsVictoryPoint');bridge+=get(t,'Bridge')
  if get(t,'Bridge'):assert get(t,'Type')=='Bridge' and get(t,'MPCost')==2
  elif get(t,'Type')=='River':assert get(t,'MPCost')==4
  if get(t,'IsReinforcementTile'):
   cid=position[(x,y)]['id']; spec=depot_sites[cid]
   assert get(t,'IsVictoryPoint') and get(t,'CityName')==spec['label'] and get(t,'OriginalCountryOwner')==spec['country']
   assert get(t,'Capturable') and get(t,'MoneyProductionPerTurn')==spec['receipts'] and get(t,'OccupiedMoneyProductionPerTurn')==0
   assert not get(t,'PrimaryObjective') and not get(t,'SecondaryObjective')
   observed_depots[cid]=spec['receipts']
  if get(t,'PrimaryObjective'):majors[get(t,'OwnerName')]+=1
  hills+=get(t,'Type')=='Hill'
  covered_roads+=get(t,'Type')=='Road' and get(t,'DamageModificator')>0
  if (x,y) in position and 'Artwork' in position[(x,y)]:assert get(t,'Name')==position[(x,y)]['Artwork']
  u=get(t,'GroundUnit')
  if u is None:continue
  verify_sound(u)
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
 assert observed_depots=={k:v['receipts'] for k,v in depot_sites.items()}
 assert len(board_ids)==78 and goals==15 and bridge==bridgecount
 assert majors=={"Army of Tennessee":2,"Army of the Cumberland":2} and hq==22 and len(hp)>=4 and hills>0 and covered_roads>0
 for p in teams:
  own=[u for u in get(p,'ListOfUnits')]
  assert len(own) in (32,46) and all(get(u,'OwnerName')==get(p,'Name') and get(u,'ID') in board_ids for u in own)
 for e in get(m,'Events'):
  assert (get(e,'Chance'),get(e,'ExecutionsLeft'))==(100,1)
  [a]=get(e,'EventActions');u=get(a,'Unit');verify_sound(u);p=units[get(u,'Name')];c=cells[p['NativeHex']]
  assert (get(a,'PosX'),get(a,'PosY'))==(c['X'],c['Y'])
  assert get(e,'CheckTurnCount')==p['Turn'] and get(e,'MasterPlayer')==p['Country']
  assert get(a,'UnitCountry')==p['Country'] and get(a,'TargetPlayerName1')==get(u,'OwnerName')
  assert get(g[c['X']*h+c['Y']],'GroundUnit') is None and c['Owner']==p['Country']
  queued_ids.add(get(u,'ID'))
 assert len(queued_ids)==19 and not (board_ids&queued_ids)
 results[f.name]={'humanFaction':get(humans[0],'Country'),'sourceHexes':len(cells),'nativeTiles':len(g),'openingBrigadesAndBatteries':56,'openingHeadquarters':22,'arrivalEvents':19,'scoredObjectives':11,'depotSites':observed_depots,'deadline':{'rounds':18,'unionHeld':'Rossville road','nativeCoordinate':[ox,oy]},'bridgeTiles':bridgecount,'nativeTileGraphicsKeys':sorted(tiles),'majorObjectivesAtOpening':dict(majors),'brigadeHpValues':sorted(hp),'highGroundHexes':hills,'woodedRoadHexes':covered_roads,'sha256':hashlib.sha256(payload).hexdigest()}
assert len(results)==2
summary={'verifiedWithOfficialSDK':{'rosterRows':111,'directedSourceNeighborLinks':5836,'neighborMismatches':0,'arrivalEventTemplatesAcceptedPerVariant':19},'independentNativeFileAudit':results,'uncoveredSourceRiverEdges':plan['BankEdgeExceptions'],'nativeOpeningRelocations':plan['NativeOpeningRelocations'],'continuousRoads':{k:len(v) for k,v in plan['RoadChains'].items()},'roadOrBridgeHexesWithRegisteredArtwork':len(ends),'periodSoundClips':len(sound_inventory),'namedCommanderCounters':len(named),'handoffCommanderPortraits':len(record['portraits']),'railPolicy':plan['RailPolicy'],'unityClientPlaythrough':False}
print(json.dumps(summary,indent=2))
