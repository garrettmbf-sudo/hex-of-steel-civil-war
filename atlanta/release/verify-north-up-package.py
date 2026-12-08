import hashlib,json,sys
from pathlib import Path
from zipfile import ZipFile
from PIL import Image
import io
(base,cumulative,colors,dist)=map(Path,sys.argv[1:])
root='The-Gates-of-Georgia/'
dll=root+'Libraries/Gates.Arrivals.dll'
manifest=root+'Manifest.json'
def read(p):
    with ZipFile(p) as z:
        assert z.testzip() is None
        names=[f.filename for f in z.infolist() if not f.is_dir()]
        assert len(set(names))==len(names)
        return {n:z.read(n) for n in names}
b,c,g=map(read,(base,cumulative,colors))
first,second=(read(dist/f'Atlanta-0.6.18-North-Up-Full-{i}-of-2.zip') for i in (1,2))
assert not first.keys()&second.keys()
full=first|second
update=read(dist/'Atlanta-0.6.18-North-Up-Update.zip')
assert set(g)=={root+f'Graphics/Flags/GOG {country}/Flag.png' for country in ('Confederacy','Union')}
assert set(update)==set(g)|{dll,manifest}
assert set(full)==set(b)|set(c)|set(update)
assert all(full[k]==v for k,v in (b|c|update).items())
assert all(update[k]==v for k,v in g.items())
for flag in g:
    assert Image.open(io.BytesIO(full[flag])).size==(200,100)
    assert full[flag]!=b[flag]
for f in (full,update):
    m=json.loads(f[manifest]);assert m['modVersion']=='0.6.18'
    for v in ('GatesNorthUpView','ana.hexofsteel.atlanta.north-up.core'):
        assert v.encode() in f[dll] or v.encode('utf-16le') in f[dll]
    assert not any('North-Up' in k or 'NorthUp.dll' in k for k in f)
maps=[k for k in c if k.lower().endswith('.sav')]
assert len(maps)==2 and all(full[k]==c[k] for k in maps)
assert update[dll]==full[dll]
print('PASS: full core includes both unchanged campaign boards; update changes no map or save files.')
print('PASS: both install paths carry the same built-in north-up runtime and the approved faction flags. No separate preview DLL.')
for p in sorted(dist.glob('*.zip')):
    print(hashlib.sha256(p.read_bytes()).hexdigest(),p.name)
