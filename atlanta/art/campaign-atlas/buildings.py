"""Reusable registered building illustration; original Atlanta atlas art."""
import math
def mix(a,b,t): return tuple(round(x*(1-t)+y*t) for x,y in zip(a,b))
def building(d,b,ix,okay):
    x,y,w,h,kind,angle=b; k=4
    c,s=math.cos(angle),math.sin(angle)
    def T(a,b):return ((x+a*c-b*s)*k,(y+a*s+b*c)*k)
    def poly(p,color,stroke=None):d.polygon([T(a,b) for a,b in p],fill=color,outline=stroke)
    def line(p,color,n=.6):d.line([T(a,b) for a,b in p],fill=color,width=max(1,round(n*k)),joint='curve')
    def rect(x,y,w,h,c,edge=None):poly([(x,y),(x+w,y),(x+w,y+h),(x,y+h)],c,edge)
    if not okay(T, w, h):return False
    l,u=-w/2,-h/2;r,v=w/2,h/2
    roofOptions={'house':('#6f423b','#9c624b','#c48162'),'brick':('#544c45','#776658','#9c7d61'),
                 'church':('#4b4b47','#777871','#b0ad90'),'depot':('#56473e','#92624b','#b77b55'),
                 'freight':('#6a6251','#8a7660','#b49e79')}
    dark,mid,light=roofOptions[kind]
    front='#d7c397' if kind in ('house','church') else '#904c39' if kind=='brick' else '#ad875f'
    side=mix(tuple(bytes.fromhex(front[1:])),(32,25,23),.44)
    # A short cast shadow and footings put the building on the ground.
    poly([(l,u+2),(r,u+2),(r+6,v+4),(r+7,v+8),(l+5,v+8)],(45,43,29,65))
    rect(l-.6,v-1,w+1.4,4.3,'#504c38')
    poly([(l,v-1),(r,v-1),(r+.5,v+3),(l+.5,v+3)],front,'#5b4a35')
    poly([(r,u),(r,v-1),(r+.5,v+3),(r+.5,u+3)],side)
    # Hip and gable roof halves each have a different light value.
    poly([(l-.7,u-.3),(r+.7,u-.3),(r-1,-.66),(l+1,-.66)],light,'#513f33')
    poly([(l+1,-.66),(r-1,-.66),(r+.7,v),(l-.7,v)],mid,'#44382d')
    poly([(r-1,-.66),(r+.7,u-.3),(r+.7,v)],dark)
    line([(l+1,-.7),(r-1,-.7)],'#d6ae84',.3)
    for j in range(1,4):
        yy=-.66+(v+.66)*j/4
        line([(l+.6,yy),(r-.3,yy)],dark,.24)
    for j in range(3 if w<17 else 5):
        xx=l+1.55+j*(w-2.4)/(3 if w<17 else 5)
        rect(xx,v+.33,.75,1.6,'#392f26')
        line([(xx-.2,v+.24),(xx+.95,v+.24)],'#e0bd8d',.24)
    if kind in ('depot','freight','house'):
        dep=2.6 if kind=='depot' else 1.6
        poly([(l+.1,v+2),(r+.4,v+2),(r+.5,v+2+dep),(l+.3,v+2+dep)],'#9b8566','#5e533e')
        for j in range(1,int(w/2)):
            xx=l+j*2;line([(xx,v+2),(xx,v+2+dep)],'#6e614b',.29)
        line([(l+.1,v+1.8),(r+.25,v+1.8)],'#e0c098',.36)
    if kind=='church':
        rect(l+1.3,-.45,2.2,3.8,'#e0cda3','#625544')
        poly([(l+1,-.44),(l+2.45,-5.9),(l+3.86,-.44)],'#5c645d','#4d4b3c')
    elif kind!='freight':
        dx=(.19 if ix%2==0 else -.22)*w
        rect(dx,-2.4,1.5,2.2,'#8a4733','#55352b')
        line([(dx-.19,-2.4),(dx+1.72,-2.4)],'#d19570',.42)
    return True

