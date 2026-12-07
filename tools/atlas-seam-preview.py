"""Magnify a matching low-zoom crop to reveal the alpha registration change."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import sys
# Reuse the same native font, art key and tile compositor as the main art plate.
exec((Path(__file__).parent/'painted-board-preview.py').read_text().split('def make_frame',1)[0]
     .replace("root=Path(__file__).resolve().parents[1]","root=Path(__file__).resolve().parents[1]"))
center=coord(next(c for c in d['Cells'] if c.get('Label')=='Snodgrass Hill'))
im=Image.new('RGB',(1180,645),'#262720'); p=ImageDraw.Draw(im)
p.text((34,26),'Chickamauga / joined hexes',font=font('Serif',40),fill=rgb['cream'])
p.text((36,82),'SAME BOARD, SAME CAMERA  •  LOW-ZOOM CROP ENLARGED TO SHOW TILE JOINS',font=font('Sans',15),fill=rgb['faint'])
for x,base,data,title in [(34,oldroot,old,'Before: pinholes and hairline cracks'),(612,root,d,'After: the paint reaches the next hex')]:
 q=panel(base,data,184,149,4.82,center,False,False).resize((552,447),Image.Resampling.NEAREST)
 p.text((x,135),title,font=font('Serif',20),fill=rgb['cream'])
 im.paste(q,(x,174))
im.save(root/'Chickamauga Painted Atlas - Seam Fix.jpg',quality=89,optimize=True)
