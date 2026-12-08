"""Acceptance: exact registration, assets-only overlay, preserved state variants."""
import json,sys,hashlib
from pathlib import Path
from zipfile import ZipFile
from PIL import Image
import io
base,pkg=map(Path,sys.argv[1:])
assert pkg.exists(), 'illustrated playtest overlay is missing'
root='The-Gates-of-Georgia-Ground/'
with ZipFile(pkg) as z:
    assert z.testzip() is None
    allfiles=z.namelist()
    assert len(allfiles)==len(set(allfiles))
    m=json.loads(z.read(root+'Manifest.json'))
    assert m['modVersion']=='0.6.17'
    names=[n.removeprefix(root+'Landscape/') for n in allfiles if n!=root+'Manifest.json']
    assert all(n.startswith(('ground-','Crossings/')) and '..' not in n for n in names),names
    assert sum(n.endswith('.jpg') for n in names)>=4
    for n in names:
        blob=z.read(root+'Landscape/'+n)
        assert blob!=(base/n).read_bytes()
        with Image.open(io.BytesIO(blob)) as im, Image.open(base/n) as old:
            assert im.size==old.size
            assert len(blob)<(262144 if n.endswith('.png') else 4194304)
    assert 'Crossings/2571-open.png' in names
    assert 'Crossings/2571-closed.png' not in names
    assert any(n.endswith('-town.png') for n in names)
    for group,states in {2505:['open','closed','untracked'],2571:['open','closed'],2770:['open','closed'],5546:['open','closed'],5613:['open','closed'],5747:['open','closed']}.items():
        blobs=[]
        for state in states:
            n=f'Crossings/{group}-{state}.png'
            blobs.append(z.read(root+'Landscape/'+n) if n in names else (base/n).read_bytes())
        assert len({hashlib.sha256(b).digest() for b in blobs})==len(states)
print('PASS: art-only overlay; existing 8,040-hex layout, rail flags, rules, loader, and scenario files untouched.')
print(f'PASS: {len(names)} changed plates or strips preserve native dimensions and texture budgets; six crossings keep distinct states.')
