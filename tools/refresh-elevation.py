"""Read only the official USGS exported GeoTIFF and sample every source hex."""
from pathlib import Path
import json,sys,statistics
from PIL import Image
from pyproj import Transformer
root=Path(__file__).resolve().parents[1]
board=json.loads((Path(sys.argv[1])/'board.json').read_text())
t=Image.open(sys.argv[2]);sx,sy,_=t.tag_v2[33550];_,_,_,west,north,_=t.tag_v2[33922]
ox,oy,u=board['project']; inv=Transformer.from_crs(32616,4326,always_xy=True)
rows={}
for h in board['hexes']:
 x,y=inv.transform(ox+h['x']*u,oy-h['y']*u)
 px=int((x-west)/sx);py=int((north-y)/sy)
 assert 0<=px<t.width and 0<=py<t.height, h['id']
 value=t.getpixel((px,py));assert 150<value<500
 rows[h['id']]=int(round(value*3.28084))
(root/'tools/Data/Elevation.json').write_text(json.dumps({'source':'https://elevation.nationalmap.gov/arcgis/rest/services/3DEPElevation/ImageServer','feet':rows},separators=(',',':'))+'\n')
print(len(rows),'USGS heights, ft',min(rows.values()),max(rows.values()),'median absolute correction',statistics.median(abs(h['z']-rows[h['id']]) for h in board['hexes']))
