"""Export named portrait assets from the user's ZIP; no generated likenesses.

Requires Pillow. Only alpha trim, proportional resampling and transparent
placement are applied. Frame/counter styling belongs to Dotbot's renderer.
"""
import argparse
import csv
import hashlib
import io
import json
import zipfile
from pathlib import Path
from PIL import Image, ImageOps, __version__ as pillow_version


def fit(source,size,padding):
    source=source.convert('RGBA')
    bounds=source.getchannel('A').getbbox()
    if not bounds:raise ValueError('Empty portrait')
    image=ImageOps.contain(source.crop(bounds),(size[0]-padding*2,size[1]-padding*2),Image.Resampling.LANCZOS)
    canvas=Image.new('RGBA',size)
    canvas.alpha_composite(image,((size[0]-image.width)//2,(size[1]-image.height)//2))
    return canvas


def safe(part):
    if not part or part in ('.','..') or any(c in part for c in '<>:"/\\|?*'):
        raise ValueError('Unsafe output key')
    return part


def build(archive,mapping,out):
    if out.exists() and any(out.iterdir()):raise ValueError('Choose a new empty output folder')
    data=json.loads(mapping.read_text(encoding='utf-8'))
    source_receipts=[]
    with zipfile.ZipFile(archive) as z:
        for c in data['commanders']:
            name,country=safe(c['name']),safe(c['country'])
            c['portrait']=(Path('Portraits')/country/(name+'.png')).as_posix()
            c['cutout']=(Path('Cutouts')/country/(name+'.png')).as_posix()
            c['nativeSprite']=((Path('Native HQ Sprites/Graphics/Units')/country/(safe(c['nativeUnit'])+'.png')).as_posix()
                               if c['nativeUnit'] else None)
            raw=z.read(c['source'])
            source=Image.open(io.BytesIO(raw)).convert('RGBA')
            targets=[('Portraits',name,(212,308),4),('Cutouts',name,source.size,0)]
            if c['nativeUnit']:targets.append(('Native HQ Sprites/Graphics/Units',safe(c['nativeUnit']),(1024,1024),125))
            for folder,stem,size,pad in targets:
                dest=out/folder/country/(stem+'.png');dest.parent.mkdir(exist_ok=True,parents=True)
                if folder=='Cutouts':source.save(dest,optimize=True)
                else:fit(source,size,pad).save(dest,optimize=True)
            source_receipts.append({'id':c['id'],'member':c['source'],'sha256':hashlib.sha256(raw).hexdigest(),'size':list(source.size)})
    for name in ('README.md',):
        (out/name).write_bytes((mapping.parent/name).read_bytes())
    (out/'commanders.json').write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
    with (out/'commanders.csv').open('w',encoding='utf-8',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=list(data['commanders'][0]))
        writer.writeheader();writer.writerows(data['commanders'])
    (out/'source-receipt.json').write_text(json.dumps({'portraitArchiveSHA256':hashlib.sha256(archive.read_bytes()).hexdigest(),
        'pillowVersion':pillow_version,'operations':'RGBA conversion, alpha-only trim, proportional Lanczos fit, transparent canvas placement',
        'sourceMembers':source_receipts},indent=2)+'\n')
    hashes={p.relative_to(out).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(out.rglob('*')) if p.is_file()}
    (out/'SHA256.json').write_text(json.dumps(hashes,indent=2)+'\n')
    return data


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--portraits',type=Path,required=True)
    parser.add_argument('--mapping',type=Path,default=Path(__file__).with_name('commanders.json'))
    parser.add_argument('--out',type=Path,required=True)
    args=parser.parse_args();data=build(args.portraits,args.mapping,args.out)
    print('Exported',len(data['commanders']),'named commanders;',sum(bool(c['nativeUnit']) for c in data['commanders']),'native HQ sprites')
