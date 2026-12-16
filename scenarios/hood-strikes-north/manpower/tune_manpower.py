"""Apply the 0.7.2 replacement economy to an extracted clean Field Edition."""
import csv, io, json
from pathlib import Path

MOD=Path('Package/Hood-Strikes-North-Columbia')
# Game balance inputs, not present-for-duty figures. Stock healing charges
# truncated (cost * HP restored / max HP / 4).
COSTS = {
    1200: 'reilly henderson casement opdycke lane bradley lowrey govan granbury',
    1080: 'ruger stevenson johnson clayton cheatham stewart bate brown',
    672: 'wilson forrest',
    432: 'cockerill lee-guns spring-battery spring-cs-battery',
    360: 'union-engr cs-engr',
    288: 'schofield cox hood lee stanley wagner spring-cheatham cleburne',
    240: 'wagons',
}
cost={key: points for points, keys in COSTS.items() for key in keys.split()}
assert len(cost)==34
p=MOD/'CSV/Units.csv'
with p.open(newline='',encoding='utf-8') as f:
    src=csv.DictReader(f)
    rows=list(src)
    fields=src.fieldnames
seen=set()
for row in rows:
    key=row['Name'].rsplit(' [',1)[1][:-1]
    assert key not in seen
    row['CustomManpowerCost']=str(cost[key])
    seen.add(key)
assert seen==cost.keys()
with p.open('w',newline='',encoding='utf-8') as f:
    out=csv.DictWriter(f,fieldnames=fields,lineterminator='\n')
    out.writeheader()
    out.writerows(rows)
p=MOD/'Manifest.json'
m=json.loads(p.read_text())
assert m['modVersion'] in {'0.7.1','0.7.2'}
m['modVersion']='0.7.2'
m['modDescription']='Columbia and Spring Hill. Brigade-scale replacement costs. Enable HarmonyCore for Field Command and Field Orders.'
p.write_text(json.dumps(m,indent=2)+'\n')
