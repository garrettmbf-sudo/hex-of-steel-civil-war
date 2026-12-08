"""Registered close-view assets for Atlanta; no effect on scenario data."""
import json, math, sys
from functools import lru_cache
from pathlib import Path
import numpy as np
from scipy.ndimage import map_coordinates, gaussian_filter
from PIL import Image, ImageDraw, ImageFont

root=Path(sys.argv[1]); prior=Path(sys.argv[2]); delta=Path(sys.argv[3]); base=Path(sys.argv[4])
opening=json.loads(Path(sys.argv[5]).read_text())['sectors']
later=json.loads(Path(sys.argv[6]).read_text())['sites']
board=json.loads(Path(sys.argv[7]).read_text())[0]['rows']
resaca=[
 dict(cell=2436,key='Resaca · Camp Creek',**{'from':'Wooded Ridge'},material='earth',course='bend'),
 dict(cell=2303,key='Resaca · North Ridge',**{'from':'Wooded Ridge'},material='earth',course='return')]
works={w['cell']:dict(w, name='GOG '+('Works - ' if w in opening else 'Fieldworks - ')+w['key']) for w in opening+later+resaca}
worksdir=root/'The-Gates-of-Georgia/Landscape/Works'; fallback=root/'The-Gates-of-Georgia/Graphics/Tiles/Summer'
detail=root/'The-Gates-of-Georgia-Ground/Landscape/Crossings'
for p in (worksdir,fallback,detail):p.mkdir(parents=True,exist_ok=True)
def center(i):
 x,y=divmod(i,67);return 224+110*(y+(0.5 if x%2==0 else 0)),224+110*math.sqrt(.75)*x
@lru_cache(maxsize=4)
def band(k):
 p=delta/f'ground-{k:02}.jpg'
 return Image.open(p if p.exists() else prior/p.name).convert('RGB')
def canvas(l,t,r,b):
 a=Image.new('RGB',(r-l,b-t))
 for k in range(t//512,(b-1)//512+1):
  aa,bb=max(t,k*512),min(b,(k+1)*512)
  a.paste(band(k).crop((l,aa-k*512,r,bb-k*512)),(0,aa-t))
 return np.asarray(a,dtype='float32')
def tex(i,n=264,enhance=True):
 east,south=center(i)
 # Invert shipped Unity sprite sampling (native orientation including parity).
 xx,yy=np.meshgrid(np.arange(n)+.5-n/2,np.arange(n)+.5-n/2)
 e=east-yy*132/n-.5;s=south+xx*(6.12/4.42)*(110*math.sqrt(.75))/n-.5
 l,t=int(e.min())-5,int(s.min())-5
 a=canvas(l,t,int(e.max())+7,int(s.max())+7)
 b=np.stack([map_coordinates(a[...,c],(s-t,e-l),order=3,prefilter=True) for c in range(3)],axis=-1)
 if enhance:
  # Add fine irregular ground texture, in board coordinates so it does not
  # reset at hex boundaries. Avoid altering sharp (rail/road) painted marks.
  gray=b.mean(axis=-1); blur=gaussian_filter(b,(2.4,2.4,0))
  protect=np.clip(1-abs(gray-gaussian_filter(gray,2.5))/20,.12,1)
  def grain(step):
   ex,sy=e/step,s/step; ix,iy=np.floor(ex),np.floor(sy); u,v=ex-ix,sy-iy
   u=u*u*(3-2*u);v=v*v*(3-2*v)
   def h(x,y):
    z=np.sin(x*127.1+y*311.7)*43758.5453
    return 2*(z-np.floor(z))-1
   return (h(ix,iy)*(1-u)+h(ix+1,iy)*u)*(1-v)+(h(ix,iy+1)*(1-u)+h(ix+1,iy+1)*u)*v
  field=1.9*grain(2.4)+1.3*grain(.72)+1.0*grain(6.7)
  b=b+.42*np.clip(b-blur,-15,15)+((field*2.7)*protect)[...,None]*np.array([1.0,.88,.66])
 return Image.fromarray(np.uint8(np.clip(b,0,255)))
def earth(i,material,course):
 n=512; yy,xx=np.mgrid[:n,:n]
 # Native coordinates: the long axis becomes horizontal in north-up.
 # Counter stays centered; this cuts into the shoulder, not across its face.
 if course=='straight':
  nodes=[(351,125),(358,180),(352,228),(359,276),(353,335),(356,389)]
 elif course=='bend':
  nodes=[(340,127),(347,174),(366,210),(373,251),(368,303),(351,345),(343,386)]
 else:
  nodes=[(338,135),(357,171),(365,218),(354,255),(363,282),(372,314),(356,365)]
 if i%3==1:nodes=[(512-x,y) for x,y in nodes]
 D=np.full((n,n),1e8);U=D.copy();N=D.copy();lengths=[];a=0
 for (x0,y0),(x1,y1) in zip(nodes,nodes[1:]):
  vx,vy=x1-x0,y1-y0;ll=math.hypot(vx,vy)
  t=np.clip(((xx-x0)*vx+(yy-y0)*vy)/(ll*ll),0,1)
  d2=(xx-x0-t*vx)**2+(yy-y0-t*vy)**2
  pick=d2<D;D[pick]=d2[pick];U[pick]=(a+t*ll)[pick]
  N[pick]=((xx-x0)*vy-(yy-y0)*vx)[pick]/ll;a+=ll
 r=np.sqrt(D);N=np.sign(N)*r
 rng=np.random.default_rng(i);noise=rng.normal(0,1,(n,n))
 hy=gaussian_filter(noise,1.45)*4
 edge=np.clip(np.minimum(U,a-U)/17,0,1)
 # Feather weathered soil apron, cut ditch, low breastwork and the glint of its rim.
 apron=np.exp(-((N+2)/(17+1.4*hy))**2)*edge
 ditch=np.exp(-((N-5+hy*.75)/4.4)**2)*edge
 ramp=np.exp(-((N+4+hy)/6.5)**2)*edge
 rim=np.exp(-((N+6+hy)/2.1)**2)*edge
 softshade=np.exp(-((N-9)/7.5)**2)*edge
 rgb=np.zeros((n,n,3));rgb[:]=[121,103,75] if material=='stone' else [129,98,66]
 rgb+=np.expand_dims(ramp*11+rim*32-ditch*49-softshade*17+noise*5+hy*7,-1)
 rgb+=np.expand_dims((np.sin(U*1.6+hy)*2.8+np.cos(U*.46+N*.6)*2.6),-1)
 al=np.clip(.35*apron+.42*ramp+.57*ditch+rim*.33,0,.96)
 pix=np.concatenate([rgb,(255*al)[...,None]],axis=-1)
 pix[pix[...,3]<2]=0
 im=Image.fromarray(np.uint8(np.clip(pix,0,255)),'RGBA')
 # Small revetment stones or split timber, never a continuous cartoon stripe.
 d=ImageDraw.Draw(im);pr=np.random.default_rng(i+1)
 for (x0,y0),(x1,y1) in zip(nodes,nodes[1:]):
  vx,vy=x1-x0,y1-y0;ll=math.hypot(vx,vy)
  for j in np.arange(9,ll-6,pr.uniform(5,9)):
   nudge=pr.uniform(-1.8,1.8)
   x=x0+j*vx/ll+(4+nudge)*vy/ll;y=y0+j*vy/ll-(4+nudge)*vx/ll
   if material=='stone':
    t=int(pr.integers(0,24));rx=pr.uniform(1.0,3.1)
    d.ellipse((x-rx,y-1.5,x+rx,y+1.5),fill=(132+t,122+t,99+t,205))
   elif pr.random()>.22:
    d.line((x-vx/ll*2,y-vy/ll*2,x+vx/ll*3,y+vy/ll*3),fill=(105,77,49,185),width=2)
 return im
exclude={int(p.name.split('-')[0]) for p in [*(prior/'Crossings').glob('*.png'),*(delta/'Crossings').glob('*.png')]}
ids=set(works)
front={1296,1297,1362,1697}
opening_zone=front|{j for i in front for j in board[i]['links']}
ids|=opening_zone|{j for i in opening_zone for j in board[i]['links']}
valid=[]
for i in sorted(ids-exclude):
 row=board[i]
 if row['bridge'] or row['town'] or row['rail'] or row['type'] in ('River','Sea'):continue
 p=detail/f'{i}-detail.png';tex(i).save(p,optimize=True)
 assert p.stat().st_size<256*1024
 valid.append(i)
(detail.parent/'close-detail.txt').write_text(''.join(f'{i}\n' for i in valid))
for i,row in works.items():
 plate=earth(i,row['material'],row['course'])
 p=worksdir/f'{i}.png';plate.save(p,optimize=True);assert p.stat().st_size<256*1024
 art=Image.open(base/('GOG '+row['from']+'.png')).convert('RGBA').resize((512,512),Image.Resampling.LANCZOS)
 art.alpha_composite(plate);art.save(fallback/(row['name']+'.png'),optimize=True)

# Diagnostic proof at a fixed enlargement; a neutral box indicates the area a
# counter occupies. No fake game UI and no new footprint in the map data.
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',19)
small=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',14)
sheet=Image.new('RGB',(1400,1310),'#20251e');d=ImageDraw.Draw(sheet)
d.text((20,15),'ATLANTA 1864  /  ROCKY FACE & CROW VALLEY',font=font,fill='#f5e8cb')
d.text((20,45),'Old textures  •  left    /    Revised, registered game textures  •  right',font=small,fill='#cfc3a3')
old=Path('atl-water-dev/stage/The-Gates-of-Georgia/Landscape/Works')
for row,i in enumerate((1296,1297,1362)):
 y=75+row*405;d.text((20,y),works[i]['key'],font=font,fill='#f5e8cb')
 for j in range(2):
  a=(tex(i,132,False).resize((512,512),Image.Resampling.BILINEAR) if j==0 else tex(i,264,True).resize((512,512),Image.Resampling.BICUBIC)).convert('RGBA')
  a.alpha_composite(Image.open((old if j==0 else worksdir)/f'{i}.png').convert('RGBA'))
  a=a.transpose(Image.Transpose.ROTATE_270).resize((650,650),Image.Resampling.LANCZOS).crop((0,130,650,495))
  x=20+j*680;sheet.paste(a,(x,y+30));dd=ImageDraw.Draw(sheet);dd.rounded_rectangle((x+274,y+30+145,x+376,y+30+247),radius=10,outline='#efdfb5',width=2)
d.text((20,1291),'Offline close-zoom texture comparison. Box marks the counter footprint; not a Steam screenshot.',font=small,fill='#cfc3a3')
sheet.save(root/'earthworks-proof.jpg',quality=90,optimize=True)
print(len(works),'works sprites and stock fallback counterparts;',len(valid),'registered 264px terrain plates.')
