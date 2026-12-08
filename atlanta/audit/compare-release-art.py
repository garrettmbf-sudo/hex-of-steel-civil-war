"""Export before/after crops from the exact packed atlas and overlay."""
import io
import math
from pathlib import Path
import sys
from zipfile import ZipFile

from PIL import Image, ImageDraw, ImageFont

installed, archive, output = map(Path, sys.argv[1:])
prefix='The-Gates-of-Georgia-Ground/Landscape/'
with ZipFile(archive) as z:
    new={k.removeprefix(prefix):z.read(k) for k in z.namelist()}

def image(name,after):
    source=io.BytesIO(new[name]) if after and name in new else installed/name
    with Image.open(source) as im:
        return im.convert('RGB')

def center(i):
    a,b=divmod(i,67)
    return 224+110*(b+.5*(a%2==0)),224+110*math.sqrt(.75)*a

def crop(at,after):
    x,y=map(round,at)
    l,t,r,b=x-185,y-127,x+185,y+127
    im=Image.new('RGB',(r-l,b-t))
    for k in range(t//512,(b-1)//512+1):
        u,v=max(t,512*k),min(b,512*(k+1))
        im.paste(image(f'ground-{k:02d}.jpg',after).crop((l,u-512*k,r,v-512*k)),(0,u-t))
    # The crossing layer takes precedence over the base terrain.
    for i,mode in [(4315,'open'),(4457,'open'),(4524,'detail'),(6286,'road'),(6353,'town')]:
        a,c=center(i)
        if a+66<l or a-66>r or c+66<t or c-66>b:
            continue
        layer=image(f'Crossings/{i}-{mode}.png',after).transpose(Image.Transpose.ROTATE_270)
        mask=Image.new('L',(132,132))
        ImageDraw.Draw(mask).polygon([(66,0),(123,33),(123,99),(66,132),(9,99),(9,33)],fill=255)
        im.paste(layer.resize((132,132),Image.Resampling.LANCZOS),
                 (round(a-l-66),round(c-t-66)),mask)
    return im

font=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',n)
cases=[
    ('Road joins on both banks at Gillem’s Bridge',center(4315)),
    ('Etowah rail deck crosses between separate banks',center(4457)),
    ('Road into Atlanta from the northwest',center(6286)),
    ('Dug Gap and Dalton roads meet once',center(1632)),
    ('South of Milam’s Bridge: duplicate road links removed',center(4651)),
    ('River movement shown where the channel misses the hex center',center(1970)),
]
sheet=Image.new('RGB',(780,50+len(cases)*291),'#272822')
draw=ImageDraw.Draw(sheet)
for x,name in [(14,'Published stack'),(395,'Gate test build')]:
    draw.text((x,10),name,font=font(22),fill='#fbf3dd')
for j,(label,at) in enumerate(cases):
    y=49+j*291
    draw.text((14,y),label,font=font(16),fill='#fbf3dd')
    for x,after in [(14,False),(395,True)]:
        sheet.paste(crop(at,after),(x,y+25))
sheet.save(output,quality=92,subsampling=0)
