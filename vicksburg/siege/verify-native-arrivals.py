"""Read-only native audit. Usage: verify-native-arrivals.py SOURCE_PACK INSTALLED_MOD"""
from pathlib import Path
from collections import Counter,deque
import itertools,json,nrbf,zlib,hashlib,csv,sys
root,mod=map(Path,sys.argv[1:3])
maps=json.loads((root/'source/native-maps.json').read_text())
unwrap=nrbf._unwrap_collection
def wrap(x):
 if x.get('__class__','').startswith('System.Collections.Generic.Dictionary`2') and any(
    isinstance(p.get('key'),dict) for p in x.get('KeyValuePairs',[]) if isinstance(p,dict)):
  return x['KeyValuePairs']
 return unwrap(x)
nrbf._unwrap_collection=wrap
def f(x,k):return x.get('<'+k+'>k__BackingField',x.get(k))
def test(z,why):
 if not z:raise ValueError(why)
terrain={r['Name']:r for r in csv.DictReader((mod/'CSV/Tiles.csv').open())}
units={r['Name']:r for r in csv.DictReader((mod/'CSV/Units.csv').open())}
for key,row in terrain.items():test((mod/'Graphics/Tiles/Summer'/(key+'.png')).is_file(),key)
for key,row in units.items():
 test((mod/'Graphics/Units'/row['Country']/(key+'.png')).is_file(),key)
 for col in ('Attack','Movement'):test((mod/'Sounds'/col/(row[col+'Sound']+'.wav')).is_file(),key+' '+col)
result={}
book={p[0]:p[1:] for p in [line.split('|') for line in (Path(__file__).resolve().parent/'Siege/arrivals.txt').read_text().splitlines()]}

for d in maps:
 index={c['id']:c for c in d['Cells']}
 coords={(c['q'],c['r']):c for c in index.values()}
 labels={c['Label']:c for c in index.values() if c.get('Label')}
 original={u['Name']:u for u in d['Units']}
 def steps(a):
  for q,r in [(1,0),(1,-1),(0,-1),(-1,0),(-1,1),(0,1)]:
   v=coords.get((a['q']+q,a['r']+r))
   if v:yield v
 def reach(a,accept):
  out={a['id']};q=deque([a])
  while q:
   for z in steps(q.popleft()):
    if z['id'] not in out and accept(z):out.add(z['id']);q.append(z)
  return out
 land=lambda c:c['Kind']!='River' or c['Bridge']
 for k,edges in d['RouteEdges'].items():
  for a,b in edges:
   test(index[b] in steps(index[a]),(k,a,b,'discontinuous'))
   test(land(index[a]) and land(index[b]),(k,a,b,'route climbs across blocked water'))
 if d['Key']=='Campaign':
  l=reach(labels['Bruinsburg'],land)
  for label in ['Port Gibson','Raymond','Jackson','Champion Hill','Big Black Railroad Bridge','Vicksburg']:
   test(labels[label]['id'] in l,('landing isolated from',label))
  test(labels['Hard Times']['id'] not in l,'direct land crossing between Hard Times and Louisiana landing axis')
  test(labels['Jackson']['id'] not in reach(labels['Vicksburg'],lambda c:c['Kind']!='River'),'Big Black can be crossed without registered bridges')
  rails=reach(labels['Vicksburg'],lambda c:c['Rail'] and land(c))
  test(all(labels[k]['id'] in rails for k in ('Canton','Jackson','Edwards','Big Black Railroad Bridge')),'rail does not run through the named crossings')
 if d['Key']=='Assaults':
  test(sum(c.get('MajorWork',False) for c in index.values())==9,'lost a named fort')
  test(all(c['id'] in reach(labels['Eastern rail approach'],land) for c in index.values() if c.get('MajorWork')),'a major work is on isolated dry terrain')
 for side in ['Union','Confederate']:
  title='ANA - Vicksburg 1863 - '+d['Key']+' - '+side
  p=mod/'Maps'/(title+'.sav')
  raw=nrbf.loads(zlib.decompress(p.read_bytes(),-15))
  m=raw['map'];tiles=f(m,'TilesTable');size=(f(m,'SizeX'),f(m,'SizeY'))
  test(f(m,'ScenarioName')==title and size==(d['Columns'],d['Rows']),title)
  test(f(m,'NumberOfDaysThatGoesByPerTurn')==d['Days'] and f(m,'NumberOfTurnsToWin')==d['Turns'],'calendar mismatch')
  pl=[x for x in raw['listOfPlayers'] if not f(x,'IsComputer')]
  test(len(pl)==1 and f(pl[0],'Country')==('ANA Union' if side=='Union' else 'ANA Confederacy'),'wrong side')
  registered=[]
  seen={}
  for c in index.values():
   n=tiles[c['X']*size[1]+c['Y']]
   test(f(n,'Name')==c['Artwork'] and f(n,'CityName') in (c.get('Label'),'') and
        bool(f(n,'Bridge'))==c['Bridge'] and bool(f(n,'Railroad'))==c['Rail'],('tile mismatch',c['id']))
   if u:=f(n,'GroundUnit'):
    name=f(u,'Name');test(name not in seen,'duplicate '+name)
    test(c['id']==original[name]['Pos'] and original[name]['Round']==1,('wrong deployment',name))
    seen[name]=f(u,'ID');registered.append(name)
  scheduled=[]
  for e in f(m,'Events'):
   actions=f(e,'EventActions');test(len(actions)==1 and f(e,'ExecutionsLeft')==1,'event not one-shot')
   a=actions[0];u=f(a,'Unit');name=f(u,'Name');loc=index[original[name]['Pos']]
   test(name not in seen and f(e,'CheckTurnCount')==original[name]['Round'],'arrival misregistered '+name)
   test((f(a,'PosX'),f(a,'PosY'))==(loc['X'],loc['Y']),'unregistered arrival cell')
   if d['Key']=='Campaign':
    country='ANA Union' if book[name][0]=='us' else 'ANA Confederacy'
    test(f(a,'UnitName')==name and f(a,'UnitCountry')==country and
         int(book[name][1])==loc['X']*size[1]+loc['Y'] and int(book[name][2])==f(e,'CheckTurnCount') and
         f(e,'MaxExecutions')==1 and f(e,'Chance')==100,'manifest and native arrival differ '+name)
   seen[name]=f(u,'ID');scheduled.append(name)
  test(set(seen)==set(original) and len(set(seen.values()))==len(original),'missing or duplicated unit identity')
  held=m['listOfVPThatNeedsToBeHeld'];test(len(held)==1 and f(held[0]['key'],'CityName')==d['Deadline'],'wrong deadline objective')
  result[title]=dict(cells=len(index),opened=len(registered),arrivals=len(scheduled),roads=len(d['RouteEdges']['Road']),railEdges=len(d['RouteEdges']['Rail']),sha256=hashlib.sha256(p.read_bytes()).hexdigest())
print(json.dumps(result,indent=2))
