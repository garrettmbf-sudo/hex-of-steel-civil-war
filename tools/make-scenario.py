"""Compile our tactical data into checked inputs; no Workshop maps or code read."""
import csv, json, math, sys
from pathlib import Path
from collections import Counter
root=Path(__file__).resolve().parents[1]
board=json.loads((Path(sys.argv[1])/'board.json').read_text())
work=root/'Chickamauga-Editor-Workbook'
read=lambda f:list(csv.DictReader((work/f).open()))
cells={h['id']:dict(h) for h in board['hexes']}
units=read('Placement.csv')
goals=read('Objectives.csv')
for r in units:
    r['Turn']=max(1,(int(r['SourceRound'] or 0)+1)//2)
for h in cells.values():
    x,y=h['x'],h['y']; q,r=h['q'],h['r']
    # Source rows are point-top and stagger a half column on odd rows.
    h['Y']=round(x/(math.sqrt(3)*board['R'])-(r%2)*.5)
    h['X']=r-1
    h['Name']='Forest' if h['t']=='woods' else 'Plain'
    h['Bridge']=False
assert len({(h['X'],h['Y']) for h in cells.values()})==len(cells) and min(h['Y'] for h in cells.values())>=0
objective_cells={g['Hex'] for g in goals}
opening_cells={u['Hex'] for u in units if u['State']=='Opening'}
reserved=opening_cells|objective_cells
bridges={}
for a,b,n in board['crossingEdges']:
    choice=next((k for k in sorted((a,b),key=lambda k:k not in objective_cells) if k not in opening_cells and k not in bridges),None)
    assert choice,(n,a,b)
    bridges[choice]=n
for a,b in board['bankEdges']:
    if a in bridges or b in bridges:continue
    if cells[a]['Name']=='River' or cells[b]['Name']=='River':continue
    # To translate a bank edge into whole-hex river, choose an unoccupied
    # endpoint. Exceptions are counted in the generated audit, not hidden.
    p=next((k for k in (a,b) if k not in reserved),None)
    if p is None:p=next((k for k in (b,a) if k not in objective_cells),None)
    if p:cells[p]['Name']='River'
for k in bridges:cells[k].update(Name='River',Bridge=True)
dry=lambda h:h['Name']!='River'
def ds(a,b):return (a['x']-b['x'])**2+(a['y']-b['y'])**2
def seg_dist(x,y,a,b):
    u,v=b[0]-a[0],b[1]-a[1]
    s=max(0,min(1,((x-a[0])*u+(y-a[1])*v)/(u*u+v*v)))
    return math.hypot(x-(a[0]+s*u),y-(a[1]+s*v))
road=[(a,b) for points in board['roads'] for a,b in zip(points,points[1:])]
opening=[u for u in units if u['State']=='Opening']
for h in cells.values():
    if dry(h) and min(seg_dist(h['x'],h['y'],a,b) for a,b in road)<=board['R']*.58:h['Name']='Road'
    h['Owner']=min(opening,key=lambda u:ds(h,cells[u['Hex']]))['Country']
for g in goals:
    h=cells[g['Hex']]; h['Owner']=g['Owner'];h['Label']=g['Name'];h['Weight']=int(g['ExistingScenarioWeight'])
occupied={u['Hex'] for u in opening if dry(cells[u['Hex']])}
seams={frozenset((a,b)) for a,b in board['bankEdges']}
relocations={}
for u in opening:
    orig=u['Hex']; h=cells[orig]
    if dry(h):u['NativeHex']=orig;continue
    def adjacent(c):
        dq=c['q']-h['q']; dr=c['r']-h['r']
        return abs(dq)+abs(dr)+abs(dq+dr)==2
    candidates=[c for c in cells.values() if adjacent(c) and dry(c) and c['id'] not in occupied and
                c['id'] not in objective_cells and c['Owner']==u['Country'] and frozenset((orig,c['id'])) not in seams]
    assert candidates,'No same-bank adjacent square for '+u['Unit']
    fallback=min(candidates,key=lambda c:(ds(h,c),c['id']))
    u['NativeHex']=fallback['id'];occupied.add(fallback['id'])
    relocations[u['Unit']]=[orig,fallback['id']]
cmd=[u for u in units if 'HQ ' in u['Unit']]
for u in cmd:
    h=cells[u['Hex']]
    candidates=[x for x in cells.values() if dry(x) and x['id'] not in occupied and x['Owner']==u['Country'] and 'Label' not in x]
    target=min(candidates,key=lambda x:ds(h,x))
    u['NativeHex']=target['id'];occupied.add(target['id'])
claimed=set(occupied)
for u in (u for u in units if u['State']=='Scheduled'):
    h=cells[u['Hex']]
    candidates=[x for x in cells.values() if dry(x) and x['id'] not in claimed and x['Owner']==u['Country'] and 'Label' not in x]
    target=min(candidates,key=lambda x:ds(h,x))
    u['NativeHex']=target['id'];claimed.add(target['id'])
unmapped=[(a,b) for a,b in board['bankEdges'] if cells[a]['Name']!='River' and cells[b]['Name']!='River']
doc={'Cells':list(cells.values()),'Units':units,'BridgeTiles':bridges,'BankEdgeExceptions':unmapped,'NativeOpeningRelocations':relocations,
     'Columns':max(x['X'] for x in cells.values())+1,'Rows':max(x['Y'] for x in cells.values())+1}
(root/'tools/Data/Chickamauga.json').write_text(json.dumps(doc,ensure_ascii=False,separators=(',',':'))+'\n')
print('Native grid',doc['Columns'],doc['Rows'],'source tiles',len(cells),'tiles',Counter(h['Name'] for h in cells.values()),'units',len(units),'HQ',len(cmd),'uncovered river edges',len(unmapped),bridges,'one-hex moves',relocations)
