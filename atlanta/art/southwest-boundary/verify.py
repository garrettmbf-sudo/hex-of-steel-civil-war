"""Inert acceptance check: maps remain registered and playable starts intact."""
from collections import deque
from pathlib import Path
from zipfile import ZipFile
import json, sys,zlib
sys.path.insert(0,sys.argv[3])
from nrbf import Document
cut=lambda x,y:x>=90 and y<min(27,5+2*(x-90))
ids={i for i in range(8040) if cut(*divmod(i,67))}
tilefields=lambda d:{i:d.objects[r.ident]['fields'] for i,r in enumerate(d.deref(d.objects[4]['fields']['<TilesTable>k__BackingField']))}
def field(d,data,k):return d.deref(data['<'+k+'>k__BackingField'])
with ZipFile(sys.argv[1]) as old,ZipFile(sys.argv[2]) as new:
 assert new.testzip() is None
 for k in old.namelist():
  if k.endswith('.sav'):
   a,b=(Document(zlib.decompress(z.read(k),-15)) for z in (old,new))
   A,B=map(tilefields,[a,b]);assert len(A)==len(B)==8040
   assert {i for i,r in B.items() if field(b,r,'Name')=='Outside Campaign Area'}==ids,'Wrong play area'
   for i in A:
    ak,bk=A[i],B[i];assert ak.keys()==bk.keys()
    def raw(v):return ('ref',v.ident) if hasattr(v,'ident') else v
    for f in ak:
     if i in ids and a.clean(f) in ('Name','Type','MPCost','Capturable'):continue
     assert raw(ak[f])==raw(bk[f]),(i,f)
    if i in ids:
     assert field(b,bk,'MPCost')==255 and field(b,bk,'Type')=='Mountain' and not field(b,bk,'Capturable')
     assert not any(field(a,ak,f) for f in ('CityName','IsVictoryPoint','Railroad','Bridge','GroundUnit','AirUnit','IsReinforcementTile','MoneyProductionPerTurn','Manpower'))
     assert field(a,ak,'Type') in ('Plain','Forest','Hill','River')
   print(k.rsplit('/',1)[-1],': 678 void hexes, 7,362 unchanged playable hexes; no objectives, units, roads, bridges, rail or depots removed.')
  elif k.endswith('Manifest.json') or k.endswith('/Gates.Arrivals.dll'):pass
  else:assert new.read(k)==old.read(k),k
b=json.loads(Path(sys.argv[4]).read_text())[0]['rows']
assert not {x['id'] for x in b if x['town'] or x['rail'] or x['bridge'] or x['type']=='Road'} & ids
lookup={x['town']:x['id'] for x in b if x['town']}
def route(src, dst, cut):
 q=deque([src]);seen={src:0}
 while q:
  i=q.popleft()
  if i==dst:return seen[i]
  for j in b[i]['links']:
   if j in cut or j in seen:continue
   if b[j]['type'] in ('Sea','River') and not b[j]['bridge']:continue
   seen[j]=seen[i]+1;q.append(j)
for city in ['Rome','Dalton','Resaca','Marietta','Decatur','Stone Mountain Station','East Point','Jonesborough','Lovejoy’s Station']:
 x,y=lookup['Atlanta'],lookup[city]
 before=route(x,y,set());after=route(x,y,ids)
 assert before is not None and before==after,(city,before,after)
 print('Atlanta —',city,': same shortest geographical route length',after)
