"""Offline, north-up Atlanta atlas art repair; not a scenario editor.

Inputs: composed Landscape before the Etowah patch, existing registered routes,
bridge register, previous river audit CSV, output folder. Apply after Etowah.
Local art controls below are 2,000-yard graphic generalizations, not surveyed
coordinates. Keep transport hexes, dry sockets and water classifications fixed.
"""
import csv, io, json, math, sys, hashlib
from functools import lru_cache
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import distance_transform_edt, gaussian_filter, binary_closing

root,routes,control,audit,out=map(Path,sys.argv[1:])
S=5.1*math.sqrt(.75)/4.42
reg=json.loads(control.read_text())['bridges']
graph=json.loads(routes.read_text())
road=graph["road"]
revised={}
prefix='The-Gates-of-Georgia-Ground/Landscape/'
payload={}
updated={}
spec={
 # x,y are in 440×335 north-up windows centered on the registered tile.
 2770:('Lay’s Ferry',[(275,67),(269,110),(245,150),(244,177),(256,216),(275,257)],
       [(168,233),(168,222),(173,202),(185,175),(205,152),(246,114),(269,106),(286,116),(314,137),(336,146),(368,149)],
       [(168,233),(168,222),(175,202),(188,178),(212,160),(245,151),(270,145),(290,141),(313,140),(336,146),(368,149)]),
 4315:('Milam’s Bridge',[(178,72),(197,108),(207,145),(204,171),(197,198),(170,249),(165,263)],
       [(74,154),(114,143),(149,154),(120,187),(119,202),(139,242),(156,250),(185,227),(197,186),(216,172),(238,181),(266,214),(272,260)],
       [(74,154),(114,143),(149,154),(131,176),(126,191),(139,204),(161,203),(186,188),(210,174),(225,174),(241,184),(266,214),(272,260)]),
 4517:('Gillem’s Bridge',[(270,72),(246,89),(238,115),(224,150),(212,169),(194,194),(176,232),(164,262)],
       [(213,60),(210,78),(211,106),(207,139),(191,159),(166,185),(170,209),(168,235),(193,246),(223,243),(248,239),(273,196),(283,178),(309,189),(336,225)],
       [(213,60),(210,78),(207,107),(193,138),(170,157),(161,174),(176,174),(203,178),(224,184),(243,187),(261,181),(276,177),(287,180),(309,189),(336,225)]),
 5613:('Power’s Ferry',[(110,167),(162,169),(194,165),(221,167),(253,174),(288,172),(330,167)],None,None),
 5747:('Pace’s Ferry',[(110,167),(160,173),(194,171),(225,166),(260,164),(289,171),(330,167)],None,None),
}
def center(i):
 a,b=divmod(i,67);return 224+110*(b+.5*(a%2==0)),224+110*math.sqrt(.75)*a
@lru_cache(maxsize=20)
def band(k):return Image.open(root/f'ground-{k:02d}.jpg').convert('RGB')
def crop(l,t,r,b,new=True):
 a=Image.new('RGB',(r-l,b-t))
 for k in range(max(0,t//512),min(24,(b-1)//512+1)):
  u,v=max(t,k*512),min(b,(k+1)*512)
  a.paste((updated[k] if new and k in updated else band(k)).crop((l,u-k*512,r,v-k*512)),(0,u-t))
 return a
def put(a,l,t):
 for k in range(t//512,(t+a.height-1)//512+1):
  if k not in updated:updated[k]=band(k).copy()
  u,v=max(t,k*512),min(t+a.height,(k+1)*512)
  updated[k].paste(a.crop((0,u-t,a.width,v-t)),(l,u-k*512))
def smooth(p):
 p=np.array(p); t=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
 return PchipInterpolator(t,p)(np.linspace(0,t[-1],max(3,int(t[-1]*3))))
def drawline(points,w,shape):
 a=Image.new('L',(shape[1],shape[0]));ImageDraw.Draw(a).line([tuple(p) for p in points],255,width=w,joint='curve')
 return np.asarray(a)/255
def wet(ar):
 r,g,b=np.asarray(ar,dtype='int16').transpose(2,0,1)
 return (g>r+9)&(b>r+7)
def blend(a,b,alpha):return a*(1-alpha[...,None])+b*alpha[...,None]
def erase(ar,mask,a):
 take=distance_transform_edt(mask,return_distances=False,return_indices=True)
 fill=gaussian_filter(ar[take[0],take[1]],(1.25,1.25,0))
 return blend(ar,fill,a)
def png(im):
 b=io.BytesIO();im.transpose(Image.Transpose.ROTATE_90).save(b,'PNG',optimize=True);return b.getvalue()
def old(i,state):return Image.open(root/'Crossings'/f'{i}-{state}.png').convert('RGB').transpose(Image.Transpose.ROTATE_270)
def snap(ar,line):
 xy=np.round(line).astype(int)
 on=wet(ar)[xy[:,1],xy[:,0]]
 idx=np.flatnonzero(on)
 assert len(idx)>30,(i,len(idx))
 # The water stroke must cross once, not run along the banks; tolerate
 # only tiny antialias gaps from raster sampling.
 assert on[idx[0]:idx[-1]+1].mean()>.96,(i,idx[0],idx[-1],on[idx[0]:idx[-1]+1].mean())
 return idx[0],idx[-1]
def roadline(draw,p,scale):
 for wide,c in [(7,(112,81,49)),(4,(188,149,96)),(2,(212,171,109))]:
  draw.line([tuple(q) for q in p],fill=c,width=max(1,round(wide*scale)),joint='curve')
def plate(l,t,im,i):
 x,y=center(i)
 return im.transform((264,264),Image.Transform.EXTENT,(x-66-l,y-66*S-t,x+66-l,y+66*S-t),Image.Resampling.BICUBIC)
def store(i,state,im):
 payload[prefix+f'Crossings/{i}-{state}.png']=png(im)
def asrgb(a):return Image.fromarray(np.uint8(np.clip(a,0,255)))
def hexcheck(pts,i,l,t):
 x,y=center(i)
 q=np.abs((pts+(l,t)-(x,y))*[1,1/S])
 return np.max(q[:,0])<=57 and np.max(q[:,0]/2+q[:,1])<=56
cases={}
for i,(name,path,before,after) in spec.items():
 x,y=map(round,center(i));l,t=x-220,y-167
 orig=crop(l,t,l+440,t+335)
 ar=np.asarray(orig,dtype='float32');sh=ar.shape[:2]
 yy,xx=np.mgrid[:335,:440]
 # Strip just the authored old bridge approach, not nearby junction arms.
 local=np.zeros(sh)
 for pts in road:
  for a,b in zip(pts,pts[1:]):
   mid=.5*(np.array(a)+b)-(l,t)
   if 55<mid[0]<387 and 47<mid[1]<288:
    local=np.maximum(local,drawline([np.array(a)-(l,t),np.array(b)-(l,t)],12,sh))
 scope=(np.hypot((xx-220)/1.18,yy-167)<103)
 if i in (5613,5747):scope=(xx>119)&(xx<320)&(abs(yy-167)<8)
 roadmask=(local>0)&scope&~wet(ar)
 ar=erase(ar,roadmask,gaussian_filter(roadmask.astype(float),.9))
 if before:
  b=smooth(before);a=smooth(after)
  # Replace only the edited local reach, tapering back onto the unchanged
  # river at both ends. Keep existing forest, hills and roads elsewhere.
  oldwater=(drawline(b,54,sh)>.1)|(wet(ar)&(drawline(b,84,sh)>.1))
  c=np.hypot((xx-215)*.82,(yy-170)*.83)
  fade=np.clip((147-c)/29,0,1)
  # Keep Etowah's previous bridge work outside this repair.
  if i==4517:
   east,south=center(4457)
   fade*=np.clip((np.hypot(xx+l-east,yy+t-south)-54)/24,0,1)
  aold=gaussian_filter(oldwater.astype(float),1.4)*fade
  # Replace former wet pixels and faded banks, including JPEG edge color.
  # Inpaint the removed bend from surrounding dry relief, then return
  # high-frequency texture from nearby land. Avoid dragged-out pixels.
  avoid=oldwater|wet(ar)
  valid=(~avoid).astype(float)
  near=distance_transform_edt(avoid,return_distances=False,return_indices=True)
  nearest=ar[near[0],near[1]]
  denominator=gaussian_filter(valid,14)
  avg=gaussian_filter(ar*valid[...,None],(14,14,0))/np.maximum(denominator[...,None],.0001)
  fill=blend(gaussian_filter(nearest,(8,8,0)),avg,np.clip(denominator*12,0,1))
  tex=np.roll(np.roll(ar,86,axis=1),109,axis=0)
  grit=tex-gaussian_filter(tex,(2.2,2.2,0))
  var=np.clip(grit,-12,12)*.6
  sample=blend(ar,fill+var,aold)
  nd=distance_transform_edt(drawline(a,32 if i==2770 else 25,sh)<.1)
  inside=distance_transform_edt(nd==0)
  flow=1.8*np.sin(xx/7+yy/21)+1.7*np.sin(xx/16-yy/9)
  bankalpha=np.clip((6-nd)/6,0,1)*.35*fade
  sample=blend(sample,np.array([119,138,113])+flow[...,None],bankalpha)
  stroke=np.clip(.55+(inside-nd)*.37,0,1)*fade
  deep=np.clip(inside/12,0,1)
  tone=np.array([73,108,105] if i==2770 else [69,110,103])+((1-deep)*9+flow)[...,None]
  ar=blend(sample,tone,stroke)
 line=smooth(path)
 j,k=snap(ar,line)
 print(i,'source wet limits',line[j].round(1),line[k].round(1),'complete span in masking hex?',hexcheck(line[j:k+1],i,l,t),flush=True)
 assert hexcheck(line[j:k+1],i,l,t),i
 # Both approaches stop on dry ground within a few pixels of the water.
 closed=asrgb(ar);d=ImageDraw.Draw(closed)
 roadline(d,line[:max(2,j-7)],1);roadline(d,line[k+7:],1)
 put(closed,l,t)
 cl=plate(l,t,closed,i)
 op=cl.copy()
 # Render at 264 native detail pixels, so planking holds up at close zoom.
 X,Y=center(i);points=(line+(l,t)-(X,Y))*[2,2/S]+132
 draw=ImageDraw.Draw(op)
 seg=points[max(0,j-10):k+11]
 draw.line([tuple(p) for p in seg],fill=(76,57,40),width=13,joint='curve')
 draw.line([tuple(p) for p in seg],fill=(170,126,77),width=9,joint='curve')
 length=np.r_[0,np.cumsum(np.linalg.norm(np.diff(seg,axis=0),axis=1))]
 for m in np.arange(4,length[-1],7):
  h=np.searchsorted(length,m);a,b=seg[h-1:h+1];v=(b-a)/max(.01,np.linalg.norm(b-a));q=b-math.dist(a,b)*(length[h]-m)/(length[h]-length[h-1])*v
  dv=np.array([-v[1],v[0]])*4.1
  draw.line([tuple(q-dv),tuple(q+dv)],fill=(113,80,51),width=2)
 store(i,'open',op);store(i,'closed',cl)
 cases[i]=(name,l,t,orig,cl,op)
 for bank in reg[str(i)]["banks"]:
  key="|".join(map(str,sorted((i,bank))))
  revised[key]=np.round(line[::6]+(l,t),3).tolist()

# A short local wagon way on the otherwise road-flagged 4448, terminating
# on dry land. Its connection is a game-scale schematic, not a claimed 1864
# named road. Never put an approach into the adjacent unbridged river hexes.
i=4448;x,y=map(round,center(i));l,t=x-130,y-84
a=crop(l,t,l+260,t+168); ar=np.asarray(a,dtype='int16')
r,g,b=ar.transpose(2,0,1)
window=(np.abs(np.arange(260)[None,:]-20)<24)&(np.abs(np.arange(168)[:,None]-84)<21)
yy,xx=np.where(window&(r>155)&(r>g+14)&(g>b+16))
start=(float(np.median(xx)),float(np.median(yy))) if len(xx) else (21,84)
spur=smooth([start,(53,84),(78,80),(105,84),(128,84)])
p0=np.round(spur).astype(int)
assert not wet(a)[p0[:,1],p0[:,0]].any()
roadline(ImageDraw.Draw(a),spur,1);put(a,l,t)
revised["4447|4448"]=np.round(spur[::5]+(l,t),3).tolist()
graph["road_edge_ids"].append([4447,4448])
graph["ferry_approaches"].extend([[2770,2703],[2770,2837]])
graph["revised_road_edges"]=revised
(out/"art/campaign-atlas/route-repair-registration.json").write_text(json.dumps(graph,separators=(",",":"))+"\n")
# Refresh adjacent, already installed close-zoom plates where they overlap
# edits, keeping the higher-resolution town/forest outside changed pixels.
for p in (root/'Crossings').glob('*.png'):
 i=int(p.name.split('-')[0]);st=p.stem.split('-')[-1]
 if i in cases or i==4457 or st not in {'road','detail','town'}:continue
 if min(math.dist(center(i),center(k)) for k in [4448,*cases])>240:continue
 x,y=map(round,center(i));l,t=x-68,y-68
 a=plate(l,t,crop(l,t,l+136,t+136),i)
 b=plate(l,t,crop(l,t,l+136,t+136,False),i)
 diff=np.abs(np.asarray(a,dtype='int16')-np.asarray(b,dtype='int16')).max(axis=2)
 if np.count_nonzero(diff>22)<20:continue
 mask=Image.fromarray(np.uint8(np.clip(gaussian_filter(np.clip((diff-3)/19,0,1),.9)*255,0,255)))
 store(i,st,Image.composite(a,old(i,st),mask))

# Visually distinguish dry-looking blocked river cells without widening
# the geographic river or pretending a ford exists. Short slate ticks
# mark the inside edge; the actual channel painting remains unchanged.
flags=sorted(({int(v['cell']) for v in csv.DictReader(audit.open()) if v['automated_screen']=='review'})|{4584})
def marks(d,xy,scale):
 x,y=xy
 # Broken bank-colored edging inside the footprint, not opaque hex fill.
 for u,v,dx,dy in [(-47,-20,0,1),(47,20,0,-1),(21,-41,-.87,-.5),(-21,41,.87,.5)]:
  p=(x+u*scale,y+v*scale)
  for n in (0,5,10,15):
   a=(p[0]+dx*n*scale,p[1]+dy*n*scale)
   b=(a[0]+dx*2*scale,a[1]+dy*2*scale)
   d.line((a,b),fill=(92,115,108),width=max(1,round(1.4*scale)))
for i in flags:
 x,y=map(round,center(i));l,t=x-55,y-49
 a=crop(l,t,l+110,t+98)
 marks(ImageDraw.Draw(a),(55,49),1)
 put(a,l,t)
 for st in ('detail','road','town'):
  p=root/'Crossings'/f'{i}-{st}.png'
  if p.exists():
   key=prefix+f'Crossings/{i}-{st}.png'
   b=Image.open(io.BytesIO(payload[key])).transpose(Image.Transpose.ROTATE_270) if key in payload else old(i,st)
   marks(ImageDraw.Draw(b),(132,132),2);store(i,st,b)

# Bundle the previously shipped Etowah states as well, so this pair of
# packages supersedes the earlier standalone Etowah overlay.
assert 12 in updated
for state in ("open","closed","untracked"):
 name=f"Crossings/4457-{state}.png"
 payload[prefix+name]=(root/name).read_bytes()
for k,a in updated.items():
 b=io.BytesIO();a.save(b,'JPEG',quality=90,subsampling=0,optimize=True)
 payload[prefix+f'ground-{k:02d}.jpg']=b.getvalue()
# Main deliverable as two install parts sized for distribution; all member
# paths are under Landscape, and there are no duplicate filenames.
dist=out/'dist'
groups=[{},{}]
raw_counts=[0,0]
for k,v in sorted(payload.items(),key=lambda q:(-len(q[1]),q[0])):
 j=min(range(2),key=lambda x:raw_counts[x]);groups[j][k]=v;raw_counts[j]+=len(v)
for j,files in enumerate(groups,1):
 p=dist/f'Atlanta-0.6.25-Route-Repairs-{j}-of-2.zip'
 with ZipFile(p,'w') as z:
  for k,v in sorted(files.items()):z.writestr(ZipInfo(k,(2026,12,8,0,0,0)),v,ZIP_DEFLATED,compresslevel=7)
 with ZipFile(p) as z:
  assert z.testzip() is None and {k:z.read(k) for k in z.namelist()}==files
 print(p,len(files),p.stat().st_size,hashlib.sha256(p.read_bytes()).hexdigest())
print('Marked water exceptions:',flags)
mask=Image.new('L',(132,132));ImageDraw.Draw(mask).polygon([(66,10),(123,37),(123,95),(66,122),(9,95),(9,37)],fill=255)
s=Image.new('RGB',(1086,45+205*len(cases)),'#28241d');d=ImageDraw.Draw(s)
font=lambda x:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',x)
d.text((16,10),'ATLANTA · FIVE RIVER CROSSINGS · OFFLINE ASSET COMPOSITES',font=font(20),fill='#f5e8c7')
for j,(i,(name,l,t,orig,cl,op)) in enumerate(cases.items()):
 x,y=map(round,center(i));v=46+j*205
 d.text((16,v),f'{name} · hex {i}',font=font(15),fill='#f5e8c7')
 for c,(title,new,src) in enumerate([('Before (open)',False,old(i,'open')),('Repaired (open)',True,op),('Repaired (closed)',True,cl)]):
  a=crop(x-171,y-74,x+171,y+74,new);a.paste(src.resize((132,132),Image.Resampling.LANCZOS),(105,8),mask)
  u=15+c*357
  d.text((u,v+23),title,font=font(12),fill='#d7c5a3');s.paste(a,(u,v+40))
s.save(out/'release/route-repairs-before-after.jpg',quality=92,optimize=True)
