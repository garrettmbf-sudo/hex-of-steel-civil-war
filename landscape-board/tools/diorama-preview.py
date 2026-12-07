"""Print two offline previews of the playable plate. The tilted view is not a camera mod."""
import json, math,sys
from math import cos,sin,pi
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
from scipy.interpolate import CloughTocher2DInterpolator
from scipy.ndimage import gaussian_filter,map_coordinates
from scipy.spatial import cKDTree
board,folder=map(Path,sys.argv[1:])
j=json.loads(board.read_text()); meta=json.loads((folder/'Chickamauga Landscape.json').read_text())
orig=Image.open(folder/'Chickamauga Diorama HD.jpg').convert('RGB')
scale=meta['pixelsPerUnityUnit'];x0,y0=meta['worldLowerLeft'];_,yt=meta['worldUpperRight']
def pos(c):return ((c['X']*4.42-x0)*scale,(yt-5.1*(c['Y']+.5*(c['X']%2==0)))*scale)
cells=j['Cells']; named={c['Label']:c for c in cells if c.get('Label')}
byid={c['id']:c for c in cells}
def namepos(n):
 if n in ('Reed’s Bridge','Alexander’s Bridge'):
  group=meta['crossings'][0 if n=='Reed’s Bridge' else 1]
  return tuple(np.mean([pos(byid[k]) for k in group],axis=0))
 return pos(named[n])

fontdir=Path('/usr/share/fonts/truetype/dejavu')
def font(n,bold=False):return ImageFont.truetype(str(fontdir/('DejaVuSerif-Bold.ttf' if bold else 'DejaVuSerif.ttf')),n)
def header(d,k,sub):
 d.text((34,24),k,font=font(31,True),fill='#413127')
 d.text((35,66),sub,font=font(15),fill='#675540')
# Off-game angled view. Native map still uses exactly the original footprint.
F=1250; g=F/orig.width; T=round(orig.height*g)
base=np.array(orig.resize((F,T),Image.Resampling.LANCZOS))
coords=np.array([np.array(pos(c))*g for c in cells])
heights=np.array([c['z'] for c in cells])
cx,cy=np.meshgrid(np.arange(0,F,5),np.arange(0,T,5))
q=np.c_[cx.ravel(),cy.ravel()]
z=CloughTocher2DInterpolator(coords,heights)(q)
bad=np.isnan(z); z[bad]=heights[cKDTree(coords).query(q[bad])[1]]
z=gaussian_filter(np.asarray(Image.fromarray(z.reshape(cx.shape).astype(np.float32)).resize((F,T),Image.Resampling.BICUBIC)),11)
outw,outh=1540,1110
ox,oy=68,148
pitch=.68; shear=.105; exaggeration=.10
Y,X=np.mgrid[:outh,:outw].astype(np.float32)
v=(Y-oy)/pitch
for _ in range(10):
 u=X-ox-v*shear
 v=(Y-oy+(map_coordinates(z,[v,u],order=1,mode='nearest')-730)*exaggeration)/pitch
u=X-ox-v*shear
vis=(u>=0)&(v>=0)&(u<F-1)&(v<T-1)
page=Image.new('RGB',(outw,outh),'#eae0cb'); d=ImageDraw.Draw(page)
def push(px,py):
 ix,iy=min(F-1,max(0,round(px))),min(T-1,max(0,round(py)))
 return (ox+px+py*shear,oy+py*pitch-(z[iy,ix]-730)*exaggeration)
poly=[push(x,y) for x,y in [(0,0),(F,0),(F,T),(0,T)]]
blur=Image.new('L',page.size);bd=ImageDraw.Draw(blur)
bd.polygon([(x+4,y+17) for x,y in poly],fill=137)
page.paste((75,59,38),(0,0),blur.filter(ImageFilter.GaussianBlur(14)))
d=ImageDraw.Draw(page)
a,b,c,e=poly
for boundary,color in (([push(i,T-1) for i in range(F)],'#826745'),([push(F-1,i) for i in range(T)],'#634b34')):
 d.polygon(boundary+[(x,y+17) for x,y in boundary[::-1]],fill=color)
rgb=np.stack([map_coordinates(base[:,:,i],[v,u],order=1,mode='nearest') for i in range(3)],-1)
page.paste(Image.fromarray(rgb),(0,0),Image.fromarray(vis.astype(np.uint8)*255))
d=ImageDraw.Draw(page)
header(d,'CHICKAMAUGA  /  THE WAR TABLE','Angled terrain proof  ·  Rendered from the playable plate  ·  Relief exaggerated only in this view')
for n,shift in {'McFarland’s Gap':(-48,-24),'Snodgrass Hill':(-17,29),'Kelly Field':(-35,-27),'Reed’s Bridge':(-93,-17),'Brotherton Field':(-42,-28),'Viniard Field':(-33,18),'Alexander’s Bridge':(-40,-25),'Lee and Gordon’s Mills':(-90,24)}.items():
 x,y=push(*(np.array(namepos(n))*g)); tx=x+shift[0];ty=y+shift[1]
 d.line((x,y,tx,ty+9),fill='#e9d7aa',width=1);d.ellipse((x-3,y-3,x+3,y+3),fill='#ead9b0',outline='#473b2a')
 d.text((tx,ty),n,font=font(16,True),fill='#fff0c8',stroke_width=2,stroke_fill='#44382b')
d.text((34,1062),'The installed landscape is flat and registered to the game’s original hex grid.',font=font(15),fill='#65503b')
page.save(folder/'Chickamauga - Angled War Table.jpg',quality=86,optimize=True)
# Tactical close-up of the registered board using actual native hex geometry.
picks=['Snodgrass Hill','Kelly Field','Reed’s Bridge','Jay’s Mill','Brotherton Field','Alexander’s Bridge']
pts=[namepos(n) for n in picks]
bounds=(max(0,int(min(x for x,y in pts)-240)),max(0,int(min(y for x,y in pts)-260)),min(orig.width,int(max(x for x,y in pts)+325)),min(orig.height,int(max(y for x,y in pts)+260)))
crop=orig.crop(bounds); f=min(1,1472/crop.width,1100/crop.height)
w,h=round(crop.width*f),round(crop.height*f);crop=crop.resize((w,h),Image.Resampling.LANCZOS)
grid=ImageDraw.Draw(crop,'RGBA')
def convert(x,y):return ((x-bounds[0])*f,(y-bounds[1])*f)
for c in cells:
 x,y=pos(c); x,y=convert(x,y)
 if x< -180 or x>w+180 or y< -180 or y>h+180:continue
 ring=[(x+f*scale*2.945*cos(i*pi/3),y+f*scale*2.945*sin(i*pi/3)) for i in range(6)]
 grid.line(ring+[ring[0]],fill=(48,46,29,66),width=1)
page=Image.new('RGB',(w+48,h+134),'#ede3ce');page.paste(crop,(24,92));d=ImageDraw.Draw(page)
header(d,'CHICKAMAUGA  /  TACTICAL GROUND','Playable texture close-up  ·  Native hex registration shown  ·  No units or interface added')
for n in picks:
 x,y=convert(*namepos(n));x+=24;y+=92
 d.ellipse((x-3,y-3,x+3,y+3),fill='#f3e1b7',outline='#362a20')
 d.text((x+7,y-17),n,font=font(16,True),fill='#fff0d0',stroke_width=2,stroke_fill='#3d3427')
d.text((24,h+102),'Oaks, field rows and shadows are scenery. Native road, crossing and cover values are unchanged.',font=font(14),fill='#5a4835')
page.save(folder/'Chickamauga - Registered Ground Detail.jpg',quality=88,optimize=True)
