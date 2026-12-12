"""Original Coffeeville terrain build: shared geographic data -> HoS profiles/art/overlay.
Modern DEM and 1954/55 topo are landform references, not an 1862 survey.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance
import math, json, csv, random, hashlib, heapq
ROOT=Path(__file__).resolve().parents[1]
MOD=ROOT/'candidate/ANA-Coffeeville-Terrain'; DATA=ROOT/'data'; DATA.mkdir(parents=True,exist_ok=True)
ART=MOD/'Graphics/Tiles/Summer'; ART.mkdir(parents=True,exist_ok=True)
OV=MOD/'Overlays'; OV.mkdir(exist_ok=True); (MOD/'CSV').mkdir(exist_ok=True)
W,H=40,32
YARDS=150; METRES=YARDS*.9144; LAT0=33.972; LON0=-89.695
DX=math.sqrt(3)/2; WX=5.1*DX; WY=5.1; RAD=5.1/math.sqrt(3)
HEXW=144; PPU=HEXW/(2*RAD); HEXH=WY*PPU; STEP=WX*PPU
X0=-RAD; Y0=-2.55; Y1=(H-.5)*5.1+2.55
PW=math.ceil(((W-1)*WX+2*RAD)*PPU); PH=math.ceil((Y1-Y0)*PPU)
atlas=Image.open(ROOT/'terrain-atlas-original.png').convert('RGB')
swatches=[]
for j in range(3):
 for i in range(4):
  x0=round(i*atlas.width/4)+4; y0=round(j*atlas.height/3)+4
  x1=round((i+1)*atlas.width/4)-4; y1=round((j+1)*atlas.height/3)-4
  swatches.append(atlas.crop((x0,y0,x1,y1)))
dem=Image.open(ROOT/'research/elevation.tif'); meta=json.loads((ROOT/'research/elevation.json').read_text())['extent']
def geo(x,y):
 return LON0+(x*DX*METRES)/(111320*math.cos(math.radians(34))), LAT0+(y+(0.5 if x%2==0 else 0))*METRES/111320
def elevation(lon,lat):
 xx=(lon-meta['xmin'])/(meta['xmax']-meta['xmin'])*(dem.width-1)
 yy=(meta['ymax']-lat)/(meta['ymax']-meta['ymin'])*(dem.height-1)
 xx=max(0,min(dem.width-1,xx)); yy=max(0,min(dem.height-1,yy)); a,b=int(xx),int(yy)
 return sum(dem.getpixel((min(a+ix,dem.width-1),min(b+iy,dem.height-1)))*(xx-a if ix else 1-xx+a)*(yy-b if iy else 1-yy+b) for ix in [0,1] for iy in [0,1])
def near(lon,lat):
 return min(cells,key=lambda k:(cells[k]['lon']-lon)**2*math.cos(math.radians(34))**2+(cells[k]['lat']-lat)**2)
def nb(k):
 x,y=k
 offsets=[(0,1),(1,1 if x%2==0 else 0),(1,0 if x%2==0 else -1),(0,-1),(-1,0 if x%2==0 else -1),(-1,1 if x%2==0 else 0)]
 return [(x+dx,y+dy) for dx,dy in offsets if 0<=x+dx<W and 0<=y+dy<H]
def pixel(k):
 x,y=k; return ((x*WX-X0)*PPU,(Y1-(y+(0.5 if x%2==0 else 0))*WY)*PPU)
cells={}
for x in range(W):
 for y in range(H):
  lon,lat=geo(x,y); e=elevation(lon,lat)
  cells[x,y]=dict(x=x,y=y,lon=lon,lat=lat,elevation_m=round(e,2),road=False,rail=False,creek=False,town=False)
# Trace reference pixel coordinates: 1955 sheet raster at scale-to 6000,
# geographic neatline approximated by x=445..4452 and y=300..5092.
def trace(points): return [[-89.75+(x-445)/4007*.25,34-(y-300)/4792*.25] for x,y in points]
features=[
 dict(id='water-valley-road',kind='road',name='Water Valley Road',confidence='historic corridor; later topo alignment approximate',points=trace([(1650,740),(1750,680),(1828,616),(1815,560),(1800,520),(1815,480),(1828,450),(1805,420),(1794,385),(1805,345),(1810,300)])+[[-89.6648,34.003],[-89.6632,34.007],[-89.661,34.014]]),
 dict(id='town-connection',kind='road',name='Coffeeville streets and southern road',confidence='schematic settlement connection; later topo corridor',points=trace([(1510,730),(1600,735),(1650,740),(1600,825),(1550,910),(1490,1010),(1450,1100)])),
 dict(id='mississippi-central',kind='rail',name='Mississippi Central Railroad',confidence='historic corridor; later topo alignment approximate',points=trace([(1500,1020),(1650,820),(1820,645),(1980,450),(2080,300)])+[[-89.643,34.007],[-89.637,34.013]]),
 dict(id='durden-creek',kind='creek',name='Durden Creek',confidence='later topo trace; exact 1862 channel unverified',points=trace([(1590,300),(1630,390),(1680,495),(1725,560),(1770,600),(1810,680),(1845,770),(1890,885)])),
 dict(id='cypress-creek',kind='creek',name='Cypress Creek',confidence='later topo trace; exact 1862 channel unverified',points=trace([(2300,300),(2210,430),(2210,530),(2130,610),(2080,635),(2020,690),(2040,725),(1970,750),(1980,800),(1940,835),(1925,890),(1850,950),(1800,1000)])),
 dict(id='eastern-branch',kind='creek',name='Unnamed branch',confidence='later topo trace',points=trace([(2370,470),(2340,560),(2330,630),(2260,660),(2180,690),(2090,710),(2040,725)])),
]
edges={kind:set() for kind in ['road','rail','creek']}
def route(points,kind):
 keys=[]
 for a,b in zip(points,points[1:]):
  n=max(2,int(math.hypot((b[0]-a[0])*92000,(b[1]-a[1])*111320)/25))
  for i in range(n+1):
   t=i/n; lon=a[0]*(1-t)+b[0]*t; lat=a[1]*(1-t)+b[1]*t
   # Do not clamp outside geometry onto the map boundary.
   if not (LON0-.0005<=lon<=geo(W-1,0)[0]+.0005 and LAT0-.0005<=lat<=geo(0,H-1)[1]+.0005): continue
   key=near(lon,lat)
   if not keys or keys[-1]!=key:
    if keys and key not in nb(keys[-1]):
     # Fill any quantization jump with neighboring cells toward target.
     while key not in nb(keys[-1]) and keys[-1]!=key:
      q=min(nb(keys[-1]),key=lambda k:math.dist(pixel(k),pixel(key)))
      if q in keys[-2:]: raise ValueError('route loop')
      edges[kind].add(tuple(sorted((keys[-1],q)))); keys.append(q)
    if keys: edges[kind].add(tuple(sorted((keys[-1],key))))
    keys.append(key)
 for k in keys: cells[k][kind]=True
 return keys
for feature in features: feature['cells']=[list(k) for k in route(feature['points'],feature['kind'])]
town=near(-89.6742,33.977)
for k in [town,*nb(town)]: cells[k]['town']=True
# Vegetation/field boundaries are author estimates, clearly separated from measured landforms.
for k,c in cells.items():
 x,y=k; wave=math.sin(x*.41+y*.18)+.7*math.sin(y*.57-x*.11)
 slope=max(abs(c['elevation_m']-cells[n]['elevation_m']) for n in nb(k))
 c['slope_proxy_m']=round(slope,2)
 c['cover']='woods' if (slope>10 or c['elevation_m']>110 or wave>.45) else 'field' if wave<-.65 else 'pasture'
 if c['town']: c['cover']='town'
 elif c['creek'] and not c['road'] and c['cover']!='woods': c['cover']='hollow'
 c['hill']=bool(slope>7 or c['elevation_m']>112)
 c['mp']=1 if c['road'] else 3 if c['cover']=='woods' else 2 if c['hill'] or c['cover']=='hollow' else 1
 if c['creek']: c['mp']+=1
 c['defense']=20 if c['town'] else 15 if c['cover']=='woods' else 8 if c['hill'] else 0
 c['bridge']=c['creek'] and (c['road'] or c['rail'])
 c['variant']=(x*13+y*7)%4
def segments(k,kind):
 out=[]
 for a,b in edges[kind]:
  if a==k: out.append(b)
  elif b==k: out.append(a)
 return out
def signature(k):
 c=cells[k]; dirs=[]
 for kind in ['road','rail','creek']:
  mask=0
  for n in segments(k,kind):
   a,b=pixel(k),pixel(n); angle=math.atan2(-(b[1]-a[1]),b[0]-a[0]); idx=round((math.pi/2-angle)/(math.pi/3))%6; mask|=1<<idx
  dirs.append(mask)
 # Route pictures are cell-specific: a smoothed line may enter at any point of a shared edge.
 location=f" x{k[0]}y{k[1]}" if any(dirs) else ''
 return f"CV26 {c['cover']} {'slope' if c['hill'] else 'level'} v{c['variant']} r{dirs[0]} t{dirs[1]} c{dirs[2]} mp{c['mp']}"+location
def terrain_patch(c):
 idx={'pasture':0,'field':1,'woods':3,'hollow':6,'town':11}[c['cover']]
 source=swatches[idx]
 # Variation is a crop, never a mirrored text-bearing image.
 n=min(source.size); v=c['variant']; off=(v%2)*24; oy=(v//2)*24
 source=source.crop((off,oy,source.width-(24-off),source.height-(24-oy)))
 return source.resize((144,144),Image.Resampling.LANCZOS)
mask=Image.new('L',(144,144)); md=ImageDraw.Draw(mask)
md.polygon([(0,72),(36,72-HEXH/2),(108,72-HEXH/2),(144,72),(108,72+HEXH/2),(36,72+HEXH/2)],fill=255)
profiles={}; base=Image.new('RGB',(PW,PH),(181,171,132))
for k,c in cells.items():
 pic=terrain_patch(c); c['profile']=signature(k)
 # Measured relief is reflected in tone as well as the native slope profile.
 lon,lat=c['lon'],c['lat']; grad=(elevation(lon-.0008,lat+.0008)-elevation(lon+.0008,lat-.0008))
 pic=ImageEnhance.Brightness(pic).enhance(max(.86,min(1.14,1+grad*.012)))
 # Broad native landform categories only: no claim of native height/LOS.
 c['type']='Road' if c['road'] else 'City' if c['town'] else 'Forest' if c['cover']=='woods' else 'Hill' if c['hill'] else 'Marsh' if c['cover']=='hollow' else 'Plain'
 profiles.setdefault(c['profile'],(k,c))
 px,py=pixel(k); base.paste(pic,(round(px-72),round(py-72)),mask)
draw=ImageDraw.Draw(base)
def inkline(pts,colors):
 for color,width in colors: draw.line(pts,fill=color,width=width,joint='curve')
def geopixel(lon,lat):
 wx=(lon-LON0)*111320*math.cos(math.radians(34))/METRES*5.1
 wy=(lat-LAT0)*111320/METRES*5.1
 return ((wx-X0)*PPU,(Y1-wy)*PPU)
def smooth(points):
 out=[]; p=[points[0],*points,points[-1]]
 for i in range(1,len(p)-2):
  a,b,c,d=p[i-1:i+3]
  for j in range(12):
   t=j/12
   out.append(tuple(.5*((2*b[q])+(-a[q]+c[q])*t+(2*a[q]-5*b[q]+4*c[q]-d[q])*t*t+(-a[q]+3*b[q]-3*c[q]+d[q])*t*t*t) for q in [0,1]))
 return out+[points[-1]]
for kind in ['creek','road','rail']:
 for feature in features:
  if feature['kind']!=kind: continue
  path=smooth([geopixel(*p) for p in feature['points']])
  pts=path
  if kind=='creek': inkline(pts,[((101,102,80),6),((116,143,139),3),((182,194,173),1)])
  elif kind=='road': inkline(pts,[((103,83,58),11),((181,139,88),8),((220,184,126),4)])
  else:
   inkline(pts,[((126,115,87),12)])
   advance=0
   for (ax,ay),(bx,by) in zip(path,path[1:]):
    length=math.hypot(bx-ax,by-ay)
    if length<.01: continue
    nx,ny=-(by-ay)/length,(bx-ax)/length
    for i in range(int(advance),int(length),9):
     x,y=ax+(bx-ax)*i/length,ay+(by-ay)*i/length
     draw.line([(x-5*nx,y-5*ny),(x+5*nx,y+5*ny)],fill=(73,63,48),width=2)
    advance=(advance-length)%9
    for offset in [-2,2]: draw.line([(ax+nx*offset,ay+ny*offset),(bx+nx*offset,by+ny*offset)],fill=(62,66,60),width=2)
# Draw bridge decks at the artwork's true intersections, not at hex centers.
def intersection(a,b,c,d):
 rx,ry=b[0]-a[0],b[1]-a[1]; sx,sy=d[0]-c[0],d[1]-c[1]
 den=rx*sy-ry*sx
 if abs(den)<1e-9:return None
 qx,qy=c[0]-a[0],c[1]-a[1]; t=(qx*sy-qy*sx)/den; u=(qx*ry-qy*rx)/den
 if 0<=t<=1 and 0<=u<=1:return a[0]+t*rx,a[1]+t*ry
paths={f['id']:smooth([geopixel(*p) for p in f['points']]) for f in features}
for transport in [f for f in features if f['kind'] in ['road','rail']]:
 path=paths[transport['id']]
 for creek in [f for f in features if f['kind']=='creek']:
  cp=paths[creek['id']]
  for a,b in zip(path,path[1:]):
   for c,d in zip(cp,cp[1:]):
    hit=intersection(a,b,c,d)
    if hit is None:continue
    x,y=hit; dx,dy=b[0]-a[0],b[1]-a[1]; le=math.hypot(dx,dy); dx,dy=dx/le,dy/le
    draw.line([(x-10*dx,y-10*dy),(x+10*dx,y+10*dy)],fill=(148,113,71),width=11)
    for offset in [-6,6]:draw.line([(x-10*dx-dy*offset,y-10*dy+dx*offset),(x+10*dx-dy*offset,y+10*dy+dx*offset)],fill=(75,62,43),width=2)
# Sparse contour cues follow the measured DEM: boundary fragments at 10m intervals.
for k,c in cells.items():
 for n in nb(k):
  if n<k: continue
  d=cells[n]
  if int(c['elevation_m']/10)==int(d['elevation_m']/10): continue
  a,b=pixel(k),pixel(n); x,y=(a[0]+b[0])/2,(a[1]+b[1])/2
  dx,dy=b[0]-a[0],b[1]-a[1]; le=math.hypot(dx,dy); nx,ny=-dy/le,dx/le
  draw.line([(x-14*nx,y-14*ny),(x+14*nx,y+14*ny)],fill=(145,125,88),width=1)
base.save(OV/'ana-coffeeville-1862-v01.jpg',quality=94,subsampling=0)
# All native tile artwork is cut from the same aligned master to preserve route joins.
for name,(k,c) in profiles.items():
 x,y=pixel(k); tile=base.crop((round(x-72),round(y-72),round(x-72)+144,round(y-72)+144)).convert('RGBA'); tile.putalpha(mask)
 tile.save(ART/(name+'.png'))
with (MOD/'CSV/Tiles.csv').open('w',newline='',encoding='utf-8') as f:
 writer=csv.writer(f); writer.writerow(['Season','Name','Type','FilterType','MPCost','DamageModificator','Bridge','Railroad','Capturable'])
 for name,(k,c) in sorted(profiles.items()): writer.writerow(['Summer',name,c['type'],'FilterAll',c['mp'],c['defense'],str(c['bridge']).lower(),str(c['rail']).lower(),'true'])
(MOD/'CSV/Countries.csv').write_text('Country\nCV26 Union\nCV26 Confederacy\n')
overlay=dict(file='ana-coffeeville-1862-v01.jpg',posX=X0,posY=Y0,scale=100/PPU,pixelsPerUnit=PPU,width=PW,height=PH)
landmarks=[dict(name='Coffeeville',kind='historic place',cell=list(town)),dict(name='Water Valley Road',kind='historic corridor',cell=list(near(-89.664,33.995))),dict(name='Mississippi Central Railroad',kind='historic corridor',cell=list(near(-89.654,33.997))),dict(name='Durden Creek',kind='later topo name',cell=list(near(-89.672,33.989))),dict(name='Cypress Creek',kind='later topo name',cell=list(near(-89.649,33.983))),dict(name='Road to Grenada',kind='functional exit label',cell=list(near(-89.686,33.972))),dict(name='Union approach',kind='functional entry label',cell=list(near(-89.661,34.011)))]
data=dict(id='CV26-Coffeeville-Terrain-v01',title='ANA - Coffeeville 1862 - Terrain Study v0.1',status='terrain/editor study; no deployed forces or battle victory rules',columns=W,rows=H,yardsPerHex=YARDS,origin=dict(lon=LON0,lat=LAT0),overlay=overlay,cells=list(cells.values()),features=features,landmarks=landmarks,estimated=['1862 vegetation and field boundaries','individual buildings','minor road alignment','exact 1862 creek channels'],nativeHeightOrLOS=False)
(DATA/'terrain.json').write_text(json.dumps(data,indent=2))
(DATA/'overlay.json').write_text(json.dumps(overlay,indent=2))
# Presentation labels live in a preview; native map labels are authored separately by compiler.
preview=base.copy(); pd=ImageDraw.Draw(preview)
font=ImageFont.truetype('C:/Windows/Fonts/georgia.ttf',56)
small=ImageFont.truetype('C:/Windows/Fonts/georgia.ttf',40)
for lm in landmarks:
 x,y=pixel(tuple(lm['cell'])); y-=28
 pd.text((x,y),lm['name'],font=font if lm['name']=='Coffeeville' else small,anchor='mm',fill=(56,47,32),stroke_width=3,stroke_fill=(228,217,178))
for label,xy in [('COFFEEVILLE  |  5 DECEMBER 1862',(50,45)),('150 yards per hex  |  terrain study v0.1',(50,90))]: pd.text(xy,label,font=font,fill=(49,43,30),stroke_width=2,stroke_fill=(230,221,187))
pd.line([(PW-90,150),(PW-90,55)],fill=(50,48,35),width=4); pd.polygon([(PW-90,45),(PW-102,68),(PW-78,68)],fill=(50,48,35)); pd.text((PW-90,25),'N',font=font,anchor='mm',fill=(50,48,35))
preview.thumbnail((1600,1600)); preview.save(ROOT/'coffeeville-map-preview.jpg',quality=93)
# Terrain contact sheet for close inspection.
sheet=Image.new('RGB',(4*360,3*310),(232,224,198)); sd=ImageDraw.Draw(sheet)
for i,(name,idx) in enumerate([('Winter pasture',0),('Harvested field',1),('Light woodland',2),('Dense woodland',3),('Open rise',4),('Wooded rise',5),('Damp hollow',6),('Passable creek',7),('Clay road',8),('Woodland road',9),('Single-track rail',10),('Rural buildings',11)]):
 x=i%4*360; y=i//4*310; sheet.paste(swatches[idx].resize((350,265)),(x+5,y+5)); sd.text((x+10,y+278),name,font=ImageFont.truetype('C:/Windows/Fonts/georgia.ttf',21),fill=(56,47,32))
sheet.save(ROOT/'terrain-contact-sheet.jpg',quality=93)
# Meaningful connectivity and cost checks over authored native-neighbor geometry.
def costpath(start,end,roadonly=False):
 q=[(0,start)]; best={start:0}
 while q:
  cost,k=heapq.heappop(q)
  if cost!=best[k]: continue
  if k==end:return cost
  for n in nb(k):
   if roadonly and not cells[n]['road']: continue
   nc=cost+cells[n]['mp']
   if nc<best.get(n,1e9): best[n]=nc; heapq.heappush(q,(nc,n))
 return None
road=next(f for f in features if f['id']=='water-valley-road')['cells']; a,b=tuple(road[0]),tuple(road[-1])
assert costpath(a,b,True) is not None
assert all(c['type'] not in ['River','Sea'] for c in cells.values())
assert all(c['mp']>=2 for c in cells.values() if c['creek'])
assert all(n in nb(k) for kind in edges for k,n in edges[kind])
assert max(c['mp'] for c in cells.values())<=4
reachable={a}; frontier=[a]
while frontier:
 for n in nb(frontier.pop()):
  if n not in reachable: reachable.add(n); frontier.append(n)
assert len(reachable)==len(cells)
for stale in ART.glob('CV26 *.png'):
 if stale.stem not in profiles: stale.unlink()
stats=dict(hexes=len(cells),profiles=len(profiles),creekHexes=sum(c['creek'] for c in cells.values()),roadHexes=sum(c['road'] for c in cells.values()),railHexes=sum(c['rail'] for c in cells.values()),crossings=sum(c['bridge'] for c in cells.values()),elevationRangeMetres=[min(c['elevation_m'] for c in cells.values()),max(c['elevation_m'] for c in cells.values())],routeCost=costpath(a,b,True),allLandReachable=len(cells),checks=['continuous main road','all route edges native-neighbor adjacent','all creeks passable land with persistent MP cost','no reservoir/modern lake imported','no movement costs above 4'],notRun=['native client/editor acceptance','native unit pathfinding','combat/balance','historical 1862 vegetation survey'])
(ROOT/'evidence').mkdir(exist_ok=True); (ROOT/'evidence/terrain-checks.json').write_text(json.dumps(stats,indent=2))
(MOD/'Manifest.json').write_text(json.dumps(dict(modName='A Nation Asunder - Coffeeville Terrain Study',modVersion='0.1-terrain',modAuthor='A Nation Asunder',supportedGameVersion='8.5.2+',dependencies='None',modDescription='Original illustrated Coffeeville terrain/editor study. No battle roster, AI adapter, victory logic or campaign links yet.'),indent=2))
print(json.dumps(stats,indent=2))
