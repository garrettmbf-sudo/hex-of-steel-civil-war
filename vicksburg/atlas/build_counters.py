"""Reface the native counters using the project-owned role and portrait art."""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

parser=argparse.ArgumentParser(description=__doc__)
for key in ('source','stock','output'):
    parser.add_argument(key,type=Path)
args=parser.parse_args()
units={u['Name']:u for b in json.loads((args.source/'source/native-maps.json').read_text()) for u in b['Units']}
font_dir=Path('/usr/share/fonts/truetype/dejavu')
def font(n):
    return ImageFont.truetype(str(font_dir/'DejaVuSansCondensed-Bold.ttf'),n)
roles={}
def artwork(role):
    if role not in roles:
        f=Image.open(args.source/'input'/f'{role}.webp').convert('RGBA')
        roles[role]=f.crop(f.getbbox())
    return roles[role].copy()
for name,u in sorted(units.items()):
    is_us=u['Side']=='us'
    side='ANA Union' if is_us else 'ANA Confederacy'
    kind=u['Type']
    if kind=='HQ':continue  # preserve installed officer portraits exactly
    old=args.stock/'Graphics'/'Units'/side/(name+'.png')
    assert old.exists(),name
    W,H=Image.open(old).size
    assert (W,H)==(512,512)
    out=Image.new('RGBA',(W,H))
    g=ImageDraw.Draw(out)
    g.rounded_rectangle((71,84,446,432),radius=36,fill=(10,12,14,158))
    g.rounded_rectangle((65,77,441,425),radius=35,fill='#0f1112',outline='#bdac91',width=5)
    blue=is_us
    g.rounded_rectangle((73,85,433,417),radius=29,fill='#344d62' if blue else '#655348',outline='#dfc9a5',width=2)
    g.rounded_rectangle((84,113,422,329),radius=17,fill='#192c3e' if blue else '#3a2d25',outline='#8c8273',width=2)
    g.line((96,93,407,93), fill='#f3e0b4', width=2)
    g.rounded_rectangle((89,336,417,407),radius=10,fill='#142231' if blue else '#2d221a')
    role='battery' if kind=='Artillery' else ('USA' if blue else 'CSA')+('-cav' if kind=='Cavalry' else '')
    art=artwork(role)
    art.thumbnail((314,210),Image.Resampling.LANCZOS)
    out.alpha_composite(art,(253-art.width//2,221-art.height//2))
    plain=name.split(' [',1)[0][4:].replace(' Brigade',' Bde.').replace(' Division',' Div.').replace(' Battery',' Bty.')
    size=46
    while g.textlength(plain,font=font(size))>300 and size>23:size-=1
    g.text((253,360),plain,font=font(size),fill='#fff4d4',anchor='mm')
    dest=args.output/'Graphics'/'Units'/side/(name+'.png')
    dest.parent.mkdir(parents=True,exist_ok=True)
    out.quantize(colors=192,method=Image.Quantize.FASTOCTREE).save(dest,optimize=True)
print(f'{sum(u["Type"]!="HQ" for u in units.values())} combat counters repainted; headquarters graphics preserved.')
