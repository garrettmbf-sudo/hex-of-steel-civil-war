"""Original small-scale scenery for the Atlanta campaign atlas."""
import math
import random

def linear_samples(points, step=7):
    carry=step/2
    for a,b in zip(points,points[1:]):
        dx,dy=b[0]-a[0],b[1]-a[1]; length=math.hypot(dx,dy)
        if not length: continue
        while carry<=length:
            t=carry/length
            yield (a[0]+t*dx,a[1]+t*dy,dx/length,dy/length)
            carry+=step
        carry-=length

def sleeper(draw,x,y,dx,dy,length,color,width=2):
    draw.line((x+dy*length,y-dx*length,x-dy*length,y+dx*length),fill=color,width=width)

def tree(draw,x,y,r,seed):
    gen=random.Random(seed)
    shade=gen.choice(('#45513a','#4b563d','#465641','#48583d'))
    mid=gen.choice(('#60724b','#64794c','#758254','#566f4b','#718058'))
    light=gen.choice(('#82905f','#91a069','#8a9b68','#788958'))
    draw.ellipse((x-r*.2,y-r*.45,x+r*1.95,y+r*1.02),fill=shade)
    for j in range(6):
        a=gen.random()*math.tau; g=r*gen.uniform(.12,.74); f=r*gen.uniform(.23,.62)
        u=x+math.cos(a)*g; v=y+math.sin(a)*g
        draw.ellipse((u-f,v-f,u+f,v+f),fill=mid if j<4 else light)
    draw.arc((x-r*.81,y-r*.84,x+r*.49,y+r*.35),197,290,fill=light,width=1)

def building(draw,x,y,w,d,h,kind):
    # North-up game board; oblique roofs are miniature art, not projected addresses.
    x,y,w,d,h=map(round,(x,y,w,d,h))
    pts=lambda coords:[(x+a,y+b) for a,b in coords]
    red=kind in ('brick','depot')
    roof='#86664f' if not red else '#755047'
    roof_lit='#b79773' if not red else '#a16a56'
    wall='#d2bd96' if not red else '#a86e52'
    wall_side='#9a8b70' if not red else '#774b3b'
    def poly(arr,c):draw.polygon(pts(arr),fill=c)
    poly([(0,0),(w,0),(w+d*2,d+h//2),(d,d+h//2)],'#716650')
    poly([(0,-h),(w,-h),(w,0),(0,0)],wall)
    poly([(w,-h),(w+d,-h-d//2),(w+d,-d//2),(w,0)],wall_side)
    poly([(-1,-h),(w+1,-h),(w+d//2+1,-h-d),(d//2,-h-d)],roof_lit)
    poly([(d//2,-h-d),(w+d//2+1,-h-d),(w+d+1,-h-d//2),(d,-h-d//2)],roof)
    draw.line(pts([(d//2,-h-d),(w+d//2+1,-h-d)]),fill='#dbc09b',width=1)
    for ix in range(3,w-1,5):
        draw.rectangle((x+ix,y-h+2,x+ix+1,y-h+4),fill='#574d3f')
    if kind=='depot':
        draw.line(pts([(-2,1),(w+4,1)]),fill='#665447',width=2)
        draw.line(pts([(0,2),(w+3,2)]),fill='#a48a64',width=1)
    if kind=='church':
        poly([(2,-h-2),(6,-h-2),(6,-h-10),(2,-h-10)],'#c4b58f')
        poly([(1,-h-9),(7,-h-9),(4,-h-16)],'#75624c')
    elif w>9:
        draw.rectangle((x+w-3,y-h-d-1,x+w-2,y-h-3),fill='#674d41')
