"""Audit both existing native battles versus the painted build independently of Unity."""
from pathlib import Path
import json,sys,csv,math,zlib,nrbf
from PIL import Image
from collections import Counter
root=Path(__file__).resolve().parents[1]; before=Path(sys.argv[1]).resolve()
def get(x,k):return x.get(f'<{k}>k__BackingField',x.get(k))
unwrap=nrbf._unwrap_collection
def load_dict(d):
 if d.get('__class__','').startswith('System.Collections.Generic.Dictionary`2') and any(isinstance(p.get('key'),dict) for p in (d.get('KeyValuePairs') or []) if isinstance(p,dict)):
  return d['KeyValuePairs']
 return unwrap(d)
nrbf._unwrap_collection=load_dict
def game(p):return nrbf.loads(zlib.decompress(p.read_bytes(),-15))
flat_fields=('Type','MPCost','DamageModificator','FilterType','Bridge','Railroad','Season','PrimaryObjective','SecondaryObjective',
 'IsVictoryPoint','OwnerName','OriginalCountryOwner','CityName','Capturable','MoneyProductionPerTurn','IsBridgeDestroyed')
states={}
for p in sorted((root/'A-Nation-Asunder/Maps').glob('*.sav')):
 new=game(p);old=game(before/'A-Nation-Asunder/Maps'/p.name);n=new['map'];o=old['map']
 def field(x,k):return x.get(k,get(x,k))
 for k in ['SizeX','SizeY','NumberOfTurnsToWin','Date','DisablePurchases','DisableWeather','DisableResearch','IsCampaign']:
  assert get(n,k)==get(o,k),k
 ng=get(n,'TilesTable');og=get(o,'TilesTable');assert len(ng)==len(og)==1050
 names=Counter()
 for i,(a,b) in enumerate(zip(ng,og)):
  assert all(get(a,k)==get(b,k) for k in flat_fields),(i,get(a,'Name'),get(b,'Name'))
  assert get(a,'GroundUnit')==get(b,'GroundUnit'),i
  names[get(a,'Name')]+=1
 for k in ['listOfPlayers','gameSettings']:assert field(new,k)==field(old,k),k
 assert get(n,'Events')==get(o,'Events') and len(get(n,'Events'))==19
 assert [(get(x['key'],'CityName'),x['value']) for x in n['listOfVPThatNeedsToBeHeld']]==[(get(x['key'],'CityName'),x['value']) for x in o['listOfVPThatNeedsToBeHeld']]
 assert all((root/'A-Nation-Asunder/Graphics/Tiles/Summer'/(name+'.png')).is_file() for name in names)
 states[p.name]={'tilesCompared':len(ng),'usedArtKeys':len(names),'arrivalEventsUnchanged':19,
                 'allGroundUnitsUnchanged':True,'terrainRuleFieldsUnchanged':list(flat_fields)}
assert len(states)==2
arts=list((root/'A-Nation-Asunder/Graphics/Tiles/Summer').glob('ANA *.png'))
for p in arts:
 with Image.open(p) as i:
  assert i.size==(2048,2048)
  m=i.convert('RGBA').getchannel('A');assert m.getextrema()==(0,255)
  assert m.getpixel((1024,1024))==255 and m.getpixel((0,0))==0
sp=list((root/'A-Nation-Asunder/Graphics/Units').glob('*/*.png'))
diags=[]
for p in sp:
 with Image.open(p) as im:
  assert im.size==(1024,1024)
  left,top,right,bottom=im.convert('RGBA').getchannel('A').getbbox()
  # Bound all facing rotations by the alpha-box corner farthest from the engine's center pivot.
  diags.append(2*max(math.hypot(x-512,y-512) for x in (left,right) for y in (top,bottom))*.425/100)
assert max(diags)<5.1
print(json.dumps({'scenarioEquivalence':states,'paintedTileFiles':len(arts),'counterSprites':len(sp),
 'largestRotatedPaintedFootprintWorldUnitsAtLegacyDefault':round(max(diags),3),
 'engineHexDistanceAcrossOppositeFlats':5.1,'actualUnityClientTest':False},indent=2))
