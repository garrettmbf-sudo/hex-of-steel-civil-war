"""Original Atlanta faction artwork. Requires Pillow; produces the native 200x100 flags."""
from pathlib import Path
import math
import sys
from PIL import Image, ImageDraw, ImageFont

S=4
W,H=200*S,100*S
def star(draw,x,y,r,color):
    pts=[(S*(x+r*(1 if i%2==0 else .43)*math.sin(i*math.pi/5)),
          S*(y-r*(1 if i%2==0 else .43)*math.cos(i*math.pi/5))) for i in range(10)]
    draw.polygon(pts,fill=color)

def sew_honor(draw):
    # Hand-plotted letter strokes in a six-unit em. Short pass lengths and
    # irregular joins suggest thread rather than a stamped typeset face.
    paths={
        'C':[[(4,.5),(2.5,0),(.55,1.35),(.1,3.35),(.8,5.3),(2.5,6),(4,5.35)]],
        'H':[[(.25,0),(0,6)],[(4,0),(3.85,6)],[(.15,2.85),(3.95,2.7)]],
        'I':[[(.15,0),(2.6,0)],[(1.4,.05),(1.25,6)],[(0,6),(2.6,5.9)]],
        'K':[[(.2,0),(0,6)],[(4,.1),(.3,3.2),(1.5,2.15),(4.05,5.9)]],
        'A':[[(.2,6),(2.13,.05),(4.3,6)],[(.9,3.8),(3.46,3.55)]],
        'M':[[(0,6),(.3,0),(2.3,3.8),(4.85,0),(5,6)]],
        'U':[[(.1,0),(.02,3.9),(.78,5.5),(2.03,6),(3.5,5.3),(4.08,3.75),(4.13,0)]],
        'G':[[(4.35,.55),(2.55,.06),(.7,1.45),(.1,3.2),(.75,5.1),(2.3,5.92),(4.26,5.36),(4.3,3.4),(2.75,3.47)]]
    }
    widths={'I':2.75,'M':5.1,'A':4.35,'G':4.4}
    word='CHICKAMAUGA'; spacing=1.30
    x=100-(sum(widths.get(c,4.2) for c in word)+(len(word)-1)*spacing)/2
    drift=[.1,-.2,.15,.1,-.1,.36,.25,-.04,-.22,.14,.06]
    for k,c in enumerate(word):
        y=15.05+drift[k]
        for j,stroke in enumerate(paths[c]):
            pts=[((x+u+v*((k%3)-1)*.022)*S,(y+v+u*(((k+1)%3)-1)*.031)*S) for u,v in stroke]
            draw.line([(u+.08*S,v+.39*S) for u,v in pts],fill='#71392a',width=round(1.38*S),joint='curve')
            draw.line(pts,fill='#e4caa1',width=round(.91*S),joint='curve')
            for step,((u,v),(w,z)) in enumerate(zip(pts,pts[1:])):
                length=math.hypot(w-u,z-v)/S
                count=max(1,round(length/1.45))
                for m in range(count):
                    before=(m+.05)/count; after=(m+(.76 if (k+j+step+m)%3 else .63))/count
                    draw.line([(u+(w-u)*t-.10*S,v+(z-v)*t-.13*S) for t in (before,after)],
                              fill=('#f4e1b7' if (k+m+step)%4 else '#fbeaca'),width=max(1,round(.41*S)))
        x+=widths.get(c,4.2)+spacing

def make(side):
    im=Image.new('RGBA',(W,H))
    d=ImageDraw.Draw(im)
    def rect(x0,y0,x1,y1,rad,f):
        d.rounded_rectangle([int(v*S) for v in (x0,y0,x1,y1)],int(rad*S),fill=f)
    rect(3,5,197,97,11,'#171819')
    rect(4,3,196,94,10,'#2b2522')
    rect(5,4,195,92,9,'#806a4a')
    rect(7,6,193,90,8,'#ba9e70')
    rect(8,8,192,88,6,'#221f20')
    x0,y0,x1,y1=11,10,189,86
    fabric=Image.new('RGB',(W,H),'#963a3c')
    f=ImageDraw.Draw(fabric)
    if side=='Confederacy':
        for x,y in ((x0,y0),(x0,y1)):
            p=[(x*S,y*S),(x1*S,(y1 if y==y0 else y0)*S)]
            f.line(p,fill='#e7d7b3',width=20*S)
            f.line(p,fill='#2a4160',width=15*S)
        for i in [-3,-2,-1,0,1,2,3]:
            star(f,100+23*i,48+9.82*i,3.8 if i else 4.5,'#f4ebd2')
            if i: star(f,100+23*i,48-9.82*i,3.8,'#f4ebd2')
        sew_honor(f)
    else:
        for i in range(13):
            lo=round((y0+(y1-y0)*i/13)*S)
            hi=round((y0+(y1-y0)*(i+1)/13)*S)
            f.rectangle((x0*S,lo,x1*S,hi-1),fill='#93363c' if i%2==0 else '#eee3c6')
        f.rectangle((x0*S,y0*S,83*S,round((y0+76*7/13)*S)-1),fill='#243d59')
        for row in range(5):
            for col in range(7):
                star(f,18+9.8*col,15.2+7.6*row,2.25,'#f7edd1')
    mask=Image.new('L',(W,H))
    ImageDraw.Draw(mask).rounded_rectangle((x0*S,y0*S,x1*S,y1*S),4*S,fill=255)
    im.paste(fabric,(0,0),mask)
    detail=Image.new('RGBA',(W,H))
    dd=ImageDraw.Draw(detail)
    for y in range(y0*S,y1*S+1):
        a=round(5+5*math.sin(y*.039)**2)
        dd.line((x0*S,y,x1*S,y),fill=(35,22,15,a))
    dd.rounded_rectangle((x0*S,y0*S,x1*S,y1*S),4*S,outline=(22,19,16,105),width=S)
    im=Image.alpha_composite(im,detail)
    return im.resize((200,100),Image.Resampling.LANCZOS)

root=Path(sys.argv[1]); canvas=Image.new('RGB',(832,355),'#282820')
d=ImageDraw.Draw(canvas)
font='/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf'
big=ImageFont.truetype(font,24);small=ImageFont.truetype(font,16)
d.text((34,20),'Atlanta 1864  ·  Faction colors',font=big,fill='#eee1c1')
for x,side,label,sub in [(34,'Confederacy','Army of Tennessee','Atlanta Depot–inspired battle colors'),
                         (432,'Union','Sherman’s command','Military Division of the Mississippi')]:
    art=make(side)
    p=root/'The-Gates-of-Georgia'/'Graphics'/'Flags'/f'GOG {side}'/'Flag.png'
    p.parent.mkdir(parents=True,exist_ok=True)
    art.save(p,optimize=True)
    plate=art.resize((358,179),Image.Resampling.LANCZOS)
    canvas.paste(plate,(x,61),plate)
    d.text((x,245),label,font=big,fill='#eee1c1')
    d.text((x,275),sub,font=small,fill='#c7b997')
    for i,size in enumerate([(64,32),(40,20),(24,12)]):
        thumb=art.resize(size,Image.Resampling.LANCZOS)
        canvas.paste(thumb,(x+i*82,306),thumb)
canvas.save(root/'faction-colors-preview.png',optimize=True)
