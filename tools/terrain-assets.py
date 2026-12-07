"""Draw original native tile sprites for every terrain key the compiler emits."""
import csv,random,math
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
root=Path(__file__).resolve().parents[1]; out=root/'A-Nation-Asunder/Graphics/Tiles/Summer';out.mkdir(parents=True,exist_ok=True)
pat=[
 ('ANA Meadow','Plain','FilterAll',2,0,False,(157,149,105)),
 ('ANA Woods','Forest','FilterForest',3,20,False,(98,118,76)),
 ('ANA Deep Woods','Forest','FilterForest',3,20,False,(84,102,67)),
 ('ANA Ridge','Hill','FilterAll',3,12,False,(144,139,103)),
 ('ANA Road','Road','FilterRoad',1,0,False,(166,149,108)),
 ('ANA Woodland Road','Road','FilterRoad',1,12,False,(121,127,87)),
 ('ANA Creek','River','FilterRiver',4,0,False,(65,108,122)),
 ('ANA Bridge','River','FilterRiver',4,0,True,(75,114,121)),
 ]
def terrain(name,base,idx):
 N=512; rgb=np.zeros((N,N,3),dtype=np.float32)+base; rng=np.random.default_rng(301+idx); sm=Image.fromarray(rng.integers(30,225,(23,23),dtype='uint8')).resize((N,N),Image.Resampling.BICUBIC)
 dx,dy=np.meshgrid(np.arange(N),np.arange(N));v=(np.asarray(sm,dtype=float)-128)/7 + rng.normal(0,3,(N,N))
 if 'Ridge' in name:v+=np.sin(dx*.026+dy*.015)*12 +np.sin(dx*.098+dy*.058)*3
 if name in ('ANA Creek','ANA Bridge'):v+=np.sin(dy*.143+dx*.015+np.sin(dx*.05))*3
 im=Image.fromarray(np.uint8(np.clip(rgb+v[:,:,None],0,255))).convert('RGBA'); d=ImageDraw.Draw(im,'RGBA'); rnd=random.Random(412+idx)
 if 'Woods' in name or 'Woodland' in name:
  for _ in range(78 if 'Road' not in name else 34):
   x,y=rnd.randrange(24,490),rnd.randrange(53,459);r=rnd.randrange(12,30)
   if 'Road' in name and 145<y<370:continue
   d.ellipse((x-r+7,y-r+9,x+r+8,y+r+11),fill=(56,70,48,230))
   for j in range(5):
    xx=x+rnd.randint(-r//2,r//2);yy=y+rnd.randint(-r//2,r//2);l=rnd.randrange(r//2,r)
    color=rnd.choice([(80,101,62),(97,115,73),(113,129,80),(109,119,69),(75,93,59)])
    d.ellipse((xx-l,yy-l,xx+l,yy+l),fill=(*color,255))
    d.arc((xx-l,yy-l,xx+l,yy+l),183,274,fill=(141,146,98,195),width=2)
 elif name=='ANA Bridge':
  d.rounded_rectangle((176,108,336,409),radius=10,fill='#59493c',outline='#282f2b',width=4)
  for y in range(114,407,9):d.line((184,y,328,y),fill=rnd.choice(['#9c825f','#b49a72','#84684f']),width=7)
  for x in (184,327):d.line((x,110,x,408),fill='#d0b688',width=4)
 elif name=='ANA Creek':
  for k in range(18):
   y=rnd.randrange(56,456); x=rnd.randrange(64,390);length=rnd.randrange(12,68)
   d.line((x,y,x+length,y+2), fill=(116,157,156,140),width=1)
 elif name=='ANA Road':
  for _ in range(50):
   x,y=rnd.randrange(80,440),rnd.randrange(70,444)
   d.ellipse((x,y,x+2,y+1),fill=(139,116,82,200))
 mask=Image.new('L',(N,N));m=ImageDraw.Draw(mask);m.polygon([(4,256),(129,39),(383,39),(508,256),(383,473),(129,473)],fill=255)
 im.putalpha(mask); im=im.resize((2000,2000),Image.Resampling.BILINEAR)
 # Indexed color is fine for painted terrain and avoids shipping large raw sprites.
 return im.quantize(colors=88,dither=Image.Dither.NONE)
for i,(name,kind,fil,mp,cover,bridge,c) in enumerate(pat):
 terrain(name,c,i).save(out/(name+'.png'),optimize=True)
with (root/'A-Nation-Asunder/CSV/Tiles.csv').open('w',newline='') as f:
 w=csv.writer(f);w.writerow(['Season','Name','Type','FilterType','MPCost','DamageModificator','Bridge','Railroad','Capturable'])
 for name,kind,fil,mp,cover,bridge,_ in pat:w.writerow(['Summer',name,kind,fil,mp,cover,str(bridge).lower(),'false','true'])
