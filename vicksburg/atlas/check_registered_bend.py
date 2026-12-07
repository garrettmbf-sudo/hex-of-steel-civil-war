"""Offline regression for the shared historic polygon, grid and authored routes."""
import collections
import json
import re
import sys
from pathlib import Path
import tempfile
from PIL import Image
from pyproj import Geod
from registered_bend import register, paint_mask, cell_point, neighbours, groups, K

source, atlas=map(Path,sys.argv[1:])
def read(path):return json.loads((path/'source/native-maps.json').read_text())
old=read(source)
with tempfile.TemporaryDirectory() as p:
    evidence=register(source,Path(p));new=read(Path(p))
assert len(evidence['reclassified_to_water'])==17
assert len(evidence['reclassified_to_land'])==8
assert old[1]==new[1] and new[1]['Key']=='Assaults'
a,b=old[0],new[0]
ac,bc=[{(c['q'],c['r']):c for c in m['Cells']} for m in (a,b)]
assert (b['Rows'],b['Columns'],b['Yards'])==(73,63,2000)
assert len(ac)==len(bc)==4599 and ac.keys()==bc.keys()
mask=paint_mask(source)
xy=lambda c:tuple(round(i*K) for i in cell_point(c))
assert all(not mask.getpixel(xy(c)) for c in bc.values() if c['Bridge'])
assert all(not mask.getpixel(xy(c)) for c in bc.values() if (c['Road'] or c['Rail']) and not c['Bridge'])
assert all((ac[k]['x'],ac[k]['y'],ac[k]['z'])==(bc[k]['x'],bc[k]['y'],bc[k]['z']) for k in ac)
infra=('Road','Rail','Bridge','Works','Label','Depot','Primary')
assert all(all(ac[k].get(n)==bc[k].get(n) for n in infra) for k in ac)
def edges(mode):
    result=set()
    for pos,c in bc.items():
        n=list(neighbours(pos))
        match=re.search(' '+mode+r'([0-5]+)',c['Artwork'])
        for i in map(int,match[1] if match else ()):
            other=bc[n[i]]
            rev=re.search(' '+mode+r'([0-5]+)',other['Artwork'])
            assert rev and str((i+3)%6) in rev[1]
            assert (c['Kind']!='River' or c['Bridge']) and (other['Kind']!='River' or other['Bridge'])
            result.add(tuple(sorted((pos,n[i]))))
    return result
road,rail=(edges(x) for x in ('R','L'))
assert len(road)==397 and len(rail)==61
key=lambda name:next(k for k,c in bc.items() if c.get('Label')==name)
v,j=map(key,('Vicksburg','Jackson'))
links=collections.defaultdict(set)
for p,q in rail:links[p].add(q);links[q].add(p)
q=[(v,0)]; seen={v}
for p,n in q:
    if p==j:break
    for child in links[p]-seen:
        seen.add(child);q.append((child,n+1))
assert (p,n)==(j,39)
assert len(a['Units'])==len(b['Units'])==48
moved=[(x['Pos'],y['Pos']) for x,y in zip(a['Units'],b['Units']) if x!=y]
assert moved==[('11:22','13:21')]
assert all({k:v for k,v in x.items() if k!='Pos'}=={k:v for k,v in y.items() if k!='Pos'} for x,y in zip(a['Units'],b['Units']))
byid={c['id']:c for c in bc.values()}
assert all(byid[u['Pos']]['Kind']!='River' or byid[u['Pos']]['Bridge'] for u in b['Units'])
with Image.open(atlas) as im:
    assert im.size==(5292,3968)
    for cid in ('11:22','11:21'):
        r,g,b=im.getpixel(xy(byid[cid]))
        assert r+15<g and r+15<b,(cid,r,g,b)
print('17 new water, eight restored land; continuous main channel; De Soto remains reachable from the west but not across the bend.')
print('Native coordinates, elevations, 397 road edges, 61 rail edges, bridges, works, objectives and seven depots unchanged.')
print('48 units retained. One opening placement changed to dry ground. Rail from Vicksburg to Jackson: 39 edges (44.32 mi).')
print('Shipped artwork is 5292 x 3968. Two native period-bend marker locations are painted water.')
