from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json
root=Path(__file__).resolve().parents[1]
plan=json.loads((root/'tools/Data/Chickamauga.json').read_text()); by={c['id']:c for c in plan['Cells']}
m=Image.new('RGB',(1350,1310),'#dcd0a8');d=ImageDraw.Draw(m);p=(75,91)
f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',34);small=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',15)
d.text((70,25),'CHICKAMAUGA  /  THE ROAD NETWORK',font=f,fill='#342f29')
d.text((70,69),'Export proof · 450-yard north-up source grid · not an in-game screenshot',font=small,fill='#5d554b')
for c in by.values():
 x,y=c['x']+p[0],c['y']+p[1]
 color='#73929b' if c['Name']=='River' else '#7e8b65' if c['t']=='woods' else '#b8ac83' if c['z']>=790 else '#c6ba90'
 pts=[(x+18*dx,y+20.8*dy) for dx,dy in [(0,-1),(1,-.5),(1,.5),(0,1),(-1,.5),(-1,-.5)]]
 d.polygon(pts,fill=color,outline='#a49b7a')
for n,path in plan['RoadChains'].items():
 a=[(by[k]['x']+p[0],by[k]['y']+p[1]) for k in path]
 d.line(a,fill='#534632',width=6,joint='curve');d.line(a,fill='#ead1a0',width=3,joint='curve')
for n in ("Dry Valley Road","LaFayette Road","Glenn–Kelly Road","Dyer Road","Jay’s Mill Road","Alexander’s Bridge Road","Reed’s Bridge Road","McFarland Gap Road"):
 if n=='LaFayette Road':c=by[plan['RoadChains'][n][7]]
 else:c=by[plan['RoadChains'][n][len(plan['RoadChains'][n])//2]]
 d.text((c['x']+p[0]+4,c['y']+p[1]-18),n,font=small,fill='#231f19',stroke_width=2,stroke_fill='#ead3a2')
for c in by.values():
 if not c.get('Label'):continue
 x,y=c['x']+p[0],c['y']+p[1];d.ellipse((x-5,y-5,x+5,y+5),fill='#263c50' if c['Owner']=='ANA Union' else '#79492e',outline='#f9e8c8',width=2)
 if c['Label'] not in ('McFarland’s Gap','Jay’s Mill'):d.text((x+9,y+4),c['Label'],font=small,fill='#2a261e',stroke_width=2,stroke_fill='#ebd7aa')
m.save(root/'Road and bridge proof.jpg',quality=91,optimize=True)
