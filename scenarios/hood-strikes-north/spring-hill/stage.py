from pathlib import Path
from random import Random
import json,math
W,H=34,30
G={(x,y):dict(x=x,y=y,t='open',owner='us' if x<24 or y<12 else 'cs',road=False,rail=False,bridge=False,works=False,roadmask=0,railmask=0,creekmask=0,watermask=0,art='GTP Meadow') for x in range(W) for y in range(H)}
def near(p):
 x,y=p;k=y+int(not x%2)
 return [(x,y-1),(x+1,k-1),(x+1,k),(x,y+1),(x-1,k),(x-1,k-1)]
def trace(nodes,k):
 for a,b in zip(nodes,nodes[1:]):
  v=a
  while v!=b:
   def score(p):
    x,y=p; q=x-b[0]; r=y-(x+1)//2-b[1]+(b[0]+1)//2
    return max(abs(q),abs(r),abs(q+r)), (x-b[0])**2+(y-b[1])**2
   n=min([p for p in near(v) if p in G],key=score)
   assert score(n)<score(v)
   G[v][k+'mask']|=1<<near(v).index(n);G[n][k+'mask']|=1<<near(n).index(v)
   v=n
# Interpretive terrain frame after wartime accounts: pike north/south, small town,
# Bradley's higher wooded ground east/southeast and McCutcheon Creek south of town.
# No claim that side-road bends or woodland boundaries are surveyed.
trace([(14,0),(14,6),(15,10),(15,19),(14,24),(13,29)],'road')
trace([(15,15),(19,15),(23,16),(26,16),(29,18),(33,18)],'road')
trace([(15,21),(19,22),(23,23),(26,22),(29,24),(33,26)],'road')
trace([(24,29),(25,25),(26,22),(27,18),(28,14),(29,11),(29,7),(31,0)],'road')
trace([(8,0),(8,7),(9,12),(9,18),(8,23),(8,29)],'rail')
trace([(33,12),(29,13),(25,16),(21,17),(18,18),(15,19),(12,20),(10,22),(8,23),(4,24),(0,25)],'creek')
trace([(27,20),(24,20),(21,17)],'creek')
rng=Random(18641129)
for (x,y),c in G.items():
 def hill(cx,cy,a,b):return math.exp(-((x-cx)/a)**2-((y-cy)/b)**2)
 brush=1.15*hill(22.5,20,3.3,1.8)+.84*hill(28,21,6,4)+.78*hill(32,8,6,6)+.85*hill(5,15,3,6)+.85*hill(3,4,7,3)+.85*hill(1,28,6,4)+.86*hill(17,28,4.5,2.0)
 heights=1.02*hill(22,20,4,2.6)+.77*hill(29,22,5,3.7)+.8*hill(18,8,5,3.4)+.71*hill(4,11,4,6)
 c['road']=bool(c['roadmask']);c['rail']=bool(c['railmask'])
 z=rng.random()
 if heights>.48 and (heights>.82 or brush<.55 or z>.57):c['t']='rough'
 elif brush+.22*z>.67:c['t']='woods'
 elif c['creekmask']:c['t']='creek'
 if (x,y) in {(14,14),(14,15),(15,15),(15,16),(16,15)}:c['t']='town'
 # Natural ridge rather than unsubstantiated prebuilt fieldworks.
pike='Columbia Pike - South Approach'
P=[[pike,15,21,'us',True],['Spring Hill',15,15,'us',False],['Toward Franklin',14,1,'us',False],
   ["Bradley's Knoll",22,20,'us',False],['Rally Hill Approach',26,22,'cs',False],
   ['Union wagon park',16,15,'us',False],['Cheatham’s issue point',26,23,'cs',False]]
U=[]
def unit(k,label,x,y,face,side='Union',first=None):
 assert (x,y) in G and (x,y) not in [(u['x'],u['y']) for u in U]
 U.append(dict(key=k,side=side,name=label,x=x,y=y,facing=face,**({} if first is None else {'hp':first})))
unit('stanley','Stanley | IV Corps',14,15,'EAST')
unit('wagner','Wagner | Second Division',17,17,'SOUTH_EAST')
unit('opdycke',"Opdycke's Brigade",15,11,'SOUTH_EAST')
unit('lane',"Lane's Brigade",22,19,'EAST')
unit('bradley',"Bradley's Brigade",22,20,'EAST')
unit('schofield','Schofield | Army of the Ohio',14,28,'NORTH')
unit('wagons','Army Wagon Train',14,24,'NORTH')
unit('cox','Cox | Third Division',14,27,'NORTH')
unit('reilly',"Reilly's Brigade",15,27,'NORTH')
unit('casement',"Casement's Brigade",16,27,'NORTH')
unit('union-engr','Federal Pioneers',14,22,'EAST')
unit('spring-battery','Union Road Battery',15,18,'SOUTH')
C='Confederate'
unit('spring-cheatham','Cheatham | Corps Command',28,22,'NORTH_WEST',C)
unit('cleburne','Cleburne | Division Command',25,22,'NORTH_WEST',C)
unit('lowrey',"Lowrey's Brigade",24,20,'NORTH_WEST',C)
unit('govan',"Govan's Brigade",24,21,'NORTH_WEST',C)
unit('granbury',"Granbury's Texas Brigade",24,23,'WEST',C)
unit('bate',"Bate's Division Detachment",24,26,'NORTH_WEST',C)
unit('brown',"Brown's Division Detachment",29,21,'WEST',C)
unit('forrest',"Forrest's Cavalry Detachment",25,13,'WEST',C)
unit('hood','Hood | Army of Tennessee',28,23,'NORTH_WEST',C)
unit('cs-engr','Confederate Pioneers',27,24,'WEST',C)
unit('spring-cs-battery','Cheatham’s Supporting Battery',25,23,'WEST',C)
unit('wilson','Federal Cavalry Screen',19,13,'EAST')
for u in U:G[u['x'],u['y']]['owner']='us' if u['side']=='Union' else 'cs'
for n,x,y,f,m in P:
 G[x,y]['owner']=f
assert G[15,21]['road'] and G[14,1]['road']
s=dict(w=W,h=H,objective=pike,places=P,units=U,cells=list(G.values()))
Path('Inputs/pilot.json').write_text(json.dumps([dict(s,title='HSN - Spring Hill - '+h,human=h) for h in ('Union','Confederate')],separators=(',',':')))
