from pathlib import Path
import json, hashlib, zipfile
ROOT=Path(__file__).resolve().parents[1]
mod=ROOT/'candidate/ANA-Coffeeville-Terrain'
files=sorted(p for p in mod.rglob('*') if p.is_file())
manifest=[dict(path=p.relative_to(mod).as_posix(),bytes=p.stat().st_size,sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for p in files]
(ROOT/'evidence/package-manifest.json').write_text(json.dumps(manifest,indent=2))
out=ROOT/'dist';out.mkdir(exist_ok=True)
target=out/'Coffeeville 0.1 - Illustrated Terrain Study.zip'
with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
 for p in files:z.write(p,'ANA-Coffeeville-Terrain/'+p.relative_to(mod).as_posix())
 z.write(ROOT/'README.md','README.md')
with zipfile.ZipFile(target) as z:
 assert z.testzip() is None
print(json.dumps(dict(file=str(target),bytes=target.stat().st_size,files=len(files),sha256=hashlib.sha256(target.read_bytes()).hexdigest()),indent=2))
