"""Build the cut board by editing only approved serialized tile members."""
import json,struct,sys,zlib
from pathlib import Path
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
from io import BytesIO
from PIL import Image,ImageDraw
base,out,dll,parser=map(Path,sys.argv[1:5])
sys.path.insert(0,str(parser))
from nrbf import Document,Ref
class Spans(Document):
 def __init__(self,data):
  self.spans={}
  super().__init__(data)
 def class_values(self,ident,schema):
  name,names,kinds,infos=schema
  obj={'class':name,'fields':{}};self.objects[ident]=obj
  for field,kind,info in zip(names,kinds,infos):
   start=self.pos
   v=self.primitive(info) if kind==0 else self.record()
   if kind==0 and info in self.FORMATS:self.locations[ident,field]=(start,self.FORMATS[info])
   self.spans[ident,field]=(start,self.pos)
   obj['fields'][field]=v
  return Ref(ident)
def alter(data,edits):
 for (x,y),v in sorted(edits.items(),reverse=True):data=data[:x]+v+data[y:]
 return data
cut=lambda x,y:x>=90 and y<min(27,5+2*(x-90))
rawkey=lambda k:'<'+k+'>k__BackingField'
blob=BytesIO()
im=Image.new('RGBA',(512,512))
ImageDraw.Draw(im).polygon([(0,256),(128,34),(384,34),(511,256),(384,477),(128,477)],fill=(56,53,47,255))
# A quiet matte board margin, not another terrain family.
im.save(blob,format='PNG',optimize=True)
root='The-Gates-of-Georgia/'
with ZipFile(base) as z:
 files={k:z.read(k) for k in z.namelist()}
for k in list(files):
 if not k.endswith('.sav'):continue
 doc=Spans(zlib.decompress(files[k],-15))
 mapobj=doc.objects[4]['fields']
 assert doc.deref(mapobj[rawkey('ScenarioName')]).startswith('GOG - Atlanta 1864 - Campaign Return Preview - ')
 tiles=doc.deref(mapobj[rawkey('TilesTable')]);assert len(tiles)==8040
 originals={};edits={}
 marker=max(doc.objects)+1
 def named(i,b):return bytes([9])+struct.pack('<i',i) if originals else bytes([6])+struct.pack('<i',i)+bytes([len(b)])+b
 for id,ref in enumerate(tiles):
  if not cut(*divmod(id,67)):continue
  i=ref.ident;fields=doc.objects[i]['fields']
  def f(n):return doc.deref(fields[rawkey(n)])
  assert f('Type') in ('Plain','Forest','Hill','River')
  assert not any(f(n) for n in ('CityName','Railroad','Bridge','GroundUnit','AirUnit','IsVictoryPoint','IsReinforcementTile','MoneyProductionPerTurn','Manpower'))
  changes={'Name':named(marker,b'Outside Campaign Area'),
           'Type':named(marker+1,b'Mountain'),'MPCost':b'\xff','Capturable':b'\x00'}
  for key,v in changes.items():
   rk=rawkey(key);x,y=doc.spans[i,rk]
   if key in ('Name','Type'):assert doc.data[x]==9 and y-x==5,(id,key,doc.data[x:y])
   else:assert y-x==1
   originals[i,rk]=doc.data[x:y];edits[x,y]=v
 new=alter(doc.data,edits);verify=Spans(new)
 assert len(originals)==678*4
 assert alter(new,{verify.spans[member]:v for member,v in originals.items()})==doc.data
 enc=zlib.compressobj(9,zlib.DEFLATED,-15);files[k]=enc.compress(new)+enc.flush()
m=root+'Manifest.json'
manifest=json.loads(files[m]);assert manifest['modVersion']=='0.6.23'
manifest['modVersion']='0.6.24';manifest['modDescription']='The Gates of Georgia: 1864, southwest boundary playtest; map scale and operational corridors preserved.'
files[m]=(json.dumps(manifest,indent=2)+'\n').encode()
files[root+'Libraries/Gates.Arrivals.dll']=dll.read_bytes()
for season in ('Summer','Winter'):
 files[root+'Graphics/Tiles/'+season+'/Outside Campaign Area.png']=blob.getvalue()
with ZipFile(out,'w') as z:
 for k,v in sorted(files.items()):z.writestr(ZipInfo(k,(2026,12,8,0,0,0)),v,ZIP_DEFLATED,compresslevel=8)
with ZipFile(out) as z:assert z.testzip() is None and {k:z.read(k) for k in z.namelist()}==files
