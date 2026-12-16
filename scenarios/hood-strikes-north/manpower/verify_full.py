import csv,json,hashlib
import os
from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
from audit_hos_map import audit,read_document
from PIL import Image
import numpy as np
M=Path('Package/Hood-Strikes-North-Columbia')
prior=Path(os.environ.get('HSN_071_BASE','../polished/Package/Hood-Strikes-North-Columbia'))
def native(p):
    d,*_=read_document(p)
    def scalar(o):return {d.clean(k):d.deref(v) for k,v in d.deref(o)['fields'].items()}
    def objs(name):return [scalar(o) for o in d.objects.values() if isinstance(o,dict) and o.get('class')==name]
    m,=objs('Map')
    players=objs('Player')
    units={}
    for i,n in enumerate(m['TilesTable']):
        t=scalar(n)
        if not t['GroundUnit']:continue
        v=scalar(t['GroundUnit'])
        key=v['Name'].rsplit('[',1)[-1][:-1]
        assert key not in units
        units[key]=(divmod(i,m['SizeY']),v)
    return m,players,units
with (M/'CSV/Units.csv').open() as f, (prior/'CSV/Units.csv').open() as g:
  a,b=list(csv.DictReader(f)),list(csv.DictReader(g))
  assert len(a)==len(b)==34
  for u,v in zip(a,b):
    assert u['CustomManpowerCost']!='0'
    assert {k:x for k,x in u.items() if k!='CustomManpowerCost'}=={k:x for k,x in v.items() if k!='CustomManpowerCost'}
  costs={u['Name'].rsplit('[',1)[-1][:-1]:int(u['CustomManpowerCost']) for u in a}
assert json.loads((M/'Manifest.json').read_text())['modVersion']=='0.7.2'
assert {f.relative_to(M) for f in M.rglob('*') if f.is_file()}=={f.relative_to(prior) for f in prior.rglob('*') if f.is_file()}
for p in sorted((M/'Maps').glob('*.sav')):
    old=prior/'Maps'/p.name
    m,s,u=native(p); q,_,v=native(old)
    assert audit(p)[1]==audit(old)[1] and u.keys()==v.keys()
    assert sorted(x['ManpowerAvailable'] for x in s)==[120,120] and all(x['BonusManpower']==0 for x in s)
    assert m['NumberOfDaysThatGoesByPerTurn']==0 and m['InitializedManpower'] and not m['DisableManpower']
    for k in ('ScenarioName','ScenarioDescription','NumberOfTurnsToWin','IsCampaign','NextMap','NextMapDefeat','NextMap2','NextMap2Defeat'):
        assert m[k]==q[k]
    for k in u:
        (p1,a),(p2,b)=u[k],v[k]
        assert p1==p2 and a['CustomManpowerCost']==costs[k] and b['CustomManpowerCost']==0
        for f in ('FacingRotation','ID','CurrHP','MaxHP','CurrAmmo','MaxAmmo','IsCoreUnit','CurrMP','MaxMP','CurrAutonomy','MaxAutonomy','SoftDamage','Range','FilterType'):
            assert a[f]==b[f],(k,f)
    print('PASS',m['ScenarioName'],'manpower settings on authored counters, unchanged map and roster')
worst=changed=0
for p in M.rglob('*'):
    if not p.is_file():continue
    old=prior/p.relative_to(M)
    if p.read_bytes()==old.read_bytes():continue
    if p.suffix=='.sav' or p.name in {'Manifest.json','Units.csv'}:continue
    assert '/Graphics/Tiles/Summer/' in p.as_posix() and p.name.startswith('HSN ') and p.suffix=='.png'
    i,j=[np.array(Image.open(o).convert('RGBA')) for o in (p,old)]
    assert i.shape==j.shape
    assert np.array_equal(i[:,:,3]>0,j[:,:,3]>0) and np.array_equal(i[:,:,3]==255,j[:,:,3]==255)
    assert np.array_equal(i[i[:,:,3]>0,:3],j[j[:,:,3]>0,:3])
    worst=max(worst,int(np.abs(i[:,:,3].astype('int16')-j[:,:,3]).max()));changed+=1
assert worst<=8
print(f'PASS full original file inventory; all DLLs and counters byte-identical; {changed} terrain PNGs compacted; maximum edge alpha difference {worst}/255')
path=Path('Hood-Strikes-North-Field-Edition-0.7.2-Full.zip')
root=Path('Package')
with ZipFile(path,'w',ZIP_DEFLATED,compresslevel=9) as z:
    for f in sorted(root.rglob('*')):
        if f.is_file():z.write(f,f.relative_to(root))
with ZipFile(path) as z:
    ns=z.namelist()
    assert z.testzip() is None and len(ns)==len(set(ns))
    assert sum(n.endswith('.sav') for n in ns)==4
    assert {Path(n).name for n in ns if n.endswith('.dll')}=={'HSN.FieldCommand.dll','HSN.FieldOrders.dll'}
print(path.name,path.stat().st_size,hashlib.sha256(path.read_bytes()).hexdigest())
