"""Exact rectangular crop of the registered source board; never resample terrain."""
from collections import deque
import json
from pathlib import Path
X,Y,W,H=16,9,16,19
STEPS=((1,0),(1,-1),(0,-1),(-1,0),(-1,1),(0,1))
def crop(plan,source):
    assert (plan["Columns"],plan["Rows"])==(35,30) and X%2==0
    plan["Cells"]=[c for c in plan["Cells"] if X<=c["X"]<X+W and Y<=c["Y"]<Y+H]
    plan["Columns"],plan["Rows"]=W,H
    cells={c["id"]:c for c in plan["Cells"]}
    assert len(cells)==W*H==304
    for c in cells.values():
        c["SourceX"],c["SourceY"]=c["X"],c["Y"]
        # Keep original axial identity, all elevations and terrain artwork intact.
        c["X"]-=X;c["Y"]-=Y
    assert {(c["X"],c["Y"]) for c in cells.values()}=={(x,y) for x in range(W) for y in range(H)}
    def adj(c):
        return [cells[f'{c["q"]+dq}:{c["r"]+dr}'] for dq,dr in STEPS if f'{c["q"]+dq}:{c["r"]+dr}' in cells]
    def axial(c):
        x,y=c["X"],c["Y"]
        return x,y-(x+(x&1))//2
    def dist(a,b):
        x,y=axial(a);p,q=axial(b);dx=x-p;dy=y-q
        return max(abs(dx),abs(dy),abs(dx+dy))
    assert sum(len(adj(c)) for c in cells.values())==1686
    assert all(dist(c,n)==1 for c in cells.values() for n in adj(c))
    # Confirm the native grid has no extra edges not represented by source geometry.
    pos={(c["X"],c["Y"]):c for c in cells.values()}
    for c in cells.values():
        x,y=c["X"],c["Y"]
        offsets=((0,-1),(1,-(x&1)),(1,1-(x&1)),(0,1),(-1,1-(x&1)),(-1,-(x&1)))
        assert {n["id"] for n in adj(c)}=={pos[x+dx,y+dy]["id"] for dx,dy in offsets if (x+dx,y+dy) in pos}
    def path(start,end,owner=None):
        q=deque([(start,0)]);seen={start}
        while q:
            a,n=q.popleft()
            if a==end:return n
            for b in adj(cells[a]):
                if b["id"] not in seen and (b["Name"]!="River" or b["Bridge"]) and (owner is None or b["Owner"]==owner):
                    seen.add(b["id"]);q.append((b["id"],n+1))
    assert sum(c["Bridge"] for c in cells.values())==1
    assert len(plan["Units"])==10
    for u in source["units"]:
        c=cells[u["hex"]]
        assert [c["X"],c["Y"]]==u["native"]
        assert path(u["hex"],"3:23")==u["dryHexPathToField"]
        depot="0:23" if c["Owner"]=="ANA Union" else "10:25"
        assert path(u["hex"],depot,c["Owner"])==u["friendlyDryPathToDepot"]
    return plan
