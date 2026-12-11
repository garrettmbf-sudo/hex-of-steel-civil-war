"""Regression fixture using a real map and a temporary, case-changed CSV copy."""
import csv,sys,tempfile
from pathlib import Path
from audit_hos_map import audit

save,definitions=map(Path,sys.argv[1:3])
baseline,cells,_,_=audit(save,definitions)
assert baseline['profileMismatchCount']==0,'Use a known profile-matching fixture'
chosen=next(c for c in cells if c['Type']=='River')
with definitions.open(encoding='utf-8-sig',newline='') as f:
    reader=csv.DictReader(f);columns=reader.fieldnames;profiles=list(reader)
for p in profiles:
    if (p['Name'],p['Season'])==(chosen['Name'],chosen['Season']):p['Type']='river'
with tempfile.TemporaryDirectory(prefix='hos-case-check-') as tmp:
    copy=Path(tmp)/'Tiles.csv'
    with copy.open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=columns);writer.writeheader();writer.writerows(profiles)
    report,_,_,differences=audit(save,copy)
    assert any(d['field']=='Type' and d['native']=='River' and d['profile']=='river' for d in differences),'Case-only terrain type difference was concealed'
print('PASS: native River versus template river is reported; source save and CSV unchanged')
