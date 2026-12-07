"""Author original Atlanta ground bands from surveyed relief and registered routes.
This renders only art; it never modifies native cells, travel rules or saves.
"""
import argparse, hashlib, json, math
from collections import defaultdict
from pathlib import Path
import numpy as np
from osgeo import gdal
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter, distance_transform_edt, map_coordinates

gdal.UseExceptions()
D=1828.8; M=D/(112*5.1/(2*3.06)); BAND=512
def eased(a):return np.clip(a,0,1)
def rgb(tile,x,y):return np.stack([map_coordinates(tile[:,:,i],(y,x),order=1,mode='reflect',prefilter=False) for i in range(3)],axis=-1)
def main(a):
    a.output.mkdir(parents=True,exist_ok=True)
    a.proof.mkdir(parents=True,exist_ok=True)
    theater=json.loads(a.geo.read_text()); ground=json.loads(a.corridors.read_text())
    cells=json.loads(a.native.read_text())[0]['Cells']
    xy=np.asarray(theater['cells_easting_northing_height_m'],dtype=float)
    e0=float(xy[:,0].min())-2*M*112;n0=float(xy[:,1].max())+2*M*112
    W=math.ceil((float(xy[:,0].max())-e0)/M)+224;H=math.ceil((n0-float(xy[:,1].min()))/M)+224
    def at(e,n):return (e-e0)/M,(n0-n)/M
    def line(v):return [at(x,y) for x,y in v]
    bandcount=math.ceil(H/BAND)
    pic=Image.open(a.materials).convert('RGB')
    def chop(i):
        x,y=(i%3)*512,(i//3)*512
        p=np.asarray(pic.crop((x+9,y+9,x+503,y+503)),dtype='float32');return p-p.mean(axis=(0,1))
    field,wood,deep,ridge,water,tilled=(chop(i) for i in range(6))
    bbox=lambda k,h:(e0,n0-(k+h)*M,e0+W*M,n0-k*M)
    feeds=[gdal.Open(str(i)) for i in a.dem]
    if len(feeds)<2:raise ValueError('Regional and local relief inputs required')
    rivers=[(name,line(p)) for name,p in theater['hydrography_m']]
    geo_rails=[]
    for s in a.rails.read_text().splitlines():
        f=s.split('|')
        if f[0]!='edge':continue
        i,j=map(int,f[1:]);assert cells[i]['Rail'] and cells[j]['Rail']
        geo_rails.append(line(xy[[i,j],:2]))
    georoads=[]
    for i,j,typ,_,_ in ground['network_edges']:
        if 'road'in typ and all(cells[p]['Kind']=='Road' or cells[p]['Bridge'] for p in (i,j)):
            georoads.append(line(xy[[i,j],:2]))
    def soften(edges,amount=.44):
        # Chain degree-two runs, keep actual junctions fixed, and round each
        # join inside its native hex. Endpoints and travel topology stay put.
        links=defaultdict(set);pending=set()
        def edge(a,b):return tuple(sorted((a,b)))
        for a,b in edges:
            links[a].add(b);links[b].add(a);pending.add(edge(a,b))
        paths=[]
        def walk(a,b):
            p=[a]
            while edge(a,b) in pending:
                pending.remove(edge(a,b));p.append(b)
                left=sorted(links[b]-{a})
                if len(links[b])!=2 or not left:break
                a,b=b,left[0]
            nice=[p[0]]
            for u,v,w in zip(p,p[1:],p[2:]):
                u=np.array(u);v=np.array(v);w=np.array(w)
                x=v+(u-v)*amount;y=v+(w-v)*amount
                nice.extend((tuple((1-t)**2*x+2*t*(1-t)*v+t*t*y) for t in (0,.18,.36,.54,.72,.86,1)))
            nice.append(p[-1]);paths.append(nice)
        for a in sorted(links):
            if len(links[a])!=2:
                for b in sorted(links[a]):
                    if edge(a,b) in pending:walk(a,b)
        while pending:walk(*min(pending))
        return paths
    geo_rails=soften(geo_rails)
    georoads=soften(georoads,.38)
    gate=[]
    for key,v in ground['crossings'].items():
        if v['opening']!='intact':continue
        loc=np.array(v['xy_m']);p,q=xy[v['edge'],:2]
        d=(q-p)/np.linalg.norm(q-p)
        gate.append(line([loc-d*113,loc+d*113]))
    towns=[(c['Label'],at(*xy[int(c['id']),:2])) for c in cells if c.get('Label')]
    overview=Image.new('RGB',(round(W*.19),round(H*.19)))
    windows={
      'Rocky Face and Dalton':(at(*theater['places']['dalton']['xy_m']),1340,1220),
      'Resaca and the Oostanaula':(at(*theater['places']['resaca']['xy_m']),1460,1350),
      'Atlanta and the eastern railroad':(at(*theater['places']['atlanta']['xy_m']),1440,1240)}
    cuts={}
    for title,(loc,w,h) in windows.items():
        cx,cy=map(round,loc);x,y=max(0,min(W-w,cx-w//2)),max(0,min(H-h,cy-h//2))
        cuts[title]=((x,y,w,h),Image.new('RGB',(w,h)))
    def paint_strip(top,count):
        halo=80; a0=top-halo; rows=count+2*halo
        Z=None
        for f in feeds:
            world=gdal.Warp('',f,format='MEM',dstSRS='EPSG:32616',outputBounds=bbox(a0,rows),
                width=W,height=rows,resampleAlg='bilinear',dstNodata=-9999)
            z=world.ReadAsArray().astype('float32')
            valid=np.isfinite(z)&(z>60)&(z<1700)
            if Z is None:
                if not valid.all(): raise ValueError('Regional 3DEP coverage incomplete')
                Z=z
            elif valid.any():
                wt=eased(distance_transform_edt(valid).astype('float32')/58)
                Z+=(np.where(valid,z,Z)-Z)*wt
        ground_h=gaussian_filter(Z,3.2)
        broad=gaussian_filter(Z,16.3)
        dy,dx=np.gradient(ground_h,M); slope=np.hypot(dx,dy)
        local=np.clip((ground_h-broad)/57,-1,1)
        relief=np.clip((-dx*.74+dy*.66)*1.14,-.36,.33)
        out=np.empty((count,W,3),np.uint8)
        for k in range(0,count,52):
            h=min(52,count-k)
            y,x=np.mgrid[top+k:top+k+h,:W].astype('float32')
            zsl=slice(halo+k,halo+k+h)
            U=x+29*np.sin(y/92)+12*np.sin(y/42+x/97)
            V=y+33*np.sin(x/83)+14*np.sin(x/53-y/148)
            def material(m,tone,scale,offset):
                return rgb(m,U*scale+offset,V*scale)*.74+np.array(tone,dtype='float32')
            clearing=eased(.48+.32*np.sin(x/89+y/136)*np.cos(y/107-x/123)+.20*np.sin(y/45+x/161))
            vegetation=eased(.36+.70*eased((slope[zsl]-.026)*3.5)-clearing*.59+.21*np.sin(x/125-y/202)+.10*np.cos(y/56+x/112))
            greens=material(field,[157,151,105],.66,41)
            farms=material(tilled,[170,153,111],.82,99)
            greens+=(farms-greens)*(clearing*.54*(1-vegetation))[...,None]
            grove=material(wood,[104,124,83],.82,0)
            shade=material(deep,[90,111,71],.71,252)
            grove+=(shade-grove)*eased(.3+.15*np.sin(x/43-y/125)+.28*np.sin(y/127+x/77))[...,None]
            paint=greens+(grove-greens)*vegetation[...,None]
            exposed=material(ridge,[159,137,99],.95,151)
            paint+=(exposed-paint)*eased((slope[zsl]-.24)*.55)[...,None]
            paint*=1+relief[zsl,:,None]*.88+local[zsl,:,None]*.12
            out[k:k+h]=np.uint8(np.clip(paint,0,255))
        im=Image.fromarray(out);draw=ImageDraw.Draw(im)
        def stroke(pts,layers):
            if min(q[1] for q in pts)>top+count+30 or max(q[1] for q in pts)<top-30:return
            pts=[(x,y-top) for x,y in pts]
            for c,w in layers:draw.line(pts,fill=c,width=w,joint='curve')
        for name,p in rivers:
            width=12 if name=='Tennessee River' else 8 if name in ('Chattahoochee River','Oostanaula River','Etowah River') else 4
            stroke(p,[('#807454',width+5),('#909e88',width+2),('#5b8792',width),('#64939b',max(1,width//2))])
        for p in georoads:stroke(p,[('#856a49',6),('#c6ac78',3)])
        for p in geo_rails:stroke(p,[('#c4ad79',7),('#514438',4),('#655446',2)])
        for p in gate:stroke(p,[('#4a3b2b',11),('#bca178',7),('#6a5338',3)])
        for label,(x,y) in towns:
            if y<top-40 or y>top+count+40: continue
            # Deliberately small 19th century settlement mark, offset from the station track.
            py=y-top;off=-1 if label in ('Atlanta','Chattanooga','Marietta') else 1
            for k,(dx,dy) in enumerate([(10,9),(19,10),(12,17),(21,18),(30,13),(12,27),(26,26)]):
                if k>=3 and label not in ('Atlanta','Chattanooga','Marietta','Rome'):continue
                bx,by=x+dx,py+dy*off
                draw.rectangle((bx+1,by+1,bx+6,by+5),fill='#6e5d44')
                draw.rectangle((bx,by,bx+5,by+3),fill='#a28162' if k%2 else '#9a704e')
        return im
    files=[]
    for page,top in enumerate(range(0,H,BAND)):
        count=min(BAND,H-top)
        im=paint_strip(top,count)
        file=a.output/f'ground-{page:02}.jpg'
        im.save(file,quality=a.quality,subsampling=0,optimize=True)
        data=file.read_bytes();files.append((file.name,count,hashlib.sha256(data).hexdigest()))
        decoded=Image.open(file)
        q0=round(top*.19);q1=round((top+count)*.19)
        overview.paste(decoded.resize((overview.width,q1-q0),Image.Resampling.LANCZOS),(0,q0))
        for (x,y,w,h),dst in cuts.values():
            start,end=max(top,y),min(top+count,y+h)
            if start<end:dst.paste(decoded.crop((x,start-top,x+w,end-top)),(0,start-y))
        print(f'{page+1}/{bandcount} {file.name} {len(data)//1024} KiB',flush=True)
    for title,((x,y,w,h),im) in cuts.items():
        draw=ImageDraw.Draw(im)
        font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',18)
        for label,(u,v) in towns:
            if x+14<u<x+w-90 and y+15<v<y+h-21:
                draw.text((u-x+13,v-y-15),label,font=font,fill='#fff0cc',stroke_width=2,stroke_fill='#493c2e')
        im.save(a.proof/(title+'.jpg'),quality=91,subsampling=0,optimize=True)
    overview.save(a.proof/'Atlanta native ground - whole theater.jpg',quality=90,optimize=True)
    settings={'width':W,'height':H,'band':BAND,'origin':[e0,n0],'metres_per_pixel':M,
              'east0':(float(xy[0,0])-e0)/M-D/(2*M),'south0':(n0-float(xy[0,1]))/M,
              'board':[120,67],'source_files':files,'art':'original continuous Chickamauga materials with 3DEP relief and registered native transportation'}
    (a.output/'settings.json').write_text(json.dumps(settings,indent=2)+'\n')
    (a.output/'rails.txt').write_text(''.join('1' if c['Rail'] else '0' for c in cells)+'\n')
    print(f'{W} × {H}; {bandcount} source bands, {sum((a.output/n).stat().st_size for n,_,_ in files):,} JPEG bytes; {M:.2f} m/source pixel')
if __name__=='__main__':
    ap=argparse.ArgumentParser()
    for v in ('geo','corridors','native','rails','materials','output','proof'):ap.add_argument(v,type=Path)
    ap.add_argument('dem',type=Path,nargs='+')
    ap.add_argument('--quality',type=int,default=80)
    main(ap.parse_args())
