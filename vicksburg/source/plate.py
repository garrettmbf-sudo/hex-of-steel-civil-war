"""Paint a north-up proof using the actual native art, terrain and counter keys."""
from pathlib import Path
import json,math
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[1];mod=root/'A-Nation-Asunder'
maps=json.loads((root/'source/native-maps.json').read_text())
def ff(size,b=False):
 return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/'+('DejaVuSerif-Bold.ttf' if b else 'DejaVuSerif.ttf'),size)
for stage in maps:
 tal=stage['Key']=='Assaults'
 scale=.77 if tal else .012
 cells={c['id']:c for c in stage['Cells']}
 if tal:
  left,top,right,bottom=720,490,1630,1230
  scale=1.4
  step=41.569*scale
 else:
  left,top,right,bottom=-1100,-900,max(c['x'] for c in cells.values()),max(c['y'] for c in cells.values())
  scale=.0116;step=1828.8*scale
 w=round((right-left)*scale);h=round((bottom-top)*scale)
 m=26;offset=108
 paper=(233,222,196,255)
 im=Image.new('RGBA',(w+2*m,h+offset+m),paper)
 d=ImageDraw.Draw(im)
 def pt(c):return round((c['x']-left)*scale)+m,round((c['y']-top)*scale)+offset
 tex={}
 live={u['Pos']:u for u in stage['Units'] if u['Round']==1}
 for c in cells.values():
  if not(left-1000<c['x']<right+1000 and top-1000<c['y']<bottom+1000):continue
  x,y=pt(c)
  t=c['Artwork']
  if t not in tex:
   z=Image.open(mod/'Graphics'/'Tiles'/'Summer'/(t+'.png')).convert('RGBA').transpose(Image.Transpose.ROTATE_270)
   tex[t]=z.resize((round(step*1.13),round(step*1.20)),Image.Resampling.LANCZOS)
  z=tex[t]
  im.alpha_composite(z,(x-z.width//2,y-z.height//2))
 d=ImageDraw.Draw(im)
 for c in cells.values():
  if not(left+35<c['x']<right-35 and top+30<c['y']<bottom-35):continue
  u=live.get(c['id'])
  x,y=pt(c)
  if u and tal:
   nation='ANA Union' if u['Side']=='us' else 'ANA Confederacy'
   a=Image.open(mod/'Graphics'/'Units'/nation/(u['Name']+'.png')).convert('RGBA')
   a.thumbnail((68,68),Image.Resampling.LANCZOS);im.alpha_composite(a,(x-34,y-39))
 for c in cells.values():
  if not(left+35<c['x']<right-35 and top+30<c['y']<bottom-35):continue
  label=c.get('Label')
  if not label:continue
  x,y=pt(c)
  label=label.replace('Big Black Railroad Bridge','Big Black Bridge')
  if label=="Eastern rail approach" and tal:continue
  dx,dy={'Big Black Bridge':(-9,13),'Edwards':(-4,-18),'Champion Hill':(7,9),'Great Redoubt':(-75,18),'Third Louisiana Redan':(20,-15)}.get(label,(7,-7))
  d.text((x+dx,y+dy),label,font=ff(13 if tal else 12,True),fill='#2b251e',stroke_width=2,stroke_fill='#eee2c6')
 # Uncropped title bar and clean dark cartographic border.
 d.rectangle((0,0,im.width,offset),fill=paper)
 d.text((m,22),'A NATION ASUNDER   /   VICKSBURG 1863',font=ff(22,True),fill='#302b22')
 d.text((m,58),f"{stage['Title']}   ·   {stage['Yards']:,} yards per hex   ·   native export proof, not a Steam screenshot",font=ff(16),fill='#786750')
 d.rectangle((m-2,offset-2,im.width-m+2,im.height-m+2),outline='#817055',width=2)
 im.convert('RGB').save(root/(stage['Key']+' Plate.jpg'),quality=82,optimize=True)
