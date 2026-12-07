#!/usr/bin/env python3
"""Build the native campaign relief and proof from its original source pack.

Usage: python build_campaign.py PATH/TO/0.1-SOURCE OUTPUT
"""
import collections, json, math, random, re, sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np
from pyproj import Transformer
from scipy.ndimage import gaussian_filter,distance_transform_edt,maximum_filter
from scipy.spatial import cKDTree
from importlib.util import spec_from_file_location, module_from_spec
from registered_bend import paint_mask
_spec=spec_from_file_location("river_city",Path(__file__).with_name("river-city.py"))
_city=module_from_spec(_spec)
_spec.loader.exec_module(_city)

src,out=map(Path,sys.argv[1:3])
paper=Path(sys.argv[3]) if len(sys.argv)>3 else None
out.mkdir(parents=True,exist_ok=True)
board=next(b for b in json.loads((src/'source/native-maps.json').read_text()) if b['Key']=='Campaign')
cells=board['Cells']
assert (board['Columns'],board['Rows'],board['Yards'],len(cells))==(63,73,2000,4599)
K=2
W,H=2646*K,1984*K
S=1828.8/36
rng=random.Random(18630430)
class DrawScaled:
 def __init__(self,pic,mode=None):self.d=ImageDraw.Draw(pic,mode)
 @staticmethod
 def pts(points):
  if isinstance(points[0],(tuple,list,np.ndarray)):return [(x*K,y*K) for x,y in points]
  return tuple(x*K for x in points)
 def line(self,p,fill,width=1,joint=None):self.d.line(self.pts(p),fill=fill,width=width*K,joint=joint)
 def ellipse(self,p,**kw):self.d.ellipse(self.pts(p),**kw)
 def polygon(self,p,**kw):self.d.polygon(self.pts(p),**kw)
 def rectangle(self,p,**kw):self.d.rectangle(self.pts(p),**kw)
 def arc(self,p,start,end,fill,width):self.d.arc(self.pts(p),start,end,fill,width*K)

def pt(c):return (c['x']/S+36,c['y']/S+24)
xy=np.array([pt(c) for c in cells])
lookup={(c['q'],c['r']):c for c in cells}
dirs=[(1,0),(1,-1),(0,-1),(-1,0),(-1,1),(0,1)]
fwd=Transformer.from_crs(4326,32615,always_xy=True)
rev=Transformer.from_crs(32615,4326,always_xy=True)
left,_=fwd.transform(-91.31,32.22);_,top=fwd.transform(-90.60,32.68)
def project(lon,lat):
 a,b=fwd.transform(lon,lat);return ((a-left)/S+36,(top-b)/S+24)

# Original USGS heights projected pixel by pixel; preserve the landforms rather
# than inventing mounds inside the native hex grid.
dem=Image.open(src/'input/campaign-dem.tif')
eas,nor,_=dem.tag_v2[33550];_,_,_,west,north,_=dem.tag_v2[33922]
raw=np.asarray(dem,dtype=np.float32)
detail=Path(__file__).with_name('vicksburg-3dep.png')
meta=json.loads(detail.with_suffix('.json').read_text())
hi=np.array(Image.open(detail),dtype=np.float32)*meta['unit_m']
ew,ns=meta['step'];L,T=meta['origin']
arr=np.empty((H,W),np.float32)
for y0 in range(0,H,96):
 Y,X=np.mgrid[y0:min(H,y0+96),:W]
 lon,lat=rev.transform(left+(X/K-36)*S,top-(Y/K-24)*S)
 row=np.clip((north-lat)/nor-.5,0,raw.shape[0]-1.001)
 col=np.clip((lon-west)/eas-.5,0,raw.shape[1]-1.001)
 y,x=row.astype(int),col.astype(int)
 u,v=(col-x).astype(np.float32),(row-y).astype(np.float32)
 arr[y0:y0+len(Y)]=(raw[y,x]*(1-u)+raw[y,x+1]*u)*(1-v)+(raw[y+1,x]*(1-u)+raw[y+1,x+1]*u)*v
 # Blend inward from the surveyed detail frame; modern 3DEP is used only
 # for relief. Water, landings and crossed routes are independently dated.
 col2=(lon-L)/ew-.5;row2=(T-lat)/ns-.5
 blend=np.clip(np.minimum.reduce([row2,col2,hi.shape[0]-1-row2,hi.shape[1]-1-col2])/25,0,1).astype(np.float32)
 y2,x2=np.clip(row2,0,hi.shape[0]-1.001),np.clip(col2,0,hi.shape[1]-1.001)
 j,i=y2.astype(int),x2.astype(int); u2,v2=x2-i,y2-j
 fine2=(hi[j,i]*(1-u2)+hi[j,i+1]*u2)*(1-v2)+(hi[j+1,i]*(1-u2)+hi[j+1,i+1]*u2)*v2
 arr[y0:y0+len(Y)]=(1-blend)*arr[y0:y0+len(Y)]+blend*fine2
arr=gaussian_filter(arr,K*.50)
dy,dx=[g*K for g in np.gradient(gaussian_filter(arr,K*1.10))]
ridge=np.clip((gaussian_filter(arr,2*K)-gaussian_filter(arr,14*K))/22,-.5,.44)
landlight=np.clip(.99+(.72*dx-.50*dy)*.068+ridge*.20,.70,1.21)
# Local loess relief: use the measured bluff gradient and preserve the DEM.
# No elevation is painted as a new landform, and the effect fades inland.
Yb,Xb=np.ogrid[:H,:W]
to_city=np.exp(-(((Xb/K-855)/124)**2+((Yb/K-728)/143)**2))
bluff=np.clip((np.hypot(dx,dy)-.7)/3,0,1)*to_city
slope_light=np.clip((.72*dx-.44*dy)*.071,-.26,.18)*to_city
landlight=np.clip(landlight+slope_light,.66,1.22)
forest=Image.new('L',(W,H));fd=DrawScaled(forest)
for c in cells:
 x,y=pt(c)
 if c['Kind']=='Forest':fd.ellipse((x-22,y-20,x+22,y+20),fill=255)
wood=gaussian_filter(np.asarray(forest,np.float32)/255,9*K)
g=np.random.default_rng(1863)
def noise(a,s):
 n=g.standard_normal(a,dtype=np.float32);return np.asarray(Image.fromarray(n).resize((W,H),Image.Resampling.BICUBIC),dtype=np.float32)*s
coarse=noise((39,53),.115);fine=noise((241,315),.060)+noise((1020,1360),.030)
cover=np.clip(wood*.83+coarse+fine + np.clip((arr-34)/100,0,.23),0,1)
low=np.clip((33-arr)/20,0,1)*.60
rgb=np.empty((H,W,3),np.uint8)
for k,(plain,green,bottom) in enumerate(zip((191,179,130),(101,120,77),(148,150,108))):
 base=(plain+(green-plain)*cover)*(1-low)+bottom*low
 rgb[:,:,k]=np.clip(base*landlight+fine*124,0,255)
if paper:
 import importlib.util
 spec=importlib.util.spec_from_file_location('continuous_ground',Path(__file__).with_name('continuous-ground.py'))
 ground=importlib.util.module_from_spec(spec)
 spec.loader.exec_module(ground)
 zeros=np.zeros_like(arr)
 im=ground.mix_patterns(W,H,ground.materials(paper),arr,(landlight-1)*3.3,cover,zeros,zeros,zeros)
 del zeros
else:
 im=Image.fromarray(rgb)
# Expose warm loess on actual steep slopes and let hollows stay cool.
base=np.array(im)
for channel,offset in enumerate((36,20,-6)):
 base[:,:,channel]=np.clip(base[:,:,channel]+offset*bluff,0,255).astype(np.uint8)
im=Image.fromarray(base);del base,bluff,slope_light,to_city
d=DrawScaled(im,'RGBA')
def stroke(pts,col,width):
 d.line(pts,fill=col,width=width,joint='curve')
 pts=list(pts)
 if width>1:
  rr=width/2
  for (u,v) in pts[::4]:d.ellipse((u-rr,v-rr,u+rr,v+rr),fill=col)

# Irregular canopy groups, with no identical hex-local tile patterns. Forest
# gameplay remains the registered cell type, not the trees on the painting.
for y in range(7,H//K-7,6):
 for x in range(7,W//K-7,6):
  a,b=x+rng.randrange(6),y+rng.randrange(6)
  if rng.random()>1.15*cover[b*K,a*K]**2.05:continue
  shade=landlight[b*K,a*K]
  r=rng.uniform(.70,1.85)
  col=tuple(int(x*shade) for x in rng.choice(((82,102,58),(107,120,68),(110,124,73),(120,128,72))))
  d.ellipse((a-r+.6,b-r*.7+1,a+r+.6,b+r*.7+1),fill=(47,61,35,100))
  d.ellipse((a-r,b-r*.75,a+r,b+r*.75),fill=col)
  d.ellipse((a-r*.55,b-r*.6,a+r*.23,b+r*.1),fill=(172,167,102,78))
# Wash for cleared fields. Placement is interpretive and excluded near water/woods.
for i in range(6100):
 x,y=rng.randrange(9,W//K-9),rng.randrange(9,H//K-9)
 if cover[y*K,x*K]>.16 or abs(dx[y*K,x*K])+abs(dy[y*K,x*K])>2:continue
 if rng.random()<.35:continue
 a,b=rng.uniform(2,9),rng.uniform(2,6)
 pts=[(x-a,y-b*.7),(x+a*.7,y-b),(x+a,y+b*.7),(x-a*.82,y+b)]
 d.polygon(pts,fill=(206,180,118,54))
 for j in [-2,0,2]:
  if abs(j)<b:stroke([(x-a*.6,y+j),(x+a*.6,y+j-b*.25)],(113,92,54,36),1)

# Separate the two authored waterways, then plot the corresponding water
# hex centers along their original projected sequence. Preserve captured
# crossing slots, not an unrelated modern river polyline.
prep=(src/'source/prepare.py').read_text()
import ast
ms=ast.literal_eval(re.search(r'^ms=(\[.*?\])\s*^bb=',prep,re.M|re.S).group(1))
bb0=json.loads((src/'input/big-black-source.json').read_text())['lines'][0]
bb=[(-91.08,32.061),(-90.941,32.080),(-90.851,32.136),(-90.775,32.187)]+bb0[::8]+[bb0[-1],(-90.50,32.532),(-90.45,32.598),(-90.38,32.677)]
def dense(ps):
 segments=[]
 for a,b in zip(ps,ps[1:]):
  n=max(1,math.ceil(math.dist(a,b)/1.5))
  segments.extend([(a[0]+(b[0]-a[0])*k/n,a[1]+(b[1]-a[1])*k/n) for k in range(n)])
 return np.asarray(segments+[ps[-1]])
rivers=[dense([project(*x) for x in group]) for group in [ms,bb]]
trees=[cKDTree(r) for r in rivers]
water=[c for c in cells if c['Kind']=='River']
parts=[[],[]]
for c in water:
 p=pt(c)
 q=[t.query(p) for t in trees]
 j=1 if c['Bridge'] or q[1][0]<q[0][0] else 0
 parts[j].append((q[j][1],p,c['id']))
def river_path(i):
 seq=sorted(parts[i])
 return [tuple(rivers[i][0])]+[p for _,p,_ in seq]+[tuple(rivers[i][-1])]
def smooth(ps):
 # Chaikin with short cuts; the paths stay in the authored water hexes.
 for _ in range(2):
  ps=[ps[0]]+[p for a,b in zip(ps,ps[1:]) for p in ((.76*a[0]+.24*b[0],.76*a[1]+.24*b[1]),(.24*a[0]+.76*b[0],.24*a[1]+.76*b[1]))]+[ps[-1]]
 return ps
waterm=Image.new('L',(W,H))
for j,width in enumerate((14,6)):
 source=river_path(j)
 crossings={pt(c) for c in water if c['Bridge']}
 anchors=[0]+[i for i,p in enumerate(source[1:-1],1) if p in crossings]+[len(source)-1]
 pts=[p for a,b in zip(anchors,anchors[1:]) for p in smooth(source[a:b+1]) ]
 if j==0: mainbank=cKDTree(pts)
 else:
  hit=[(i,dist) for i,(dist,_) in enumerate([mainbank.query(p) for p in pts[:min(100,len(pts))]]) if dist < 6]
  if hit: pts=pts[hit[0][0]:]
 m=Image.new('L',(W,H))
 md=DrawScaled(m)
 if j==0:
  m=paint_mask(src)
 else:
  md.line(pts,fill=255,width=width,joint='curve')
 waterm=Image.fromarray(np.maximum(np.asarray(waterm),np.asarray(m)))
 dd=np.asarray(m)>0
 depth=np.minimum(1.,distance_transform_edt(dd)/(width*K*(.48 if j==0 else .45)))
 # Bank shading and slow tonal variation; not a striped hex pattern.
 shade=(fine*13+coarse*22 + (1.8*np.sin(Yb/13+Xb/114)+1.15*np.sin(Yb/4+Xb/37))*(depth>.26))
 ink=np.stack([np.clip(a+(b-a)*depth+shade,0,255) for a,b in (zip((104,131,125),(45,81,104)) if j==0 else zip((99,123,115),(51,86,100)))],axis=-1).astype(np.uint8)
 im.paste((108,101,69),(0,0),Image.fromarray(maximum_filter(np.asarray(m),size=K+1)))
 im.paste(Image.fromarray(ink),(0,0),m.filter(ImageFilter.GaussianBlur(.68)))

edges={'R':set(),'L':set()}
byid={c['id']:c for c in cells}
for c in cells:
 for typ,inds in re.findall(r' ([RL])([0-5]+)',c['Artwork']):
  for i in map(int,inds):
   q,r=dirs[i];n=lookup[c['q']+q,c['r']+r]
   assert any(t==typ and str((i+3)%6) in j for t,j in re.findall(r' ([RL])([0-5]+)',n['Artwork']))
   edges[typ].add(tuple(sorted((c['id'],n['id']))))
assert {k:len(v) for k,v in edges.items()}=={'R':397,'L':61}
def trace(edge):
 a,b=map(byid.__getitem__,edge);return (pt(a),pt(b))
# Trace the edges across their true shared midpoints. Rounding bends is
# cosmetic, but never gives a road an additional connected hex.
def network_paths(typ):
 adj=collections.defaultdict(list)
 for a,b in edges[typ]:adj[a].append(b);adj[b].append(a)
 for idx in sorted(adj):
  c=byid[idx];x,y=pt(c)
  rims=[]
  offsets=[]
  for n in sorted(adj[idx]):
   other=byid[n];u,v=pt(other)
   midpoint=((x+u)*.5,(y+v)*.5)
   edge=tuple(sorted((idx,n)))
   if typ=='R' and edge in edges['L'] and not(c['Bridge'] or other['Bridge']):
    # Keep both native connections legible where they occupy the same hex edge.
    # Use a canonical normal so the two halves meet at the identical point.
    lo,hi=sorted(((x,y),(u,v)))
    dx,dy=hi[0]-lo[0],hi[1]-lo[1]
    h=math.hypot(dx,dy)
    offset=(-3.8*dy/h,3.8*dx/h)
   else:
    offset=(0.,0.)
   offsets.append(offset)
   rims.append((midpoint[0]+offset[0],midpoint[1]+offset[1]))
  if len(rims)==2 and not c['Bridge'] and c['Kind']!='Town' and not c.get('Label'):
   a,b=rims
   if all(o!=(0.,0.) for o in offsets):
    x+=(offsets[0][0]+offsets[1][0])*.5; y+=(offsets[0][1]+offsets[1][1])*.5
   curve=[]
   for j in range(13):
    t=j/12
    curve.append(((1-t)**2*a[0]+2*t*(1-t)*x+t*t*b[0],(1-t)**2*a[1]+2*t*(1-t)*y+t*t*b[1]))
   yield curve
  else:
   for u,v in rims:
    gap=6/math.hypot(u-x,v-y) if c.get('Label')=='Birdsong Ferry' else 0
    yield dense([(x+(u-x)*gap,y+(v-y)*gap),(u,v)]).tolist()
road_art=list(network_paths('R'))
rail_art=list(network_paths('L'))
for path in road_art:
 stroke(path,(118,95,64,190),3)
 stroke(path,(211,181,125,245),1)
def paint_rail(path):
 # Small-scale track needs continuous rails first and sleepers beneath.
 # Widths here are cartographic, preserving the published hex edges.
 pts=dense(path)
 d.line(pts,fill=(126,104,74,230),width=3,joint='curve')
 v=pts[0];acc=0.
 for k in range(1,len(pts)):
  w=pts[k];dx,dy=w-v;h=math.hypot(dx,dy)
  if h and acc+h>=2.4:
   at=v+(2.4-acc)/h*(w-v);nx,ny=-dy/h,dx/h
   d.line([(at[0]-1.8*nx,at[1]-1.8*ny),(at[0]+1.8*nx,at[1]+1.8*ny)],fill=(162,142,106,255),width=1)
   acc-=2.4
  acc+=h;v=w
 tang=np.gradient(pts,axis=0)
 tangent_len=np.maximum(.001,np.linalg.norm(tang,axis=1))
 normal=np.column_stack((-tang[:,1],tang[:,0]))/tangent_len[:,None]
 for off in (-.84,.84):d.line(pts+off*normal,fill=(64,56,45,255),width=1,joint='curve')
for path in rail_art:paint_rail(path)
# Bridge/site symbols are deliberately only in the three registered hexes.
cross=[]
for c in cells:
 if not c['Bridge']:continue
 cross.append(c.get("Label","Big Black Road Crossing"))
 x,y=pt(c)
 direct=[trace(e) for e in (edges['L'] if c['Rail'] else edges['R']) if c['id'] in e]
 for a,b in direct:
  end=a if math.dist(a,(x,y))>1 else b
  u,v=end[0]-x,end[1]-y;h=math.hypot(u,v);u,v=u/h,v/h
  p=x+u*7,y+v*7
  if c.get("Label")=="Birdsong Ferry":
   stroke([(x+u*4,y+v*4),p],(74,57,39,255),5)
   stroke([(x+u*4,y+v*4),p],(208,177,122,255),3)
   hull=[(x-1.55,y-2.6),(x+.85,y-2.9),(x+1.5,y+1.5),(x-.6,y+2.9),(x-1.65,y+1.0)]
   d.polygon(hull,fill='#392c24')
   d.rectangle((x-.65,y-1.42,x+.55,y+1.45),fill='#ad8b5d')
   continue
  stroke([(x,y),p],(52,43,36,255),6)
  stroke([(x,y),p],(192,153,99,255),4)
  for j in range(1,7,2):
   t=x+u*j,y+v*j
   stroke([(t[0]+1.8*v,t[1]-1.8*u),(t[0]-1.8*v,t[1]+1.8*u)],(99,73,51,255),1)
  if c['Rail']:
   for off in (-.82,.82):
    d.line([(x+off*v,y-off*u),(p[0]+off*v,p[1]-off*u)],fill='#362e25',width=1)
assert len(cross)==3
# Settlement roof symbols sit off roads, rails and waterways. Scale is
# cartographic emphasis (not surveyed building footprints).
net=[point for path in road_art+rail_art for point in dense(path)]
nettree=cKDTree(net)
wm=np.asarray(waterm)
# Riverfront scenes use the detailed board's representative landings
# in the same UTM frame. They are art only, not movement crossings.
historic=json.loads((src/'input/vicksburg-configured-board.json').read_text())
ox,oy,unit=historic['project']
def tactical_pixel(x,y):return ((ox+x*unit-left)/S+36,(top-oy+y*unit)/S+24)
shore=json.loads(Path(__file__).with_name('waterfront.json').read_text())
for x,y,_,_ in shore['piers'][::2]:
 a,b=tactical_pixel(x,y)
 for j in range(12):
  u,v=a-j*.6,b+j*.16
  if not wm[round(v*K),round(u*K)]:continue
  stroke([(u+2.5,v-.58),(u-3.1,v+.7)],'#53493c',3)
  stroke([(u+2.5,v-.58),(u-2.8,v+.65)],'#b8976d',1)
  break
towns=_city.paint_towns(cells,pt,d,stroke,nettree,wm,dx-dy,K)
assert towns['Vicksburg']>=20 and towns['Jackson']>=20
assert min(towns.values())>=1
print('Settlement rooftops:',towns)
for c in cells:
 if not c.get('Works'):continue
 x,y=pt(c)
 d.arc((x-11,y-10,x+11,y+10),290,65,fill='#493c2a',width=3)
 d.arc((x-10,y-11,x+12,y+9),290,65,fill='#bd955d',width=2)
im.save(out/'Vicksburg Campaign Transport Atlas.jpg',quality=88,subsampling=0,optimize=True)
im.resize((W//2,H//2),Image.Resampling.LANCZOS).save(out/'Vicksburg Campaign Transport Atlas SD.jpg',quality=85,subsampling=0,optimize=True)
print(f'{len(cells):,} mapped cells, {len(water):,} water/crossing cells; {len(edges["R"])} road, {len(edges["L"])} rail edges, crossings: {", ".join(cross)}.')

fontdir=Path('/usr/share/fonts/truetype/dejavu')
def font(s,b=False):return ImageFont.truetype(str(fontdir/('DejaVuSerif-Bold.ttf' if b else 'DejaVuSerif.ttf')),s)
def proof(bounds,scale,filename,sub):
 a,b,c,d=bounds;w,h=round((c-a)*scale),round((d-b)*scale)
 frame=Image.new('RGB',(w+36,h+130),'#ece1c7')
 frame.paste(im.crop(tuple(v*K for v in bounds)).resize((w,h),Image.Resampling.LANCZOS),(18,86))
 p=ImageDraw.Draw(frame,'RGBA')
 p.text((18,14),'A NATION ASUNDER   /   VICKSBURG 1863',font=font(23,True),fill='#332c20')
 p.text((18,49),sub+'   ·   2,000 yards per hex   ·   Offline map proof',font=font(15),fill='#65543f')
 # Scale is drawn in map space: no conversion from a nominal visual width.
 length=(5*1609.344/S)*scale
 px,py=31,h+69
 p.line((px,py,px+length,py),fill='#fff1d3',width=3)
 for i in (0,.5,1):p.line((px+i*length,py-4,px+i*length,py+4),fill='#fff1d3',width=2)
 p.text((px,py-20),'5 mi',font=font(13,True),fill='#fff1d3',stroke_width=2,stroke_fill='#332d24')
 p.text((w-19,108),'N',font=font(22,True),fill='#fff1d3',stroke_fill='#332d24',stroke_width=2)
 p.polygon([(w-11,136),(w-19,156),(w-11,151),(w-3,156)], fill='#fff1d3', outline='#332d24')
 p.rectangle((17,85,w+18,h+86),outline='#594d36',width=2)
 for c in cells:
  if 'Label' not in c and not c['Bridge']:continue
  x,y=pt(c)
  if not(a+17<x<bounds[2]-20 and b+18<y<bounds[3]-20):continue
  u,v=(x-a)*scale+18,(y-b)*scale+86
  n=c.get('Label','Big Black Road Crossing')
  if scale<.8 and not (c.get('Primary') or n in ('Canton','Raymond','Champion Hill','Grand Gulf','Birdsong Ferry','Hard Times','Milliken’s Bend','Big Black Road Crossing')):continue
  shifts={'Big Black Railroad Bridge':(-65,13),'Vicksburg':(-75,-21),'Bovina':(-8,-20),
          'Edwards':(7,-20),'Champion Hill':(8,9),'Canton':(8,-20),'Clinton':(8,8),'Jackson':(8,-20)}
  vx,vy=shifts.get(n,(6,-15))
  p.ellipse((u-3,v-3,u+3,v+3),fill='#e7d7b3',outline='#3b3727')
  label_font=font(15 if scale>.8 else 12,True)
  nx=min(max(24,u+vx),w+12-p.textlength(n,font=label_font))
  p.text((nx,v+vy),n,font=label_font,fill='#fff1d3',stroke_fill='#332d24',stroke_width=2)
 if scale<.8:
  for anchor,dst,delta in [('Milliken’s Bend','Upstream toward Memphis',(-130,-45)),
                          ('Bruinsburg','Downriver toward Natchez',(-32,38)),
                          ('Jackson','Rail east toward Meridian',(38,27)),
                          ('Canton','Rail north toward Grenada',(-190,25))]:
   c=next(cell for cell in cells if cell.get('Label')==anchor)
   cx,cy=pt(c);u,v=(cx-a)*scale+18,(cy-b)*scale+86
   sx,sy=delta
   p.line((u,v,u+sx,v+sy),fill='#f5deb5',width=1)
   p.text((u+sx,v+sy),dst,font=font(12,True),fill='#fff1d3',stroke_fill='#332d24',stroke_width=2)
 p.text((18,h+99),'Clay roads  /  Dark railroad  /  Pale bridge decking  /  No borders or labels in the in-game atlas',font=font(13),fill='#5b4c37')
 frame.save(out/filename,quality=86,optimize=True)
proof((610,615,975,913),3.1,'Vicksburg - port and bluffs.jpg','THE MISSISSIPPI BEND')
proof((1910,665,2220,990),2.5,'Vicksburg - Jackson.jpg','JACKSON AND THE RAILROAD')
proof((22,13,2628,1975),.61,'Ground Campaign - north-up.jpg' if paper else 'HD Campaign - north-up.jpg','RIVER TO THE REDOUBTS')
proof((630,635,1210,874),2.28,'Ground Campaign - the Big Black.jpg' if paper else 'HD Campaign - the Big Black.jpg','VICKSBURG, THE RAILROAD AND THE BIG BLACK')
