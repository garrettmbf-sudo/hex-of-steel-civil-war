"""Build the display-only surveyed height ledger from the exact native map."""
import json,sys
from pathlib import Path
b=json.loads(Path(sys.argv[1]).read_text())
rows=b['Rows'];cols=b['Columns']
assert (cols,rows)==(35,30)
v=[0]*(cols*rows)
for c in b['Cells']:
    i=c['X']*rows+c['Y']
    assert not v[i] and 500<=int(c['z'])<=1700
    v[i]=round(c['z'])
assert sum(x!=0 for x in v)==1015
out='// Generated from the registered Chickamauga board. Display only.\npublic sealed partial class LandscapeMod\n{\n    static readonly short[] GroundElevation = {\n'
out+='\n'.join('        '+','.join(map(str,v[i:i+rows]))+',' for i in range(0,len(v),rows))
out+='\n    };\n}\n'
Path(sys.argv[2]).write_text(out)
