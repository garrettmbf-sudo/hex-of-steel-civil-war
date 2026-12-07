"""Original plate design using existing A Nation Asunder sprite artwork."""
from pathlib import Path
from PIL import Image,ImageOps,ImageDraw,ImageFont
import csv,re,random
root=Path(__file__).resolve().parents[1];deck=root/'A-Nation-Asunder';src=root/'tools/Art'
fontdir=Path('/usr/share/fonts/truetype/dejavu');sans=fontdir/'DejaVuSans-Bold.ttf';serif=fontdir/'DejaVuSerif-Bold.ttf'
rows={r['Unit']:r for r in csv.DictReader((root/'Chickamauga-Editor-Workbook/Placement.csv').open())}
countries={'ANA Union':('#294363','#54748e','#dce9ec'),'ANA Confederacy':('#635044','#94694f','#f0dbc0')}
portrait_keys={'cleburne':'cle','wood':'woo','sheridan':'she','palmer':'palmer','breck':'breck','baird':'baird','hood':'hood','cheatham':'cheatham'}
def pfile(k):return next(iter(src.glob(k+'.*')),None) if k else None
def rgb(c):return tuple(int(c[n:n+2],16) for n in (1,3,5))
def fitted(draw,text,width,start,f):
 while start>11:
  ft=ImageFont.truetype(f,start)
  if draw.textlength(text,font=ft)<width:return ft
  start-=1
 return ImageFont.truetype(f,start)
def finish(r):
 n=r['Name']; rec=rows.get(n,{})
 cn=r['Country']; paint,side,light=countries[cn]; blue=cn=='ANA Union'
 cmd=r['IsCommander']=='true'; battery=r['Type']=='Artillery'; boat=r['Type']=='Boat'; cavalry=r['IsCavalry']=='true' or n.endswith('[wilder-1]')
 role='DIVISION COMMAND' if cmd else 'FIELD ARTILLERY' if battery else 'RIVER IRONCLAD' if boat else 'MOUNTED INFANTRY' if 'wilder-1' in n else 'CAVALRY' if cavalry else 'INFANTRY'
 art='HQ' if cmd else 'battery' if battery else ('USA' if blue else 'CSA')+('-cav' if cavalry else '')
 label=n.removeprefix('ANA ').split(' [')[0]
 affiliation=rec.get('Corps','')
 if affiliation:affiliation=affiliation.replace(' Corps','').replace('Reserve','RES').replace('Cavalry','CAV')
 if len(affiliation)>7:affiliation=''
 base=Image.new('RGBA',(512,512));d=ImageDraw.Draw(base)
 # Low-profile rounded ferrous edge with fine brass-gilt keyline and centered field.
 d.rounded_rectangle((49,107,469,422),radius=21,fill='#181918')
 d.rounded_rectangle((42,94,462,407),radius=21,fill='#252728',outline='#746d5e',width=5)
 d.rounded_rectangle((49,101,455,400),radius=17,fill=paint,outline='#ba9865' if cmd else '#898477',width=3)
 d.rounded_rectangle((55,107,449,394),radius=12,fill=paint,outline='#342d29',width=2)
 for y in range(148,342):
  w=(y-148)/194;col=tuple(int(a*(1-w)+b*w) for a,b in zip(rgb(side),rgb(paint)))
  d.line((59,y,446,y),fill=col,width=1)
 d.rounded_rectangle((58,112,446,143),radius=6,fill='#232424')
 d.text((252,128),role,font=fitted(d,role,240,17,sans),fill='#d9c4a1',anchor='mm')
 if affiliation:
  d.rounded_rectangle((68,114,115,141),radius=4,fill=side,outline='#bf9d70',width=1)
  d.text((91,128),affiliation,font=fitted(d,affiliation,43,16,sans),fill=light,anchor='mm')
 portrait=pfile(portrait_keys.get(rec.get('Id'))) if cmd else None
 if portrait:
  source=Image.open(portrait).convert('RGB')
  if portrait.suffix=='.jpg':
   w,h=source.size
   source=source.crop((int(w*.12),int(h*.08),int(w*.89),int(h*.66)))
   source=ImageOps.colorize(ImageOps.autocontrast(ImageOps.grayscale(source)), '#372b23','#eee1c7')
  img=ImageOps.fit(source,(160,171),Image.Resampling.LANCZOS,centering=(.5,.40)).convert('RGBA')
  m=Image.new('L',img.size); ImageDraw.Draw(m).ellipse((0,0,159,170),fill=255); img.putalpha(m)
  d.ellipse((169,149,339,328),fill='#a37c49',outline='#d1ae75',width=3)
  base.alpha_composite(img,(174,153))
 elif boat:
  d.polygon([(124,288),(396,288),(347,325),(176,325)],fill='#282b29',outline='#aaab89',width=3)
  d.polygon([(161,286),(209,241),(310,241),(360,286)],fill='#3e4240',outline='#b3ae8e',width=2)
  d.rounded_rectangle((248,198,268,250),radius=3,fill='#252827',outline='#8e8a77',width=2)
 else:
  fig=Image.open(src/(art+'.webp')).convert('RGBA');fig=fig.crop(fig.getbbox());fig.thumbnail((365,188),Image.Resampling.LANCZOS)
  if battery and not blue:
   tint=ImageOps.colorize(ImageOps.grayscale(fig.convert('RGB')),'#211d15','#d1bea2').convert('RGBA');tint.putalpha(fig.getchannel('A'));fig=tint
  base.alpha_composite(fig,((512-fig.width)//2,331-fig.height))
 d.rectangle((57,338,449,385),fill='#242525')
 d.line((67,338,440,338),fill='#b49366',width=2)
 d.text((253,362),label,font=fitted(d,label,362,26,serif),fill='#f2ead7',anchor='mm')
 d.line((67,389,440,389),fill=side,width=2)
 return base.quantize(colors=90,dither=Image.Dither.NONE).resize((1024,1024),Image.Resampling.NEAREST)
sample=[]
for r in csv.DictReader((deck/'CSV/Units.csv').open()):
 p=deck/'Graphics'/'Units'/r['Country']/(r['Name']+'.png')
 out=finish(r);out.save(p,optimize=True)
 if r['Name'].endswith(('[baird-1]','[wilder-1]','[wilder-battery]','[HQ baird]','[HQ cleburne]','[HQ hood]','[gists-1]','[cheatham-battery]')):
  sample.append((r['Name'],out))
sheet=Image.new('RGB',(1440,930),'#353b31');d=ImageDraw.Draw(sheet)
d.text((60,52),'CHICKAMAUGA 1863  /  CAST FIELD COUNTERS',font=ImageFont.truetype(serif,34),fill='#e7d8b9')
d.text((60,105),'Hex of Steel assets • at the larger and smaller scales • not an in-game screenshot',font=ImageFont.truetype(sans,19),fill='#c6baa5')
for i,(name,im) in enumerate(sample):
 x=40+(i%4)*354;y=149+(i//4)*357
 im=im.convert('RGBA');sheet.paste(im.resize((316,316),Image.Resampling.LANCZOS),(x,y),im.resize((316,316),Image.Resampling.LANCZOS))
 d.text((x+158,y+270),name.split(' [')[0].removeprefix('ANA '),font=fitted(d,name,310,17,sans),fill='#cfc2a9',anchor='mm')
 sm=im.resize((92,92),Image.Resampling.LANCZOS);sheet.paste(sm,(x+111,y+268),sm)
sheet.save(root/'Counter plate.jpg',quality=90,optimize=True)
