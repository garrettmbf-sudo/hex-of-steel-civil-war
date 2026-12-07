"""Compose named native chits without changing unit CSVs, saves or combat values."""
import argparse,csv,json,math,re,hashlib
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageOps
import numpy as np
from scipy.ndimage import label
N=384
FG='#fff2d6'
fontroot=Path('/usr/share/fonts/truetype')
def font(px,kind='bold'):
    paths={'bold':'dejavu/DejaVuSansCondensed-Bold.ttf','serif':'liberation/LiberationSerif-Bold.ttf','plain':'dejavu/DejaVuSans.ttf'}
    p=fontroot/paths[kind]
    if not p.exists():p=fontroot/('dejavu/DejaVuSerif-Bold.ttf' if kind=='serif' else 'dejavu/DejaVuSans-Bold.ttf')
    return ImageFont.truetype(str(p),px)
def title(draw,text,xy,w,maxsize,minsize,kind='bold',color=FG):
    for n in range(maxsize,minsize-1,-1):
        f=font(n,kind)
        if draw.textlength(text,font=f)<=w:
            draw.text(xy,text,anchor='mm',font=f,fill=color)
            return n
    raise ValueError(f'Text does not fit: {text}')
def lines(n):
    return {'Army of Tennessee':'ARMY OF TENNESSEE','Army of the Tennessee':'ARMY OF THE TENNESSEE',
       'Army of the Cumberland':'CUMBERLAND ARMY','Army of the Ohio':'ARMY OF THE OHIO',
       'Army of Mississippi':'ARMY OF MISSISSIPPI','XVI Corps detachment':'XVI CORPS DET.'}.get(n,n.upper())
def role_title(id,n):
    heads={'johnston':'J. E. Johnston','hardee':'W. J. Hardee','hood':'John Bell Hood','polk':'Leonidas Polk',
           'schofield':'J. M. Schofield','thomas':'George H. Thomas','mcpherson':'J. B. McPherson','blair':'Frank P. Blair Jr.'}
    artillery={'cumberland-guns':'Cumberland Guns','tennessee-guns':'Tennessee Guns','hardee-guns':'Hardee’s Guns','hood-guns':'Hood’s Guns'}
    if id in heads:return heads[id]
    if id in artillery:return artillery[id]
    if id=='seventeenth-four':return '4th Division'
    return n.removesuffix(' Division').removesuffix(' Cavalry').removesuffix('’s')
def source(raw,focus=False,alt=False):
    im=Image.open(raw).convert('RGBA')
    if focus:
        arr=np.asarray(im).copy()
        groups,num=label(arr[...,3]>32,structure=np.ones((3,3)))
        counts=np.bincount(groups.ravel());counts[0]=0
        group=counts.argsort()[-2 if alt and (counts>1000).sum()>1 else -1]
        keep=groups==group
        yy,xx=np.nonzero(keep);a,b,c,d=xx.min(),yy.min(),xx.max()+1,yy.max()+1
        if c-a>=80 and d-b>=90:
            # Pad the component so antialiased outlines aren't clipped.
            from scipy.ndimage import binary_dilation
            arr[...,3]*=binary_dilation(keep,iterations=1)
            im=Image.fromarray(arr).crop((max(0,a-3),max(0,b-3),c+3,d+3))
    return im.crop(im.getchannel('A').getbbox())
def mounted(raw):
    im=Image.open(raw).convert('RGBA')
    w,h=im.size
    mask=Image.new('L',im.size,0)
    # Isolate the lower-right complete horse and rider. The polygon avoids the
    # adjacent upper horse's hooves, which overlap a simple rectangular crop.
    coords=[(.50,.49),(.62,.45),(.70,.43),(.76,.51),(.83,.54),(1,.54),(1,1),(.50,1)]
    ImageDraw.Draw(mask).polygon([(int(x*w),int(y*h)) for x,y in coords],fill=255)
    arr=np.asarray(im).copy();arr[...,3]*=np.asarray(mask,dtype=np.uint8)//255
    groups,_=label(arr[...,3]>32,structure=np.ones((3,3)))
    counts=np.bincount(groups.ravel());counts[0]=0
    from scipy.ndimage import binary_dilation
    arr[...,3]*=binary_dilation(groups==counts.argmax(),iterations=1)
    im=Image.fromarray(arr);return im.crop(im.getchannel('A').getbbox())
def shade_gun_uniform(pic):
    arr=np.asarray(pic).copy()
    f=arr[...,:3].astype(np.float32)
    amount=np.clip((f[...,2]-f[...,0]-3)/36,0,.83)[...,None]
    # Remove Federal-blue cast from the borrowed crew drawing. This is
    # representative field artillery art, not a portrait of a named crew.
    g=np.mean(f,axis=2,keepdims=True)
    arr[...,:3]=np.uint8(np.clip(f+(g+np.array([12,8,3])-f)*amount,0,255))
    return Image.fromarray(arr)
def photo(file,rec,side,size=202):
    im=Image.open(file).convert('L');w,h=im.size
    x,y,cut=rec['crop'];dim=w*cut
    x=min(w-dim/2,max(dim/2,x*w));y=min(h-dim/2,max(dim/2,y*h))
    plane=im.crop((round(x-dim/2),round(y-dim/2),round(x+dim/2),round(y+dim/2))).resize((size,size),Image.Resampling.LANCZOS)
    plane=ImageOps.autocontrast(plane,cutoff=(1,1))
    Y,X=np.mgrid[0:size,0:size];R=np.hypot((X-size/2)/(size/2),(Y-size/2)/(size/2))
    p=np.asarray(plane,dtype='float32')/255
    p=np.clip((.07+p*.94)*(1-.24*np.maximum(.0,R-.36)),0,1)
    xs=[(29,44,56),(135,118,99),(243,222,183)] if side=='us' else [(45,40,37),(143,119,97),(249,226,189)]
    ar=np.stack([np.interp(p,[0,.48,1],[x[c] for x in xs]) for c in range(3)],axis=-1).astype('uint8')
    out=Image.fromarray(ar,'RGB').convert('RGBA');mk=Image.new('L',(size,size),0)
    ImageDraw.Draw(mk).ellipse((1,1,size-2,size-2),fill=255);out.putalpha(mk)
    return out
def piece(data,photos,catalog,figures):
    side,id,name,parent,kind=data
    i=Image.new('RGBA',(N,N));d=ImageDraw.Draw(i)
    d.rounded_rectangle((13,17,371,370),radius=31,fill=(20,21,22,105))
    d.rounded_rectangle((12,10,372,367),radius=28,fill='#24262a',outline='#15191d',width=5)
    d.rounded_rectangle((20,18,364,356),radius=23,outline='#87908c',width=2)
    band='#28485f' if side=='us' else '#684735'
    border='#87a5b6' if side=='us' else '#b29b78'
    cream='#aa997e' if side=='us' else '#ac9879'
    d.rounded_rectangle((25,24,359,338),radius=22,fill=band)
    d.rounded_rectangle((31,75,353,283),radius=15,fill=cream)
    d.rounded_rectangle((35,78,349,265),radius=12,fill=('#c0b093' if side=='us' else '#c4ad87'))
    # A lithographer's dry vignette, not glossy UI gradients.
    wash=Image.new('RGBA',(310,182),(0,0,0,0))
    w=np.asarray(wash).copy(); yy,xx=np.mgrid[:182,:310]
    v=np.clip(1-((xx-155)/173)**2-((yy-80)/128)**2,0,1)
    w[:,:,:3]=[240,220,176]; w[:,:,3]=np.uint8(41*v)
    i.alpha_composite(Image.fromarray(w),(37,82))
    d.line((37,80,347,80),fill='#d0bd99',width=2)
    d.line((32,71,352,71),fill=border,width=2)
    d.rounded_rectangle((26,282,358,350),radius=16,fill='#23292e' if side=='us' else '#352d28')
    d.line((37,283,345,283),fill=border,width=2)
    role={'HQ':'COMMAND','Infantry':'INFANTRY','Cavalry':'CAVALRY','Artillery':'ARTILLERY'}[kind]
    title(d,lines(parent),(192,48),300,25,19,color='#f4e8cf')
    if kind=='HQ':
        d.ellipse((86,77,298,282),fill='#534b41',outline='#ebc994',width=3)
        i.alpha_composite(photo(photos/(id+'.jpg'),catalog[id],side,199),(92,80))
        d.polygon([(59,171),(69,181),(59,191),(49,181)],fill=border)
        d.polygon([(325,171),(335,181),(325,191),(315,181)],fill=border)
    else:
        sprite=figures[(side,kind)].copy()
        sprite.thumbnail((308,198),Image.Resampling.LANCZOS)
        # Fit keeps the soldiers, cavalry mounts and gun crews off the type bands.
        x=(N-sprite.width)//2;y=82+(192-sprite.height)//2
        drop=Image.new('RGBA',sprite.size,(58,46,36,0))
        drop.putalpha(sprite.getchannel('A').filter(ImageFilter.GaussianBlur(3)).point(lambda a:int(a*.28)))
        i.alpha_composite(drop,(x+2,y+3));i.alpha_composite(sprite,(x,y))
    big=role_title(id,name).upper()
    t=title(d,big,(192,311),309,43,26,kind='serif')
    title(d,role,(192,338),250,18,17,color='#dfc9a2')
    return i,t,big
def main(a):
    opening=json.loads(a.opening.read_text())['formations']
    later=[]
    for g in json.loads(a.reinforcements.read_text())['groups']:
        later.extend([[g['side'],id,n,p,k] for id,n,p,k in g['formations']])
    rows=[r[:5] for r in opening]+later
    catalog=json.loads(a.catalog.read_text()); assert len(rows)==43
    assert set(catalog)=={r[1] for r in rows if r[4]=='HQ'}
    allart={}
    for side,stem in [('us','USA'),('cs','CSA')]:
        allart[(side,'Infantry')]=source(a.art/f'{stem}.webp')
        allart[(side,'Cavalry')]=mounted(a.art/f'{stem}-cav.webp')
        gun=source(a.art/'battery.webp',focus=True,alt=(side=='cs'))
        allart[(side,'Artillery')]=shade_gun_uniform(gun) if side=='cs' else gun
    keys=[]
    a.proof.mkdir(parents=True,exist_ok=True)
    sample={}
    for row in rows:
        side,id,n,parent,kind=row
        im,px,short=piece(row,a.photos,catalog,allart)
        country='GOG Union' if side=='us' else 'GOG Confederacy'
        key=f'GOG {n} [{id}]'
        target=a.output/'Graphics'/'Units'/country/(key+'.png')
        target.parent.mkdir(parents=True,exist_ok=True)
        im.save(target,optimize=True)
        keys.append({'key':key,'country':country,'id':id,'parent':parent,'role':kind,'title':short,'title_px':px,
                     'sha256':hashlib.sha256(target.read_bytes()).hexdigest()})
        sample[id]=im
    a.keys.write_text(json.dumps(keys,indent=2,ensure_ascii=False)+'\n')
    examples=['thomas','mcpherson','schofield','blair','johnston','hardee','hood','polk','cox','cleburne','mccook','wheeler','cumberland-guns','hardee-guns']
    # A neutral background on purpose: this proof does not claim client rendering.
    canvas=Image.new('RGB',(1450,640),'#aeaa96'); gd=ImageDraw.Draw(canvas)
    gd.text((20,16),'THE GATES OF GEORGIA   /   ATLANTA 1864',font=font(34,'serif'),fill='#292920')
    gd.text((23,64),'Printed counter artwork   ·   Archival command likenesses   ·   Stock strength indicators are not shown',font=font(18,'plain'),fill='#463f32')
    for j,id in enumerate(examples):
        art=sample[id].resize((193,193),Image.Resampling.LANCZOS)
        canvas.paste(art,(18+202*(j%7),104+217*(j//7)),art)
    gd.text((23,548),'Readability proof, 64 pixels wide:',font=font(18,'plain'),fill='#463f32')
    for j,id in enumerate(examples):
        sprite=sample[id].resize((64,64),Image.Resampling.LANCZOS);canvas.paste(sprite,(21+j*75,570),sprite)
    canvas.save(a.proof/'Atlanta 1864 - Command and formation counters.jpg',quality=94,optimize=True)
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    for k in ('opening','reinforcements','photos','catalog','art','output','keys','proof'):p.add_argument(k,type=Path)
    main(p.parse_args())
