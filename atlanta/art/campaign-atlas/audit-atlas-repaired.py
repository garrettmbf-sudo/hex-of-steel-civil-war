"""Offline audit of the exact distributed Atlanta packages, without running their binaries."""
from pathlib import Path
from zipfile import ZipFile
import sys,zlib,json,math,csv,re
from collections import Counter
from functools import lru_cache
import numpy as np
from scipy.spatial import cKDTree
from PIL import Image,ImageDraw,ImageFont
from nrbf import Document
core,src,railfile,hydrofile,layoutfile,controlfile,out,*packs=map(Path,sys.argv[1:])
out.mkdir(parents=True,exist_ok=True)
def openmap(z,n):
 d=Document(zlib.decompress(z.read(n),-15))
 m=d.objects[4]['fields'];arr=d.deref(m['<TilesTable>k__BackingField'])
 keys=['Name','Type','MPCost','Bridge','Railroad','CityName','IsVictoryPoint']
 return [{k:d.deref(d.objects[ref.ident]['fields']['<'+k+'>k__BackingField']) for k in keys} for ref in arr]
with ZipFile(core) as z:
 native=[openmap(z,k) for k in z.namelist() if k.endswith('.sav')]
 assert len(native)==2 and native[0]==native[1] and len(native[0])==8040
 stock_ford=next(z.read(n) for n in z.namelist() if n.endswith('/5148.png'))
tiles=native[0]
G=json.loads(src.read_text()); C=json.loads(controlfile.read_text()); L=json.loads(layoutfile.read_text())
W,H,B=L['width'],L['height'],L['band'];e0,n0=L['origin'];M=L['metres_per_pixel'];S=5.1*math.sqrt(.75)/4.42
waters=[(k,[((e-e0)/M,(n0-n)/M) for e,n in pts]) for k,pts in json.loads(hydrofile.read_text())['hydrography_m']]
bridge={int(k):v for k,v in C['bridges'].items()}
assert {i for i,c in enumerate(tiles) if c['Bridge']}==set(bridge)
assert all(tiles[i]['Railroad']==v['rail'] for i,v in bridge.items())
assert set(C['water'])-{i for i,c in enumerate(tiles) if c['Type']=='River'}=={i for i in C['water'] if tiles[i]['Name']=='Outside Campaign Area'}
rail=[tuple(map(int,l.strip().split('|')[1:])) for l in railfile.read_text().splitlines() if l.startswith('edge|')]
road=[tuple(e) for e in G['road_edge_ids']]
ferries=[tuple(e) for e in G['ferry_approaches']]
def neigh(i,j):
 x,y=divmod(i,67);u,v=divmod(j,67);return (u-x,v-y) in [(0,1),(0,-1),(-1,0),(1,0),(-1,1 if x%2==0 else -1),(1,1 if x%2==0 else -1)]
assert all(neigh(i,j) for i,j in rail+road+ferries)
railset={i for i,c in enumerate(tiles) if c['Railroad']}
assert {x for pair in rail for x in pair}<=railset
assert all(tiles[i]['Name']!='Outside Campaign Area' for pair in rail+road+ferries for i in pair)
print('Both shipped maps,',len(railset),'native rail cells,',sum(t['Type']=='Road' for t in tiles),'native road cells,',sum(t['Type']=='River' for t in tiles),'active river cells.')
assert {tuple(sorted(p)) for p in road}.isdisjoint({(2437,2505),(2504,2505)})
assert {(2436,2437),(2436,2504),(2504,2571),(2571,2572),(2572,2640)}<=set(road)
files={}
for pkg in packs:
 with ZipFile(pkg) as z:
  assert z.testzip() is None
  for k in z.namelist():
   if '/Landscape/' in k:files[k.split('/Landscape/',1)[-1]]=z.read(k)
assert len([n for n in files if n.startswith('ground-')])==24
assert files['rails.txt'].decode().strip()==''.join('1' if i in railset else '0' for i in range(8040))
print('Verified composed archives and exact final rail flags.')
from io import BytesIO
def img(n):return Image.open(BytesIO(files[n])).convert('RGB')
def pos(i):
 x,y=divmod(i,67)
 return np.array([224+110*(y+.5*(x%2==0)),224+110*math.sqrt(.75)*x])
full=Image.new('RGB',(W,H))
for i in range(24):full.paste(img(f'ground-{i:02d}.jpg'),(0,i*B))
def plate(i,state):return img(f'Crossings/{i}-{state}.png').transpose(Image.Transpose.ROTATE_270)
mask=Image.new('L',(132,132));ImageDraw.Draw(mask).polygon([(66,10),(123,37),(123,95),(66,122),(9,95),(9,37)],fill=255)
def tileopen(i):
 if i in bridge:return 'closed' if 'destroyed' in tiles[i]['Name'] else 'open'
 if i in (1697,1698,1763) or (5406<=i<=6286 and (tiles[i]['Type']=='Road' or i==5406)):
  if f'Crossings/{i}-road.png' in files:return 'road'
 if f'Crossings/{i}-town.png' in files:return 'town'
 if f'Crossings/{i}-detail.png' in files:return 'detail'
for i in range(8040):
 st=tileopen(i)
 if st:
  u,v=pos(i);full.paste(plate(i,st).resize((132,132),Image.Resampling.LANCZOS),(round(u-66),round(v-66)),mask)
base=np.asarray(full); 
def paths_dense(seq):
 for path in seq:
  for i,j in zip(path,path[1:]):
   n=max(1,math.ceil(math.dist(i,j)/2))
   for t in np.arange(n)/n:yield np.asarray(i)+(np.asarray(j)-i)*t
roads=cKDTree(list(paths_dense(G['road'])));rails=cKDTree(list(paths_dense(G['rail'])))
ridge_pts=[]
for name,points in waters:ridge_pts.extend(paths_dense([points]))
hyd=cKDTree(ridge_pts)
def ink(kind,patch):
 r,g,b=patch.astype('int16').transpose(2,0,1)
 if kind=='rail':return (r<116)&(g<103)&(b<83)&(r>=b+5)
 if kind=='road':return (r>151)&(r>=g+12)&(g>=b+15)&(r>=b+38)
 return (g>=r+10)&(b>=r+8)
def patch(p,rx=8):
 x,y=map(round,p);return base[max(0,y-rx):min(H,y+rx+1),max(0,x-rx):min(W,x+rx+1)]
def socket(i,j,tree):
 a,b=pos(i),pos(j);m=(a+b)/2;u=(b-a)/np.linalg.norm(b-a);normal=np.array([-u[1],u[0]])
 v=m+np.linspace(-30,30,61)[:,None]*normal
 k=np.argmin(tree.query(v)[0])
 return v[k],u,float(tree.query(v[k])[0])
edge_report=[];issues=[]
for kind,edges,tree in [('Road',road,roads),('Rail',rail,rails)]:
 for i,j in edges:
  explicit=G.get("revised_road_edges",{}).get("|".join(map(str,sorted((i,j))))) if kind=="Road" else None
  ref=cKDTree(list(paths_dense([explicit]))) if explicit else tree
  p,u,dist=socket(i,j,ref); aq=ink(kind.lower(),patch(p-u*5)).sum();bq=ink(kind.lower(),patch(p+u*5)).sum()
  candidate='bridge approach' if i in bridge or j in bridge else 'dry seam'
  status='review' if dist>5 or min(aq,bq)<5 else 'ink sampled both sides'
  if status=='review':issues.append((kind,i,j,p,candidate,int(aq),int(bq),round(dist,2)))
  edge_report.append([kind,i,j,tiles[i]['Name'],tiles[j]['Name'],candidate,status,int(aq),int(bq),round(dist,2)])
with (out/'atlas-route-audit.csv').open('w',newline='') as f:
 q=csv.writer(f);q.writerow(['art','from','to','from_tile','to_tile','section','automated_screen','ink_before','ink_after','centerline_delta_px']);q.writerows(edge_report)
print('All declarative art edges screened:',len(road),'road,',len(rail),'rail.',len(issues),'visual review flags (not necessarily defects).')
print('Road cells with no surveyed painted edge:',[i for i,t in enumerate(tiles) if t['Type']=='Road' and not any(i in p for p in road+ferries)])
print('Track cells with no registered rail edge:',sorted(railset-{i for e in rail for i in e}))
crit=[]
for i,item in bridge.items():
 for j in item['banks']:
  assert neigh(i,j) and tiles[j]['Type']!='River' and tiles[j]['Name']!='Outside Campaign Area'
 states=['open','closed']+(['untracked'] if item['rail'] else [])
 pics={st:np.asarray(plate(i,st),dtype='int16') for st in states}
 n=np.abs(pics['open']-pics['closed']).max(axis=2)>23
 water=ink('water',pics['closed'])
 ny,nx=np.mgrid[:264,:264];hex0=(np.abs(nx-131.5)<114)&(np.abs(ny-131.5)<114)&((np.abs(nx-131.5)/2+np.abs(ny-131.5))<114)
 z=n&hex0;wetfrac=round(((z&water).sum())/max(1,z.sum()),3)
 d=round(float(hyd.query(pos(i))[0]),1)
 assert z.any() and len({files[f'Crossings/{i}-{s}.png'] for s in states})==len(states)
 print('Deck',i,tiles[i]['Name'],'deck-pixel wet overlap',wetfrac,'center distance to geographic stream',d)
 crit.append([i,tiles[i]['Name'],'rail' if item['rail'] else 'pontoon' if item['pontoon'] else 'wagon','closed' if 'destroyed' in tiles[i]['Name'] else 'open',*item['banks'],wetfrac,d])
with (out/'atlas-crossing-audit.csv').open('w',newline='') as f:
 q=csv.writer(f);q.writerow(['cell','tile','kind','opening','bank_a','bank_b','fraction_deck_pixels_over_water','center_to_geographic_water_px']);q.writerows(crit)
cells=[]
for i,t in enumerate(tiles):
 if t['Type']!='River':continue
 x,y=pos(i);section=base[round(y)-48:round(y)+48,round(x)-48:round(x)+48]
 f=round(float(ink('water',section).mean()),4)
 cells.append([i,round(float(hyd.query(pos(i))[0]),1),f,'review' if f<.025 else 'water detected'])
with (out/'atlas-river-audit.csv').open('w',newline='') as f:
 q=csv.writer(f);q.writerow(['cell','center_to_geographic_trace_px','central_water_ink_fraction','automated_screen']);q.writerows(cells)
print('Native river cells with little/no water in their central crop:',[i for i,_,f,_ in cells if f<.025])
font=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',n)
bg,white,tan='#28241d','#f5e7c7','#d2bc98'
sheet=Image.new('RGB',(1450,1120),bg);d=ImageDraw.Draw(sheet)
d.text((18,10),'ATLANTA / EVERY MODELED RIVER CROSSING',font=font(23),fill=white)
for j,(i, name, kind, st,*_) in enumerate(crit):
 col=j%4;row=j//4;x,y=16+col*356,52+row*349
 names={2505:'Resaca railroad',2571:'Resaca wagon',2770:'Lay’s Ferry',4315:'Milam’s Bridge',4457:'Etowah railroad',4517:'Gillem’s Bridge',5546:'Isom’s Ferry',5613:'Power’s Ferry',5747:'Pace’s Ferry',6014:'Bolton railroad'}
 d.text((x,y),f'{i} · {names[i]}  ({st} at start)',font=font(15),fill=white)
 for k,state in enumerate(['open','closed']+(['untracked'] if kind=='rail' else [])):
  w=115
  sheet.paste(plate(i,state).resize((w,w),Image.Resampling.LANCZOS),(x+k*117,y+26));d.text((x+k*117,y+146),state,font=font(12),fill=tan)
 a,b=map(round,pos(i));section=full.crop((a-170,b-76,a+170,b+76))
 sheet.paste(section,(x,y+167))
x,y=16+2*356,52+2*349
d.text((x,y),'5148 · Roswell Shallow Ford (not a bridge)',font=font(15),fill=white)
a,b=map(round,pos(5148));a0=full.crop((a-170,b-125,a+170,b+125)).convert('RGBA')
ford=Image.open(BytesIO(stock_ford)).convert('RGBA').transpose(Image.Transpose.ROTATE_270).resize((132,132),Image.Resampling.LANCZOS)
a0.alpha_composite(ford,(104,59));sheet.paste(a0,(x,y+64))
d.text((18,1100),'Offline composites of shipped tiles, not a Steam screenshot. The raised deck should meet both banks.',font=font(14),fill=tan)
sheet.save(out/'all-atlanta-crossings.jpg',quality=90,optimize=True)
# Every amber flag gets its own individual fixed-position visual sample.
n=min(len(issues),60)
if n:
 sheet=Image.new('RGB',(1260,65+math.ceil(n/6)*140),bg);d=ImageDraw.Draw(sheet)
 d.text((18,9),'ATLANTA / ROAD AND RAIL SEAMS FLAGGED FOR HUMAN REVIEW',font=font(21),fill=white)
 for k,(kind,a,b,pt,c,qa,qb,dist) in enumerate(issues[:n]):
  x=14+(k%6)*207;y=46+(k//6)*140
  d.text((x,y),f'{kind} {a}–{b}',font=font(13),fill=white)
  px,py=map(round,pt);piece=full.crop((px-72,py-39,px+72,py+39)).resize((190,103),Image.Resampling.LANCZOS)
  sheet.paste(piece,(x,y+19));d.ellipse((x+93,y+68,x+97,y+72),outline='#ffd28a')
 sheet.save(out/'atlas-seam-flags.jpg',quality=89,optimize=True)
# Full native river exceptions, plus the single native road that lacks
# a projected dry centerline. A flag is not fixed by color sampling alone.
fs=[i for i,_,f,_ in cells if f<.025]+[4448]
s=Image.new('RGB',(1260,70+math.ceil(len(fs)/5)*154),bg);d=ImageDraw.Draw(s)
d.text((16,9),'ATLANTA / WATER AND UNPAINTED ROAD GEOGRAPHY FLAGS',font=font(22),fill=white)
for k,i in enumerate(fs):
 x=14+250*(k%5);y=53+154*(k//5);a,b=map(round,pos(i))
 typ='blocked river hex' if i!=4448 else 'native road without surveyed dry edge'
 d.text((x,y),f'{i} · {typ}',font=font(13),fill=white)
 p=full.crop((a-99,b-50,a+99,b+50)).resize((226,114),Image.Resampling.LANCZOS)
 s.paste(p,(x,y+25));d.ellipse((x+109,y+78,x+117,y+86),outline='#ffd28a',width=2)
s.save(out/'atlas-geography-flags.jpg',quality=90,optimize=True)
# Every route is inspected by the socket sampler. These strip sheets also
# expose the entire path and its adjacent terrain for editorial inspection.
for kind,seq in [('road',G['road']),('rail',G['rail'])]:
 for page in range(math.ceil(len(seq)/16)):
  entries=seq[page*16:(page+1)*16]
  s=Image.new('RGB',(1250,75+math.ceil(len(entries)/4)*191),bg);dr=ImageDraw.Draw(s)
  dr.text((16,9),f'{kind.upper()} CENTERLINES / PAGE {page+1}',font=font(23),fill=white)
  for idx,points in enumerate(entries):
   e,n=np.min(points,axis=0)-62;r,b=np.max(points,axis=0)+62
   box=(int(e),int(n),math.ceil(r),math.ceil(b))
   sample=full.crop(box);sample.thumbnail((292,158),Image.Resampling.LANCZOS)
   xx=13+310*(idx%4);yy=54+191*(idx//4)
   s.paste(sample,(xx,yy+24))
   dr.text((xx,yy),f'{kind} path {page*16+idx+1:02d}',font=font(14),fill=white)
  s.save(out/f'atlas-{kind}-paths-{page+1}.jpg',quality=88,optimize=True)
print(f'Rendered all {len(G["road"])} road traces, all {len(G["rail"])} rail traces, ten bridges, Roswell ford, and {len(fs)} geography flags for review.')
