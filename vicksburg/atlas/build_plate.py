#!/usr/bin/env python3
"""Compile the owned Foundry terrain + scenery into a registered, north-up texture.

Usage: python build_plate.py NATIVE_MAPS_JSON FLAT_WEBP WATERFRONT_JSON MOD_ROOT OUTPUT
The exported board, not the scenery, controls all gameplay. SVG/PSD not required.
"""
import argparse,json,math
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance
import numpy as np

p=argparse.ArgumentParser(description=__doc__)
for key in ['maps','terrain','waterfront','mod','output']:p.add_argument(key,type=Path)
p.add_argument('--underpainting',type=Path)
p.add_argument('--scale',type=int,choices=(2,3),default=2)
args=p.parse_args()
stage=next(x for x in json.loads(args.maps.read_text()) if x['Key']=='Assaults')
art=json.loads(args.waterfront.read_text())
assert (stage['Columns'],stage['Rows'],stage['Yards'])==(60,48,450)
cells=stage['Cells']
named={c['Label']:c for c in cells if c.get('MajorWork')}
assert len(cells)==2850 and len(named)==9 and sum(c['Works'] for c in cells)==40
source=Image.open(args.terrain).convert('RGB')
assert source.size==(2000,2180)
K=args.scale
target=(source.width*K,source.height*K)
pic=Image.open(args.underpainting).convert('RGB') if args.underpainting else source.resize(target,Image.Resampling.BICUBIC)
if pic.size!=target:raise ValueError(f'Wrong registered underpainting size: {pic.size}')
if not args.underpainting:
 # Supplement the original registered painting with finely shaded ground grain.
 # This is surface art, not additional surveyed relief or movement terrain.
 pic=ImageEnhance.Color(pic).enhance(.85)
 pic=ImageEnhance.Contrast(pic).enhance(.80)
 pic=pic.filter(ImageFilter.UnsharpMask(radius=1.1,percent=75,threshold=4))
 rgb=np.array(pic,dtype=np.uint8)
 rng=np.random.default_rng(18630518)
 grain=np.asarray(Image.fromarray(rng.standard_normal((1229,1111),dtype=np.float32)).resize(pic.size,Image.Resampling.BICUBIC))
 for y in range(0,pic.height,128):
  strip=rgb[y:y+128].astype(np.float32)
  land=np.clip((strip[:,:,0]-strip[:,:,2]-3)/42,0,1)
  rgb[y:y+128]=np.clip(strip+(grain[y:y+128]*land*3.7)[:,:,None],0,255).astype(np.uint8)
 pic=Image.fromarray(rgb)
draw=ImageDraw.Draw(pic,'RGBA')
def points(pts):return [(x*K,y*K) for x,y in pts]
def line(pts,col,width):draw.line(points(pts),col,width=max(1,round(K*width)),joint='curve')
def poly(pts,col):draw.polygon(points(pts),col)
def tone(hexstr):
 s=hexstr.lstrip('#');return tuple(bytes.fromhex(s))
def geometry(x,y,angle):
 co,si=math.cos(angle),math.sin(angle)
 return lambda u,v:(x+u*co-v*si,y+u*si+v*co)

# Grounded wharf decking: owned registered small scenery, not ports or crossings.
for x,y,length,width in art['piers']:
 poly([(x+1,y+1),(x-length,y+1),(x-length-2,y+width),(x+1,y+width+1)],(22,36,36,160))
 poly([(x,y-1),(x-length,y-1),(x-length,y+width-1),(x,y+width-1)],'#958364')
 for i in range(round(length)):
  line([(x-i,y-1),(x-i,y+width-1)],(59,47,34,124),.55)
 line([(x-length,y-1),(x,y-1)],'#b2a286',.75)

pal={'court':('#716d60','#a19b84'),'church':('#53594b','#8a8974'),'house':('#51453a','#887260'),
     'brick':('#643d33','#a06c51'),'warehouse':('#5d4737','#8d7353'),'depot':('#5c513d','#a08a62')}
for x,y,a,b,h,kind,angle in sorted(art['homes'],key=lambda a:a[1]):
 g=geometry(x,y,angle)
 n,f=pal[kind]
 fpts=[g(-a,-b),g(a,-b),g(a,b),g(-a,b)]
 dx,dy=h*.49,h*.41
 poly(fpts[:2]+[(u+dx,v+dy) for u,v in fpts[2:]],(36,28,18,110))
 for t,ink in [((-a,-b,a,0),n),((-a,0,a,b),f)]:
  aa,bb,cc,dd=t
  poly([g(aa,bb),g(cc,bb),g(cc,dd),g(aa,dd)],ink)
 line([g(-a,0),g(a,0)],(225,202,158,146),.6)
 line([g(-a,b),g(a,b)],(35,28,24,200),.75)
 if args.underpainting:
  # Shingle seams and the eave / side wall read in close zoom only.
  for j in range(1,4):
   t=-b+b*j/4
   line([g(-a,t),g(a,t)],(213,197,162,80),.31)
   line([g(-a,-t),g(a,-t)],(59,48,37,85),.31)
  line([g(-a,b+.65),g(a,b+.65)],(206,167,113,170),.45)
 
 if kind in ('church','court'):
  poly([g(-1.4,-1.4),g(1.4,-1.4),g(1.4,1.4),g(-1.4,1.4)],'#b8a282')
  poly([g(-.7,-.7),g(.7,-.7),g(.7,.7),g(-.7,.7)],'#544c3c')

def trench(pts,strength=1.):
 line([(x+1.5,y+1.4) for x,y in pts],(36,29,21,158),5.0*strength)
 line(pts,'#846245',4.5*strength)
 line([(x-.7,y-.8) for x,y in pts],'#b69059',1.45*strength)
 line([(x+.5,y+.7) for x,y in pts],(72,48,34,215),.9*strength)

# The existing, registered perimeter trace and nine anchored interpretive
# symbols. Shapes are illustrative, not the works' surveyed footprints.
for segment in art['scenicWorks']:trench(segment,.68)
for name,c in named.items():
 x,y=c['x'],c['y']
 aim=(-1.72 if name=='Fort Hill' else .9 if name=='South Fort' else -.25 if name=='Stockade Redan' else .15)
 g=geometry(x,y,aim)
 if 'Redan' in name or name=='Salient Work':
  outline=[(-7,-9),(2,-9),(12,0),(2,9),(-7,9)]
 elif 'Lunette' in name:
  outline=[(-9,-10),(2,-10),(10,-6),(10,6),(2,10),(-9,10)]
 else:
  outline=[(-9,-9),(8,-9),(10,-5),(10,7),(6,9),(-9,9),(-9,-9)]
 poly([g(u,v) for u,v in outline],(105,74,47,172))
 trench([g(u,v) for u,v in outline])
 line([g(-6,-5),g(-6,4)],'#a48455',1.7)

args.output.mkdir(exist_ok=True,parents=True)
sheet=pic
sheet.save(args.output/('Vicksburg Assaults Ground.jpg' if args.underpainting else 'Vicksburg Assaults Atlas HD.jpg'), quality=83,subsampling=2,optimize=True)
# Source-art render demonstrating the registration at overview and close scale.
# Unit positions, counters and names come from the exported native scenario.
fontpath='/usr/share/fonts/truetype/dejavu/'
def font(s,b=False):return ImageFont.truetype(fontpath+('DejaVuSerif-Bold.ttf' if b else 'DejaVuSerif.ttf'),s)
def proof(bounds,scale,caption,filename,show_units):
 a,b,c,d=bounds;w,h=round((c-a)*scale),round((d-b)*scale)
 out=Image.new('RGB',(w+40,h+110),'#e8dcc1')
 out.paste(sheet.crop(tuple(v*K for v in bounds)).resize((w,h),Image.Resampling.LANCZOS),(20,88))
 dd=ImageDraw.Draw(out,'RGBA')
 def pt(x,y):return 20+(x-a)*scale,88+(y-b)*scale
 overlays=Image.new('RGBA',(w,h));gl=ImageDraw.Draw(overlays,'RGBA')
 for t in cells:
  x,y=t['x'],t['y']
  if a-25<x<c+25 and b-25<y<d+25:
   v=[((x-a+24*math.cos(math.radians(30+i*60)))*scale,(y-b+24*math.sin(math.radians(30+i*60)))*scale) for i in range(7)]
   gl.line(v,(228,219,189,75),width=1)
 out.paste(overlays,(20,88),overlays)
 byid={t['id']:t for t in cells}
 if show_units:
  for unit in stage['Units']:
   t=byid[unit['Pos']];x,y=t['x'],t['y']
   if unit['Round']!=1 or not(a+20<x<c-20 and b+20<y<d-20):continue
   side='ANA Union' if unit['Side']=='us' else 'ANA Confederacy'
   path=args.mod/'Graphics'/'Units'/side/(unit['Name']+'.png')
   if not path.is_file():continue
   icon=Image.open(path).convert('RGBA')
   icon=icon.crop(icon.getbbox())
   m=round(29*scale);icon.thumbnail((m,m),Image.Resampling.LANCZOS)
   u,v=pt(x,y);out.paste(icon,(round(u-icon.width/2),round(v-icon.height/2)),icon)
 for t in cells:
  name=t.get('Label');x,y=t['x'],t['y']
  if not name or not(a+20<x<c-75/scale and b+23<y<d-12):continue
  if not (t.get('MajorWork') or name in ['Vicksburg Courthouse','De Soto Point','Chickasaw Bayou approach']):continue
  shifts={'Great Redoubt':(-12,20),'Third Louisiana Redan':(9,-15),'Second Texas Lunette':(8,-14),
          'Railroad Redoubt':(8,12),'Stockade Redan':(9,-16)}
  dx,dy=shifts.get(name,(6,-12));u,v=pt(x,y)
  dd.text((u+dx,v+dy),name,font=font(13 if scale<1 else 16,True),fill='#fbefd3',stroke_width=2,stroke_fill='#362d23')
 dd.text((20,15),'A NATION ASUNDER   /   VICKSBURG 1863',font=font(23,True),fill='#2a2b23')
 dd.text((20,52),caption,font=font(15),fill='#584b39')
 dd.text((w-12,106),'N',font=font(23,True),fill='#fff0cf',stroke_fill='#332d24',stroke_width=2)
 dd.polygon([(w-3,135),(w-11,154),(w-3,150),(w+5,154)],fill='#fff0cf',outline='#332d24')
 dd.rectangle((19,87,w+20,h+88),outline='#534b36',width=2)
 out.save(args.output/filename,quality=87,optimize=True)
proof((0,0,2000,2180),.65,'THE ASSAULTS   ·   450 yards per hex   ·   Registered art proof, not a Steam screenshot','Ground Assaults - north-up.jpg',False)
proof((825,560,1685,1190),1.53,'THE CITY AND EASTERN WORKS   ·   Ten-counter trial subset   ·   Offline art proof','Ground Assaults - city and works.jpg',True)
proof((1060,590,1580,975),3.00,'BLUFFS AND PARAPETS   ·   Terrain and work silhouettes without counters','Ground Assaults - parapet detail.jpg',False)
print('Registered 2,850 cells, 40 defended hexes, nine named works;',len(art['homes']),'structures and',len(art['piers']),'wharves.')
