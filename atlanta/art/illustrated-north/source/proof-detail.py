"""Render 264px sprites from the exact overlay assembled over 0.6.16."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import sys
base,new,out=map(Path,sys.argv[1:])
a=Image.new('RGB',(1120,656),'#292923')
d=ImageDraw.Draw(a)
f='/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf'
d.text((16,12),'Dalton depot and the Resaca wagon bridge',font=ImageFont.truetype(f,23),fill='#efdfbd')
for j,p in enumerate((base,new)):
 for k,(i,s,desc) in enumerate(((1566,'town','Dalton depot'),(2571,'open','Wagon bridge, intact'),(2571,'closed','Wagon bridge, destroyed'))):
  im=Image.open(p/'Crossings'/f'{i}-{s}.png').transpose(Image.Transpose.ROTATE_270)
  x=16+k*365;y=54+j*297
  d.text((x,y),['0.6.16','0.6.17'][j]+'  |  '+desc,font=ImageFont.truetype(f,14),fill='#efdfbd')
  a.paste(im,(x,y+21))
d.text((16,642),'Exact installed art plates at 264 pixels per sprite. North-up for comparison; not a Steam screenshot.',fill='#c3af8d')
a.save(out,quality=90,optimize=True)
