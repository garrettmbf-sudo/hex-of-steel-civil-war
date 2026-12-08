"""Finish the two aquatic overlay slots; never alter the native crossing state."""
from pathlib import Path
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
from io import BytesIO
import sys,json,hashlib,random,math
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image,ImageDraw
base,wet,stock,out=map(Path,sys.argv[1:5])
prefix='The-Gates-of-Georgia/'
wm=prefix+'Landscape/Works/'
tm=prefix+'Graphics/Tiles/Summer/'
def rgba(im):
 b=BytesIO(); im.save(b,format='PNG',optimize=True);return b.getvalue()
read=lambda path:np.asarray(Image.open(path).convert('RGB'),dtype='int16')
opened=read(wet/'2770-open.png');closed=read(wet/'2770-closed.png')
gap=abs(opened-closed).max(axis=2)
# State plates share a substrate; their only difference is the deck.
# Keep the native atlas orientation and renderer footprint.
pont=Image.fromarray(np.uint8(np.dstack([opened,np.clip(gap*18,0,255)])),'RGBA').resize((512,512),Image.Resampling.LANCZOS)
p=np.asarray(pont).copy()
# Same flat-top hex as the shipped ground renderer; never overdraw neighbors.
y,x=np.mgrid[:512,:512]; dx=abs(x+.5-256)/(512/6.12);dy=abs(y+.5-256)/(512/6.12)
inside=(dy<=2.65)&(dx<=3.06*(1-.5*dy/2.65))
p[(p[...,3]<5)|~inside]=0
pont=Image.fromarray(p,'RGBA')
# Roswell gravel: taper the wet margins and let the engraved shoal break up.
# Old endpoints intentionally retained so no travel corridor is invented.
size=512
pts=[(106,333),(170,305),(216,276),(265,253),(317,230),(373,195),(405,173)]
yy,xx=np.mgrid[:512,:512]; dist=np.full_like(xx,1e6,dtype=float);prog=np.zeros_like(dist);total=0
for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
 dx,dy=x1-x0,y1-y0; ln=math.hypot(dx,dy);u=np.clip(((xx-x0)*dx+(yy-y0)*dy)/ln**2,0,1)
 r=(xx-x0-u*dx)**2+(yy-y0-u*dy)**2
 where=r<dist;dist[where]=r[where];prog[where]=(total+u*ln)[where];total+=ln
dist=np.sqrt(dist)
rng=np.random.default_rng(5148)
r=gaussian_filter(rng.normal(0,1,dist.shape),2.4)*11
tip=np.clip(np.minimum(prog,total-prog)/11,0,1)
shore=np.exp(-(dist/(22+r))**2)*tip
bar=np.exp(-(dist/(9+r*.48))**2)*tip
rgb=np.zeros((512,512,3));rgb[:]=[109,144,137];rgb+=bar[...,None]*np.array([49,17,-25])+r[...,None]*4
alpha=np.clip(shore*.42+bar*.41,0,1)
pixels=np.uint8(np.clip(np.dstack((rgb,255*alpha)),0,255));pixels[pixels[...,3]<2]=0
ford=Image.fromarray(pixels,'RGBA')
layer=Image.new('RGBA',ford.size);d=ImageDraw.Draw(layer);rr=random.Random(5148)
for k in range(175):
 j=rr.randrange(len(pts)-1);(x,y),(a,b)=pts[j:j+2];u=rr.random();x+=u*(a-x)+rr.gauss(0,3);y+=u*(b-y)+rr.gauss(0,6)
 if k%9==0:
  d.line((x-3,y+2,x+5,y),fill=(188,204,183,125),width=1)
 else:
  h=rr.uniform(.55,2.35); tone=rr.randrange(18)
  d.ellipse((x-h,y-h*.52,x+h,y+h*.58),fill=(163+tone,151+tone,118+tone,rr.randrange(65,175)))
ford.alpha_composite(layer)
fallback=Image.open(stock/'GOG Water.png').convert('RGBA').resize((512,512),Image.Resampling.LANCZOS)
fallback.alpha_composite(ford)
with ZipFile(base) as z:
 assert z.testzip() is None
 before={k:z.read(k) for k in z.namelist()}
after=before.copy()
mf=prefix+'Manifest.json'
m=json.loads(after[mf]);assert m['modVersion']=='0.6.22';m['modVersion']='0.6.23'
m['modDescription']='The Gates of Georgia: 1864, with Rocky Face menu, Field Command, Waterways, and refreshed earthworks and ford art.'
after[mf]=(json.dumps(m,indent=2)+'\n').encode()
for name,im in [('2770',pont),('5148',ford)]:
 data=rgba(im);assert im.size==(512,512) and 2000<len(data)<256*1024 and im.mode=='RGBA'
 a=np.asarray(im)[...,3];coverage=(a>8).mean();assert 0.012<coverage<0.26, (name,coverage)
 after[wm+name+'.png']=data
 print(name, len(data), f'{coverage:.1%} alpha footprint', hashlib.sha256(data).hexdigest())
after[tm+'GOG Roswell Shallow Ford.png']=rgba(fallback)
assert {k for k in before.keys()|after.keys() if before.get(k)!=after.get(k)}=={mf,wm+'2770.png',wm+'5148.png',tm+'GOG Roswell Shallow Ford.png'}
with ZipFile(out,'w') as z:
 for k,v in sorted(after.items()):z.writestr(ZipInfo(k,(2026,12,8,0,0,0)),v,ZIP_DEFLATED,compresslevel=8)
with ZipFile(out) as z:assert z.testzip() is None and {k:z.read(k) for k in z.namelist()}==after
print('Core ZIP SHA-256:',hashlib.sha256(out.read_bytes()).hexdigest())
print('Only three art files and the manifest differ from 0.6.22. DLC/state art and all gameplay files unchanged.')
