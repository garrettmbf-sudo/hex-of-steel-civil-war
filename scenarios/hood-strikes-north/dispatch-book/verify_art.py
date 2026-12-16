import json,hashlib,re
from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
p=Path('Orders')
base=Path('../staff-polish')
f='FieldMod.cs'
text=(p/f).read_text()
prior=(base/'Orders'/f).read_text()
cut=' public sealed class Desk:MonoBehaviour'
assert text.split(cut)[0].replace('fieldorders.074','fieldorders.073')==prior.split(cut)[0]
for f in ('NativeTile.cs','Replacements.cs','Rules.cs','Scenarios.cs','WagonReturn.cs','Runtime.csproj'):
    assert (p/f).read_bytes()==(base/'Orders'/f).read_bytes()
print('PASS all non-UI order, scope, replacement, and result logic unchanged')
k={a:int(b,0) for a,b in re.findall(r'([A-Z][A-Za-z]+)=(0x[0-9A-F]+|[0-9]+)',(p/'DispatchPalette.cs').read_text())}
def l(c):
    x=[((c>>s)&255)/255 for s in (16,8,0)]
    return sum(a*(b/12.92 if b<=.04045 else ((b+.055)/1.055)**2.4) for a,b in zip((.2126,.7152,.0722),x))
for a,b in (('Parchment','Frame'),('PaleGold','Frame'),('Ink','Parchment'),('Ink','Ledger'),('Green','Ready'),('Green','Hover'),('Muted','Dormant'),('Rust','Ledger'),('Rust','Parchment')):
    A,B=sorted((l(k[a]),l(k[b])))
    assert (B+.05)/(A+.05)>4.5,(a,b)
assert k['RowPitch']>k['RowHeight'] and k['BodyTop']>71+k['HeaderHeight']
for n in (3,4):
    last=k['FirstRow']+(n-1)*k['RowPitch']+k['RowHeight']
    report=k['FirstRow']+n*k['RowPitch']+5
    replacement=report+k['ReportHeight']+7
    bottom=k['BodyTop']+replacement+k['ReplacementHeight']+k['Footer']
    assert last<report and bottom<480,bottom
print('PASS measured text contrast and separated slots in both layouts')
mod='Hood-Strikes-North-Columbia'
original=base/'Package'/mod
manifest=json.loads((original/'Manifest.json').read_text())
assert manifest['modVersion']=='0.7.3'
manifest['modVersion']='0.7.4'
manifest['modDescription']='Columbia and Spring Hill. Period dispatch-book Field Orders panel. Enable HarmonyCore.'
out=Path('Hood-Strikes-North-0.7.4-Dispatch-Book-Update.zip')
dll=p/'bin/Release/netstandard2.1/HSN.FieldOrders.dll'
assert dll.is_file() and dll.read_bytes()!=(original/'Libraries/HSN.FieldOrders.dll').read_bytes()
with ZipFile(out,'w',ZIP_DEFLATED,compresslevel=9) as z:
    z.write('UPDATE FROM 0.7.3.txt')
    z.write(dll,mod+'/Libraries/'+dll.name)
    z.writestr(mod+'/Manifest.json',json.dumps(manifest,indent=2)+'\n')
with ZipFile(out) as z:
    assert z.testzip() is None and len(z.namelist())==3
    assert set(z.namelist())-{'UPDATE FROM 0.7.3.txt'}=={mod+'/Libraries/HSN.FieldOrders.dll',mod+'/Manifest.json'}
    for n in z.namelist()[1:]: assert (original/n.split('/',1)[1]).is_file()
print(out.name,out.stat().st_size,hashlib.sha256(out.read_bytes()).hexdigest())
