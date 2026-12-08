"""Paint registered Atlanta road and ferry variants from the exact atlas strips."""
import hashlib,json,math,sys
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont

atlas, layout, survey, spec, out, proof = map(Path,sys.argv[1:])
s=json.loads(layout.read_text()); geo=json.loads(survey.read_text()); plan=json.loads(spec.read_text())
out.mkdir(parents=True,exist_ok=True);proof.mkdir(parents=True,exist_ok=True)
e0,n0=s['origin'];m=s['metres_per_pixel'];N=264
world=lambda a:((a[0]-e0)/m,(n0-a[1])/m)
p=[world(a) for a in geo['cells_easting_northing_height_m']]
pitch=5.1*132/6.12*math.sqrt(.75);yscale=pitch/(4.42*132/6.12)
crosses={int(i):v for i,v in plan['crossings'].items()}
openAxis={};memory={}
for i,j,k in [(5479,5546,5614),(5612,5613,5614),(5746,5747,5748)]:
    u,v=p[i],p[k];r=(v[0]-u[0],v[1]-u[1]); candidates=[]
    for name,line in geo['hydrography_m']:
        if name!='Chattahoochee River':continue
        for a,b in zip(line,line[1:]):
            a,b=world(a),world(b);t=(b[0]-a[0],b[1]-a[1]);q=(a[0]-u[0],a[1]-u[1])
            cross=lambda l,w:l[0]*w[1]-l[1]*w[0]
            det=cross(r,t)
            if abs(det)<1e-6:continue
            rr,tt=cross(q,t)/det,cross(q,r)/det
            if 0<=rr<=1 and 0<=tt<=1:candidates.append((u[0]+rr*r[0],u[1]+rr*r[1]))
    hit=min(candidates,key=lambda q:math.dist(q,p[j]))
    assert math.dist(hit,p[j])<33,(j,hit,p[j])
    d=math.hypot(*r);openAxis[j]=(hit,(r[0]/d,r[1]/d))

def crop(l,t,w,h):
    dst=Image.new('RGB',(w,h));band=s['band']
    for j in range(t//band,(t+h-1)//band+1):
        if j not in memory:
            name,rows,hash=s['source_files'][j];f=atlas/name
            assert hashlib.sha256(f.read_bytes()).hexdigest()==hash
            memory[j]=Image.open(f)
            assert memory[j].size==(s['width'],rows)
        a=max(t,j*band);b=min(t+h,(j+1)*band)
        dst.paste(memory[j].crop((l,a-j*band,l+w,b-j*band)),(0,a-t))
    return dst
def shortcut(i, prev=None):
    x,y=p[i]
    if i in openAxis:return openAxis[i][0]
    if i in (6218,6286,5406,5746):return (x+12,y-3) # parallel to the track at this scale
    return (x,y)
edges={}
for line in plan['corridors']+[{'cells':plan['paintOnly']}]:
    chain=line['cells']
    for a,b in zip(chain,chain[1:]): edges[tuple(sorted((a,b)))]=a,b
touched=sorted({x for pair in edges for x in pair})
links={}
for a,b in edges:
    links.setdefault(a,[]).append(b)
    links.setdefault(b,[]).append(a)

def path_curve(a,b,u,v):
    # Preserve shared hex sockets while taking the sharp turns out of
    # the centre path. Junctions, approach headings and crossings stay fixed.
    def tangent(i,direction):
        adj=links[i]
        if len(adj)!=2 or i in crosses:return direction
        l,r=map(shortcut,adj)
        x,y=r[0]-l[0],r[1]-l[1]
        if x*direction[0]+y*direction[1]<0:x,y=-x,-y
        q=math.hypot(x,y)
        return (x/q,y/q)
    dx,dy=v[0]-u[0],v[1]-u[1];L=math.hypot(dx,dy)
    c1=tangent(a,(dx/L,dy/L));c2=tangent(b,(dx/L,dy/L))
    d=min(29,L*.31)
    p1=(u[0]+d*c1[0],u[1]+d*c1[1])
    p2=(v[0]-d*c2[0],v[1]-d*c2[1])
    points=[]
    for i in range(19):
        t=i/18;q=1-t
        points.append(tuple(q**3*x+3*q*q*t*y+3*q*t*t*z+t**3*w for x,y,z,w in zip(u,p1,p2,v)))
    return points

def paint(im, transform, scale, openSites):
    d=ImageDraw.Draw(im)
    def line(points, style):
        for c,w in style:d.line([transform(a) for a in points],fill=c,width=max(1,round(w*scale)),joint='curve')
    def shape(points,c):d.polygon([transform(a) for a in points],fill=c)
    for a,b in edges.values():
        u,v=shortcut(a),shortcut(b)
        for end in (0,1):
            i=(a,b)[end]
            if i not in openAxis:continue
            here,far=(u,v) if end==0 else (v,u)
            L=math.dist(here,far);r=9/L
            cut=(here[0]+(far[0]-here[0])*r,here[1]+(far[1]-here[1])*r)
            if end==0:u=cut
            else:v=cut
        narrow=1697 in (a,b)
        style=[('#73634a',4.8),('#b8a17b',3.2),('#c9b28a',1.25)] if narrow else [('#78684c',6),('#b09163',4.2),('#d1b68b',2.2)]
        line(path_curve(a,b,u,v),style)
    for id in openSites:
        (x,y),(ux,uy)=openAxis[id]
        def pnt(a,b):return(x+a*ux-b*uy,y+a*uy+b*ux)
        for h in (-7,-2.5,2.5,7):
            shape([pnt(h+a,b) for a,b in [(-2,-6),(0,-7.6),(2,-5),(2,6),(0,7.8),(-2,6)]],'#4a4638')
            shape([pnt(h+a,b) for a,b in [(-1.3,-5),(0,-6),(1.3,-4),(1.3,5),(0,6),(-1.3,5)]],'#a08a66')
        shape([pnt(a,b) for a,b in [(-11,-3.8),(11,-3.8),(12,4.4),(-11,4.4)]],'#463d30')
        shape([pnt(a,b) for a,b in [(-11,-3),(11,-3),(11,2.8),(-11,2.8)]],'#b79566')
        for a in range(-10,11,2):line([pnt(a,-3),pnt(a,2.9)],[('#775b3d',.65)])
        for b in (-3.3,3.25):line([pnt(-11,b),pnt(11,b)],[('#e2c290',.9)])
# Paint in one continuous coordinate space. Every extracted hex uses these
# same segments, so a route never gets separately guessed from either side.
for i in touched:
    x,y=p[i]; l,t=math.floor(x)-80,math.floor(y)-80
    base=crop(l,t,160,160)
    bounds=(x-l-66,y-t-66*yscale,x-l+66,y-t+66*yscale)
    # The affine is world-space same as GatesGroundMod.Piece; native +X is
    # south, native +Y east. A CCW rotation produces PNG storage orientation.
    scaleX=N/(132);scaleY=N/(132*yscale)
    def T(a):return ((a[0]-(x-66))*scaleX,(a[1]-(y-66*yscale))*scaleY)
    for state in (('open','closed') if i in crosses else ('road',)):
        im=base.transform((N,N),Image.Transform.EXTENT,bounds,Image.Resampling.BICUBIC)
        paint(im,T,2,(i,) if state=='open' else ())
        im.transpose(Image.Transpose.ROTATE_90).save(out/f'{i}-{state}.png',optimize=True)
def scene(name,xy,wh,sites,caption):
    l,t=xy;w,h=wh;src=crop(l,t,w,h)
    im=src.copy(); paint(im,lambda a:(a[0]-l,a[1]-t),1,sites)
    f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf',15)
    board=Image.new('RGB',(w*2+36,h+70),'#25291f');d=ImageDraw.Draw(board)
    d.text((12,16),'ORIGINAL ATLAS',fill='#e8d9bb',font=f)
    d.text((w+24,16),caption,fill='#e8d9bb',font=f)
    board.paste(src,(12,48)); board.paste(im,(w+24,48))
    board.save(proof/name,quality=87,subsampling=0)
scene('Dug Gap road.jpg',(2470,2480),(375,370),[],'DUG GAP / CONTINUOUS ROAD OVER RIDGE')
scene('Chattahoochee roads.jpg',(5498,7290),(950,1910),list(crosses),'REGISTERED APPROACHES / ALL THREE PONTOONS SHOWN OPEN')
print(f'PASS: {len(touched)} registered road or bridge tiles; {len(crosses)*2} crossing states; {len(memory)} exact atlas strips used.')
