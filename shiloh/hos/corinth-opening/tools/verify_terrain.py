from pathlib import Path
from PIL import Image
import json,csv,collections,math
ROOT=Path(__file__).resolve().parents[1];D=json.loads((ROOT/'data/terrain.json').read_text());MOD=ROOT/'candidate/ANA-Shiloh-Corinth'
cells={(c['x'],c['y']):c for c in D['cells']}; cols,rows=D['columns'],D['rows']
def nb(k):
 x,y=k
 return [(x+a,y+b) for a,b in [(0,1),(1,1 if x%2==0 else 0),(1,0 if x%2==0 else -1),(0,-1),(-1,0 if x%2==0 else -1),(-1,1 if x%2==0 else 0)] if (x+a,y+b) in cells]
def nearest(lon,lat):return min(cells,key=lambda k:(cells[k]['lon']-lon)**2*math.cos(math.radians(35))**2+(cells[k]['lat']-lat)**2)
def connected(start,predicate):
 seen={start};q=[start]
 while q:
  for n in nb(q.pop()):
   if n not in seen and predicate(cells[n]):seen.add(n);q.append(n)
 return seen
assert len(cells)==cols*rows==1760
assert len({c['profile'] for c in cells.values()})==len(cells)
assert all(c['type'] not in ['River','Sea'] for c in cells.values())
assert all(c['mp']>=2 for c in cells.values() if c['creek'])
assert all(c['mp'] in [1,2,3,4] for c in cells.values())
start=nearest(-88.5223,34.9343);roadstart=min((k for k,c in cells.items() if c['road']),key=lambda k:math.dist(k,start))
roads=connected(roadstart,lambda c:c['road']);rails=connected(min((k for k,c in cells.items() if c['rail']),key=lambda k:math.dist(k,start)),lambda c:c['rail'])
for ll in [(-88.5115,34.970),(-88.4945,34.9394)]:
 end=min((k for k,c in cells.items() if c['road']),key=lambda k:(cells[k]['lon']-ll[0])**2+(cells[k]['lat']-ll[1])**2)
 assert end in roads,'departure route disconnected'
assert len(rails)==sum(c['rail'] for c in cells.values()),'rail crossover is disconnected'
assert len(connected(start,lambda c:True))==len(cells)
for kind,edges in D['edges'].items():
 for a,b in edges:assert tuple(b) in nb(tuple(a)),kind+' nonadjacent edge'
with (MOD/'CSV/Tiles.csv').open(encoding='utf-8') as f:profiles={r['Name']:r for r in csv.DictReader(f)}
checked=0
for c in cells.values():
 row=profiles[c['profile']];assert int(row['MPCost'])==c['mp'];assert row['Type']==c['type'];assert (row['Bridge']=='true')==c['bridge']
 image=Image.open(MOD/'Graphics/Tiles/Summer'/(c['profile']+'.png'));assert image.size==(144,144);assert image.mode=='RGBA';assert image.getpixel((0,0))[3]==0;assert image.getpixel((72,72))[3]>240;checked+=1
overlay=Image.open(MOD/'Overlays'/D['overlay']['file']);assert overlay.size==(D['overlay']['width'],D['overlay']['height'])
report=dict(hexes=len(cells),uniqueProfiles=len(profiles),artFilesChecked=checked,roadCells=len(roads),railCells=len(rails),creekCells=sum(c['creek'] for c in cells.values()),nativeCrossingCells=sum(c['bridge'] for c in cells.values()),allLandReachable=True,departureCorridorsConnected=True,railCrossoverConnected=True,sourceHTMLExecuted=False,coverCounts=dict(collections.Counter(c['cover'] for c in cells.values())),nativePathfinding='NOT RUN',editorAcceptance='NOT RUN',counterReadability='No counters deployed; reserved for later test')
(ROOT/'evidence/terrain-checks.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
