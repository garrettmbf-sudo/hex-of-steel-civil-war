"""Render fresh, registered close zoom plates from elevation and continuous artwork."""
import argparse, math, json
from pathlib import Path
import numpy as np
from scipy.ndimage import map_coordinates, gaussian_filter
from scipy.spatial import cKDTree
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from pyproj import Transformer

def render(base, atlas, dem_files, mats, out):
    frames=[
      ("Dalton and Rocky Face", "Three different passages into the Dalton country", ("tunnel-hill","mill-creek-gap","dug-gap","dalton"), [], 12.,24500,22000),
      ("Snake Creek and Resaca", "Gap, valley road, railway bridge and ferry site", ("snake-creek-gap","resaca","sugar-valley"), ["resaca-rail","lays-ferry"], 15.,23400,22050),
      ("Etowah and Allatoona", "Historic railroad grade and cut; reservoir-era relief still provisional", ("cartersville","allatoona"), ["etowah-rail"], 12.,21600,18000),
      ("Chattahoochee and Atlanta", "Bolton railroad bridge, Pace’s Ferry and the old road toward Decatur", ("vinings","atlanta","decatur"), ["bolton-rail","paces"], 15.,26400,22050),
    ]
    height=np.array(base["cells_easting_northing_height_m"])
    rev=Transformer.from_crs(32616,4326,always_xy=True)
    terrains=[]
    for fn in dem_files:
        im=Image.open(fn)
        terrains.append((np.asarray(im,dtype=np.float32),im.tag_v2[33922][3:5],im.tag_v2[33550][:2]))
    img=Image.open(mats).convert("RGB")
    def mat(i):
        x,y=(i%3)*512,(i//3)*512
        return np.array(img.crop((x+7,y+7,x+504,y+504)),dtype=np.float32)
    stock=[mat(i) for i in (0,1,3)]
    ml=[m.mean(axis=(0,1)) for m in stock]
    fonts=Path('/usr/share/fonts/truetype/dejavu')
    def font(size,bold=False):return ImageFont.truetype(str(fonts/('DejaVuSerif-Bold.ttf' if bold else 'DejaVuSans.ttf')),size)
    for name, subtitle, labels, gates, spacing, width, length in frames:
        key=[base['places'][k]['xy_m'] for k in labels]+[atlas['crossings'][k]['xy_m'] for k in gates]
        center=(np.min(key,axis=0)+np.max(key,axis=0))/2
        w,h=int(width/spacing),int(length/spacing)
        left,north=center[0]-w*spacing/2,center[1]+h*spacing/2
        elev=np.full((h,w),np.nan,dtype='float32')
        for k in range(0,h,96):
            Y,X=np.mgrid[k:min(h,k+96),:w]
            E,N=left+X*spacing,north-Y*spacing
            lon,lat=rev.transform(E,N)
            for z,(ox,oy),(sx,sy) in terrains:
                xx,yy=(E,N) if ox>180 else (lon,lat)
                dx,dy=(xx-ox)/sx-.5,(oy-yy)/sy-.5
                ok=(dx>=1)&(dy>=1)&(dx<z.shape[1]-2)&(dy<z.shape[0]-2)
                slice_=elev[k:k+len(X)]
                vals=map_coordinates(z,(dy[ok],dx[ok]),order=1)
                keep=np.isfinite(vals)&(vals>60)&(vals<1750)
                where=np.where(ok);slice_[where[0][keep],where[1][keep]]=vals[keep]
        assert np.isfinite(elev).all()
        soft=gaussian_filter(elev,55/spacing); broad=gaussian_filter(elev,270/spacing)
        sy,sx=np.gradient(soft,spacing)
        slope=np.hypot(sy,sx);local=np.clip((soft-broad)/38,-1,1)
        light=np.clip((-.75*sx+.64*sy)*1.28,-.34,.34)
        rgb=np.empty((h,w,3),np.uint8)
        for k in range(0,h,60):
            sl=slice(k,min(h,k+60));Y,X=np.mgrid[sl,:w]
            x,y=(left+X*spacing)/14,(north-Y*spacing)/14
            def sample(i,tone,rate):
                u=(x+35*np.sin(y/80)+26*np.sin(x/142+y/110))*rate
                v=(y+30*np.sin(x/142)+8*np.cos(x/60-y/150))*rate
                return (np.stack([map_coordinates(stock[i][...,j],(v,u),order=1,mode='reflect',prefilter=False) for j in range(3)],axis=-1)-ml[i])*.76+tone
            clear=sample(0,[176,158,109],1.0)
            wood=sample(1,[109,126,78],1.08)
            barren=sample(2,[157,127,89],1.2)
            foliage=np.clip(.09+.87*np.clip((slope[sl]-.04)*3.0,0,.87)+.24*np.sin(x/80+y/161)*np.sin(y/105+x/71),.06,.93)
            rock=np.clip((slope[sl]-.32)*.59,0,.23)
            mix=clear+(wood-clear)*foliage[...,None]
            mix+=(barren-mix)*rock[...,None]
            mix*=1+light[sl,:,None]*.78+local[sl,:,None]*.08
            rgb[sl]=np.uint8(np.clip(mix,0,255))
        pic=Image.fromarray(rgb); draw=ImageDraw.Draw(pic)
        def at(p):return ((p[0]-left)/spacing,(north-p[1])/spacing)
        def lines(pts,style):
            points=[at(z) for z in pts]
            for color,size in style: draw.line(points,fill=color,width=size,joint='curve')
        for r,pts in base['hydrography_m']:
            main=r in ('Tennessee River','Chattahoochee River','Oostanaula River','Etowah River')
            lines(pts,[('#685b45',10 if main else 4),('#789c9d',7 if main else 2),('#688b91',3 if main else 1)])
        for k,g in atlas['roads'].items():
            lines(g['geometry_m'],[('#806447',7),('#d1b384',4)])
        for k,g in atlas['rail'].items():
            lines(g['geometry_m'],[('#d2bc8a',8),('#564335',5),('#a48862',1)])
        grid=Image.new('RGBA',(w,h)); ink=ImageDraw.Draw(grid)
        d=base['center_m']/math.sqrt(3)/spacing
        for p in height:
            px,py=at(p)
            if not (-d<px<w+d and -d<py<h+d):continue
            ps=[(px+d*math.cos(math.pi/6+i*math.pi/3),py+d*math.sin(math.pi/6+i*math.pi/3)) for i in range(6)]
            # Three sides only so shared edges have even opacity. Native grid has horizontal rows.
            for i in (0,1,2):ink.line((ps[i],ps[(i+1)%6]),fill=(52,41,28,44),width=1)
        pic.paste(grid,mask=grid.getchannel('A'))
        draw=ImageDraw.Draw(pic)
        for k in labels:
            p=base['places'][k]; x,y=at(p['xy_m'])
            draw.ellipse((x-4,y-4,x+4,y+4),fill='#f8dca9',outline='#5e4a34',width=2)
            draw.text((x+12,y-6),p['name'],font=font(20,True),fill='#fff3d7',stroke_width=2,stroke_fill='#49392c')
        for k in gates:
            g=atlas['crossings'][k]; x,y=at(g['xy_m'])
            draw.polygon([(x,y-8),(x+8,y),(x,y+8),(x-8,y)],fill='#ffe1ad' if g['opening']=='intact' else None,outline='#502c28',width=2)
            draw.text((x+14,y+(15 if k=='resaca-rail' else -6)),g['label'],font=font(19,True),fill='#fff3d7',stroke_width=2,stroke_fill='#49392c')
        plate=Image.new('RGB',(w+64,h+165),'#eddfbf');p=ImageDraw.Draw(plate)
        plate.paste(pic,(32,101))
        p.rectangle((31,100,w+32,h+101),outline='#675237',width=1)
        p.text((32,16),name.upper(),font=font(30,True),fill='#2d291f')
        p.text((33,59),subtitle,font=font(18),fill='#5f4c36')
        p.text((w-34,115),'N',font=font(22,True),fill='#fff3d7',stroke_width=2,stroke_fill='#49392c')
        p.line(((w-26,168),(w-26,144)),fill='#fff3d7',width=2)
        p.polygon(((w-26,139),(w-32,149),(w-20,149)),fill='#fff3d7')
        p.line(((33,h+122),(33+round(1828.8/spacing),h+122)),fill='#564632',width=3)
        p.text((33,h+129),f'2,000 yd between hex centers  |  {1828.8/spacing:.0f} px per hex at 100%   •   3DEP relief, documentary corridors, illustrative woodland   •   Map render, not a game screenshot',font=font(14),fill='#5f4c36')
        output=out/f'Atlanta - {name} close.jpg'
        plate.save(output,quality=94,subsampling=0,optimize=True)
        print(output,plate.size, 'rendered natively, never resized')
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    for f in ('base','atlas','materials','output'):p.add_argument(f,type=Path)
    p.add_argument('dems',type=Path,nargs='+')
    a=p.parse_args(); a.output.mkdir(exist_ok=True,parents=True)
    render(json.loads(a.base.read_text()),json.loads(a.atlas.read_text()),a.dems,a.materials,a.output)
