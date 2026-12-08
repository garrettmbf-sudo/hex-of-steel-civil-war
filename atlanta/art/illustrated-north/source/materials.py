"""Extract only local paint swatches from the supplied artwork. No labels or geography."""
from PIL import Image,ImageDraw
from pathlib import Path
import sys
a,b=map(Path,sys.argv[1:]); b.mkdir(parents=True,exist_ok=True)
def crop(name,box,out):
    src=Image.open(a/(name+'.jpg'))
    k=src.width/704
    im=src.crop(tuple(round(x*k) for x in box))
    im.save(b/(out+'.png'),optimize=True)
for i,box in enumerate(((139,18,166,47),(198,11,226,43),(291,11,317,43),(515,26,544,59),
                        (553,12,581,43),(67,48,93,83),(161,73,191,104),(607,26,633,55))):
    crop('woodland-slope',box,'oak-'+str(i))
crop('dalton-ridges-illustrated',(172,123,192,147),'stone')
crop('dalton-town',(309,300,324,336),'shingles')
crop('bridge-crossing',(315,345,329,358),'timber')
