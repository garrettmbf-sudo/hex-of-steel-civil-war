"""Continuous illustrated terrain; no hex-based vegetation stamping."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageChops,ImageOps
import json,math,random,csv
import model as M
ROOT=M.ROOT; MOD=ROOT/'candidate/ANA-Shiloh-Corinth'; ART=MOD/'Graphics/Tiles/Summer'; ART.mkdir(parents=True,exist_ok=True)
(MOD/'CSV').mkdir(exist_ok=True);(MOD/'Overlays').mkdir(exist_ok=True);(ROOT/'evidence').mkdir(exist_ok=True)
D=json.loads((ROOT/'data/terrain.json').read_text()); rng=random.Random(18620403); W,H=M.PW,M.PH
forest=Image.open(ROOT/'data/woodland-mask.png');fp=forest.load()
def cover(x,y):return fp[max(0,min(639,int(x/W*640))),max(0,min(639,int(y/H*640)))]
# Low-frequency paper/terrain wash, shaded from the measured modern DEM.
lw,lh=330,348; relief=Image.new('RGB',(lw,lh)); rr=relief.load(); heights=[]
for y in range(lh):
 row=[]
 for x in range(lw):
  wx=(x/(lw-1)*W/M.PIXELS_PER_METRE+M.X0*M.WORLD_TO_M); wy=M.Y1*M.WORLD_TO_M-y/(lh-1)*H/M.PIXELS_PER_METRE
  lon=M.LON0+wx/(111320*math.cos(math.radians(35)));lat=M.LAT0+wy/111320
  e=M.height(lon,lat);row.append(e)
  grad=M.height(lon-.0006,lat+.0006)-M.height(lon+.0006,lat-.0006)
  shade=max(-15,min(15,grad*1.8));rise=max(0,min(1,(e-125)/35))
  rr[x,y]=(int(219-9*rise+shade),int(214-4*rise+shade),int(172-8*rise+shade))
 heights.append(row)
base=relief.resize((W,H),Image.Resampling.BICUBIC)
grain=Image.effect_noise((W,H),9).convert('L'); grain=ImageOps.colorize(grain,(190,180,147),(243,235,203));base=Image.blend(base,grain,.13)
woodwash=Image.new('RGB',(W,H),(126,145,105)); wm=forest.resize((W,H),Image.Resampling.BICUBIC).point(lambda p:int(p*.35));base.paste(woodwash,(0,0),wm)
draw=ImageDraw.Draw(base,'RGBA')
def smooth(points):
 out=[]; p=[points[0],*points,points[-1]]
 for i in range(1,len(p)-2):
  a,b,c,d=p[i-1:i+3]
  for j in range(12):
   t=j/12; out.append(tuple(.5*(2*b[q]+(-a[q]+c[q])*t+(2*a[q]-5*b[q]+4*c[q]-d[q])*t*t+(-a[q]+3*b[q]-3*c[q]+d[q])*t*t*t) for q in [0,1]))
 return out+[points[-1]]
paths={f['id']:smooth([M.pixel_ll(p) for p in f['points']]) for f in D['features']}
def line(p,color,width):draw.line(p,fill=color,width=width,joint='curve')
# Creek bottoms are subtle continuous washes, not a river-width blue ribbon.
for f in D['features']:
 if f['kind']=='creek':
  p=paths[f['id']];line(p,(119,146,132,32),65);line(p,(111,133,106,26),36)
# Irregular cultivated clearings, explicitly interpretive. Not a checkerboard.
fields=[]
for cx,cy,rx,ry in [(.13,.27,.08,.055),(.41,.38,.075,.06),(.83,.29,.08,.055),(.38,.70,.07,.06),(.68,.85,.065,.05),(.19,.71,.08,.055),(.48,.52,.06,.05),(.78,.60,.065,.06),(.55,.93,.10,.035)]:
 p=[((cx-.85*rx)*W,(cy-ry)*H),((cx+rx)*W,(cy-.75*ry)*H),((cx+.8*rx)*W,(cy+ry)*H),((cx-rx)*W,(cy+.7*ry)*H)]
 if cover(cx*W,cy*H)>90:continue
 fields.append(p);draw.polygon(p,fill=(180,164,112,75),outline=(113,111,76,85),width=2)
 # Fine plough strokes clipped to the authored polygon, with no square texture repetition.
 fm=Image.new('L',(W,H));ImageDraw.Draw(fm).polygon(p,fill=255);layer=Image.new('RGBA',(W,H));ld=ImageDraw.Draw(layer)
 x0,y0=min(x for x,y in p),min(y for x,y in p);x1,y1=max(x for x,y in p),max(y for x,y in p)
 for yy in range(int(y0)-100,int(y1)+100,11):ld.line([(x0-30,yy),(x1+30,yy+42)],fill=(121,108,72,65),width=1)
 layer.putalpha(ImageChops.multiply(layer.getchannel('A'),fm));base=Image.alpha_composite(base.convert('RGBA'),layer).convert('RGB');draw=ImageDraw.Draw(base,'RGBA')
# Real contours, drawn lightly so relief remains legible beneath the vegetation.
for level in range(110,175,6):
 for y in range(lh-1):
  for x in range(lw-1):
   vals=[heights[y][x],heights[y][x+1],heights[y+1][x+1],heights[y+1][x]];pts=[(x,y),(x+1,y),(x+1,y+1),(x,y+1)]; hits=[]
   for i in range(4):
    j=(i+1)%4
    if (vals[i]<level)==(vals[j]<level):continue
    t=(level-vals[i])/(vals[j]-vals[i]);hits.append(((pts[i][0]+t*(pts[j][0]-pts[i][0]))/(lw-1)*W,(pts[i][1]+t*(pts[j][1]-pts[i][1]))/(lh-1)*H))
   if len(hits)==2:line(hits,(116,108,76,62),1)
# Read the original generated transparent detail sheet. Crop/sizing is asset assembly.
sheet=Image.open(ROOT/'terrain-details-original.png').convert('RGBA'); sprites=[]
for j in range(4):
 for i in range(4):
  sprite=sheet.crop((round(i*sheet.width/4),round(j*sheet.height/4),round((i+1)*sheet.width/4),round((j+1)*sheet.height/4)))
  box=sprite.getchannel('A').getbbox(); sprites.append(sprite.crop(box) if box else sprite)
cache={}
def stamp(idx,x,y,size,angle=0):
 key=(idx,size,angle)
 if key not in cache:
  s=sprites[idx].copy();s.thumbnail((size,size),Image.Resampling.LANCZOS);cache[key]=s.rotate(angle,resample=Image.Resampling.BICUBIC,expand=True)
 s=cache[key];base.paste(s,(int(x-s.width/2),int(y-s.height/2)),s)
# Thousands of individual irregular canopy glyphs, independent of cell boundaries.
trees=0
for i in range(30000):
 x=rng.uniform(0,W);y=rng.uniform(0,H); density=cover(x,y)/255
 if rng.random()>density*.78:continue
 idx=rng.choices([0,1,2,3],[30,38,25,7])[0];stamp(idx,x,y,rng.choice([27,31,35,39,43]),rng.choice([-20,-10,0,10,20]));trees+=1
# Occasional sparse margin trees add a natural transition, with no hex-shaped forest edge.
for i in range(2000):
 x=rng.uniform(0,W);y=rng.uniform(0,H)
 if 15<cover(x,y)<125 and rng.random()<.4:stamp(rng.choice([0,2,6]),x,y,rng.choice([24,28,32]),0)
draw=ImageDraw.Draw(base,'RGBA')
for f in D['features']:
 p=paths[f['id']]
 if f['kind']=='creek':
  line(p,(95,110,96,230),8);line(p,(122,161,164,255),4);line(p,(183,205,187,255),1)
 elif f['kind']=='road':
  line(p,(115,100,65,110),15);line(p,(174,145,94,255),10);line(p,(221,198,143,255),6)
 else:
  line(p,(133,125,96,220),15)
  distance=0
  for (ax,ay),(bx,by) in zip(p,p[1:]):
   length=math.hypot(bx-ax,by-ay)
   if length<.01:continue
   nx,ny=-(by-ay)/length,(bx-ax)/length
   for j in range(int(distance),int(length),9):
    x=ax+(bx-ax)*j/length;y=ay+(by-ay)*j/length;line([(x-5*nx,y-5*ny),(x+5*nx,y+5*ny)],(80,74,55,255),2)
   distance=(distance-length)%9
   for off in [-2,2]:line([(ax+nx*off,ay+ny*off),(bx+nx*off,by+ny*off)],(65,70,62,255),2)
def intersect(a,b,c,d):
 rx,ry=b[0]-a[0],b[1]-a[1];sx,sy=d[0]-c[0],d[1]-c[1];den=rx*sy-ry*sx
 if abs(den)<1e-8:return None
 qx,qy=c[0]-a[0],c[1]-a[1];t=(qx*sy-qy*sx)/den;u=(qx*ry-qy*rx)/den
 return (a[0]+t*rx,a[1]+t*ry) if 0<=t<=1 and 0<=u<=1 else None
crossings=[]
for f in [f for f in D['features'] if f['kind'] in ['road','rail']]:
 for creek in [f for f in D['features'] if f['kind']=='creek']:
  for a,b in zip(paths[f['id']],paths[f['id']][1:]):
   for c,d in zip(paths[creek['id']],paths[creek['id']][1:]):
    hit=intersect(a,b,c,d)
    if hit is None or not(0<=hit[0]<W and 0<=hit[1]<H):continue
    if any(math.dist(hit,p)<8 for p in crossings):continue
    crossings.append(hit);x,y=hit;dx,dy=b[0]-a[0],b[1]-a[1];le=math.hypot(dx,dy);dx,dy=dx/le,dy/le
    line([(x-10*dx,y-10*dy),(x+10*dx,y+10*dy)],(152,124,81,255),13)
    for off in [-7,7]:line([(x-10*dx-dy*off,y-10*dy+dx*off),(x+10*dx-dy*off,y+10*dy+dx*off)],(87,75,52,255),2)
# Tiny original roof/building glyphs along the schematic period town streets.
city=M.project(-88.5223,34.9343);buildings=0
def segment_distance(p,a,b):
 dx,dy=b[0]-a[0],b[1]-a[1];t=max(0,min(1,((p[0]-a[0])*dx+(p[1]-a[1])*dy)/(dx*dx+dy*dy or 1)))
 return math.hypot(p[0]-a[0]-t*dx,p[1]-a[1]-t*dy)
building_boxes=[]
for yy in [-260,-200,-100,-40,60,120,220,280]:
 for xx in [-390,-275,-220,-110,-55,55,110,220,275,390]:
  if rng.random()<.12:continue
  x,y=M.pixel_m(city[0]+xx,city[1]+yy)
  clearance=min(segment_distance((x,y),a,b) for feature in D['features'] if feature['kind'] in ['road','rail'] for a,b in zip(paths[feature['id']],paths[feature['id']][1:]))
  if clearance<24:continue
  size=rng.choice([23,26,29]);stamp(rng.choice([8,9,10]),x,y,size,0);building_boxes.append(dict(x=x,y=y,size=size,routeClearance=clearance));buildings+=1
  # Small fenced kitchen gardens.
  draw=ImageDraw.Draw(base,'RGBA');draw.rectangle((x+15,y+10,x+38,y+29),outline=(114,115,80,160),width=1)
  for d in [14,19,24]:line([(x+17,y+d),(x+36,y+d)],(126,137,91,160),1)
cx,cy=M.pixel_m(*city);stamp(13,cx-60,cy+65,44,0)
for i in range(10):stamp(14,cx+80+i*14,cy+60+i*10.5,18,-35)
# Freeze an unlabelled master for native tile graphics; labels are independent, never mirrored.
base.save(ROOT/'corinth-terrain-master.jpg',quality=95,subsampling=0)
hexwidth=2*M.RAD*M.WORLD_TO_M*M.PIXELS_PER_METRE
mask=Image.new('L',(144,144));md=ImageDraw.Draw(mask);hh=144*math.sqrt(3)/2
md.polygon([(0,72),(36,72-hh/2),(108,72-hh/2),(144,72),(108,72+hh/2),(36,72+hh/2)],fill=255)
for c in D['cells']:
 x,y=M.pixel_m(*M.centre(c['x'],c['y']));half=hexwidth/2
 tile=base.crop((round(x-half),round(y-half),round(x-half)+round(hexwidth),round(y-half)+round(hexwidth))).resize((144,144),Image.Resampling.LANCZOS).convert('RGBA');tile.putalpha(mask);tile.save(ART/(c['profile']+'.png'))
with (MOD/'CSV/Tiles.csv').open('w',newline='',encoding='utf-8') as f:
 wr=csv.writer(f);wr.writerow(['Season','Name','Type','FilterType','MPCost','DamageModificator','Bridge','Railroad','Capturable'])
 for c in D['cells']:wr.writerow(['Summer',c['profile'],c['type'],'FilterAll',c['mp'],c['defense'],str(c['bridge']).lower(),str(c['rail']).lower(),'true'])
(MOD/'CSV/Countries.csv').write_text('Country\nSH26 Union\nSH26 Confederacy\n')
art=base.copy();draw=ImageDraw.Draw(art,'RGBA');font=ImageFont.truetype('C:/Windows/Fonts/georgia.ttf',42);cityfont=ImageFont.truetype('C:/Windows/Fonts/georgiab.ttf',68)
for lm in D['landmarks']:
 x,y=M.pixel_m(*M.centre(*lm['cell']));name=lm['name'];y+=(-105 if lm['kind']=='place' else 55 if lm['kind']=='junction' else -42)
 if name.startswith('To Bethel'):y=max(y,310)
 # Keep labels within the crop; separate city name and the crossover annotation.
 box=draw.textbbox((0,0),name,font=cityfont if lm['kind']=='place' else font);tw=box[2]-box[0]
 x=max(tw/2+24,min(W-tw/2-24,x));y=max(48,min(H-55,y))
 draw.text((x,y),name,font=cityfont if lm['kind']=='place' else font,anchor='mm',fill=(49,62,44),stroke_width=4,stroke_fill=(231,225,191))
art.save(MOD/'Overlays'/D['overlay']['file'],quality=95,subsampling=0)
preview=art.copy();pd=ImageDraw.Draw(preview);pd.rounded_rectangle((38,32,1290,180),radius=12,fill=(232,226,197),outline=(124,119,87),width=2)
pd.text((70,53),'CORINTH — THE ARMY DEPARTS',font=ImageFont.truetype('C:/Windows/Fonts/georgiab.ttf',44),fill=(50,65,47))
pd.text((74,117),'3 APRIL 1862  /  150 YARDS PER HEX  /  TERRAIN STUDY',font=ImageFont.truetype('C:/Windows/Fonts/georgia.ttf',27),fill=(76,82,56))
pd.line([(W-105,190),(W-105,75)],fill=(61,73,51),width=4);pd.polygon([(W-105,61),(W-118,88),(W-92,88)],fill=(61,73,51));pd.text((W-105,35),'N',font=font,anchor='mm',fill=(61,73,51))
sx,sy=80,H-105;bar=1760*M.PIXELS_PER_METRE*.9144
pd.line([(sx,sy),(sx+bar,sy)],fill=(66,75,52),width=5)
for t in [0,.5,1]:pd.line([(sx+bar*t,sy-10),(sx+bar*t,sy+10)],fill=(66,75,52),width=3)
pd.text((sx,sy-35),'0',font=font,anchor='lm',fill=(55,69,48));pd.text((sx+bar,sy-35),'1 MILE',font=font,anchor='rm',fill=(55,69,48))
preview.thumbnail((1700,1700));preview.save(ROOT/'corinth-map-preview.jpg',quality=94)
# Game-scale detail, with a subtle optional grid for judging brigade counter room.
detail=art.crop((int(cx-650),int(cy-650),int(cx+850),int(cy+650)))
detail.save(ROOT/'corinth-town-detail.jpg',quality=95)
terrain=Image.new('RGB',(1400,600),(231,226,195));terrain.paste(art.crop((600,350,1300,950)),(0,0));terrain.paste(art.crop((2200,1800,2900,2400)),(700,0));terrain.save(ROOT/'woodland-and-creek-detail.jpg',quality=95)
(MOD/'Manifest.json').write_text(json.dumps(dict(modName='A Nation Asunder - Shiloh - Corinth Terrain Study',modVersion='0.1-terrain',modAuthor='A Nation Asunder',supportedGameVersion='8.5.2+',dependencies='None',modDescription='Focused brigade-scale Corinth departure terrain. Original continuous illustrated spring artwork. Editor terrain study; forces, AI and campaign links pending.'),indent=2))
stats=dict(trees=trees,schematicBuildings=buildings,artCrossings=len(crossings),nativeHexes=len(D['cells']),nativeProfiles=len(D['cells']),hexBasedForestStamping=False,minimumHouseRouteClearance=min(b['routeClearance'] for b in building_boxes),sourceSpriteSheet='terrain-details-original.png',sourceCover='interpretive continuous mask, not a surveyed 1862 boundary',nativeClientAcceptance='NOT RUN')
(ROOT/'evidence/art-build.json').write_text(json.dumps(stats,indent=2));print(json.dumps(stats))
