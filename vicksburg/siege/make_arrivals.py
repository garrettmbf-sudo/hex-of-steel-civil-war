"""Recreate the embedded arrival manifest from the verified native scenario source."""
import json, sys
from pathlib import Path
campaign=next(m for m in json.loads(Path(sys.argv[1]).read_text()) if m['Key']=='Campaign')
assert (campaign['Columns'],campaign['Rows'])==(63,73)
cells={c['id']:c for c in campaign['Cells']}
out=[]
choices={3949:[3949,3881,3371],3881:[3881,3949,3371],3875:[3881,3949,3371],357:[357,1956],1956:[1956,357],3553:[3553,1956,357]}
for u in campaign['Units']:
    day=u['Round']
    if day<2: continue
    c=cells[u['Pos']]
    i=c['X']*73+c['Y']
    assert (u['Side']=='us' and i in (3949,3881,3875)) or (u['Side']=='cs' and i in (357,1956,3553))
    out.append('|'.join((u['Name'],u['Side'],str(i),str(day),','.join(map(str,choices[i])))))
assert len(out)==len(set(out))==27
Path(sys.argv[2]).write_text('\n'.join(out)+'\n')
