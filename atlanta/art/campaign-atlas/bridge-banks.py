"""Reconcile crossing banks to the established campaign geometry without moving a tile or route."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from functools import lru_cache
import sys,math,hashlib,json
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
import numpy as np
from scipy.ndimage import gaussian_filter,distance_transform_edt,binary_closing
current,old,ctl,out,hydro,geo,rails=map(Path,sys.argv[1:])
W,H,B=7763,11785,512
S=5.1*math.sqrt(.75)/4.42
sites={4457:'Etowah railroad'}
reg=json.loads(ctl.read_text())['bridges']
def center(i):
 a,b=divmod(i,67);return 224+110*(b+.5*(a%2==0)),224+110*math.sqrt(.75)*a
@lru_cache(maxsize=16)
def band(p,i):return Image.open(p/f'ground-{i:02d}.jpg').convert('RGB')
def read(p,l,t,r,b):
 a=Image.new('RGB',(r-l,b-t))
 for k in range(t//B,(b-1)//B+1):
  u,v=max(t,k*B),min(b,(k+1)*B);a.paste(band(p,k).crop((l,u-k*B,r,v-k*B)),(0,u-t))
 return a
def bandnow(k):return updated.get(k,band(current,k))
def crop(l,t,r,b):
 a=Image.new('RGB',(r-l,b-t))
 for k in range(t//B,(b-1)//B+1):
  u,v=max(t,k*B),min(b,(k+1)*B);a.paste(bandnow(k).crop((l,u-k*B,r,v-k*B)),(0,u-t))
 return a
def water(a):
 r,g,b=np.asarray(a,dtype='int16').transpose(2,0,1)
 return (g>r+9)&(b>r+7)
def png(a):
 from io import BytesIO
 b=BytesIO();a.save(b,'PNG',optimize=True);return b.getvalue()
updated={}; changeboxes={}; masks={}
for i in sites:
 x,y=center(i);l,t,r,b=round(x)-132,round(y)-122,round(x)+133,round(y)+123
 new0=np.asarray(crop(l,t,r,b),dtype='float32')
 # Narrow, legible bank-to-bank reach. Move the existing shore only
 # within the crossing reach, not the route or either registered bank.
 g=json.loads(geo.read_text());origin=np.array(g['origin']);step=np.array([g['metres_per_pixel'],-g['metres_per_pixel']])
 curves=[(np.array(q)-origin)/step for n,q in json.loads(hydro.read_text())['hydrography_m'] if n=='Etowah River']
 bridge=np.array(json.loads(rails.read_text())[str(i)])
 target=min(bridge,key=lambda q:abs(q[1]-y))
 channel=min(curves,key=lambda q:np.min(np.linalg.norm(q-(x,y),axis=1)))
 original=min(channel,key=lambda q:np.linalg.norm(q-(x,y)))
 # Shift the short portion under the rail crossing and taper to the
 # original trace at both ends. Remove the old water stroke first.
 dist=np.linalg.norm(channel-original,axis=1)
 fade=np.exp(-(dist/43)**2)*np.clip((78-dist)/20,0,1)
 newtrail=channel+(target-original)*fade[:,None]
 def ink(points,width):
  a=Image.new('L',(r-l,b-t));dr=ImageDraw.Draw(a)
  dr.line([(u-l,v-t) for u,v in points],fill=255,width=width,joint='curve')
  return np.asarray(a)>0
 oldmask=ink(channel,41)&water(new0)
 # Propagate adjacent dry terrain only to the stroke being replaced.
 look=distance_transform_edt(oldmask,return_distances=False,return_indices=True)
 fill=gaussian_filter(new0[look[0],look[1]],(1.6,1.6,0))
 yy,xx=np.mgrid[t:b,l:r];dist0=np.hypot(xx-original[0],yy-original[1])
 a0=np.asarray(oldmask,dtype='float32')*np.clip((82-dist0)/14,0,1)
 a0=np.clip(gaussian_filter(a0,.9)*1.15,0,1)
 new0=new0*(1-a0[...,None])+fill*a0[...,None]
 a1=gaussian_filter(ink(newtrail,30).astype('float32'),1.25)*np.clip((90-dist0)/20,0,1)
 shade=2*np.sin(xx/8+yy/29)+np.cos(xx/15-yy/31)
 tone=np.array([69,110,103])+shade[...,None]
 out0=new0*(1-a1[...,None])+tone*a1[...,None]
 stamped=Image.fromarray(np.uint8(np.clip(out0,0,255)))
 for k in range(t//B,(b-1)//B+1):
  if k not in updated:updated[k]=band(current,k).copy()
  u,v=max(t,k*B),min(b,(k+1)*B)
  updated[k].paste(stamped.crop((0,u-t,r-l,v-t)),(l,u-k*B))
 changeboxes[i]=(l,t,r,b)
def window(i):
 x,y=center(i);l,t,r,b=math.floor(x-68),math.floor(y-68*S),math.ceil(x+68),math.ceil(y+68*S)
 return crop(l,t,r,b).transform((264,264),Image.Transform.EXTENT,(x-66-l,y-66*S-t,x+66-l,y+66*S-t),Image.Resampling.BICUBIC)
def load(p,i,st):return Image.open(p/'Crossings'/f'{i}-{st}.png').convert('RGB').transpose(Image.Transpose.ROTATE_270)
payload={}
prefix='The-Gates-of-Georgia-Ground/Landscape/'
for k,a in updated.items():
 from io import BytesIO
 g=BytesIO();a.save(g,'JPEG',quality=90,subsampling=0,optimize=True)
 payload[prefix+f'ground-{k:02d}.jpg']=g.getvalue()
for i,name in sites.items():
 bg=window(i);oldclosed=np.asarray(load(old,i,'closed'),dtype='int16')
 # Restore the authored deck pixels over the painted reach, rather than
 # recreating a bridge with averaged endpoints. All three states share banks.
 pics={'closed':bg}
 for state in ['open']+(['untracked'] if reg[str(i)]['rail'] else []):
  prior=load(old,i,state)
  diff=np.abs(np.asarray(prior,dtype='int16')-oldclosed).max(axis=2)
  wet=water(bg)
  cx,cy=center(i)
  route=json.loads(rails.read_text())[str(i)]
  scale=lambda p:((p[0]-cx)*2+132,(p[1]-cy)*2/S+132)
  line=[scale(p) for p in route]
  art=Image.new('RGBA',(264,264));draw=ImageDraw.Draw(art)
  draw.line(line,fill=(61,48,37,255),width=11,joint='curve')
  draw.line(line,fill=(171,129,78,255),width=7,joint='curve')
  for a0,b0 in zip(line,line[1:]):
   dx,dy=b0[0]-a0[0],b0[1]-a0[1];ll=max(.1,math.hypot(dx,dy))
   for j in range(2,round(ll),8):
    x0,y0=a0[0]+dx*j/ll,a0[1]+dy*j/ll
    draw.line((x0-4*dy/ll,y0+4*dx/ll,x0+4*dy/ll,y0-4*dx/ll),fill=(95,65,44,255),width=2)
  if state=='open':
   for shift in (-2.6,2.6):
    displaced=[]
    for j,(u,v) in enumerate(line):
     a0,b0=line[max(0,j-1)],line[min(len(line)-1,j+1)]
     dx,dy=b0[0]-a0[0],b0[1]-a0[1];ll=max(.1,math.hypot(dx,dy))
     displaced.append((u-shift*dy/ll,v+shift*dx/ll))
    draw.line(displaced,fill=(41,35,34,255),width=2,joint='curve')
  # Wet deck and short approaches carry right out to the registered dry
  # rail sockets; rail-cut mode leaves a deck with the rails removed.
  alpha=np.asarray(art.getchannel('A'),dtype='float32')
  margin=np.clip((57-distance_transform_edt(~wet))/13,0,1)
  art.putalpha(Image.fromarray(np.uint8(alpha*margin)))
  pics[state]=Image.alpha_composite(bg.convert('RGBA'),art).convert('RGB')
  shared=int(((alpha>30)&wet).sum())
  assert shared>150,(i,state,shared)
  print(i,name,state,shared,'span pixels over the channel')
 for state,a in pics.items():
  p=prefix+f'Crossings/{i}-{state}.png'
  payload[p]=png(a.transpose(Image.Transpose.ROTATE_90))
  assert len(payload[p])<256*1024
# Neighboring high-detail terrain uses the same revised bank pixels.
# Preserve old buildings/road details on land; replace its water only.
for p in (current/'Crossings').glob('*.png'):
 i=int(p.name.split('-')[0]);x,y=center(i)
 if i in sites or not p.stem.endswith(('-road','-detail','-town')):continue
 if min(math.dist((x,y),center(a)) for a in sites)>180:continue
 a=window(i); oldplate=load(current,i,p.stem.split('-')[-1])
 w0=water(a); w1=water(oldplate)
 if int((w0^w1).sum())<75:continue
 blend=np.uint8(np.clip(gaussian_filter((w0|w1).astype('float32'),1.0)*255,0,255))
 p2=Image.composite(a,oldplate,Image.fromarray(blend))
 payload[prefix+'Crossings/'+p.name]=png(p2.transpose(Image.Transpose.ROTATE_90))
assert all('/Landscape/' in k and k.endswith(('.png','.jpg')) for k in payload)
dist=out/'dist/Atlanta-0.6.25-Bridge-Banks-Fix.zip'
with ZipFile(dist,'w') as z:
 for n,raw in sorted(payload.items()):z.writestr(ZipInfo(n,(2026,12,8,0,0,0)),raw,ZIP_DEFLATED,compresslevel=7)
with ZipFile(dist) as z:assert z.testzip() is None and {k:z.read(k) for k in z.namelist()}==payload
print(len(payload),'art files, checksum',hashlib.sha256(dist.read_bytes()).hexdigest())
mask=Image.new('L',(132,132));ImageDraw.Draw(mask).polygon([(66,10),(123,37),(123,95),(66,122),(9,95),(9,37)],fill=255)
from io import BytesIO
def sample(i,new,mode):
 x,y=map(round,center(i));l,t,r,b=x-166,y-94,x+166,y+94
 im=crop(l,t,r,b) if new else read(current,l,t,r,b)
 name=prefix+f'Crossings/{i}-{mode}.png'
 a=Image.open(BytesIO(payload[name])).transpose(Image.Transpose.ROTATE_270) if new else load(current,i,mode)
 im.paste(a.resize((132,132),Image.Resampling.LANCZOS),(x-l-66,y-t-66),mask)
 return im
font=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',n)
sheet=Image.new('RGB',(1050,283),'#28241d');d=ImageDraw.Draw(sheet)
d.text((18,12),'ATLANTA · ETOWAH RAILROAD CROSSING',font=font(22),fill='#f5e8c7')
for j,(i,n) in enumerate(sites.items()):
 y=49+j*226
 d.text((17,y),n,font=font(17),fill='#f5e8c7')
 for k,(new,st,caption) in enumerate([(False,'open','Before'),(True,'open','Repaired open'),(True,'closed','Repaired closed')]):
  x=15+k*345
  d.text((x,y+24),caption,font=font(12),fill='#d7c5a3')
  sheet.paste(sample(i,new,st),(x,y+41))
sheet.save(out/'release/bridge-banks-before-after.jpg',quality=91,optimize=True)
