"""Generate registered road graphics using the official client flat-top lattice."""
import csv,json
from collections import defaultdict
from pathlib import Path
from PIL import Image,ImageDraw
root=Path(__file__).resolve().parents[1]
p=root/'tools/Data/Chickamauga.json'
data=json.loads(p.read_text())
cells={x['id']:x for x in data['Cells']}
table=root/'A-Nation-Asunder/CSV/Tiles.csv'
out=root/'A-Nation-Asunder/Graphics/Tiles/Summer'
with table.open(newline='') as f:
 reader=csv.DictReader(f); fields=reader.fieldnames
 records=[x for x in reader if ' - ' not in x['Name']]
stock={x['Name']:x for x in records}
stock['ANA Bridge'].update(Type='Bridge',FilterType='FilterRoad',MPCost='2')
links=defaultdict(set)
for chain in data['RoadChains'].values():
 for a,b in zip(chain,chain[1:]):
  links[a].add(b);links[b].add(a)
# N, NE, SE, S, SW, NW (world Y increases north, image Y increases south).
points=[(256,39),(445,148),(445,364),(256,473),(67,364),(67,148)]
step={(0,2):0,(1,1):1,(1,-1):2,(0,-2):3,(-1,-1):4,(-1,1):5}
def side(a,b):
 delta=(b['X']-a['X'],2*(b['Y']-a['Y'])+int(b['X']%2==0)-int(a['X']%2==0))
 return step[delta]
kinds={}
for c in data['Cells']:
 a=c['id']
 if c['Name']!='Road' and not c['Bridge']:continue
 dirs=sorted(side(c,cells[b]) for b in links[a])
 if not 1<=len(dirs)<=4:raise ValueError(a)
 base='ANA Bridge' if c['Bridge'] else ('ANA Woodland Road' if c['t']=='woods' else 'ANA Road')
 key=base+' - '+''.join(map(str,dirs))
 cell_type=stock[base].copy()
 cell_type['Name']=key
 c['Artwork']=key
 kinds[key]=(base,dirs,cell_type)
# Names use '- route' suffix; only this script's generated variants are pruned.
for f in out.glob('ANA * - [0-5]*.png'):f.unlink()
for key,(base,dirs,rec) in sorted(kinds.items()):
 stock_image=out/(('ANA Creek' if base=='ANA Bridge' else base)+'.png')
 im=Image.open(stock_image).convert('RGBA').resize((512,512),Image.Resampling.LANCZOS)
 alpha=im.getchannel('A')
 d=ImageDraw.Draw(im)
 for s in dirs:
  x,y=points[s]
  # Extend through the hex perimeter so exports join without transparent gaps.
  ex,ey=round(256+(x-256)*1.10),round(256+(y-256)*1.10)
  if base=='ANA Bridge':
   d.line((256,256,ex,ey),fill='#443726',width=36)
   d.line((256,256,ex,ey),fill='#8b7050',width=27)
  else:
   d.line((256,256,ex,ey),fill='#7f6e46',width=26)
   d.line((256,256,ex,ey),fill='#bfa47a',width=20)
   d.line((256,256,ex,ey),fill='#aa8960',width=7)
 if base=='ANA Bridge':
  from math import hypot
  d.ellipse((238,238,274,274),fill='#443726')
  d.ellipse((243,243,269,269),fill='#9c7f57')
  for s in dirs:
   x,y=points[s]
   mag=hypot(x-256,y-256)
   ux,uy=(x-256)/mag,(y-256)/mag
   for t in range(10,240,8):
    cx,cy=256+ux*t,256+uy*t
    d.line((cx-uy*13,cy+ux*13,cx+uy*13,cy-ux*13),fill='#513d28',width=2)
 else:
  d.ellipse((246,246,266,266),fill='#bfa47a')
 im.putalpha(alpha)
 im.resize((2000,2000),Image.Resampling.BILINEAR).quantize(colors=100,dither=Image.Dither.NONE).save(out/(key+'.png'),optimize=True)
 records.append(rec)
records=[r for r in records if ' - ' not in r['Name'] or r['Name'] in kinds]
with table.open('w',newline='') as f:
 w=csv.DictWriter(f,fields);w.writeheader();w.writerows(records)
p.write_text(json.dumps(data,separators=(',',':'),ensure_ascii=False)+'\n')
print(f"{len(links)} road and bridge cells; {len(kinds)} graphic variants")
