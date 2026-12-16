from pathlib import Path
import hashlib,json,os
from zipfile import ZipFile,ZIP_DEFLATED
from audit_hos_map import audit,read_document
MOD='Hood-Strikes-North-Columbia'
old=Path(os.environ.get('HSN_072_BASE','../manpower/Package'))/MOD
new=Path('Package')/MOD
def native(path):
    d,*_=read_document(path)
    def scalar(o):return {d.clean(k):d.deref(v) for k,v in d.deref(o)['fields'].items()}
    def objs(name):return [scalar(o) for o in d.objects.values() if isinstance(o,dict) and o.get('class')==name]
    m,=objs('Map')
    game,=objs('GameSettings')
    players=objs('Player')
    u={}
    for i,n in enumerate(m['TilesTable']):
        t=scalar(n)
        if not t['GroundUnit']:continue
        r=scalar(t['GroundUnit'])
        u[divmod(i,m['SizeY'])]={k:r[k] for k in ('Name','ID','CurrHP','MaxHP','CurrMP','CurrAutonomy','CurrAmmo','MaxAmmo','CustomManpowerCost','FacingRotation','IsCoreUnit','IsReserve','OwnerName')}
    return m,players,u,game
files={f.relative_to(new) for f in new.rglob('*') if f.is_file()}
assert files=={p.relative_to(old) for p in old.rglob('*') if p.is_file()}
assert json.loads((new/'Manifest.json').read_text())['modVersion']=='0.7.3'
changes={Path('Manifest.json'),Path('Libraries/HSN.FieldOrders.dll')}
for p in (new/'Maps').glob('*.sav'):
    f=p.relative_to(new)
    m,p1,u,g=native(p)
    m0,p0,u0,g0=native(old/f)
    assert len(p1)==len(p0)==2 and sorted((x['Country'],x['IsComputer'],x['ManpowerAvailable']) for x in p1)==sorted((x['Country'],x['IsComputer'],x['ManpowerAvailable']) for x in p0)
    assert u==u0 and g==g0 and audit(p)[1]==audit(old/f)[1]
    for k in ('FileName','ScenarioName','SizeX','SizeY','NumberOfTurnsToWin','IsCampaign','NextMap','NextMap2','NextMapDefeat','NextMap2Defeat','ScenarioVictoryText','ScenarioDefeatText'):
        assert m[k]==m0[k],k
    b=m['ScenarioDescription']
    assert len(b)<550 and b!=m0['ScenarioDescription'] and 'WIN CONDITION' in b and 'OPENING' in b
    changes.add(f)
    print('PASS',p.stem,'new briefing; same tiles, roster, result rules and replacement costs')
assert len(changes)==6
assert {p for p in files if (old/p).read_bytes()!=(new/p).read_bytes()}==changes
out=Path('Hood-Strikes-North-0.7.3-Update-from-0.7.2.zip')
with ZipFile(out,'w',ZIP_DEFLATED,compresslevel=9) as z:
    z.write('UPDATE FROM 0.7.2.txt')
    for p in sorted(changes):z.write(new/p,MOD+'/'+p.as_posix())
with ZipFile(out) as z:
    assert z.testzip() is None
    ns=set(z.namelist())
    assert len(ns)==7
    for p in files:
        n=MOD+'/'+p.as_posix()
        assert (z.read(n) if n in ns else (old/p).read_bytes())==(new/p).read_bytes()
print(f'PASS 0.7.3 update reconstructs the suite exactly. {len(files)-len(changes)} unchanged files.')
print(out.name,out.stat().st_size,hashlib.sha256(out.read_bytes()).hexdigest())
