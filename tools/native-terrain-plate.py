"""Render a registration QA plate using the shipped tile textures, not the game client."""
import json,math
from pathlib import Path
from functools import lru_cache
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[1]
source=json.loads((root/'tools/Data/Chickamauga.json').read_text())
terrain=root/'A-Nation-Asunder/Graphics/Tiles/Summer'
font=lambda name,size: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVu'+name+'.ttf',size)
def art(c):
 if 'Artwork' in c:return c['Artwork']
 s=c['Name'];x,y=c['X'],c['Y']
 if s=='Forest':return 'ANA Deep Woods' if (x*17+y*13)%5<2 else 'ANA Woods'
 if s=='River':return 'ANA Creek'
 if s=='Plain' and c['z']>=790:return 'ANA Ridge'
 return 'ANA Meadow'
def center(c): return (c['X']*4.42,-c['Y']*5.1-(2.55 if c['X']%2==0 else 0))
@lru_cache(maxsize=112)
def tile(name,pixels):
 return Image.open(terrain/(name+'.png')).convert('RGBA').resize((pixels,pixels),Image.Resampling.LANCZOS)
def window(w,h,px,mid):
 crop=Image.new('RGBA',(w,h),'#202520')
 for c in source['Cells']:
  x,y=center(c);x=int((x-mid[0])*px+w/2);y=int((y-mid[1])*px+h/2)
  k=int(px*2000/330+.5)
  if -k<x<w+k and -k<y<h+k:
   crop.alpha_composite(tile(art(c),k),(x-k//2,y-k//2))
 return crop
marks=[x for x in source['Cells'] if x.get('Label')]
focus=next((x for x in marks if 'Alexander' in x.get('Label','')),None)
if not focus:
 focus=next(x for x in source['Cells'] if x['id'] in source['BridgeTiles'] and 'Alexander' in source['BridgeTiles'][x['id']])
chart=Image.new('RGB',(1750,1020),'#242521');d=ImageDraw.Draw(chart)
d.text((55,32),'Chickamauga · Roads and crossings',font=font('Serif',45),fill='#f0e0b7')
d.text((56,93),'NATIVE MOD ART REGISTER     /     FIELD SERVICE 0.7     /     NOT A STEAM SCREENSHOT',font=font('Sans',18),fill='#cbb987')
d.line((56,132,1694,132),fill='#847858',width=2)
left=window(765,765,4.82,(75,-75));right=window(815,580,19,center(focus))
chart.paste(left,(56,181));chart.paste(right,(875,181))
d.text((57,151),'01 / Whole board',font=font('Sans',18),fill='#f0e0b7')
d.text((875,151),'02 / Alexander’s Bridge approach',font=font('Sans',18),fill='#f0e0b7')
for i,(label,detail) in enumerate([('Roads join at the edges','The cased lines follow the nine scenario route chains.'),('Bridges use their road’s orientation','An unbridged creek does not get a crossing graphic.'),('Map orientation','Native client layout shown; this register is not north-up.')]):
 y=786+i*64
 d.text((875,y),label,font=font('Serif',22),fill='#f0e0b7')
 d.text((876,y+26),detail,font=font('Sans',18),fill='#cbb987')
chart.save(root/'Native road artwork.jpg',quality=91,optimize=True)
