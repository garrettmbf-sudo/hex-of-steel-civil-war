"""Update the exact patched Atlanta Painted Ground stack."""
import argparse
import csv
import io
import json
import math
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

import numpy as np
from PIL import Image, ImageDraw
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import distance_transform_edt, gaussian_filter

BAND = 512
WIDTH, HEIGHT = 7763, 11785
PREFIX = 'The-Gates-of-Georgia-Ground/Landscape/'
PITCH = 110*math.sqrt(.75)
STRETCH = PITCH/(132*4.42/6.12)
ROAD_PALETTE = [(8,'#755839'),(5,'#b18b5f'),(3,'#d6ad77')]
WATER_MARK = (56,111,127)
# Merge duplicate local approaches on the 2,000-yard grid. The retained
# corridors still reach every road cell and both Etowah wagon crossings.
SHORTCUTS={(1632,1699),(4582,4583),(4583,4650),(4651,4718)}

def center(i):
    col,row=divmod(i,67)
    return np.array((224+110*(row+.5*(col%2==0)),224+PITCH*col))

def join(a,b,offsets):
    p,q=center(a),center(b)
    return [tuple(p+(q-p)*t+off) for t,off in offsets]

LINKS = {
    (4247,4248): join(4247,4248,[(0,(0,0)),(.24,(0,-11)),(.69,(0,-10)),(1,(9,3))]),
    (4381,4382): join(4381,4382,[(0,(0,0)),(.21,(0,7)),(.72,(0,9)),(1,(0,0))]),
    # The county approach meets the town street. Track ink is preserved
    # and stays visible where the street crosses it at grade.
    (6286,6353): join(6286,6353,[(0,(0,0)),(.31,(0,2)),(.65,(8,0)),(1,(12,0))]),
}

def points(path):
    p=np.asarray(path)
    t=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
    return PchipInterpolator(t,p)(np.linspace(0,t[-1],round(t[-1]*3)))

def wave(draw,x,y,z):
    for offset in (-4,4):
        line=[(x+k*z,y+(offset+1.25*math.sin(k*.55))*z) for k in range(-12,13)]
        draw.line(line,fill=(168,182,164),width=round(4*z),joint='curve')
        draw.line(line,fill=WATER_MARK,width=round(2*z),joint='curve')

def ink_water(a):
    r,g,b=np.asarray(a,dtype='int16').transpose(2,0,1)
    return (g>=r+10)&(b>=r+8)

def render_join(paint,xy,z,rail=None):
    draw=ImageDraw.Draw(paint)
    for width,color in ROAD_PALETTE:
        draw.line(list(map(tuple,xy)),fill=color,width=round(width*z),joint='curve')
    if rail is not None:
        plate, mask=rail
        paint.paste(plate,mask=mask)

def main():
    arg=argparse.ArgumentParser(__doc__)
    for name in ('installed','river_audit','registration','etowah','output','revised_registration'):
        arg.add_argument(name,type=Path)
    a=arg.parse_args()
    flags={int(row['hex']) for row in csv.DictReader(a.river_audit.open())
           if row['visual result']=='inspect visual'}
    graph=json.loads(a.registration.read_text())
    retained,removed=[],[]
    for path in graph['road']:
        short=next((edge for edge in SHORTCUTS if len(path)==3 and
                    min(math.dist(path[0],center(edge[0]))+math.dist(path[-1],center(edge[1])),
                        math.dist(path[0],center(edge[1]))+math.dist(path[-1],center(edge[0])))<.02),None)
        (removed if short else retained).append(path)
    assert len(removed)==len(SHORTCUTS)
    with ZipFile(a.etowah) as z:
        payload={p.removeprefix(PREFIX):z.read(p) for p in z.namelist()}
    def load(name):
        p=io.BytesIO(payload[name]) if name in payload else a.installed/name
        with Image.open(p) as im:
            return im.convert('RGB')
    world=Image.new('RGB',(WIDTH,HEIGHT))
    for k in range(math.ceil(HEIGHT/BAND)):
        world.paste(load(f'ground-{k:02d}.jpg'),(0,k*BAND))
    parts=set()
    erased=[]
    for path in removed:
        p=np.asarray(path)
        l,t=np.floor(p.min(axis=0)-20).astype(int)
        r,b=np.ceil(p.max(axis=0)+20).astype(int)
        before=world.crop((l,t,r,b))
        def stroke(routes,width):
            mask=Image.new('L',before.size)
            d=ImageDraw.Draw(mask)
            for route in routes:
                d.line([tuple(v) for v in np.asarray(route)-[l,t]],fill=255,width=width,joint='curve')
            return np.asarray(mask)>0
        support=stroke(retained,12)
        old=stroke([path],18)
        erase=old&~support
        arr=np.asarray(before,dtype='float32')
        take=distance_transform_edt(old|support,return_distances=False,return_indices=True)
        fill=arr[tuple(take)]
        alpha=gaussian_filter(erase.astype('float32'),1.1)*(~support)
        restored=Image.fromarray(np.uint8(np.clip(arr+(fill-arr)*alpha[...,None],0,255)))
        world.paste(restored,(l,t))
        erased.append((l,t,r,b,Image.fromarray(np.uint8(alpha*255))))
        parts.update(range(t//BAND,(b-1)//BAND+1))
    for i in flags:
        x,y=map(round,center(i))
        wave(ImageDraw.Draw(world),x,y,1)
        parts.update(range((y-11)//BAND,(y+11)//BAND+1))
    for edge,path in LINKS.items():
        xy=points(path)
        l,t=np.floor(xy.min(axis=0)-9).astype(int)
        r,b=np.ceil(xy.max(axis=0)+9).astype(int)
        piece=world.crop((l,t,r,b))
        ij=np.round(xy-[l,t]).astype(int)
        assert not ink_water(piece)[ij[:,1],ij[:,0]].any(),edge
        def protect_rail(im, coords, scale):
            if edge!=(6286,6353):
                return None
            # Limit dark-ink retention to the known level crossing, to
            # leave the new approach legible over ordinary field shadows.
            rgb=np.asarray(im,dtype=np.int16)
            rr,gg,bb=rgb.transpose(2,0,1)
            yy,xx=np.indices((im.height,im.width))
            center_x,center_y=coords[int(len(coords)*.85)]
            contact=((xx-center_x)**2+(yy-center_y)**2)<(13*scale)**2
            mask=contact&(rr<122)&(gg<104)&(bb<87)&(rr>bb+4)
            return im.copy(),Image.fromarray(mask.astype('uint8')*255)
        render_join(piece,xy-[l,t],1,protect_rail(piece,xy-[l,t],1))
        world.paste(piece,(l,t))
        parts.update(range(t//BAND,(b-1)//BAND+1))
    for p in sorted((a.installed/'Crossings').glob('*.png')):
        n,mode=p.stem.split('-',1)
        i=int(n)
        relevant=[edge for edge in LINKS if i in edge]
        x,y=center(i)
        patches=[(l,t,r,b,mask) for l,t,r,b,mask in erased
                 if x+66>l and x-66<r and y+66*STRETCH>t and y-66*STRETCH<b]
        if mode not in ('detail','road','town') or (i not in flags and not relevant and not patches):
            continue
        name=f'Crossings/{p.name}'
        im=load(name).transpose(Image.Transpose.ROTATE_270)
        for l,t,r,b,mask in patches:
            box=(x-66,y-66*STRETCH,x+66,y+66*STRETCH)
            ground=world.transform((264,264),Image.Transform.EXTENT,box,Image.Resampling.BICUBIC)
            box=(box[0]-l,box[1]-t,box[2]-l,box[3]-t)
            blend=mask.transform((264,264),Image.Transform.EXTENT,box,Image.Resampling.BICUBIC)
            im.paste(ground,mask=blend)
        if i in flags:
            wave(ImageDraw.Draw(im),132,132,2)
        for edge in relevant:
            xy=(points(LINKS[edge])-center(i))*[2,2/STRETCH]+132
            render_join(im,xy,2,protect_rail(im,xy,2))
        f=io.BytesIO()
        im.transpose(Image.Transpose.ROTATE_90).save(f,'PNG',optimize=True)
        assert f.tell()<=262144,name
        payload[name]=f.getvalue()
    for k in parts:
        f=io.BytesIO()
        world.crop((0,k*BAND,WIDTH,min(HEIGHT,(k+1)*BAND))).save(f,'JPEG',quality=92,subsampling=0,optimize=True)
        payload[f'ground-{k:02d}.jpg']=f.getvalue()
    with ZipFile(a.output,'w') as z:
        for name,data in sorted(payload.items()):
            z.writestr(ZipInfo(PREFIX+name,(2026,12,8,0,0,0)),data,ZIP_DEFLATED,compresslevel=7)
    with ZipFile(a.output) as z:
        assert z.testzip() is None
    graph['road']=retained
    graph['road_edge_ids']=[e for e in graph['road_edge_ids'] if tuple(sorted(e)) not in SHORTCUTS]
    graph['merged_local_road_links']=sorted(SHORTCUTS)
    existing={tuple(sorted(p)) for p in graph['road_edge_ids']}
    assert not (existing&LINKS.keys())
    for (i,j),path in LINKS.items():
        graph['road_edge_ids'].append([i,j])
        graph['revised_road_edges'][f'{i}|{j}']=[list(p) for p in path]
    graph['river_movement_markers']=sorted(flags)
    a.revised_registration.write_text(json.dumps(graph,separators=(',',':'))+'\n')
    print(f'Applied {len(LINKS)} road joins, merged {len(SHORTCUTS)} duplicate road links, and marked {len(flags)} river hexes.')

if __name__=='__main__':
    main()
