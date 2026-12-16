"""Offline design proof using the mod's own terrain and counter PNGs."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np,json,math,re
P=Path(__file__).parent
mod=P/'../manpower/Package/Hood-Strikes-North-Columbia'
painted=P/'../pike-art/painted'
s=json.loads((P/'Inputs/pilot.json').read_text())[0]
style=(P/'Port/Runtime/SeamEngraving.cs').read_text()
colors={k:'#'+v for k,v in re.findall(r'([A-Za-z]+) = 0x([0-9A-F]{6})',style)}
shapes={nm:[list(map(float,m.strip().replace('f','').split(','))) for m in re.findall(r'new Stroke\(([^)]*)\)',z)] for nm,z in re.findall(r'(Firm|Strained|Split) = Array.AsReadOnly\(new\[\] \{(.*?)\}\);',style,re.S)}
assert shapes.keys()=={'Firm','Strained','Split'}
outline=float(re.search(r'Outline = ([.0-9]+)f',style).group(1))
Z=2;W,H=1060,630
im=Image.new('RGB',(W*Z,H*Z),'#F1E6D0');d=ImageDraw.Draw(im)
def f(n,serif=False):return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVu'+('Serif' if serif else 'Sans')+'.ttf',n*Z)
def txt(x,y,s,n,clr='#353028',serif=False,anchor=None):
 d.text((x*Z,y*Z),s,font=f(n,serif),fill=clr,anchor=anchor)
def rect(x,y,w,h,c):
 d.rectangle((x*Z,y*Z,(x+w)*Z,(y+h)*Z),fill=c)
txt(35,26,'H E X  O F  I R O N    /    H O O D  S T R I K E S  N O R T H',11,'#786248')
txt(35,57,'The line between brigades',42,serif=True)
txt(38,118,'SPRING HILL   /   BRADLEY & LANE   /   THE SAME JOIN, UNDER THREE LEVELS OF PRESSURE',11,'#786248')
keys=['lane','bradley']; units={u['key']:u for u in s['units']}
T=143;r=T*.491;h=r*math.sqrt(3);pitch=r*1.5
pw,ph=310,332
counter={}
for key in keys:
 fn=next((mod/'Graphics/Units/HSN Union').glob(f'* [{key.replace("[","[[]")}]*.png'),None)
 if fn is None:fn=next(p for p in (mod/'Graphics/Units/HSN Union').glob('*.png') if p.stem.endswith(' ['+key+']'))
 a=Image.open(fn).convert('RGBA');a=a.crop(a.getbbox());a.thumbnail((86*Z,94*Z),Image.Resampling.LANCZOS);counter[key]=a
def pt(x,y):return (pw/2+(x-22)*pitch,100+(y-19+.5*(1-x%2))*h)
bg=Image.new('RGBA',(pw*Z,ph*Z),'#CAB27D')
for k in s['cells']:
 a,b=pt(k['x'],k['y'])
 if not(-T<a<pw+T and -T<b<ph+T):continue
 pn=painted/(k['art']+'.png')
 p=pn if pn.is_file() else mod/'Graphics/Tiles/Summer'/f'{k["art"]}.png'
 img=Image.open(p).convert('RGBA').resize((T*Z,T*Z),Image.Resampling.LANCZOS)
 bg.alpha_composite(img,(round((a-T/2)*Z),round((b-T/2)*Z)))
for k,u in ((k,units[k]) for k in keys):
 x,y=pt(u['x'],u['y']);a=counter[k]
 bg.alpha_composite(a,(round(x*Z-a.width/2),round(y*Z-a.height/2)))
def stroke(x,y,w,h,ang,color):
 c,v=math.cos(ang),math.sin(ang)
 ps=[((x+i*c-j*v)*Z,(y+i*v+j*c)*Z) for i,j in [(-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2)]]
 d.polygon(ps,fill=color)
labels=[
 ('01   STEADY','Firm','SteelBlue','Continuous steel-blue rule','The same division is in line.'),
 ('02   STRAINED','Strained','Brass','Three brass stitches','One end of the seam is stressed.'),
 ('03   BUCKLED','Split','Rust','Two separated rust marks','Both ends are stressed.'),
]
for i,(title,key,ch,look,why) in enumerate(labels):
 x=36+i*338;y=158
 rect(x,y,pw,34,'#343E34');txt(x+13,y+9,title,14,'#F4E3BB',True)
 yy=y+34;im.paste(bg.convert('RGB'),(x*Z,yy*Z))
 c1=pt(units['lane']['x'],units['lane']['y']);c2=pt(units['bradley']['x'],units['bradley']['y'])
 mx,my=x+(c1[0]+c2[0])/2,yy+(c1[1]+c2[1])/2
 artPerWorld=h/5.1
 # Match screen-space y inversion of the World transform. The join is vertical here.
 for outer in (True,False):
  for row in shapes[key]:
   a,b,w,hh,*tilt=row
   theta=math.pi/2-math.radians(tilt[0] if tilt else 0)
   grow=outline if outer else 0
   stroke(mx-b*artPerWorld,my+a*artPerWorld,(w+grow)*artPerWorld,(hh+grow)*artPerWorld,theta,colors['Ink' if outer else ch])
 d.rectangle((x*Z,yy*Z,(x+pw)*Z,(yy+ph)*Z),outline='#93815D',width=Z)
 txt(x,535,look,17,'#36352A',True)
 txt(x,561,why,12,'#625746')
d.line((37*Z,600*Z,1022*Z,600*Z),width=Z,fill='#A69063')
txt(38,611,'OFFLINE PREVIEW   /   SHIPPED COUNTERS & TERRAIN',10,'#6B5C45')
txt(1023,611,'FIELD EDITION 0.7.6',10,'#6B5C45',anchor='rt')
im.resize((W,H),Image.Resampling.LANCZOS).save(P/'Hood-Strikes-North-Formation-Ink-Preview.jpg',quality=87,optimize=True)
im.thumbnail((850,510));im.save('/tmp/hsn-line-proof.jpg',quality=89)
