"""Compose a north-up atlas proof, not an in-game capture."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import sys,math
atlas,out=map(Path,sys.argv[1:])
x0,y0,x1,y1=530,290,3470,4215
ground=Image.new('RGB',(x1-x0,y1-y0))
for i in range(y0//512,(y1-1)//512+1):
    a,b=max(y0,i*512),min(y1,(i+1)*512)
    with Image.open(atlas/f'ground-{i:02d}.jpg') as im:
        ground.paste(im.crop((x0,a-i*512,x1,b-i*512)),(0,a-y0))
ground.thumbnail((1060,1320),Image.Resampling.LANCZOS)
w,h=ground.size
page=Image.new('RGB',(w+42,h+107),'#232720');d=ImageDraw.Draw(page)
page.paste(ground,(21,70))
serif='/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf'
font=lambda s:ImageFont.truetype(serif,s)
d.text((21,12),'Gates of Georgia  ·  North-up view proof',font=font(26),fill='#f4e3bd')
d.text((22,45),'CHATTANOOGA TO RESACA  /  PACKAGED TERRAIN, NOT A STEAM CAPTURE',font=font(12),fill='#cbbd9e')
marks=[('Chattanooga',275),('Ringgold',955),('Dalton',1566),('Resaca',2505)]
for name,i in marks:
    x,y=divmod(i,67); px=21+(224+110*(y+(.5 if x%2==0 else 0))-x0)*w/(x1-x0)
    py=70+(224+110*math.sqrt(.75)*x-y0)*h/(y1-y0)
    d.ellipse((px-3,py-3,px+3,py+3),outline='#fff2ce',width=2)
    d.text((px+9,py-10),name,font=font(18),fill='#fff3cf',stroke_width=1,stroke_fill='#302c20')
px=w-11
d.rounded_rectangle((px-21,88,px+20,155),radius=8,fill='#272b22',outline='#cbbd9e')
d.text((px,98),'N',font=font(19),fill='#f1dfbe',anchor='mt')
d.line((px,121,px,144),fill='#f1dfbe',width=2)
d.polygon(((px,117),(px-5,127),(px+5,127)),fill='#f1dfbe')
d.text((21,h+80),'Terrain reference only. Labels are shown at the registered native hex centers.',font=font(14),fill='#cbbd9e')
page.save(out,quality=86,optimize=True)
