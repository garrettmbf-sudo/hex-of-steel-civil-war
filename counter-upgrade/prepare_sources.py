"""Acquire only unchanged pinned inputs already published in the base repository."""
import hashlib, io, json, zipfile
from pathlib import Path
from urllib.request import urlopen

root=Path(__file__).resolve().parent
catalog=json.loads((root/'source-inputs.json').read_text())
for rec in catalog['files']:
    url=f"https://raw.githubusercontent.com/{catalog['repository']}/{catalog['ref']}/{rec['path']}"
    data=urlopen(url,timeout=90).read()
    git=hashlib.sha1(b'blob '+str(len(data)).encode()+b'\0'+data).hexdigest()
    if len(data)!=rec['size'] or git!=rec['sha']: raise ValueError('Pinned input mismatch: '+rec['path'])
    if rec['path'].endswith('.zip'):
        with zipfile.ZipFile(io.BytesIO(data)) as archive:
            mapping=[n for n in archive.namelist() if n.endswith('/commanders.csv')]
            if len(mapping)!=1:raise ValueError('Ambiguous handoff mapping')
            prefix=mapping[0].rsplit('/',1)[0]+'/'
            hashes=json.loads(archive.read(prefix+'SHA256.json'))
            selected=[n for n in archive.namelist() if n.startswith(prefix+'Cutouts/') and not n.endswith('/')]
            selected += [prefix+n for n in ('commanders.csv','SHA256.json')]
            for name in selected:
                relative=Path(name[len(prefix):])
                if relative.is_absolute() or '..' in relative.parts: raise ValueError('Unsafe archive path')
                raw=archive.read(name)
                if relative.as_posix() in hashes and hashlib.sha256(raw).hexdigest()!=hashes[relative.as_posix()]:raise ValueError('Portrait hash mismatch')
                out=root/'source/Portraits'/relative;out.parent.mkdir(parents=True,exist_ok=True);out.write_bytes(raw)
    else:
        out=root/'source/Art'/Path(rec['path']).name;out.parent.mkdir(parents=True,exist_ok=True);out.write_bytes(data)
    print('Verified input:',rec['path'])
