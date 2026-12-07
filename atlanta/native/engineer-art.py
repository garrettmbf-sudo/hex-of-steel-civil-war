"""Original tactical-support icons and broken-span terrain for the Atlanta mod."""
from PIL import Image, ImageDraw, ImageFont
from pathlib import Path
import random

def font(size, serif=False):
    name='DejaVuSerif-Bold.ttf' if serif else 'DejaVuSans-Bold.ttf'
    f=Path('/usr/share/fonts/truetype/dejavu')/name
    return ImageFont.truetype(str(f),size) if f.exists() else ImageFont.load_default()

def counter(side):
    size=384
    im=Image.new('RGBA',(size,size));d=ImageDraw.Draw(im)
    rim='#171b1e';steel='#414645'; light='#a19e8b'; chalk='#f9edd6'
    coat='#28475c' if side=='us' else '#6a4939'
    d.rounded_rectangle((12,10,372,371),30,fill=rim)
    d.rounded_rectangle((19,17,365,363),24,fill=steel,outline='#73796f',width=2)
    d.rounded_rectangle((24,22,360,357),20,fill=coat,outline=light,width=1)
    d.line((31,72,353,72),fill='#b2a483',width=2)
    d.rounded_rectangle((31,76,353,283),15,fill='#ab987a')
    d.rounded_rectangle((35,80,349,267),12,fill='#c6b596')
    d.rounded_rectangle((25,285,359,355),19,fill='#23292b')
    d.text((192,49),'UNION ENGINEERS' if side=='us' else 'ARMY OF TENNESSEE',
           font=font(27),anchor='mm',fill=chalk)
    d.text((192,314),'1ST MICHIGAN' if side=='us' else 'PRESSTMAN',
           font=font(31,True),anchor='mm',fill=chalk)
    d.text((192,340),'ENGINEER DETAIL',font=font(16),anchor='mm',fill='#d9c398')
    rng=random.Random(12)
    for j in range(85):
        x=rng.randint(42,340);y=rng.randint(91,263)
        d.line((x,y,x+rng.randint(1,6),y),fill=rng.choice(['#c2b08f','#cbb99b','#bfad8c']))
    # Distinct engineering emblem as an equipment plate, not a pretend portrait.
    d.ellipse((110,231,273,255),fill='#aa9678')
    d.line((134,244,229,111),fill='#62452e',width=13)
    d.line((136,243,230,110),fill='#9b7046',width=6)
    d.line((246,241,155,104),fill='#5e432f',width=12)
    d.line((244,240,154,105),fill='#ab7e4f',width=5)
    d.polygon([(153,129),(135,120),(133,105),(147,93),(164,93),(175,105),(168,116)],
              fill='#485054',outline='#303638',width=3)
    d.line((138,109,148,99,164,98),fill='#89908b',width=2)
    d.polygon([(203,112),(225,104),(249,112),(252,124),(235,135),(219,129)],
              fill='#555b59',outline='#333b3c',width=3)
    d.line((208,112,225,106,244,112),fill='#919189',width=2)
    d.line((231,129,245,121),fill='#a39d88',width=2)
    d.line((129,242,143,249),fill='#a0764d',width=4)
    d.line((239,247,252,237),fill='#a0764d',width=4)
    return im

def broken_span(bridge,water):
    original=bridge.convert('RGBA').resize((512,512),Image.Resampling.LANCZOS)
    result=water.convert('RGBA').resize((512,512),Image.Resampling.LANCZOS)
    # Keep the two stub ends of the same stock-registered deck.
    mask=Image.new('L',(512,512))
    d=ImageDraw.Draw(mask)
    d.polygon([(159,85),(354,85),(354,211),(333,206),(308,216),(274,201),(246,216),(213,201),(188,211),(159,202)],fill=255)
    d.polygon([(159,300),(191,308),(221,298),(252,311),(278,300),(311,310),(334,305),(354,314),(354,424),(159,424)],fill=255)
    result.paste(original,(0,0),mask)
    d=ImageDraw.Draw(result)
    for points in [[(173,178),(168,216),(178,209)],[(207,189),(220,224),(225,209)],
                   [(327,189),(318,226),(335,204)],[(252,318),(243,289),(255,296)],
                   [(310,325),(301,283),(316,307)],[(215,270),(245,274),(247,282),(217,277)]]:
        d.polygon(points,fill='#584b3d',outline='#987f60',width=1)
    return result
