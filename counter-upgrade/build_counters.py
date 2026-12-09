"""Re-render the existing native counter deck; gameplay keys and data are immutable.

Inputs are Dotbot's original transparent figures and the user's named color portraits.
No generated faces or inferred formation identities. Requires Pillow.
"""
import argparse, csv, hashlib, json, re, zipfile
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops, ImageOps

ROOT = Path(__file__).resolve().parent
SOURCE = ROOT / 'source'
OUT = ROOT / 'output'
FONT = Path('C:/Windows/Fonts/arialbd.ttf')
FONT_NARROW = Path('C:/Windows/Fonts/ARIALNB.TTF')
PALETTES = {
    'ANA Union': {'frame':'#142d4d','rim':'#74b7e5','field':'#d9e6ed','header':'#234f7d','accent':'#e2b45f','ink':'#ffffff'},
    'ANA Confederacy': {'frame':'#572b33','rim':'#eed5a1','field':'#291923','header':'#853b43','accent':'#e5c17b','ink':'#fff5df'},
}
SPECIAL = {
    'baird-2': ('J. H. KING', 'BAIRD · XIV CORPS', 'John H. King’s Infantry Brigade'),
    'reynolds-2': ('E. A. KING', 'REYNOLDS · XIV', 'Edward A. King’s Infantry Brigade'),
    'negley-1': ('JOHN BEATTY', 'NEGLEY · XIV CORPS', 'John Beatty’s Infantry Brigade'),
    'vancleve-1': ('SAMUEL BEATTY', 'VAN CLEVE · XXI', 'Samuel Beatty’s Infantry Brigade'),
    'gists-1': ('COLQUITT', 'GIST’S BRIGADE', 'Gist’s Infantry Brigade — Col. Peyton H. Colquitt'),
    'wilder-1': ('WILDER', 'MOUNTED INF. BRIGADE', 'John T. Wilder’s Mounted Infantry Brigade'),
    'cleburne-1': ('S. A. M. WOOD', 'CLEBURNE · HILL’S', 'S. A. M. Wood’s Infantry Brigade'),
    'cheatham-2': ('P. SMITH', 'CHEATHAM · POLK’S', 'Preston Smith’s Infantry Brigade'),
    'hood-battery': ('VIRGINIA', 'REPRESENTATIVE SECTION', 'Representative Virginia Artillery Section'),
}
BATTERIES = {
    'wilder-battery': ('LILLY’S', '18TH INDIANA BATTERY'),
    'brannan-battery': ('BATTERY I', '4TH U.S. ARTILLERY'),
    'palmer-battery': ('BATTERY F', '1ST OHIO ARTILLERY'),
    'wood-battery': ('BATTERY E', '1ST OHIO ARTILLERY'),
    'sheridan-battery': ('BATTERY G', '1ST MISSOURI ARTILLERY'),
    'steedman-battery': ('BATTERY M', '1ST ILLINOIS ARTILLERY'),
    'cheatham-battery': ('W. B. SMITH', 'MISSISSIPPI BATTERY'),
    'cleburne-battery': ('SEMPLE’S', 'ALABAMA BATTERY'),
    'stewart-battery': ('FENNER’S', 'LOUISIANA BATTERY'),
    'liddell-battery': ('SWETT’S', 'MISSISSIPPI BATTERY'),
}

def digest(p): return hashlib.sha256(p.read_bytes()).hexdigest()

def roster():
    rows = list(csv.DictReader((SOURCE/'Units.csv').open(encoding='utf-8-sig')))
    placed = {r['Unit']: r for r in csv.DictReader((SOURCE/'Placement.csv').open(encoding='utf-8-sig'))}
    portraits = {r['nativeUnit']: r for r in csv.DictReader((SOURCE/'Portraits/commanders.csv').open(encoding='utf-8-sig')) if r['nativeUnit']}
    assert len(rows) == 111 and len(placed) == 97 and len(portraits) == 22
    return rows, placed, portraits

def identity(row, rec):
    name = row['Name'].removeprefix('ANA ').split(' [')[0]
    key = rec.get('Id', '')
    hq = row['IsCommander'] == 'true'
    artillery = row['Type'] == 'Artillery'
    boat = row['Type'] == 'Boat'
    cavalry = row['IsCavalry'] == 'true'
    mounted = key == 'wilder-1'
    role = 'BRIGADE HQ' if key == 'wilder' else 'DIVISION HQ' if hq else 'ARTILLERY' if artillery else 'IRONCLAD' if boat else 'MOUNTED INF.' if mounted else 'CAVALRY' if cavalry else 'ENGINEERS' if row['IsEngineers']=='true' else 'PARTISANS' if row['IsPartisans']=='true' else 'INFANTRY'
    division = rec.get('Formation', '').removesuffix(' Division').replace('Cleve', 'Van Cleve')
    corps = rec.get('Corps','').split(' · ')[0].replace(' Corps','').replace('Provisional Division','PROVISIONAL').replace('Virginia detachment','VIRGINIA DET.').replace('Reserve','RESERVE')
    affiliation = ' · '.join(x for x in (division.upper(), corps.upper()) if x)
    full = name
    if key in SPECIAL:
        main, sub, full = SPECIAL[key]
    elif key in BATTERIES:
        main, sub = BATTERIES[key]
    elif hq and key:
        surname = 'VAN CLEVE' if key=='vancleve' else name.rsplit(' ',1)[-1].upper()
        surname = {'johnson_u':'R. W. JOHNSON','johnson_c':'B. R. JOHNSON','wood':'T. J. WOOD'}.get(key,surname)
        main, sub = surname, corps.upper()
    elif key:
        main, sub = name.removesuffix(' Brigade').upper(), affiliation
        if ' Brigade' in name:
            full = rec['HistoricalCommander'] + '’s Infantry Brigade'
    else:
        generic = {
            'Infantry Brigade': ('INFANTRY', 'GENERIC BRIGADE'),
            'Cavalry Brigade': ('CAVALRY', 'GENERIC BRIGADE'),
            'Field Battery': ('FIELD BATTERY', 'GENERIC ARTILLERY'),
            'Division Headquarters': ('HEADQUARTERS', 'GENERIC DIVISION HQ'),
            'Partisan Detachment': ('PARTISANS', 'GENERIC DETACHMENT'),
            'Engineer Detachment': ('ENGINEERS', 'GENERIC DETACHMENT'),
            'River Ironclad': ('IRONCLAD', 'GENERIC RIVER VESSEL'),
        }
        main, sub = generic[name]
    return dict(role=role, main=main, sub=sub, fullName=full, affiliation=affiliation,
                commander=rec.get('HistoricalCommander',''), id=key, named=bool(key))

def text_fit(d, xy, text, width, start, minimum, fill, metrics, field, font=FONT):
    for size in range(start,minimum-1,-1):
        ft = ImageFont.truetype(str(font),size)
        if d.textlength(text,font=ft) <= width:
            d.text(xy,text,font=ft,fill=fill,anchor='mm',stroke_width=0)
            metrics[field] = {'text':text,'fontPixels512':size,'width':round(d.textlength(text,font=ft),2)}
            return
    raise ValueError(f'Counter text does not fit: {text}')

def figure(row, rec, portraits):
    if row['IsCommander']=='true' and row['Name'] in portraits:
        p = portraits[row['Name']]
        path = SOURCE/'Portraits'/p['cutout']
        im = Image.open(path).convert('RGBA')
        im = im.crop(im.getchannel('A').getbbox())
        # Consistent upper bust crop and medallion, preserving the original color pixels.
        im = im.crop((0,0,im.width,round(im.height*.66)))
        return im, {'portrait':p['name'],'sourceMember':p['source'],'cutout':p['cutout'],'sha256':digest(path)}
    blue = row['Country']=='ANA Union'
    kind = 'HQ' if row['IsCommander']=='true' else 'battery' if row['Type']=='Artillery' else ('USA' if blue else 'CSA')+('-cav' if row['IsCavalry']=='true' or rec.get('Id')=='wilder-1' else '')
    im = Image.open(SOURCE/'Art'/(kind+'.webp')).convert('RGBA')
    return im.crop(im.getchannel('A').getbbox()), {'figure':kind+'.webp'}

def draw_counter(row, rec, portraits):
    info = identity(row,rec); p=PALETTES[row['Country']]
    im = Image.new('RGBA',(512,512)); d=ImageDraw.Draw(im); metrics={}
    # Keep the 0.9.1 canvas and footprint, including the shadow and transparent margins.
    d.rounded_rectangle((49,107,469,422),radius=21,fill='#10171c')
    d.rounded_rectangle((42,94,462,407),radius=21,fill=p['frame'],outline=p['rim'],width=4)
    d.rounded_rectangle((50,102,454,399),radius=15,fill=p['field'],outline=p['accent'],width=2)
    d.rounded_rectangle((57,109,447,149),radius=8,fill=p['header'])
    text_fit(d,(252,129),info['role'],365,29,26,p['ink'],metrics,'role')
    # White/buff uniforms read against navy; dark blue uniforms read against pale blue.
    if row['Country']=='ANA Confederacy':
        d.ellipse((133,161,375,305),fill='#492c3a')
    else:
        d.ellipse((133,161,375,305),fill='#edf3f3')
    if row['Type']=='Boat':
        d.polygon([(120,251),(392,251),(348,284),(170,284)],fill='#272e32',outline=p['accent'],width=3)
        d.polygon([(162,248),(208,206),(312,206),(358,248)],fill='#697a83',outline='#d8e1e4',width=2)
        d.rectangle((249,175,269,209),fill='#273039',outline='#b3c5ce',width=2)
        provenance={'figure':'original procedural ironclad'}
    else:
        fig,provenance=figure(row,rec,portraits)
        if row['IsCommander']=='true':
            fig.thumbnail((142,140),Image.Resampling.LANCZOS)
            d.ellipse((177,153,327,303),fill='#ece0bd',outline=p['accent'],width=3)
            layer=Image.new('RGBA',(150,150))
            layer.alpha_composite(fig,((150-fig.width)//2,150-fig.height))
            mask=Image.new('L',layer.size);ImageDraw.Draw(mask).ellipse((0,0,149,149),fill=255)
            layer.putalpha(ImageChops.multiply(layer.getchannel('A'),mask))
            im.alpha_composite(layer,(177,153))
        else:
            fig.thumbnail((357,148),Image.Resampling.LANCZOS)
            # A narrow light keyline separates unchanged figures from the faction field.
            alpha=fig.getchannel('A');halo=alpha.filter(ImageFilter.MaxFilter(5))
            outline=Image.new('RGBA',fig.size,'#fff0ce');outline.putalpha(halo.point(lambda a:round(a*.7)))
            outline.alpha_composite(fig)
            im.alpha_composite(outline,((512-fig.width)//2,298-fig.height))
    d.rounded_rectangle((57,302,447,392),radius=8,fill=p['frame'])
    d.line((67,303,437,303),fill=p['accent'],width=2)
    text_fit(d,(252,328),info['main'],370,41,29,p['ink'],metrics,'name',FONT_NARROW)
    text_fit(d,(252,369),info['sub'],368,24,19,'#f5dfab',metrics,'detail',FONT_NARROW)
    return im.resize((1024,1024),Image.Resampling.LANCZOS), dict(info, typography=metrics,provenance=provenance)

def proofs(rows, manifest, baseline):
    choices=['baird-2','reynolds-2','negley-1','vancleve-1','gists-1','cheatham-battery','hood','gists']
    selected=[next(r for r in rows if manifest[r['Country']+'/'+r['Name']]['id']==key) for key in choices]
    sheet=Image.new('RGB',(1440,1050),'#222c32');d=ImageDraw.Draw(sheet)
    d.text((36,25),'CHICKAMAUGA / COUNTER READABILITY',font=ImageFont.truetype(str(FONT),29),fill='#fff4d6')
    d.text((36,70),'Before / after at 260 px visible width. Exported artwork; not in-game.',font=ImageFont.truetype(str(FONT),19),fill='#bbccd1')
    for i,row in enumerate(selected):
        x=25+(i%4)*355;y=118+(i//4)*460
        name=row['Name'];country=row['Country']
        for j,root in enumerate((baseline,OUT/'A-Nation-Asunder')):
            img=Image.open(root/'Graphics/Units'/country/(name+'.png')).convert('RGBA')
            img=img.crop((84,188,940,846)).resize((260,200),Image.Resampling.LANCZOS)
            sheet.paste(img,(x+38,y+j*218),img)
        d.text((x+168,y+423),manifest[country+'/'+name]['main'],font=ImageFont.truetype(str(FONT_NARROW),21),fill='#e8d09a',anchor='mm')
    sheet.save(OUT/'counter-before-after.jpg',quality=94)
    hqs=[r for r in rows if r['IsCommander']=='true' and manifest[r['Country']+'/'+r['Name']]['named']]
    sheet=Image.new('RGB',(1440,1100),'#222c32');d=ImageDraw.Draw(sheet)
    d.text((25,20),'22 NAMED HEADQUARTERS / ONE COLOR PORTRAIT SET',font=ImageFont.truetype(str(FONT),27),fill='#fff4d6')
    for i,row in enumerate(hqs):
        image=Image.open(OUT/'A-Nation-Asunder/Graphics/Units'/row['Country']/(row['Name']+'.png')).convert('RGBA').crop((84,188,940,846)).resize((222,171),Image.Resampling.LANCZOS)
        sheet.paste(image,(20+(i%6)*238,82+(i//6)*246),image)
    sheet.save(OUT/'commander-color-proof.jpg',quality=94)

def build(baseline):
    rows,placed,portraits=roster();manifest={}
    for row in rows:
        art,info=draw_counter(row,placed.get(row['Name'],{}),portraits)
        path=OUT/'A-Nation-Asunder/Graphics/Units'/row['Country']/(row['Name']+'.png')
        path.parent.mkdir(parents=True,exist_ok=True)
        # Native indexed PNGs, as in the upstream deck, with more palette entries (256 vs 90).
        art.quantize(colors=256,method=Image.Quantize.FASTOCTREE,dither=Image.Dither.NONE).save(path,optimize=True)
        manifest[row['Country']+'/'+row['Name']]=dict(info,png=path.relative_to(OUT).as_posix(),sha256=digest(path))
    (OUT/'counter-manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
    with (OUT/'unit-display-names.csv').open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.writer(f);w.writerow(['Country','NativeKey','MainLabel','DetailLabel','FullDisplayName','HistoricalCommander','Affiliation'])
        for row in rows:
            m=manifest[row['Country']+'/'+row['Name']];w.writerow([row['Country'],row['Name'],m['main'],m['sub'],m['fullName'],m['commander'],m['affiliation']])
    proofs(rows,manifest,baseline)
    return manifest

if __name__=='__main__':
    a=argparse.ArgumentParser();a.add_argument('--baseline',type=Path,required=True);args=a.parse_args()
    m=build(args.baseline);print(f'Rendered {len(m)} counters; {sum("portrait" in r["provenance"] for r in m.values())} named color portraits.')
