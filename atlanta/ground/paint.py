"""Author original Atlanta ground bands from surveyed relief and registered routes.
This renders only art; it never modifies native cells, travel rules or saves.
"""
import argparse, hashlib, json, math, random
from diorama import tree, building, linear_samples, sleeper
from collections import defaultdict
from pathlib import Path
import numpy as np
from osgeo import gdal
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter, distance_transform_edt, map_coordinates

gdal.UseExceptions()
SIZE=132
D=1828.8; M=D/(SIZE*5.1/(2*3.06)); BAND=512
def eased(a):return np.clip(a,0,1)
def rgb(tile,x,y):return np.stack([map_coordinates(tile[:,:,i],(y,x),order=1,mode='reflect',prefilter=False) for i in range(3)],axis=-1)
def main(a):
    a.output.mkdir(parents=True,exist_ok=True)
    a.proof.mkdir(parents=True,exist_ok=True)
    theater=json.loads(a.geo.read_text()); ground=json.loads(a.corridors.read_text())
    cells=json.loads(a.native.read_text())[0]['Cells']
    resaca=json.loads((Path(__file__).parent.parent/'native/resaca-crossings.json').read_text())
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
    def dense(points):
        out=[]
        for a,b in zip(points,points[1:]):
            count=max(1,math.ceil(math.dist(a,b)/5))
            out.extend(((a[0]+(b[0]-a[0])*i/count,a[1]+(b[1]-a[1])*i/count)
                        for i in range(count)))
        return out+points[-1:]
    # Each consecutive pair must draw through the SAME boundary socket.
    # Reference traces can slide it along that edge but cannot put the route
    # in a different hex. Degree-three junctions stay fixed.
    def routes(edges,references):
        from scipy.spatial import cKDTree
        refs=cKDTree([p for path in references for p in dense(path)]) if references else None
        links=defaultdict(set); pending=set()
        def key(a,b):return tuple(sorted((a,b)))
        for a,b in edges:
            links[a].add(b);links[b].add(a);pending.add(key(a,b))
        def socket(a,b):
            a,b=np.array(a),np.array(b);m=(a+b)/2;dv=(b-a)/np.linalg.norm(b-a)
            tangent=np.array([-dv[1],dv[0]])
            half=math.dist(a,b)/(2*math.sqrt(3))
            if refs is not None:
                slots=range(-25,26)
                points=np.array([m+tangent*(half*.92*k/25) for k in slots])
                distances=refs.query(points)[0]+np.abs(np.array(list(slots)))*.07
                return points[distances.argmin()]
            return m
        def walk(a,b):
            p=[a]
            while key(a,b) in pending:
                pending.remove(key(a,b));p.append(b)
                left=sorted(links[b]-{a})
                if len(links[b])!=2 or not left:break
                a,b=b,left[0]
            pins=[socket(u,v) for u,v in zip(p,p[1:])]
            nice=[p[0]]
            for i,u in enumerate(p[1:-1]):
                enter,leave=pins[i:i+2]; control=np.array(u)
                if refs is not None:
                    dist,j=refs.query((enter+leave)/2)
                    if dist<26:control=.18*control+.82*refs.data[j]
                nice.append(tuple(enter))
                nice.extend(tuple((1-t)**2*enter+2*t*(1-t)*control+t*t*leave)
                            for t in (.16,.32,.5,.68,.84))
            nice.extend((tuple(pins[-1]),p[-1]))
            return nice
        paths=[]
        for a in sorted(links):
            if len(links[a])!=2:
                for b in sorted(links[a]):
                    if key(a,b) in pending:paths.append(walk(a,b))
        while pending:paths.append(walk(*min(pending)))
        return paths
    wagon=resaca['wagon']['approach']
    for i,j in zip(wagon,wagon[1:]):georoads.append(line(xy[[i,j],:2]))
    # The western wagon bridge is represented on a different operational hex.
    # Keep that modeled approach legible rather than pull it toward the rail span.
    road_refs=[line(v['geometry_m']) for v in ground['roads'].values()]
    road_refs.append(line(xy[wagon,:2]))
    rail_refs=[line(v['geometry_m']) for v in ground['rail'].values()]
    rail_refs.append(line(ground['historic_rail_reconstruction_m']))
    geo_rails=routes(geo_rails,rail_refs)
    georoads=routes(georoads,road_refs)
    rail_sleepers=[list(linear_samples(p,7)) for p in geo_rails]
    def intersect(a,b,c,d):
        r=b-a;s=d-c
        cross=lambda x,y:x[0]*y[1]-x[1]*y[0]
        denom=cross(r,s)
        if abs(denom)<1e-6:return None
        t=cross(c-a,s)/denom;u=cross(c-a,r)/denom
        return a+t*r if 0<=t<=1 and 0<=u<=1 else None
    def bridge(typ,river,center):
        hits=[]
        for path in (geo_rails if typ=='rail_bridge' else georoads):
            for a,b in zip(path,path[1:]):
                if min(math.dist(a,center),math.dist(b,center))>99:continue
                for name,wet in rivers:
                    if name!=river:continue
                    for c,d in zip(wet,wet[1:]):
                        if min(math.dist(c,center),math.dist(d,center))>120:continue
                        a1,b1,c1,d1=map(np.array,(a,b,c,d))
                        pos=intersect(a1,b1,c1,d1)
                        if pos is not None:
                            dv=(b1-a1)/np.linalg.norm(b1-a1)
                            hits.append((math.dist(pos,center),pos,dv))
        if not hits:return None
        _,p,d=min(hits,key=lambda t:t[0])
        return typ,[tuple(p-d*12),tuple(p+d*12)]
    gate=[]
    for key,v in ground['crossings'].items():
        if v['opening']!='intact':continue
        p=bridge(v['type'],v['river'],at(*v['edge_intersection_m']))
        if p:gate.append(p)
    p=bridge('wagon_bridge','Oostanaula River',at(*xy[2571,:2]))
    if not p:raise ValueError('Registered wagon approach misses the painted river')
    gate.append(p)
    towns=[(c['Label'],at(*xy[int(c['id']),:2])) for c in cells if c.get('Label')]
    rail_dots=[p for path in geo_rails for p in linear_samples(path,4)]
    local_paths=[p for path in georoads for p in linear_samples(path,4)]
    water_dots=[p for _,path in rivers for p in linear_samples(path,5)]
    def world_buckets(points):
        out=defaultdict(list)
        for p in points:out[(int(p[0])//24,int(p[1])//24)].append(p)
        return out
    tracks=world_buckets(rail_dots+local_paths)
    waters=world_buckets(water_dots)
    def room(buckets,x,y,r):
        key=(int(x)//24,int(y)//24); search=math.ceil(r/24)
        return not any((x-u)**2+(y-v)**2<r*r
          for i in range(key[0]-search,key[0]+search+1)
          for j in range(key[1]-search,key[1]+search+1)
          for u,v,*_ in buckets.get((i,j),()))
    # Native woods classes guide canopy placement; vegetation is not an 1864 survey.
    crowns=defaultdict(list); buildings=defaultdict(list)
    for i,c in enumerate(cells):
        if 'Wood' not in c['Artwork'] and c['Artwork'] not in ('GOG Works - Rocky Face','GOG Works - Dug Gap'):continue
        x,y=at(*xy[i,:2]); rng=random.Random(127291+i*7919)
        for k in range(rng.randint(23,45)):
            r=rng.uniform(2.2,5.4); u=x+rng.gauss(0,28);v=y+rng.gauss(0,22)
            if math.dist((u,v),(x,y))>55 or not room(tracks,u,v,10) or not room(waters,u,v,11):continue
            crowns[int(v)//BAND].append((u,v,r,rng.randrange(1<<30)))
    for name,(world_x,world_y) in towns:
        loc=next((v for v in theater['places'].values() if v['name']==name),None)
        x,y=at(*loc['xy_m']) if loc else (world_x,world_y)
        # Details occupy the historical town reach. Individual footprints are
        # illustrative, kept on land and off tracks and roads.
        n={'Dalton':14,'Resaca':6,'Atlanta':30,'Chattanooga':24,'Marietta':16,'Rome':14}.get(name,5)
        rng=random.Random(f'{name}-depot-1864')
        placed=[]
        for k in range(n):
            for attempt in range(85):
                dx=rng.randint(-38,45); dy=rng.randint(-30,32)
                if name=='Resaca':dy=rng.randint(-46,-12)
                bx,by=x+dx,y+dy;w=18 if k==0 else rng.randint(9,15);d=7 if k==0 else rng.randint(4,7)
                if not room(tracks,bx+(w+d)/2,by-6,w*.55+7) or not room(waters,bx+(w+d)/2,by-6,w*.55+12):continue
                if any(math.dist((bx,by),(u,v))<14 for u,v in placed):continue
                placed.append((bx,by))
                kind='depot' if k==0 else ('church' if k==4 and n>8 else ('brick' if k%4==1 else 'house'))
                buildings[int(by)//BAND].append((bx,by,w,d,8 if kind=='depot' else rng.randint(5,8),kind))
                break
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
        ground_h=gaussian_filter(Z,2.15)
        broad=gaussian_filter(Z,16.3)
        dy,dx=np.gradient(ground_h,M); slope=np.hypot(dx,dy)
        local=np.clip((ground_h-broad)/38,-1,1)
        relief=np.clip((-dx*.73+dy*.68)*1.60,-.37,.38)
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
            greens=material(field,[160,151,111],.66,41)
            farms=material(tilled,[172,155,114],.82,99)
            greens+=(farms-greens)*(clearing*.54*(1-vegetation))[...,None]
            grove=material(wood,[104,124,83],.82,0)
            shade=material(deep,[90,111,71],.71,252)
            grove+=(shade-grove)*eased(.3+.15*np.sin(x/43-y/125)+.28*np.sin(y/127+x/77))[...,None]
            paint=greens+(grove-greens)*vegetation[...,None]
            exposed=material(ridge,[159,137,99],.95,151)
            paint+=(exposed-paint)*eased((slope[zsl]-.24)*.55)[...,None]
            paint*=1+relief[zsl,:,None]*.88+local[zsl,:,None]*.18
            out[k:k+h]=np.uint8(np.clip(paint,0,255))
        im=Image.fromarray(out);draw=ImageDraw.Draw(im)
        def stroke(pts,layers):
            if min(q[1] for q in pts)>top+count+30 or max(q[1] for q in pts)<top-30:return
            pts=[(x,y-top) for x,y in pts]
            for c,w in layers:draw.line(pts,fill=c,width=w,joint='curve')
        for band in (top//BAND-1,top//BAND,top//BAND+1):
            for x,y,r,seed in crowns.get(band,()):tree(draw,x,y-top,r,seed)
        for name,p in rivers:
            width=12 if name=='Tennessee River' else 8 if name in ('Chattahoochee River','Oostanaula River','Etowah River') else 4
            stroke(p,[('#7c795e',width+7),('#a0a086',width+3),('#526f71',width),('#719491',max(2,width//2))])
        for p in georoads:stroke(p,[('#7a6b4b',7),('#b49768',5),('#d3b886',3)])
        for typ,p in gate:
            if typ=='rail_bridge':stroke(p,[('#4f432e',14),('#907650',10),('#ba9b6b',7)])
            else:
                stroke(p,[('#594633',15),('#ac8e62',11),('#d1b487',7)])
                for x,y,dx,dy in linear_samples(p,4):
                    if top-10<y<top+count+10:sleeper(draw,x,y-top,dx,dy,4.6,'#886f50',1)
        for p,marks in zip(geo_rails,rail_sleepers):
            stroke(p,[('#bcac83',7),('#74614c',4)])
            for x,y,dx,dy in marks:
                if top-12<y<top+count+12:sleeper(draw,x,y-top,dx,dy,4.3,'#67513d')
            for off in (-1.6,1.6):
                rail=[]
                for i,(x,y) in enumerate(p):
                    ax,ay=p[max(0,i-1)];bx,by=p[min(i+1,len(p)-1)];ll=math.hypot(bx-ax,by-ay)
                    if ll>0:rail.append((x+(by-ay)*off/ll,y-(bx-ax)*off/ll))
                if len(rail)>1:stroke(rail,[('#483f37',2),('#d5c5a2',1)])
        for band in (top//BAND-1,top//BAND,top//BAND+1):
            for x,y,w,d,h,kind in sorted(buildings.get(band,()),key=lambda a:a[1]):
                building(draw,x,y-top,w,d,h,kind)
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
              'board':[120,67],'pixels_per_sprite':SIZE,'source_files':files,'art':'original continuous Chickamauga materials with 3DEP relief and registered native transportation'}
    (a.output/'settings.json').write_text(json.dumps(settings,indent=2)+'\n')
    (a.output/'rails.txt').write_text(''.join('1' if c['Rail'] else '0' for c in cells)+'\n')
    print(f'{W} × {H}; {bandcount} source bands, {sum((a.output/n).stat().st_size for n,_,_ in files):,} JPEG bytes; {M:.2f} m/source pixel')
if __name__=='__main__':
    ap=argparse.ArgumentParser()
    for v in ('geo','corridors','native','rails','materials','output','proof'):ap.add_argument(v,type=Path)
    ap.add_argument('dem',type=Path,nargs='+')
    ap.add_argument('--quality',type=int,default=80)
    main(ap.parse_args())
