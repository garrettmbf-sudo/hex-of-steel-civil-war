"""Two local seams from the December continuity audit, no gameplay changes.

Inputs: an assembled 0.6.25 Landscape through Route Repairs, output ZIP.
X/Y below are coordinates in the north-up atlas, not new map hexes.
"""
import io, math, sys
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED
from PIL import Image, ImageDraw

root,target=map(Path,sys.argv[1:])
S=95.262794/95.333336
P='The-Gates-of-Georgia-Ground/Landscape/'
files={}
def center(i):
 x,y=divmod(i,67)
 return 224+110*(y+.5*(x%2==0)),224+95.262794*x
def load(i,st):
 p=root/'Crossings'/f'{i}-{st}.png'
 if p.exists():
  return Image.open(p).convert('RGB').transpose(Image.Transpose.ROTATE_270)
 x,y=center(i);l,t=int(x)-68,int(y)-68
 a=Image.new('RGB',(136,136))
 for k in range(t//512,(t+135)//512+1):
  b=Image.open(root/f'ground-{k:02d}.jpg').convert('RGB')
  u,v=max(t,k*512),min(t+136,(k+1)*512)
  a.paste(b.crop((l,u-k*512,l+136,v-k*512)),(0,u-t))
 return a.transform((264,264),Image.Transform.EXTENT,(x-66-l,y-66*S-t,x+66-l,y+66*S-t),Image.Resampling.BICUBIC)
def save(i,st,a):
 stream=io.BytesIO()
 a.transpose(Image.Transpose.ROTATE_90).save(stream,'PNG',optimize=True)
 assert len(stream.getvalue())<=262144
 files[P+f'Crossings/{i}-{st}.png']=stream.getvalue()
def fit(i,seq):
 x,y=center(i)
 return [((u-x)*2+132,(v-y)*2/S+132) for u,v in seq]
# The roads are already joined in both saved boards, with no bridge state.
# Here the only interruption is ink over a minor creek; a low stone-washed
# road surface visually carries the existing road across.
for i in (6017,6084):
 a=load(i,'road');d=ImageDraw.Draw(a)
 path=fit(i,[(6216.8,8740),(6216.8,8748),(6216.9,8755),(6216.9,8760)])
 for w,c in [(14,(111,87,59)),(10,(164,137,103)),(6,(189,157,121)),(3,(207,173,132))]:
  d.line(path,fill=c,width=w,joint='curve')
 save(i,'road',a)
# The raster deck stopped two pixels from its south approach. Align the
# railheads/ties while keeping the same end of the span and the channel.
# Closed art is byte-identical and never receives a connector.
for st in ('open','untracked'):
 i=4457;a=load(i,st);d=ImageDraw.Draw(a)
 route=fit(i,[(4090,6532),(4083.7,6537),(4077.7,6541),(4075.6,6545),(4075.8,6554)])
 d.line(route,fill=(60,49,37),width=12,joint='curve')
 d.line(route,fill=(168,126,79),width=8,joint='curve')
 for j in range(1,len(route)):
  a0,b0=route[j-1:j+1];dx,dy=b0[0]-a0[0],b0[1]-a0[1];n=math.hypot(dx,dy)
  for t in (.25,.67):
   x,y=a0[0]+t*dx,a0[1]+t*dy;u,v=-4*dy/n,4*dx/n
   d.line((x-u,y-v,x+u,y+v),fill=(107,81,59),width=2)
 if st=='open':
  for side in (-2.5,2.5):
   rail=[]
   for j,(x,y) in enumerate(route):
    a0,b0=route[max(0,j-1)],route[min(len(route)-1,j+1)]
    dx,dy=b0[0]-a0[0],b0[1]-a0[1];n=math.hypot(dx,dy)
    rail.append((x-side*dy/n,y+side*dx/n))
   d.line(rail,fill=(48,37,28),width=2,joint='curve')
 save(i,st,a)
# Keep the adjoining dry rail facing the same centerline. This plate
# terminates a few pixels beyond the bridge mask and never spans water by itself.
i=4524
a=load(i,'detail');d=ImageDraw.Draw(a)
route=fit(i,[(4075.5,6545.6),(4075.9,6552),(4076.2,6559),(4077.4,6567)])
d.line(route,fill=(129,99,63),width=14,joint='curve')
for shift in (-2.6,2.6):
 d.line([(x+shift,y) for x,y in route],fill=(59,46,34),width=2,joint='curve')
for b,c in zip(route,route[1:]):
 for q in (.17,.56,.93):
  x=b[0]*(1-q)+c[0]*q;y=b[1]*(1-q)+c[1]*q
  d.line((x-5,y,x+5,y),fill=(81,60,44),width=2)
save(i,'detail',a)
index=(root/'close-detail.txt').read_text().splitlines()
files[P+'close-detail.txt']=('\n'.join(map(str,sorted(set(map(int,index))|{i})))+'\n').encode()
with ZipFile(target,'w') as z:
 for k,v in sorted(files.items()):
  z.writestr(ZipInfo(k,(2026,12,8,0,0,0)),v,ZIP_DEFLATED,compresslevel=7)
with ZipFile(target) as z:
 assert z.testzip() is None and {k:z.read(k) for k in z.namelist()}==files
