"""Verify the authored opening and scheduled entries have supply lines before play.
Uses an offline shortest-path approximation to the SDK's native cost search;
the live game also weighs danger, visibility and post-deployment changes.
"""
from pathlib import Path
import heapq,json
from collections import defaultdict
root=Path(__file__).resolve().parents[1]
spec=json.loads((root/'tools/Data/ChickamaugaLogistics.json').read_text())
board=json.loads((root/'tools/Data/Chickamauga.json').read_text())
cells={x['id']:x for x in board['Cells']}
ax={(x['q'],x['r']):x for x in cells.values()}
neighbors=[(1,0),(1,-1),(0,-1),(-1,0),(-1,1),(0,1)]
occupation={u['NativeHex']:u['Country'] for u in board['Units'] if u['State']!='Scheduled'}
stores=defaultdict(int)
def costs(side,exclude=frozenset()):
 best={};heap=[]
 for depot in spec['sites']:
  if depot['country']==side and depot['id'] not in exclude:
   best[depot['id']]=0;heapq.heappush(heap,(0,depot['id']))
 while heap:
  cost,cid=heapq.heappop(heap)
  if cost!=best[cid]:continue
  c=cells[cid]
  for dq,dr in neighbors:
   t=ax.get((c['q']+dq,c['r']+dr))
   if not t or t['id'] in exclude or (t['Name']=='River' and not t['Bridge']):continue
   if occupation.get(t['id'],side)!=side or ('Label'in t and t['Owner']!=side):continue
   tax=2 if t['Bridge'] else 1 if t['Name']=='Road' else 6 if t['Name']=='Forest' else 9 if t['z']>=790 else 2
   if t['Owner']!=side:tax*=2
   score=cost+tax
   if score<best.get(t['id'],999):
    best[t['id']]=score;heapq.heappush(heap,(score,t['id']))
 return best
report={}
for side in spec['openingStores']:
 sites=[d for d in spec['sites'] if d['country']==side]
 b=costs(side)
 rs={u['Unit']:b.get(u['NativeHex'],999) for u in board['Units'] if u['Country']==side and u['State']!='Scheduled'}
 lost=[k for k,v in rs.items() if v>=75]
 assert not lost,(side,lost)
 alternate={}
 for depot in sites:
  m=costs(side,{depot['id']})
  alternate[depot['label']]=sum(m.get(u['NativeHex'],999)<75 for u in board['Units'] if u['Country']==side and u['State']!='Scheduled')
 report[side]={'openingStores':spec['openingStores'][side],
  'receiptsWithBothSites':sum(d['receipts'] for d in sites),
  'openingFormationsAndHQInReach':len(rs),'longestOpenRoute':max(rs.values()),
  'stillReachableIfSingleDepotLost':alternate}
print(json.dumps({'basis':'Offline opening reachability; not a live supply-line or balance test','sides':report},indent=2))
