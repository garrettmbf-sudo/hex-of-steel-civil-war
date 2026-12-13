"""One geographic source for native cells, route joins, place labels and artwork."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import json,math,random
ROOT=Path(__file__).resolve().parents[1]; OUT=ROOT/'data'; OUT.mkdir(parents=True,exist_ok=True)
G=json.loads((ROOT/'reference/geography.json').read_text(encoding='utf-8'))
COLS,ROWS=44,40; YARDS=150; METRES=137.16; LAT0=34.924; LON0=-88.550
DX=math.sqrt(3)/2; WX=5.1*DX; WY=5.1; RAD=5.1/math.sqrt(3)
WIDTH_M=(COLS-1)*DX*METRES+METRES*2/math.sqrt(3); HEIGHT_M=(ROWS+.5)*METRES
PIXELS_PER_METRE=.78
WORLD_TO_M=METRES/5.1
X0=-RAD; Y0=-2.55; Y1=ROWS*5.1
PW=math.ceil(((COLS-1)*WX+2*RAD)*WORLD_TO_M*PIXELS_PER_METRE)
PH=math.ceil((Y1-Y0)*WORLD_TO_M*PIXELS_PER_METRE)
def project(lon,lat):return ((lon-LON0)*111320*math.cos(math.radians(35)),(lat-LAT0)*111320)
def pixel_m(x,y):return ((x-X0*WORLD_TO_M)*PIXELS_PER_METRE,(Y1*WORLD_TO_M-y)*PIXELS_PER_METRE)
def pixel_ll(p):return pixel_m(*project(*p))
def centre(x,y):return x*DX*METRES,(y+(.5 if x%2==0 else 0))*METRES
def geographic(x,y):
 a,b=centre(x,y);return LON0+a/(111320*math.cos(math.radians(35))),LAT0+b/111320
def neighbors(k):
 x,y=k; offsets=[(0,1),(1,1 if x%2==0 else 0),(1,0 if x%2==0 else -1),(0,-1),(-1,0 if x%2==0 else -1),(-1,1 if x%2==0 else 0)]
 return [(x+a,y+b) for a,b in offsets if 0<=x+a<COLS and 0<=y+b<ROWS]
def nearest(lon,lat):
 a,b=project(lon,lat);x=round(a/(DX*METRES)); choices=[]
 for xx in range(max(0,x-1),min(COLS,x+2)):
  yy=round(b/METRES-(.5 if xx%2==0 else 0))
  for y in range(max(0,yy-1),min(ROWS,yy+2)):choices.append((xx,y))
 return min(choices,key=lambda k:math.dist(centre(*k),(a,b))) if choices else None
dem=Image.open(ROOT/'reference/elevation.tif'); extent=json.loads((ROOT/'reference/elevation.json').read_text())['extent']
def height(lon,lat):
 x=max(0,min(dem.width-1,(lon-extent['xmin'])/(extent['xmax']-extent['xmin'])*(dem.width-1)))
 y=max(0,min(dem.height-1,(extent['ymax']-lat)/(extent['ymax']-extent['ymin'])*(dem.height-1)))
 a,b=int(x),int(y)
 return sum(dem.getpixel((min(a+i,dem.width-1),min(b+j,dem.height-1)))*(x-a if i else 1-x+a)*(y-b if j else 1-y+b) for i in [0,1] for j in [0,1])
def visible(points):
 return any(-300<=project(*p)[0]<=WIDTH_M+300 and -300<=project(*p)[1]<=HEIGHT_M+300 for p in points)
features=[]
for i,r in enumerate(G['routes']):
 if visible(r['points']): features.append(dict(id=f"route-{i}",kind=r['kind'],name=' / '.join(r['names']),points=r['points'],source=r['source']))
for c in G['creeks']:
 if visible(c['points']):features.append(dict(id='creek-'+c['name'].lower().replace(' ','-'),kind='creek',name=c['name'],points=c['points'],source='attached regional interpretation; channel detail not independently surveyed'))
# The supplied regional Phillips trace continues into the Bridge Creek drainage.
# Preserve the source name without silently asserting the entire arc has one verified historic name.
for f in features:
 if f['kind']=='creek':f['labelNote']='Regional source calls this Phillips Creek; southern continuation / Bridge Creek naming requires local-map confirmation.'
city=project(-88.5223,34.9343)
# A small schematic street grid; no modern street names or later earthworks.
for dx in [-330,-165,0,165,330]:
 a=(city[0]+dx,city[1]-360);b=(city[0]+dx,city[1]+400)
 def ll(p):return [LON0+p[0]/(111320*math.cos(math.radians(35))),LAT0+p[1]/111320]
 features.append(dict(id='town-ns-'+str(dx),kind='road',name='Corinth street',points=[ll(a),ll(b)],source='schematic period town grid; not surveyed individual streets'))
for dy in [-300,-140,20,180,340]:
 features.append(dict(id='town-ew-'+str(dy),kind='road',name='Corinth street',points=[ll((city[0]-420,city[1]+dy)),ll((city[0]+420,city[1]+dy))],source='schematic period town grid; not surveyed individual streets'))
cells={}
for x in range(COLS):
 for y in range(ROWS):
  lon,lat=geographic(x,y); cells[x,y]=dict(x=x,y=y,lon=lon,lat=lat,elevation_m=round(height(lon,lat),2),road=False,rail=False,creek=False,bridge=False)
edges={k:set() for k in ['road','rail','creek']}
for f in features:
 ordered=[]
 for a,b in zip(f['points'],f['points'][1:]):
  am,bm=project(*a),project(*b);steps=max(1,math.ceil(math.dist(am,bm)/20))
  for i in range(steps+1):
   t=i/steps; p=[a[j]*(1-t)+b[j]*t for j in [0,1]]; m=project(*p)
   if not (-METRES/2<=m[0]<=(COLS-.5)*DX*METRES and -METRES/2<=m[1]<=(ROWS-.25)*METRES):continue
   k=nearest(*p)
   if k is None or (ordered and k==ordered[-1]):continue
   if ordered and k not in neighbors(ordered[-1]):
    while k not in neighbors(ordered[-1]):
     n=min(neighbors(ordered[-1]),key=lambda q:math.dist(centre(*q),centre(*k)))
     if n in ordered[-2:]:raise ValueError('route interpolation loop')
     edges[f['kind']].add(tuple(sorted((ordered[-1],n))));ordered.append(n)
   if ordered:edges[f['kind']].add(tuple(sorted((ordered[-1],k))))
   ordered.append(k)
 for k in ordered:cells[k][f['kind']]=True
 f['cells']=[list(k) for k in ordered]
# Continuous interpretive vegetation mask. Geometry is independent of the hex lattice.
S=640; forest=Image.new('L',(S,S)); fd=ImageDraw.Draw(forest);rng=random.Random(18620403)
groves=[(.12,.12,.23,.25),(.08,.55,.22,.29),(.19,.88,.24,.18),(.53,.77,.18,.27),(.70,.42,.22,.26),(.88,.82,.27,.24),(.94,.20,.20,.28),(.46,.12,.16,.19)]
for cx,cy,rx,ry in groves:
 rx*=.75;ry*=.75
 p=[]
 for i in range(36):
  a=i/36*math.tau; r=.85+rng.random()*.25
  p.append(((cx+math.cos(a)*rx*r)*S,(cy+math.sin(a)*ry*r)*S))
 fd.polygon(p,fill=220)
def maskpos(m):
 x,y=pixel_m(*m);return x/PW*S,y/PH*S
cx,cy=maskpos(city);fd.ellipse((cx-80,cy-72,cx+80,cy+72),fill=0)
for f in features:
 if f['kind'] in ['road','rail']:fd.line([maskpos(project(*p)) for p in f['points']],fill=0,width=9 if f['kind']=='road' else 6)
forest=forest.filter(ImageFilter.GaussianBlur(5))
forest.save(OUT/'woodland-mask.png')
for k,c in cells.items():
 m=centre(*k); p=maskpos(m); samples=[]
 for a,b in [(0,0),(-4,0),(4,0),(0,-4),(0,4)]:samples.append(forest.getpixel((max(0,min(S-1,int(p[0]+a))),max(0,min(S-1,int(p[1]+b))))))
 wood=sum(samples)/len(samples)>100; town=abs(m[0]-city[0])<390 and abs(m[1]-city[1])<350
 slope=max(abs(c['elevation_m']-cells[n]['elevation_m']) for n in neighbors(k));c['slope_proxy_m']=round(slope,2)
 c['cover']='town' if town else 'woods' if wood else 'pasture'
 c['hill']=slope>5.5;c['bridge']=c['creek'] and (c['road'] or c['rail'])
 c['mp']=1 if c['road'] else 3 if wood else 2 if c['hill'] else 1
 if c['creek']:c['mp']+=1
 c['defense']=18 if town else 15 if wood else 8 if c['hill'] else 0
 c['type']='Road' if c['road'] else 'City' if town else 'Forest' if wood else 'Hill' if c['hill'] else 'Plain'
 c['profile']=f"SH26 Corinth {c['cover']} x{k[0]:02d}y{k[1]:02d}"
landmarks=[dict(name='Corinth',cell=list(nearest(-88.5223,34.9343)),kind='place'),dict(name='Railroad Crossover',cell=list(nearest(-88.5223,34.9343)),kind='junction'),dict(name='To Monterey / Ridge Road',cell=list(nearest(-88.5115,34.970)),kind='functional exit'),dict(name='To Farmington',cell=list(nearest(-88.4945,34.9394)),kind='functional exit'),dict(name='To Bethel — Mobile & Ohio R.R.',cell=list(nearest(-88.5293,34.970)),kind='rail corridor'),dict(name='Memphis & Charleston R.R.',cell=list(nearest(-88.5405,34.942)),kind='rail corridor'),dict(name='Phillips Creek',cell=list(nearest(-88.5376,34.9647)),kind='regional source water name')]
model=dict(id='SH26-Corinth-Departure-01',title='ANA - Shiloh - Corinth Departure - Terrain v0.1',columns=COLS,rows=ROWS,yardsPerHex=YARDS,date='1862-04-03',origin=dict(lon=LON0,lat=LAT0),overlay=dict(file='ana-shiloh-corinth-01.jpg',posX=X0,posY=Y0,scale=100/(WORLD_TO_M*PIXELS_PER_METRE),pixelsPerUnit=WORLD_TO_M*PIXELS_PER_METRE,width=PW,height=PH),cells=list(cells.values()),features=features,landmarks=landmarks,edges={k:[[list(a),list(b)] for a,b in sorted(es)] for k,es in edges.items()},nativeHeightOrLOS=False,uncertainties=['regional road/channel georeferencing inherited, not independently surveyed','interpretive field/woodland margins','schematic town street grid and individual buildings','Phillips/Bridge Creek naming south of the northward bend'])
(OUT/'terrain.json').write_text(json.dumps(model,indent=2),encoding='utf-8')
print(json.dumps(dict(hexes=len(cells),widthPixels=PW,heightPixels=PH,features=len(features),creeks=sum(c['creek'] for c in cells.values()),woods=sum(c['cover']=='woods' for c in cells.values()),footprintMiles=[WIDTH_M/1609.344,HEIGHT_M/1609.344])))
if __name__=='__main__':
 guide=Image.new('RGB',(PW,PH),(224,219,178));d=ImageDraw.Draw(guide)
 guide.paste((145,163,114),(0,0,PW,PH),forest.resize((PW,PH)))
 for f in features:
  p=[pixel_ll(a) for a in f['points']]; color=(74,133,152) if f['kind']=='creek' else (93,77,57) if f['kind']=='rail' else (188,140,79)
  d.line(p,fill=color,width=8 if f['kind']=='creek' else 11)
 guide.thumbnail((1500,1500));guide.save(OUT/'registration-guide.png')
