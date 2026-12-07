from math import sin,cos,pi
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from scipy.spatial import cKDTree

def finish_ground(im, forest, water, z, light, ratio, paths, fields):
    """Small painted objects in registered clearings and woodland, at map scale."""
    W,H=im.size
    rng=np.random.default_rng(18630919)
    tree=ImageDraw.Draw(im,'RGBA')
    # Shared road edge mask. Stop field rows and woods from painting over wagon tracks.
    mask=Image.new('1',(W,H))
    rd=ImageDraw.Draw(mask)
    for p in paths:rd.line(p,fill=1,width=round(38*ratio),joint='curve')
    onroad=np.asarray(mask)
    shadow=Image.new('L',(W,H));sd=ImageDraw.Draw(shadow)
    canopy=[]
    # Jittered, unequal placement with regional woodland density. Crowns overlap in
    # groves rather than sitting in a repeating stencil on every forest hex.
    stride=round(17*ratio)
    for iy in range(stride,H-stride,stride):
        for ix in range(stride,W-stride,stride):
            x=ix+int(rng.uniform(-.54,.54)*stride);y=iy+int(rng.uniform(-.56,.56)*stride)
            density=float(forest[y,x])
            if density<.22 or water[y,x]>-.38 or onroad[y,x]:continue
            if rng.random()>.72+min(.19,density*.05):continue
            r=float(rng.uniform(5.5,11.8))*ratio; stretch=float(rng.uniform(.78,1.12)); off=r*rng.uniform(.34,.69)
            sd.ellipse((x-r*.86+off,y-r*.60+off,x+r*1.24+off,y+r*.86+off),fill=110)
            canopy.append((x,y,r,stretch,float(rng.uniform(0,2*pi)),float(light[y,x]),int(rng.integers(0,4))))
    blurred=shadow.filter(ImageFilter.GaussianBlur(2.0*ratio))
    im.paste((35,49,36),(0,0),blurred)
    colors=[(57,77,43),(74,95,56),(83,99,53),(91,104,58)]
    for x,y,r,t,phase,s,shade in canopy:
        base=colors[shade]
        pts=[]
        for j in range(12):
            a=phase+j*pi/6
            radial=r*(.85+rng.random()*.25)
            pts.append((x+cos(a)*radial,y+sin(a)*radial*t))
        val=lambda c,j: int(max(0,min(255,c+9*s+j)))
        tree.polygon(pts,fill=tuple(val(c,-10) for c in base)+(240,))
        for k in range(3):
            a=phase+2*pi*k/3
            a,b=x+r*.37*cos(a)-r*.18,y+r*.31*sin(a)-r*.20
            rr=r*rng.uniform(.28,.55)
            tree.ellipse((a-rr,b-rr*.68,a+rr,b+rr*.62),
                         fill=tuple(val(c,13+k*4) for c in base)+(208,))
        tree.ellipse((x-r*.38,y-r*.52*t,x+r*.09,y-r*.19*t),fill=(175,166,105,71))
    # A few field complexes by their existing named clearings. Rows and fence
    # impressions are interpretive and never alter road, cover or obstacle rules.
    n=0
    for x0,y0,angle in fields:
        for i in range(23):
            x=x0+rng.uniform(-110,110)*ratio;y=y0+rng.uniform(-96,96)*ratio
            a=rng.uniform(12,29)*ratio;b=rng.uniform(9,23)*ratio
            w=angle+rng.uniform(-.36,.36)
            loc=lambda u,v:(x+cos(w)*u-sin(w)*v,y+sin(w)*u+cos(w)*v)
            corners=[loc(-a,-b),loc(a,-b*.9),loc(a*.88,b),loc(-a,b*.78)]
            candidates=corners+[loc(0,0),loc(0,-b),loc(0,b),loc(a,0),loc(-a,0)]
            if any(not(0<=u<W-1 and 0<=v<H-1) or water[int(v),int(u)]>-.45 or forest[int(v),int(u)]>-.55 or onroad[int(v),int(u)] for u,v in candidates):
                continue
            tree.polygon(corners,fill=(196,169,112,51))
            for edge in range(-3,4):
                v=edge*b/4
                tree.line([loc(-a*.83,v),loc(a*.78,v+ratio*1.4)],fill=(88,66,40,48),width=max(1,round(ratio)))
            tree.line(corners[:2],fill=(104,82,53,95),width=max(1,round(1.2*ratio)))
            n+=1
    return len(canopy),n
