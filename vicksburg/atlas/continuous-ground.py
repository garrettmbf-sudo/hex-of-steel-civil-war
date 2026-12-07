"""Vicksburg: sample Chickamauga's owned material sheet across continuous world space.

Native centers, height samples, land-cover types and roads remain authoritative.
The previously registered historical river painting supplies the shoreline mask.
The materials are new paint, not remapped geography or new survey detail.
"""
import argparse,json,math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.spatial import cKDTree
from scipy.interpolate import CloughTocher2DInterpolator
from scipy.ndimage import gaussian_filter,distance_transform_edt,map_coordinates
from collections import defaultdict

def pixel(arr,size):
    return np.asarray(Image.fromarray(arr.astype('float32')).resize(size,Image.Resampling.BICUBIC),dtype='float32')

def materials(sheet):
    im=Image.open(sheet).convert('RGB')
    assert im.size==(1536,1024)
    return {n:np.asarray(im.crop((x*512+8,y*512+8,x*512+504,y*512+504)),dtype=np.float32)
            for i,n in enumerate(('grass','wood','deep','ridge','water','field'))
            for x,y in [(i%3,i//3)]}

def mix_patterns(W,H,m, Z,shade,forest,wet,bank,developed):
    """Shade a continuous set of warped material samples, in bounded strips."""
    out=np.empty((H,W,3),dtype=np.uint8)
    sx=np.arange(W,dtype=np.float32)/W
    def sample(key,X,Y,span,tint,off=0):
        # Material distortion is continuous across strip and hex boundaries.
        p=m[key]; A=(X+off+.0020*np.sin(Y*43)+.0010*np.sin(X*143+Y*109))*496/span
        B=(Y+.0014*np.sin(X*63)+.0010*np.sin(X*67-Y*107))*496/span
        R=np.stack([map_coordinates(p[:,:,j],(B,A),order=1,mode='reflect',prefilter=False)
                    for j in range(3)],axis=-1)
        return (R-p.mean(axis=(0,1)))*.72+np.asarray(tint,dtype=np.float32)
    def blend(a,b,t):return a+(b-a)*t[:,:,None]
    for i in range(0,H,112):
        sl=slice(i,min(i+112,H));Y,X=np.meshgrid(np.arange(sl.start,sl.stop,dtype=np.float32)/H,sx,indexing='ij')
        grass=sample('grass',X,Y,.128,(145,149,107),.35)
        field=sample('field',X,Y,.174,(164,148,111),.1)
        fields=np.clip((np.sin(X*95+np.sin(Y*34))*np.sin(Y*87-X*21)-.06)*.7,0,.60)
        ground=blend(grass,field,fields*(1-forest[sl]*.94))
        loess=sample('ridge',X,Y,.117,(168,148,113),.18)
        ground=blend(ground,loess,np.clip(shade[sl]*.59+(Z[sl]-105)/430,0,.46))
        woods=sample('wood',X,Y,.122,(97,114,73),.04)
        deeper=sample('deep',X,Y,.183,(89,108,72),.29)
        woods=blend(woods,deeper,np.clip(.44+.22*np.sin(X*57-Y*31)+.16*np.sin(Y*83),0,1))
        ground=blend(ground,woods,forest[sl])
        ground=blend(ground,np.array((175,153,119),dtype=np.float32),developed[sl]*.64)
        ground*=np.clip(1+shade[sl]*.20,.76,1.22)[:,:,None]
        ground=blend(ground,np.array((151,132,92),dtype=np.float32),bank[sl]*.54)
        water=sample('water',X,Y*.72,.243,(60,94,103),.2)
        water=blend(water,np.array((89,121,119),dtype=np.float32),np.clip(bank[sl]*.78,0,1))
        ground=blend(ground,water,wet[sl])
        out[sl]=np.clip(ground,0,255).astype('uint8')
    return Image.fromarray(out)

def route_paint(image,board,points,k):
    """Draw exactly the registered native road and rail segments."""
    draw=ImageDraw.Draw(image,'RGBA');pos={c['id']:points[i] for i,c in enumerate(board['Cells'])}
    drawline=lambda a,b,col,w:draw.line((a[0]*k,a[1]*k,b[0]*k,b[1]*k),col,width=max(1,round(k*w)))
    edges=board['RouteEdges']
    for typ,w,col,lit in [('Road',3.8,'#77654b','#bea57c'),('Rail',3.0,'#4c453b','#90816c')]:
        adjacency=defaultdict(list)
        for a,b in edges[typ]:
            adjacency[a].append(b);adjacency[b].append(a)
        for key,neighbors in sorted(adjacency.items()):
            mid=pos[key]
            rims=[(mid+pos[n])*.5 for n in sorted(neighbors)]
            if len(rims)==2:
                paths=[[rims[0]*(1-t)**2+mid*2*(1-t)*t+rims[1]*t*t for t in np.linspace(0,1,10)]]
            else:
                paths=[[mid,q] for q in rims]
            for path in paths:
                coords=[tuple(p*k) for p in path]
                for ink,weight in ((col,w),(lit,w*.58)):
                    draw.line(coords,ink,width=max(1,round(weight*k)),joint='curve')
                if typ!='Rail':continue
                steps=0.
                for p,q in zip(path,path[1:]):
                    length=float(np.linalg.norm(q-p))
                    if not length:continue
                    dx,dy=(q-p)/length
                    while steps<=length:
                        start=p+(q-p)*steps/length
                        shift=np.array([-dy,dx])*1.35
                        drawline(start-shift,start+shift,'#504338',.64)
                        steps+=2.6
                    steps-=length
    return {t:len(es) for t,es in edges.items()}

def tactical(board,paper,waterfront,old,output,k):
    base=Image.open(old).convert('RGB')
    W,H=base.width*k,base.height*k
    cells=board['Cells'];points=np.array([(c['x'],c['y']) for c in cells])
    tree=cKDTree(points)
    xx,yy=np.meshgrid(np.arange(0,W,6,dtype=np.float32)/k,np.arange(0,H,6,dtype=np.float32)/k)
    p=np.column_stack((xx.ravel(),yy.ravel()))
    ids=tree.query(p)[1].reshape(xx.shape)
    z=np.array([c['z'] for c in cells],dtype=np.float32)
    hh=CloughTocher2DInterpolator(points,z)(p).reshape(xx.shape)
    hh=np.where(np.isfinite(hh),hh,z[ids]).astype(np.float32)
    hh=pixel(gaussian_filter(hh,1.5),(W,H))
    dx,dy=np.gradient(gaussian_filter(hh,2*k))
    shade=np.tanh((dy*.74-dx*.57)*k*.52)
    del dx,dy
    # Give the bluffs and ravines a continuous relief, without the former black/yellow shadows.
    oldgray=np.asarray(base.convert('L').filter(ImageFilter.GaussianBlur(2.1)),dtype=np.float32)
    oldrel=(oldgray-gaussian_filter(oldgray,13))/47
    shade=np.clip(shade*.70+pixel(oldrel,(W,H))*.37,-1,1)
    forest=np.array([c['Kind']=='Forest' for c in cells])[ids]
    wood=pixel(gaussian_filter(forest.astype('float32'),2.5),(W,H))
    # NPS notes the cleared siege approaches; preserve native wooded hex data
    # while opening the immediate edge of the historical defensive trace in the art.
    work=np.array([c['Works'] for c in cells])[ids]
    dist=distance_transform_edt(~work)
    wood=np.clip(wood,0,1)*pixel(np.clip((dist-1.5)/8,.22,1),(W,H))
    town=np.array([c['Kind']=='Town' for c in cells])[ids]
    urban=pixel(gaussian_filter(town.astype('float32'),2),(W,H))
    r,g,b=np.asarray(base,dtype=np.int16).transpose((2,0,1))
    river=(g-r>8)&(b-r>13)&(g>r)
    shore=distance_transform_edt(river)-distance_transform_edt(~river)
    signed=pixel(shore,(W,H))
    wet=np.clip((signed+.7)/2.8,0,1)
    bank=np.clip(1-np.abs(signed+1)/7,0,1)
    render=mix_patterns(W,H,paper,hh,shade,wood,wet,bank,urban)
    graph=route_paint(render,board,points,k)
    render.save(output/'continuous-underpainting.jpg',quality=92,subsampling=0,optimize=True)
    return graph

def main():
    p=argparse.ArgumentParser(description=__doc__)
    for name in ('source','materials','waterfront','output'):p.add_argument(name,type=Path)
    p.add_argument('--scale',type=int,choices=(2,3),default=3)
    a=p.parse_args()
    a.output.mkdir(parents=True,exist_ok=True)
    maps=json.loads((a.source/'source/native-maps.json').read_text())
    board=next(x for x in maps if x['Key']=='Assaults')
    assert len(board['Cells'])==2850
    graph=tactical(board,materials(a.materials),a.waterfront,a.source/'input/vicksburg-flat.webp',a.output,a.scale)
    assert graph=={'Road':168,'Rail':27}
    print('Assaults terrain regenerated with 2,850 native hex centers and 168 road / 27 rail edges; the registered shoreline was preserved.')
if __name__=='__main__':main()
