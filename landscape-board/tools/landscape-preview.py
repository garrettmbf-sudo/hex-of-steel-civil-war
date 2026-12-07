"""Show the continuously painted board and native opening pieces, not a Steam capture."""
import json,sys
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[1]
base=Path(sys.argv[1]).resolve()
data=json.loads((base/'tools/Data/Chickamauga.json').read_text())
meta=json.loads((root/'Art/Chickamauga Landscape.json').read_text())
wide=Image.open(root/'Art/Chickamauga Landscape.jpg').convert('RGBA')
p=meta['pixelsPerUnityUnit'];x0,y0=meta['worldLowerLeft'];y1=meta['worldUpperRight'][1]
cells={c['id']:c for c in data['Cells']}
def center(c):
 return ((c['X']*4.42-x0)*p,(y1-5.1*(c['Y']+.5*(c['X']%2==0)))*p)
def f(s,n):return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVu'+s+'.ttf',n)
def patch(bounds,w,h,names,grid):
 a,b,c,d=bounds
 zone=wide.crop((a,b,c,d)).resize((w,h),Image.Resampling.LANCZOS)
 draw=ImageDraw.Draw(zone,'RGBA'); sx=w/(c-a);sy=h/(d-b)
 def xy(k):
  x,y=center(k);return (x-a)*sx,(y-b)*sy
 if grid:
  for k in cells.values():
   x,y=xy(k)
   if not(-120<x<w+120 and -120<y<h+120):continue
   pts=[(-2.947,0),(-1.473,-2.55),(1.473,-2.55),(2.947,0),(1.473,2.55),(-1.473,2.55),(-2.947,0)]
   draw.line([(x+dx*p*sx,y+dy*p*sy) for dx,dy in pts],fill=(53,43,28,73),width=1)
 for u in data['Units']:
  if u['State']=='Scheduled':continue
  x,y=xy(cells[u['NativeHex']])
  if not (-50<x<w+50 and -50<y<h+50):continue
  s=round(1024/100*.37*p*sx)
  q=base/'A-Nation-Asunder/Graphics/Units'/u['Country']/(u['Unit']+'.png')
  tile=Image.open(q).convert('RGBA').resize((s,s),Image.Resampling.LANCZOS)
  zone.alpha_composite(tile,(round(x)-s//2,round(y)-s//2))
 for k in cells.values():
  label=k.get('Label')
  if label not in names:continue
  x,y=xy(k)
  if not (70<x<w-70 and 40<y<h-55):continue
  draw.text((x,y+2.25*p*sy),label,font=f('Serif-Bold',20),fill='#f6e8c1',
            stroke_width=3,stroke_fill='#352b1f',anchor='mt')
 return zone.convert('RGB')
ink='#e8d9b2';sub='#b9ac87'
view=Image.new('RGB',(1830,1190),'#292920');v=ImageDraw.Draw(view)
v.text((47,33),'Chickamauga 1863  /  The Landscape Board',font=f('Serif',51),fill=ink)
v.text((51,105),'PAINTED AS ONE REGISTERED LANDSCAPE, THEN CUT TO THE GAME’S ORIGINAL HEXES',font=f('Sans',19),fill=sub)
v.line((50,151,1780,151),fill='#81714f',width=2)
view.paste(patch((0,0,3142,3121),823,817,('Kelly Field','Snodgrass Hill','McFarland’s Gap','Alexander’s Bridge','Jay’s Mill'),False),(50,215))
v.text((50,171),'01 / Whole battlefield',font=f('Serif',26),fill=ink)
v.text((926,171),'02 / Through the woods toward the ridge',font=f('Serif',26),fill=ink)
view.paste(patch((1260,1380,2050,1955),854,620,('Snodgrass Hill','Kelly Field','Brotherton Field'),True),(926,215))
v.text((926,873),'Woodlands follow the ridge instead of stopping at the hex edges.',font=f('Serif',23),fill=ink)
v.text((926,914),'Form lines follow the measured heights; roads still follow registered routes.',font=f('Sans',19),fill=sub)
v.text((50,1083),'Registered 450-yard hexes   •   Art preview constructed from the actual add-on files, not a Steam screenshot.',font=f('Sans',20),fill=sub)
view.save(root/'Chickamauga Landscape Preview.jpg',quality=86,optimize=True)
