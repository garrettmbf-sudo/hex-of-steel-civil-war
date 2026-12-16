from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
from hashlib import sha256
import sys
base=Path(sys.argv[1]).resolve()
sys.path.insert(0,str(base))
from audit_hos_map import audit,read_document
mod='Hood-Strikes-North-Columbia'
out=Path('work/Package')/mod
def native(p):
    d,*_=read_document(p)
    def scalar(o):return {d.clean(k):d.deref(v) for k,v in d.deref(o)['fields'].items()}
    m=next(scalar(o) for o in d.objects.values() if isinstance(o,dict) and o.get('class')=='Map')
    units={}
    for i,n in enumerate(m['TilesTable']):
        t=scalar(n); u=t['GroundUnit']
        if not u:continue
        v=scalar(u)
        key=v['Name'].rsplit('[',1)[-1][:-1]
        assert key not in units
        units[key]=(divmod(i,m['SizeY']),v)
    return m,units
scenarios=['HSN Carry Lab - 1 Columbia','HSN Carry Lab - 2 Spring Hill']
for idx,(lab,original) in enumerate(zip(scenarios,('HSN - Columbia Field Trial - Union','HSN - Spring Hill - Union'))):
    path=out/'Maps'/(lab+'.sav'); prior=base/'Package'/mod/'Maps'/(original+'.sav')
    m,u=native(path); p,v=native(prior)
    assert audit(path)[1]==audit(prior)[1]
    assert m['FileName']==lab and m['ScenarioName']==p['ScenarioName']
    assert m['IsCampaign'] and not p['IsCampaign'] and not m['NextMap2'] and not m['NextMap2Defeat']
    assert m['NumberOfTurnsToWin']==(1 if not idx else 10)
    expected=scenarios[1] if not idx else ''
    assert m['NextMap']==expected==m['NextMapDefeat']
    assert u.keys()==v.keys() and all(u[k][0]==v[k][0] and u[k][1]['ID']==v[k][1]['ID'] and not u[k][1]['IsCoreUnit'] for k in u)
    if not idx:
        r=u['reilly'][1];assert r['CurrHP']==4 and r['CurrAmmo']==0 and r['NoAmmoTurn1']
    else:
        assert u['reilly'][0]==(15,27) and u['reilly'][1]['CurrHP']==v['reilly'][1]['CurrHP']
    print('PASS',lab,'authored grid and stable placement; separate lab links verified')
p=Path('Hood-Strikes-North-Reilly-Carry-Lab.zip')
with ZipFile(p,'w',ZIP_DEFLATED) as z:
    z.write('INSTALL.txt','START HERE - CARRY LAB.txt')
    z.write('bin/Release/netstandard2.1/HSN.CarryLab.dll',mod+'/Libraries/HSN.CarryLab.dll')
    for s in scenarios:z.write(out/'Maps'/(s+'.sav'),mod+'/Maps/'+s+'.sav')
with ZipFile(p) as z:
    assert z.testzip() is None and len(z.namelist())==4
print(p.name,p.stat().st_size,sha256(p.read_bytes()).hexdigest())
