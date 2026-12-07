from pathlib import Path
from PIL import Image, ImageDraw
import csv, json, math, sys

root=Path(__file__).resolve().parents[1]
deck=root/'A-Nation-Asunder'
palette={'ANA Union':('#24374f','#c2d4e8'),'ANA Confederacy':('#654940','#f2d1aa')}
def art(type_,r):
    img=Image.new('RGBA',(1024,1024))
    d=ImageDraw.Draw(img)
    bg,face=palette[r['Country']]
    d.rounded_rectangle((177,237,854,808),radius=75,fill='#141316')
    d.rounded_rectangle((168,214,853,787),radius=72,fill=bg,outline='#c19a68',width=18)
    d.rounded_rectangle((202,246,821,753),radius=50,outline='#e0c4a0',width=5)
    d.line((217,691,810,691),fill='#c8aa87',width=5)
    def soldier(x,y,h=290):
        d.ellipse((x-35,y-h,x+35,y-h+67),fill=face)
        d.polygon([(x-41,y-h+67),(x+42,y-h+67),(x+55,y-72),(x-51,y-72)],fill=face)
        d.line([(x-22,y-78),(x-32,y),(x-61,y)],fill=face,width=24)
        d.line([(x+19,y-78),(x+33,y),(x+61,y)],fill=face,width=24)
    if type_=='Artillery':
        d.ellipse((405,511,561,667),outline=face,width=21)
        d.line((287,546,696,455),fill=face,width=40)
        d.line((485,567,682,650),fill=face,width=16)
        soldier(344,662,210)
    elif type_=='Boat':
        d.polygon([(259,578),(751,578),(699,642),(326,642)],fill=face)
        d.polygon([(355,578),(414,512),(611,512),(666,578)],fill=face)
        d.rectangle((501,402,540,522),fill=face)
        for x in (435,575):d.ellipse((x,547,x+29,568),fill=bg)
    elif r['IsCavalry']=='true' or r['Name'].endswith('[wilder-1]'):
        d.ellipse((286,532,607,626),fill=face)
        d.polygon([(538,561),(591,477),(644,456),(711,497),(694,537),(645,526),(602,580)],fill=face)
        for x in (336,535):d.line((x,595,x-30,665),fill=face,width=20)
        soldier(475,556,216)
    elif r['IsCommander']=='true':
        d.ellipse((412,338,612,538),outline=face,width=12)
        d.line((511,349,511,632),fill=face,width=15)
        d.polygon([(520,370),(641,398),(519,470)],fill=face)
        d.ellipse((493,600,529,635),fill=face)
    else:
        for x,y,h in ((347,651,235),(681,651,235),(514,658,310)):soldier(x,y,h)
    return img.convert('P',palette=Image.Palette.ADAPTIVE,colors=32)

for r in csv.DictReader((deck/'CSV/Units.csv').open()):
    p=deck/'Graphics'/'Units'/r['Country']/(r['Name']+'.png')
    p.parent.mkdir(parents=True,exist_ok=True)
    art(r['Type'],r).save(p,optimize=True)
for name,(bg,face) in palette.items():
    p=deck/'Graphics'/'Flags'/name/'Flag.png'; p.parent.mkdir(parents=True,exist_ok=True)
    i=Image.new('RGB',(200,100),bg); d=ImageDraw.Draw(i)
    d.rectangle((8,8,191,91),outline=face,width=2)
    d.line((22,23,178,23),fill=face,width=2);d.line((22,77,178,77),fill=face,width=2)
    d.text((100,50),'UNION' if name=='ANA Union' else 'CONFEDERACY',fill=face,anchor='mm',font_size=18)
    i.save(p,optimize=True)

# Original planning overlay generated from our own registered source geometry.
board=json.loads((Path(sys.argv[1])/'board.json').read_text())
i=Image.new('RGB',(1792,1840),'#ece3c9');d=ImageDraw.Draw(i,'RGB')
def xy(pt):return tuple(v*1.6 for v in pt)
for t in board['hexes']:
    pts=[xy((t['x']+board['R']*math.cos(k*math.pi/3),t['y']+board['R']*math.sin(k*math.pi/3))) for k in range(6)]
    shade=max(-20,min(15,(t['z']-710)//5))
    base=(148,163,111) if t['t']=='woods' else (216,199,148)
    d.polygon(pts,fill=tuple(int(c-shade) for c in base),outline='#a39e7c',width=1)
for r in board['roads']:d.line([xy(p) for p in r],fill='#745134',width=4,joint='curve')
for s in board['streams']:d.line([xy(p) for p in s['points']],fill='#477788',width=4,joint='curve')
for x,y,name,_,side in board['pgoals']:
    x,y=xy((x,y)); d.ellipse((x-6,y-6,x+6,y+6),fill='#263d4f' if side=='us' else '#804931',outline='#f8f0dc',width=2)
    d.text((x+9,y-8),name,fill='#2b241b',stroke_width=2,stroke_fill='#f4e8cd',font_size=18)
i.save(root/'Chickamauga-Editor-Workbook'/'Registration overlay.png',optimize=True)
