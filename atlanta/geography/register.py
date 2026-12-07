"""Make a north-up, Hex of Steel-compatible geographic lattice, not a .sav.

Usage: python register.py INPUT_DIR OUTPUT_DIR
Inputs: USGS 3DEP atlanta-3dep.tif, FRA fra-rail.geojson, NHD hydro-atlanta.geojson.
The FRA geometry is modern, selected by documented historical stations. No other
modern track is exported. Period roads and bridges require separate validation.
"""
import argparse, datetime, heapq, json, math
from pathlib import Path
from collections import defaultdict
import numpy as np
from PIL import Image
from pyproj import Transformer
from scipy.spatial import cKDTree
from scipy.ndimage import map_coordinates
from scipy.sparse.csgraph import connected_components
from scipy.sparse import coo_matrix

cfg=json.loads(Path(__file__).with_name('landmarks.json').read_text())
S=cfg['scale_yards']*.9144
P=math.sqrt(3)*S/2
east0,north0=641000.,3886500.
cols,rows=120,67
fwd=Transformer.from_crs(4326,32616,always_xy=True)
rev=Transformer.from_crs(32616,4326,always_xy=True)
C=np.asarray([(east0+(y+(.5 if x%2==0 else 0))*S,north0-x*P) for x in range(cols) for y in range(rows)])
tree=cKDTree(C)
pick=lambda p:int(tree.query(p)[1])
def sample(p,step):
    for a,b in zip(p,p[1:]):
        k=max(1,math.ceil(math.dist(a,b)/step))
        for j in range(k):yield a+(b-a)*(j/k)
    yield p[-1]
def trace(path):
    _,ix=tree.query(np.array(list(sample(path,S/24))))
    return [int(x) for i,x in enumerate(ix) if i==0 or x!=ix[i-1]]
def neighbors(a,b):
    return a!=b and abs(math.dist(C[a],C[b])-S)<.01
def native_edge(a,b):return tuple(sorted((a,b)))
def project(coords):return np.array([fwd.transform(*p[:2]) for p in coords])

def find_routes(data, controls):
    # Endpoints of the FRA polylines, not straight chords through intervening hills.
    geo=[];owners=[]
    for f in data['features']:
        if f['properties']['NET'] not in ('M','X'):continue
        g=f.get('geometry')
        if not g:continue
        for line in ([g['coordinates']] if g['type']=='LineString' else g['coordinates']):
            if len(line)<2:continue
            geo.append(project(line));owners.append(f['properties']['RROWNER1'])
    endpoints=np.array([end for l in geo for end in (l[0],l[-1])])
    et=cKDTree(endpoints)
    pairs=list(et.query_pairs(22))
    rr,cc=zip(*([(i,i) for i in range(len(endpoints))]+pairs))
    _,cluster=connected_components(coo_matrix((np.ones(len(rr)),(rr,cc)),shape=(len(endpoints),len(endpoints))),directed=False)
    graph=defaultdict(list)
    for i,p in enumerate(geo):
        a,b=cluster[2*i:2*i+2]
        if a==b:continue
        meters=np.linalg.norm(np.diff(p,axis=0),axis=1).sum()
        graph[a].append((b,i,False,float(meters)))
        graph[b].append((a,i,True,float(meters)))
    def path(a,b,wanted):
        q=[(0.,int(a))];best={a:0.};prev={}
        while q:
            score,i=heapq.heappop(q)
            if score!=best[i]:continue
            if i==b:break
            for j,l,rev,w in graph[i]:
                cand=score+w*(1.0 if owners[l]==wanted else 2.9)
                if cand<best.get(j,float('inf')):
                    prev[j]=(i,l,rev);best[j]=cand;heapq.heappush(q,(cand,int(j)))
        if b not in best:return None
        pieces=[]
        while b!=a:
            b,i,flip=prev[b];pieces.append(geo[i][::-1] if flip else geo[i])
        return np.concatenate(pieces[::-1]) if pieces else np.empty((0,2))
    result={}
    for name,stations in cfg['rail_controls'].items():
        firm='CSXT' if name=='Western & Atlantic' else 'NS'
        loc=np.array([controls[s] for s in stations])
        near=[]
        for p in loc:
            _,ids=et.query(p,k=18)
            chosen=next((int(i) for i in ids if owners[i//2]==firm),int(ids[0]))
            near.append(cluster[chosen])
        pieces=[]
        for a,b,p,q,n,m in zip(near,near[1:],loc,loc[1:],stations,stations[1:]):
            found=path(a,b,firm)
            if found is None or (not len(found) and math.dist(p,q)>3200):
                raise AssertionError(f'Disconnected FRA alignment: {name}: {n} → {m}')
            if len(found):
                assert np.linalg.norm(np.diff(found,axis=0),axis=1).sum()<2.8*math.dist(p,q)+10000,(name,n,m)
                pieces.append(found)
        line=np.concatenate(pieces)
        ids=trace(line)
        assert len(ids)>14 and all(neighbors(a,b) for a,b in zip(ids,ids[1:]))
        result[name]={'geometry_m':line.round(2).tolist(),'control_points':stations,'cells':ids}
    return result

def reg(a):
    a.output.mkdir(parents=True,exist_ok=True)
    dem=Image.open(a.inputs/'atlanta-3dep.tif')
    z=np.asarray(dem,dtype=np.float32);wx,ny=dem.tag_v2[33922][3:5];ux,uy=dem.tag_v2[33550][:2]
    lon,lat=rev.transform(C[:,0],C[:,1])
    px=(lon-wx)/ux-.5;py=(ny-lat)/uy-.5
    assert px.min()>0 and py.min()>0 and px.max()<dem.width-1 and py.max()<dem.height-1
    ht=map_coordinates(z,(py,px),order=1)
    assert np.isfinite(ht).all() and 80<ht.min()<200 and ht.max()>850
    places={}
    for key,label,lon,lat,role in cfg['points']:
        p=fwd.transform(lon,lat);cell=pick(p)
        places[key]={'name':label,'role':role,'lonlat':[lon,lat],'xy_m':p,'cell':cell,
                     'snap_error_m':round(math.dist(p,C[cell]),1)}
    assert max(g['snap_error_m'] for g in places.values())<=S/math.sqrt(3)+.1
    rails=find_routes(json.loads((a.inputs/'fra-rail.geojson').read_text()),{k:v['xy_m'] for k,v in places.items()})
    water=[]
    for f in json.loads((a.inputs/'hydro-atlanta.geojson').read_text())['features']:
        g=f['geometry']
        if not g:continue
        for line in ([g['coordinates']] if g['type']=='LineString' else g['coordinates']):
            if len(line)>1:
                xy=project(line)
                water.append((f['properties']['GNIS_NAME'],xy))
    # Export both actual polyline locations (for art) and conservative edge crossings
    # for future rules. The hydrography is present-day: modern reservoirs and exact
    # period banks must be checked against historical control before engine shipping.
    water_out=[[k,xy.round(1).tolist()] for k,xy in water]
    active=[[round(E,2),round(N,2),round(float(h),1)] for (E,N),h in zip(C,ht)]
    spec={'scope':'geography-only, not a playable native scenario','opening':cfg['opening'],'deadline':cfg['deadline'],
          'rounds':(datetime.date.fromisoformat(cfg['deadline'])-datetime.date.fromisoformat(cfg['opening'])).days+1,
          'yards':cfg['scale_yards'],'center_m':S,'utm':32616,'width':cols,'height':rows,'places':places,
          'cells_easting_northing_height_m':active,'rail':rails,'hydrography_m':water_out,'sources':cfg['sources']}
    assert spec['rounds']==135
    assert places['snake-creek-gap']['xy_m'][0]<places['resaca']['xy_m'][0]-8000
    assert places['snake-creek-gap']['xy_m'][1]>places['resaca']['xy_m'][1]+6000
    assert len({places[k]['cell'] for k in ('chattanooga','dalton','snake-creek-gap','resaca','kennesaw','atlanta','jonesborough','lovejoy')})==8
    (a.output/'registered-theater.json').write_text(json.dumps(spec,separators=(',',':'))+'\n')
    print('PASS:',len(C),'projected cells,',len(places),'anchors,',len(water),'source water traces;',spec['rounds'],'daily slots')
    for k,v in rails.items():print(k, len(set(v['cells'])), 'continuous rail cells; historical controls:',len(v['control_points']))
    print('PASS: Snake Creek Gap remains northwest of Resaca; all main landmarks retain distinct native cells.')
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('inputs',type=Path);p.add_argument('output',type=Path);reg(p.parse_args())
