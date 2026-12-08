"""Offline audit of the exact distributed Atlanta packages, without running their binaries."""
from pathlib import Path
from zipfile import ZipFile
import sys,zlib,json,math,csv,re,hashlib
from scipy.ndimage import label,binary_closing,binary_dilation,distance_transform_edt
from collections import Counter
from functools import lru_cache
import numpy as np
from scipy.spatial import cKDTree
from PIL import Image,ImageDraw,ImageFont
from nrbf import Document
core,src,railfile,hydrofile,layoutfile,controlfile,out,manifest,*packs=map(Path,sys.argv[1:])
out.mkdir(parents=True,exist_ok=True)
expected=json.loads(manifest.read_text())
for p in [core,*packs]:
 raw=p.read_bytes()
 assert hashlib.sha1(f"blob {len(raw)}\0".encode()+raw).hexdigest()==expected[p.name],p.name
print(f"Matched {1+len(packs)} installed ZIPs against the supplied blob manifest.")
def openmap(z,n):
 d=Document(zlib.decompress(z.read(n),-15))
 m=d.objects[4]['fields'];arr=d.deref(m['<TilesTable>k__BackingField'])
 keys=['Name','Type','MPCost','Bridge','Railroad','IsBridgeDestroyed','CityName','IsVictoryPoint']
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
def footprint(s):
    y,x=np.mgrid[:s,:s]+.5
    u,v=np.abs((x-s/2)/(s/6.12)),np.abs((y-s/2)/(s/6.12))
    return np.rot90((u<=2.65)&(v<=3.06*(1-.5*u/2.65)),3)
mask=Image.fromarray(footprint(264).astype("uint8")*255)
meta=lambda n:{int(i) for i in files[n].decode().split()}
close,towns,registered=(meta(k) for k in ("close-detail.txt","towns.txt","waterways.txt"))
assert registered==set(bridge)
assert all(tiles[i]["Name"].startswith("GOG ") for i in bridge)
assert tiles[5148]["Type"]=="Plain" and tiles[5148]["MPCost"]==4 and not tiles[5148]["Bridge"]
def state(i,mode):
    if i in registered:
        return "open" if mode=="open" else "closed" if mode=="closed" or tiles[i]["IsBridgeDestroyed"] else "open"
    if i in (1697,1698,1763) or (5406<=i<=6286 and (tiles[i]["Type"]=="Road" or i==5406)):
        if f"Crossings/{i}-road.png" in files:return "road"
    if i in towns:return "town"
    if i in close:return "detail"
def image(i,st):
    k=f"Crossings/{i}-{st}.png"
    assert len(files[k])<=256*1024,(k,len(files[k]))
    a=plate(i,st)
    assert a.size==(264,264),k
    return a
def compose(mode):
    dst=full.copy()
    for i in range(len(tiles)):
        st=state(i,mode)
        if not st:continue
        x,y=pos(i)
        # Resample the 264px tile into its registered art footprint.
        dst.paste(image(i,st).resize((132,132),Image.Resampling.LANCZOS),
                  (round(x-66),round(y-66)),mask.resize((132,132),Image.Resampling.BOX))
    return dst
for i in registered:
    variants=["open","closed"]+(["untracked"] if bridge[i]["rail"] else [])
    for st in variants:image(i,st)
    assert len({files[f"Crossings/{i}-{st}.png"] for st in variants})==len(variants)
print("All 23 crossing plate files pass the shipped Harmony renderer’s size/format gates.")
opening=compose("opening")
base=np.asarray(compose("open"))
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
# Connected colored-pixel paths within a corridor straddling each join.
# Two-pixel antialias tolerance; this is neither a road survey nor a pathfinding test.
def spans(a,left,right):
    n,k=label(a,np.ones((3,3),bool))
    return bool((set(n[a&left])&set(n[a&right]))-{0})
def trace(kind,p,u,ref):
    x,y=map(round,p)
    ny,nx=np.mgrid[y-25:y+26,x-25:x+26]
    q=np.stack((nx,ny),axis=-1)
    ss=(q-p)@u
    near=ref.query(q.reshape(-1,2))[0].reshape(q.shape[:2])
    color=ink(kind.lower(),base[y-25:y+26,x-25:x+26])
    joined=binary_closing(color,np.ones((3,3),bool))|color
    return spans(joined&(near<12)&(np.abs(ss)<20),(ss<=-11),(ss>=11))
joins=[]
for kind,edges,tree in [('Road',road,roads),('Rail',rail,rails)]:
    for i,j in edges:
        explicit=G.get("revised_road_edges",{}).get("|".join(map(str,sorted((i,j))))) if kind=="Road" else None
        ref=cKDTree(list(paths_dense([explicit]))) if explicit else tree
        p,u,dist=socket(i,j,ref)
        ok=trace(kind,p,u,ref)
        joins.append((kind,i,j,'connected' if ok else 'inspect',round(float(p[0]),2),round(float(p[1]),2)))
with (out/'continuity-joins.csv').open('w',newline='') as f:
    w=csv.writer(f);w.writerow(['kind','from','to','pixel_connectivity','map_x','map_y']);w.writerows(joins)
fails=[r for r in joins if r[3]=='inspect']
for k in ('Road','Rail'):
    rr=[r for r in joins if r[0]==k];print(k,len(rr)-sum(r[3]=='inspect' for r in rr),'/',len(rr),'sampled corridors contain a connected stroke.')
print('Seam candidates for visual review:',[(k,a,b) for k,a,b,_,_,_ in fails])
ap=np.asarray(mask)>250
rows=[]
for i,item in bridge.items():
    cl,op=(np.asarray(image(i,s),dtype='int16') for s in ('closed','open'))
    water=ink('water',cl)&ap
    delta=(np.abs(cl-op).max(axis=2)>23)&ap
    # Restrict to deck-colored changes rather than unrelated shoreline pixels.
    warm=(op[:,:,0]>op[:,:,1]+8)&(op[:,:,1]>op[:,:,2]+7)
    stroke=(binary_closing(delta&warm,np.ones((3,3),bool))|(delta&warm))&ap
    labs,n=label(stroke,np.ones((3,3),bool))
    wet_labels=labs[stroke&water]
    if not len(wet_labels):
        rows.append((i,'inspect',0,0,0,0));continue
    best=np.bincount(wet_labels,minlength=n+1);best[0]=0
    deck=labs==best.argmax()
    # Contact with two distinct banks, not just two pixels outside water.
    dry=(~water)&ap
    dlabel,_=label(dry,np.ones((3,3),bool))
    contacts=[(x,y) for x,y in Counter(dlabel[deck&dry]).items() if x and y>=10]
    changed_ink=int((deck&water).sum())
    # The same corridor must NOT carry a continuous deck in the closed sprite.
    near=binary_dilation(deck,iterations=4)
    dark=ink('rail',cl)
    closed_warm=(cl[:,:,0]>cl[:,:,1]+8)&(cl[:,:,1]>cl[:,:,2]+7)
    false_open=False
    if len(contacts)>=2:
        bank1,bank2=sorted(contacts,key=lambda x:-x[1])[:2]
        false_open=spans((closed_warm|dark)&near&ap,dlabel==bank1[0],dlabel==bank2[0])
    rows.append((i,state(i,'opening'),changed_ink,len(contacts),int(false_open),int(deck.sum())))
with (out/'continuity-crossings.csv').open('w',newline='') as f:
    w=csv.writer(f);w.writerow(['cell','opening_plate','wet_deck_pixels','separate_dry_components_contacted','closed_deck_candidate','connected_deck_pixels']);w.writerows(rows)
print('Crossing screen:',rows)
font=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',n)
columns=5
sheet=Image.new('RGB',(1250,70+math.ceil(len(fails)/columns)*125),'#28241d')
d=ImageDraw.Draw(sheet);d.text((14,12),'ATLANTA / CONNECTED-INK AUDIT: LOCATIONS FOR EYE CHECK',font=font(23),fill='#f5e7c7')
img0=Image.fromarray(base)
for idx,(k,a,b,_,x,y) in enumerate(fails):
    i=12+idx%columns*248;j=52+idx//columns*125
    d.text((i,j),f'{k} {a} to {b}',font=font(13),fill='#f5e7c7')
    shot=img0.crop((round(x)-59,round(y)-24,round(x)+59,round(y)+24)).resize((236,96),Image.Resampling.LANCZOS)
    sheet.paste(shot,(i,j+20));d.ellipse((i+115,j+65,i+121,j+71),outline='#faffd7',width=1)
sheet.save(out/'continuity-review.jpg',quality=91,optimize=True)
for k,a,b,_,x,y in fails:
    if (a,b) not in [(4457,4524),(6017,6084)]:continue
    u,v=round(x),round(y);l,t=u-84,v-63
    sheet=img0.crop((l,t,l+168,t+126)).resize((672,504),Image.Resampling.NEAREST)
    d=ImageDraw.Draw(sheet)
    for X in range(l,l+168,10):
        for Y in range(t,t+126,10):
            g,h=4*(X-l),4*(Y-t)
            d.ellipse((g-1,h-1,g+1,h+1),fill='#f0e9bf')
            if (X-l)%20==0 and (Y-t)%20==0:d.text((g+2,h+2),f'{X},{Y}',font=font(9),fill='white',stroke_width=1,stroke_fill='black')
    sheet.save(out/f'debug-{a}-{b}.jpg',quality=94)
closed=compose("closed")
proof=Image.new("RGB",(800,394),'#28241d')
d=ImageDraw.Draw(proof)
for k,(s,caption,x,y) in enumerate([(img0,'Bolton road: creek seam',6217,8745),(img0,'Etowah open: bridge-to-rail seam',4076,6544),(closed,'Etowah closed: no connecting deck',4100,6508)]):
    p=(k%2)*399; q=(k//2)*194
    d.text((p+14,q+8),caption,font=font(16),fill='#f5e7c7')
    im=s.crop((x-91,y-39,x+91,y+39)).resize((368,156),Image.Resampling.LANCZOS)
    proof.paste(im,(p+14,q+32))
proof.save(out/'continuity-focus.jpg',quality=92)
