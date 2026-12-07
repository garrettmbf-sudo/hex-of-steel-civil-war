"""Build original terrain underlay from Chickamauga's registered hex coordinates.
No terrain rules, unit states or native save fields are written here.
"""
import argparse,json,math,hashlib
from pathlib import Path
import numpy as np
from diorama_details import finish_ground
from PIL import Image,ImageDraw
from scipy.ndimage import distance_transform_edt as edt, gaussian_filter, map_coordinates
from scipy.spatial import cKDTree
from scipy.interpolate import CloughTocher2DInterpolator
p=argparse.ArgumentParser();p.add_argument('board',type=Path);p.add_argument('materials',type=Path);p.add_argument('output',type=Path);p.add_argument('--density',type=int,choices=(20,30,40),default=30);a=p.parse_args()
d=json.loads(a.board.read_text()); src={(c['X'],c['Y']):c for c in d['Cells']}; byid={c['id']:c for c in d['Cells']}
cols,rows=d['Columns'],d['Rows']
def center(x,y):return (4.42*x,5.1*(y+.5*(x%2==0)))
all_xy=np.array([center(x,y) for x in range(cols) for y in range(rows)])
real=np.array([center(*q) for q in src]); zj=np.array([c['z'] for c in src.values()],float); near=cKDTree(real)
# Exact native world axes. Pixels are square; use round dimensions and record centers.
ppu=float(a.density);ratio=ppu/20.;x0,y0=-3.4,-2.8
W=math.ceil((all_xy[:,0].max()+3.4-x0)*ppu)
H=math.ceil((all_xy[:,1].max()+2.8-y0)*ppu)
ymax=y0+H/ppu
imgx=np.arange(W,dtype=np.float32)/ppu+x0+.5/ppu
imgy=ymax-(np.arange(H,dtype=np.float32)+.5)/ppu
X,Y=np.meshgrid(imgx,imgy)
def screen(q):return ((q[0]-x0)*ppu,(ymax-q[1])*ppu)
# Perf: evaluate geographic height at four-pixel spacing, then smoothly resize.
XX,YY=np.meshgrid(imgx[::4],imgy[::4]); points=np.c_[XX.ravel(),YY.ravel()]
interp=CloughTocher2DInterpolator(real,zj); zz=interp(points)
bad=np.isnan(zz);zz[bad]=zj[near.query(points[bad])[1]]
Z=np.array(Image.fromarray(zz.reshape(XX.shape).astype(np.float32)).resize((W,H),Image.Resampling.BICUBIC))
Z=gaussian_filter(Z,7*ratio)
# Hex shapes are only a sampling mask. Soften edges with distance fields, rather than
# rotating a premade hill or a chunk of forest in every hex.
wood=np.full(len(all_xy),False);wet=wood.copy()
for i,((x,y),c) in enumerate([((x,y),src.get((x,y))) for x in range(cols) for y in range(rows)]):
 if c:wood[i]=c['t']=='woods';wet[i]=c['Name']=='River'
_,idx=cKDTree(all_xy).query(np.c_[X[::2,::2].ravel(),Y[::2,::2].ravel()])
idx=idx.reshape(X[::2,::2].shape)
def field(v,smooth=4):
 D=(edt(v)-edt(~v))*2/ppu
 return np.array(Image.fromarray(gaussian_filter(D.astype(np.float32),smooth*ratio)).resize((W,H),Image.Resampling.BICUBIC))
forest=field(wood[idx]); water=field(wet[idx],10); rng=np.random.default_rng(683)
def noise(scale,seed):
 r=np.random.default_rng(seed); z=r.integers(1,255,(max(3,math.ceil(H/(scale*ratio))),max(3,math.ceil(W/(scale*ratio)))),dtype='uint8')
 return (np.asarray(Image.fromarray(z).resize((W,H),Image.Resampling.BICUBIC),dtype=np.float32)-128)/128
long=noise(220,61);mid=noise(61,85);fine=noise(16,111);grain=noise(4,26)
forest=forest+mid*.60+long*.65
water=water+mid*.52+fine*.20-.23
# Seamless mirrored material sampling in world space. Different low-frequency warps
# break the repeated wood canopy; textures do not restart at hex boundaries.
palette={}
m=Image.open(a.materials).convert('RGB')
for i,k in enumerate(('meadow','woods','deep','ridge','water','stubble')):
 x=i%3*512;y=i//3*512
 palette[k]=np.asarray(m.crop((x+6,y+6,x+506,y+506)),dtype=np.float32)
def sample(key,meters=14.,ox=0.,oy=0.,war=.75):
 s=palette[key]
 A=(X+ox+war*long+.35*mid)*500/meters
 B=(-Y+oy+war*.8*long+.45*mid)*500/meters
 return np.stack([map_coordinates(s[...,j],(B,A),order=1,mode='reflect') for j in range(3)],axis=-1)
def clamp(x):return np.clip(x,0,1)
def blend(a,b,t):return a+(b-a)*t[...,None]
fieldbase=sample('meadow',19.,ox=5.4,war=1.8)
stubble=sample('stubble',27.,oy=17.,war=1.5)
meadows=blend(fieldbase,stubble,clamp((long-.12)*2.1)*(1-clamp(forest+.8))*.82)
del fieldbase,stubble
# Forest detail scale smaller than a hex. Shades are continuous even under the canopy.
leaf=sample('woods',17.,oy=17.,war=2.8)
grove=sample('deep',22.,ox=26.,war=3.2)
oaks=blend(leaf,grove,clamp(.37+long*.92+mid*.42))
del leaf,grove
res=blend(meadows,oaks,clamp((forest+.85)/1.7))
del meadows,oaks
# Shade from the actual surveyed relief (feet), with sparse broken ink form lines.
dy,dx=(v*ratio for v in np.gradient(Z))
slope=np.sqrt(dx*dx+dy*dy)
relief=np.tanh((dx*.77+dy*.64)*.50)
# Hill slopes face a shared low afternoon light. Attenuate broad darks to
# preserve roads and make relief make sense from playing distance.
form=(Z-gaussian_filter(Z,35*ratio))
shade=np.maximum(0,gaussian_filter(Z,18*ratio)-Z)
relief=np.clip(relief + np.tanh(form/15)*.16 - np.tanh(shade/18)*.20,-1,1)
ridge=np.clip((Z-782)/160,0,1)*(1-clamp((forest+.9)/2.1))
rock=sample('ridge',25.,ox=1.1,oy=3.7,war=1.1)
res=blend(res,rock,ridge*.40);del rock
res+=np.array([9,5,-2],dtype=np.float32)[None,None,:]*relief[...,None]
res*=1+relief[...,None]*.23
res+=clamp((788-Z)/120)[...,None]*np.array([-6,-3,6],dtype=np.float32)
# Muted ink hachures from contours, not added height or isolated repeated mountain symbols.
line=np.abs(np.remainder(Z+25,50)-25)
ink=clamp((2.4-line)/2.4)*clamp((slope-.22)*2)*clamp(.60+fine)*(.74+.26*clamp(1-forest))
res-=ink[...,None]*np.array([20,16,9],dtype=np.float32)
res+=((long*3+mid*2+grain*1.4)[...,None])
# Creek has continuous banks and wet ground. All existing registered bridge centers
# are on fluid too; artwork does not create usable crossings.
deep=sample('water',23.,oy=7.,war=1.1)
deep=np.array([48,78,77],dtype=np.float32)+.48*(deep-deep.mean(axis=(0,1)))
# Keep the legal river corridor but paint shallows and wet floodplain
# between the dark channel and dry fields. No new ford is implied.
shoal=clamp(1-(water+.07)/1.42)
deep=blend(deep,np.array([109,121,88],dtype=np.float32),shoal*.83)
bank=clamp(1-abs(water+.21)/.66)*(1-clamp((water+.10)/.32))
res=blend(res,np.array([113,101,69],dtype=np.float32),bank*.67)
res=blend(res,deep,clamp((water+.29)/.43));del deep
im=Image.fromarray(np.uint8(np.clip(res,0,255)),'RGB');del res
draw=ImageDraw.Draw(im,'RGBA')
def path(points, start=.24,end=.24):
 # Round only junction turns, keeping the route's connected registered corridor.
 out=[points[0]]
 for a,b,c in zip(points,points[1:],points[2:]):
  l=((1-start)*b[0]+start*a[0],(1-start)*b[1]+start*a[1])
  r=((1-end)*b[0]+end*c[0],(1-end)*b[1]+end*c[1])
  out.append(l)
  for i in range(1,9):
   t=i/8;q=1-t
   out.append((q*q*l[0]+2*q*t*b[0]+t*t*r[0],q*q*l[1]+2*q*t*b[1]+t*t*r[1]))
 out.append(points[-1]);return out
def cpos(k):
 c=byid[k];return center(c['X'],c['Y'])
roads=[]; bridge_spans=[]; crossing_ids=[]
from collections import Counter
used=Counter(k for chain in d['RoadChains'].values() for k in chain)
for name,chain in d['RoadChains'].items():
 routes=[screen(cpos(k)) for k in chain]
 # Hold numbered junctions and stream crossings exactly. Between these, move
 # the pencil line off the scalloped centerline, staying safely inside its road hex.
 original=routes;routes=list(original)
 for i in range(1,len(chain)-1):
  k=chain[i]
  if used[k]!=1 or any(byid[b]['Bridge'] for b in chain[i-1:i+2]):continue
  q,r,t=original[i-1:i+2]
  routes[i]=tuple(.20*q[j]+.60*r[j]+.20*t[j] for j in (0,1))
 first=0
 pending=None
 i=1
 while i<len(chain)-1:
  if not byid[chain[i]]['Bridge']:
   i+=1;continue
  j=i
  while j+1<len(chain)-1 and byid[chain[j+1]]['Bridge']:j+=1
  mid=lambda a,b:((a[0]+b[0])/2,(a[1]+b[1])/2)
  head=mid(routes[i-1],routes[i]);tail=mid(routes[j],routes[j+1])
  section=([pending] if pending else [])+routes[first:i]+[head]
  if len(section)>1:roads.append(path(section,.29,.29))
  bridge_spans.append([head,*routes[i:j+1],tail])
  crossing_ids.append(chain[i:j+1]);pending=tail;first=j+1;i=j+1
 section=([pending] if pending else [])+routes[first:]
 if len(section)>1:roads.append(path(section,.29,.29))

# Bind apparent roads to the native route chain. Curves must not wander
# through an unmapped neighboring cell. A preview grid is printed separately.
K=float(ratio)
def width(v):return max(1,round(v*K))
fields=[(*screen(center(c['X'],c['Y'])),ang) for c in src.values()
        for name,ang in (('Kelly Field',.22),('Brotherton Field',-.35),('Viniard Field',.48))
        if c.get('Label')==name]
canopy,plots=finish_ground(im,forest,water,Z,relief,K,roads,fields)
for w,col in [(9,'#6f5540'),(6,'#b19068'),(4,'#ceb48c')]:
 for road in roads:draw.line(road,fill=col,width=width(w),joint='curve')
proof_tree=cKDTree(np.array([screen(q) for q in all_xy]))
crossing_samples=0
for bridge,ids in zip(bridge_spans,crossing_ids):
 q=[bridge[0],bridge[-1]]
 legal={byid[key]['X']*rows+byid[key]['Y'] for key in ids}
 def route_ok(poly):
  samples=[]
  for p,q in zip(poly,poly[1:]):
   samples.extend((p[0]+(q[0]-p[0])*a,p[1]+(q[1]-p[1])*a) for a in np.linspace(.0001,.9999,160))
  found=proof_tree.query(samples)[1]
  return len(samples) if set(found)<=legal and legal<=set(found) else 0
 count=route_ok(q)
 if not count:
  q=bridge
  count=route_ok(q)
 assert count,ids
 crossing_samples+=count
 # Art model, not surveyed span design: timber deck, visible seams and
 # two stringers. The support shadow is darkest immediately beside the deck.
 draw.line([(x+2.8*K,y+4.2*K) for x,y in q],fill=(31,40,37,124),width=width(17),joint='curve')
 draw.line(q,fill='#483b2f',width=width(15),joint='curve')
 draw.line(q,fill='#a9865d',width=width(11),joint='curve')
 traveled=step=0.
 for segment,(p1,p2) in enumerate(zip(q,q[1:])):
  dx=p2[0]-p1[0];dy=p2[1]-p1[1];L=math.hypot(dx,dy)
  if not L:continue
  ax,ay=dx/L,dy/L;nx,ny=-ay,ax
  def rail(side,offset=0.):
   return [(p[0]+nx*side*K+ax*offset*K,p[1]+ny*side*K+ay*offset*K) for p in (p1,p2)]
  for side in (-5.0,5.0):
   draw.line(rail(side),fill='#40352a',width=width(1.5))
   draw.line(rail(side*.84),fill='#ddc19b',width=width(.8))
  while step<traveled+L:
   t=step-traveled
   if t>=0:
    x=p1[0]+ax*t;y=p1[1]+ay*t
    draw.line((x-4.6*K*nx,y-4.6*K*ny,x+4.6*K*nx,y+4.6*K*ny),fill='#66513d',width=width(.9))
   step+=4.2*K
  traveled+=L
 # Abutment faces at both ends make the planks visibly meet the road slab.
 for end_a,end_b in ((q[0],q[1]),(q[-1],q[-2])):
  dx,dy=end_b[0]-end_a[0],end_b[1]-end_a[1];n=math.hypot(dx,dy)
  if n:
   nx,ny=-dy/n,dx/n;x,y=end_a
   draw.line((x-6*K*nx,y-6*K*ny,x+6*K*nx,y+6*K*ny),fill='#534a38',width=width(3))
assert sorted(x for ids in crossing_ids for x in ids)==sorted(c['id'] for c in src.values() if c['Bridge'])
a.output.mkdir(parents=True,exist_ok=True)
png=a.output/('Chickamauga Diorama HD.jpg' if a.density==30 else 'Chickamauga Diorama SD.jpg')
im.save(png,quality=86,optimize=True,subsampling=0)
if a.density==30:
 preview=Image.open(png)
 preview.resize((3142,3121),Image.Resampling.LANCZOS,box=(0,.5,4713,4682)).save(a.output/'Chickamauga Diorama SD.jpg',quality=84,optimize=True,subsampling=0)
metadata={'nativeColumns':cols,'nativeRows':rows,'registeredHexes':len(src),'imagePixels':[W,H],
 'pixelsPerUnityUnit':ppu,'worldLowerLeft':[x0,y0],'worldUpperRight':[x0+W/ppu,ymax],
 'roadChains':len(d['RoadChains']),'roadPaintSections':len(roads),'crossings':crossing_ids,'crossingCenterlineProbes':crossing_samples,'bridgeHexes':sum(c['Bridge'] for c in src.values()),
 'crownCount':canopy,'interpretiveFieldPatches':plots,'artSHA256':hashlib.sha256(png.read_bytes()).hexdigest(),
 'namedPositions':{c['Label']:[round(v,2) for v in screen(center(c['X'],c['Y']))] for c in src.values() if c.get('Label')}}
(a.output/'Chickamauga Landscape.json').write_text(json.dumps(metadata,indent=2)+'\n')
print(metadata)
