"""Project the original Atlanta atlas's roads and rail centerlines, retaining their shared sockets."""
import json,math,sys
from collections import defaultdict
from pathlib import Path
import numpy as np

def dense(points):
    out=[]
    for a,b in zip(points,points[1:]):
        count=max(1,math.ceil(math.dist(a,b)/5))
        out.extend(((a[0]+(b[0]-a[0])*i/count,a[1]+(b[1]-a[1])*i/count)
                    for i in range(count)))
    return out+points[-1:]

def routes(edges,references):
    from scipy.spatial import cKDTree
    refs=cKDTree([p for path in references for p in dense(path)]) if references else None
    links=defaultdict(set); pending=set()
    def key(a,b):return tuple(sorted((a,b)))
    for a,b in edges:
        links[a].add(b);links[b].add(a);pending.add(key(a,b))
    def socket(a,b):
        a,b=np.array(a),np.array(b);m=(a+b)/2;dv=(b-a)/np.linalg.norm(b-a)
        tangent=np.array([-dv[1],dv[0]])
        half=math.dist(a,b)/(2*math.sqrt(3))
        if refs is not None:
            slots=range(-25,26)
            points=np.array([m+tangent*(half*.92*k/25) for k in slots])
            distances=refs.query(points)[0]+np.abs(np.array(list(slots)))*.07
            return points[distances.argmin()]
        return m
    def walk(a,b):
        p=[a]
        while key(a,b) in pending:
            pending.remove(key(a,b));p.append(b)
            left=sorted(links[b]-{a})
            if len(links[b])!=2 or not left:break
            a,b=b,left[0]
        pins=[socket(u,v) for u,v in zip(p,p[1:])]
        nice=[p[0]]
        for i,u in enumerate(p[1:-1]):
            enter,leave=pins[i:i+2]; control=np.array(u)
            if refs is not None:
                dist,j=refs.query((enter+leave)/2)
                if dist<26:control=.18*control+.82*refs.data[j]
            nice.append(tuple(enter))
            nice.extend(tuple((1-t)**2*enter+2*t*(1-t)*control+t*t*leave)
                        for t in (.16,.32,.5,.68,.84))
        nice.extend((tuple(pins[-1]),p[-1]))
        return nice
    paths=[]
    for a in sorted(links):
        if len(links[a])!=2:
            for b in sorted(links[a]):
                if key(a,b) in pending:paths.append(walk(a,b))
    while pending:paths.append(walk(*min(pending)))
    return paths
board,corridors,layout,rail,wagon,river_line,out=map(Path,sys.argv[1:])
rows=json.loads(board.read_text())[0]['rows'];geo=json.loads(corridors.read_text());ss=json.loads(layout.read_text())
e,n=ss['origin']; scale=ss['metres_per_pixel']
point=lambda xy:((xy[0]-e)/scale,(n-xy[1])/scale)
def centre(i):
    x,y=divmod(i,67)
    return 224+110*(y+(.5 if x%2==0 else 0)),224+110*math.sqrt(.75)*x
refs=lambda a:[list(map(point,k['geometry_m'])) for k in a.values()]
rr=[tuple(map(int,s.split('|')[1:])) for s in rail.read_text().splitlines() if s.startswith('edge|')]
assert all(rows[i]['rail'] and rows[j]['rail'] for i,j in rr)
ax=[(i,j) for i,j,types,*rest in geo['network_edges'] if 'road' in types and
    all(rows[p]['type']=='Road' or rows[p]['bridge'] for p in (i,j))]
w=json.loads(wagon.read_text())['wagon']['approach']
ax.extend(zip(w,w[1:]))
# The native River Line scenario extended the older geographic road layer.
# Join by cell ID; the named fortified Hill remains a Hill in the game.
overlay=json.loads(river_line.read_text())
ferries={int(x) for x in overlay['crossings']}
dry=set()
stubs={}
approaches=set()
for item in overlay['corridors']:
 for i,j in zip(item['cells'],item['cells'][1:]):
    assert j in rows[i]['links'] and i in rows[j]['links'],(item['name'],i,j)
    if i in ferries or j in ferries:
        site,bank=(i,j) if i in ferries else (j,i)
        assert rows[site]['bridge'] and rows[bank]['type']=='Road'
        approaches.add((site,bank))
    else:
        assert all(rows[k]['type']=='Road' or k in overlay['preserve'] for k in (i,j)),(i,j)
        dry.add(tuple(sorted((i,j))))
gap=list(zip(overlay['paintOnly'],overlay['paintOnly'][1:]))
assert all(j in rows[i]['links'] and i in rows[j]['links'] for i,j in gap)
assert [rows[i]['type'] for i in overlay['paintOnly']]==['Road','Hill','Road']
# The survey tags the rail bridge with the road as well. At campaign
# scale, painting both approaches as wagon roads closes a fictitious loop
# beside the depot. The wagon road takes 2571, not the railroad cell 2505.
resaca_spurs={(2437,2505),(2504,2505)}
ax=sorted({tuple(sorted(e)) for e in [*ax,*dry,*gap]}-resaca_spurs)
# The ferry road legs stop short of the deck, independent of river ink.
# The existing crossing-state painter closes the gap only in its open plate.
stops=[]
for site,bank in sorted(approaches):
    a,b=map(np.asarray,(centre(site),centre(bank)))
    u=(b-a)/np.linalg.norm(b-a)
    stops.append([tuple(b),tuple(a+31.0*u)])

def produce(edges,refs):
    return routes([[centre(i),centre(j)] for i,j in edges],refs)
full={'rail':produce(rr,refs(geo['rail'])+[list(map(point,geo['historic_rail_reconstruction_m']))]),
      'road':produce(ax,refs(geo['roads'])+[list(map(centre,w))])+stops,
      'road_edge_ids':ax,'ferry_approaches':sorted(approaches)}
out.write_text(json.dumps(full,separators=(',',':'))+'\n')
print(f"{len(full['rail'])} registered rail paths, {len(full['road'])} registered road paths.")
