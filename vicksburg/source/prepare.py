#!/usr/bin/env python3
"""Create native authoring data and reusable art; input is the project-owned Vicksburg Foundry."""
from pathlib import Path
import json,math,csv,random,collections,heapq,itertools
from PIL import Image,ImageDraw,ImageFont,ImageEnhance,ImageOps
import numpy as np
from pyproj import Transformer
from scipy.spatial import cKDTree
root=Path(__file__).resolve().parents[1]
mod=root/'A-Nation-Asunder'
inp=root/'input'
utm=Transformer.from_crs(4326,32615,always_xy=True)
wgs=Transformer.from_crs(32615,4326,always_xy=True)
def read(n):return json.loads((inp/n).read_text())
def put(n,o): (root/n).write_text(json.dumps(o,ensure_ascii=False,separators=(',',':'))+'\n')
src=read('vicksburg-configured-board.json')
srcroster=read('vicksburg-roster.json')
army={'us':'ANA Union','cs':'ANA Confederacy'}
dirs=[(1,0),(1,-1),(0,-1),(-1,0),(-1,1),(0,1)]
def hx(a,b):
 d=a['q']-b['q']; e=a['r']-b['r'];return (abs(d)+abs(e)+abs(d+e))//2
def cell(q,r,x,y,t,z):
 return dict(q=q,r=r,X=r,Y=q+(r+1)//2,id=f'{q}:{r}',x=x,y=y,Kind=t,z=round(z),Road=False,Rail=False,
             Bridge=False,Works=False,Owner='cs')
class Board:
 def __init__(self,cells,yards,spacing):
  self.edges={'Road':set(),'Rail':set()}
  self.cells=cells;self.keys={(c['q'],c['r']):c for c in cells}
  self.tree=cKDTree([(c['x'],c['y']) for c in cells]);self.space=spacing;self.yards=yards
 def pick(self,p,eligible=lambda c:True):
  _,indices=self.tree.query(p,k=min(160,len(self.cells)))
  v=next((self.cells[i] for i in indices if eligible(self.cells[i])),None)
  if v is None:raise ValueError(p)
  return v
 def nei(self,c):
  return ((i,self.keys[(c['q']+q,c['r']+r)]) for i,(q,r) in enumerate(dirs) if (c['q']+q,c['r']+r) in self.keys)
 def path(self,a,b,accept=lambda c:True):
  start=(a['q'],a['r']);end=(b['q'],b['r'])
  direct=[(a['x']+(b['x']-a['x'])*k/20,a['y']+(b['y']-a['y'])*k/20) for k in range(21)]
  line=cKDTree(direct); dist={start:0};prev={}; queue=[(hx(a,b),0,start)]
  while queue:
   _,cost,xy=heapq.heappop(queue)
   if cost!=dist[xy]:continue
   if xy==end:
    route=[b]
    while xy!=start:xy=prev[xy];route.append(self.keys[xy])
    return route[::-1]
   for _,c in self.nei(self.keys[xy]):
    if not accept(c) and c is not b:continue
    n=(c['q'],c['r'])
    value=cost+1+line.query((c['x'],c['y']))[0]/self.space*.32
    if value<dist.get(n,float('inf')):
     dist[n]=value;prev[n]=xy;heapq.heappush(queue,(value+hx(c,b),value,n))
  raise ValueError(f'No route {a["id"]} to {b["id"]}')
 def mark(self,walk,flag):
  for c in walk:c[flag]=True
  for a,b in itertools.pairwise(walk):self.edges[flag].add(tuple(sorted((a['id'],b['id']))))
 def stroke(self,points,flag):
  # Rasterize only at hex scale and join adjoining centers. Real water stays blocked.
  prev=None
  for p in points:
   c=self.pick(p,(lambda c:c['Kind']!='River' or c['Bridge']) if flag!='River' else lambda c:True)
   if c is prev:continue
   walk=[c] if prev is None else self.path(prev,c,(lambda c:c['Kind']!='River' or c['Bridge']) if flag!='River' else lambda c:True)
   if flag=='River':
    for x in walk:x.update(Kind='River',Owner=None)
   else:self.mark(walk,flag)
   prev=c

def points_between(ps,st):
 for a,b in zip(ps,ps[1:]):
  n=max(1,int(math.dist(a,b)/st)+1)
  for i in range(n):yield (a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n)
 yield ps[-1]
def scen(b,key,date,turns,days,title,desc,first,stores,deadline,units):
 return dict(Key=key,Date=date,Turns=turns,Days=days,Title=title,Description=desc,First=first,Stores=stores,
    Deadline=deadline,Columns=max(c['X'] for c in b.cells)+1,Rows=max(c['Y'] for c in b.cells)+1,Cells=b.cells,Units=units,Yards=b.yards)

ox,oy,s=src['project']
def foundry(lon,lat):
 x,y=utm.transform(lon,lat);return (x-ox)/s,(oy-y)/s
def land(c): return c['Kind']!='River' or c['Bridge']
types={'water':'River','field':'Plain','woods':'Forest','town':'Town','bottom':'Bottom'}
tac=Board([cell(c['q'],c['r'],c['x'],c['y'],types[c['t']],c['z']) for c in src['hexes']],450,450*.9144/s)
old={c['id']:c for c in src['hexes']}
for c in tac.cells:
 g=old[c['id']]
 c['Works']=bool(g['works'] or g['breastwork'])
 if c['Kind']=='Plain' and (g['slope']>1.15 or g['z']>=260):c['Kind']='Hill'
 if land(c) and c['x']>1518:c['Owner']='us'
for line in src['roads']:tac.stroke(points_between(line,16),'Road')
for line in src['rails']:tac.stroke(points_between(line,16),'Rail')
for loc in src['locations']:
 if loc['kind'] not in ('redan','redoubt','lunette','town','bottom','field'):continue
 c=tac.pick((loc['x'],loc['y']),land)
 name=loc['name']
 if c.get('Label'):raise ValueError(name)
 c.update(Label=name,Owner='cs' if name!='Eastern rail approach' else 'us',Primary=name in ('Vicksburg Courthouse','Stockade Redan','Railroad Redoubt'))
 if loc['kind'] in ('redoubt','redan','lunette'):c.update(Works=True,MajorWork=True)
# Supply flags are meaningful independent of capture objectives.
for point,label,side,receipt in [((1110,830),'City Magazine','cs',32),((1900,665),'Federal Wagon Park','us',50),((1870,1130),'Southern Federal Park','us',36)]:
 c=tac.pick(point,lambda c:land(c) and not c.get('Label'));c.update(Label=label,Owner=side,Depot=receipt)
# Named brigades and batteries from the independent previously registered May roster.
tacunits=[]
used=set()
def unit(name,tag,side,typ,men,position,turn=1,guns=0,fixed=False,rank='brigade'):
 return dict(Name=f'ANA {name} [{tag}]',Side=side,Type=typ,Strength=men,Pos=position['id'],
             Round=turn,Guns=guns,Fixed=fixed,Rank=rank)
def placed(p,prefer=lambda c:True):
 c=tac.pick(foundry(*p),lambda c: land(c) and c['id'] not in used and prefer(c));used.add(c['id']);return c
for code,(name,division,corps,side,pos) in srcroster['commands'].items():
 c=placed(pos);c['Owner']=side;tacunits.append(unit(name,'HQ '+code,side,'HQ',0,c,rank='headquarters'))
for id,name,cmd,officer,strength,coord in srcroster['infantry']:
 side=srcroster['commands'][cmd][3]; c=placed(coord);c['Owner']=side
 tacunits.append(unit(name if 'Legion' in name else name+' Brigade',cmd+'-'+id,side,'Infantry',strength,c))
for id,name,cmd,officer,strength,guns,coord in srcroster['batteries']:
 side=srcroster['commands'][cmd][3];c=placed(coord);c['Owner']=side
 tacunits.append(unit(name,cmd+'-'+id,side,'Artillery',strength,c,guns=guns,fixed=id in ('river1','river2'),rank='battery'))
tactical=scen(tac,'Assaults','1863-05-18',20,0,'The Assaults',
 '450 yards per hex. May 18 opening with 20 abstract battle rounds. The Union fights for the ridge works and the courthouse; the garrison can counterattack or conserve its ammunition. Native terrain cover and initial entrenchment abstract the registered works. The separate theater campaign does not swap into this map.', 'us',{'us':190,'cs':135},'Vicksburg Courthouse',tacunits)

# New theater lattice; it does not copy or splice the two legacy board-game panels.
# LOC 2007629456/86691335 primary maps inform the corridors; watershed beyond
# the Fendall tactical sheet is generalized. Heights are modern 3DEP samples.
places={
 'New Carthage':(-91.169,32.183),'Hard Times':(-91.174,32.039),'Bruinsburg':(-91.179,31.915),
 'Grand Gulf':(-91.056,32.029),'Port Gibson':(-90.983,31.960),'Grindstone Ford':(-90.943,32.027),
 'Rocky Springs':(-90.803,32.087),'Utica':(-90.622,32.110),'Raymond':(-90.424,32.258),
 'Jackson':(-90.184,32.301),'Clinton':(-90.325,32.343),'Bolton':(-90.462,32.350),
 'Edwards':(-90.607,32.332),'Champion Hill':(-90.554,32.322),'Big Black Railroad Bridge':(-90.705,32.3475),
 'Bovina':(-90.717,32.354),'Vicksburg':(-90.878,32.351),'Warrenton':(-90.938,32.243),
 'Snyder’s Bluff':(-90.830,32.480),'Birdsong Ferry':(-90.5884317,32.4440317),
 'Brownsville':(-90.507,32.493),'Canton':(-90.035,32.613),'Crystal Springs':(-90.357,31.988),
 'Auburn':(-90.679,32.199),'Milliken’s Bend':(-91.059,32.460),'South River Road':(-91.100,31.930),
 'Big Black Road Crossing':(-90.780,32.223)}
def project(p):
 x,y=utm.transform(*p);return x-left,top-y
left,_=utm.transform(-91.31,32.22);_,top=utm.transform(-90.60,32.68)
S=2000*.9144
im=Image.open(inp/'campaign-dem.tif')
pa=np.asarray(im)
dx,dy,_=im.tag_v2[33550];_,_,_,l,t,_=im.tag_v2[33922]
def lonlat(x,y):return wgs.transform(left+x,top-y)
def shade(x,y):
 lon,lat=lonlat(x,y)
 c,r=round((lon-l)/dx-.5),round((t-lat)/dy-.5)
 return round(float(pa[min(max(r,0),len(pa)-1),min(max(c,0),pa.shape[1]-1)])*3.28084)
sheet=[]
for r in range(63):
 for c in range(73):
  x=S*(c-.5*(r%2));y=S*(.8660254*r)
  z=shade(x,y)
  band=max(abs(z-shade(x+650,y)),abs(z-shade(x,y+650)))
  k='Bottom' if z<105 else 'Hill' if band>61 else 'Forest' if band>28 or (z>195 and (r*37+c*17)%11<6) else 'Plain'
  sheet.append(cell(c-(r+1)//2,r,x,y,k,z))
op=Board(sheet,2000,S)
# Period bend locally constrains the centerline; broad west/south segments are modeled.
ms=[(-91.253,31.80),(-91.209,31.875),(-91.191,31.925),(-91.159,31.956),(-91.130,31.992),
 (-91.091,32.024),(-91.054,32.081),(-91.123,32.139),(-91.091,32.190),(-90.997,32.224),(-90.978,32.291),
 (-90.922,32.316),(-90.895,32.346),(-90.914,32.369),(-90.913,32.401),(-91.008,32.414),
 (-91.073,32.479),(-91.060,32.556),(-91.109,32.624),(-91.163,32.697)]
bb=read('big-black-source.json')['lines'][0]
bb=[(-91.08,32.061),(-90.941,32.080),(-90.851,32.136),(-90.775,32.187)]+bb[::8]+[bb[-1],(-90.50,32.532),(-90.45,32.598),(-90.38,32.677)]
op.stroke(points_between(list(map(project,ms)),S*.35),'River')
op.stroke(points_between(list(map(project,bb)),S*.35),'River')
crossings=['Big Black Railroad Bridge','Birdsong Ferry','Big Black Road Crossing']
at={}
for n in crossings:
 c=op.pick(project(places[n]),lambda c:c['Kind']=='River')
 c.update(Bridge=True,Owner='cs',Road=True)
 at[n]=c
for name,v in places.items():
 if name in at:continue
 p=project(v)
 c=op.pick(p,lambda c:land(c) and c not in at.values())
 at[name]=c
west={'Hard Times','New Carthage','Milliken’s Bend'}
union=west|{'South River Road','Bruinsburg'}
primary={'Vicksburg','Jackson','Port Gibson','Big Black Railroad Bridge','Bruinsburg'}
labels=primary|{'Champion Hill','Grand Gulf','Raymond','Canton','Snyder’s Bluff','Edwards','Warrenton','Birdsong Ferry','New Carthage','Hard Times','Rocky Springs','Grindstone Ford','Clinton','Milliken’s Bend','Bolton','Bovina','Utica'}
depots={'Bruinsburg':45,'Milliken’s Bend':15,'Grand Gulf':18,'Canton':28,'Jackson':36,'Snyder’s Bluff':17,'South River Road':18}
for name in labels|depots.keys():
 c=at[name]
 c.update(Label=name if name!='South River Road' else 'Federal Landing Stores',Owner='us' if name in union else 'cs',Primary=name in primary)
 if name in depots:c.update(Depot=depots[name])
 if name in ('Vicksburg','Grand Gulf','Snyder’s Bluff'):c.update(Works=True,MajorWork=True)
 if name in ('Canton','Raymond','Jackson','Clinton','Port Gibson','Edwards'):c['Kind']='Town'
# Ownership in the Union west-bank operating area; east bank starts contested at landing only.
for c in op.cells:
 if c['Owner'] is None or c.get('Label'):continue
 lon,lat=lonlat(c['x'],c['y'])
 river=min(ms,key=lambda v:abs(v[1]-lat))[0]
 if lon<river-.014:c['Owner']='us'
roads=[
 ['Hard Times','New Carthage','Milliken’s Bend'],
 ['Bruinsburg','South River Road','Port Gibson','Grindstone Ford','Rocky Springs','Utica','Raymond','Jackson'],
 ['Grand Gulf','Port Gibson'],['Grand Gulf','Rocky Springs','Big Black Road Crossing','Auburn','Raymond'],
 ['Rocky Springs','Auburn','Edwards'],['Utica','Crystal Springs','Jackson'],
 ['Raymond','Champion Hill','Edwards','Big Black Railroad Bridge','Bovina','Vicksburg'],
 ['Jackson','Clinton','Bolton','Edwards'],['Vicksburg','Warrenton','Grand Gulf'],
 ['Vicksburg','Snyder’s Bluff','Birdsong Ferry','Brownsville','Canton'],['Canton','Jackson']]
for r in roads:
 for a,b in itertools.pairwise(r):
  op.mark(op.path(at[a],at[b],land),'Road')
for a,b in itertools.pairwise(['Vicksburg','Bovina','Big Black Railroad Bridge','Edwards','Bolton','Clinton','Jackson','Canton']):
 op.mark(op.path(at[a],at[b],land),'Rail')
# Divisional counters deliberately do not reuse the earlier campaign's commercial point values.
# Dates/strengths are scenario tuning; commanders and roles use the NPS orders of battle.
ops=[
 ('Osterhaus Division','osterhaus','us','Infantry',4100,'Bruinsburg',1),('Carr Division','carr','us','Infantry',4900,'South River Road',1),
 ('Hovey Division','hovey','us','Infantry',5300,'Bruinsburg',2),('A. J. Smith Division','ajsmith','us','Infantry',4550,'South River Road',2),
 ('Logan Division','logan','us','Infantry',5150,'Bruinsburg',3),('Crocker Division','crocker','us','Infantry',5100,'South River Road',4),
 ('Steele Division','steele','us','Infantry',5400,'Bruinsburg',8),('Tuttle Division','tuttle','us','Infantry',5200,'South River Road',9),
 ('Blair Division','blair','us','Infantry',3900,'Bruinsburg',12),('McArthur Division','mcarthur','us','Infantry',3300,'South River Road',14),
 ('Lauman Division','lauman','us','Infantry',4250,'Bruinsburg',23),('Herron Division','herron','us','Infantry',4050,'South River Road',46),
 ('Kimball Division','kimball','us','Infantry',5400,'Bruinsburg',37),('Potter Division','potter','us','Infantry',4050,'South River Road',49),
 ('De Golyer Battery','degolyer','us','Artillery',135,'Bruinsburg',4),('Loomis Battery','loomis','us','Artillery',125,'South River Road',8),
 ('Federal Cavalry Screen','cav','us','Cavalry',750,'Bruinsburg',6),('Ulysses S. Grant','grant','us','HQ',0,'Bruinsburg',4),
 ('John A. McClernand','mcclernand','us','HQ',0,'South River Road',1),('James B. McPherson','mcpherson','us','HQ',0,'Bruinsburg',5),
 ('William T. Sherman','sherman','us','HQ',0,'South River Road',10),
 ('Green Brigade','green','cs','Infantry',1650,'Port Gibson',1),('Cockrell Brigade','cockrell','cs','Infantry',2150,'Grand Gulf',1),
 ('Tracy Brigade','tracy','cs','Infantry',2550,'Grindstone Ford',1),('Baldwin Brigade','baldwin','cs','Infantry',2150,'Warrenton',1),
 ('Barton Brigade','barton','cs','Infantry',2400,'Vicksburg',1),('Cumming Brigade','cumming','cs','Infantry',2400,'Bovina',1),
 ('S. D. Lee Brigade','sdlee','cs','Infantry',2400,'Edwards',1),('Reynolds Brigade','reynolds','cs','Infantry',1750,'Warrenton',1),
 ('Vaughn Brigade','vaughn','cs','Infantry',1300,'Vicksburg',1),('Shoup Brigade','shoup','cs','Infantry',2300,'Vicksburg',1),
 ('Hébert Brigade','hebert','cs','Infantry',3100,'Snyder’s Bluff',1),('Moore Brigade','moore','cs','Infantry',2950,'Snyder’s Bluff',1),
 ('Tilghman Brigade','tilghman','cs','Infantry',1900,'Big Black Railroad Bridge',1),('Featherston Brigade','featherston','cs','Infantry',2650,'Canton',3),
 ('Buford Brigade','buford','cs','Infantry',2900,'Jackson',5),('Gregg Brigade','gregg','cs','Infantry',2900,'Crystal Springs',9),
 ('Walker Brigade','walker','cs','Infantry',2000,'Jackson',13),('Gist Brigade','gist','cs','Infantry',2100,'Jackson',16),
 ('Ector Brigade','ector','cs','Infantry',1650,'Canton',19),('Breckinridge Division','breck','cs','Infantry',5400,'Canton',35),
 ('W. H. Jackson Cavalry','whjackson','cs','Cavalry',1250,'Canton',27),
 ('Guibor Battery','guibor','cs','Artillery',100,'Grand Gulf',1),('Cherokee Battery','cherokee','cs','Artillery',108,'Vicksburg',1),
 ('John C. Pemberton','pemberton','cs','HQ',0,'Vicksburg',1),('John S. Bowen','bowen','cs','HQ',0,'Grand Gulf',1),
 ('William W. Loring','loring','cs','HQ',0,'Edwards',1),('Joseph E. Johnston','johnston','cs','HQ',0,'Canton',15)]
opunits=[];used=set();when=collections.defaultdict(set)
for name,tag,side,typ,men,where,day in ops:
 c=at[where]
 pos=op.pick((c['x'],c['y']),lambda x:land(x) and x['id'] not in (used if day==1 else when[day]) and
             (side=='cs' or x['Owner']=='us' or (day>1 and where=='Port Gibson')))
 if day==1:used.add(pos['id']);pos['Owner']=side
 else:when[day].add(pos['id'])
 opunits.append(unit(name,('HQ ' if typ=='HQ' else 'op-')+tag,side,typ,men,pos,day,6 if typ=='Artillery' else 0,rank='division' if typ=='Infantry' and 'Division' in name else 'brigade'))
campaign=scen(op,'Campaign','1863-04-30',70,1,'River to the Redoubts',
 'One continuous 2,000-yard campaign board, April 30 to July 8. The first Federal lift has come ashore. Take or contest the landing depots, Port Gibson, Raymond, Jackson, Champion Hill and the Big Black crossings. Confederate forces can abandon ground and form a field army; Union forces can concentrate or bypass. Holding the city at deadline is the main assessment. Reinforcement days and stocks are scenario estimates. No scripted historical transfer to the separate 450-yard battle.',
 'us',{'us':150,'cs':140},'Vicksburg',opunits)

mod.mkdir(exist_ok=True)
atlas=Image.open(inp/'vicksburg-flat.webp').convert('RGB')
palette={'Plain':'#b6ab78','Forest':'#536344','Hill':'#aa895d','Bottom':'#7a8063','Town':'#a6856a','River':'#577281','Works':'#8f7253'}
cropopt={}
for key in palette:
 cand=[c for c in tac.cells if ((c['Kind']==key and key!='Works') or (key=='Works' and c['Works']))
       and 35<c['x']<1965 and 35<c['y']<2145 and (not c['Road'] and not c['Rail'] or key in ('Town','Works'))]
 if not cand:cand=[c for c in tac.cells if c['Kind']==key]
 cropopt[key]=cand
swatches={};tiledefs={}
tdir=mod/'Graphics'/'Tiles'/'Summer';tdir.mkdir(parents=True,exist_ok=True)
for c in (op,tac):
 for h in c.cells:
  kind='Works' if h['Works'] else h['Kind']
  if h['Kind']=='River' and h['Bridge']:kind='Bridge'
  road=tuple(i for i,n in c.nei(h) if tuple(sorted((h['id'],n['id']))) in c.edges['Road'])
  rail=tuple(i for i,n in c.nei(h) if tuple(sorted((h['id'],n['id']))) in c.edges['Rail'])
  var=0 if kind in ('Bridge','Town') else (abs(h['q']*391+h['r']*183))%(2 if road or rail else 5)
  defcode=(kind,var,road,rail,h['Bridge'])
  if defcode not in tiledefs:
   key='ANA Vicks '+('Water' if kind=='River' and var==0 else f'{kind} {var}')
   if rail:key+=' L'+''.join(map(str,rail))
   if road:key+=' R'+''.join(map(str,road))
   ty={'Plain':'Plain','Forest':'Forest','Hill':'Hill','Bottom':'Marsh','Town':'Plain','River':'River','Bridge':'Bridge','Works':'Trench'}[kind]
   if road and kind not in ('Bridge','Works','Town'):ty='Road'
   mp=2 if kind=='Bridge' else 1 if road else {'Plain':2,'Forest':3,'Hill':3,'Bottom':4,'Town':2,'River':4,'Works':2}[kind]
   cover={'Plain':0,'Forest':20,'Hill':14,'Bottom':10,'Town':20,'River':0,'Works':28,'Bridge':0}[kind]
   dtype={'Forest':'FilterForest','River':'FilterRiver','Bridge':'FilterRoad'}.get(ty,'FilterRoad' if road else 'FilterAll')
   tiledefs[defcode]=(key,['Summer',key,ty,dtype,mp,cover,str(kind=='Bridge').lower(),str(bool(rail)).lower(),str(kind!='River').lower()])
  h['Artwork']=tiledefs[defcode][0]
sz=144
mask=Image.new('L',(sz*2,sz*2));pix=ImageDraw.Draw(mask);pix.polygon([(2,sz),(sz//2,14),(sz*3//2,14),(sz*2-2,sz),(sz*3//2,sz*2-14),(sz//2,sz*2-14)],fill=255)
# Deliberately let terrain paint reach the ordinary native tile footprint.
mask=mask.resize((sz,sz),Image.Resampling.LANCZOS)
for (kind,var,road,rail,bridge),(key,row) in tiledefs.items():
 base='River' if bridge else kind
 seed=random.Random(kind+str(var))
 if (base,var) not in swatches:
  c=seed.choice(cropopt[base]);x,y=c['x'],c['y']
  texture=atlas.crop((int(x)-17,int(y)-17,int(x)+17,int(y)+17)).rotate(90).resize((sz,sz),Image.Resampling.BICUBIC)
  swatches[(base,var)]=Image.blend(texture,Image.new('RGB',(sz,sz),palette[base]),.20)
 tex=swatches[(base,var)].copy()
 dr=ImageDraw.Draw(tex)
 center=(sz/2,sz/2)
 # World (X=r) runs right; increasing native Y appears upward.
 normal=[(0,-1),(-.866,-.5),(-.866,.5),(0,1),(.866,.5),(.866,-.5)]
 def endpoints(i):
  w,h=normal[i];return (center[0]+w*67,center[1]+h*69)
 for i in road:
  dr.line((center,endpoints(i)),fill='#6f5640',width=9);dr.line((center,endpoints(i)),fill='#bfa47c',width=6)
 if kind=='Town' and not road:
  for k in range(5):
   x,y=seed.randint(35,104),seed.randint(39,105)
   dr.rectangle((x+3,y+3,x+14,y+12),fill='#776555');dr.rectangle((x,y,x+11,y+8),fill=seed.choice(['#8d614f','#ad9672','#6c6260']),outline='#514437')
 if kind=='Works':
  dr.arc((31,32,114,115),225,339,fill='#4c392a',width=7);dr.arc((33,30,114,111),225,339,fill='#bb9066',width=4)
 for i in rail:
  x,y=endpoints(i);x0,y0=center
  ax,ay=x-x0,y-y0;nx,ny=-ay/math.hypot(ax,ay),ax/math.hypot(ax,ay)
  dr.line((center,(x,y)),fill='#564d43',width=9)
  for j in range(12):
   wx,wy=x0+ax*j/11,y0+ay*j/11
   dr.line((wx-5*nx,wy-5*ny,wx+5*nx,wy+5*ny),fill='#b0916c',width=1)
  for q in (-2.6,2.6):dr.line((x0+nx*q,y0+ny*q,x+nx*q,y+ny*q),fill='#332f2c',width=1)
 if bridge:
  for i in rail or road:
   x,y=endpoints(i);x0,y0=center
   dr.line((center,(x,y)),fill='#b08964',width=12)
   dr.line(((x*.2+x0*.8,y*.2+y0*.8),(x*.80+x0*.20,y*.80+y0*.20)),fill='#493931',width=3)
 tex=tex.convert('RGBA');tex.putalpha(mask);tex.quantize(128,method=Image.Quantize.FASTOCTREE).save(tdir/(key+'.png'),optimize=True)
# Neutral edge padding outside the odd-row polygon of the 450-yard original.
assert any(r[0]=='ANA Vicks Water' for r in tiledefs.values())
with (mod/'CSV'/'Tiles.csv').open('w',newline='') as f:
 w=csv.writer(f);w.writerow(['Season','Name','Type','FilterType','MPCost','DamageModificator','Bridge','Railroad','Capturable']);w.writerows(r for _,r in sorted(tiledefs.values()))
seed=csv.DictReader((mod/'CSV'/'Units.csv').open())
template=next(seed)
fonts='/usr/share/fonts/truetype/dejavu/'
def face(size,bold=False):return ImageFont.truetype(fonts+('DejaVuSerif-Bold.ttf' if bold else 'DejaVuSerif.ttf'),size)
roles={}
def counter(u,name,kind):
 im=Image.new('RGBA',(512,512));d=ImageDraw.Draw(im)
 side=u['Side']
 bg=(50,66,78) if side=='us' else (79,62,47)
 tint=(177,196,209) if side=='us' else (206,181,148)
 d.rounded_rectangle((86,107,432,420),radius=36,fill='#1e1b19')
 d.rounded_rectangle((80,98,426,409),radius=36,fill=bg,outline='#ac916a',width=6)
 d.rounded_rectangle((88,107,418,400),radius=30,outline='#d3c4a6',width=2)
 role={'HQ':'HQ','Artillery':'battery','Cavalry':'USA-cav' if side=='us' else 'CSA-cav'}.get(kind,'USA' if side=='us' else 'CSA')
 if role not in roles:roles[role]=Image.open(inp/(role+'.webp')).convert('RGBA')
 part=roles[role].copy()
 part.thumbnail((280,164),Image.Resampling.LANCZOS)
 im.alpha_composite(part,(253-part.width//2,198-part.height//2))
 d.rectangle((108,285,398,287),fill='#b69a70')
 plain=name.replace(' Brigade',' Bde.').replace(' Division',' Div.').replace(' Battery',' Bty.')
 size=25
 while d.textlength(plain,font=face(size,True))>278 and size>15:size-=1
 d.text((253,310),plain,anchor='mm',font=face(size,True),fill='#faf1df')
 detail='COMMAND' if kind=='HQ' else f"{u['Guns']} GUNS" if kind=='Artillery' else ('MOUNTED' if kind=='Cavalry' else u['Rank'].upper())
 d.text((253,353),detail,anchor='mm',font=face(18),fill=tint)
 out=mod/'Graphics'/'Units'/army[side]/(u['Name']+'.png')
 out.parent.mkdir(parents=True,exist_ok=True);im.quantize(192,method=Image.Quantize.FASTOCTREE).save(out,optimize=True)
unit_rows={}
for st in (campaign,tactical):
 for u in st['Units']:
  n=u['Name'];kind=u['Type'];v=u['Strength'];hq=kind=='HQ';battery=kind=='Artillery';cav=kind=='Cavalry'
  type_='Artillery' if battery else 'Infantry'
  hp=6 if hq else 7 if battery else max(5,min(18,round(v/(350 if st['Key']=='Campaign' else 170))))
  mobility=0 if u['Fixed'] else 7 if cav else 5 if hq else 3 if battery else 4 if st['Key']=='Campaign' else 5
  soft=0 if hq else (5 if u['Guns']>=6 else 4) if battery else 3 if cav else 5 if u['Rank']=='division' else 4
  info={**template,'Country':army[u['Side']], 'Name':n,'MaxHP':hp,'Visibility':4 if cav else 3 if hq else 2,
    'Range':2 if hq or (battery and st['Key']=='Assaults') else 1,'SoftDamage':soft,'HardDamage':0 if hq else 1,
    'MaxAmmo':0 if hq else 5 if battery else 6,'MaxMP':mobility,'MaxAutonomy':10,'MoveOrAttack':'true' if battery else 'false',
    'IsCommander':'true' if hq else 'false','IsCavalry':'true' if cav else 'false','NoCapture':'true' if hq or u['Fixed'] else 'false',
    'CommanderTargets':'FilterInfantry' if hq else '','Type':type_,'FilterType':'FilterArtillery' if battery else 'FilterInfantry',
    'MovementSound':'ANA Artillery Team' if battery else 'ANA Cavalry Hooves' if cav or hq else 'ANA Infantry March',
    'AttackSound':'ANA Field Cannon' if battery else 'ANA Carbine Fire' if cav else 'ANA Musket Volley'}
  if n in unit_rows and unit_rows[n]!=info:raise ValueError('Native key collision '+n)
  unit_rows[n]=info
  counter(u,n.split(' [')[0][4:],kind)
with (mod/'CSV'/'Units.csv').open('w',newline='') as f:
 w=csv.DictWriter(f,fieldnames=list(template),quoting=csv.QUOTE_ALL);w.writeheader();w.writerows(unit_rows.values())
(mod/'Manifest.json').write_text(json.dumps({'modName':'A Nation Asunder • Vicksburg 1863','modVersion':'0.1.0','modAuthor':'A Nation Asunder','supportedGameVersion':'8.5.2+','dependencies':'None','modDescription':'Native full-arc campaign and separate brigade battle, playable from both sides.'},ensure_ascii=False,indent=2)+'\n')
for b,st in ((op,campaign),(tac,tactical)):
 st['RouteEdges']={k:sorted(v) for k,v in b.edges.items()}
put('source/native-maps.json',[campaign,tactical])
# North-up truthful exported map preview, not a Steam screenshot.
for b,st in ((op,campaign),(tac,tactical)):
 w=max(c['x'] for c in b.cells);h=max(c['y'] for c in b.cells)
 k=1650/w;pad=58;step=b.space*k
 im=Image.new('RGB',(round(w*k)+2*pad,round(h*k)+2*pad+35),'#eaddbd');d=ImageDraw.Draw(im)
 def pix(c):return pad+c['x']*k,pad+28+c['y']*k
 for c in b.cells:
  x,y=pix(c); ground='Works' if c['Works'] else c['Kind']
  col=palette[ground]
  if c['Bridge']:col='#a38356'
  r=step/math.sqrt(3)
  d.polygon([(x+r*math.cos(math.pi*(i/3+.5)),y+r*math.sin(math.pi*(i/3+.5))) for i in range(6)],fill=col,outline='#f0deb590',width=1)
 for c in b.cells:
  for i,n in b.nei(c):
   if c['id']>=n['id']:continue
   if tuple(sorted((c['id'],n['id']))) in b.edges['Road']:d.line([pix(c),pix(n)],fill='#d1a678',width=2)
   if tuple(sorted((c['id'],n['id']))) in b.edges['Rail']:d.line([pix(c),pix(n)],fill='#44352f',width=2)
 for c in b.cells:
  if 'Label' not in c:continue
  x,y=pix(c)
  d.ellipse((x-4,y-4,x+4,y+4),fill='#a54c31' if c['Owner']=='cs' else '#284d69',outline='#f7e7bf')
  label=c['Label'].replace('Big Black Railroad Bridge','Big Black Bridge')
  dx,dy={'Big Black Railroad Bridge':(-10,13),'Edwards':(-1,-19),'Champion Hill':(7,9),'Gulf':(7,-6)}.get(c['Label'],(7,-6))
  d.text((x+dx,y+dy),label,font=face(13,True),fill='#2b2620',stroke_width=2,stroke_fill='#f1e6cc')
 d.text((pad,14),'VICKSBURG 1863  /  '+st['Title'].upper(),font=face(28,True),fill='#34291f')
 d.text((pad,49),f"{st['Yards']:,} yards per hex  ·  native scenario map data  ·  north up",font=face(15),fill='#66533c')
 im.save(root/(st['Key']+' Board.jpg'),quality=89,optimize=True)
print(json.dumps({'tileKeys':len(tiledefs),'unitKeys':len(unit_rows),'maps':[{k:st[k] for k in ('Key','Turns','Columns','Rows','Yards')}|{'groundHexes':len(st['Cells']),'units':len(st['Units'])} for st in (campaign,tactical)]},indent=2))
