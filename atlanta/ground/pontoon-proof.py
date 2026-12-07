"""Compose an offline before/after proof using the exact atlas pixels and deck plate."""
import json
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

geo, atlas, sprite, output=map(Path,sys.argv[1:5])
s=json.loads((atlas/'settings.json').read_text())
p=json.loads((geo/'registered-theater.json').read_text())['cells_easting_northing_height_m']
M=s['metres_per_pixel'];o=s['origin']
x=(p[2770][0]-o[0])/M;y=(o[1]-p[2770][1])/M
w,h=560,460;u,v=round(x)-w//2,round(y)-h//2
ground=Image.new('RGBA',(w,h)); band=s['band']
for i in range(v//band,(v+h-1)//band+1):
    im=Image.open(atlas/f'ground-{i:02}.jpg')
    l=max(v,band*i);r=min(v+h,band*i+im.height)
    ground.paste(im.crop((u,l-i*band,u+w,r-i*band)),(0,l-v))
openview=ground.copy()
plate=Image.open(sprite).rotate(-90).resize((132,132),Image.Resampling.LANCZOS)
openview.alpha_composite(plate,(round(x)-u-66,round(y)-v-66))
panel=Image.new('RGB',(w*2+20,h+66),'#252922')
panel.paste(ground,(0,54));panel.paste(openview,(w+20,54))
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',18)
d=ImageDraw.Draw(panel)
d.text((18,18),'LAY’S FERRY  /  NO DECK',fill='#f2e0b9',font=font)
d.text((w+38,18),'LAY’S FERRY  /  ENGINEERED PONTOON',fill='#f2e0b9',font=font)
panel.save(output,quality=92)
