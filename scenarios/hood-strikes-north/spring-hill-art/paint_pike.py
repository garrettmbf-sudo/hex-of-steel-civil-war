"""Draw a registered cartographic detail layer without editing any scenario data."""
from pathlib import Path
from collections import Counter
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np, math, random, json, hashlib, re, os
from zipfile import ZipFile,ZIP_DEFLATED
P=Path(__file__).parent
base=Path(os.environ.get('HSN_073_BASE', P/'../staff-polish/Package/Hood-Strikes-North-Columbia'))
inputs=Path(os.environ.get('HSN_SPRING_INPUT', P/'../manpower/Inputs/pilot.json'))
S=json.loads(inputs.read_text())[0]
G={(c['x'],c['y']):c for c in S['cells']}
assert (S['w'],S['h'])==(34,30)
T=144;r=T*.491;h=r*math.sqrt(3);dx=1.5*r;pad=76
def xy(p):
 x,y=p;return pad+x*dx,pad+(y+.5*(1-x%2))*h
def around(p):
 x,y=p; q=y+int(not x%2)
 return [(x,y-1),(x+1,q-1),(x+1,q),(x,y+1),(x-1,q),(x-1,q-1)]
def step(p,k,m=.5):
 a,b=xy(p),xy(around(p)[k]);return tuple(a[i]+(b[i]-a[i])*m for i in (0,1))
def line(p,ends):
 if len(ends)!=2:return [[xy(p),step(p,j,.51)] for j in ends]
 j,k=ends;a,b,c,d=[step(p,v,z) for v,z in ((j,.506),(j,.215),(k,.215),(k,.506))]
 return [[tuple((1-t)**3*a[i]+3*t*(1-t)**2*b[i]+3*t*t*(1-t)*c[i]+t**3*d[i] for i in (0,1)) for t in np.linspace(0,1,22)]]
def crop(p):
 x,y=xy(p);x,y=round(x-72),round(y-72)
 return (x,y,x+T,y+T)
def terrain(p):
 return G[p]['t']
W,H=math.ceil(pad*2+(S['w']-1)*dx),math.ceil(pad*2+(S['h']-.5)*h)
PALETTE={
 'evergreen':('#3D5645','#567355','#839061'),
 'beech':('#625B44','#92774E','#B39A72'),
 'orchard':('#78674D','#A38457','#C19D6A'),
}
# Preserve the actual painted transportation graph and the objective/supply icons pixel for pixel.
guard=Image.new('L',(W,H))
gd=ImageDraw.Draw(guard)
for p,c in G.items():
 for key,width in [('roadmask',25),('railmask',20),('creekmask',16)]:
  for pts in line(p,[j for j in range(6) if c[key]&(1<<j)]):
   gd.line(pts,fill=255,width=width,joint='curve')
for p in [(14,1),(15,21),(16,15),(26,23)]:
 x,y,_,_=crop(p);gd.rectangle((x+89,y+83,x+118,y+114),fill=255)
# Ease the transition outside the immutable transport pixels.
fade=guard.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(3))
keep=np.maximum(np.array(guard),np.array(fade))
# One globally registered art layer continues over neighboring sprite cuts.
layer=Image.new('RGBA',(W,H))
d=ImageDraw.Draw(layer)
def rgba(color,a):
 return tuple(int(color[i:i+2],16) for i in (1,3,5))+(a,)
def tree(x,y,z,style):
 low,mid,high=PALETTE[style]
 d.ellipse((x-z*.69+3,y-z*.46+5,x+z*.90+5,y+z*.60+7),fill=(43,44,31,72))
 if style=='evergreen':
  for i in range(3):
   y0=y+(2*i-1)*z*.29;w=z*(.49+i*.116)
   pts=[(x-z*.04,y0-z*.9),(x-w,y0+z*.48),(x+w*.92,y0+z*.55)]
   d.polygon(pts,fill=rgba((mid,mid,low)[i],218))
   d.line((pts[0],pts[1]),fill=rgba(high,195),width=1)
  d.line((x,y+z*.7,x,y+z*1.02),fill=rgba(low,214),width=1)
 else:
  d.line((x,y+z*.73,x,y-z*.62),fill=rgba(low,218),width=2)
  for angle,k in ((-2.9,.64),(-2.22,.76),(-1.38,.83),(-.54,.60),(.2,.51)):
   x1=x+z*math.cos(angle)*k;y1=y+z*math.sin(angle)*k
   d.line((x-(x1-x)*.15,y+z*.22,x1,y1),fill=rgba(low,192),width=1)
   d.line((x1,y1,x1+z*.23,y1-z*.24),fill=rgba(high,169),width=1)
  if style=='orchard':
   for qx,qy in ((-.5,-.38),(-.1,-.55),(.26,-.4),(.43,-.08)):
    d.ellipse((x+z*(qx-.23),y+z*(qy-.17),x+z*(qx+.23),y+z*(qy+.17)),fill=rgba(mid,174))
# Small arable plots are illustrations on existing clear ground, not map features.
def field(x,y,w,h,slant,seed):
 rng=random.Random(seed)
 def A(dx,dy):return (x+dx+dy*.13,y+dy+dx*slant)
 p=[A(-w,-h*.90),A(w*.93,-h),A(w*.86,h*.91),A(-w*1.04,h)]
 d.polygon(p,fill=(171,128,78,rng.randint(28,61)))
 d.line([p[0],p[1],p[2]],fill=(116,96,66,130),width=1)
 d.line([p[2],p[3],p[0]],fill=(214,173,116,128),width=1)
 for i in range(-h+4,h-1,5):
  v=i+rng.uniform(-.75,.75)
  d.line((A(-w+4,v),A(w*.85-2,v)),fill=(120,96,66,119),width=1)
  d.line((A(-w+4,v+1),A(w*.85-3,v+1)),fill=(235,204,146,142),width=1)
# Native relief, locally etched. These are short strokes, never new roads.
def hill(x,y,k,seed):
 rng=random.Random(seed)
 for n in range(3):
  w=k*(.67+n*.19); ry=y+n*9
  pts=[(x+w*u,ry+7*u*u+1.6*math.sin(u*2.4)) for u in np.linspace(-1,1,17)]
  d.line([(a,b+2) for a,b in pts],fill=(235,205,148,125),width=2)
  d.line(pts,fill=(111,83,52,191),width=1)
  for j in range(2,len(pts)-2,3):
   a,b=pts[j];z=rng.uniform(4,9)
   d.line((a,b,a-z*.29,b+z),fill=(110,84,56,154),width=1)
rng=random.Random(18641129)
hill_cells=[];wood_cells=[];field_cells=[]
for p,c in sorted(G.items()):
 x,y=p
 # Detailed foreground only: the pike junction, the existing east ridge and the lower creek.
 if not (11<=x<=30 and 15<=y<=26):continue
 X,Y=xy(p)
 if c['t']=='rough' and 20<=x<=28 and 18<=y<=25:
  hill_cells.append(p)
  hill(X+rng.uniform(-20,15),Y+rng.uniform(-20,10),rng.randint(26,43),x*31+y)
  for _ in range(13):
   a=X+rng.uniform(-47,47);b=Y+rng.uniform(-39,41)
   d.line((a,b,a+rng.uniform(2,5),b-2),fill=(119,98,66,92),width=1)
 if c['t']=='woods' and 20<=x<=30 and 17<=y<=25:
  wood_cells.append(p)
  for q in range(19):
   a=X+rng.uniform(-54,54);b=Y+rng.uniform(-45,45);z=rng.uniform(9,25)
   if abs(a-X)+abs(b-Y)/math.sqrt(3)>r-12:continue
   d.ellipse((a-z,b-z*.52,a+z,b+z*.62),fill=(54,76,49,rng.randint(21,49)))
  for n in range(35):
   a=X+rng.uniform(-61,61);b=Y+rng.uniform(-54,54)
   if abs(a-X)+abs(b-Y)/math.sqrt(3)>r-3:continue
   style=rng.choices(('evergreen','beech','orchard'),(.48,.30,.22))[0]
   tree(a,b,rng.uniform(3.8,9.6),style)
 if c['t']=='open' and ((13<=x<=18 and 18<=y<=25) or (17<=x<=22 and 20<=y<=25) or (22<=x<=27 and 17<=y<=23)) and (x*23+y*17)%11<6:
  field_cells.append(p)
  field(X+rng.uniform(-13,13),Y+rng.uniform(-17,16),rng.randint(21,46),rng.randint(11,27),rng.choice((-.43,-.23,-.09,.13,.27,.40)),x*77+y)
# Remap through the fixed path mask without losing original feather registration.
f=np.asarray(layer).copy()
f[:,:,3]=((f[:,:,3].astype('uint16')*(255-keep.astype('uint16'))+127)//255).astype('uint8')
layer=Image.fromarray(f,'RGBA')
folder='Graphics/Tiles/Summer'
staged=P/'painted'
staged.mkdir(exist_ok=True)
for old in staged.glob('HSN Spring *.png'):old.unlink()
paths=[]
protected=np.array(guard)==255
from collections import defaultdict
changed=defaultdict(int)
for p,c in sorted(G.items()):
 name=c['art']+'.png'
 old=Image.open(base/folder/name).convert('RGBA')
 local=layer.crop(crop(p))
 alpha=np.array(old)[:,:,3]
 if not np.any((alpha>0)&(np.asarray(local)[:,:,3]>0)):continue
 new=Image.alpha_composite(old,local);new.putalpha(old.getchannel('A'))
 # Leave all hidden color original; this avoids unnecessarily rewriting transparent pixels.
 a,b=np.array(old),np.array(new)
 b[alpha==0]=a[alpha==0]
 assert np.array_equal(a[:,:,3],b[:,:,3])
 x0,y0,x1,y1=crop(p)
 clean=protected[y0:y1,x0:x1]
 assert np.array_equal(a[clean],b[clean]),f'route or emblem pixel changed at {p}'
 path=staged/name
 Image.fromarray(b,'RGBA').save(path,optimize=True)
 assert np.array_equal(np.array(Image.open(path).convert('RGBA')),b)
 paths.append(path);changed[c['t']]+=1
assert 75<=len(paths)<=180 and changed['rough']>10 and changed['woods']>10
print(f'PASS {len(paths)} repainted hex sprites, all native alpha and exact route/symbol pixels preserved: {dict(changed)}')
print(f'Edited content: {len(field_cells)} illustrated fields; {len(wood_cells)} woodland hexes; {len(hill_cells)} native ridge hexes.')
# Check and make a small cumulative update that intentionally leaves the 0.7.4 desktop DLL untouched.
recipe=json.loads((base/'Manifest.json').read_text());assert recipe['modVersion'] in {'0.7.3','0.7.4'}
recipe['modVersion']='0.7.5';recipe['modDescription']='Columbia and Spring Hill. Engraved Spring Hill terrain details and the Dispatch Book Field Orders desk. Enable HarmonyCore.'
mod='Hood-Strikes-North-Columbia'
package=P/'Hood-Strikes-North-0.7.5-Spring-Hill-Map-Update.zip'
with ZipFile(package,'w',ZIP_DEFLATED,compresslevel=9) as z:
 z.write(P/'UPDATE FROM 0.7.4.txt','UPDATE FROM 0.7.4.txt')
 z.writestr(mod+'/Manifest.json',json.dumps(recipe,indent=2)+'\n')
 for path in paths:z.write(path,f'{mod}/{folder}/{path.name}')
with ZipFile(package) as z:
 assert len(z.namelist())==len(paths)+2 and z.testzip() is None
 assert all(Path(n).name.startswith('HSN Spring ') for n in z.namelist() if n.endswith('.png'))
 assert not any(n.endswith(('.sav','.dll','.csv')) for n in z.namelist())
print(package.name,package.stat().st_size,hashlib.sha256(package.read_bytes()).hexdigest())
