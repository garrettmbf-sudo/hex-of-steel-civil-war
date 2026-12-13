from pathlib import Path
import json,hashlib,zipfile,csv
ROOT=Path(__file__).resolve().parents[1];mod=ROOT/'candidate/ANA-Shiloh-Corinth'
with (mod/'CSV/Tiles.csv').open(encoding='utf-8') as f:names={r['Name'] for r in csv.DictReader(f)}
for p in (mod/'Graphics/Tiles/Summer').glob('SH26 Corinth *.png'):
 if p.stem not in names:p.unlink()
files=sorted(p for p in mod.rglob('*') if p.is_file())
manifest=[dict(path=p.relative_to(mod).as_posix(),bytes=p.stat().st_size,sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for p in files]
(ROOT/'evidence/package-manifest.json').write_text(json.dumps(manifest,indent=2))
out=ROOT/'dist';out.mkdir(exist_ok=True);target=out/'Shiloh - Corinth 0.1 - Illustrated Terrain.zip'
with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
 for p in files:z.write(p,'ANA-Shiloh-Corinth/'+p.relative_to(mod).as_posix())
 for name in ['README.md','CAMPAIGN-OPTIONS.md']:z.write(ROOT/name,name)
with zipfile.ZipFile(target) as z:assert z.testzip() is None
record=dict(file=target.name,bytes=target.stat().st_size,files=len(files),sha256=hashlib.sha256(target.read_bytes()).hexdigest(),zipCRC='PASS')
(ROOT/'evidence/package.json').write_text(json.dumps(record,indent=2));print(json.dumps(record))
