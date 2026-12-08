"""Pack the complete 0.6.18 core and the small patch for an existing 0.6.15 core."""
import json,sys
from pathlib import Path
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
base,core,colors,dll,dist=map(Path,sys.argv[1:])
root='The-Gates-of-Georgia/'
def read(path):
    with ZipFile(path) as z:
        if z.testzip() is not None:raise RuntimeError(f'Damaged input: {path}')
        return {x.filename:z.read(x) for x in z.infolist() if not x.is_dir()}
b,c,flags=map(read,(base,core,colors))
m=root+'Manifest.json'
cfg=json.loads(c[m]);cfg['modVersion']='0.6.18'
cfg['modDescription']='Atlanta 1864 single-player campaign: north-up presentation and faction colors built in.'
assert len(flags)==2 and all(n.startswith(root+'Graphics/Flags/GOG ') for n in flags)
update={**flags,m:(json.dumps(cfg,indent=2)+'\n').encode(),root+'Libraries/Gates.Arrivals.dll':dll.read_bytes()}
def pack(name, files):
    with ZipFile(dist/f'Atlanta-0.6.18-North-Up-{name}.zip','w') as z:
        for key,data in sorted(files.items()):
            f=ZipInfo(key,(2026,12,8,0,0,0));f.create_system=3;f.external_attr=0o100644<<16
            z.writestr(f,data,compress_type=ZIP_DEFLATED,compresslevel=9)
full=b|c|update
# Separate parts are ordinary independent ZIPs, not a spanned archive.
# Split largest-first to stay within the repository connector transport cap.
parts=[{},{}]; size=[0,0]
for key,value in sorted(full.items(),key=lambda item:(-len(item[1]),item[0])):
    i=min(range(2),key=size.__getitem__);parts[i][key]=value;size[i]+=len(value)
for i,files in enumerate(parts,1):
    pack(f'Full-{i}-of-2',files)
pack('Update',update)
