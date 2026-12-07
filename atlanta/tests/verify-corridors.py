"""Inspect published geographic controls, reserve crossing states and close-zoom files."""
from pathlib import Path
from collections import deque, Counter
from PIL import Image
import json, math

root=Path(__file__).resolve().parent.parent
a=json.loads((root/'geography/registered-theater.json').read_text())
p=json.loads((root/'geography/registered-corridors.json').read_text())
xy=[i[:2] for i in a['cells_easting_northing_height_m']]
d=a['center_m']
assert len(xy)==len(p['terrain'])==8040 and d==1828.8
assert max(r[1] for r in p['terrain'])>200 and min(r[2] for r in p['terrain'])<=31
r=p['crossings']; edges={tuple(e[:2]):e[2] for e in p['river_edges']}
network={tuple(e[:2]):e[2:] for e in p['network_edges']}
for u,v in [*edges,*network]:
    assert abs(math.dist(xy[u],xy[v])-d)<.03
assert len({tuple(x['edge']) for x in r.values()})==len(r)
assert len(r)==9 and len(p['roads'])==10
for key,g in r.items():
    assert edges[tuple(g['edge'])]==[g['river']]
    assert 0<=g['edge_alignment_m']<1056
    assert (g['type']=='rail_bridge')==('rail' in g['allowed'])
for e,(kinds,rivers,gates) in network.items():
    assert rivers==edges.get(e,[])
    if rivers:assert any(set(r[key]['allowed'])&set(kinds) for key in gates)
for key in ('lays-ferry','paces'): assert r[key]['opening']=='requires_engineering'
for key in ('shallow-ford','island'): assert r[key]['opening']=='conditional_water_level'
for key in ('resaca-rail','etowah-rail','bolton-rail','gillem','milam'):
    assert r[key]['opening']=='intact'
    assert r[key]['matches_network']
for k in ('mill-creek-gap','dug-gap','snake-creek-gap','allatoona'):
    assert p['gaps'][k]['cell']==a['places'][k]['cell']
assert len({v['cell'] for v in p['gaps'].values()})==4
assert p['gaps']['dug-gap']['local_relief_m']>180 and p['gaps']['snake-creek-gap']['local_relief_m']>100
wa=p['rail']['Western & Atlantic']['cells']
mac=p['rail']['Macon & Western']['cells']
atl=a['places']['atlanta']['cell']
assert atl in wa and 6352 in wa and 6352 in mac
assert abs(math.dist(xy[6352],xy[atl])-d)<.03
def connected(u,v,mode,closed=None,extras=False):
    adj={}
    for e,(modes,wet,gates) in network.items():
        if mode not in modes:continue
        if wet and not any(k!=closed and mode in r[k]['allowed'] and (r[k]['opening']=='intact' or extras) for k in gates):continue
        h,k=e
        adj.setdefault(h,set()).add(k);adj.setdefault(k,set()).add(h)
    q=deque([u]);seen={u}
    while q:
        h=q.popleft()
        if h==v:return True
        for t in adj.get(h,()):
            if t not in seen:seen.add(t);q.append(t)
    return False
assert connected(wa[0],mac[-1],'rail')
for tag in ('resaca-rail','etowah-rail','bolton-rail'):
    assert not connected(wa[0],mac[-1],'rail',tag), tag
    assert not connected(*r[tag]['edge'],'road')
milam=p['roads']['milam-road']['cells']; assert connected(milam[0],milam[-1],'road')
assert not connected(milam[0],milam[-1],'road','milam')
island=p['roads']['island-road']['cells']
assert not connected(island[0],island[-1],'road')
assert connected(island[0],island[-1],'road',extras=True)
for road in p['roads'].values():
    for u,v in zip(road['cells'],road['cells'][1:]):
        assert 'road' in network[tuple(sorted((u,v)))][0]
for name,w,h in [
  ('Dalton and Rocky Face',2105,1998), ('Snake Creek and Resaca',1624,1635),
  ('Etowah and Allatoona',1864,1665), ('Chattahoochee and Atlanta',1824,1635)
]:
    im=Image.open(root/'previews'/f'Atlanta - {name} close.jpg')
    assert im.size==(w,h), (name,im.size)
    im.verify()
print(f'PASS: {len(p["roads"])} road corridors, four gap controls, {len(network)} network and {len(edges)} river-intersecting edges.')
print('PASS: three rail bridges are each required; Milam has no bypass; Island Ford does not open before its condition; ferry sites are not bridges.')
print('PASS: four native-size close-zoom map files, 122–152 px per hex, 8,040 cells with relief samples.')
print('Scope: survey and route-graph checks. No Hex of Steel gameplay or Steam rendering test.')
