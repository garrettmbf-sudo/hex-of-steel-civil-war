"""Register small verifiable map symbols in the asset pipeline, preserving native alpha."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageChops
import json
D=Path('Package/Hood-Strikes-North-Columbia/Graphics/Tiles/Summer')
S={
 'columbia':{(38,3):'objective',(38,8):'stores',(17,28):'stores'},
 'pilot':{(15,21):'objective',(16,15):'stores',(26,23):'stores',(14,1):'relay'},
}
I={}
for name,marks in S.items():
 st=json.loads((Path('Inputs')/(name+'.json')).read_text())[0]
 d={(e['x'],e['y']):e['art'] for e in st['cells']}
 for key,kind in marks.items():
  fn=D/(d[key]+'.png'); old=Image.open(fn).convert('RGBA')
  # Set at lower right so the actual road and the center of a counter stay readable.
  x,y=104,99
  alpha=old.getchannel('A'); a=ImageDraw.Draw(old)
  outline='#54412e';paper='#f6e1ad';dark='#4a3f2f'
  if kind=='objective':
   a.polygon([(x,y-13),(x+13,y),(x,y+13),(x-13,y)],fill=outline)
   a.polygon([(x,y-9),(x+9,y),(x,y+9),(x-9,y)],fill=paper)
   a.polygon([(x,y-4),(x+4,y),(x,y+4),(x-4,y)],fill=dark)
  elif kind=='relay':
   a.rounded_rectangle((x-12,y-12,x+12,y+12),radius=3,fill=outline)
   a.rounded_rectangle((x-9,y-9,x+9,y+9),radius=2,fill=paper)
   a.line((x,y+5,x,y-5),fill=dark,width=3)
   a.line((x-5,y,x,y-5,x+5,y),fill=dark,width=2)
  else:
   a.ellipse((x-11,y-11,x+11,y+11),fill=outline)
   a.ellipse((x-8,y-8,x+8,y+8),fill=paper,outline=dark,width=1)
   a.line((x-7,y,x+7,y),fill=dark,width=2)
   a.line((x,y-7,x,y+7),fill=dark,width=2)
   a.line((x-5,y-5,x+5,y+5),fill=dark,width=1)
   a.line((x-5,y+5,x+5,y-5),fill=dark,width=1)
  old.putalpha(alpha)
  old.save(fn,optimize=True)
  I[fn.stem]=kind
assert len(I)==7
print('Registered 7 map marks:',I)
