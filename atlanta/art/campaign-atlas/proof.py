"""Offline reference only: exact packed textures at registered board positions."""
import sys,math,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
old,new,out,board=map(Path,sys.argv[1:5])
width,height=7763,11785
cx=lambda i:(224+110*(i%67+.5*(i//67%2==0)),224+110*math.sqrt(.75)*(i//67))
def crop(p,q):
 l,t,r,b=q; im=Image.new('RGB',(r-l,b-t))
 for k in range(t//512,(b-1)//512+1):
  a,z=max(t,k*512),min(b,k*512+512)
  f=p/f'ground-{k:02d}.jpg'
  if not f.exists():f=Path('atl-water-dev/prior-art')/f.name
  im.paste(Image.open(f).crop((l,a-k*512,r,z-k*512)),(0,a-t))
 return im
def rendered(p,i,w,h,zoom):
 x,y=map(round,cx(i));box=(x-w//2,y-h//2,x+w//2,y+h//2);im=crop(p,box).resize((w*zoom,h*zoom),Image.Resampling.BICUBIC)
 states={2505:'open',2571:'open',2770:'closed',4315:'open',4457:'open',4517:'open',5546:'closed',5613:'closed',5747:'closed',6014:'open'}
 for j in range(8040):
  u,v=cx(j);l,t,r,b=box
  if u+66<l or u-66>r or v+66<t or v-66>b:continue
  candidates=[states[j]] if j in states else ['road','town','detail']
  for state in candidates:
   f=p/'Crossings'/f'{j}-{state}.png'
   if not f.exists() and p==old:
    fallback=Path('atl-earthworks/package/The-Gates-of-Georgia-Ground/Landscape/Crossings')/f.name
    f=fallback if fallback.exists() else Path('atl-water-dev/prior-art/Crossings')/f.name
   if not f.exists():continue
   art=Image.open(f).transpose(Image.Transpose.ROTATE_270).resize((132*zoom,132*zoom),Image.Resampling.LANCZOS)
   n=132*zoom; m=Image.new('L',(n,n))
   ImageDraw.Draw(m).polygon([(n*.5,n/13),(n*.933,n*.286),(n*.933,n*.714),(n*.5,n*.923),(n*.067,n*.714),(n*.067,n*.286)],fill=255)
   im.paste(art,(round((u-l-66)*zoom),round((v-t-66)*zoom)),m)
   break
 return im
fonts='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
def ft(s):return ImageFont.truetype(fonts,s)
rows=[(1566,'Dalton · Mill Creek Gap'),(2505,'Resaca · north-bank depot and separate crossings'),(6353,'Atlanta · compact city blocks and rail approaches')]
sheet=Image.new('RGB',(1438,1410),'#27231b');d=ImageDraw.Draw(sheet)
d.text((22,10),'THE GATES OF GEORGIA   /   CAMPAIGN ATLAS',font=ft(24),fill='#f2e7c6')
d.text((22,48),'Before                               |                               Repainted assets at the same zoom',font=ft(16),fill='#d7c5a1')
for k,(i,n) in enumerate(rows):
 top=79+k*430;d.text((22,top),n,font=ft(18),fill='#f2e7c6')
 for j,p in enumerate((old,new)):sheet.paste(rendered(p,i,350,191,2),(12+j*710,top+28))
d.text((20,1382),'Registered texture preview. No stock UI or live Steam render shown.',font=ft(15),fill='#d7c5a1')
sheet.save(out/'atlas-close-comparison.jpg',quality=90,optimize=True)
def overview(p):
 w,h=678,1030; im=Image.new('RGB',(w,h));visual=ImageDraw.Draw(im)
 for k in range(24):
  t,r=round(k*512*h/height),round(min(height,(k+1)*512)*h/height)
  src=p/f'ground-{k:02d}.jpg'
  if not src.exists():src=Path('atl-water-dev/prior-art')/src.name
  im.paste(Image.open(src).resize((w,r-t),Image.Resampling.LANCZOS),(0,t))
 for i in range(8040):
  a,b=divmod(i,67);xx,yy=cx(i);x,y=xx*w/width,yy*h/height
  if a<90 or b>=min(27,5+2*(a-90)):continue
  ex,sy=55*w/width,110/math.sqrt(3)*h/height
  visual.polygon([(x,y-sy),(x+ex,y-sy/2),(x+ex,y+sy/2),(x,y+sy),(x-ex,y+sy/2),(x-ex,y-sy/2)],fill='#38352f')
 return im
sheet=Image.new('RGB',(1392,1120),'#27231b');d=ImageDraw.Draw(sheet)
d.text((18,9),'ATLANTA 1864  /  FULL CAMPAIGN ATLAS',font=ft(23),fill='#f2e7c6')
for i,(title,p) in enumerate([('Previous ground',old),('Repainted ground',new)]):
 x=14+i*691;d.text((x,46),title,font=ft(18),fill='#e1d0a8');sheet.paste(overview(p),(x,72))
d.text((18,1102),'Offline atlas comparison; both panels show the existing southwest boundary.',font=ft(13),fill='#e1d0a8')
sheet.save(out/'atlas-full-comparison.jpg',quality=90,optimize=True)
