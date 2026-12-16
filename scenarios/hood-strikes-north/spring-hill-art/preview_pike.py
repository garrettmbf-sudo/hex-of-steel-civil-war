"""Compare the same registered play-map sections, with no game/UI simulation."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,os,math
P=Path(__file__).parent
base=Path(os.environ.get('HSN_073_BASE',P/'../staff-polish/Package/Hood-Strikes-North-Columbia'))/'Graphics/Tiles/Summer'
s=json.loads(Path(os.environ.get('HSN_SPRING_INPUT',P/'../manpower/Inputs/pilot.json')).read_text())[0]
w,h=1160,655
im=Image.new('RGB',(w,h),'#F0E5CD'); d=ImageDraw.Draw(im)
def f(n,serif=False):
 return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVu'+('Serif' if serif else 'Sans')+'.ttf',n)
def text(x,y,s,n,clr='#302C25',serif=False,anchor=None):
 d.text((x,y),s,font=f(n,serif),fill=clr,anchor=anchor)
text(37,21,'H E X  O F  I R O N    /    H O O D  S T R I K E S  N O R T H',12)
text(36,47,'South Approach, Spring Hill',45,serif=True)
text(39,111,'NOVEMBER 1864   /   THE PIKE, LOW FIELDS AND BRADLEY’S HIGH GROUND',13,'#69573D')
Y=160
pw,ph=529,424
def panel(x,paint,title,sub):
 d.rectangle((x,Y,x+pw,Y+32),fill='#343C30')
 text(x+13,Y+7,title,15,'#F1DFB9',True)
 arr=Image.new('RGBA',(pw,ph),'#CFB68B')
 # Crop first, not scaled differently between left and right.
 T=64;r=T*.491;dy=r*math.sqrt(3)
 def pt(c):
  X=(c['x']-13.3)*r*1.5+22
  Y=(c['y']-16.4+.5*(1-c['x']%2))*dy+16
  return X,Y
 for c in s['cells']:
  X,V=pt(c)
  if not (-T<X<pw+T and -T<V<ph+T):continue
  new=P/'painted'/(c['art']+'.png')
  p=new if paint and new.is_file() else base/f'{c["art"]}.png'
  art=Image.open(p).convert('RGBA').resize((T,T),Image.Resampling.LANCZOS)
  arr.alpha_composite(art,(round(X-T/2),round(V-T/2)))
 im.paste(arr.convert('RGB'),(x,Y+33))
 d.rectangle((x,Y+32,x+pw,Y+ph+33),outline='#9B8B63')
 text(x+2,Y+ph+41,sub,12,'#60543C')
panel(37,False,'01  /  BEFORE','The ground was fairly flat in tone; the ridge and fields read softly.')
panel(595,True,'02  /  0.7.5','Etched ridge shoulders, winter woodland, and subtle field rows.')
d.line((38,642,1123,642),fill='#9B8B63')
im.save(P/'Spring-Hill-South-Approach-Before-and-After.jpg',quality=87,optimize=True)
im.thumbnail((910,520));im.save('/tmp/hsn-pike-proof.jpg',quality=90)
