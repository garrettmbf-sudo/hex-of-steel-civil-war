"""Build an art-only delta over Ridges and Towns 0.6.16. No map writes."""
import json,math,sys
from pathlib import Path
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter,distance_transform_edt
from scipy.spatial import cKDTree
from osgeo import gdal
base,layout,corridors,dem,out,pkg=map(Path,sys.argv[1:])
s=json.loads(layout.read_text())
g=json.loads(corridors.read_text())
assert (s['width'],s['height'],s['band'])==(7763,11785,512) and tuple(map(lambda x:round(float(x),6),(base/'layout.txt').read_text().strip().split('|')))==(7763,11785,512,224,224)
out.mkdir(parents=True,exist_ok=True); (out/'Crossings').mkdir(exist_ok=True)
materials=Path(__file__).with_name('materials')
S=s['metres_per_pixel']; e,n=s['origin']
def center(i):
    x,y=divmod(i,67);return 224+110*(y+(.5 if x%2==0 else 0)),224+110*math.sqrt(.75)*x
XY=np.array([center(i) for i in range(8040)])
L,T,R,B=(1740,1510,3720,3970); W,H=R-L,B-T
original=Image.new('RGB',(W,H))
for i in range(T//512,(B-1)//512+1):
    a,b=max(T,i*512),min(B,i*512+512)
    with Image.open(base/f'ground-{i:02}.jpg') as band:
        original.paste(band.crop((L,a-i*512,R,b-i*512)),(0,a-T))
rgb=np.asarray(original,dtype='float32')
red,green,blue=rgb.transpose(2,0,1)
yy,xx=np.indices((H,W),dtype='float32')
edge=np.clip(np.minimum.reduce([xx,yy,W-1-xx,H-1-yy])/100,0,1)
route=Image.new('L',(W,H),0); pen=ImageDraw.Draw(route)
def point(q):
    return ((q[0]-e)/S-L,(n-q[1])/S-T)
for r in list(g['roads'].values())+list(g['rail'].values()):
    pen.line([point(p) for p in r['geometry_m']],fill=255,width=22,joint='curve')
# State-specific plates and settlement footprints get their own matching pass.
for f in (base/'Crossings').glob('*.png'):
    i=int(f.name.split('-')[0]);cx,cy=XY[i]-[L,T]
    if -120<cx<W+120 and -120<cy<H+120:
        pen.ellipse((cx-91,cy-85,cx+91,cy+85),fill=255)
# Reserve light and blue pixels near drawable transport, streams and banks.
water=(blue>red+4)&(blue>green-8)
route0=(np.asarray(route)>0)|water
away=np.clip(distance_transform_edt(~route0)/12,0,1)
z=gdal.Warp('',str(dem),format='MEM',dstSRS='EPSG:32616',
    outputBounds=(e+L*S,n-B*S,e+R*S,n-T*S),width=W,height=H,resampleAlg='bilinear',dstNodata=-9999).ReadAsArray()
valid=z>-9990
near=distance_transform_edt(~valid,return_distances=False,return_indices=True)
z=z[near[0],near[1]]
smooth=gaussian_filter(z,3.4)
dy,dx=np.gradient(smooth)
slope=np.hypot(dx,dy)/S
coherent=np.tanh((-.76*dx-.49*dy)/S*3.2)
crest=np.clip((smooth-gaussian_filter(smooth,15))/28,0,1)
rugged=np.clip((slope-.115)/.29,0,1)
stone=np.asarray(Image.open(materials/'stone.png').convert('L').resize((87,109)),dtype='float32')
stone=(stone-gaussian_filter(stone,3.2))/31
rockgrain=stone[yy.astype(int)%109,xx.astype(int)%87]
# Stronger shape than the previous grade, but slopes follow the real elevation.
broad=(20*coherent+13*crest+6*rockgrain)*rugged
shadow=-3.5*np.clip((smooth-260)/175,0,1)
fade=edge*away*np.clip(distance_transform_edt(valid)/46,0,1)
d=(broad+shadow)*fade
earth=crest*fade*rugged
rock=rgb+np.stack([d+12*earth,d+7*earth,d+1*earth],axis=-1)
land=Image.fromarray(np.uint8(np.rint(rock.clip(0,255))),'RGB')
trees=[]
for f in sorted(materials.glob('oak-*.png')):
    img=Image.open(f).convert('RGB')
    gx,gy=np.meshgrid(np.linspace(-1,1,img.width),np.linspace(-1,1,img.height))
    rr=np.sqrt(gx**2+gy**2)
    c=np.asarray(img,dtype='float32'); c=c*.8+np.array([23,29,14])
    img=Image.fromarray(np.uint8(c.clip(0,255))).convert('RGBA')
    img.putalpha(Image.fromarray(np.uint8(np.clip((1-rr)*4.6,0,1)*240)))
    trees.append(img)
rng=np.random.default_rng(18640507)
# Sample a single global pixel field so bands and hexes never reset the art.
gy,gx=np.mgrid[12:H-12:9,12:W-12:9]
xa=(gx.ravel()+rng.integers(-5,6,gx.size)); ya=(gy.ravel()+rng.integers(-5,6,gy.size))
dist,idx=cKDTree(XY).query(np.column_stack((xa+L,ya+T)))
wooded=tuple(map(int,Path(__file__).with_name('wooded-hexes-0612.txt').read_text().split()))
assert len(wooded)==len(set(wooded)) and min(wooded)>=0 and max(wooded)<8040
wood=np.zeros(8040,dtype=bool); wood[list(wooded)]=True
# Keep cultivated ground open; woodland clusters track existing woodland
# hexes and the painted vegetation, with varied clearings inside each patch.
gr=gaussian_filter(green-red,6)
field=np.clip((gr+10)/17,0,1)
n0=gaussian_filter(rng.standard_normal((H,W)).astype('float32'),15)
n1=gaussian_filter(rng.standard_normal((H,W)).astype('float32'),42)
cluster=np.clip(.55+n0*31+n1*54,0,1)
coverage=wood[idx]*fade[ya,xa]*field[ya,xa]*cluster[ya,xa]
put=(coverage>rng.random(xa.size)*1.04)&(away[ya,xa]>.95)&(dist<59)
for j in np.flatnonzero(put):
    x,y=xa[j],ya[j]
    w=int(rng.integers(5,15))
    t=trees[int(rng.integers(len(trees)))]
    if rng.random()<.5:t=t.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    t=t.resize((w,max(4,round(w*.85))),Image.Resampling.LANCZOS)
    land.paste(t,(x-w//2,y-t.height//2),t)
print(f'Painted {put.sum()} canopy pieces across the continuous registered northern atlas.')
assert put.sum()>800
modified={}
for i in range(T//512,(B-1)//512+1):
    name=f'ground-{i:02}.jpg'
    a,b=max(T,i*512),min(B,i*512+512)
    src=Image.open(base/name).copy(); src.paste(land.crop((0,a-T,W,b-T)),(L,a-i*512))
    src.save(out/name,quality=81,subsampling=0,optimize=True)
    modified[name]=(out/name).read_bytes()
# Closely crop roof timber as material, not a building that could cover a rail.
# Preserve every tile's existing geographic footprint and the water/track pixels.
roof=np.asarray(Image.open(materials/'shingles.png').convert('L').resize((34,75)),dtype='float32')
roof=(roof-gaussian_filter(roof,2.2))
def resurface(im,mat,zone=None):
    p=np.asarray(im.convert('RGB'),dtype='float32')
    r,g,b=p.transpose(2,0,1)
    # Strong warm roof pigments only. Water, ballast and clay routes do not qualify.
    q=np.clip((r-g-11)/13,0,1)*np.clip((g-b-1)/16,0,1)*np.clip((147-g)/58,0,1)
    if zone is not None:q*=zone
    Y,X=np.indices(r.shape)
    grain=mat[Y%mat.shape[0],X%mat.shape[1]]
    p+=q[:,:,None]*np.stack([1.15*grain+10,1.02*grain+6,.85*grain+3],axis=-1)
    return Image.fromarray(np.uint8(np.rint(p.clip(0,255))))
# Dalton/Resaca are the close-zoom test area. Work on each state independently.
for f in sorted((base/'Crossings').glob('*.png')):
    i=int(f.name.split('-')[0]); x,y=XY[i]
    if not any(math.hypot(*(XY[k]-[x,y]))<170 for k in (1566,2505)):continue
    if i==2571:continue
    im=Image.open(f); enhanced=resurface(im,roof)
    if np.asarray(im.convert('RGB')).tobytes()==enhanced.tobytes():continue
    if f.name=='1566-town.png':
        # Dalton depot in its existing square: platform lies on the town
        # side of the track; it does not interrupt the approach or clay lane.
        north=enhanced.transpose(Image.Transpose.ROTATE_270).convert('RGBA')
        ink=Image.new('RGBA',(792,792)); b=ImageDraw.Draw(ink)
        def xy(points):return [(3*x,3*y) for x,y in points]
        def polygon(points,c):b.polygon(xy(points),fill=c)
        def stroke(points,c,w):b.line(xy(points),fill=c,width=round(w*3))
        polygon([(68,147),(93,167),(98,161),(74,141)],(55,49,35,145))
        polygon([(69,143),(93,163),(96,159),(73,139)],(153,118,77,255))
        stroke([(69,143),(93,163)],(218,183,125,255),.8)
        for j in range(11):
            k=j/10
            stroke([(70+k*22,142+k*19),(73+k*22,140+k*19)],(80,62,43,230),.55)
        for x,y in [(99,159),(101,164),(106,164),(104,157)]:
            polygon([(x,y),(x+4,y+1),(x+4,y+4),(x,y+3)],(78,54,35,255))
            polygon([(x,y),(x+3,y-1),(x+6,y),(x+4,y+2)],(174,132,80,255))
        enhanced=Image.alpha_composite(north,ink.resize((264,264),Image.Resampling.LANCZOS)).convert('RGB').transpose(Image.Transpose.ROTATE_90)
    if im.mode=='RGBA':enhanced.putalpha(im.getchannel('A'))
    name='Crossings/'+f.name
    enhanced.save(out/name,optimize=True);modified[name]=(out/name).read_bytes()
# Restyle the mapped open wagon bridge. Coordinates here are the same playable
# plate rendered north-up, then returned to the shipped sprite orientation.
name='Crossings/2571-open.png'
im=Image.open(base/name).convert('RGB').transpose(Image.Transpose.ROTATE_270)
p=Image.new('RGBA',(792,792))
draw=ImageDraw.Draw(p)
x0,y0,x1,y1=76,49,120,91
length=math.hypot(x1-x0,y1-y0)
ux,uy=(x1-x0)/length,(y1-y0)/length
def deck(u,v):return (3*(x0+ux*u-uy*v),3*(y0+uy*u+ux*v))
def line(a,c,w):draw.line([deck(*b) for b in a],fill=c,width=round(3*w))
def rect(u,v,s,t,c):draw.polygon([deck(u,v),deck(s,v),deck(s,t),deck(u,t)],fill=c)
rect(0,-12,length,12,(55,41,29,255))
plank=np.asarray(Image.open(materials/'timber.png').convert('L'),dtype='float32')
for j,u in enumerate(np.arange(.7,length-.4,2.15)):
    aa=int(np.clip(139+(plank[j%len(plank)].mean()-plank.mean())*2,117,161))
    rect(u,-9.5,min(u+1.8,length),8.0,(aa+20,aa,aa-26,255))
    line([(u+.45,-9),(u+.45,7.8)],(192,162,117,255),.32)
# Side timbers and short vertical posts read as an elevated structure,
# without baking a shadow into the destroyed or pontoon artwork.
for v in (-10.3,9.8):
    line([(0,v),(length,v)],(83,59,40,255),2.5)
    line([(0,v-.5),(length,v-.5)],(187,151,111,255),.85)
    for u in np.linspace(2,length-2,8):
        line([(u,v+.85),(u-1,v-2.8)],(91,64,43,255),1.2)
        line([(u-.6,v-1.1),(u-1,v-2.8)],(209,174,127,255),.65)
p=p.resize((264,264),Image.Resampling.LANCZOS)
im=Image.alpha_composite(im.convert('RGBA'),p).convert('RGB').transpose(Image.Transpose.ROTATE_90)
im.save(out/name,optimize=True);modified[name]=(out/name).read_bytes()
# Package only changed files. Everything else stays in 0.6.16.
root='The-Gates-of-Georgia-Ground/'
manifest={"modName":"The Gates of Georgia - Painted Ground","modVersion":"0.6.17","modAuthor":"A Nation Asunder",
          "supportedGameVersion":"8.5.2+","dependencies":"None",
          "modDescription":"Illustrated northern theater texture pass for Atlanta 0.6.15+ core with Ridges and Towns Atlas 0.6.16 first."}
with ZipFile(pkg,'w') as f:
    for key,value in sorted({'Manifest.json':(json.dumps(manifest,indent=2)+'\n').encode(),**{'Landscape/'+k:v for k,v in modified.items()}}.items()):
        zi=ZipInfo(root+key,(2026,12,8,0,0,0)); zi.create_system=3; zi.external_attr=0o100644<<16
        f.writestr(zi,value,compress_type=ZIP_DEFLATED,compresslevel=9)
print(f'Built overlay: {len(modified)} changed art files, {pkg.stat().st_size:,} bytes.')
