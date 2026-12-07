"""Register the surveyed Vicksburg bend in Campaign paint and the native grid."""
import argparse, ast, collections, json, math, re
from pathlib import Path
from PIL import Image, ImageDraw
import numpy as np
from pyproj import Transformer
from scipy.spatial import cKDTree

K=2
W,H=5292,3968
S=1828.8/36
DIRS=((1,0),(1,-1),(0,-1),(-1,0),(-1,1),(0,1))
def paths(src):
    fwd=Transformer.from_crs(4326,32615,always_xy=True)
    left,_=fwd.transform(-91.31,32.22);_,top=fwd.transform(-90.60,32.68)
    def proj(x,y): return ((x-left)/S+36,(top-y)/S+24)
    def geo(lon,lat): return proj(*fwd.transform(lon,lat))
    b=json.loads((src/'input/vicksburg-configured-board.json').read_text())
    ox,oy,scale=b['project']
    creek=b['creek']
    # These are trace samples, excluding the original tactical board's
    # extrapolated polygon closures. Ends are joined to regional controls.
    assert len(creek)==109
    outer=[proj(ox+x*scale,oy-y*scale) for x,y in creek[2:50]]
    inner=[proj(ox+x*scale,oy-y*scale) for x,y in creek[58:106]]
    prep=(src/'source/prepare.py').read_text()
    ms=[geo(*p) for p in ast.literal_eval(re.search(r'^ms=(\[.*?\])\s*^bb=',prep,re.M|re.S).group(1))]
    return outer,inner,ms

def paint_mask(src):
    outer,inner,ms=paths(src)
    mask=Image.new('L',(W,H))
    d=ImageDraw.Draw(mask)
    def expand(points):return [(x*K,y*K) for x,y in points]
    def bridge(start,finish):
        return (tuple((a+b)*.5 for a,b in zip(start,finish)),
                math.dist(start,finish))
    south,sw=bridge(outer[-1],inner[0]); north,nw=bridge(outer[0],inner[-1])
    # Smooth transitional centerlines, narrower Big Black is a separate layer.
    def sweep(nodes):
        for (a,wa),(b,wb) in zip(nodes,nodes[1:]):
            steps=math.ceil(math.dist(a,b)*3)
            for i in range(steps+1):
                t=i/steps
                x=a[0]+t*(b[0]-a[0]); y=a[1]+t*(b[1]-a[1]); r=(wa+t*(wb-wa))*.5
                d.ellipse((K*(x-r),K*(y-r),K*(x+r),K*(y+r)),fill=255)
    # Do not splay the circular join into the detail polygon; taper approaching
    # its end and let a clean bank-to-bank quadrilateral close the small seam.
    sa=(south[0]-12,south[1]+24)
    na=(north[0]-32,north[1]-14)
    sweep([(p,15+2*math.sin(p[1]/110)) for p in ms[:10]]+[((674,920),21),(sa,min(sw,26))])
    sweep([(na,min(nw,36)),((607,714),25),((575,671),21)]
          +[(p,17+2*math.sin(p[1]/94)) for p in ms[15:]])
    def end_quad(cap,left,right,width):
        dx,dy=(right[0]-left[0],right[1]-left[1]); length=math.hypot(dx,dy)
        dx,dy=dx*.5*width/length,dy*.5*width/length
        d.polygon(expand([left,right,(cap[0]+dx,cap[1]+dy),(cap[0]-dx,cap[1]-dy)]),fill=255)
    end_quad(sa,outer[-1],inner[0],min(sw,26))
    end_quad(na,outer[0],inner[-1],min(nw,36))
    d.polygon(expand(outer+inner),fill=255)
    return mask

def cell_point(c):return (c['x']/S+36,c['y']/S+24)
def lowland(src,c):
    # Restore land using the base author's documented DEM classification.
    # Cells released by historical water are on the alluvial lowland; the
    # existing sampled elevation is retained, with no new inflated highs.
    z=c['z']
    return 'Bottom' if z<105 else 'Plain'
def axial(c):return c['q'],c['r']
def key(kind,c):
    var=(abs(c['q']*391+c['r']*183))%5
    return 'ANA Vicks Water' if kind=='River' and not var else f'ANA Vicks {kind} {var}'
def neighbours(pos):
    x,y=pos
    return ((x+a,y+b) for a,b in DIRS)
def groups(nodes):
    unused=set(nodes); out=[]
    while unused:
        q=[min(unused)]; unused.remove(q[0])
        for v in q:
            for p in neighbours(v):
                if p in unused:unused.remove(p);q.append(p)
        out.append(set(q))
    return out
def register(src, dest):
    path=src/'source/native-maps.json'
    raw=json.loads(path.read_text())
    b=next(b for b in raw if b['Key']=='Campaign')
    cs={axial(c):c for c in b['Cells']}
    old={p for p,c in cs.items() if c['Kind']=='River' and not c['Bridge']}
    mask=np.asarray(paint_mask(src))
    # Vaughn had been on what is actually the river below the bluff. Move
    # the same counter to an empty inland position, not into the city stack.
    v=next(u for u in b['Units'] if u['Name']=='ANA Vaughn Brigade [op-vaughn]')
    assert v['Pos']=='11:22' and v['Round']==1
    inland=cs[(13,21)]
    assert inland['Owner']=='cs' and inland['z']>250
    assert not any(u['Pos']==inland['id'] for u in b['Units'])
    v['Pos']=inland['id']
    unit_slots={u['Pos'] for u in b['Units']}
    def protected(c):return c['Road'] or c['Rail'] or c['Bridge'] or c['Works'] or c.get('Label') or c['id'] in unit_slots
    def sample(p):
        x,y=cell_point(cs[p])
        i,j=round(x*K),round(y*K)
        if not (42<=i<W-42 and 42<=j<H-42):return 0
        # Proportional coverage from 91 regularly distributed interior points.
        tests=[(round(dx*K),round(dy*K)) for dy in range(-17,18,3) for dx in range(-17,18,3)
               if abs(dx)<=17 and abs(dy)<=20-abs(dx)*.57]
        return float(np.mean([mask[j+dy,i+dx]>0 for dx,dy in tests]))
    # Only the Vicksburg reach is changed. Keep both Big Black arms, the
    # established river crossings and the distal Mississippi exactly as built.
    def window(c):
        x,y=cell_point(c)
        return 532<x<880 and 631<y<1010
    edited={p for p,c in cs.items() if window(c)}
    wet={p for p in edited if sample(p)>=.26 and not protected(cs[p])}
    # In the places where the new trace joins unchanged water, preserve the
    # original anchors and accept only corrections connected to either join.
    old_local=old & edited
    keep=old-old_local
    combined=wet|keep
    old_ms=max(groups(old),key=len)
    paired=next(q for q in groups(combined) if min(old_ms) in q)
    assert max(old_ms) in paired, 'Mississippi disconnected'
    assert wet<=paired,'New orphan water'
    assert all(cs[p]['Bridge'] or not protected(cs[p]) for p in wet)
    # Preserve the peninsula's land reach from the Louisiana side. It should
    # remain land while no land crossing connects it to the city.
    dry=set(cs)-combined
    def near(point, choices):
        return min(choices,key=lambda p:math.dist(cell_point(cs[p]),point))
    cape=near((756,772),dry)
    west=near((653,831),dry)
    city=next(p for p,c in cs.items() if c.get('Label')=='Vicksburg')
    west_land=next(g for g in groups({p for p in dry if 657<cell_point(cs[p])[1]<873}) if west in g)
    assert cape in west_land and city not in west_land,'Land crosses river / De Soto cut off'
    for p in old-combined:
        c=cs[p]; kind=lowland(src,c)
        x,y=cell_point(c)
        c.update(Kind=kind,Owner='us' if p in west_land or (y>=873 and x<740) else 'cs',Artwork=key(kind,c))
    for p in combined-old:
        c=cs[p];c.update(Kind='River',Owner=None,Artwork=key('River',c))
    (dest/'source').mkdir(exist_ok=True,parents=True)
    (dest/'source/native-maps.json').write_text(json.dumps(raw,separators=(',',':')))
    return {'reclassified_to_water':sorted(cs[p]['id'] for p in combined-old),'reclassified_to_land':sorted(cs[p]['id'] for p in old-combined),
            'peninsula':cs[cape]['id'],'city':cs[city]['id'],'continuous_river_tiles':len(paired)}

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('source',type=Path);p.add_argument('output',type=Path)
    a=p.parse_args(); print(json.dumps(register(a.source,a.output),indent=2))
