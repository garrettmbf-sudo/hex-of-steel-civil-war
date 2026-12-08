"""Original bridge state artwork, sampled against the pinned 0.6.7 atlas.

Usage: python paint-crossings.py LANDSCAPE RESACA_LAYOUT GEOGRAPHY OUT PROOF
LANDSCAPE contains the 0.6.7 JPEG strips. GEOGRAPHY is registered-theater.json.
The centre and axes below are paint registrations, not surveyed bridge dimensions.
"""
import hashlib
import json
import math
import random
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

base, layout, geo, out, proof = map(Path, sys.argv[1:])
s=json.loads(layout.read_text())
cells=json.loads(geo.read_text())['cells_easting_northing_height_m']
N=264
half=N/2
size=132
pitch=5.1*size/6.12*math.sqrt(.75)
yscale=pitch/(4.42*size/6.12)
metres=s['metres_per_pixel']
out.mkdir(parents=True,exist_ok=True)
proof.parent.mkdir(parents=True,exist_ok=True)
verified={}
def band(y):
    i=y//s['band']
    if i not in verified:
        name, height, sha=s['source_files'][i]
        f=base/name
        assert hashlib.sha256(f.read_bytes()).hexdigest()==sha, 'Use the registered 0.6.7 atlas strips'
        im=Image.open(f)
        assert im.size==(s['width'],height)
        verified[i]=im
    return verified[i]

def read(x,y,w,h):
    im=Image.new('RGB',(w,h))
    for band_i in range(y//s['band'],(y+h-1)//s['band']+1):
        a=band_i*s['band']; source=band(a)
        t=max(y,a); b=min(y+h,a+source.height)
        im.paste(source.crop((x,t-a,x+w,b-a)),(0,t-y))
    return im

# Coordinates are offsets within the native crossing hex on the north-up raster.
# At Lay's the decorated deck is moved along the drawn channel into its own hex.
spec={2505:((15,-16),(.42,.907),'rail'),2571:((-17,-32),(.68,.733),'wagon'),
      2770:((0,-26),(.60,.80),'pontoon')}
def centre(i):
    e,n,*_=cells[i];ox,oy=s['origin']
    return (e-ox)/metres,(oy-n)/metres

def render(i,state):
    (rx,ry),(vx,vy),kind=spec[i]
    vx,vy=(k/math.hypot(vx,vy) for k in (vx,vy))
    x,y=centre(i)
    # World coordinates north-up. Final rotation follows native texture axes.
    v0=int(y-80);u0=int(x-80)
    raw=read(u0,v0,160,160)
    l,r=x-u0-66,x-u0+66
    t,b=y-v0-66*yscale,y-v0+66*yscale
    art=raw.transform((N,N),Image.Transform.EXTENT,(l,t,r,b),Image.Resampling.BICUBIC).convert('RGBA')
    def point(a,b):
        return (half+2*(rx+vx*a-vy*b),half+2*(ry+vy*a+vx*b)/yscale)
    def draw_poly(points,c):d.polygon([point(a,b) for a,b in points],fill=c)
    def line(points,c,n=1):d.line([point(a,b) for a,b in points],fill=c,width=int(n*2),joint='curve')
    def rectangle(a,b,c,e,col):draw_poly([(a,b),(c,b),(c,e),(a,e)],col)
    d=ImageDraw.Draw(art,'RGBA')
    if state=='baseline':return art
    if kind=='pontoon' and state=='closed':
        # Only short, separate landing cuts when no deck exists.
        for sign in (-1,1):
            draw_poly([(sign*13,-1.7),(sign*9,-2.4),(sign*6,-2.1),(sign*6,2.2),(sign*9,2.4),(sign*13,1.5)],'#978564')
            line([(sign*13,.3),(sign*9,.1),(sign*7,.1)],'#b4a181',2)
    elif state=='closed':
        # Borrow water and bank colours from both sides of the original
        # span, warp the two cross-sections and feather the joins. This
        # keeps the river's brushwork instead of painting a blue rectangle.
        src=art.copy()
        pix=art.load()
        def take(a,b):
            x,y=point(a,b)
            return src.getpixel((round(x),round(y)))
        def wet(bank):
            return max(range(-8,9),key=lambda a:sum(take(a+k,bank)[2]-take(a+k,bank)[0] for k in (-1,0,1)))
        edge=12
        ca,cb=wet(-edge),wet(edge)
        for sy in range(N):
            dy=(sy+.5-half)*yscale/2-ry
            if abs(dy)>30:continue
            for sx in range(N):
                dx=(sx+.5-half)/2-rx
                if abs(dx)>30:continue
                a,b=vx*dx+vy*dy,-vy*dx+vx*dy
                if abs(a)>11 or abs(b)>edge:continue
                t=(b+edge)/(2*edge)
                c=ca+(cb-ca)*t
                u,v=take(a-c+ca,-edge),take(a-c+cb,edge)
                mix=min(1,(edge-abs(b))/3,(11-abs(a))/2)
                old=pix[sx,sy]
                pix[sx,sy]=tuple(round(o+mix*((1-t)*m+t*n-o)) for o,m,n in zip(old,u,v))
        d=ImageDraw.Draw(art,'RGBA')
        for sig in (-1,1):
            draw_poly([(sig*14,-5.2),(sig*8,-5.4),(sig*7.8,5.1),(sig*14,5.4)],'#403e33')
            draw_poly([(sig*14,-4.3),(sig*9,-4.5),(sig*8.5,3.7),(sig*14,4.5)],'#9b9178')
            for k in (-3.1,-.8,1.9,3.8):
                line([(sig*13,k),(sig*(7+.4*abs(k)),k+.5)],'#665342',1)
                line([(sig*9,k),(sig*(7+.4*abs(k)),k+.5)],'#e0b383',.5)
    else:
        if kind=='pontoon':
            for a in (-8,-2.8,2.5,8):
                draw_poly([(a-2.2,-6.6),(a,-8),(a+2.3,-5),(a+2.3,6),(a,8),(a-2.1,6)],'#373c33')
                draw_poly([(a-1.6,-5.9),(a,-6.7),(a+1.5,-4),(a+1.5,5.4),(a,6.4),(a-1.5,5)],'#a59270')
        else:
            for a in (-7,7):
                draw_poly([(a-3,-5.8),(a+3,-5.5),(a+4,6.4),(a-3,6.8)],'#534e40')
                draw_poly([(a-2,-5.5),(a+2.5,-5.2),(a+2.5,5.3),(a-2,5.5)],'#9c9176')
        L=13 if kind=='pontoon' else 15
        width=4 if kind=='rail' else 4.8
        draw_poly([(-L,-width),(L,-width),(L+1,width+1.7),(-L,width+1.7)],'#413d32')
        rectangle(-L,-width+.4,L,width,'#af8f60')
        rng=random.Random(i)
        for k in range(-L+1,L,2):
            col=rng.choice(('#785a3d','#8a6b4b','#c6a578','#9a7954'))
            line([(k,-width+.5),(k,width-.3)],col,1)
        for o in (-width+.35,width-.35):
            line([(-L,o),(L,o)],'#523d2c',1.5)
            line([(-L,o-.4),(L,o-.4)],'#dfbd88',.5)
        if kind=='rail' and state=='open':
            for o in (-1.45,1.45):
                line([(-L,o),(L,o)],'#322c2a',1.5)
                line([(-L,o-.38),(L,o-.38)],'#ded0a6',.5)
    return art

def rotate_native(im):
    # A geography-east sample is up in Unity. The ground loader maps
    # geography-south to positive native X, so rotate the north-up proof CCW.
    return im.transpose(Image.Transpose.ROTATE_90)

def checked_mask(im):
    # Apply the stock sprite polygon exactly in texture coordinates.
    ppu=N/6.12
    alpha=Image.new('L',im.size)
    a=alpha.load()
    for y in range(N):
        dy=abs((y+.5-half)/ppu)
        if dy>2.65:continue
        for x in range(N):
            dx=abs((x+.5-half)/ppu)
            if dx<=3.06*(1-.5*dy/2.65):a[x,y]=255
    return alpha

def check_registration(new,original):
    a=checked_mask(new)
    # No repainted feature may leave the selected native hex.
    changed=0
    for (x,y),(v,w) in zip(((x,y) for y in range(N) for x in range(N)),zip(new.getdata(),original.getdata())):
        if v==w:continue
        changed+=1
        if a.getpixel((x,y))!=255:
            raise ValueError(f'Feature outside its hex: {(x,y)}')
    if not changed:raise ValueError('Blank crossing variant')
    return changed

cards=[]
for i,(_,_,kind) in spec.items():
    for state in ['open','closed']+(['untracked'] if kind=='rail' else []):
        art=render(i,state)
        rotated=rotate_native(art)
        assert rotated.size==(N,N)
        n=check_registration(rotated,rotate_native(render(i,'baseline')))
        print(f'{i} {state}: {n} changed pixels inside native hex')
        rotated.convert('RGB').save(out/f'{i}-{state}.png',optimize=True)
        if state!='untracked':cards.append((kind,state,art))
poster=Image.new('RGB',(1112,762),'#25281f')
d=ImageDraw.Draw(poster)
font='/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf'
small=ImageFont.truetype(font,13)
label=ImageFont.truetype(font,17)
big=ImageFont.truetype(font,36)
d.text((34,24),'THE OOSTANAULA CROSSINGS',font=big,fill='#f4dfb7')
d.text((36,73),'ATLANTA 1864   /   REGISTERED ART PROOF   /   HEX OF STEEL',font=small,fill='#b7ab8e')
for j,(kind,state,art) in enumerate(cards):
    x=34+j//2*362;y=120+j%2*304
    d.text((x,y),({'rail':'W&A Railroad','wagon':'Resaca Wagon Road','pontoon':'Lay’s Ferry'}[kind])+'  /  '+('OPEN' if state=='open' else ('NO DECK' if kind=='pontoon' else 'CUT')),font=label,fill='#f9e9c8')
    poster.paste(art.crop((40,30,224,214)).resize((240,240),Image.Resampling.LANCZOS),(x,y+31))
    poster.paste(art.resize((84,84),Image.Resampling.LANCZOS),(x+254,y+31))
    d.text((x+254,y+125),'PLAY SIZE',font=small,fill='#b7ab8e')
poster.save(proof,quality=91,subsampling=0)
# Wide proof at native-atlas scale. Composite only changed pixels so the
# surrounding registered art is exactly the shipped raster.
from PIL import ImageChops
left,top,w,h=2630,3596,625,625
land=read(left,top,w,h)
def scene(states):
    im=land.copy()
    for i,state in states.items():
        x,y=centre(i)
        patch=render(i,state).convert('RGB')
        original=render(i,'baseline').convert('RGB')
        dlt=ImageChops.difference(patch,original)
        a,b,c=dlt.split()
        alpha=ImageChops.lighter(a,ImageChops.lighter(b,c)).point(lambda x:255 if x else 0)
        patch=patch.resize((132,round(132*yscale)),Image.Resampling.LANCZOS)
        alpha=alpha.resize(patch.size,Image.Resampling.LANCZOS)
        im.paste(patch,(round(x-left-66),round(y-top-66*yscale)),alpha)
    return im
board=Image.new('RGB',(w*2+60,h+106),'#25281f')
txt=ImageDraw.Draw(board)
txt.text((20,18),'RESACA & LAY’S FERRY',font=big,fill='#f4dfb7')
txt.text((20,67),'TWO PERMANENT SPANS OPEN  /  NO FERRY DECK',font=small,fill='#e8d6b0')
txt.text((w+40,67),'RAIL BRIDGE CUT  /  PONTOON OPEN',font=small,fill='#e8d6b0')
board.paste(scene({2505:'open',2571:'open',2770:'closed'}),(20,88))
board.paste(scene({2505:'closed',2571:'open',2770:'open'}),(w+40,88))
board.save(proof.with_name('Oostanaula-in-context.jpg'),quality=90,subsampling=0)
