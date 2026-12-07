"""Convert original painted texture sources and registered survey into native summer tiles.
Preserve gameplay categories and routes; source relief only affects art here.
"""
import csv,json,math
from functools import lru_cache
from collections import defaultdict,Counter
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageEnhance,ImageOps
ROOT=Path(__file__).resolve().parents[1]
MOD=ROOT/'A-Nation-Asunder';ATLAS=ROOT/'tools/Art/Painted-Atlas-Source.png'
DATA=ROOT/'tools/Data/Chickamauga.json'
TILES=MOD/'CSV/Tiles.csv'
OUT=MOD/'Graphics/Tiles/Summer';OUT.mkdir(parents=True,exist_ok=True)
data=json.loads(DATA.read_text()); cells={c['id']:c for c in data['Cells']}
at={(c['X'],c['Y']):c for c in cells.values()}
n=512
X,Y=np.meshgrid(np.arange(n),np.arange(n))
# SDK tile pitch: 4.42 X / 5.10 Y, sprite: 2048/330 world units.
# An exact opaque cell can open pinholes when reduced and rounded independently.
# Extend ink underneath adjacent cells; centers, route registration and click
# targets stay in the original native lattice.
frame=[(0,256),(122,28),(390,28),(511,256),(390,484),(122,484)]
ports=[(256,39),(445,148),(445,364),(256,473),(67,364),(67,148)]
steps=[(0,2),(1,1),(1,-1),(0,-2),(-1,-1),(-1,1)]
index={xy:i for i,xy in enumerate(steps)}
def v(a,b):return (b['X']-a['X'],2*(b['Y']-a['Y'])+int(b['X']%2==0)-int(a['X']%2==0))
def neighbor(a,i):
 x,y=steps[i]; tx=a['X']+x
 return at.get((tx,a['Y']+(y-int(tx%2==0)+int(a['X']%2==0))//2))
edges=defaultdict(set)
for chain in data['RoadChains'].values():
 for a,b in zip(chain,chain[1:]):
  edges[a].add(index[v(cells[a],cells[b])]);edges[b].add(index[v(cells[b],cells[a])])
with TILES.open(newline='') as f:
 rdr=csv.DictReader(f); columns=rdr.fieldnames; old={r['Name']:r for r in rdr}
for f in OUT.glob('ANA *.png'):f.unlink()
raw=Image.open(ATLAS).convert('RGB')
if raw.size!=(1536,1024):raise SystemExit("Unexpected source atlas registration")
mat={}
for i,key in enumerate(['meadow','woods','deep','ridge','water','stubble']):
 x=i%3*512;y=i//3*512
 mat[key]=raw.crop((x+5,y+5,x+507,y+507))
def source(kind,phase):
 img=mat[kind]
 if phase%2:img=ImageOps.mirror(img)
 if phase%4>=2:img=ImageOps.flip(img)
 return np.array(img.resize((n,n),Image.Resampling.LANCZOS),dtype=float)
def gradient(c):
 slopes=[(neighbor(c,i)['z']-c['z']) if neighbor(c,i) else 0 for i in range(6)]
 p=np.array([(x-256.,y-256.) for x,y in ports])
 # Positive toward a higher adjacent hex. Broad light from the upper left.
 return np.linalg.lstsq(p,np.array(slopes),rcond=None)[0]
def flavor(c,base):
 gx,gy=gradient(c)
 broad=math.tanh((.80*gx+.60*gy)*4+(.16*(c['z']-760)/100))
 shade=0 if broad<-.22 else 2 if broad>.30 else 1
 phase=0 if math.sin(c['X']*.71+c['Y']*.38)+math.cos(c['Y']*.62-c['X']*.28)<0 else 1
 if base=='ridge':
  turn=int(round(math.atan2(gy,gx)/(math.pi/2)))%4
  return turn,shade
 return phase,shade
alpha=Image.new('L',(n,n)); ImageDraw.Draw(alpha).polygon(frame,fill=255)
noise_img=Image.fromarray(np.uint8(np.random.default_rng(143).uniform(0,255,(48,48)))).resize((n,n),Image.Resampling.BICUBIC)
noise=(np.asarray(noise_img,dtype=float)-127.5)/127.5
records={}; usages=Counter()
@lru_cache(maxsize=64)
def ground(base,phase=0,shade=1):
 r=source(base,phase)
 # Preserve paint marks, but distinct green canopy, warm earth, and cooler low grounds.
 offsets={'meadow':(-6,-1,5),'stubble':(-5,-4,2),'woods':(-5,4,4),'deep':(-4,3,4),'ridge':(5,4,8),'water':(-10,2,18)}
 r+=np.array(offsets[base])
 if base=='ridge':
  ri=np.rot90(r,phase)
  axes=[(X-Y)/740,(X+Y-512)/740,(Y-X)/740,(512-X-Y)/740]
  r=ri+axes[phase][...,None]*19
 if base!='water':
  r+=(-13,0,13)[shade]
  r+=(noise*3)[...,None]
 else:
  r=np.array([47,92,103])+(.7*(r-r.mean(axis=(0,1))))
 return np.uint8(np.clip(r,0,255))
def smoothline(port,i):
 x,y=ports[port]; xe,ye=(256+1.12*(x-256),256+1.12*(y-256))
 # Edge normal is invariant. Interior bends differ independently of opposite tile.
 nx,ny=(-y+256)/228,(x-256)/228
 k=(-1 if (i+port)%2 else 1)*(12 if (i+port)%3 else 6)
 a=(256.,256.); b=(256+.35*(x-256)+nx*k,256+.35*(y-256)+ny*k)
 c=(x-.27*(x-256),y-.27*(y-256))
 out=[]
 for j in range(36):
  t=j/35.;q=1-t
  out.append(tuple(q**3*a[z]+3*q*q*t*b[z]+3*q*t*t*c[z]+t**3*(xe,ye)[z] for z in range(2)))
 return out
def road(img,directions,bridge=False):
 d=ImageDraw.Draw(img)
 if bridge:
  for i in directions:d.line(smoothline(i,0),fill='#40382e',width=45,joint='curve')
  for i in directions:d.line(smoothline(i,0),fill='#a0835d',width=31,joint='curve')
  d.ellipse((240,240,272,272),fill='#a0835d')
  for i in directions:
   path=smoothline(i,0)
   for j in range(3,len(path)-1):
    x,y=path[j];xx,yy=path[j+1];l=math.hypot(xx-x,yy-y)
    if l:d.line((x-13*(yy-y)/l,y+13*(xx-x)/l,x+13*(yy-y)/l,y-13*(xx-x)/l),fill='#5d4935',width=2)
  return img
 paths=[smoothline(i,len(directions)) for i in directions]
 for p in paths:d.line(p,fill='#715c40',width=31,joint='curve')
 for p in paths:d.line(p,fill='#d1b185',width=24,joint='curve')
 d.ellipse((244,244,268,268),fill='#d1b185')
 for p in paths:
  for off in (-5.,5.):
   r=[]
   for j,(x,y) in enumerate(p[:-1]):
    xx,yy=p[j+1];l=math.hypot(xx-x,yy-y) or 1
    r.append((x-off*(yy-y)/l,y+off*(xx-x)/l))
   d.line(r,fill='#a4875f',width=2,joint='curve')
 return img
def water(dry,bridge=False):
 r=ground('water').astype(float)
 if dry:
  dmin=np.full((n,n),1000.)
  for i in dry:
   x,y=ports[i]; nx,ny=x-256,y-256
   dist=((x-X)*nx+(y-Y)*ny)/math.hypot(nx,ny)
   dmin=np.minimum(dmin,dist)
  dmin=dmin+noise*10+3*np.sin(.10*X+.15*Y)
  # Atlas ink, warm clay, damp shallows; never paints a dry crossing or changes a water hex.
  for lo,hi,color,mix in [(-25,4,(85,77,51),.77),(4,14,(169,145,99),.72),
                           (14,29,(87,114,104),.65),(29,47,(59,100,106),.48)]:
   where=(dmin>=lo)&(dmin<hi);r[where]=r[where]*(1-mix)+np.array(color)*mix
 return Image.fromarray(np.uint8(np.clip(r,0,255))).convert('RGBA')
def export(key,origin,img):
 img.putalpha(alpha)
 # The native loader fixes world scale using the original 2048px file width,
 # then samples down to 512px. An indexed raster keeps the palette sharp.
 rgb=img.convert('RGB').resize((438,438),Image.Resampling.LANCZOS).quantize(colors=106,dither=Image.Dither.NONE)
 mask=np.asarray(alpha.resize((438,438),Image.Resampling.NEAREST))
 indices=np.array(rgb);indices[mask==0]=106
 indexed=Image.fromarray(indices,'P')
 indexed.putpalette(rgb.getpalette()[:318]+[0,0,0])
 indexed.resize((2000,2000),Image.Resampling.NEAREST).resize((2048,2048),Image.Resampling.NEAREST).save(OUT/(key+'.png'),optimize=True,transparency=106)
 r=origin.copy();r['Name']=key;records[key]=r
def bare(key,base,phase=0,shade=1):
 export(key,old[key],Image.fromarray(ground(base,phase,shade)).convert('RGBA'))
# Retain the eight original generic terrain keys for older layouts and padding.
for key,matkey in [('ANA Meadow','meadow'),('ANA Woods','woods'),('ANA Deep Woods','deep'),('ANA Ridge','ridge'),
                   ('ANA Road','meadow'),('ANA Woodland Road','woods'),('ANA Creek','water'),('ANA Bridge','water')]:
 bare(key,matkey)
for c in cells.values():
 previous=c.get('Artwork'); k=c['Name']; allports=tuple(sorted(edges[c['id']]))
 if k=='Road' or c['Bridge']:
  base='ANA Bridge' if c['Bridge'] else ('ANA Woodland Road' if c['t']=='woods' else 'ANA Road')
  key=base+' - '+''.join(map(str,allports))
  typ='woods' if c['t']=='woods' else 'meadow'
  im=water((),True) if c['Bridge'] else Image.fromarray(ground(typ,len(allports)%2,1)).convert('RGBA')
  if key not in records:export(key,old[base],road(im,allports,c['Bridge']))
 elif k=='River':
  dry=tuple(i for i in range(6) if (neighbor(c,i) or {}).get('Name')!='River')
  key='ANA Creek Bank '+(''.join(map(str,dry)) or 'Interior')
  if key not in records:export(key,old['ANA Creek'],water(dry))
 else:
  if k=='Forest':
   depth=math.sin(c['X']*.63+c['Y']*.21)+math.cos(c['Y']*.55-c['X']*.32)
   base,tex=('ANA Deep Woods','deep') if depth<-.42 else ('ANA Woods','woods')
  elif c['z']>=790:base,tex='ANA Ridge','ridge'
  elif math.sin(c['X']*.49+c['Y']*.42)*math.sin(c['Y']*.51)>.51:base,tex='ANA Meadow','stubble'
  else:base,tex='ANA Meadow','meadow'
  phase,shade=flavor(c,tex)
  key=f'{base} {tex.title()} {phase+1}{shade+1}'
  if key not in records:export(key,old[base],Image.fromarray(ground(tex,phase,shade)).convert('RGBA'))
 c['Artwork']=key;usages[key]+=1
with TILES.open('w',newline='') as f:
 w=csv.DictWriter(f,columns);w.writeheader();w.writerows(records.values())
DATA.write_text(json.dumps(data,separators=(',',':'),ensure_ascii=False)+'\n')
(ROOT/'tools/Data/PaintedAtlas.json').write_text(json.dumps({'artVariants':len(records),'occupiedArtKeys':len(usages),
 'sourceHexes':len(cells),'roadAndBridgeHexes':151,'approachCalibration':'Existing source elevations in feet; neighboring slope, aspect and high/low band affect paint only.','source':'tools/Art/Painted-Atlas-Source.png','normalZoomPixels':512,'sourcePNGSide':2048,'seamBleed':'Opaque overlap under adjacent cells; no change to hex registration.'},indent=2)+'\n')
print(len(records),'native art keys;',len(usages),'used in registered board')
