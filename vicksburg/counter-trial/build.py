#!/usr/bin/env python3
"""Build named Vicksburg test chits from identified portraits and existing role art."""
import argparse,json,math
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageOps,ImageFilter,ImageEnhance
BASE=Path(__file__).resolve().parent
FONT='/usr/share/fonts/truetype/dejavu/'
def font(s,serif=False): return ImageFont.truetype(FONT+('DejaVuSerif-Bold.ttf' if serif else 'DejaVuSansCondensed-Bold.ttf'),s)
rows=[
 ('grant','HQ grant','ARMY HQ','GRANT','Ulysses S. Grant','grant',(111,157,526,572)),
 ('sherman','HQ sherman','CORPS HQ','SHERMAN','William T. Sherman','sherman',(126,167,537,578)),
 ('pemberton','HQ pemberton','ARMY HQ','PEMBERTON','John C. Pemberton','pemberton',(239,209,562,532)),
 ('johnston','HQ johnston','RELIEF ARMY HQ','JOHNSTON','Joseph E. Johnston','johnston',(122,125,510,513)),
 ('bowen','HQ bowen','DIVISION HQ','BOWEN','John S. Bowen','bowen',None),
 ('cockrell','bowen-cockrell','INFANTRY','COCKRELL','1st Missouri Brigade','CSA',None),
 ('green','bowen-green','INFANTRY','GREEN','Ark. & Mo. Brigade','CSA',None),
 ('boomer','crocker-boomer','INFANTRY','BOOMER','Crocker’s Division','USA',None),
 ('guibor','bowen-guibor','ARTILLERY','GUIBOR','Bowen’s Division','battery',None),
 ('barrett','blair-barrett','ARTILLERY','BARRETT','Blair’s Division','battery',None),
]
S=2
def t(c):return tuple(v*S for v in c)
def mask(size):
 m=Image.new('L',(size,size));ImageDraw.Draw(m).ellipse((1,1,size-2,size-2),fill=255);return m
def portrait(src,crop,us):
 im=Image.open(src).convert('L')
 gray=ImageOps.fit(im.crop(crop) if crop else im,(172*S,172*S),Image.Resampling.LANCZOS,centering=(.50,.37))
 gray=ImageOps.autocontrast(gray,cutoff=(1.2,1.0))
 img=ImageOps.colorize(gray,'#102029' if us else '#2b2024','#f0d9aa','#95745c',midpoint=127)
 return img.convert('RGBA')
def counter(unit,role,title,sub,picture,crop,inputs):
 us=unit['Side']=='us'
 lines=('#9dbbd1','#e8dcbe','#14293b','#284762','#c1ccd0','#f1f7f8','#dfe9ee') if us else ('#b99672','#dfc39b','#312122','#66393a','#aa9582','#f1e6d0','#e8d8bc')
 frame,bevel,dark,banner,mat,ink,subink=lines
 im=Image.new('RGBA',(512*S,512*S));d=ImageDraw.Draw(im)
 def round(box,r,fill,outline=None,width=1):d.rounded_rectangle(t(box),r*S,fill=fill,outline=outline,width=width*S)
 def txt(y,text,size,lim,serif=False,fill=ink):
  while d.textlength(text,font=font(size*S,serif))>lim*S:size-=1
  d.text(t((256,y)),text,anchor='mm',font=font(size*S,serif),fill=fill,stroke_width=0)
 round((55,79,465,434),29,'#151516')
 round((50,72,462,427),28,'#15191a',frame,4)
 round((57,79,455,418),23,dark,bevel,2)
 round((65,87,447,411),18,dark,frame,1)
 round((73,94,439,132),12,banner)
 txt(112,role,24,338)
 round((74,137,438,329),12,mat)
 d.ellipse(t((121,151,391,313)),fill='#d7e0df' if us else '#c9ad98')
 if unit['Type']=='HQ':
  im.alpha_composite(Image.new('RGBA',(182*S,182*S)),t((165,141)))
  d.ellipse(t((166,143,346,323)),fill=bevel,outline=dark,width=1*S)
  px=portrait(BASE/'portraits'/f'{picture}.jpg',crop,us)
  im.paste(px,t((170,147)),mask(172*S))
 else:
  art=Image.open(inputs/f'{picture}.webp').convert('RGBA')
  art=art.crop(art.getbbox())
  if picture=='battery' and not us:
   # Tone only the existing blue-grey uniform pixels, not copper/wood or foliage.
   toned=[]
   for r,g,b,a in art.get_flattened_data() if hasattr(art,'get_flattened_data') else art.getdata():
    blend=min(.88,max(0.,(b-r-2)/15))*min(1.,max(0.,(g-r+1)/6))
    neutral=(r+g+b)/3
    toned.append((int(r+(neutral*1.10-r)*blend),int(g+(neutral*1.05-g)*blend),
                  int(b+(neutral*.95-b)*blend),a))
   art.putdata(toned)
  art.thumbnail(t((318,177)),Image.Resampling.LANCZOS)
  alpha=Image.new('L',art.size);alpha.paste(art.getchannel('A'))
  silhouette=Image.new('RGBA',art.size,(24,22,19,0));silhouette.putalpha(alpha.filter(ImageFilter.GaussianBlur(2)).point(lambda p:p*.35))
  pos=(256*S-art.width//2,232*S-art.height//2)
  im.alpha_composite(silhouette,(pos[0]+3*S,pos[1]+2*S))
  im.alpha_composite(art,pos)
 round((73,334,439,410),10,dark)
 d.line(t((89,336,423,336)),fill=bevel,width=1*S)
 txt(358,title,40,337,True)
 txt(389,sub,22,337,fill=subink)
 return im.resize((512,512),Image.Resampling.LANCZOS)
def main():
 ap=argparse.ArgumentParser()
 ap.add_argument('source',type=Path,help='extracted 0.1 source pack')
 ap.add_argument('output',type=Path,nargs='?',default=BASE/'output')
 args=ap.parse_args()
 units={u['Name'].rsplit(' [',1)[1][:-1]:u for m in json.loads((args.source/'source/native-maps.json').read_text()) for u in m['Units']}
 if not (BASE/'portraits'/'bowen.jpg').exists(): configured=[r for r in rows if r[0]!='bowen']
 else: configured=rows
 sheet=Image.new('RGB',(1480,654),'#242c30')
 d=ImageDraw.Draw(sheet)
 d.text((30,18),'A NATION ASUNDER   /   VICKSBURG 1863',font=font(29,True),fill='#f1dfbc')
 d.text((31,61),'COUNTER TRIAL  •  ARCHIVAL PORTRAITS AND SEPARATE FORMATION LABELS',font=font(17),fill='#bbcbcc')
 variants=[]
 for i,(slug,key,role,title,sub,picture,crop) in enumerate(configured):
  unit=units[key]
  im=counter(unit,role,title,sub,picture,crop,args.source/'input')
  side='ANA Union' if unit['Side']=='us' else 'ANA Confederacy'
  target=args.output/'ANA-Vicksburg'/'Graphics'/'Units'/side/(unit['Name']+'.png')
  target.parent.mkdir(parents=True,exist_ok=True)
  im.quantize(colors=224,method=Image.Quantize.FASTOCTREE).save(target,optimize=True)
  variants.append({'nativeKey':unit['Name'],'side':side,'role':role,'main':title,'secondary':sub,'relativeFile':target.relative_to(args.output).as_posix()})
  im=im.crop(im.getbbox())
  im.thumbnail((254,225),Image.Resampling.LANCZOS)
  x=40+(i%5)*292;y=102+(i//5)*255
  sheet.paste(im,(x,y),im)
  d.text((x+123,y+228),title,font=font(18),anchor='mt',fill='#dfd5ba')
 d.text((30,622),'Exported artwork, not captured in Steam. Counter figures are role illustrations, not unit-specific uniform claims.',font=font(14),fill='#b7c2c2')
 sheet.save(args.output/'Vicksburg - Counter Trial.jpg',quality=94,optimize=True)
 (args.output/'counter-trial.json').write_text(json.dumps(variants,indent=2,ensure_ascii=False)+'\n')
 print('Wrote',len(variants),'exact native counters')
if __name__=='__main__':main()
