from pathlib import Path
from audit_hos_map import read_document,audit
from collections import Counter
import sys

def scalar(d, r):
 return {d.clean(k):d.deref(v) for k,v in d.deref(r)['fields'].items()}

def map_snapshot(p):
 m,tiles,objective,_=audit(p);d,_,_=read_document(p)
 placed={}
 native=next(scalar(d,o) for o in d.objects.values() if isinstance(o,dict) and o.get('class')=='Map')
 for i,o in enumerate(native['TilesTable']):
   tile=scalar(d,o)
   u=tile.get('GroundUnit')
   if not u:continue
   u=scalar(d,u)
   key=u['Name'].rsplit('[',1)[-1].rstrip(']')
   facing=u['FacingRotation']['fields']['value__']
   placed[key]=(i//native['SizeY'],i%native['SizeY'],facing,u['ID'],u['SoftDamage'],u['MaxHP'],u['Range'],u['FilterType'])
 return tiles,objective,placed
old=Path(sys.argv[1])
new=Path('Package/Hood-Strikes-North-Columbia/Maps')
for p in new.glob('*.sav'):
 t0,o0,u0=map_snapshot(old/p.name);t1,o1,u1=map_snapshot(p)
 assert len(t1)==1518 and len(u1)==19 and o1==o0
 assert u0.keys()==u1.keys()
 assert {k for k in u0 if u0[k][:2]!=u1[k][:2]}=={'reilly','johnson'}
 assert u1['reilly'][:3]==(25,26,3) and u1['henderson'][:3]==(26,26,3)
 assert u1['stevenson'][:3]==(22,28,2) and u1['johnson'][:3]==(23,28,2)
 for k in u0:assert u0[k][3:]==u1[k][3:],k
 for x,y in zip(t0,t1):
  changed={k for k in x if x[k]!=y[k]}
  assert changed<= {'GroundUnit'},(x,y,changed)
 print('PASS',p.stem,'serialized positions, facing, identical terrain/objective and checked stats')
