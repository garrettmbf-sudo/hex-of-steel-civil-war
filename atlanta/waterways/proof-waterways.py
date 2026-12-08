from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import math,sys
old,new,target=map(Path,sys.argv[1:])
def center(i):
    x,y=divmod(i,67);return round(224+110*(y+(.5 if x%2==0 else 0))),round(224+110*math.sqrt(.75)*x)
def draw(p,i):
    x,y=center(i);l,t,r,b=(x-225,y-170,x+225,y+170)
    out=Image.new('RGB',(450,340))
    for k in range(t//512,(b-1)//512+1):
        f=p/f'ground-{k:02}.jpg'; a,z=max(t,k*512),min(b,k*512+512)
        if not f.exists():f=old/f.name
        out.paste(Image.open(f).crop((l,a-k*512,r,z-k*512)),(0,a-t))
    for j,st in [(2505,'open'),(2571,'open'),(2770,'closed'),(4457,'open'),(5546,'closed'),(5613,'closed'),(5747,'closed')]:
        cx,cy=center(j);f=p/'Crossings'/f'{j}-{st}.png'
        if not f.exists() or abs(cx-x)>325 or abs(cy-y)>270: continue
        im=Image.open(f).convert('RGB').transpose(Image.Transpose.ROTATE_270).resize((132,132),Image.Resampling.LANCZOS)
        mask=Image.new('L',(132,132));ImageDraw.Draw(mask).polygon([(66,9),(123,37),(123,95),(66,123),(9,95),(9,37)],fill=255)
        out.paste(im,(cx-l-66,cy-t-66),mask)
    return out
sheet=Image.new('RGB',(928,1144),'#2b2922');d=ImageDraw.Draw(sheet)
for i,(cell,s) in enumerate([(2505,'Oostanaula at Resaca: rail and wagon crossings'),(4457,'Etowah railway crossing'),(5613,'Chattahoochee east of Marietta: ferries closed')]):
    top=i*372;d.text((12,top+9),s+'  |  0.6.17 left, Waterways right',fill='#f4e3bd')
    for j,p in enumerate((old,new)):sheet.paste(draw(p,cell),(12+j*455,top+28))
d.text((12,1126),'Registered game textures shown north-up. Offline render, not a Steam screenshot.',fill='#e7d0a9')
sheet.save(target,quality=89,optimize=True)
