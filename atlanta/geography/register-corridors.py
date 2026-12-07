"""Build auditable map edges and crossing gates, independent of the native save."""
import argparse, importlib.util, json, math
from pathlib import Path
from collections import defaultdict
import numpy as np
from scipy.ndimage import map_coordinates
from scipy.spatial import cKDTree
from PIL import Image

code = importlib.util.spec_from_file_location("grid", Path(__file__).with_name("register.py"))
grid = importlib.util.module_from_spec(code)
code.loader.exec_module(grid)
C, S = grid.C, grid.S

def segment_coords(points):
    return np.concatenate([np.array(line) for line in points])

def intersect(a, b, u, v):
    """Inclusive line intersection, with near-parallel lines excluded."""
    def cross(p, q): return p[..., 0]*q[..., 1] - p[..., 1]*q[..., 0]
    d, e = b-a, v-u
    den = cross(d, e)
    with np.errstate(divide="ignore", invalid="ignore"):
        t, w = cross(u-a,e)/den, cross(u-a,d)/den
    return (abs(den)>1e-5) & (t>=0) & (t<=1) & (w>=0) & (w<=1), t

def crossed(a,b,data):
    u,v=data
    actual,t=intersect(a,b,u,v)
    return a+(b-a)*t[actual,None]

def terrain(dem_files):
    """Read the projected regional survey and finer available cutouts."""
    samples = np.vstack([C, *[C+S*.38*np.array([math.cos(k*math.pi/3),math.sin(k*math.pi/3)]) for k in range(6)]])
    lon, lat = grid.rev.transform(samples[:,0],samples[:,1])
    res=np.zeros(len(samples)); levels=np.full(len(samples),np.nan)
    for fn in dem_files:
        im=Image.open(fn); z=np.asarray(im,dtype='float32')
        orig=im.tag_v2[33922]; dx, dy=im.tag_v2[33550][:2]
        x,y=(samples[:,0],samples[:,1]) if orig[3]>180 else (lon,lat)
        X,Y=(x-orig[3])/dx-.5,(orig[4]-y)/dy-.5
        ok=(X>=1)&(Y>=1)&(X<im.width-2)&(Y<im.height-2)
        h=map_coordinates(z,(Y[ok],X[ok]),order=1)
        indices=np.where(ok)[0]; valid=np.isfinite(h)&(h>60)&(h<1750)
        levels[indices[valid]]=h[valid]; res[indices[valid]]=round(dx if orig[3]>180 else dx*91000)
    assert np.isfinite(levels).all()
    Z=levels.reshape(7,-1)
    return [[int(round(m)),int(round(g)),int(r)] for m,g,r in zip(Z[0],np.ptp(Z,axis=0),res[:len(C)])]

def main(a):
    base=json.loads(a.geography.read_text())
    cfg=json.loads(Path(__file__).with_name('period-corridors.json').read_text())
    # The period road traces are operational reconstructions from named source
    # corridors. They are not proof of an exact farm lane in 1864.
    roads={}
    def walk(points): return grid.trace(points)
    def snap_adjust(ids, patch):
        a,b=patch["original"],patch["bank_checked"]
        choices=[i for i in range(len(ids)-len(a)+1) if ids[i:i+len(a)]==a]
        assert len(choices)==1, (patch, choices)
        i=choices[0]; return ids[:i]+b+ids[i+len(a):]
    for k,g in cfg['roads'].items():
        p=grid.project(g['path']); ids=walk(p)
        if 'registered_cell_approaches' in g:
            ids=snap_adjust(ids,g['registered_cell_approaches'])
        roads[k]={**g,'geometry_m':p.round(2).tolist(),'cells':ids}
    x=cfg['modern_rail_exception']; main=base['rail'][x['line']]
    p=np.array(main['geometry_m'])
    at=lambda xyz: int(np.argmin(np.linalg.norm(p-np.array(grid.fwd.transform(*xyz)),axis=1)))
    start, end=at(x['from']),at(x['to'])
    assert start<end
    old=p[start:end+1]
    # The current realignment stays reviewable, but never supplies route edges.
    exact=grid.project(x['via'])
    new=np.vstack([p[:start+1],exact,p[end:]])
    cells=walk(new)
    for patch in cfg['rail_bank_adjustments']:
        cells=snap_adjust(cells,patch)
    rails={**base['rail'],x['line']:{**main,'geometry_m':new.round(2).tolist(),'cells':cells}}
    water=defaultdict(lambda: ([],[]))
    for name,line in base['hydrography_m']:
        if name not in ('Tennessee River','Oostanaula River','Etowah River','Chattahoochee River','Conasauga River'): continue
        water[name][0].extend(line[:-1]); water[name][1].extend(line[1:])
    water={k:tuple(np.array(p) for p in v) for k,v in water.items()}
    wet=defaultdict(dict); even=set()
    for i,j in sorted(grid.tree.query_pairs(S+.01)):
        if not grid.neighbors(i,j): continue
        for river, geom in water.items():
            hit=crossed(C[i],C[j],geom)
            if len(hit): wet[(i,j)][river]=hit
            if len(hit) and len(hit)%2==0: even.add((i,j))
    tags=defaultdict(set)
    for label, routes in [('road',roads),('rail',rails)]:
        for k,r in routes.items():
            for i,j in zip(r['cells'],r['cells'][1:]):
                assert grid.neighbors(i,j),(k,i,j)
                tags[grid.native_edge(i,j)].add(label)
    gates={}
    for g in cfg['crossings']:
        point=np.array(grid.fwd.transform(*g['point']))
        # A gate must be a real river-crossing edge, not just the nearest cell.
        # Prefer an edge aligned with the right network within one center spacing.
        candidates=[]
        for edge,w in wet.items():
            if edge in even or set(w)!={g['river']}: continue
            hit=min(w[g['river']],key=lambda h:math.dist(point,h))
            dist=math.dist(point,hit)
            if dist<S*0.7:candidates.append((dist,edge,hit))
        ranked=sorted(candidates,key=lambda q: (not bool(tags.get(q[1],set()) & set(g['allowed'])),q[0]))
        assert ranked, g
        dist, edge, hit = ranked[0]
        gates[g['id']]={**g,'xy_m':point.round(2).tolist(),'edge':list(edge),
                       'edge_alignment_m':round(dist),'edge_intersection_m':hit.round(2).tolist(),
                       'matches_network':bool(tags.get(edge,set())&set(g['allowed']))}
    for e, types in tags.items():
        if not wet.get(e): continue
        assert any(g['edge']==list(e) and types & set(g['allowed']) for g in gates.values()), (e,types,wet[e])
    levels=terrain(a.dems)
    gaps={}
    for k,g in cfg['gaps'].items():
        cell=grid.pick(grid.fwd.transform(*g['saddle_lonlat']))
        assert cell in (rails[x['line']]['cells'] if g['route']=='historic-w-a' else roads[g['route']]['cells'])
        gaps[k]={**g,'cell':cell,'cell_elevation_m':levels[cell][0],'local_relief_m':levels[cell][1]}
    result={
      'scope':'operational geographic controls, not native movement or supply code',
      'sources':cfg['sources'],
      'road_alignment':'period corridor control; bends and unnamed tracks unsurveyed',
      'terrain_fields':['center elevation m','range of 7 within-cell samples m','approximate DEM spacing m'],
      'terrain':levels,'thresholds':{'noticeable_relief_m':45,'high_relief_m':85},
      'roads':roads,'rail':rails,'modern_rail_omitted_geometry_m':old.round(2).tolist(),
      'historic_rail_reconstruction_m':exact.round(2).tolist(),'gaps':gaps,'crossings':gates,
      'river_edges':[[*e,sorted(v)] for e,v in wet.items()],
      'network_edges':[[*e,sorted(t),sorted(wet.get(e,{})),
                        [k for k,v in gates.items() if v['edge']==list(e)]] for e,t in sorted(tags.items())]
    }
    a.output.write_text(json.dumps(result,separators=(',',':'),ensure_ascii=False)+'\n')
    print('Edges:',len(wet),'river barriers;',len(tags),'network edges;',len(gates),'explicit gates')
    for k,g in gates.items(): print(k,g['edge'],g['edge_alignment_m'],g['matches_network'])
    for k,g in gaps.items(): print(k,g['cell'],g['cell_elevation_m'],g['local_relief_m'])
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('geography',type=Path);p.add_argument('output',type=Path);p.add_argument('dems',type=Path,nargs='+')
    main(p.parse_args())
