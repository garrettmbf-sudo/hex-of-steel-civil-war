"""Render before/after windows from the exact packaged strips."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import sys,math
base,new,proof=map(Path,sys.argv[1:])
proof.mkdir(parents=True,exist_ok=True)
font='/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf'
def F(n):return ImageFont.truetype(font,n)
def center(i):
 x,y=divmod(i,67);return 224+110*(y+(.5 if x%2==0 else 0)),224+110*math.sqrt(.75)*x
def crop(path,box):
 l,t,r,b=box; a=Image.new('RGB',(r-l,b-t))
 for i in range(t//512,(b-1)//512+1):
  aa,bb=max(t,i*512),min(b,(i+1)*512)
  with Image.open(path/f'ground-{i:02}.jpg') as im:a.paste(im.crop((l,aa-i*512,r,bb-i*512)),(0,aa-t))
 # Draw the exact register-locked full-hex state plates used by runtime.
 from PIL import ImageChops
 croot=path/'Crossings'
 for f in sorted(croot.glob('*.png')):
  i,kind=f.stem.split('-',1);i=int(i)
  if kind not in ('town','road','open','closed'):continue
  if kind=='closed' and i not in (2770,5546,5613,5747):continue
  if kind=='open' and i in (2770,5546,5613,5747):continue
  x,y=center(i)
  if not (l-67<x<r+67 and t-67<y<b+67):continue
  img=Image.open(f).convert('RGB').transpose(Image.Transpose.ROTATE_270)
  img=img.resize((132,132),Image.Resampling.LANCZOS)
  mask=Image.new('L',(132,132))
  ImageDraw.Draw(mask).polygon([(66,9),(123,37),(123,95),(66,123),(9,95),(9,37)],fill=255)
  a.paste(img,(round(x-l)-66,round(y-t)-66),mask)
 return a
def sheet(cases,label,out,size=(380,300),r=(105,83)):
 w,h=size
 p=Image.new('RGB',(2*w+66,len(cases)*(h+47)+98),'#292923');d=ImageDraw.Draw(p)
 d.text((22,14),'Gates of Georgia  ·  '+label,font=F(24),fill='#e8dabd')
 d.text((22,51),'EARLIER ATLAS',font=F(14),fill='#bfb299')
 d.text((w+44,51),'REPAINTED ATLAS',font=F(14),fill='#e8dabd')
 for i,(title,c) in enumerate(cases):
  x,y=map(int,c);x0,y0=x-r[0],y-r[1];box=(x0,y0,x+r[0],y+r[1])
  t=76+i*(h+47)
  for dst,path in [(22,base),(w+44,new)]:
   p.paste(crop(path,box).resize((w,h),Image.Resampling.BICUBIC),(dst,t))
  d.text((22,t+h+8),title,font=F(17),fill='#e8dabd')
 d.text((22,p.height-28),'Exact registered artwork before and after. Not a Steam screenshot.',font=F(13),fill='#bfb299')
 p.save(proof/out,quality=86,optimize=True)
sheet([(n,(center(i)[0],center(i)[1]-45 if i==2505 else center(i)[1])) for n,i in [('Dalton',1566),('Resaca',2505),('Marietta',5406),('Atlanta',6353)]],
 'Railroad towns','railroad-towns.jpg',size=(380,300),r=(100,79))
sheet([('Rocky Face and the Dalton approaches',center(1429)),('Dug Gap',center(1697)),('Snake Creek Gap',center(2097))],
 'Ridge and gap relief','ridges-and-gaps.jpg',size=(400,320),r=(225,180))
