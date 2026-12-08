"""Stage 0.6.18 and restore native engineering, leaving the game untouched."""
from pathlib import Path,PurePosixPath
import csv,hashlib,json,shutil,sys,zipfile
from PIL import Image,ImageDraw,ImageFont

ROOT=Path(sys.argv[1]).resolve()
GAME=Path.home()/'AppData/LocalLow/War Frogs Studio/Hex of Steel/MODS'
STAGE=ROOT/'stage'
assert not STAGE.exists(),'Use a new staging directory'
for name in ['The-Gates-of-Georgia','The-Gates-of-Georgia-Ground']:
    shutil.copytree(GAME/name,STAGE/name)
archive=ROOT/'downloads/Atlanta-0.6.18-North-Up-Update.zip'
b=archive.read_bytes()
assert hashlib.sha1(b'blob '+str(len(b)).encode()+b'\0'+b).hexdigest()=='22fb2b8db896666c8e72b1c2ccaf51af98f74e3e'
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for rec in z.infolist():
        p=PurePosixPath(rec.filename)
        assert not p.is_absolute() and '..' not in p.parts and '\\' not in rec.filename and ':' not in rec.filename
        assert p.parts[0]=='The-Gates-of-Georgia'
        if rec.is_dir():continue
        dest=STAGE/Path(*p.parts);dest.parent.mkdir(parents=True,exist_ok=True);dest.write_bytes(z.read(rec))
path=STAGE/'The-Gates-of-Georgia/CSV/Units.csv'
with path.open(encoding='utf-8-sig',newline='') as f:
    reader=csv.DictReader(f);headers=list(reader.fieldnames);units=list(reader)
assert len(units)==45
for name in ['IsAmphibious','IsPontoonBridge','BuiltByEngineers','TileBuilding','MaxPurchaseTime']:
    if name not in headers:headers.append(name)
for unit in units:
    if unit['IsEngineers']=='true':
        unit['IsAmphibious']='true';unit['IsPontoonBridge']='true'
native=json.loads(Path(__file__).with_name('pontoon-profile.json').read_text(encoding='utf-8'))
profiles=[('Union','Federal','us',8,100),('Confederacy','Confederate','cs',2,150)]
def counter(country,caption):
    # Original code-drawn engineering symbol, no borrowed game illustrations.
    im=Image.new('RGBA',(256,256));d=ImageDraw.Draw(im)
    frame='#183a59' if country=='Union' else '#642f40'
    d.rounded_rectangle((8,8,248,248),radius=13,fill=frame,outline='#d6b777',width=5)
    d.rounded_rectangle((18,45,238,196),radius=5,fill='#cbd8cc')
    for y in (90,124,158):
        d.polygon([(33,y),(46,y-10),(208,y-10),(224,y),(208,y+9),(46,y+9)],fill='#423629',outline='#211f1e')
        d.polygon([(45,y-6),(208,y-6),(216,y),(208,y+5),(45,y+5)],fill='#927654')
    d.rectangle((87,57,168,183),fill='#b49a70',outline='#4f3c2e',width=3)
    for y in range(61,184,9):d.line((90,y,165,y),fill='#66513b',width=2)
    bold=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',26)
    small=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',18)
    d.text((128,25),'PONTOON',font=bold,fill='#fff5df',anchor='mm')
    d.text((128,219),caption.upper(),font=small,fill='#fff5df',anchor='mm')
    return im
for country,label,code,cap,cost in profiles:
    row={k:str(native.get(k,'')) for k in headers}
    for k in headers:
        if isinstance(native.get(k),bool):row[k]=str(native[k]).lower()
    row.update(Country='GOG '+country,Name=f'GOG {label} Pontoon Train [{code}-pontoons]',
               ProductionYear='1861',ProductionMonth='1',EndUseYear='1865',CustomCost=str(cost),
               AvailabilityOption='ALL',MaxPurchaseTime=str(cap),NoLendLease='true',PermanentDeath='false',
               MovementSound='ANA Infantry March',AttackSound='ANA Distant Report',CommanderTargets='FilterInfantry')
    units.append(row)
    dest=STAGE/'The-Gates-of-Georgia/Graphics/Units'/row['Country']/(row['Name']+'.png')
    dest.parent.mkdir(parents=True,exist_ok=True);counter(country,label+' train').save(dest)
with path.open('w',encoding='utf-8',newline='') as f:
    w=csv.DictWriter(f,headers,quoting=csv.QUOTE_ALL);w.writeheader();w.writerows(units)
assert len(units)==47
assumptions={'Union':{'campaignPurchaseCap':8,'nativeMoneyCost':100},'Confederacy':{'campaignPurchaseCap':2,'nativeMoneyCost':150},'note':'Playtest procurement assumptions, not measured historical inventory. Native caps count cumulative purchases; bridge losses do not restore the cap. Native manpower cost remains 100 per pontoon, as in the shipped game.'}
(ROOT/'evidence/procurement-assumptions.json').write_text(json.dumps(assumptions,indent=2)+'\n')
print('Staged official 0.6.18, flags, restored two native engineers and two purchased pontoon definitions.')

# Fresh scenarios also retain the stock crossing flags, without changing terrain.
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools'))
from nrbf import Document
import zlib
for save in (STAGE/'The-Gates-of-Georgia/Maps').glob('*.sav'):
    doc=Document(zlib.decompress(save.read_bytes(),-15));changes={}
    for ident,obj in doc.objects.items():
        if isinstance(obj,dict) and obj['class']=='Unit':
            fields={doc.clean(k):doc.deref(v) for k,v in obj['fields'].items()}
            if fields.get('IsEngineers'):
                changes[ident,'IsAmphibious']=True;changes[ident,'IsPontoonBridge']=True
    assert len(changes)==4
    payload=doc.patch(changes);Document(payload)
    compress=zlib.compressobj(9,zlib.DEFLATED,-15)
    save.write_bytes(compress.compress(payload)+compress.flush())
