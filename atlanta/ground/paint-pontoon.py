"""Draw an original pontoon overlay at the mapped Lay's Ferry deck, not to scale."""
import json
import math
import sys
from pathlib import Path
from PIL import Image, ImageDraw

geo=Path(sys.argv[1])
stage=json.loads((geo/'registered-theater.json').read_text())
gate=json.loads((geo/'registered-corridors.json').read_text())['crossings']['lays-ferry']
p=stage['cells_easting_northing_height_m']
x,y=gate['edge_intersection_m']
# The game sprite's positive X is projected south, positive Y east.
scale=512/(1828.8*6.12/5.1)
cx=256+(p[2770][1]-y)*scale
cy=256+(p[2770][0]-x)*scale
de=p[2770][0]-p[2703][0];dn=p[2770][1]-p[2703][1]
d=math.hypot(de,dn)
dx,dy=-dn/d,-de/d
im=Image.new('RGBA',(512,512))
g=ImageDraw.Draw(im)
def pts(pairs):return [(cx+dx*a-dy*b,cy+dy*a+dx*b) for a,b in pairs]
def shape(poly,c):g.polygon(pts(poly),fill=c)
def stroke(line,c,width):g.line(pts(line),fill=c,width=width)
for a in (-29,-15,-1,13,27):
    # Each hull projects beyond the timber deck; no piers or trusses.
    shape([(a-4,-16),(a-7,-9),(a-7,10),(a,18),(a+6,10),(a+6,-9)],
          '#334641')
    shape([(a-3,-12),(a-5,-8),(a-5,8),(a,13),(a+4,7),(a+4,-8)],
          '#8b7760')
    stroke([(a-1,-10),(a-1,10)],'#6f604b',1)
shape([(-41,-8),(40,-8),(41,8),(-40,8)],'#504232')
shape([(-40,-6),(39,-6),(39,6),(-40,6)],'#c1a27a')
for a in range(-39,40,3):
    stroke([(a,-6),(a,6)],'#7c6247',1)
stroke([(-40,-7),(39,-7)],'#e2c59a',2)
stroke([(-40,7),(39,7)],'#8d6e4d',2)
im.save(sys.argv[2],optimize=True)
