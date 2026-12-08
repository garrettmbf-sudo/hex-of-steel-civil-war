"""Registered Atlanta art only. Creative terrain texture and exaggerated line widths, not a land-use survey."""
from pathlib import Path
from functools import lru_cache
from collections import Counter
import math,json,sys,random,shutil,os
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter, distance_transform_edt
from scipy.spatial import cKDTree
from buildings import building
root=Path(__file__).parent
base, previous, theater, layout, routes, control, crossings, detail_old, out=map(Path,sys.argv[1:])
board=json.loads(theater.read_text()); geo=json.loads(layout.read_text())
W,H,B=(geo[k] for k in ('width','height','band')); assert (W,H,B)==(7763,11785,512)
b=out/'Crossings';b.mkdir(parents=True,exist_ok=True)
r=json.loads(routes.read_text()); controls=json.loads(control.read_text())
bridge={int(i):g for i,g in controls['bridges'].items()}
paths={int(i):v for i,v in json.loads(crossings.read_text()).items()}
X0,N0=geo['origin'];M=geo['metres_per_pixel']
center=lambda i:(224+110*(i%67+.5*((i//67)%2==0)),224+110*math.sqrt(.75)*(i//67))
def drypaths():
 for kind in ('rail','road'):
  for p in r[kind]:yield kind,p
def project(points):return [((x-X0)/M,(N0-y)/M) for x,y in points]
hydrostyles={'Tennessee River':(41,(85,112,110),(58,99,105)),
 'Oostanaula River':(32,(130,143,113),(73,108,105)),
 'Etowah River':(25,(123,143,119),(69,110,103)),
 'Chattahoochee River':(33,(103,127,116),(57,98,104)),
 'Conasauga River':(18,(119,135,103),(76,113,106)),
 'West Chickamauga Creek':(8,(126,139,112),(75,107,104)),
 'Peachtree Creek':(8,(126,142,106),(70,112,106))}
hydro=[(n,project(p)) for n,p in board['hydrography_m'] if n in hydrostyles]
def index(paths0):
 res={}
 for kind,p in paths0:
  if len(p)<2:continue
  lo,hi=min(y for x,y in p),max(y for x,y in p)
  for i in range(max(0,int((lo-45)//B)),min(24,int((hi+45)//B)+1)):
   res.setdefault(i,[]).append((kind,p))
 return res
waterbands=index(hydro);routebands=index(drypaths())
# Fine irregular detail is seeded in world space, not restarted per band.
def grain(x,y,step):
 xx,yy=x/step,y/step;i,j=np.floor(xx),np.floor(yy);u,v=xx-i,yy-j
 u=u*u*(3-2*u);v=v*v*(3-2*v)
 def f(a,b):
  z=np.sin(a*127.1+b*311.7)*43758.5453
  return (z-np.floor(z))*2-1
 return ((f(i,j)*(1-u)+f(i+1,j)*u)*(1-v)+(f(i,j+1)*(1-u)+f(i+1,j+1)*u)*v)
def drawmask(paths,size,x0,y0,width):
 im=Image.new('L',size);d=ImageDraw.Draw(im)
 for p in paths:
  q=[(x-x0,y-y0) for x,y in p];d.line(q,fill=255,width=width,joint='curve')
  rad=(width-1)/2
  for x,y in q[::max(1,len(q)//55)]:
   d.ellipse((x-rad,y-rad,x+rad,y+rad),fill=255)
 return np.asarray(im)>0
@lru_cache(maxsize=4)
def readband(p,k):return Image.open(p/f'ground-{k:02d}.jpg').convert('RGB')
def crop(p,l,t,r,v):
 dst=Image.new('RGB',(r-l,v-t))
 for k in range(t//B,(v-1)//B+1):
  a,z=max(t,k*B),min(v,(k+1)*B)
  dst.paste(readband(p,k).crop((l,a-k*B,r,z-k*B)),(0,a-t))
 return dst
def region(x,y):
 d=(y/H).astype('float32')
 return (1.0-d)*.55+.45
# Separate mineral ridge color, cooler woodland and agricultural clay while
# keeping the existing relief and tree placement. No uniform noise overlay.
def land(arr,x,y):
 rr,gg,bb=arr.transpose(2,0,1)
 gray=.27*rr+.56*gg+.17*bb
 low=gaussian_filter(gray,4.8)
 woods=np.clip((145-low)/50,0,1)*np.clip((gg-rr+10)/20,0,1)
 places=grain(x,y,109)*.52+grain(x,y,260)*.46
 stone=np.clip((gray-157)/38,0,1)*np.clip((rr-bb-5)/28,0,1)*region(x,y)
 field=np.clip((rr-gg+6)/21,0,1)*(1-woods)*np.clip(.65+.35*places,0,1)
 detail=np.clip((gray-gaussian_filter(gray,.93))*.49,-9,9)+2.4*grain(x,y,2.7)+1.5*grain(x,y,8.7)
 light=detail+4.2*places
 return np.dstack((rr+13*field-16*woods+9*stone+light,
                   gg+1*field-6.5*woods+5*stone+light,
                   bb-5*field+5*woods+17*stone+light))
def along(p,d=8):
 residual=0.0
 for a,c in zip(p,p[1:]):
  dx,dy=c[0]-a[0],c[1]-a[1];n=math.hypot(dx,dy)
  if n<.02:continue
  u=(-residual)%d
  while u<n:
   yield a[0]+dx*u/n,a[1]+dy*u/n,-dy/n,dx/n
   u+=d
  residual+=n
def offset(p,w):
 out=[]
 for i,(x,y) in enumerate(p):
  a=p[max(0,i-1)];z=p[min(len(p)-1,i+1)]
  dx,dy=z[0]-a[0],z[1]-a[1];n=max(.001,math.hypot(dx,dy))
  out.append((x-dy/n*w,y+dx/n*w))
 return out
def routes_layer(sizes,top,selected):
 im=Image.new('RGBA',sizes);d=ImageDraw.Draw(im)
 def stroke(p,color,w):
  d.line([(x,y-top) for x,y in p],fill=color,width=w,joint='curve')
 for kind,p in selected:
  if kind=='road':
   stroke(p,(105,78,51,191),8);stroke(p,(170,124,83,224),5);stroke(p,(219,182,133,241),3)
 for kind,p in selected:
  if kind!='rail':continue
  stroke(p,(84,76,61,196),7);stroke(p,(158,137,103,238),5)
  for x,y,dx,dy in along(p,7.4):
   if top-10<=y<top+sizes[1]+10:d.line(((x-3.6*dx,y-top-3.6*dy),(x+3.6*dx,y-top+3.6*dy)),fill=(76,61,47,215),width=1)
  for a in (-1.55,1.55):
   stroke(offset(p,a),(52,48,38,240),1)
 return im
# Illustrative cultivated parcels. They decorate existing dry land without
# claiming a surviving field survey. Broad patches stay irregular and leave
# the original road, rail, town centers and channel ink unobscured.
txy=[center(v['cell']) for v in json.loads((root/'towns.json').read_text()).values()]
route_points=[(x,y) for _,p in drypaths() for x,y,_,_ in along(p,5)]
hydro_points=[(x,y) for _,p in hydro for x,y,_,_ in along(p,6)]
dry_tree=cKDTree(route_points+hydro_points)
plots={}
for j,(cx,cy) in enumerate(txy):
 randomizer=random.Random(j+1864)
 for k in range(130):
  dx=randomizer.uniform(-360,355);dy=randomizer.uniform(-290,290)
  if abs(dx)<105 and abs(dy)<105:continue
  x,y=cx+dx,cy+dy
  rx=randomizer.uniform(15,38);ry=randomizer.uniform(10,25)
  if not (rx+8<x<W-rx-8 and ry+8<y<H-ry-8) or dry_tree.query((x,y))[0]<max(rx,ry)+28:continue
  if any(math.hypot(x-u,y-v)<1.18*(rx+min(qx,qy)) for lot in plots.values() for u,v,qx,qy,_,_ in lot):continue
  plots.setdefault(int(y//B),[]).append((x,y,rx,ry,randomizer.uniform(-.6,.6),randomizer.randint(0,2)))
def fields(result,top):
 ov=Image.new('RGBA',result.size);d=ImageDraw.Draw(ov)
 for b in range(top//B-1,top//B+3):
  for x,y,rx,ry,theta,k in plots.get(b,[]):
   if y+ry*2<top or y-ry*2>top+result.height:continue
   c,s=math.cos(theta),math.sin(theta)
   def f(a,b):return (x+c*a-s*b,y-top+s*a+c*b)
   land=[f(-rx,-ry*.81),f(rx*.57,-ry),f(rx,ry*.73),f(-rx*.76,ry)]
   colors=[(188,147,92,100),(166,123,80,91),(173,154,104,111)]
   d.polygon(land,fill=colors[k],outline=(104,95,67,97))
   for o in np.arange(-ry*.69,ry*.67,3.7):
    d.line((f(-rx*.68,o),f(rx*.56,o)),fill=(107,73,42,32),width=1)
 return Image.alpha_composite(result,ov)
def paint_band(i):
 y0=i*B;y1=min(H,y0+B);t=max(0,y0-24);v=min(H,y1+24)
 a=np.asarray(crop(base,0,t,W,v),dtype='float32').copy()
 # The old thin loop survives as color in the 0.6.17 input. Remove the
 # old depot-rail-road lobe before applying the registered routes again.
 # Limit texture fill to its old stroke; leave the rail east of it alone.
 if t<3768 and v>3638:
  lo,hi,ta,ba=2896,3074,max(t,3629),min(v,3771)
  old_lobe=[(2919,3653),(2974,3664),(2990,3669),(3020,3679),(3051,3693),(3062,3698),
            (3058,3708),(3051,3721),(3038,3728),(3029,3729),(2974,3749)]
  mask=drawmask([old_lobe],(hi-lo,ba-ta),lo,ta,25)
  sub=a[ta-t:ba-t,lo:hi]
  if mask.any():
   near=distance_transform_edt(mask,return_distances=False,return_indices=True)
   fill=gaussian_filter(sub[near[0],near[1]],(2,2,0))
   alpha=np.clip(distance_transform_edt(mask)/3,0,1)[...,None]
   sub[:]=sub*(1-alpha)+fill*alpha
 yy,xx=np.mgrid[t:v,:W].astype('float32');color=land(a,xx,yy)
 # Labels aren't baked into the ground. Bands share the same UTM origin.
 # The old thin geographic stroke is beneath these new banks, not a second river.
 groups={k:[] for k in hydrostyles}
 for k,p in waterbands.get(i,[]):groups[k].append(p)
 widthmask=np.zeros(a.shape[:2],dtype=np.uint8)
 for n,seq in groups.items():
  if not seq:continue
  width,bank,water=hydrostyles[n]
  l=max(0,int(min(min(x for x,y in p) for p in seq))-width-20)
  h=min(W,math.ceil(max(max(x for x,y in p) for p in seq))+width+21)
  if h<=l:continue
  mask=drawmask(seq,(h-l,v-t),l,t,width)
  if not mask.any():continue
  exterior=distance_transform_edt(~mask).astype('float32');inner=distance_transform_edt(mask).astype('float32')
  a0=np.clip((6-exterior)/6,0,1)*.46
  a1=np.clip(.55+(inner-exterior)*.37,0,1)
  xx0,yy0=xx[:,l:h],yy[:,l:h]
  flow=grain(xx0,yy0,6.4)*3+grain(xx0,yy0,27)*3.8
  deep=np.clip(inner/(width*.49),0,1)
  bankpaint=np.asarray(bank,dtype='float32')+flow[...,None]
  waterpaint=np.asarray(water,dtype='float32')+((1-deep)*13+flow)[...,None]
  old=color[:,l:h]
  color[:,l:h]=old*(1-a0[...,None])+bankpaint*a0[...,None]
  color[:,l:h]=color[:,l:h]*(1-a1[...,None])+waterpaint*a1[...,None]
  widthmask[:,l:h]|=mask
 result=Image.fromarray(np.uint8(np.clip(color,0,255))).convert('RGBA')
 result=fields(result,t)
 road=routes_layer(result.size,t,routebands.get(i,[]))
 alpha=np.asarray(road.getchannel('A')).copy();alpha[widthmask>0]=0
 road.putalpha(Image.fromarray(alpha))
 result=Image.alpha_composite(result,road).convert('RGB')
 return result.crop((0,y0-t,W,y1-t))
for i in (map(int,os.environ['GOG_ATLAS_BANDS'].split(',')) if 'GOG_ATLAS_BANDS' in os.environ else range(24)):
 p=paint_band(i)
 p.save(out/f'ground-{i:02d}.jpg',quality=87,subsampling=0,optimize=True)
 print('Band',i,'/',24,flush=True)
S=5.1*math.sqrt(.75)/4.42
def window(p,id,n=264):
 x,y=center(id);l,t,h,v=math.floor(x-68),math.floor(y-68*S),math.ceil(x+68),math.ceil(y+68*S)
 return crop(p,l,t,h,v).transform((n,n),Image.Transform.EXTENT,(x-66-l,y-66*S-t,x+66-l,y+66*S-t),Image.Resampling.BICUBIC)
watercoords=cKDTree(hydro_points)
routecoords=cKDTree(route_points)
towns={}
for name,info in json.loads((root/'towns.json').read_text()).items():
 i=info['cell']; cx,cy=map(int,center(i));L,T=cx-100,cy-100
 patch=Image.new('RGBA',(800,800));d=ImageDraw.Draw(patch)
 # Pockets of brick and red clay define Atlanta; lighter wood and compact
 # dirt loading yards define depots. No lane is promoted to a gameplay road.
 palettes={'Atlanta':((150,93,62,165),(181,120,81,200)), 'Dalton':((130,103,68,132),(190,151,102,195)),
    'Resaca':((138,112,67,147),(216,177,124,183)), 'Marietta':((144,104,74,147),(204,154,107,190))}
 clay,pale=palettes.get(name,((129,104,74,145),(183,151,110,181)))
 y,x=np.mgrid[:800,:800].astype('float32')
 q=np.c_[x.ravel()/4+L,y.ravel()/4+T]
 mask=(watercoords.query(q)[0].reshape(800,800)>=24)&(routecoords.query(q)[0].reshape(800,800)>=6)
 for pts in info['streets']:
  s=[(4*x,4*y) for x,y in pts];d.line(s,fill=clay,width=24,joint='curve');d.line(s,fill=pale,width=10,joint='curve')
 def okay(Tx,w,h):
  for px in np.arange(-w/2-.7,w/2+.9,1.25):
   for py in np.arange(-h/2-.7,h/2+3.5,1.25):
    xx,yy=map(round,Tx(px,py))
    if not (0<=xx<800 and 0<=yy<800 and mask[yy,xx]):return False
  return True
 count=0
 for j,lot in enumerate(sorted(info['lots'],key=lambda a:a[1])):
  count+=building(d,lot,j,okay)
 alpha=np.asarray(patch.getchannel('A')).copy();alpha[~mask]=0;patch.putalpha(Image.fromarray(alpha))
 print(name,count,'drawn properties',flush=True);assert count>=3
 towns[name]=(L,T,patch)
def town_layer(i,ground):
 x,y=center(i)
 for L,T,patch in towns.values():
  if x+66<L or x-66>L+200 or y+66*S<T or y-66*S>T+200:continue
  box=((x-66-L)*4,(y-66*S-T)*4,(x+66-L)*4,(y+66*S-T)*4)
  p=patch.transform((264,264),Image.Transform.EXTENT,box,Image.Resampling.BICUBIC)
  if np.count_nonzero(np.asarray(p.getchannel('A'))>32)>35:
   ground=Image.alpha_composite(ground,p)
 return ground
def bridgepath(i,g):
 return paths.get(i) or [center(g['banks'][0]),center(i),center(g['banks'][1])]
def bridge_art(i,g,state,im):
 x,y=center(i);p=bridgepath(i,g)
 s=Image.new('RGBA',(528,528));d=ImageDraw.Draw(s)
 tr=lambda p:((p[0]-x)*4+264,(p[1]-y)*4/S+264)
 def line(q,color,w):
  d.line([tr(v) for v in q],fill=color,width=w,joint='curve')
 line(p,(58,46,36,240),39);line(p,(113,80,55,255),30);line(p,(180,145,98,255),20)
 for u,v,dx,dy in along(p,4.1):
  if g['pontoon']:line([(u-5.2*dx,v-5.2*dy),(u+5.2*dx,v+5.2*dy)],(83,69,49,255),8)
  line([(u-3.4*dx,v-3.4*dy),(u+3.4*dx,v+3.4*dy)],(97,69,46,255),5)
 if g['rail'] and state=='open':
  for gap in (-1.8,1.8):line(offset(p,gap),(41,36,32,255),5)
 q=s.resize((264,264),Image.Resampling.LANCZOS)
 g0=np.asarray(im.convert('RGB'),dtype='int16');rgb=g0.transpose(2,0,1)
 wet=(rgb[2]>rgb[0]+6)&(rgb[1]>rgb[0]+7)
 # Carry the deck a little onto the bank and no farther. If a historic
 # crossing deviates from the modern stream, its registered path is retained.
 margin=np.clip((18-distance_transform_edt(~wet))/10,0,1)
 if i in (5546,5613,5747):
  # Explicitly connect to the two approach stubs, regardless of water
  # displacement inside the registered ferry hex. Closed uses no deck.
  yy,xx=np.mgrid[:264,:264]
  ferrydist=np.hypot((xx-132)/2,(yy-132)*S/2)
  margin=np.maximum(margin,np.clip((38-ferrydist)/7,0,1))
 if np.max(np.asarray(q.getchannel('A'))*margin)<32:margin=np.ones_like(margin)*.7
 q.putalpha(Image.fromarray(np.uint8(np.asarray(q.getchannel('A'))*margin)))
 return Image.alpha_composite(im,q)
for i,g in bridge.items():
 src=town_layer(i,window(out,i).convert('RGBA'))
 for state in (['open','closed','untracked'] if g['rail'] else ['open','closed']):
  im=src if state=='closed' else bridge_art(i,g,state,src)
  im.convert('RGB').transpose(Image.Transpose.ROTATE_90).save(b/f'{i}-{state}.png',optimize=True)
# Large detail budget is spent on places the player inspects, not empty margin.
# Preserve the native 264 px footprint and runtime precedence; no new loader.
old_detail=set()
if detail_old.exists():old_detail={int(n.split('-')[0]) for n in (detail_old/'Crossings').glob('*-detail.png') for n in [n.name]}
rough=[1296,1297,1362,1697,2097,5338,5471,5406,6353]
selected=set(old_detail)
for i in rough:
 x,y=divmod(i,67)
 selected|={a*67+z for a in range(max(0,x-1),min(120,x+2)) for z in range(max(0,y-1),min(67,y+2))}
town_ids=set()
for i in range(8040):
 x,y=center(i)
 if i in bridge:continue
 if any(x+66>L and x-66<L+200 and y+66*S>T and y-66*S<T+200 for L,T,_ in towns.values()):
  town_ids.add(i)
# Keep special Dug Gap/roads loaded through their original slot (with
# matching new terrain), so old installations cannot reintroduce seams.
road_ids=set()
for p in set((base/'Crossings').glob('*-road.png'))|set((previous/'Crossings').glob('*-road.png')):
 road_ids.add(int(p.name.split('-')[0]))
def close(i):
 im=town_layer(i,window(out,i).convert('RGBA')).convert('RGB')
 xx,yy=np.meshgrid(np.arange(264),np.arange(264));cx,cy=center(i)
 a=np.asarray(im,dtype='float32');rr,gg,bb=a.transpose(2,0,1)
 fine=3.2*grain(cx+xx/2,cy+yy/2,.82)+1.7*grain(cx+xx/2,cy+yy/2,2.3)
 # Real extra microtexture, lightly applied to open material; protected ink remains legible.
 pale=np.clip((rr-bb-2)/30,0,1)
 a+=fine[...,None]*pale[...,None]
 return Image.fromarray(np.uint8(np.clip(a,0,255))).transpose(Image.Transpose.ROTATE_90)
for i in sorted((selected|road_ids|town_ids)-set(bridge)):
 name='road' if i in road_ids else 'town' if i in town_ids else 'detail'
 close(i).save(b/f'{i}-{name}.png',optimize=True)
# Lay's Ferry and other state files supplied as a complete matched set.
for filename in ('layout.txt','rails.txt'):shutil.copyfile(base/filename,out/filename)
for kind,key in (('town','towns'),('detail','close-detail')):
 (out/(key+'.txt')).write_text(''.join(f'{i}\n' for i in sorted(int(v.name.split('-')[0]) for v in b.glob(f'*-{kind}.png'))))
shutil.copyfile(previous/'waterways.txt',out/'waterways.txt')
print('State and close-detail sprite counts:',Counter(f.stem.split('-')[-1] for f in b.glob('*.png')),flush=True)
