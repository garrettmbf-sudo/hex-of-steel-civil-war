"""Build complete, non-overlapping atlas parts which can be installed over any older Ground pack."""
import json,sys,hashlib,re
from pathlib import Path
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
from PIL import Image
land,root,dll,core=map(Path,sys.argv[1:]);dist=root/'dist';dist.mkdir(parents=True,exist_ok=True)
prefix='The-Gates-of-Georgia-Ground/'
assert (land/'layout.txt').read_bytes()==Path('atl-water-dev/prior-art/layout.txt').read_bytes()
rail=(land/'rails.txt').read_bytes()
assert rail==Path('atl-water-dev/prior-art/rails.txt').read_bytes() and len(rail.strip())==8040
assert set(map(int,(land/'waterways.txt').read_text().split()))=={2505,2571,2770,4315,4457,4517,5546,5613,5747,6014}
allart={}
for p in sorted(land.rglob('*')):
 if not p.is_file():continue
 data=p.read_bytes()
 if p.suffix=='.jpg':
  n=int(p.stem.split('-')[-1])
  with Image.open(p) as im:assert im.size==(7763,min(512,11785-512*n))
  assert len(data)<4*1024*1024
 if p.suffix=='.png':
  with Image.open(p) as im:assert im.size==(264,264)
  assert len(data)<256*1024,(p,len(data))
 allart[prefix+'Landscape/'+p.relative_to(land).as_posix()]=data
assert sum('-ground-' in '-'+k.rsplit('/',1)[-1] for k in allart)==24
manifest={'modName':'The Gates of Georgia - Painted Ground','modVersion':'0.6.25','modAuthor':'A Nation Asunder','supportedGameVersion':'8.5.2+','dependencies':'None','modDescription':'Campaign Atlas: registered rivers, roads, rail, worked landscapes and local detail. Art only.'}
allart[prefix+'Manifest.json']=(json.dumps(manifest,indent=2)+'\n').encode()
allart[prefix+'Libraries/Gates.Ground.dll']=dll.read_bytes()
files=set(p.name for p in (land/'Crossings').glob('*.png'))
for key in ('towns','close-detail'):
 listed=(land/(key+'.txt')).read_text().split()
 suffix='-town.png' if key=='towns' else '-detail.png'
 assert {n+suffix for n in listed}=={n for n in files if n.endswith(suffix)}
for i in (2505,2571,2770,4315,4457,4517,5546,5613,5747,6014):
 states=['open','closed']+(['untracked'] if i in (2505,4457,6014) else [])
 # Every file physically named for each modeled state must differ.
 values=[(land/'Crossings'/f'{i}-{state}.png').read_bytes() for state in states]
 assert len(set(values))==len(states),(i,states)
with ZipFile(core) as z:assert z.testzip() is None and sum(n.endswith('.sav') for n in z.namelist())==2
bins=[{} for i in range(5)]; totals=[0]*5
for key,val in sorted(allart.items(),key=lambda kv:-len(kv[1])):
 i=totals.index(min(totals));bins[i][key]=val;totals[i]+=len(val)
recombined={}
for i,files in enumerate(bins,1):
 zpath=dist/f'Atlanta-0.6.25-Campaign-Atlas-{i}-of-5.zip'
 with ZipFile(zpath,'w') as z:
  for n,data in sorted(files.items()):
   z.writestr(ZipInfo(n,(2026,12,8,0,0,0)),data,ZIP_DEFLATED,compresslevel=7)
 with ZipFile(zpath) as z:
  assert z.testzip() is None
  for n in z.namelist():
   assert n not in recombined;recombined[n]=z.read(n)
 print(zpath.name, zpath.stat().st_size, hashlib.sha256(zpath.read_bytes()).hexdigest())
assert allart==recombined
print('24 ground bands, ten registered crossing state groups, unchanged layout and rail register.')
print(f'{len(files)} (last part) / {len(allart)} total files; 132px standard ground, 264px detail sprites.')
print('Unmodified core (0.6.24) SHA-256:',hashlib.sha256(core.read_bytes()).hexdigest())
print('No live Steam capture or gameplay test.')
