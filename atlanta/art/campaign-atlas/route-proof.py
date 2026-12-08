"""Render the same registered terrain slots twice, with selectable bridge states."""
from pathlib import Path
import math,sys
from PIL import Image,ImageDraw,ImageFont
old,new,target=map(Path,sys.argv[1:])
def center(i):return 224+110*(i%67+.5*((i//67)%2==0)),224+110*math.sqrt(.75)*(i//67)
def scene(root,i,span,state):
 w,h=span;k=2
 x,y=map(round,center(i));l,t,r,b=x-w//2,y-h//2,x+w//2,y+h//2
 a=Image.new('RGB',(r-l,b-t))
 for p in range(t//512,(b-1)//512+1):
  u,v=max(t,p*512),min(b,(p+1)*512)
  with Image.open(root/f'ground-{p:02d}.jpg') as tile:a.paste(tile.crop((l,u-p*512,r,v-p*512)),(0,u-t))
 a=a.resize(((r-l)*k,(b-t)*k),Image.Resampling.BICUBIC)
 mask=Image.new('L',(264,264))
 ImageDraw.Draw(mask).polygon([(132,20),(246,75),(246,189),(132,244),(18,189),(18,75)],fill=255)
 for j in range(8040):
  xx,yy=center(j)
  if xx+66<l or xx-66>r or yy+66<t or yy-66>b:continue
  modes=['road','town','detail']
  if j in (5546,5613,5747):
   modes=[('open' if j==i and state=='open' else 'closed')]
  for n in modes:
   p=root/'Crossings'/f'{j}-{n}.png'
   if p.exists():
    with Image.open(p) as im:a.paste(im.transpose(Image.Transpose.ROTATE_270),(round((xx-l-66)*k),round((yy-t-66)*k)),mask)
    break
 return a
font=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',n)
im=Image.new('RGB',(1414,1524),'#28241c');d=ImageDraw.Draw(im)
d.text((22,12),'ATLANTA 1864 / REGISTERED ROAD APPROACHES',font=font(25),fill='#f0e2be')
for k,(i,title,state) in enumerate([(1697,'Dug Gap · defended ridge road','closed'),(5613,'Power’s Ferry · closed, separate road ends','closed'),(5747,'Pace’s Ferry · open, approach to deck','open')]):
 y=56+486*k
 d.text((22,y),title+'  |  0.6.25 left  •  correction right',font=font(17),fill='#f0e2be')
 for j,p in enumerate((old,new)):im.paste(scene(p,i,(340,215),state),(17+j*695,y+25))
d.text((22,1501),'Registered texture export. No Steam UI or gameplay shown.',font=font(13),fill='#d3c1a2')
im.save(target,quality=91,optimize=True)
