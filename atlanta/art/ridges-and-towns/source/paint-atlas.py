"""Repaint the registered atlas in place. Pure artwork: no scenario edits.
Usage: paint-atlas.py INSTALLED_0_6_12_LANDSCAPE Resaca-Atlas-Layout.json OUT REGISTERED_DEM
"""
import hashlib,json,math,sys
from pathlib import Path
import numpy as np
from scipy.ndimage import distance_transform_edt, gaussian_filter
from PIL import Image,ImageDraw,ImageFont
src,layout,out,dem_path=map(Path,sys.argv[1:])
s=json.loads(layout.read_text())
towns=json.loads(Path(__file__).with_name('towns.json').read_text())
W,H,band=(s[k] for k in ('width','height','band'))
assert (W,H,band)==(7763,11785,512)
out.mkdir(parents=True,exist_ok=True); (out/'Crossings').mkdir(exist_ok=True)
im0=Image.new('RGB',(W,H))
for i,(name,rows,sha) in enumerate(s['source_files']):
    f=src/name
    assert hashlib.sha256(f.read_bytes()).hexdigest()==sha,name
    with Image.open(f) as strip:
        assert strip.size==(W,rows)
        im0.paste(strip,(0,band*i))

def center(i):
    x,y=divmod(i,67)
    return 224+110*(y+.5*(x%2==0)),224+110*math.sqrt(.75)*x
def mix(a,b,t): return tuple(round(x*(1-t)+y*t) for x,y in zip(a,b))
def grade(im):
    """Keep the surveyed relief in place. Lift its blocked shadows without
    turning ridges flat; recover sharper crest edges and neutralize ochre glare."""
    a=np.asarray(im.convert('RGB'),dtype='float32')
    r,g,b=a[:,:,0],a[:,:,1],a[:,:,2]
    l=r*.27+g*.57+b*.16
    gl=gaussian_filter(l,.85,truncate=2.5)
    meso=gaussian_filter(l,5.2,truncate=2.5)
    # Cliffs and hills use a less punishing shadow curve. Coherent local
    # edges remain stronger than the fine photograph-like background.
    light=9*np.clip((148-l)/72,0,1.1)-7*np.clip((l-167)/49,0,1)
    light+=np.clip(.39*(l-gl)+.22*(gl-meso),-8,8)
    water=np.clip((b-r-3)/18,0,1)*np.clip((g-r+6)/20,0,1)
    # Spare blue waterways, and keep angular rail/road sockets in place.
    earth=1-water
    ochre=np.clip((r-b-12)/38,0,1)
    result=np.stack([r+earth*(light-4.4*ochre),g+earth*(light+.4),b+earth*(light+3.2*ochre)],axis=-1)
    return Image.fromarray(np.rint(result.clip(0,255)).astype('uint8'),'RGB')

# Registered 3DEP relief around Dalton. Use actual slopes only where the
# source TIFF covers them; there is no invented hill or change to game heights.
from osgeo import gdal
from pathlib import Path
demBox=(960,1720,4030,4630)
L,T,R,B=demBox
e,n=s['origin']; spacing=s['metres_per_pixel']
z=gdal.Warp('',str(dem_path),format='MEM',dstSRS='EPSG:32616',
    outputBounds=(e+L*spacing,n-B*spacing,e+R*spacing,n-T*spacing),
    width=R-L,height=B-T,resampleAlg='bilinear',dstNodata=-9999).ReadAsArray()
valid=z>-9990
_,near=distance_transform_edt(~valid,return_indices=True)
z=z[near[0],near[1]]
soft=gaussian_filter(z,1.5)
dzda,dzdb=np.gradient(soft)
slope=np.hypot(dzda,dzdb)/spacing
rugged=np.clip((slope-.075)/.37,0,1)
# Preserve broad landform, and use its slopes to add shorter, less blurry
# shaded creases and tan rock faces on the light-facing crest.
lightface=np.clip((-.55*dzda-.83*dzdb)/spacing,-.85,.85)*11.8
ridge=np.clip((soft-gaussian_filter(soft,7.0))/22,0,1)
edge=np.clip(distance_transform_edt(valid)/44,0,1)
yy,xx=np.indices(z.shape,dtype='float32')
edge*=np.clip(np.minimum.reduce([xx,yy,R-L-1-xx,B-T-1-yy])/45,0,1)
demTone=(lightface*1.57+ridge*7.4)*rugged*edge
rock=(ridge*np.maximum(0,lightface)*1.14)*rugged*edge
def restore_relief(im,top):
    y0,y1=max(T,top),min(B,top+im.height)
    if y0>=y1:return
    bo=(L,y0-top,R,y1-top)
    buf=np.asarray(im.crop(bo),dtype='float32')
    rgb=buf.copy()
    terra=np.clip((buf[:,:,0]-buf[:,:,2]+3)/19,0,1)
    light=demTone[y0-T:y1-T]*terra
    warm=rock[y0-T:y1-T]*terra
    rgb+=np.stack((light+warm,light+warm*.55,light-warm*.19),axis=-1)
    im.paste(Image.fromarray(np.uint8(np.rint(rgb.clip(0,255)))),bo[:2])

def corridors(d,info,rad=6,m=1):
    strokes=[info['rail'],*info['roads']]
    for seq in strokes:
        path=[]
        for p in seq+[None]:
            if p is not None:path.append(tuple(round(v*m) for v in p))
            else:
                if len(path)>1:
                    d.line(path,fill=255,width=round(rad*2*m),joint='curve')
                    for x,y in path:d.ellipse((x-rad*m,y-rad*m,x+rad*m,y+rad*m),fill=255)
                path=[]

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

patches={}
for name,info in towns.items():
    cx,cy=map(int,center(info['cell'])); xy=(cx-100,cy-100,cx+100,cy+100)
    crop=im0.crop(xy); a=np.asarray(crop).copy()
    block=Image.new('L',(200,200));corridors(ImageDraw.Draw(block),info)
    keep=np.asarray(block)>0
    if name=='Resaca':
        # River and approaches at the registered bridge do not enter the
        # town's repaint. Also preserve all water directly by chroma.
        keep|=np.asarray(crop)[:,:,2].astype(int)>np.asarray(crop)[:,:,0].astype(int)+9
    erase=Image.new('L',(200,200));e=ImageDraw.Draw(erase)
    for o in info['clear']:e.rectangle(o,fill=255)
    gone=(np.asarray(erase)>0)&~keep
    valid=~(gone|keep)
    _,idx=distance_transform_edt(~valid,return_indices=True)
    nearest=a[idx[0],idx[1]]
    neutral=gaussian_filter(nearest.astype('float32'),(8.3,8.3,0))
    # Soil grain is sampled from a clear nearby patch, never cloned from a
    # roof or facade adjacent to the erase boundary.
    donor=a[3:26,25:47].astype('float32')
    if name in ('Marietta','Atlanta','Ringgold','Kingston'):donor=a[5:28,160:182].astype('float32')
    grit=donor-gaussian_filter(donor,(1.7,1.7,0))
    neutral+=np.tile(grit,(10,10,1))[:200,:200]*.7
    neutral=np.uint8(np.clip(neutral,0,255))
    dist=distance_transform_edt(gone)
    blend=np.minimum(1,dist/3.0)[:,:,None]
    a=np.rint(a*(1-blend)+neutral*blend).astype('uint8')
    over=Image.new('RGBA',(800,800)); d=ImageDraw.Draw(over)
    # Short clay lanes and tidied yards, not invented playable road links.
    for pts in info['streets']:
        p=[(4*x,4*y) for x,y in pts]
        d.line(p,fill=(96,77,52,136),width=14,joint='curve')
        d.line(p,fill=(161,134,91,205),width=9,joint='curve')
        d.line(p,fill=(190,161,118,158),width=4,joint='curve')
    def dry_foundation(T,w,h):
        # Building, including roof overhang, must stand clear of protected
        # track, roads and river. A detached shadow may soften at the edge.
        for x in np.arange(-w/2-.75,w/2+1,1.25):
            for y in np.arange(-h/2-.8,h/2+3,1.25):
                X,Y=(round(i/4) for i in T(x,y))
                if not (0<=X<200 and 0<=Y<200) or keep[Y,X]:return False
        return True
    built=0
    for ix,b in enumerate(sorted(info['lots'],key=lambda b:b[1])):
        built+=building(d,b,ix,dry_foundation)
    assert built>=3,(name,built)
    high=Image.fromarray(a).resize((800,800),Image.Resampling.BICUBIC).convert('RGBA')
    safe=~np.repeat(np.repeat(keep,4,axis=0),4,axis=1)
    alpha=np.asarray(over.getchannel('A')).copy();alpha[~safe]=0
    over.putalpha(Image.fromarray(alpha))
    high=Image.alpha_composite(high,over)
    town=high.convert('RGB').resize((200,200),Image.Resampling.LANCZOS)
    edited=np.asarray(town).copy();edited[keep]=np.asarray(crop)[keep]
    assert np.array_equal(edited[keep],np.asarray(crop)[keep])
    patches[name]=(xy,Image.fromarray(edited),high.convert('RGB'),keep,info['cell'])
    print(f'{name} / cell {info["cell"]}: {built} painted buildings; {keep.sum()} protected route/water pixels',flush=True)

# Apply the same tonal curve across band edges using an overlap. Do not
# shift an atlas pixel. Local town art is composited at its original anchors.
proof={}
for i,(name,rows,sha) in enumerate(s['source_files']):
    y0=i*band;y1=y0+rows; t=max(0,y0-20);b=min(H,y1+20)
    srcstrip=im0.crop((0,t,W,b))
    graded=grade(srcstrip)
    restore_relief(graded,t)
    for n,(xy,paint,high,keep,_) in patches.items():
        l,top,r,bot=xy
        aa,bb=max(top,t),min(bot,b)
        if aa<bb:
            full=graded.crop((l,aa-t,r,bb-t))
            g0=grade(paint)
            g=np.asarray(g0.crop((0,aa-top,200,bb-top))).copy()
            old=np.asarray(full)
            # Fade the cosmetic patch before its 200 px boundary; keep the
            # original graded gameplay route pixels exactly.
            ry,rx=np.indices((200,200))
            fade=np.clip(np.minimum.reduce([rx,ry,199-rx,199-ry])/6,0,1)
            wt=(fade*(~keep))[aa-top:bb-top,:,None]
            g=np.rint(g*wt+old*(1-wt)).astype('uint8')
            graded.paste(Image.fromarray(g),(l,aa-t))
    fin=graded.crop((0,y0-t,W,y1-t))
    fin.save(out/name,quality=78,subsampling=0,optimize=True)
    assert Image.open(out/name).size==(W,rows)
    print(f'PASS strip {i+1}/24: {W} × {rows}',flush=True)
for plate in (src/'Crossings').glob('*.png'):
    # Runtime selects different state plates; each state gets the same
    # palette pass, not a replacement from the undamaged terrain.
    img=Image.open(plate); assert img.size==(264,264),plate
    new=grade(img)
    if img.mode=='RGBA':new.putalpha(img.getchannel('A'))
    new.save(out/'Crossings'/plate.name,optimize=True)
print(f'PASS: {len(list((out/"Crossings").glob("*.png")))} independent crossing and road states retained.',flush=True)
for f in ('layout.txt','rails.txt'):
    (out/f).write_bytes((src/f).read_bytes())
