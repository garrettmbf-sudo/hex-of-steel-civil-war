"""Draw a north-up survey proof from USGS 3DEP and the registered rail/hydro data."""
import argparse, json, math
from pathlib import Path
import numpy as np
from scipy.ndimage import map_coordinates, gaussian_filter
from pyproj import Transformer
from PIL import Image, ImageDraw, ImageFont

def main(a):
    spec=json.loads(a.theater.read_text()); coords=np.array(spec['cells_easting_northing_height_m'])
    dem=Image.open(a.dem); raw=np.asarray(dem,dtype=np.float32)
    wx,ny=dem.tag_v2[33922][3:5]; dx,dy=dem.tag_v2[33550][:2]
    rev=Transformer.from_crs(spec['utm'],4326,always_xy=True)
    E0,N0=float(coords[:,0].min())-1200,float(coords[:,1].max())+1050
    spanE=float(coords[:,0].max())-E0+1200
    spanN=N0-float(coords[:,1].min())+1350
    factor=spanE/2700; W,H=2700,math.ceil(spanN/factor)
    z=np.empty((H,W),dtype='float32')
    for top in range(0,H,96):
        Y,X=np.mgrid[top:min(H,top+96),0:W]
        lon,lat=rev.transform(E0+factor*X,N0-factor*Y)
        z[top:top+len(Y)]=map_coordinates(raw,((ny-lat)/dy-.5,(lon-wx)/dx-.5),order=1,mode='nearest')
    smooth=gaussian_filter(z,3.1)
    gy,gx=np.gradient(smooth)
    shade=np.clip((-gx*.71+gy*.63)/25,-.38,.38)
    ridge=np.clip((smooth-gaussian_filter(z,15))/100,-1,1)
    mats=Image.open(a.materials).convert('RGB')
    def item(i):return np.array(mats.crop(((i%3)*512+7,(i//3)*512+7,(i%3)*512+505,(i//3)*512+505)),np.float32)
    meadow,wood,loess=(item(i) for i in (0,1,3))
    rgb=np.empty((H,W,3),dtype=np.uint8)
    def material(p,x,y,tone,scale):
        X,Y=(x+39*np.sin(y/150)+12*np.sin(y/53+x/219))*scale,(y+31*np.sin(x/117)+11*np.sin(x/58-y/177))*scale
        u=np.stack([map_coordinates(p[...,i],(Y,X),order=1,mode='reflect',prefilter=False) for i in range(3)],axis=-1)
        return (u-p.mean(axis=(0,1)))*.64+np.array(tone)
    for top in range(0,H,96):
        sl=slice(top,min(H,top+96));y,x=np.mgrid[sl,0:W]
        f=np.clip((smooth[sl]-228)/550+.25*np.sin(x/135+y/600)+.20*np.cos(y/108),.04,.88)
        p=material(meadow,x,y,[171,157,109],1.01)
        q=material(wood,x+25,y,[113,130,86],.80)
        r=material(loess,x,y,[156,130,89],1.30)
        b=p+(q-p)*f[...,None]
        b+=(r-b)*np.clip((ridge[sl]-.15)*.23,0,.16)[...,None]
        b*=1+shade[sl,:,None]*.70+ridge[sl,:,None]*.16
        rgb[sl]=np.uint8(np.clip(b,0,255))
    pic=Image.fromarray(rgb);d=ImageDraw.Draw(pic)
    routes=json.loads(a.corridors.read_text()) if a.corridors else spec
    def at(p):return ((p[0]-E0)/factor,(N0-p[1])/factor)
    for name,line in spec['hydrography_m']:
        pts=[at(p) for p in line]
        d.line(pts,fill='#6e7961',width=4 if name in ('Tennessee River','Chattahoochee River') else 3)
        d.line(pts,fill='#4d7b83',width=3 if name in ('Tennessee River','Chattahoochee River') else 2)
    for road in routes.get('roads',{}).values():
        d.line([at(p) for p in road['geometry_m']],fill='#b79a6d',width=4,joint='curve')
    for name,path in routes['rail'].items():
        line=[at(p) for p in path['geometry_m']]
        d.line(line,fill='#c6b187',width=7,joint='curve')
        d.line(line,fill='#483629',width=3,joint='curve')
    fontroot=Path('/usr/share/fonts/truetype/dejavu')
    def font(size,serif=False):
        return ImageFont.truetype(str(fontroot/('DejaVuSerif-Bold.ttf' if serif else 'DejaVuSans.ttf')),size)
    def plate(bounds,scale,title,subtitle,labels,grid=False):
        x0,y0,x1,y1=bounds;w,h=round((x1-x0)*scale),round((y1-y0)*scale)
        out=Image.new('RGB',(w+48,h+124),'#e9ddc1');g=ImageDraw.Draw(out)
        out.paste(pic.crop(bounds).resize((w,h),Image.Resampling.LANCZOS),(24,86))
        def local(p):
            x,y=at(p);return (24+(x-x0)*scale,86+(y-y0)*scale)
        g.text((24,13),title,font=font(27,True),fill='#352e23')
        g.text((24,50),subtitle,font=font(15),fill='#64503b')
        if grid:
            ink=Image.new('RGBA',out.size);draw=ImageDraw.Draw(ink);rad=spec['center_m']/math.sqrt(3)*scale/factor
            for p in coords:
                x,y=local(p)
                if x<24 or x>w+24 or y<86 or y>86+h:continue
                poly=[(x+rad*math.cos(math.pi/6+i*math.pi/3),y+rad*math.sin(math.pi/6+i*math.pi/3)) for i in range(7)]
                draw.line(poly,fill=(60,48,34,55),width=1)
            ink=ink.crop((24,86,w+24,h+86));out.paste(ink,(24,86),ink)
        for key in labels:
            p=spec['places'][key];x,y=local(p['xy_m'])
            if not (35<x<w+10 and 100<y<h+76):continue
            role=p['role']
            g.ellipse((x-3,y-3,x+3,y+3),fill='#f7deb0',outline='#3f3a2a')
            dx,dy={'atlanta':(8,-21),'kennesaw':(-118,-9),'rocky-face':(-136,-10),
                   'mill-creek-gap':(8,15),'dug-gap':(-68,8),'snake-creek-gap':(-145,-11),
                   'tilton':(7,-6),'resaca':(10,-12),'sugar-valley':(-100,15),
                   'allatoona':(-109,-8),'picketts-mill':(8,-12),'new-hope':(-143,2)}.get(key,(7,-10))
            g.text((x+dx,y+dy),p['name'],font=font(15,role in ('rail','pass')),fill='#fff1cf',stroke_width=2,stroke_fill='#44392c')
        g.rectangle((23,85,w+24,h+86),outline='#514a3a')
        g.text((w-20,102),'N',font=font(19,True),fill='#fff3d1',stroke_width=2,stroke_fill='#44392c')
        g.polygon([(w-11,132),(w-20,150),(w-11,146),(w-2,150)],fill='#fff1cf',outline='#44392c')
        g.text((24,h+96),'USGS relief  /  Documented corridors with reconstructed alignments  /  Map render, not a game capture',font=font(13),fill='#655239')
        return out
    a.output.mkdir(parents=True,exist_ok=True)
    overview=['chattanooga','ringgold','tunnel-hill','dalton','snake-creek-gap','resaca','calhoun','rome','kingston','cartersville','allatoona','dallas','kennesaw','marietta','vinings','atlanta','jonesborough','lovejoy']
    plate((0,0,W,H),.37,'THE GATES OF GEORGIA  /  1864','Chattanooga to Lovejoy’s Station  ·  2,000 yards between hex centers',overview).save(a.output/'Atlanta - Registered Theater.jpg',quality=91,optimize=True)
    def cut(a,b,e,n):return tuple(map(int,(*at((a,n)),*at((e,b)))))
    plate(cut(656000,3819000,709000,3872000),.92,'DALTON, SNAKE CREEK GAP & RESACA','Northern field plate  ·  Native grid shown lightly',list(spec['places']),True).save(a.output/'Atlanta - Northern Theater.jpg',quality=92,optimize=True)
    plate(cut(688000,3700500,763000,3777800),.77,'KENNESAW, ATLANTA & JONESBOROUGH','Southern field plate  ·  Native grid shown lightly',list(spec['places']),True).save(a.output/'Atlanta - Southern Theater.jpg',quality=92,optimize=True)
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    for k in ('theater','dem','materials','output'):p.add_argument(k,type=Path)
    p.add_argument('--corridors',type=Path)
    main(p.parse_args())
