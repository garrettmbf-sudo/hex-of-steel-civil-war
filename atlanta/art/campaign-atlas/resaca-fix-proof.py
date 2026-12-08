"""Proof of a graphics fix, with the actual bridge-state textures composited."""
from pathlib import Path
import math,sys,json,hashlib
from PIL import Image,ImageDraw,ImageFont
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
old,new,oldroute,newroute,report=map(Path,sys.argv[1:])
a,b=(json.loads(p.read_text()) for p in (oldroute,newroute))
edges=lambda d:set(map(tuple,d['road_edge_ids']))
assert edges(a)-edges(b)=={(2437,2505),(2504,2505)} and not(edges(b)-edges(a))
assert a['rail']==b['rail'] and a['ferry_approaches']==b['ferry_approaches']
assert {(2436,2437),(2436,2504),(2504,2571),(2571,2572),(2572,2640)}<=edges(b)
print('PASS: Two paint-only connections into Resaca rail bridge removed. Depot and wagon approaches remain connected; rail and ferry paths unchanged.')
m='The-Gates-of-Georgia-Ground/Landscape/'
files={}
roots=lambda p:{x.relative_to(p) for x in p.rglob('*') if x.is_file()}
assert roots(old)==roots(new)
for k in sorted(roots(new)):
 raw=(new/k).read_bytes()
 if raw==(old/k).read_bytes():continue
 if k.suffix=='.png':
  assert k.name.split('-')[0] in {'2302','2303','2367','2370','2436','2437','2438','2503','2504','2505','2506','2569','2570','2571','2572','2573','2640'},k
 elif k.suffix=='.jpg':assert k.name=='ground-07.jpg'
 else:raise ValueError(k)
 with Image.open(new/k) as t,Image.open(old/k) as v:assert t.size==v.size
 files[m+k.as_posix()]=raw
for i in [2505,2571]:
 p=new/'Crossings'
 states=['open','closed']+(['untracked'] if i==2505 else [])
 assert len({(p/f'{i}-{st}.png').read_bytes() for st in states})==len(states)
zipname=report.parent/'dist/Atlanta-0.6.25-Resaca-Road-Fix.zip'
with ZipFile(zipname,'w') as z:
 for k,v in sorted(files.items()):z.writestr(ZipInfo(k,(2026,12,8,0,0,0)),v,ZIP_DEFLATED,compresslevel=8)
with ZipFile(zipname) as z:assert z.testzip() is None and {n:z.read(n) for n in z.namelist()}==files
print(len(files),'local assets, separate bridge-state art intact, no scenario/runtime/index changes.')
print('SHA-256:',hashlib.sha256(zipname.read_bytes()).hexdigest())
def crop(root):
 l,t,r,bb=(2755,3540,3265,3950);im=Image.new('RGB',(r-l,bb-t))
 for k in (6,7):
  a,b=max(t,k*512),min(bb,(k+1)*512)
  if a<b:im.paste(Image.open(root/f'ground-{k:02d}.jpg').crop((l,a-k*512,r,b-k*512)),(0,a-t))
 mask=Image.new('L',(132,132));ImageDraw.Draw(mask).polygon([(66,10),(123,37),(123,95),(66,122),(9,95),(9,37)],fill=255)
 for i in [2437,2438,2504,2505,2506,2571,2572]:
  st='open' if i in [2505,2571] else 'town'
  file=root/'Crossings'/f'{i}-{st}.png'
  if not file.exists():continue
  x,y=divmod(i,67);u,v=224+110*(y+.5*(x%2==0)),224+110*math.sqrt(.75)*x
  a=Image.open(file).transpose(Image.Transpose.ROTATE_270).resize((132,132),Image.Resampling.LANCZOS)
  im.paste(a,(round(u-l-66),round(v-t-66)),mask)
 return im
sheet=Image.new('RGB',(1050,501),'#292419');d=ImageDraw.Draw(sheet)
font=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',n)
d.text((12,8),'RESACA 1864 · ROAD AND RAIL APPROACHES',font=font(21),fill='#f2e7c7')
for j,(title,root) in enumerate([('Before: road artwork loops back from the rail approach',old),('After: wagon road, depot spur, and separate rail crossing',new)]):
 x=10+j*520;d.text((x,42),title,font=font(14),fill='#dfcca4');sheet.paste(crop(root),(x,66))
d.text((12,481),'Matched offline render, both bridges shown open. Playable crossings and terrain rules are unchanged.',font=font(13),fill='#dfcca4')
sheet.save(report/'resaca-loop-before-after.jpg',quality=92,optimize=True)
