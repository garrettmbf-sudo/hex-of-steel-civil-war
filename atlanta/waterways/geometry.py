"""Terrain geometry derived from native cells; no movement rules are changed."""
from collections import defaultdict
import math
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter


def water_mask(size,centers,hex_size=132):
    """North-up footprints corresponding to the runtime's rotated sprite mask."""
    im=Image.new('L',size)
    draw=ImageDraw.Draw(im)
    ppu=hex_size/6.12
    across=2.65*ppu
    height=3.06*ppu*(5.1*math.sqrt(.75)/4.42)
    for x,y in centers:
        if x+across<0 or x-across>=size[0] or y+height<0 or y-height>=size[1]:continue
        draw.polygon([(x,y-height),(x+across,y-height/2),(x+across,y+height/2),
                      (x,y+height),(x-across,y+height/2),(x-across,y-height/2)],fill=255)
    values=np.asarray(im,dtype=np.float32)/255
    # Soft banks, but retain a full-width channel and shared boundary sockets.
    values=gaussian_filter(values,1.35)
    return np.clip((values-.16)/.68,0,1)


def curved_routes(edges):
    """Round degree-two bends; preserve graph junctions and every edge socket."""
    links=defaultdict(set)
    pending=set()
    def key(a,b):return tuple(sorted((a,b)))
    for a,b in edges:
        a,b=tuple(a),tuple(b)
        if a==b:continue
        links[a].add(b);links[b].add(a);pending.add(key(a,b))
    paths=[]
    def walk(a,b):
        path=[a]
        while key(a,b) in pending:
            pending.remove(key(a,b));path.append(b)
            remaining=sorted(links[b]-{a})
            if len(links[b])!=2 or not remaining:break
            a,b=b,remaining[0]
        sockets=[tuple((x+y)/2 for x,y in zip(a,b)) for a,b in zip(path,path[1:])]
        result=[path[0],sockets[0]]
        for i,control in enumerate(path[1:-1]):
            enter,leave=sockets[i:i+2]
            for t in np.linspace(0,1,13)[1:]:
                result.append(tuple((1-t)**2*a+2*(1-t)*t*c+t*t*b for a,c,b in zip(enter,control,leave)))
        result.append(path[-1]);paths.append(result)
    for a in sorted(links):
        if len(links[a])!=2:
            for b in sorted(links[a]):
                if key(a,b) in pending:walk(a,b)
    while pending:walk(*min(pending))
    return paths
