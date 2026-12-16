"""Recreate only the compiler-consumed fields from the compact Columbia layout."""
import json
from pathlib import Path
p=Path('Inputs')
raw=json.loads((p/'columbia-layout.json').read_text())
data=bytes.fromhex(raw['tiles']); names='open woods rough town creek water'.split()
w,h=(raw['starts'][0][k] for k in ('w','h'))
assert len(data)==w*h==1518
cells=[]
for i,n in enumerate(data):
 x,y=divmod(i,h)
 art,span=raw['spans'].get(str(i),[f'HSN Atlas {x:02}-{y:02}',None])
 cells.append(dict(x=x,y=y,t=names[n&7],owner='cs' if n&8 else 'us',
  road=bool(n&16),rail=bool(n&32),bridge=bool(n&64),works=bool(n&128),art=art,span=span))
(p/'columbia.json').write_text(json.dumps([dict(s,cells=cells) for s in raw['starts']],separators=(',',':'))+'\n')
