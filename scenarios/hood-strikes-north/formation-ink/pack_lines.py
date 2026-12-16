from pathlib import Path
from hashlib import sha256
from zipfile import ZipFile,ZIP_DEFLATED
import json,os
B=Path(os.environ.get('HSN_FIELD_BASE', '../polished/Port/Runtime'))
ours=Path('Port/Runtime')
assert set(p.name for p in ours.iterdir())-set(p.name for p in B.iterdir())=={'SeamEngraving.cs'}
for p in B.iterdir():
 if p.is_file() and p.name not in ('MapMarks.cs','LinePressureMod.cs'):assert p.read_bytes()==(ours/p.name).read_bytes(),p
a=(B/'LinePressureMod.cs').read_text();b=(ours/'LinePressureMod.cs').read_text()
assert a.split('  static Map Active(){',1)[1].split('  static bool BeforeBar(',1)[0]==b.split('  static Map Active(){',1)[1].split('  // The drawing caller',1)[0]
guard='if(!Pressure.ShowEnemy(grade,Visible(a),Visible(b)))continue;'
assert guard in a and guard in b and 'if(!g.Joined[i,j])continue;' in b
assert '2*__1-pos' not in b and 'BeforeBar' not in b
m=(ours/'MapMarks.cs').read_text();old=(B/'MapMarks.cs').read_text()
assert m.split('private static bool OwnVisible(')[1]==old.split('private static bool OwnVisible(')[1]
print('PASS pressure and fog logic unchanged; visual renderer uses already joined endpoints')
mod='Hood-Strikes-North-Columbia'
manifest={'modName':'Hood Strikes North: Field Edition','modVersion':'0.7.6','supportedGameVersion':'8.5.2+','modAuthor':'Hex of Iron','dependencies':'None','modDescription':'Columbia and Spring Hill. Spring Hill map art, Dispatch Book, and engraved battle-line markers. Enable HarmonyCore.'}
z=Path('Hood-Strikes-North-0.7.6-Formation-Ink-Update.zip')
with ZipFile(z,'w',ZIP_DEFLATED,compresslevel=9) as f:
 f.write('UPDATE FROM 0.7.5.txt')
 f.writestr(mod+'/Manifest.json',json.dumps(manifest,indent=2)+'\n')
 f.write('Port/bin/Release/netstandard2.1/HSN.FieldCommand.dll',mod+'/Libraries/HSN.FieldCommand.dll')
with ZipFile(z) as f:
 assert f.testzip() is None and len(f.namelist())==3
 assert not any(n.endswith('.sav') or n.endswith('HSN.FieldOrders.dll') for n in f.namelist())
print(z.name,z.stat().st_size,sha256(z.read_bytes()).hexdigest())
