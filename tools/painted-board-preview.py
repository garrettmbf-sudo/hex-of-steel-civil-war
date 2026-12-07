"""Render exact exported map assets at native positions. This is not a client screenshot."""
import json,sys
from functools import lru_cache
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[1]; oldroot=Path(sys.argv[1]).resolve() if len(sys.argv)>1 else None
d=json.loads((root/'tools/Data/Chickamauga.json').read_text())
old=json.loads((oldroot/'tools/Data/Chickamauga.json').read_text()) if oldroot else None
rgb={'cream':'#eaddbc','faint':'#c3b187','rule':'#7e745d','char':'#262720','paper':'#d8c7a0'}
def font(name,n):return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVu'+name+'.ttf',n)
def coord(c):return c['X']*4.42,-5.1*(c['Y']+.5*(c['X']%2==0))
def art(c):
 if 'Artwork' in c:return c['Artwork']
 x,y=c['X'],c['Y']
 if c['Name']=='Forest':return 'ANA Deep Woods' if (x*17+y*13)%5<2 else 'ANA Woods'
 if c['Name']=='River':return 'ANA Creek'
 return 'ANA Ridge' if c['z']>=790 else 'ANA Meadow'
@lru_cache(maxsize=400)
def image(base,key,k):
 p=base/'A-Nation-Asunder/Graphics/Tiles/Summer'/(key+'.png'); im=Image.open(p).convert('RGBA')
 return im.resize((k,k),Image.Resampling.LANCZOS)
def panel(base,data,w,h,scale,mid,show_units=False,show_names=False):
 result=Image.new('RGBA',(w,h),'#171b16')
 cells={c['id']:c for c in data['Cells']}; screen={}
 def pos(c):
  x,y=coord(c);return round((x-mid[0])*scale+w/2),round((y-mid[1])*scale+h/2)
 with Image.open(base/'A-Nation-Asunder/Graphics/Tiles/Summer/ANA Meadow.png') as sample: k=round(scale*sample.width/330)
 for c in cells.values():
  x,y=pos(c);screen[c['id']]=(x,y)
  if -k<x<w+k and -k<y<h+k:result.alpha_composite(image(base,art(c),k),(x-k//2,y-k//2))
 if show_units:
  s=round(scale*1024/100*.37)
  for u in data['Units']:
   if u['State']=='Scheduled':continue
   x,y=screen[u['NativeHex']]
   if not (-s<x<w+s and -s<y<h+s):continue
   p=base/'A-Nation-Asunder/Graphics/Units'/u['Country']/(u['Unit']+'.png')
   im=Image.open(p).convert('RGBA').resize((s,s),Image.Resampling.LANCZOS)
   result.alpha_composite(im,(x-s//2,y-s//2))
 if show_names:
  dr=ImageDraw.Draw(result)
  for c in cells.values():
   if not c.get('Label'):continue
   x,y=screen[c['id']]
   if x<60 or x>w-60 or y<40 or y>h-42:continue
   dr.text((x,y+int(scale*2.5)),c['Label'],font=font('Serif-Bold',max(14,min(22,round(scale*.60)))),
     fill='#f6e9c8',stroke_width=3,stroke_fill='#222b20',anchor='mt')
 return result
def make_frame(size,title,subtitle):
 im=Image.new('RGB',size,rgb['char']);g=ImageDraw.Draw(im)
 g.text((50,26),title,font=font('Serif',44),fill=rgb['cream'])
 g.text((52,90),subtitle,font=font('Sans',17),fill=rgb['faint']);g.line((51,126,size[0]-53,126),fill=rgb['rule'],width=2)
 return im,g
focus={c['Label']:c for c in d['Cells'] if c.get('Label')}
def pl(im,p,xy):
 im.paste(p,xy)
full,g=make_frame((1520,1630),'Chickamauga 1863  /  Painted Atlas','THE REGISTERED 450-YARD BATTLEFIELD     •     EXPORTED TERRAIN AND COUNTERS     •     NOT A STEAM SCREENSHOT')
p=panel(root,d,1420,1410,8.88,(75,-75),True,True)
pl(full,p,(50,150))
g.line((50,1576,1470,1576),fill=rgb['rule'],width=1)
g.text((52,1591),'Native board orientation • opening counters shown at the engine’s default size',font=font('Sans',17),fill=rgb['faint'])
full.save(root/'Chickamauga Painted Atlas - Whole Board.jpg',quality=91,optimize=True)
detail,g=make_frame((1800,1050),'Where the land matters','TWO CLOSE VIEWS OF THE ACTUAL MOD ASSETS     •     NOT A STEAM SCREENSHOT')
for x,name,sub in [(50,'Snodgrass Hill','The woodland canopy gives way to the higher, warmer limestone ground.'),(918,'Alexander’s Bridge','Wheel tracks lead to the timber crossing; ink and ochre mark the bank.')]:
 c=focus[name];p=panel(root,d,832,786,29,coord(c),True,True);pl(detail,p,(x,180))
 g.text((x,143),name,font=font('Serif',25),fill=rgb['cream'])
 g.text((x,991),sub,font=font('Sans',16),fill=rgb['faint'])
detail.save(root/'Chickamauga Painted Atlas - Close Views.jpg',quality=93,optimize=True)
if old:
 comp,g=make_frame((1640,775),'The same board, repainted','ALEXANDER’S BRIDGE APPROACH     •     SAME HEXES, SAME UNITS, SAME CAMERA')
 for x,title,base,data in [(50,'Before  /  Field Service 0.7.1',oldroot,old),(842,'After  /  Painted Atlas 0.8',root,d)]:
  g.text((x,144),title,font=font('Serif',25),fill=rgb['cream'])
  p=panel(base,data,748,548,23,coord(focus['Alexander’s Bridge']),True,True);pl(comp,p,(x,190))
 comp.save(root/'Chickamauga Painted Atlas - Comparison.jpg',quality=91,optimize=True)
