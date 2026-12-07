"""Screen-space alpha regression for the native lattice; this is not a Unity client run."""
import json,sys
from PIL import Image,ImageDraw,ImageFilter,ImageChops
from pathlib import Path
root=Path(__file__).resolve().parents[1]
old=Path(sys.argv[1]) if len(sys.argv)>1 else None
cells=json.loads((root/'tools/Data/Chickamauga.json').read_text())['Cells']
folder=Path('A-Nation-Asunder/Graphics/Tiles/Summer')
variants=list((root/folder).glob('ANA *.png'))
assert len(variants)==114
base=Image.open(root/folder/'ANA Meadow.png').convert('RGBA').getchannel('A')
for p in variants:
 with Image.open(p) as a:
  # All textures must have exactly the same registered opacity footprint.
  assert ImageChops.difference(a.convert('RGBA').getchannel('A'),base).getbbox() is None,p.name
def pixels(mask,zoom):
 w,h,k=round(166*zoom),round(164*zoom),round(zoom*mask.width/330)
 tex=mask.resize((k,k),Image.Resampling.LANCZOS).point(lambda a:255 if a>=240 else 0)
 actual=Image.new('L',(w,h));expected=Image.new('L',(w,h));d=ImageDraw.Draw(expected)
 ideal=[(-4.42*2/3,0),(-4.42/3,-2.55),(4.42/3,-2.55),(4.42*2/3,0),(4.42/3,2.55),(-4.42/3,2.55)]
 for c in cells:
  x=(4.42*c['X']+5)*zoom;y=(155-5.1*(c['Y']+.5*(c['X']%2==0)))*zoom
  a,b=round(x)-k//2,round(y)-k//2
  actual.paste(255,(a,b,a+k,b+k),tex)
  d.polygon([(x+px*zoom,y+py*zoom) for px,py in ideal],fill=255)
 return ImageChops.subtract(expected.filter(ImageFilter.MinFilter(5)),actual).histogram()[255]
zooms=[4.82,8.88,19,29]
after={z:pixels(base,z) for z in zooms}
before={}
if old:
 with Image.open(old/folder/'ANA Meadow.png') as a:ref=a.convert('RGBA').getchannel('A')
 before={z:pixels(ref,z) for z in zooms}
assert not any(after.values()),after
print(json.dumps({'nativeCellPitch':[4.42,5.1],'registeredTileFootprints':len(variants),
 'interiorUnderfillPixelsBefore':before,'interiorUnderfillPixelsAfter':after,'nativeClientObserved':False},indent=2))
