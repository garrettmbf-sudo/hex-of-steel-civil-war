from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,math
root=Path('Package/Hood-Strikes-North-Columbia/Graphics/Tiles/Summer')
fonts=Path('/usr/share/fonts/truetype/dejavu')
def font(n,serif=False):return ImageFont.truetype(str(fonts/('DejaVuSerif-Bold.ttf' if serif else 'DejaVuSans.ttf')),n)
out=Image.new('RGB',(1540,840),'#eaddbf');d=ImageDraw.Draw(out)
d.text((48,30),'HOOD STRIKES NORTH  /  THE FIELD EDITION',font=font(38,True),fill='#313629')
d.text((51,88),'COLUMBIA & SPRING HILL  ·  PLAYABLE TERRAIN ART  ·  NOVEMBER 1864',font=font(18),fill='#56503d')
def panel(title,subtitle,scenario,region,anchor,anchors):
 x0,y0,x1,y1=region; side=50; dx=side*.8660254
 W,H=708,561
 board=Image.new('RGBA',(W,H),'#d2bc8e')
 stage=json.loads((Path('Inputs')/(scenario+'.json')).read_text())[0]
 def pt(x,y):return (72+(x-x0)*dx,47+(y-y0+.5*(1-x%2))*side)
 for c in stage['cells']:
  x,y=c['x'],c['y']
  if not(x0-2<=x<=x1+2 and y0-2<=y<=y1+2):continue
  a,b=pt(x,y)
  if not(-30<=a<=W+30 and -30<=b<=H+30):continue
  im=Image.open(root/(c['art']+'.png')).convert('RGBA').resize((59,59),Image.Resampling.LANCZOS)
  board.alpha_composite(im,(round(a-29.5),round(b-29.5)))
 ox,oy=anchor
 out.paste(board.convert('RGB'),(ox,oy))
 d.rectangle((ox,oy,ox+W,oy+H),outline='#6e6245',width=2)
 d.rectangle((ox,oy,ox+W,oy+52),fill='#423e2e')
 d.text((ox+15,oy+12),title,font=font(23,True),fill='#f8e8bc')
 d.text((ox,oy+575),subtitle,font=font(15),fill='#4e4736')
 for x,y,label,sx,sy in anchors:
  a,b=pt(x,y);a+=ox;b+=oy;w=d.textlength(label,font=font(14))
  tx,ty=a+sx,b+sy
  d.line((a+8,b+10,tx+(w if sx<0 else 0),ty+12),fill='#584c36',width=2)
  d.rounded_rectangle((tx-5,ty-3,tx+w+5,ty+19),radius=3,fill='#f3e3bb',outline='#7c6a48')
  d.text((tx,ty),label,font=font(14),fill='#3f3829')
panel('Columbia  /  North Road','The pike objective and the Union wagon park have distinct marks.','columbia',(24,1,39,11),(47,144),[(38,3,'Franklin Pike objective',-176,40),(38,8,'Union wagon park',-176,32)])
panel('Spring Hill  /  South Approach','The junction decides the battle. The wagon handoff is farther north.','pilot',(13,14,28,24),(785,144),[(15,21,'South Approach objective',36,47),(16,15,'Union wagon park',32,45),(26,23,'Cheatham’s issue point',-183,-28)])
relay=Image.open(root/'HSN Spring 14-01.png').convert('RGBA')
relay.thumbnail((70,70),Image.Resampling.LANCZOS)
d.rounded_rectangle((1268,205,1472,288),radius=4,fill='#edddb8',outline='#857451',width=2)
out.paste(relay,(1274,211),relay)
d.text((1348,226),'Toward Franklin',font=font(14,True),fill='#433a2c')
d.text((1348,249),'North relay',font=font(14),fill='#514533')
d.line((48,766,1492,766),fill='#8f7d56',width=1)
d.text((48,787),'Offline crops of the shipped 144 px tiles. The small symbols are on the game tiles; callout labels here are annotations.',font=font(17),fill='#574d36')
out.save('Hood-Strikes-North-0.7.1-Marked-Maps.jpg',quality=92,optimize=True)
