"""Original procedural period-themed game sound effects (no sampled recordings)."""
import csv, math, random, wave, array, json, hashlib
from pathlib import Path
from functools import lru_cache
R=24000
ROOT=Path(__file__).resolve().parents[1]
MOD=ROOT/'A-Nation-Asunder'
KEYS = {
 'movement': {
  'foot':'ANA Infantry March', 'horse':'ANA Cavalry Hooves',
  'team':'ANA Artillery Team','water':'ANA River Paddle',
 },
 'attack': {
  'foot':'ANA Musket Volley','horse':'ANA Carbine Fire',
  'team':'ANA Field Cannon','water':'ANA River Cannon','hq':'ANA Distant Report',
 }
}
def profile(u):
 name=u['Name']
 if u['Type']=='Boat': return 'water','water'
 if u['Type']=='Artillery': return 'team','team'
 if u['IsCommander']=='true': return 'horse','hq'
 if u['IsCavalry']=='true' or name.endswith('[wilder-1]'): return 'horse','horse'
 return 'foot','foot'
def render(kind,length,seed):
 rng=random.Random(seed); n=round(length*R); y=[0.0]*n
 def hit(time,duration,amp,hz,noise,decay):
  start=round(time*R); lp=0.;prev=0.
  for i in range(min(n-start,round(duration*R))):
   t=i/R;env=min(1,t*2900)*math.exp(-t/decay); v=rng.uniform(-1,1)
   lp+=.21*(v-lp); sharp=v-.58*prev; prev=v
   body=math.sin(math.tau*hz*t*(1-.15*min(1,t/.1)))*.68+math.sin(math.tau*hz*2.08*t)*.18
   y[start+i]+=amp*env*((1-noise)*body+noise*(.61*sharp+.72*lp))
 if kind=='foot_move':
  for i in range(9):
   t=.07+i*.136+rng.uniform(-.034,.035)
   hit(t,.15,rng.uniform(.23,.44),rng.uniform(95,144),.74,.029)
   hit(t+.034,.11,.11,300,.95,.035)
 elif kind=='horse_move' or kind=='team_move':
  for i in range(7):
   t=.06+i*.174+rng.uniform(-.021,.015)
   hit(t,.10,.45,180,.44,.025);hit(t+.05,.08,.33,118,.52,.029)
   if kind=='team_move': hit(t+.072,.20,.23,340+i*15,.68,.068)
 elif kind=='water_move':
  for i in range(5):
   t=.10+i*.225
   hit(t,.37,.37,73,.82,.091);hit(t+.057,.32,.21,110,.94,.084)
 elif kind=='foot_fire' or kind=='horse_fire':
  count=9 if kind=='foot_fire' else 4
  for i in range(count):
   t=.052+i*(.021 if kind=='foot_fire' else .073)+rng.uniform(0,.018)
   hit(t,.17,rng.uniform(.54,.91),rng.uniform(127,213),.78,.032)
   hit(t+.13,.31,.10,99,.71,.085)
 elif kind=='hq_fire':
  hit(.05,.30,.32,100,.64,.068);hit(.18,.43,.13,73,.63,.10)
 else:
  hz=49 if kind=='water_fire' else 62
  hit(.045,.07,.87,211,.82,.017);hit(.052,.74,.92,hz,.48,.151)
  hit(.18,.79,.30,hz*.7,.61,.194);hit(.42,.75,.18,82,.67,.196)
 peak=max(abs(v) for v in y)
 gain=({'hq_fire':.44}.get(kind,.77))/peak
 return array.array('h',[round(v*gain*32767*min(1,(len(y)-1-i)/(R*.035))) for i,v in enumerate(y)])
clips=[]
for category,keys in KEYS.items():
 folder=MOD/'Sounds'/('Attack' if category=='attack' else 'Movement')
 folder.mkdir(parents=True,exist_ok=True)
 for i,(family,name) in enumerate(keys.items()):
  direction='fire' if category=='attack' else 'move'
  track=render(family+'_'+direction,1.35 if family not in ('water','team') else 1.64,50+i+(100 if direction=='fire' else 0))
  out=folder/(name+'.wav')
  with wave.open(str(out),'wb') as w:
   w.setnchannels(1);w.setsampwidth(2);w.setframerate(R);w.writeframes(track.tobytes())
  clips.append({'kind':category,'key':name,'frames':len(track),'sha256':hashlib.sha256(out.read_bytes()).hexdigest()})
stock=MOD/'CSV/Units.csv'
with stock.open(newline='') as f:
 reader=csv.DictReader(f); rows=list(reader);fields=list(reader.fieldnames)
for u in rows:
 move,attack=profile(u)
 u.update(MovementSound=KEYS['movement'][move],AttackSound=KEYS['attack'][attack])
for k in ('MovementSound','AttackSound'):
 if k not in fields: fields.append(k)
with stock.open('w',newline='') as f:
 writer=csv.DictWriter(f,fieldnames=fields,quoting=csv.QUOTE_ALL);writer.writeheader();writer.writerows(rows)
(ROOT/'tools/Data/FieldSounds.json').write_text(json.dumps({'sampleRate':R,'clips':clips,'bindings':len(rows)},indent=2)+'\n')
