import csv, math, json, re, sys
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from scipy.spatial import cKDTree
root=Path('.')
board=json.loads(Path('board.json').read_text())
m=json.loads(Path('art/Chickamauga Landscape.json').read_text())
csvdir=Path(sys.argv[1])
tiles={r['Name']:r for r in csv.DictReader((csvdir/'Tiles.csv').open())}
roster={(r['Country'],r['Name']) for r in csv.DictReader((csvdir/'Units.csv').open())}
expected={ (u['Country'],u['Unit']) for u in board['Units'] }
assert len(expected)==97 and expected<=roster
cells=board['Cells']; byid={c['id']:c for c in cells};x0,y0=m['worldLowerLeft'];_,y1=m['worldUpperRight'];ppu=m['pixelsPerUnityUnit']
def pt(c): return ((4.42*c['X']-x0)*ppu,(y1-5.1*(c['Y']+(.5 if c['X']%2==0 else 0)))*ppu)
tree=cKDTree([pt(c) for c in cells])
adj=0
for road,chain in board['RoadChains'].items():
 for k in chain:
  c=byid[k];t=tiles[c['Artwork']]
  assert t['MPCost']==('2' if c['Bridge'] else '1'),(k,c,t)
 for a,b in zip(chain,chain[1:]):assert 152<math.dist(pt(byid[a]),pt(byid[b]))<154,(road,a,b);adj+=1
wood=[tiles[c['Artwork']] for c in cells if c['t']=='woods' and c['Name']=='Forest']
assert wood and all(t['MPCost']=='3' and t['DamageModificator']=='20' for t in wood)
assert len(m['crossings'])==3 and m['bridgeHexes']==4 and m['crossingCenterlineProbes']>=480
for c in cells:
 if c['Bridge']:assert tiles[c['Artwork']]['Bridge']=='true'
print(f'PASS: 97 unit keys; {adj} connected native road edges; roads cost 1, woods cost 3 and have protection 20, bridges cost 2; 3 approaches / 4 bridge cells.')
print(f'PASS: {m["crossingCenterlineProbes"]} centerline samples remained in the exact registered bridge hexes.')
code=Path('src/FieldReadout.cs').read_text()
aliases=dict(re.findall(r'\{"([^"]+)","([^"]+)"\}',code))
assert set(aliases)<={u['Unit'] for u in board['Units']}
history={'johnson_u-2':'Joseph B. Dodge','johnson_u-3':'Philemon P. Baldwin','brannan-1':'John M. Connell','vancleve-3':'Sidney M. Barnes','wood-battery':'George Estep','stewart-battery':'McDonald Oliver','cheatham-battery':'William B. Turner','steedman-battery':'Thomas Burton'}
with Path('art/Chickamauga name reference.csv').open('w',newline='') as f:
 w=csv.writer(f);w.writerow(['Stable ID','Side','Formation','Native key (keep)','Recommended display','Historical commander / modeled role'])
 for u in board['Units']:
  w.writerow([u['Id'],u['Country'],u['Formation'],u['Unit'],aliases.get(u['Unit'],u['Unit'].split(' [')[0][4:]),history.get(u['Id'],u['HistoricalCommander'])])
png=Image.open('art/Chickamauga Registered HD.jpg')
titlefont=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',24)
labelfont=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',15)
views=[]
for label,keys in [('Reed’s Bridge',['18:14','18:15']),('Alexander’s Bridge',['10:26']),('Lee and Gordon’s Mills',['-3:33'])]:
 ps=[pt(byid[x]) for x in keys]; cx=sum(p[0] for p in ps)/len(ps);cy=sum(p[1] for p in ps)/len(ps)
 crops=(int(cx-250),int(cy-185),int(cx+250),int(cy+185))
 base=png.crop(crops).convert('RGBA')
 overlay=Image.new('RGBA',base.size);d=ImageDraw.Draw(overlay)
 for c in cells:
  x,y=pt(c); x-=crops[0];y-=crops[1]
  if -92<x<592 and -80<y<450:
   ring=[(x+88.34*math.cos(math.pi*j/3),y+88.34*math.sin(math.pi*j/3)) for j in range(7)]
   d.line(ring,fill=(57,46,34,87),width=2)
   if c['id'] in keys:
    d.line(ring,fill=(248,220,140,205),width=3)
    d.ellipse((x-3,y-3,x+3,y+3),fill=(255,237,185,228))
 base=Image.alpha_composite(base,overlay).convert('RGB')
 views.append((label,base,keys))
out=Image.new('RGB',(1540,474),'#e9dfc4');d=ImageDraw.Draw(out)
d.text((16,12),'CHICKAMAUGA  /  REGISTERED CROSSINGS',font=titlefont,fill='#3e3529')
d.text((17,42),'Export preview, not a Steam screenshot. Gold outlines mark native bridge cells; center dots are registration marks.',font=labelfont,fill='#5a4b35')
for i,(label,base,keys) in enumerate(views):
 x=10+i*510;out.paste(base,(x,70))
 d.text((x+4,447),label+'  ·  '+', '.join(keys),font=labelfont,fill='#3e3529')
out.save('art/Chickamauga Crossings - Registered.jpg',quality=93,optimize=True)
