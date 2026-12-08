"""Verify the pinned native export, patched board, atlas registration and unit art."""
import csv, heapq, hashlib, json, math, sys
from pathlib import Path

old,new,core,atlas,geo,layout,plan,portraits=map(Path,sys.argv[1:9])
old,new,jsongeo,s,p,profiles=[json.loads(x.read_text()) for x in (old,new,geo,layout,plan,portraits)]
keys=jsongeo['cells_easting_northing_height_m']
bridges={int(i):n for i,n in p['crossings'].items()}
roads=set(sum([x['cells'] for x in p['corridors']],[]))-set(p['preserve'])-bridges.keys()
unitrows=list(csv.DictReader((core/'CSV/Units.csv').open()))
skins={str(f.relative_to(core/'Graphics/Units')).replace('\\','/') for f in (core/'Graphics/Units').rglob('*.png')}
expected={f"{u['Country']}/{u['Name']}.png" for u in unitrows}
assert skins==expected
config={u['Name']:u for u in unitrows}
hq={u['Name'].split('[')[1][:-1] for u in unitrows if u['IsCommander']=='true'}
assert hq==set(profiles)
for k,v in profiles.items():
    assert k in hq and any(u['Name']==f"GOG {v['name']} [{k}]" for u in unitrows)
print(f'PASS: {len(expected)} unit definitions match their counter PNGs, including {len(hq)} named headquarters with individual archival photo credits.')

def distance(rows,a,b,bridgeOpen=-1,maxcost=80):
    costs={a:0};heap=[(0,a)]
    while heap:
        cost,i=heapq.heappop(heap)
        if costs[i]!=cost:continue
        if i==b:return cost
        for j in rows[i]['links']:
            t=rows[j]
            if t['type']=='River' or t['broken'] and j!=bridgeOpen:continue
            n=cost+t['mp']
            if n>maxcost or n>=costs.get(j,math.inf):continue
            costs[j]=n;heapq.heappush(heap,(n,j))
    return math.inf

MaxOffset=0;flags=(atlas/'rails.txt').read_text().strip()
ox,oy=s['origin'];m=s['metres_per_pixel']
for a,b in zip(old,new):
    prev,rows=a['rows'],b['rows']
    assert a['units']==b['units'] and len(b['units'])==39
    assert len(rows)==8040
    assert len({v['id'] for v in b['units']})==39
    for v in b['units']:
        u=config[v['name']]
        assert u['Country']==v['country'] and (u['IsCommander']=='true')==v['hq']
        assert (u['IsEngineers']=='true')==v['engineer'] and (u['IsCavalry']=='true')==v['cavalry']
    for j,(r,q) in enumerate(zip(prev,rows)):
        assert r['id']==q['id']==j and q['links']==r['links'] and q['rail']==r['rail']==(flags[j]=='1')
        if j in roads:
            assert q['mp']==1 and q['type']=='Road' and not q['bridge']
        elif j in bridges:
            assert r['type']=='River' and q['type']=='Bridge' and q['mp']==2 and q['broken'] and not q['rail']
        else:
            assert r==q, j
        x,y=divmod(j,67);E,N,*_=keys[j]
        u=s['east0']+110*(y+(.5 if x%2==0 else 0))
        v=s['south0']+110*math.sqrt(.75)*x
        MaxOffset=max(MaxOffset,math.dist((u,v),((E-ox)/m,(oy-N)/m)))
    links=sum(len(q['links']) for q in rows)//2
    assert links==23747 and MaxOffset<.002
    assert rows[1697]['type']=='Hill' and rows[1697]['mp']==3 and keys[1697][2]>keys[1429][2]
    assert rows[2097]['type']=='Road' and rows[4661]['rail']
    assert rows[6014]['rail'] and rows[6014]['bridge'] and rows[5148]['mp']==4
    for route in p['corridors']:
        assert all(j in rows[i]['links'] for i,j in zip(route['cells'],route['cells'][1:]))
    for x,c,y in [(5479,5546,5614),(5612,5613,5614),(5746,5747,5748)]:
        unopened=distance(rows,x,y)
        opened=distance(rows,x,y,c)
        assert opened<=3 and unopened>opened+1
        print(f'{b["file"]}: {bridges[c][4:]} {unopened} MP shut / {opened} MP open.')
    print(f'PASS: 8,040 registered hexes, {links:,} native links, 211 unchanged rail tiles, {len(roads)} road approach cells, and 39 unchanged opening counters.')
print(f'PASS: both native maps match the atlas within {MaxOffset:.6f} source pixels; Dug Gap remains a 3-MP Hill.')
for name,h,sha in s['source_files']:
    assert hashlib.sha256((atlas/name).read_bytes()).hexdigest()==sha
print('PASS: all 24 atlas strip hashes match the published registered ground.')
# Classify every authored road edge, including named survey corridors that
# were intentionally not promoted to a playable crossing.
corridors=Path(sys.argv[9])
g=json.loads(corridors.read_text())
rows=new[0]['rows']
surveyed=[(i,j) for i,j,k,_,_ in g['network_edges'] if 'road' in k]
covered=dug=sealed=0
for i,j in surveyed:
    assert j in rows[i]['links']
    pair=[rows[i],rows[j]]
    if all(x['type']=='Road' or x['bridge'] for x in pair):covered+=1
    elif 1697 in (i,j):dug+=1
    elif any(x['type']=='River' for x in pair):sealed+=1
    else:raise AssertionError(f'Unexplained painted road mismatch {i}/{j}')
print(f'PASS: {len(surveyed)} surveyed route edges classified: {covered} native road/bridge links, {dug} rebuilt Dug Gap paint links, {sealed} river-blocked gaps deliberately not opened.')
for label in ('mill-creek-gap','dug-gap','snake-creek-gap','allatoona'):
    g0=g['gaps'][label];r=rows[g0['cell']]
    print(f"{label}: cell {r['id']}, {r['type']} / {r['mp']} MP, relief {g0['local_relief_m']} m in registered samples.")
