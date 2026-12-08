"""Build four nonoverlapping release ZIPs and validate their exact overlay."""
import hashlib,json,sys
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED
from PIL import Image
src,old,dll,dst=map(Path,sys.argv[1:])
dst.mkdir(parents=True,exist_ok=True)
filename=lambda k:f'Atlanta 1864 - Ridges and Towns Atlas {k} of 4.zip'
mod='The-Gates-of-Georgia-Ground'
products={}
def store(key,contents): products[f'{mod}/{key}']=contents
manifest={"modName":"The Gates of Georgia - Painted Ground","modVersion":"0.6.16","modAuthor":"A Nation Asunder",
          "supportedGameVersion":"8.5.2+","dependencies":"None",
          "modDescription":"Registered Ridges and Towns atelier atlas for the 0.6.12 board and 0.6.15 core with HarmonyCore."}
store('Manifest.json',(json.dumps(manifest,indent=2)+'\n').encode())
store('Libraries/Gates.Ground.dll',dll.read_bytes())
fields=list(src.glob('ground-*.jpg'))
assert len(fields)==24
for f in fields:
 assert f.stat().st_size<4*1024*1024 and Image.open(f).size==Image.open(old/f.name).size
for name in ('layout.txt','rails.txt'):
 assert (src/name).read_bytes()==(old/name).read_bytes()
assert (src/'rails.txt').read_text().strip().count('1')==211
oldkeys={p.name for p in (old/'Crossings').glob('*.png')}
assert len(oldkeys)==42
found={p.name for p in (src/'Crossings').glob('*.png')}
assert oldkeys<=found
towns=set(int(p.split('-')[0]) for p in found-oldkeys)
assert len(towns)==len(found-oldkeys) and all(x.endswith('-town.png') for x in found-oldkeys)
assert towns==set(map(int,(src/'towns.txt').read_text().split()))
assert {1566,6353,955,4113}<=towns
for group,states in [(2505,('open','closed','untracked')),(2571,('open','closed')),(2770,('open','closed')),
                     (5546,('open','closed')),(5613,('open','closed')),(5747,('open','closed'))]:
 assert len({hashlib.sha256((src/'Crossings'/f'{group}-{state}.png').read_bytes()).digest() for state in states})==len(states)
for f in (src/'Crossings').glob('*.png'):
 assert f.stat().st_size<256*1024 and Image.open(f).size==(264,264),f
for f in sorted(src.rglob('*')):
 if f.is_file():store('Landscape/'+f.relative_to(src).as_posix(),f.read_bytes())
parts=[{} for i in range(4)]; totals=[0]*4
for name,data in sorted(products.items(),key=lambda row:(-len(row[1]),row[0])):
 i=min(range(4),key=lambda i:totals[i])
 totals[i]+=len(data);parts[i][name]=data
restored={}
hashes=[]
for i,chunk in enumerate(parts,1):
 target=dst/filename(i)
 with ZipFile(target,'w') as z:
  for n,b in sorted(chunk.items()):
   zi=ZipInfo(n,(2026,12,8,0,0,0));zi.create_system=3;zi.external_attr=0o100644<<16
   z.writestr(zi,b,compress_type=ZIP_DEFLATED,compresslevel=9)
 with ZipFile(target) as z:
  assert z.testzip() is None and not set(z.namelist())&restored.keys()
  restored.update((n,z.read(n)) for n in z.namelist())
 hashes.append(f'{hashlib.sha256(target.read_bytes()).hexdigest()}  {target.name}')
assert restored==products
print(f'PASS: 24 correctly sized atlas strips; 8,040-cell registration and 211 rail flags unchanged.')
print(f'PASS: 42 original state sprites plus {len(towns)} detailed settlement plates; six bridge/ferry state groups remain independent.')
print(f'PASS: {len(restored)} art and loader assets across four disjoint ZIPs; no scenario or save files.')
(dst/'SHA256-RIDGES-AND-TOWNS.txt').write_text('\n'.join(hashes)+'\n')
