from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import math,json,sys
prior,delta,board,out=map(Path,sys.argv[1:5])
tiles=json.loads(board.read_text())[0]['rows']; W,H=7763,11785
w,h=766,1163
map=Image.new('RGB',(w,h))
for k in range(24):
 name=f'ground-{k:02}.jpg';p=delta/name
 with Image.open(p if p.exists() else prior/name) as img:
  top=round(k*512*h/H);bottom=round(min(H,(k+1)*512)*h/H);map.paste(img.resize((w,bottom-top),Image.Resampling.LANCZOS),(0,top))
d=ImageDraw.Draw(map)
def ctr(i):
 x,y=divmod(i,67);return (224+110*(y+(.5 if x%2==0 else 0)))*w/W,(224+110*math.sqrt(.75)*x)*h/H
for i in range(8040):
 x,y=divmod(i,67)
 if not (x>=90 and y<min(27,5+2*(x-90))):continue
 e,s=ctr(i)
 hx=55*w/W;hy=110/math.sqrt(3)*h/H
 d.polygon([(e,s-hy),(e+hx,s-hy/2),(e+hx,s+hy/2),(e,s+hy),(e-hx,s+hy/2),(e-hx,s-hy/2)],fill='#38352f')
fonts='/usr/share/fonts/truetype/dejavu/'
def font(s):return ImageFont.truetype(fonts+'DejaVuSans.ttf',s)
for t in tiles:
 if t['town'] not in ('Chattanooga','Dalton','Resaca','Rome','Marietta','Atlanta','Decatur','Stone Mountain Station','East Point','Jonesborough','Lovejoy’s Station'):continue
 x,y=ctr(t['id']);d.ellipse((x-3,y-3,x+3,y+3),fill='#ffd897',outline='#39261b')
 left=t['town'] in ('Stone Mountain Station','Decatur','East Point','Lovejoy’s Station')
 dy=-16 if t['town'] in ('Decatur','Stone Mountain Station') else 1
 d.text((x+(-7 if left else 7),y+dy),t['town'],font=font(12),fill='#f8e7bf',stroke_fill='#27251d',stroke_width=2,anchor='rt' if left else 'lt')
d.text((35,h-132),'OUTSIDE CAMPAIGN AREA',font=font(13),fill='#d0be9c')
d.text((35,h-110),'678 southwest hexes trimmed',font=font(12),fill='#d0be9c')
sheet=Image.new('RGB',(w+36,h+110),'#251f18');sd=ImageDraw.Draw(sheet)
sd.text((18,14),'ATLANTA 1864  /  SOUTHWEST BOUNDARY',font=font(21),fill='#f7e8ca')
sd.text((18,45),'North up · 2,000 yards per hex · 7,362 playable hexes',font=font(14),fill='#cfb991')
sheet.paste(map,(18,70))
sd.text((18,h+82),'Registered atlas and packaged mask. Offline preview, not a Steam screenshot.',font=font(13),fill='#cfb991')
sheet.save(out,quality=92,optimize=True)
