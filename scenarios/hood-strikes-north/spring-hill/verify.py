from audit_hos_map import audit,read_document
from pathlib import Path
import json, csv, os, collections
from PIL import Image
M=Path('Package/Hood-Strikes-North-Columbia')
ORIG=Path(os.environ.get('HSN_COLUMBIA_BASE','../corps/Game/Package/Hood-Strikes-North-Columbia'))
s0,s1=json.loads(Path('Inputs/pilot.json').read_text())
oldfiles=set()
for q in ORIG.rglob('*'):
 if not q.is_file() or q.name in {'HSN.FieldCommand.dll','Manifest.json'} or q.name=='Units.csv':continue
 oldfiles.add(q.relative_to(ORIG)); assert q.read_bytes()==(M/q.relative_to(ORIG)).read_bytes(),q
def units(p):
 with p.open() as f:return list(csv.DictReader(f))
old=units(ORIG/'CSV/Units.csv');new=units(M/'CSV/Units.csv')
assert new[:len(old)]==old and len(set((u['Country'],u['Name']) for u in new))==len(new)
for u in new:
 assert (M/'Graphics/Units'/u['Country']/(u['Name']+'.png')).is_file(),u
print(f'PASS Columbia files bytewise preserved ({len(oldfiles)}) and all {len(old)} existing unit rows unchanged')
def near(p):
 x,y=p;k=y+int(not x%2)
 return [(x,y-1),(x+1,k-1),(x+1,k),(x,y+1),(x-1,k),(x-1,k-1)]
def native(p):
 d,_,_=read_document(p)
 def scalar(o):return {d.clean(k):d.deref(v) for k,v in d.deref(o)['fields'].items()}
 m=next(scalar(o) for o in d.objects.values() if isinstance(o,dict) and o.get('class')=='Map')
 placed={}
 for i,z in enumerate(m['TilesTable']):
  t=scalar(z); t['PosX'],t['PosY']=divmod(i,m['SizeY'])
  if not t['GroundUnit']:continue
  u=scalar(t['GroundUnit']); key=u['Name'].rsplit('[',1)[-1][:-1]
  assert key not in placed
  placed[key]=(t,u)
 return m,placed
assert s0['cells']==s1['cells'] and s0['units']==s1['units']
assert list(sorted(p.stem for p in (M/'Maps').glob('*.sav')))==sorted([s0['title'],s1['title'],'HSN - Columbia Field Trial - Union','HSN - Columbia Field Trial - Confederate'])
G={(c['x'],c['y']):c for c in s0['cells']}; W,H=s0['w'],s0['h']
start,end=(14,24),(14,1)
for stack in [s0,s1]:
 p=M/'Maps'/(stack['title']+'.sav'); m,placed=native(p)
 tiles=audit(p)[1]; assert m['ScenarioName']==stack['title'] and m['SizeX']==34 and m['SizeY']==30
 assert m['NumberOfTurnsToWin']==10 and not m['IsCampaign'] and all(not m[k] for k in ('NextMap','NextMap2','NextMapDefeat','NextMap2Defeat'))
 focus=[t for t in tiles if t['PrimaryObjective']]
 assert [(t['native_x'],t['native_y'],t['CityName']) for t in focus]==[(15,21,stack['objective'])]
 assert {t['CityName'] for t in tiles if t['IsReinforcementTile']}=={'Union wagon park','Cheatham’s issue point'}
 assert len(tiles)==len(G)==1020 and len(placed)==len(stack['units'])==24
 assert len({u['ID'] for t,u in placed.values()})==24
 for u in stack['units']:
  t,v=placed[u['key']]
  assert (t['PosX'],t['PosY'],v['CustomName'])==(u['x'],u['y'],u['name'])
 for k in set(placed)&{'schofield','cox','reilly','casement','hood','forrest','wilson','union-engr','cs-engr'}:
  assert placed[k][1]['ID']==next(u['ID'] for key,(t,u) in native(M/'Maps/HSN - Columbia Field Trial - Union.sav')[1].items() if key==k)
 assert placed['wagons'][1]['NoCapture'] and placed['wagons'][1]['SoftDamage']==0
 assert (placed['wagons'][0]['PosX'],placed['wagons'][0]['PosY'])==start
 assert tiles[end[0]*H+end[1]]['Type']=='Road' and tiles[end[0]*H+end[1]]['CityName']=='Toward Franklin'
 assert all(t['Name']==G[t['native_x'],t['native_y']]['art'] for t in tiles)
 print('PASS',p.stem,'actual objectives, draft-free saves, placed formation identities and inherited unit IDs')
for k in ('roadmask','railmask','creekmask'):
 count=0
 for p,c in G.items():
  for i,q in enumerate(near(p)):
   if not c[k]&(1<<i):continue
   assert q in G and G[q][k]&(1<<((i+3)%6)) 
   count+=1
 print('PASS',count//2,k,'symmetric joins')
def road_distance(block=None):
 queue=collections.deque([(start,0)]); seen={start,block}
 while queue:
  p,n=queue.popleft()
  if p==end:return n
  for i,q in enumerate(near(p)):
   if G[p]['roadmask']&(1<<i) and q not in seen:
    seen.add(q);queue.append((q,n+1))
 return None
n=road_distance()
assert n==24 and road_distance((15,21)) is None
print('PASS wagon-to-relay pike continuity at',n,'road steps; cutting South Approach breaks that road graph (not an off-road movement restriction)')
for name in {c['art'] for c in G.values()}:
 with Image.open(M/'Graphics/Tiles/Summer'/f'{name}.png') as art: assert art.size==(144,144) and art.mode=='RGBA'
print('PASS 1,020 registered Spring Hill sprites')
