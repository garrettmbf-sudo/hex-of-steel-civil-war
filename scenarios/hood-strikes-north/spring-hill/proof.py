from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import math,json
S=json.loads(Path('Inputs/pilot.json').read_text())[0]
M=Path('Package/Hood-Strikes-North-Columbia')
root='/usr/share/fonts/truetype/dejavu/'
def F(s=18,b=False,serif=False):return ImageFont.truetype(root+('DejaVuSerif' if serif else 'DejaVuSans')+('-Bold' if b else '')+'.ttf',s)
def output(m,s,step,region):
 x0,y0,x1,y1=region
 dx=step*math.sqrt(3)/2;w=round(step/.85045); pad=step*.97
 frame=Image.new('RGBA',(round((x1-x0)*dx+2*pad),round((y1-y0)*step+2*pad)),'#ded4ba')
 def pt(x,y):return (pad+(x-x0)*dx,pad+(y-y0+.5*(1-x%2))*step)
 art={}
 for c in s['cells']:
  p=(c['x'],c['y']);x,y=pt(*p);n=c['art']
  if x< -w/2 or y< -w/2 or x>frame.width+w/2 or y>frame.height+w/2:continue
  if n not in art:art[n]=Image.open(m/'Graphics/Tiles/Summer'/f'{n}.png').convert('RGBA').resize((w,w),Image.Resampling.LANCZOS)
  frame.alpha_composite(art[n],(round(x-w/2),round(y-w/2)))
 return frame,pt
def tag(d,p,label,off,badge=False):
 x,y=p;dx,dy=off;a,b=x+dx,y+dy;f=F(16,True)
 w=d.textlength(label,font=f)
 d.line((x,y,a+(w+8 if dx<0 else 0),b+10),fill='#493d31',width=2)
 if badge:
  d.polygon([(x,y-7),(x+7,y),(x,y+7),(x-7,y)],fill='#fae2ac',outline='#493d31',width=2)
 else:d.ellipse((x-3,y-3,x+3,y+3),fill='#493d31',outline='#f6e4b8')
 d.rounded_rectangle((a-6,b-2,a+w+6,b+22),radius=4,fill='#f1e3c3',outline='#8b7455')
 d.text((a,b),label,font=f,fill='#342d23')
def label(d,p,s):
 d.text(p,s,font=F(21,True,True),fill='#22515b',stroke_width=2,stroke_fill='#e8d9b6')
def note(d,p,s):d.text(p,s,font=F(14),fill='#524a3c')
def counter(d,pt):
 for u in S['units']:
  k=u['key']; dirs=list((M/'Graphics/Units').iterdir())
  file=next((p for q in dirs for p in q.glob(f'*[{chr(91)}]{k}].png')),None)
  if not file: file=next((p for q in dirs for p in q.glob('*.png') if p.stem.endswith(f'[{k}]')),None)
  if file:
   token=Image.open(file).convert('RGBA'); token.thumbnail((38,38))
   x,y=pt(u['x'],u['y']);d.alpha_composite(token,(round(x-token.width/2),round(y-token.height/2)))
m,pt=output(M,S,46,(6,0,31,29))
d=ImageDraw.Draw(m)
d.line([pt(15,21),pt(14,24)],fill='#aa8150',width=1)
d.text((28,20),'N ↑',font=F(19,True),fill='#3f382f')
def short_link(a,b,f):
 x,y=pt(*a); xx,yy=pt(*b)
 vx,vy=xx-x,yy-y;v=math.hypot(vx,vy);dx,dy=vx/v,vy/v
 a=(x+dx*19,y+dy*19);b=(xx-dx*19,yy-dy*19)
 d.line([a,b],fill='#362c20',width=8);d.line([a,b],fill=f,width=4)
short_link((22,19),(22,20),'#ebd498');short_link((24,20),(24,21),'#ebd498')
counter(m,pt);d=ImageDraw.Draw(m)
tag(d,pt(14,1),'TOWARD FRANKLIN',(-94,35),True)
tag(d,pt(15,15),'SPRING HILL',(-171,-12))
tag(d,pt(15,21),'SOUTH APPROACH',( -204,8),True)
tag(d,pt(22,20),'BRADLEY’S KNOLL',(-16,-115))
tag(d,pt(26,22),'RALLY HILL APPROACH',(-15,-160))
tag(d,pt(14,24),'ARMY WAGON TRAIN',(-188,24))
label(d,pt(15,8),' Columbia Pike')
label(d,(20,410),'Nashville & Decatur RR')
label(d,(860,760),'McCutcheon Creek')
out=Image.new('RGBA',(m.width+56,m.height+138),'#ece0c4')
out.alpha_composite(m,(28,94))
d=ImageDraw.Draw(out)
d.rectangle((27,93,28+m.width,94+m.height),outline='#6b614b',width=2)
d.text((29,13),'SPRING HILL  /  KEEP THE PIKE OPEN',font=F(31,True,True),fill='#30352c')
note(d,(30,59),'HOOD STRIKES NORTH   •   NOVEMBER 29, 1864   •   CENTRAL FIELD CROP')
note(d,(30,out.height-27),'Offline board preview. Labels and pale opening line links annotated; gameplay UI not shown.')
out.convert('RGB').save('Spring-Hill-Opening-Board.jpg',quality=92,optimize=True)
