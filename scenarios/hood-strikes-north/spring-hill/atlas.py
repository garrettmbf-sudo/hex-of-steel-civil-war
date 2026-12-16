from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np, math,json,random,collections,contourpy
from scipy.ndimage import gaussian_filter
P=Path(__file__).resolve().parent
S=json.loads((P/'Inputs/pilot.json').read_text())
A=P/'Package/Hood-Strikes-North-Columbia/Graphics/Tiles/Summer'
G={(c['x'],c['y']):c for c in S[0]['cells']}
T=144; r=T*.491; h=r*math.sqrt(3); dx=1.5*r; pad=76
W,H=math.ceil(pad*2+(S[0]['w']-1)*dx),math.ceil(pad*2+(S[0]['h']-.5)*h)
def xy(p):
 x,y=p;return pad+x*dx,pad+(y+.5*(1-x%2))*h
def around(p):
 x,y=p;d=y+(x%2==0);return [(x,y-1),(x+1,d-1),(x+1,d),(x,y+1),(x-1,d),(x-1,d-1)]
def hexpts(x,y,r=r):return [(x+r*math.cos(i*math.pi/3),y+r*math.sin(i*math.pi/3)) for i in range(6)]
def layers(k,p):
 ends=[j for j in range(6) if G[p][k] & (1<<j)]
 # These strokes leave the printed sheet, not the playable graph.
 off={('roadmask',(14,0)):0,('roadmask',(13,29)):3,
      ('roadmask',(33,18)):1,('roadmask',(33,26)):2,
      ('roadmask',(31,0)):0,('roadmask',(24,29)):3,
      ('railmask',(8,0)):0,('railmask',(8,29)):3,
      ('creekmask',(33,12)):1,('creekmask',(0,25)):4}
 q=off.get((k,p))
 return ends+([q] if q is not None else [])
def step(p,d,m=.5):
 a,b=xy(p),xy(around(p)[d]);return tuple(a[i]+(b[i]-a[i])*m for i in (0,1))
def sketch(p,ends):
 c=xy(p)
 if len(ends)!=2:return [[c,step(p,v,.51)] for v in ends]
 j,k=ends; a,b,e,f=(step(p,i,z) for i,z in ((j,.506),(j,.215),(k,.215),(k,.506)))
 return [[tuple((1-t)**3*a[z]+3*t*(1-t)**2*b[z]+3*t*t*(1-t)*e[z]+t**3*f[z] for z in (0,1)) for t in np.linspace(0,1,22)]]
def path(a,b):
 q=collections.deque([a]); prev={a:None}
 while q and b not in prev:
  p=q.popleft()
  for j in layers('roadmask',p):
   v=around(p)[j]
   if v in G and v not in prev:prev[v]=p;q.append(v)
 p=b;out=set()
 while p is not None:out.add(p);p=prev[p]
 return out
pike=path((14,0),(13,29))
rng=np.random.default_rng(18641127)
W2,H2=W//3+1,H//3+1
def matte(test):
 a=Image.new('L',(W2,H2));d=ImageDraw.Draw(a)
 for p,v in G.items():
  if test(v):
   x,y=xy(p);d.polygon(hexpts(x/3,y/3,(r+1)/3),fill=255)
 return np.array(a,dtype='float32')/255
def noise(ws,hs):
 a=rng.random((hs,ws)).astype('float32')
 return np.asarray(Image.fromarray(a).resize((W2,H2),Image.Resampling.BICUBIC))
big=noise(14,16)-.5;med=noise(63,59)-.5;small=noise(235,204)-.5
rough=matte(lambda c:c['t']=='rough')
woods=matte(lambda c:c['t']=='woods')
wet=matte(lambda c:c['t']=='water')
shade=gaussian_filter(rough,29)*.8+big*.48+med*.10
wintercolor=(big*19+med*12+small*5)
canopy=np.clip(gaussian_filter(woods,7)*1.14+small*.24,0,1)
shallows=gaussian_filter(wet,24)
g1,g2=np.gradient(shade); grade=np.clip((g1+g2)*330,-22,22)
rgb=np.empty((H2,W2,3),np.uint8)
for k,(lo,wood,dry,flood) in enumerate(zip((206,190,151),(89,113,85),(158,122,86),(181,179,143))):
 v=lo+np.clip(shade+.15,0,.95)*(dry-lo)*.55
 v+=np.clip(shallows*2.7,0,.7)*(flood-lo)
 v=v*(1-canopy*.84)+wood*canopy*.84
 rgb[:,:,k]=np.uint8(np.clip(v+wintercolor+grade,0,255))
im=Image.fromarray(rgb).resize((W,H),Image.Resampling.BICUBIC); del rgb
d=ImageDraw.Draw(im)
rr=random.Random(1864)
# Generalized relief from native hill areas, not surveyed contour intervals.
# Continuous pencil lines and short hachures indicate slope and ridge shoulders.
contours=contourpy.contour_generator(z=(shade-gaussian_filter(big,30)*.28)[::3,::3])
for height in (.27,.36,.46,.56,.65):
 for curve in contours.lines(height):
  if len(curve)<13:continue
  pts=[(float(x)*9,float(y)*9) for x,y in curve]
  col='#b49d75' if height<.46 else '#ad936c'
  d.line(pts,fill=col,width=2,joint='curve')
  for z in range(3,len(pts)-2,3):
   a,b=pts[z-1],pts[z+1];vx,vy=b[0]-a[0],b[1]-a[1];n=math.hypot(vx,vy)
   if n<4:continue
   x,y=pts[z];v=rr.uniform(3,8);d.line((x,y,x+vy/n*v,y-vx/n*v),fill=col,width=1)
# Low-contrast engraved ground marks; no drawn change to hex terrain class.
for p,c in G.items():
 X,Y=xy(p)
 if c['t']=='rough':
  for j in range(rr.randint(9,17)):
   x=X+rr.uniform(-45,45);y=Y+rr.uniform(-43,43);z=rr.uniform(5,14)
   if abs(x-X)+abs(y-Y)*.57>52:continue
   m=im.getpixel((int(x),int(y))); d.line([(x-z,y+2),(x,y),(x+z*.68,y-4)],fill=tuple(max(0,k-22) for k in m),width=1)
 if c['t']=='woods':
  for j in range(rr.randint(42,64)):
   x=X+rr.uniform(-r,r);y=Y+rr.uniform(-h/2,h/2)
   if abs(x-X)+abs(y-Y)/math.sqrt(3)>r-3:continue
   s=rr.uniform(2,8);k=rr.choice(((55,76,63),(75,100,75),(104,121,85),(134,118,74),(151,112,75),(142,135,102)))
   d.ellipse((x-s+2,y-s+4,x+s*1.1+3,y+s*.8+4),fill=(74,78,59))
   d.ellipse((x-s,y-s,x+s,y+s*.85),fill=k)
   d.arc((x-s,y-s,x+s,y+s*.85),184,275,fill=tuple(min(255,v+16) for v in k))
   if j%4==0 and s>3:
    d.polygon([(x,y-s-4),(x-s*.78,y+s*.5),(x+s*.8,y+s*.5)],fill='#385b4b')
    d.line((x,y-s-3,x-s*.41,y+s*.11),fill='#6c8862',width=1)
   elif j%7==0 and s>3:
    d.line((x,y+s,x,y-s*1.1),fill='#635a42',width=1)
    d.line((x-s*.6,y-s*.6,x,y+s*.25,x+s*.58,y-s*.74),fill='#73654c',width=1)
 if c['t']=='open' and not c['works'] and (p[0]*91+p[1]*47)%97<17:
  x=X+rr.randrange(-18,19);y=Y+rr.randrange(-20,21)
  w=rr.randrange(23,42);n=rr.randrange(15,28);col=im.getpixel((int(x),int(y)))
  outline=tuple(max(0,k-23) for k in col)
  d.line([(x-w,y+n),(x-w+4,y-n),(x+w,y-n-3),(x+w-4,y+n-2)],fill=outline,width=1)
  for j in range(-n+4,n-2,4):
   d.line((x-w+7,y+j,x+w-7,y+j-2),fill=tuple(max(0,k-11) for k in col),width=1)
# All registered connections are painted globally, including the same joins that
# the save compiler uses. Creek line weight is deliberately much less than river.
def strokes(key,styles,which=lambda p:True):
 for width,col in styles:
  for p in G:
   if not which(p):continue
   for pts in sketch(p,layers(key,p)):d.line(pts,fill=col,width=width,joint='curve')
# Follow the creek through its registered edge to the riverbank; the blue
# channel covers the remaining mouth. No new creek or crossing is introduced.
for p in G:
 for z in layers('creekmask',p):
  q=around(p)[z]
  if G.get(q,{}).get('t')=='water':
   d.line((step(p,z,.49),xy(q)),fill='#57898d',width=5)
strokes('creekmask',[(8,'#8d987c'),(4,'#57898d'),(2,'#a3b2a0')])
strokes('watermask',[(67,'#9c9474'),(60,'#6a9388'),(53,'#2c626f'),(42,'#326f7c')])
for p,c in G.items():
 if not c['watermask']:continue
 for j in range(61):
  X,Y=xy(p);x=int(X+rr.uniform(-49,49));y=int(Y+rr.uniform(-46,46));sz=rr.randint(2,8)
  if im.getpixel((x,y))==(50,111,124) and im.getpixel((x+sz,y))==(50,111,124):
   d.line((x,y,x+sz,y),fill=rr.choice(('#3d7883','#437e88','#336c79')))
strokes('roadmask',[(11,'#877e60'),(7,'#d0b894'),(4,'#e6ce9d')],lambda p:p not in pike and not G[p]['bridge'])
strokes('roadmask',[(15,'#866e56'),(10,'#c49c6e'),(6,'#f0dbad')],lambda p:p in pike and not G[p]['bridge'])
strokes('railmask',[(12,'#b0a281'),(7,'#655448'),(3,'#3b3c36')],lambda p:not G[p]['bridge'])
def sleepers(pts,width,c):
 for a,b in zip(pts,pts[1:]):
  if math.dist(a,b)<.05:continue
  v=math.dist(a,b);ux,uy=(b[0]-a[0])/v,(b[1]-a[1])/v
  t=v/2
  if t<.8:continue
  x,y=a[0]+ux*t,a[1]+uy*t
  d.line((x-uy*width,y+ux*width,x+uy*width,y-ux*width),fill=c,width=1)
for p,c in G.items():
 if c['rail'] and not c['bridge']:
  for pts in sketch(p,layers('railmask',p)):
   if len(pts)==2:
    a,b=pts;pts=[tuple(a[i]+(b[i]-a[i])*t for i in (0,1)) for t in np.linspace(0,1,16)]
   sleepers(pts[::2],6,'#453c32')
 if c['t']=='town':
  X,Y=xy(p)
  for j in range(rr.randint(7,13)):
   x=X+rr.uniform(-46,46);y=Y+rr.uniform(-41,42)
   if abs(x-X)+abs(y-Y)*.58>54 or im.getpixel((int(x),int(y))) in ((240,219,173),(50,111,124)):continue
   w,hb=rr.randint(5,11),rr.randint(4,8)
   d.rectangle((x+2,y+3,x+w+2,y+hb+3),fill='#7e705a')
   d.rectangle((x,y,x+w,y+hb),fill=rr.choice(('#9b6051','#8c6557','#af8160','#ded1b1')),outline='#665143')
   d.line((x+1,y+2,x+w-1,y+2),fill='#c2a384')
 if c['works']:
  X,Y=xy(p); pts=[(X-24,Y+15),(X-13,Y+23),(X+11,Y+22),(X+25,Y+16)]
  d.line(pts,fill='#6c5040',width=8,joint='curve');d.line([(x,y-3) for x,y in pts],fill='#a88355',width=5,joint='curve')
  for j in range(-17,20,5):d.line((X+j,Y+20,X+j-4,Y+29),fill='#715643',width=2)
# Keep two native bridge state pairs. Distinct decks make the routes readable.
under=im.copy()
for p,c in G.items():
 if not c['bridge']:continue
 ends=layers('railmask' if c['rail'] else 'roadmask',p)
 for width,col in ((22,'#423b34'),(17,'#ad9670'),(12,'#cdb083'),(5,'#424039' if c['rail'] else '#efcf99')):
  for pts in sketch(p,ends):d.line(pts,fill=col,width=width,joint='curve')
 for pts in sketch(p,ends):
  if len(pts)==2:
   a,b=pts;pts=[tuple(a[i]+(b[i]-a[i])*t for i in (0,1)) for t in np.linspace(0,1,19)]
  sleepers(pts[::2],8,'#6c543f')
# Cut a common raster, never rescale or paint each hex independently.
# Preserve all Columbia terrain and existing art.
masks={}
def patch(p,name,source,mask):
 x,y=xy(p);x,y=round(x-T/2),round(y-T/2)
 sprite=source.crop((x,y,x+T,y+T)).quantize(colors=110,method=Image.Quantize.FASTOCTREE).convert('RGBA')
 sprite.putalpha(mask)
 # One atlas tile contains only one registered hex, including the native feather.
 sprite.save(A/(name+'.png'),compress_level=4)
for p,c in G.items():
 old=c['art']
 name=old if c['bridge'] else f'HSN Spring {p[0]:02}-{p[1]:02}'
 if old not in masks:masks[old]=Image.open(A/'HSN Atlas 00-00.png').convert('RGBA').getchannel('A').resize((T,T),Image.Resampling.LANCZOS)
 patch(p,name,im,masks[old])
 if c['bridge']:
  x,y=xy(p);x,y=round(x-T/2),round(y-T/2)
  broken=im.crop((x,y,x+T,y+T))
  g=Image.new('L',(T,T));ImageDraw.Draw(g).ellipse((T/2-15,T/2-15,T/2+15,T/2+15),fill=255)
  broken.paste(under.crop((x,y,x+T,y+T)),(0,0),g)
  br=broken.convert('RGBA');br.putalpha(masks[old]);br.save(A/(name+' destroyed.png'),compress_level=4)
 for s in S:
  s['cells'][p[0]*S[0]['h']+p[1]]['art']=name
assert all(s['cells'][p[0]*S[0]['h']+p[1]]['x']==p[0] and s['cells'][p[0]*S[0]['h']+p[1]]['y']==p[1] for s in S for p in G)
(P/'Inputs/pilot.json').write_text(json.dumps(S,separators=(',',':')))
print('Painted and sliced',len(G),'hexes; pike',len(pike),'hexes; canvas',W,H,flush=True)
