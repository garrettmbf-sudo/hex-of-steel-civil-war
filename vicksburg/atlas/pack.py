from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
mod='ANA-Vicksburg/'
dll='Optional-Harmony/Libraries/Ana.VicksAtlas.dll'
art=mod+'Landscape/Vicksburg Campaign Atlas.jpg'
updates={'START HERE.md':Path('README.md'),'ATLAS.md':Path('ATLAS.md'),'Atlas-Checks.txt':Path('Atlas-Checks.txt'),dll:Path('bin/Release/net48/Ana.VicksAtlas.dll')}
new={art:Path('Art/Vicksburg Campaign Atlas.jpg'),'CAMPAIGN-ATLAS.md':Path('CAMPAIGN-ATLAS.md'),**{p.name:p for p in Path('Art').glob('Campaign - *.jpg')}}
full=Path('dist/Vicksburg 1863 - Native Mod 0.4.zip')
delta=Path('dist/Vicksburg 0.4 - Campaign Atlas Update.zip')
with ZipFile('../game.zip') as src, ZipFile(full,'w',ZIP_DEFLATED,compresslevel=7) as dst:
 for e in src.infolist():dst.writestr(e.filename,updates[e.filename].read_bytes() if e.filename in updates else src.read(e.filename))
 for n,p in new.items():dst.write(p,n)
with ZipFile(delta,'w',ZIP_DEFLATED,compresslevel=7) as dst:
 for n in [art,'CAMPAIGN-ATLAS.md']:dst.write(new[n],n)
 dst.write(updates[dll],mod+'Libraries/Ana.VicksAtlas.dll')
with ZipFile('../game.zip') as src,ZipFile(full) as dst,ZipFile(delta) as up:
 assert not dst.testzip() and not up.testzip()
 assert len([n for n in src.namelist() if n.endswith('.sav')])==4
 assert len([n for n in dst.namelist() if n.endswith('.dll')])==5
 assert len(set(dst.namelist()))==len(dst.namelist())
 assert all(dst.read(n)==src.read(n) for n in src.namelist() if n not in updates)
 assert dst.read(art)==up.read(art) and dst.read(dll)==up.read(mod+'Libraries/Ana.VicksAtlas.dll')
 print('ZIP integrity and four exact scenario copies verified.')
