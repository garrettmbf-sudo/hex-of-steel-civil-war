"""Repaint the Etowah reach and all three states from the shipped atlas."""
import io
import math
import sys
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import binary_dilation, distance_transform_edt, gaussian_filter

root, output, proof = map(Path, sys.argv[1:])
prefix = 'The-Gates-of-Georgia-Ground/Landscape/'
site = 4457
left, top, right, bottom = 3930, 6400, 4350, 6680
size = right-left, bottom-top
bands = {k: Image.open(root/f'ground-{k:02d}.jpg').convert('RGB') for k in (12,13)}
base = Image.new('RGB', size)
for k, band in bands.items():
    a, b = max(top,512*k), min(bottom,512*(k+1))
    base.paste(band.crop((left,a-512*k,right,b-512*k)), (0,a-top))

def smooth(points):
    p = np.asarray(points)
    t = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
    return PchipInterpolator(t,p)(np.linspace(0,t[-1],int(t[-1]*3)))

def water(rgb):
    r,g,b=rgb.astype('int16').transpose(2,0,1)
    return (g>r+9)&(b>r+7)

# Keep the outer course of the reach. Carry the interior channel west of
# the southern approach and through the crossing once, transversely.
channel = smooth([(3940,6667),(3980,6639),(4000,6601),(4011,6563),
                  (4040,6537),(4081,6520),(4112,6515),(4157,6489),
                  (4204,6465),(4240,6458),(4280,6447),(4323,6445),(4355,6438)])
# Keep the installed southern and northern rail sockets.
route = smooth([(4035.2,6438.3),(4048.8,6436),(4060.8,6438.9),(4069.4,6447.9),
                (4074.1,6460.7),(4076.2,6478.3),(4090.4,6488.9),(4099.2,6499.5),
                (4102.6,6511.3),(4099.2,6523.2),(4090.4,6533.8),(4076.2,6544.4),
                (4076.9,6563.5),(4080.4,6581.2),(4087.8,6599.3),(4098.6,6615.5),
                (4111.3,6628.3),(4126.8,6639.6),(4147.8,6655.9),(4168.4,6673.3)])
yy,xx=np.mgrid[top:bottom,left:right]
def line_mask(points,width):
    a=Image.new('L',size)
    ImageDraw.Draw(a).line([tuple(p-(left,top)) for p in points],fill=255,width=width,joint='curve')
    return np.asarray(a)>0

orig=np.asarray(base).astype('float32')
wet0=water(orig)
# Fade the repaint at the unchanged upstream and downstream channel.
zone=np.clip((xx-3942)/38,0,1)*np.clip((4315-xx)/25,0,1)*np.clip((6660-yy)/36,0,1)
track=line_mask(route,13)
mask=binary_dilation(wet0,iterations=8)|binary_dilation(track,iterations=2)
indices=distance_transform_edt(mask,return_indices=True,return_distances=False)
fill=gaussian_filter(orig[tuple(indices)],(4.4,4.4,0))
# Borrow the fine grain of dry meadow beside the reach. Keep the locally
# interpolated color so the reconstructed bank blends into its neighbors.
texture=orig[12:54,124:167].copy()
texture-=gaussian_filter(texture,(2.2,2.2,0))
grain=np.tile(texture,(math.ceil(size[1]/42),math.ceil(size[0]/43),1))[:size[1],:size[0]]
fill+=grain*.68
remove=gaussian_filter(mask.astype('float32'),1.0)*zone
plain=orig+(fill-orig)*remove[...,None]
open_water=line_mask(channel,31)
edge=distance_transform_edt(open_water)
shore=gaussian_filter(line_mask(channel,37).astype('float32'),1.0)*zone
plain+=(np.array([115,119,87])-plain)*shore[...,None]*.65
blue=np.array([69,111,106])+((np.clip(1-edge/13,0,1)*15)+np.sin(xx*.24+yy*.53)*1.7)[...,None]
alpha=gaussian_filter(open_water.astype('float32'),.9)*zone
plain+=(blue-plain)*alpha[...,None]
terrain=Image.fromarray(np.uint8(plain.clip(0,255)))

def render(mode):
    # Draw at twice atlas resolution so the 264-pixel state plates retain detail.
    im=terrain.resize((size[0]*2,size[1]*2),Image.Resampling.BICUBIC)
    d=ImageDraw.Draw(im)
    sample=np.round(route-(left,top)).astype(int)
    wet=open_water[sample[:,1],sample[:,0]]
    transitions=np.flatnonzero(np.diff(wet))
    assert len(transitions)==2,transitions
    start,end=transitions
    cuts=[(route,mode)] if mode=='open' else [
        (route[:start-6],'open'),(route[end+7:],'open')]
    if mode=='untracked':
        cuts.append((route[start-12:end+13],'untracked'))
    for path,state in cuts:
        p=(path-(left,top))*2
        d.line(list(map(tuple,p)),fill='#594734',width=13,joint='curve')
        d.line(list(map(tuple,p)),fill='#a47e53',width=9,joint='curve')
        for j in range(8,len(p)-8,9):
            dx,dy=p[j+3]-p[j-3]
            normal=np.array([-dy,dx])/math.hypot(dx,dy)
            d.line([tuple(p[j]-normal*5),tuple(p[j]+normal*5)],fill='#66492e',width=2)
        if state=='open':
            delta=np.gradient(p,axis=0)
            normal=delta[:,::-1]*[-1,1]/np.linalg.norm(delta,axis=1)[:,None]
            for side in (-2.8,2.8):
                d.line(list(map(tuple,p+normal*side)),fill='#302923',width=2)
    return im

def state_plate(art,cell):
    # This samples the full-resolution render before the landscape is downsized.
    col,row=divmod(cell,67)
    x=2*(224+110*(row+.5*(col%2==0))-left)
    y=2*(224+110*math.sqrt(.75)*col-top)
    s=5.1*math.sqrt(.75)/4.42
    return art.transform((264,264),Image.Transform.EXTENT,(x-132,y-132*s,x+132,y+132*s),Image.Resampling.BICUBIC)

files={}
def save(name,img,fmt,**kw):
    b=io.BytesIO()
    img.save(b,fmt,**kw)
    files[prefix+name]=b.getvalue()

panels=[]
for mode in ('open','closed','untracked'):
    art=render(mode)
    plate=state_plate(art,site)
    save(f'Crossings/{site}-{mode}.png',plate.transpose(Image.Transpose.ROTATE_90),'PNG',optimize=True)
    panels.append((mode,plate))
    if mode=='open':
        src=art.resize(size,Image.Resampling.LANCZOS)
        for k,band in bands.items():
            a,b=max(top,512*k),min(bottom,512*(k+1))
            band.paste(src.crop((0,a-top,right-left,b-top)),(left,a-512*k))
            save(f'ground-{k:02d}.jpg',band,'JPEG',quality=94,subsampling=0,optimize=True)
        # Keep the dry neighbor's close detail in the same registration.
        for cell in (4524,):
            plate=state_plate(art,cell)
            save(f'Crossings/{cell}-detail.png',plate.transpose(Image.Transpose.ROTATE_90),'PNG',optimize=True)
assert all(len(v)<262144 for k,v in files.items() if k.endswith('.png'))
with ZipFile(output,'w',ZIP_DEFLATED) as z:
    for name,data in sorted(files.items()):
        z.writestr(name,data)
with ZipFile(output) as z:
    assert z.testzip() is None
sheet=Image.new('RGB',(3*280,320),'#28241d')
d=ImageDraw.Draw(sheet)
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',17)
for k,(mode,im) in enumerate(panels):
    d.text((8+k*280,10),f'Etowah 4457 · {mode}',font=font,fill='#f7e6cb')
    sheet.paste(im,(8+k*280,43))
sheet.save(proof,quality=93,subsampling=0)
