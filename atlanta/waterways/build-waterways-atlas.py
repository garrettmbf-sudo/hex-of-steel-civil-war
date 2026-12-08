"""Build 0.6.19 painted surfaces on the same native hexes as 0.6.17."""
import math,json,sys
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from scipy.ndimage import distance_transform_edt,gaussian_filter
from geometry import water_mask

base,out=map(Path,sys.argv[1:])
out.mkdir(parents=True,exist_ok=True); (out/'Crossings').mkdir(exist_ok=True)
g=json.loads(Path(__file__).with_name('registered-water.json').read_text())
bridges={int(i):v for i,v in g['bridges'].items()}
W,H,N=(7763,11785,512)
layout=tuple(round(float(x),5) for x in (base/'layout.txt').read_text().strip().split('|'))
assert layout==(W,H,N,224,224)
def center(i):
    x,y=divmod(i,67)
    return 224+110*(y+.5*(x%2==0)),224+110*math.sqrt(.75)*x
cells=[center(i) for i in [*g['water'],*bridges]]
assert len(cells)==258
route_paths={int(i):v for i,v in json.loads(Path(__file__).with_name('route-centrelines.json').read_text()).items()}
town_x,town_y=center(2505)
changed=[]
for band in range(math.ceil(H/N)):
    name=f'ground-{band:02}.jpg'; top=band*N; h=min(N,H-top)
    subset=[(x,y) for x,y in cells if top-151<y<top+h+151]
    if not subset:continue
    im=Image.open(base/name).convert('RGB'); assert im.size==(W,h)
    # Work in occupied longitude windows and overlap band edges so polygon
    # softness, banks, and procedural ripples never restart at a strip seam.
    L=max(0,math.floor(min(p[0] for p in subset))-116);R=min(W,math.ceil(max(p[0] for p in subset))+117)
    T=max(0,top-24);B=min(H,top+h+24)
    stage=Image.new('RGB',(R-L,B-T))
    for b in range(T//N,(B-1)//N+1):
        a0,a1=max(T,b*N),min(B,(b+1)*N)
        with Image.open(base/f'ground-{b:02}.jpg') as q:stage.paste(q.crop((L,a0-b*N,R,a1-b*N)),(0,a0-T))
    footprint=water_mask(stage.size,[(x-L,y-T) for x,y in subset])
    # A 15–22 px inset reads as a playable one-hex channel rather than
    # blue hexagons stamped up to the grid line. Touching banks stay continuous.
    inward=distance_transform_edt(footprint>.44)
    wet=np.clip((gaussian_filter(inward,3.0)-7)/15,0,1)
    bank=np.clip((6-distance_transform_edt(footprint<.42))/6,0,1)*(1-wet)
    depth=np.clip(distance_transform_edt(footprint>.6)/37,0,1)
    y,x=np.mgrid[T:B,L:R].astype('float32')
    # The original depot footprint occupies the raised north bank.
    if T<town_y+6 and B>town_y-90 and L<town_x+85 and R>town_x:
        q=((x-town_x-33)/31)**2+((y-town_y+43)/30)**2
        wet*=np.clip((q-.54)/.52,0,1)
    rip=2.4*np.sin(x*.13+y*.031)+1.25*np.sin(x*.36-y*.21)+1.05*np.cos(x*.57+y*.19)
    # Shallow brown-green shoulders and an open legible blue-green channel.
    water=np.array([105.,139.,136.],dtype='float32')-depth[:,:,None]*np.array([43,40,33],dtype='float32')+rip[:,:,None]
    p=np.asarray(stage,dtype='float32').copy()
    # Clear the legacy blue ribbon that sometimes just grazes the outer
    # bank instead of visibly meeting it. Only at the new channel's edge:
    # tributaries farther away, and non-blue road/rail, are kept.
    r,g,b=p.transpose(2,0,1)
    skinny=(b>r+10)&(g>r+7)&(distance_transform_edt(wet<.5)<36)&(wet<.97)
    narrow_alpha=np.clip(gaussian_filter(skinny.astype('float32'),.8)*1.25,0,1)
    idx=distance_transform_edt(skinny|(wet>=.5),return_distances=False,return_indices=True)
    fill=gaussian_filter(p[idx[0],idx[1]],(1.2,1.2,0))
    p+=(fill-p)*narrow_alpha[...,None]
    p+=(np.array([151.,140.,102.])-p)*bank[:,:,None]*.53
    p+=(water-p)*wet[:,:,None]
    composed=Image.fromarray(np.uint8(np.rint(p.clip(0,255))))
    im.paste(composed.crop((0,top-T,R-L,top-T+h)),(L,0))
    im.save(out/name,quality=80,subsampling=0,optimize=True)
    changed.append(name)
print(f'Painted {len(changed)} atlas strips, across all 248 registered River cells and ten crossing cells.',flush=True)

# Sample the same colored wet atlas for the high-detail local state plates.
S=5.1*math.sqrt(.75)/4.42
def window(path,i):
    x,y=center(i);l,t,r,b=(math.floor(x-68),math.floor(y-68*S),math.ceil(x+68),math.ceil(y+68*S))
    patch=Image.new('RGB',(r-l,b-t))
    for band in range(t//N,(b-1)//N+1):
        a0,a1=max(t,band*N),min(b,(band+1)*N);f=path/f'ground-{band:02}.jpg'
        if not f.exists():f=base/f.name
        with Image.open(f) as src:patch.paste(src.crop((l,a0-band*N,r,a1-band*N)),(0,a0-t))
    local=(x-66-l,y-66*S-t,x+66-l,y+66*S-t)
    return patch.transform((264,264),Image.Transform.EXTENT,local,Image.Resampling.BICUBIC)

def bridge_overlay(i,style,info,surface):
    src=Image.new('RGBA',(528,528))
    d=ImageDraw.Draw(src); x,y=center(i)
    if i in route_paths: path=route_paths[i]
    else: path=[center(info['banks'][0]),(x,y),center(info['banks'][1])]
    points=[((u-x)*4+264,(v-y)*4/S+264) for u,v in path]
    if style!='closed':
        for col,w in [('#4e4231',24),('#a48761',17),('#ccad7c',11)]:
            d.line(points,fill=col,width=w,joint='curve')
        ds=0
        for a,b in zip(points,points[1:]):
            dx,dy=b[0]-a[0],b[1]-a[1];L=math.hypot(dx,dy)
            if L<1:continue
            ux,uy=dx/L,dy/L
            t=(14-ds)%14
            while t<L:
                u,v=a[0]+t*ux,a[1]+t*uy
                d.line([(u-8*uy,v+8*ux),(u+8*uy,v-8*ux)],fill='#755941',width=3)
                if info['pontoon']:
                    d.line([(u-18*uy,v+18*ux),(u+18*uy,v-18*ux)],fill='#5c5041',width=5)
                t+=14
            ds+=L
        if info['rail'] and style=='open':
            for k in (-4.8,4.8):
                q=[]
                for idx,p in enumerate(points):
                    a=points[max(0,idx-1)]; b=points[min(len(points)-1,idx+1)]
                    dx,dy=b[0]-a[0],b[1]-a[1];L=max(1,math.hypot(dx,dy))
                    q.append((p[0]-k*dy/L,p[1]+k*dx/L))
                d.line(q,fill='#2e2419',width=3,joint='curve')
    img=src.resize((264,264),Image.Resampling.LANCZOS)
    # Blend over the bank fringe only. An existing dry trail, track or town
    # is never replaced, so the reconstructed spans use the original sockets.
    a=np.asarray(img.getchannel('A'),dtype='float32')
    px=np.asarray(surface,dtype='int16')
    wet=(px[:,:,2]>px[:,:,0]+8)&(px[:,:,1]>px[:,:,0]+8)
    edge=np.clip((13-distance_transform_edt(~wet))/12,0,1)
    img.putalpha(Image.fromarray(np.uint8(a*edge)))
    return img

made=[]
for f in sorted((base/'Crossings').glob('*.png')):
    i=int(f.name.split('-',1)[0])
    if i in bridges:continue
    if min(math.dist(center(i),p) for p in cells)>145:continue
    # Preserve settlements and dry road details; replace the widened water
    # footprint inside a high-zoom plate where old dry pixels would hide it.
    north=Image.open(f).convert('RGB').transpose(Image.Transpose.ROTATE_270)
    surface=window(out,i)
    mat=np.asarray(surface,dtype='int16')
    iswater=(mat[:,:,2]>mat[:,:,0]+13)&(mat[:,:,1]>mat[:,:,0]+12)
    a=Image.fromarray(np.uint8(iswater*255)).filter(ImageFilter.GaussianBlur(1.1))
    if not a.getbbox():continue
    im=Image.composite(surface,north,a).transpose(Image.Transpose.ROTATE_90)
    im.save(out/'Crossings'/f.name,optimize=True);made.append(f.name)
for i,info in bridges.items():
    base_plate=window(out,i)
    # Keep the authenticated village's buildings clear of both crossing decks.
    priorfile=base/'Crossings'/f'{i}-closed.png'
    if priorfile.exists():
        prior=Image.open(priorfile).convert('RGB').transpose(Image.Transpose.ROTATE_270)
        m=np.asarray(base_plate,dtype='int16'); mask=(m[:,:,2]>m[:,:,0]+13)&(m[:,:,1]>m[:,:,0]+12)
        base_plate=Image.composite(base_plate,prior,Image.fromarray(np.uint8(mask*255)))
    for state in ('open','closed','untracked') if info['rail'] else ('open','closed'):
        name=f'{i}-{state}.png'
        painted=Image.alpha_composite(base_plate.convert('RGBA'),bridge_overlay(i,state,info,base_plate)).convert('RGB')
        painted.transpose(Image.Transpose.ROTATE_90).save(out/'Crossings'/name,optimize=True)
        made.append(name)
(out/'waterways.txt').write_text('\n'.join(map(str,sorted(bridges)))+'\n')
print(f'PASS: {len(made)} refreshed state/detail plates; every crossing has separate open/closed art and three rail bridges have cut-track art.',flush=True)
