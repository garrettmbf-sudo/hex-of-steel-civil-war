"""Package the verified additive art deck and keep the optional DLL segregated."""
import hashlib, json, shutil, zipfile
from pathlib import Path
root=Path(__file__).resolve().parent;out=root/'output'
assert json.loads((out/'verification.json').read_text())['counterFiles']==111
shutil.copyfile(root/'README.md',out/'README.md')
shutil.copyfile(root/'source/Art/CREDITS.md',out/'UPSTREAM ART CREDITS.md')
payload=sorted(p for p in out.rglob('*') if p.is_file() and p.suffix!='.zip' and p.name not in ('package-receipt.json','SHA256.json'))
hashes={p.relative_to(out).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in payload}
(out/'SHA256.json').write_text(json.dumps(hashes,indent=2)+'\n')
archive=root/'Chickamauga-Counter-Readability-1.0.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
    for p in payload+[out/'SHA256.json']:z.write(p,p.relative_to(out).as_posix())
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    assert len([n for n in z.namelist() if n.endswith('.png')])==111
    assert not any(n.endswith(('.dll','.sav')) or n.startswith('A-Nation-Asunder/CSV/') for n in z.namelist())
    for name,h in hashes.items(): assert hashlib.sha256(z.read(name)).hexdigest()==h
receipt={'file':archive.name,'bytes':archive.stat().st_size,'sha256':hashlib.sha256(archive.read_bytes()).hexdigest(),'files':len(payload)+1,'pngFiles':111,'dllIncluded':False,'verified':True}
(out/'package-receipt.json').write_text(json.dumps(receipt,indent=2)+'\n');print(json.dumps(receipt,indent=2))
