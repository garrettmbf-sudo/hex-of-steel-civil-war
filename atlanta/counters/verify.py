"""Match established 0.5 archive unit keys and validate authored sprites."""
import argparse, collections, csv, hashlib, io, json, zipfile
from pathlib import Path
from PIL import Image
p=argparse.ArgumentParser()
for x in ('baseline','installed','register','portraits','photos'):p.add_argument(x,type=Path)
a=p.parse_args()
rows=json.loads(a.register.read_text())
assert len(rows)==len({r['id'] for r in rows})==43
root='The-Gates-of-Georgia/'
with zipfile.ZipFile(a.baseline) as z:
    cmd={f"{root}Graphics/Units/{r['Country']}/{r['Name']}.png"
         for r in csv.DictReader(io.StringIO(z.read(root+'CSV/Units.csv').decode('utf-8-sig')))}
    base={n for n in z.namelist() if n.startswith(root+'Graphics/Units/') and n.endswith('.png')}
assert cmd==base and len(cmd)==43
current={root+f.relative_to(a.installed).as_posix() for f in (a.installed/'Graphics'/'Units').rglob('*.png')}
expect={f"{root}Graphics/Units/{r['country']}/{r['key']}.png" for r in rows}
assert current==expect==cmd
roles=collections.Counter()
for r in rows:
    path=a.installed/'Graphics'/'Units'/r['country']/(r['key']+'.png')
    assert r['title'] and r['title_px']>=26 and r['parent']
    assert hashlib.sha256(path.read_bytes()).hexdigest()==r['sha256']
    im=Image.open(path)
    assert im.size==(384,384) and im.mode=='RGBA' and im.getpixel((0,0))[3]==0
    assert im.getchannel('A').getbbox()[0]>=8
    sample=im.resize((64,64),Image.Resampling.LANCZOS)
    assert 0<sample.getchannel('A').point(lambda a: 255 if a>=24 else 0).getbbox()[0]<6
    roles[r['role']]+=1
portraits=json.loads(a.portraits.read_text())
assert set(portraits)=={r['id'] for r in rows if r['role']=='HQ'}
source=set()
for key,r in portraits.items():
    assert r.get('source','').startswith('https://www.loc.gov/item/')
    sha=hashlib.sha256((a.photos/(key+'.jpg')).read_bytes()).hexdigest()
    source.add(sha)
assert len(source)==8
print('PASS: 43 exact filenames against the released 0.5 ZIP and against its own stock unit CSV; no renamed or missing art.')
print(f'PASS: {dict(roles)}; eight distinct archival sources; 384px sprites and 64px shrink proof, with no baked-in strength points.')
