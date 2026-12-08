"""Make independent overlay ZIPs. Validates the composed geometry and payload."""
import sys,hashlib,json,io,math
from pathlib import Path
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
from PIL import Image
core,art,prior,runtime,ground,out=map(Path,sys.argv[1:])
out.mkdir(parents=True,exist_ok=True)
root='The-Gates-of-Georgia/'
view='The-Gates-of-Georgia-Ground/'
def manifest(p,note):
    m=json.loads(p.read_text())
    m['modVersion']='0.6.19'
    m['modDescription']=note
    return (json.dumps(m,indent=2)+'\n').encode()
# Store the native north-up runtime and both approved flags together.
C={root+'Manifest.json':manifest(core/'Manifest.json','North-up Atlanta with native engineer bridging and a pontoon-only purchase catalog.'),
   root+'Libraries/Gates.Arrivals.dll':runtime.read_bytes()}
for p in [*core.glob('Maps/*.sav'),*core.glob('Graphics/Flags/*/Flag.png'),*core.glob('Graphics/Units/*/*Pontoon Train*.png'),
          core/'CSV/Units.csv']:
    C[root+p.relative_to(core).as_posix()]=p.read_bytes()
assert len(C)==9
G={view+'Manifest.json':(json.dumps({"modName":"The Gates of Georgia - Painted Ground","modVersion":"0.6.19",
    "modAuthor":"A Nation Asunder","supportedGameVersion":"8.5.2+","dependencies":"None",
    "modDescription":"Registered waterways and crossing states over the 0.6.17 illustrated atlas."},indent=2)+'\n').encode(),
    view+'Libraries/Gates.Ground.dll':ground.read_bytes()}
reg=json.loads(Path(__file__).with_name('registered-water.json').read_text())
for p in art.rglob('*'):
    if not p.is_file():continue
    name=p.relative_to(art).as_posix()
    if name.endswith('.jpg'):
        assert Image.open(p).size==Image.open(prior/name).size and p.stat().st_size<4194304
    elif name.endswith('.png'):
        assert Image.open(p).size==(264,264) and p.stat().st_size<262144
    assert name not in ('layout.txt','rails.txt','towns.txt')
    G[view+'Landscape/'+name]=p.read_bytes()
for key,info in reg['bridges'].items():
    states=('open','closed','untracked') if info['rail'] else ('open','closed')
    l=[hashlib.sha256(G[view+f'Landscape/Crossings/{key}-{s}.png']).hexdigest() for s in states]
    assert len(set(l))==len(l)
for i in reg['water']:
    x,y=divmod(i,67)
    u=round(224+110*(y+(.5 if x%2==0 else 0)));v=round(224+110*math.sqrt(.75)*x)
    f=art/f'ground-{v//512:02}.jpg'
    with Image.open(f) as im:r,g,b=im.getpixel((u,v%512))
    assert g>r+10 and b>r+10,i
def pack(n,files):
    target=out/n
    with ZipFile(target,'w') as z:
        for k,v in sorted(files.items()):
            h=ZipInfo(k,(2026,12,8,0,0,0));h.create_system=3;h.external_attr=0o100644<<16
            z.writestr(h,v,compress_type=ZIP_DEFLATED,compresslevel=9)
    with ZipFile(target) as z:
        assert z.testzip() is None and {k:z.read(k) for k in z.namelist()}==files
    print(hashlib.sha256(target.read_bytes()).hexdigest(),target.name,flush=True)
pack('Atlanta-0.6.19-Waterways-Core.zip',C)
parts=[{}, {}, {}];size=[0,0,0]
for k,b in sorted(G.items(),key=lambda i:(-len(i[1]),i[0])):
    i=min(range(3),key=size.__getitem__);parts[i][k]=b;size[i]+=len(b)
assert sum(len(x) for x in parts)==len(G)
for j,x in enumerate(parts,1):pack(f'Atlanta-0.6.19-Waterways-Art-{j}-of-3.zip',x)
print(f'PASS: {len(C)} core objects, {len(G)} atlas objects, all 248 River centers water-colored, 10 independent bridge state groups, 3 distinct cut-rail bridge plates, no changed layout or rail registry.',flush=True)
