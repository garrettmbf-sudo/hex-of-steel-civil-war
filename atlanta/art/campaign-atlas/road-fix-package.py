"""Create a drop-in art delta and verify continuity inputs and protected state assets."""
from pathlib import Path
import json,sys,hashlib
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
from PIL import Image
import numpy as np
old,new,route,sidecar,out=map(Path,sys.argv[1:])
plan=json.loads(sidecar.read_text()); graph=json.loads(route.read_text())
ferries={int(k) for k in plan['crossings']}
wanted=set();ap=set()
for line in plan['corridors']:
 for i,j in zip(line['cells'],line['cells'][1:]):
  if i in ferries:ap.add((i,j))
  elif j in ferries:ap.add((j,i))
  else:wanted.add(tuple(sorted((i,j))))
gap={tuple(sorted(e)) for e in zip(plan['paintOnly'],plan['paintOnly'][1:])}
assert len(wanted)==24 and len(gap)==2 and len(ap)==6
assert wanted|gap<=set(map(tuple,graph['road_edge_ids']))
assert ap==set(map(tuple,graph['ferry_approaches']))
print('PASS: All 24 authored dry approach links, six ferry-bank stubs, and both Dug Gap visual links.')
oldfiles={p.relative_to(old):p for p in old.rglob('*') if p.is_file()}
newfiles={p.relative_to(new):p for p in new.rglob('*') if p.is_file()}
assert oldfiles.keys()==newfiles.keys(),(oldfiles.keys()-newfiles.keys(),newfiles.keys()-oldfiles.keys())
assert all((old/n).read_bytes()==(new/n).read_bytes() for n in ['layout.txt','rails.txt','waterways.txt','towns.txt','close-detail.txt'])
delta={}
for path,p in newfiles.items():
 raw=p.read_bytes()
 if raw==oldfiles[path].read_bytes():continue
 with Image.open(p) as a,Image.open(oldfiles[path]) as b:
  assert a.size==b.size
 assert len(raw)<(256*1024 if p.suffix=='.png' else 4*1024*1024)
 delta['The-Gates-of-Georgia-Ground/Landscape/'+path.as_posix()]=raw
for i in sorted(ferries):
 f=lambda state:Image.open(new/'Crossings'/f'{i}-{state}.png').convert('RGB')
 o,c=(np.asarray(f(n),dtype='int16') for n in ('open','closed'))
 # The image produced by the closed renderer is the shared land/water
 # plate and must differ appreciably in the middle where no deck is drawn.
 diff=np.abs(o-c).max(axis=2)
 assert (diff[72:192,72:192]>30).sum()>90,(i,'missing deck difference')
 print(i,'open and closed verified,',int((diff[72:192,72:192]>30).sum()),'changed central pixels')
assert sum(n.endswith('.jpg') for n in delta)==6
assert all(n.endswith(('.jpg','.png')) for n in delta)
buckets=[{},{}];sizes=[0,0]
for key,data in sorted(delta.items(),key=lambda t:-len(t[1])):
 i=sizes.index(min(sizes));buckets[i][key]=data;sizes[i]+=len(data)
joined={}
for i,bucket in enumerate(buckets,1):
 path=out.with_name(out.stem+f'-{i}-of-2.zip')
 with ZipFile(path,'w') as z:
  for n,v in sorted(bucket.items()):
   z.writestr(ZipInfo(n,(2026,12,8,0,0,0)),v,ZIP_DEFLATED,compresslevel=7)
 with ZipFile(path) as z:
  assert z.testzip() is None
  for n in z.namelist():
   assert n not in joined;joined[n]=z.read(n)
 print(path.name, 'SHA-256:',hashlib.sha256(path.read_bytes()).hexdigest())
assert joined==delta
print(len(delta),'visual files only. No maps, gameplay, index files or runtime libraries changed.')
