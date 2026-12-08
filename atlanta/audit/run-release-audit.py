"""Reproduce the release-stack visual and two-scenario map audit."""
import csv
import hashlib
import json
import math
from collections import Counter, deque
from pathlib import Path
import runpy
import sys
from zipfile import ZipFile

root=Path(__file__).resolve().parents[2]
a=root/'atlanta'
out=Path(sys.argv[1]).resolve()
out.mkdir(parents=True,exist_ok=True)
candidate=Path(sys.argv[2]).resolve() if len(sys.argv)>2 else None
registration=Path(sys.argv[3]).resolve() if len(sys.argv)>3 else a/'art/campaign-atlas/route-repair-registration.json'
dist=a/'dist'
core=dist/'Atlanta-0.6.24-Southwest-Boundary.zip'
patterns=['Campaign-Atlas-*-of-5','Road-Continuity-Update-*-of-2',
          'Resaca-Road-Fix','Route-Repairs-*-of-2','Continuity-Audit-Fix']
packs=[p for pattern in patterns for p in sorted(dist.glob(f'Atlanta-0.6.25-{pattern}.zip'))]
assert len(packs)==11
audit=a/'audit'
geo=a/'geography'
manifest=json.loads((audit/'continuity-archive-blobs.json').read_text())
if candidate:
    raw=candidate.read_bytes()
    manifest[candidate.name]=hashlib.sha1(f'blob {len(raw)}\0'.encode()+raw).hexdigest()
    packs.append(candidate)
manifest_file=out/'exact-stack.json'
manifest_file.write_text(json.dumps({p.name:{'git_blob':manifest[p.name],
                                          'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}
                                      for p in [core,*packs]},indent=2)+'\n')
blob_file=out/'blob-verification.json'
blob_file.write_text(json.dumps(manifest))
sys.path.insert(0,str(root/'tools'))
sys.argv=[str(audit/'audit-atlas-continuity.py'),str(core),
          str(registration),
          str(a/'arrivals/Runtime/arrivals.txt'),str(geo/'registered-theater.json'),
          str(a/'ground/Resaca-Atlas-Layout.json'),str(a/'waterways/registered-water.json'),
          str(out),str(blob_file),*map(str,packs)]
g=runpy.run_path(sys.argv[0])
tiles,bridges=g['tiles'],g['bridge']
roads,railroads=g['road'],g['rail']
playable={i for i,t in enumerate(tiles) if t['Name']!='Outside Campaign Area'}
blocked={i for i in playable if tiles[i]['Type']=='River'}
wet=blocked|set(bridges)|{5148}

refs=json.loads((geo/'registered-corridors.json').read_text())
source_by={name:{tuple(sorted((i,j))) for i,j,labels in refs['river_edges'] if name in labels}
           for name in {n for _,_,labels in refs['river_edges'] for n in labels}}
source_names={i:sorted(n for n, edges in source_by.items() if any(i in e for e in edges)) for i in wet}
def neighbors(i):
    x,y=divmod(i,67)
    offset=1 if x%2==0 else -1
    pairs=[(x,y+1),(x+1,y),(x+1,y+offset),
           (x,y-1),(x-1,y),(x-1,y+offset)]
    return [u*67+v if 0<=u<120 and 0<=v<67 else -1 for u,v in pairs]

def flood(start,end,allowed,max_steps=None):
    q=deque([(start,[start])])
    seen={start}
    while q:
        node,path=q.popleft()
        if node==end:
            return path
        if max_steps and len(path)>max_steps:
            continue
        for j in neighbors(node):
            if j in allowed and j not in seen:
                q.append((j,path+[j]))
                seen.add(j)
    return []

# Fully close the authored crossings and scan each registered geography
# edge. A dry pair is an exception; this does not equate a modern GIS line
# with exact historical ground truth.
dry=playable-wet
leaks=[]
for name,edges in sorted(source_by.items()):
    for i,j in sorted(edges):
        if i in dry and j in dry:
            leaks.append((name,i,j))
def write(fname,header,rows):
    with (out/fname).open('w',newline='') as f:
        w=csv.writer(f)
        w.writerow(header)
        w.writerows(rows)
write('river-edge-screen.csv',('river','hex a','hex b','grid result','historical result','in-game result'),
      [(n,i,j,'dry on both sides of registered river edge','review generalized trace','pending') for n,i,j in leaks])
print('Dry pairs on registered hydro edges:',Counter(n for n,_,_ in leaks))

# Actual shared-edge connectivity, with crossing sites included as channel
# cells even when their movement class is Plain.
def components(subset, adjacent):
    remaining=set(subset)
    parts=[]
    while remaining:
        seed=min(remaining)
        remaining.remove(seed)
        part={seed}
        q=[seed]
        while q:
            for j in adjacent(q.pop()):
                if j in remaining:
                    remaining.remove(j)
                    part.add(j)
                    q.append(j)
        parts.append(sorted(part))
    return sorted(parts,key=lambda s:(-len(s),s[0]))
parts=components(wet,neighbors)
parts_by={i:(k,len(p)) for k,p in enumerate(parts,1) for i in p}
print('Shared-edge water components:',[len(p) for p in parts])
def across(i):
    # Actual rays through opposite faces, as measured in projected space.
    p=g['pos'](i)
    ns=[j for j in neighbors(i) if j!=-1]
    return [(j,k) for j in ns for k in ns if j<k and math.dist(g['pos'](j)+g['pos'](k),2*p)<.001]
river_rows=[]
marked=set(g['G'].get('river_movement_markers',()))
assert marked<=blocked
def wave_seen(x,y):
    rgb=g['base'][y-9:y+10,x-14:x+15].astype('int16')
    r,green,b=rgb.transpose(2,0,1)
    blue=(r<80)&(green>92)&(b>108)&(b>green+6)
    return all(blue[part].sum()>22 for part in (slice(1,10),slice(10,18)))

for i in sorted(blocked):
    x,y=map(round,g['pos'](i))
    patch=g['ink']('water',g['base'][y-28:y+29,x-28:x+29])
    opposed=any(j in dry and k in dry for j,k in across(i))
    if i in marked:
        assert wave_seen(x,y),(i,'river movement symbol absent from composed art')
    river_rows.append((i,'; '.join(source_names[i]),*parts_by[i],int(patch.sum()),
                       sum(j in wet for j in neighbors(i)),opposed,
                       'movement symbol verified' if i in marked else 'inspect visual' if patch.sum()<48 else 'channel color present',
                       'one-cell dry-to-dry probe' if opposed else 'review bend, edge or width',
                       'pending'))
write('river-grid-visual.csv',('hex','source reach','wet component','component size','central water pixels',
      'shared wet edges','opposed dry banks','visual result','grid result','in-game result'),river_rows)
print('Verified river movement symbols:',len(marked))
print('River central water flags:',sum(row[7]=='inspect visual' for row in river_rows),
      'opposed dry bank heuristic:',sum(row[6] for row in river_rows))

# The quick opposite-face probe is only sufficient. Inspect each flagged
# cell using the ordered ring and re-run the registered-edge closure
# check with that single cell hypothetically opened.
width_rows=[]
for row in river_rows:
    i,names,_,_,pixels,_,opposed,visual,_,_=row
    if opposed:
        continue
    ring=neighbors(i)
    classes=['dry' if n in dry else 'wet' if n in wet else 'off-map' for n in ring]
    sectors=sum(v=='dry' and classes[j-1]!='dry' for j,v in enumerate(classes))
    opened=dry|{i}
    newly_dry=[f'{name}:{j if a==i else a}' for name,edges in sorted(source_by.items())
               for a,j in sorted(edges) if i in (a,j) and a in opened and j in opened]
    remaining=wet-{i}
    splits=len(components(remaining,neighbors))>len(parts)
    if 'off-map' in classes:
        finding='board-edge termination'
    elif sectors>1:
        finding='multiple dry sectors at bend or junction'
    else:
        finding='wet cluster with one adjacent dry sector'
    # This hypothetical does not justify opening a cell with visible
    # channel art. A safe cut still needs a replacement bank trace.
    action='retain: registered edge would open' if newly_dry else (
        'retain: wet component would split' if splits else 'retain: water artwork crosses this cell')
    width_rows.append((i,names,' '.join(f'{n}:{v}' for n,v in zip(ring,classes)),
                       sectors,'; '.join(newly_dry),splits,pixels,visual,finding,action))
write('river-width-review.csv',('hex','channel','six faces clockwise','dry sectors',
      'river edges exposed if dry','breaks shared-edge water network','central water pixels',
      'visual result','local geometry','disposition'),width_rows)
print('Thirteen width flags:',[(r[0],r[8],r[9]) for r in width_rows])

cross=[]
for i,bridge in sorted(bridges.items()):
    u,v=bridge['banks']
    assert u in neighbors(i) and v in neighbors(i),(i,u,v)
    visible=next(row for row in g['rows'] if row[0]==i)
    closed=flood(u,v,dry,4)
    track_pair=all(tuple(sorted((i,j))) in set(railroads) for j in (u,v))
    cross.append((i,u,v,'closed' if tiles[i]['IsBridgeDestroyed'] else 'open',u in dry and v in dry,
                 ' '.join(map(str,closed)),track_pair,visible[3],visible[4],
                 'registered or operationally generalized','pending'))
cross.append((5148,5216,'','ford',True,'',False,'separate ford artwork','',
              'Digital Library of Georgia historic marker; native cost 4','pending'))
write('crossing-grid-visual.csv',('crossing','bank a','bank b','opening','dry adjacent banks','dry path within 4 moves with all sites closed',
      'rail approaches in registered graph','separate dry banks in art','candidate closed deck in art','source result','in-game result'),cross)
print('Crossing local dry detours:',[(x[0],x[5]) for x in cross if x[5]])
for label,edges in [('Road',roads),('Rail',railroads)]:
    adj={i:set() for i in {j for pair in edges for j in pair}}
    for u,v in edges:
        adj[u].add(v)
        adj[v].add(u)
    groups=components(adj,adj.__getitem__)
    rows=[(i,len(adj[i]),' '.join(map(str,sorted(adj[i]))),tiles[i]['CityName'] or '',
           'terminal / inspect' if len(adj[i])==1 else 'junction',
           'pending') for i in sorted(adj) if len(adj[i])!=2]
    write(f'{label.lower()}-network.csv',('hex','degree','links','city','grid result','in-game result'),rows)
    print(label,'components',[len(x) for x in groups],'independent cycles',len(edges)-len(adj)+len(groups))

# One review ledger, with separate columns for evidence and type of result.
from PIL import Image, ImageDraw, ImageFont
name_map={2505:'resaca-rail',2571:'resaca-wagon',2770:'lays-ferry',4315:'gillem',
          4457:'etowah-rail',4517:'milam',5546:'isoms',5613:'powers',
          5747:'paces',6014:'bolton-rail',5148:'shallow-ford'}
ledger=[]
for kind,i,j,pixel,x,y in g['joins']:
    matches=[k for k,r in refs['roads'].items()
             if tuple(sorted((i,j))) in {tuple(sorted(edge)) for edge in zip(r['cells'],r['cells'][1:])}]
    history='registered campaign rail; local alignment modeled' if kind=='Rail' else (
        ', '.join(matches)+'; local alignment modeled' if matches else 'local approach or junction; modeled')
    blocked_now=[k for k in (i,j) if k in bridges and tiles[k]['IsBridgeDestroyed']]
    grid='adjacent; opening bridge closed' if blocked_now else 'adjacent; registered route'
    ledger.append((kind,f'{i}–{j}',history,grid,pixel,'pending',
                   'continuity-review.jpg' if pixel=='inspect' else 'continuity-joins.csv'))
for i,j in g['ferries']:
    ledger.append(('Ferry approach',f'{i}–{j}','registered landing or modeled approach',
                   'adjacent; closure governs the deck','see crossing states','pending','bridge-states.jpg'))
for row in river_rows:
    i,source,_,_,_,_,_,vis,grid,_=row
    ledger.append(('River hex',i,source or 'modeled channel cell',grid,vis,'pending',
                   'river-exceptions.jpg' if vis=='inspect visual' or grid.startswith('review') else 'river-grid-visual.csv'))
for row in cross:
    i,u,v,state,bank,local,track,vis,closed,source,_=row
    history=refs['crossings'].get(name_map[i],{}).get('registration',source)
    if i==2571:
        history='separate historical wagon bridge; modeled landing and approach'
    grid=f'{state}; banks {u}/{v}; dry detour ≤4: {local or "none"}' if v else 'native ford, move cost 4'
    ledger.append(('Crossing',f'{i} {name_map[i]}',history,grid,
                   f'{vis} separate dry components; closed deck detected: {bool(closed)}' if v else vis,
                   'pending','Etowah-States.jpg' if i==4457 else 'bridge-states.jpg'))
write('review-ledger.csv',('feature','hex or join','historical source or model',
      'grid result','visual result','in-game result','evidence'),ledger)
font=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',n)
base=g['opening']
flags=[r for r in river_rows if r[7]=='inspect visual' or r[8].startswith('review')]
sheet=Image.new('RGB',(950,50+130*math.ceil(len(flags)/7)),'#252721')
draw=ImageDraw.Draw(sheet)
draw.text((12,10),'River hexes flagged for center visibility or width review',font=font(19),fill='#faf2db')
for k,row in enumerate(flags):
    x,y=map(round,g['pos'](row[0]))
    u,v=8+k%7*135,45+k//7*130
    reason='Visual + grid' if row[7]=='inspect visual' and row[8].startswith('review') else (
        'Visual' if row[7]=='inspect visual' else 'Grid')
    draw.text((u,v),f'{row[0]} · {reason}',font=font(13),fill='#faf2db')
    sheet.paste(base.crop((x-65,y-50,x+65,y+50)),(u,v+21))
    draw.ellipse((u+62,v+68,u+68,v+74),outline='#faf2db',width=1)
sheet.save(out/'river-exceptions.jpg',quality=91)
sheet=Image.new('RGB',(940,75+174*math.ceil((len(bridges)+1)/2)),'#252721')
draw=ImageDraw.Draw(sheet)
draw.text((12,10),'Crossing artwork at identical scale  /  open, closed, cut rail where applicable',font=font(19),fill='#faf2db')
for k,i in enumerate(sorted(bridges)):
    u,v=10+470*(k%2),53+174*(k//2)
    draw.text((u,v),f'{i} · {name_map[i]}',font=font(14),fill='#faf2db')
    for j,state in enumerate(('open','closed','untracked') if bridges[i]['rail'] else ('open','closed')):
        im=g['image'](i,state).resize((136,136),Image.Resampling.LANCZOS)
        sheet.paste(im,(u+145*j,v+21))
k=len(bridges)
u,v=10+470*(k%2),53+174*(k//2)
draw.text((u,v),'5148 · Roswell Shallow Ford: atlas and native overlay',font=font(14),fill='#faf2db')
x,y=map(round,g['pos'](5148))
im=base.crop((x-66,y-66,x+66,y+66)).convert('RGBA')
from io import BytesIO
overlay=Image.open(BytesIO(g['stock_ford'])).convert('RGBA').transpose(Image.Transpose.ROTATE_270)
im.alpha_composite(overlay.resize(im.size,Image.Resampling.LANCZOS))
sheet.paste(im,(u,v+21))
sheet.save(out/'bridge-states.jpg',quality=91)
