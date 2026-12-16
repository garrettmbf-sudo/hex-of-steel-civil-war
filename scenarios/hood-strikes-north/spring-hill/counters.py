import csv,copy
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
M=Path('Package/Hood-Strikes-North-Columbia')
p=M/'CSV/Units.csv'
with p.open(newline='') as f:
 r=csv.DictReader(f); fields=r.fieldnames; rows=list(r)
by={u['Name'].rsplit(' [',1)[1][:-1]:u for u in rows}
profiles=[
 ('stanley','David S. Stanley','schofield','Stanley','IV CORPS',None,{}),
 ('wagner','George D. Wagner','cox','Wagner','SECOND DIVISION',None,{}),
 ('opdycke',"Opdycke’s Brigade",'reilly','Opdycke','WAGNER’S DIVISION',None,{}),
 ('lane',"Lane’s Brigade",'reilly','Lane','WAGNER’S DIVISION',None,{}),
 ('bradley',"Bradley’s Brigade",'reilly','Bradley','WAGNER’S DIVISION',None,{'MaxHP':'9'}),
 ('wagons','Army Wagon Train','reilly','Army Wagons','ARMY OF THE OHIO','wagon',dict(MaxHP='5',MaxMP='5',Range='1',Visibility='1',SoftDamage='0',MaxAmmo='1',NoCapture='true',CustomManpowerCost='0')),
 ('spring-battery','Union Road Battery','cockerill','Road Battery','WAGNER’S SUPPORT',None,{}),
 ('spring-cheatham','B. F. Cheatham','lee','Cheatham','CORPS COMMAND',None,{}),
 ('cleburne','Patrick R. Cleburne','lee','Cleburne','DIVISION COMMAND',None,{}),
 ('lowrey',"Lowrey’s Brigade",'stevenson','Lowrey','CLEBURNE’S DIVISION',None,{}),
 ('govan',"Govan’s Brigade",'stevenson','Govan','CLEBURNE’S DIVISION',None,{}),
 ('granbury',"Granbury’s Texas Brigade",'stevenson','Granbury','CLEBURNE’S DIVISION',None,{}),
 ('bate',"Bate’s Division Detachment",'stevenson','Bate','DIVISION DETACHMENT',None,{}),
 ('brown',"Brown’s Division Detachment",'stevenson','Brown','DIVISION DETACHMENT',None,{}),
 ('spring-cs-battery','Cheatham’s Supporting Battery','lee-guns','Corps Guns','CHEATHAM’S SUPPORT',None,{})]
fonts=Path('/usr/share/fonts/truetype/dejavu')
def font(n,b=True,serif=False):return ImageFont.truetype(str(fonts/(('DejaVuSerif' if serif else 'DejaVuSans')+('-Bold' if b else '')+'.ttf')),n)
for key,n,src,label,detail,kind,values in profiles:
 u=dict(by[src],Name='HSN '+n+' ['+key+']',**{}) ;u.update(values)
 rows.append(u)
 dir=M/'Graphics/Units'/u['Country']
 donor=next(dir.glob('*['+'[]'+']'+src+'].png'),None)
 donor=dir/(by[src]['Name']+'.png')
 im=Image.open(donor).convert('RGBA')
 assert im.size==(320,320)
 d=ImageDraw.Draw(im);ct=im.getpixel((35,70));base=im.getpixel((35,230));ink='#222823';ivory='#f1e3c1'
 d.rectangle((26,34,294,96),fill=ct);d.rectangle((26,252,294,287),fill=base)
 d.text((160,62),label,font=font(32 if len(label)>10 else 39,serif=True),fill=ink,anchor='mm')
 d.text((160,269),detail,font=font(15),fill=ivory,anchor='mm')
 if u['IsCommander']=='true' or kind=='wagon':
  d.rounded_rectangle((101,111,219,225),radius=16,fill=base,outline=ct,width=3)
  if kind=='wagon':
   d.arc((120,135,198,184),179,360,fill=ivory,width=7)
   d.polygon([(119,158),(200,158),(190,183),(129,183)],fill=ivory)
   d.ellipse((128,173,151,198),fill=base,outline=ivory,width=5)
   d.ellipse((172,173,195,198),fill=base,outline=ivory,width=5)
   d.line((190,179,213,170),fill=ivory,width=4)
  else:
   d.line((145,198,145,136),fill=ivory,width=5)
   d.polygon([(147,139),(186,143),(177,154),(187,164),(146,159)],fill=ivory)
   d.line((135,197,154,197),fill=ivory,width=3)
 im.save(dir/(u['Name']+'.png'),optimize=True)
with p.open('w',newline='') as f:
 wr=csv.DictWriter(f,fields);wr.writeheader();wr.writerows(rows)
