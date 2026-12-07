"""Rebuild the established card template using existing role art and officer faces."""
from pathlib import Path
import argparse,csv,hashlib,json,re
from PIL import Image,ImageChops,ImageDraw,ImageFont,ImageOps

def font(size,bold=False):
    return ImageFont.truetype('C:/Windows/Fonts/georgiab.ttf' if bold else 'C:/Windows/Fonts/georgia.ttf',size)

def fit_name(draw,label):
    for size in range(43,29,-1):
        if draw.textlength(label,font=font(size,True))<=420:return [label],size
    words=label.split()
    splits=[[' '.join(words[:i]),' '.join(words[i:])] for i in range(1,len(words))]
    for size in range(34,29,-1):
        eligible=[lines for lines in splits if all(draw.textlength(line,font=font(size,True))<=420 for line in lines)]
        if eligible:return min(eligible,key=lambda lines:abs(len(lines[0])-len(lines[1]))),size
    raise ValueError('Counter name does not fit: '+label)

def officer_art(path):
    original=Image.open(path).convert('RGBA')
    art=original.crop((78,82,434,349)).convert('RGB')
    background=Image.new('RGB',art.size,original.getpixel((55,85))[:3])
    channels=ImageChops.difference(art,background).split()
    difference=ImageChops.lighter(ImageChops.lighter(channels[0],channels[1]),channels[2])
    mask=difference.point(lambda x:min(255,max(0,(x-3)*35)))
    art=art.convert('RGBA');art.putalpha(mask)
    return art.crop(art.getbbox())

def build(mod,inputs,maps,output):
    rows=list(csv.DictReader((mod/'CSV/Units.csv').open(encoding='utf-8-sig')))
    metadata={u['Name']:u for b in json.loads(maps.read_text(encoding='utf-8-sig')) for u in b['Units']}
    commanders={re.search(r'\[HQ ([^]]+)\]',r['Name'])[1]:r['Name'].split(' [')[0][4:] for r in rows if r['IsCommander']=='true'}
    proof=[];report=[]
    for row in rows:
        name=row['Name'];info=metadata[name];hq=row['IsCommander']=='true';union=row['Country']=='ANA Union'
        label=name.split(' [')[0][4:]
        label=re.sub(r' (Brigade|Division|Battery)$','',label).upper().replace('’','\u2019')
        if hq:label=label.replace('ULYSSES S. ','U. S. ').replace('WILLIAM T. ','W. T. ')
        native=mod/'Graphics/Units'/row['Country']/(name+'.png')
        if hq:art=officer_art(native);provenance='Preserved existing source-matched officer face'
        else:
            role='battery' if row['Type']=='Artillery' else ('USA-cav' if union else 'CSA-cav') if row['IsCavalry']=='true' else 'USA' if union else 'CSA'
            art=Image.open(inputs/(role+'.webp')).convert('RGBA');art=art.crop(art.getbbox());provenance='Existing '+role+'.webp'
        card=Image.new('RGBA',(512,512));d=ImageDraw.Draw(card)
        side='#2b495e' if union else '#655f50';edge='#8fa6af' if union else '#b7a47c'
        d.rounded_rectangle((24,24,488,476),radius=18,fill='#242b2b',outline='#c1ac7d',width=3)
        d.rounded_rectangle((31,31,481,469),radius=13,fill='#e4dac2',outline=edge,width=2)
        d.rounded_rectangle((33,33,479,74),radius=11,fill=side)
        d.rectangle((33,61,479,74),fill=side)
        branch='HEADQUARTERS' if hq else 'FIELD ARTILLERY' if row['Type']=='Artillery' else 'CAVALRY' if row['IsCavalry']=='true' else 'INFANTRY'
        d.text((256,53),('UNION' if union else 'CONFEDERATE')+'  ·  '+branch,anchor='mm',font=font(17,True),fill='#f4ead0')
        lines,size=fit_name(d,label)
        for i,line in enumerate(lines):
            d.text((256,112 if len(lines)==1 else 96+i*35),line,anchor='mm',font=font(size,True),fill='#282b28')
        d.line((62,146,450,146),fill='#a68c5d',width=2)
        art=ImageOps.contain(art,(350,218),Image.Resampling.LANCZOS)
        card.alpha_composite(art,((512-art.width)//2,370-art.height))
        role='HEADQUARTERS' if hq else str(info['Guns'])+' GUNS' if row['Type']=='Artillery' else info['Rank'].upper()
        d.text((256,392),role,anchor='mm',font=font(23,True),fill='#37392f')
        key=name.rsplit('[',1)[1].rstrip(']');parent=key.split('-')[0]
        affiliation=commanders.get(parent)
        footer=(affiliation+' · COMMAND').upper() if affiliation and not hq else 'ARMY HEADQUARTERS' if hq and key in {'HQ grant','HQ pemberton','HQ johnston'} else 'HEADQUARTERS' if hq else 'VICKSBURG · OPERATIONAL FORCE' if parent=='op' else 'VICKSBURG · FIELD FORCE'
        d.rectangle((33,421,479,463),fill=side)
        fs=18
        while d.textlength(footer,font=font(fs,True))>425:fs-=1
        d.text((256,443),footer,anchor='mm',font=font(fs,True),fill='#f3e8c9')
        dest=output/'ANA-Vicksburg/Graphics/Units'/row['Country']/(name+'.png');dest.parent.mkdir(parents=True,exist_ok=True);card.save(dest,optimize=True)
        report.append({'path':dest.relative_to(output/'ANA-Vicksburg').as_posix(),'sha256':hashlib.sha256(dest.read_bytes()).hexdigest(),'art':provenance,'printedName':label,'hq':hq})
        if hq or len(proof)<6:proof.append((label,card))
    proof=proof[:24]
    canvas=Image.new('RGB',(1440,((len(proof)+5)//6)*260),'#c9c1ac');pd=ImageDraw.Draw(canvas)
    for i,(label,card) in enumerate(proof):
        card=card.resize((235,235),Image.Resampling.LANCZOS);x=i%6*240;y=i//6*260;canvas.paste(card,(x,y),card);pd.text((x+5,y+235),label[:26],font=font(11),fill='#282b28')
    canvas.save(output/'readable-counter-proof.jpg',quality=95)
    (output/'counter-receipt.json').write_text(json.dumps({'count':len(report),'headquarters':sum(x['hq'] for x in report),'csvSHA256':hashlib.sha256((mod/'CSV/Units.csv').read_bytes()).hexdigest(),'files':report},indent=2),encoding='utf-8')
    print(len(report),'counter faces;',sum(x['hq'] for x in report),'preserved officer portraits; CSV and native filenames unchanged.')

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('mod',type=Path);p.add_argument('inputs',type=Path);p.add_argument('maps',type=Path);p.add_argument('output',type=Path);a=p.parse_args();a.output.mkdir(parents=True,exist_ok=True);build(a.mod,a.inputs,a.maps,a.output)
