"""Registered scenery pass over 0.9; no scenario or movement graph edits."""
from pathlib import Path
import argparse, hashlib, json, math, random
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

TOWNS={'Vicksburg','Jackson','Canton','Bovina','Bolton','Clinton','Edwards','Raymond','Warrenton','New Carthage','Utica','Rocky Springs','Hard Times','Grand Gulf','Port Gibson','Bruinsburg','Milliken’s Bend'}

def point(board,cell):
    if board['Key']=='Campaign': return cell['x']/1828.8*36+36,cell['y']/1828.8*36+24
    return cell['x'],cell['y']

def draw_line(draw,points,scale,color,width):
    draw.line([(round(x*scale),round(y*scale)) for x,y in points],fill=color,width=max(1,round(width*scale)),joint='curve')

def paths(board,kind):
    cells={c['id']:c for c in board['Cells']}
    adjacent={}
    for a,b in board['RouteEdges'][kind]:
        adjacent.setdefault(a,[]).append(b); adjacent.setdefault(b,[]).append(a)
    for key,neighbors in sorted(adjacent.items()):
        c=cells[key];x,y=point(board,c)
        rims=[((point(board,cells[n])[0]+x)/2,(point(board,cells[n])[1]+y)/2) for n in sorted(neighbors)]
        if len(rims)==2 and not c.get('Bridge') and not c.get('Label'):
            a,b=rims
            yield [((1-t)**2*a[0]+2*t*(1-t)*x+t*t*b[0],(1-t)**2*a[1]+2*t*(1-t)*y+t*t*b[1]) for t in [j/12 for j in range(13)]]
        else:
            for rim in rims: yield [(x,y),rim]

def paint_transport(pic,board,scale):
    draw=ImageDraw.Draw(pic,'RGBA')
    campaign=board['Key']=='Campaign'
    for pts in paths(board,'Road'):
        draw_line(draw,pts,scale,(63,49,33,135),5.3 if campaign else 4.8)
        draw_line(draw,pts,scale,(147,115,72,255),4.0 if campaign else 3.5)
        draw_line(draw,pts,scale,(238,211,156,255),2.6 if campaign else 2.3)
        draw_line(draw,[(x-.2,y-.2) for x,y in pts],scale,(255,232,185,185),.65)
    for pts in paths(board,'Rail'):
        draw_line(draw,pts,scale,(174,164,137,235),6.0)
        draw_line(draw,pts,scale,(64,59,47,255),3.5)
        distance=0
        for a,b in zip(pts,pts[1:]):
            length=math.dist(a,b)
            if length==0:continue
            nx,ny=-(b[1]-a[1])/length,(b[0]-a[0])/length
            for t in [j*.8 for j in range(math.ceil(length/.8))]:
                if distance+t<2.8:continue
                u,v=a[0]+(b[0]-a[0])*t/length,a[1]+(b[1]-a[1])*t/length
                draw_line(draw,[(u-2.5*nx,v-2.5*ny),(u+2.5*nx,v+2.5*ny)],scale,(52,40,30,255),.8)
                distance=-t
            distance+=length
            for offset in [-.72,.72]:
                draw_line(draw,[(a[0]+nx*offset,a[1]+ny*offset),(b[0]+nx*offset,b[1]+ny*offset)],scale,(205,200,171,255),.4)

def water_mask(pic):
    r,g,b=pic.convert('RGB').split()
    blue=ImageChops.subtract(b,r).point(lambda v:255 if v>14 else 0,mode='1')
    green=ImageChops.subtract(g,r).point(lambda v:255 if v>14 else 0,mode='1')
    return ImageChops.logical_and(blue,green).load()

def roof(draw,x,y,w,h,scale,rng):
    # Roof ridges, eaves, a lit wall and a cast shadow remain legible at play zoom.
    box=lambda a,b,c,d:(round(a*scale),round(b*scale),round(c*scale),round(d*scale))
    draw.rectangle(box(x-w+.8,y-h+1.1,x+w+.8,y+h+1.1),fill=(30,28,22,145))
    light,dark=rng.choice([((199,146,106,255),(112,64,47,255)),((188,178,146,255),(93,91,74,255)),((197,174,126,255),(111,92,61,255))])
    draw.rectangle(box(x-w,y-h,x+w,y+h),fill=dark)
    draw.rectangle(box(x-w,y-h,x+w,y),fill=light)
    draw_line(draw,[(x-w,y),(x+w,y)],scale,(244,222,181,240),.6)
    draw_line(draw,[(x-w,y+h),(x+w,y+h)],scale,(44,36,27,255),.75)
    if w>3:
        draw.rectangle(box(x+w*.35,y-h-1,x+w*.35+1,y-h+.7),fill=(71,53,41,255))

def paint_settlements(pic,board,scale):
    rng=random.Random(18630523)
    draw=ImageDraw.Draw(pic,'RGBA');wet=water_mask(pic);report={}
    network=[p for kind in ['Road','Rail'] for seq in paths(board,kind) for p in seq]
    for cell in board['Cells']:
        name=cell.get('Label')
        if not name or (cell.get('Kind')!='Town' and name not in TOWNS):continue
        if board['Key']=='Assaults' and name in {'Vicksburg Courthouse','City Magazine'}:continue
        x,y=point(board,cell)
        city=name in {'Vicksburg','Jackson'}
        count=60 if city else 22 if cell.get('Kind')=='Town' else 14
        spread=24 if city else 17
        nearby=[(u,v) for u,v in network if abs(u-x)<spread+10 and abs(v-y)<spread+10]
        placed=[]
        for attempt in range(1500):
            u,v=x+rng.uniform(-spread,spread),y+rng.uniform(-spread*.8,spread*.8)
            w,h=(rng.uniform(1.8,3.8),rng.uniform(1.2,2.1))
            corners=[(round((u+a)*scale),round((v+b)*scale)) for a in [-w-2,w+2] for b in [-h-2,h+2]]
            if any(a<0 or b<0 or a>=pic.width or b>=pic.height or wet[a,b] for a,b in corners):continue
            if nearby and min(math.hypot(a-u,b-v) for a,b in nearby)<w+1.7:continue
            if any(math.dist((u,v),p)<5.3 for p in placed):continue
            roof(draw,u,v,w,h,scale,rng);placed.append((u,v))
            if len(placed)>=count:break
        report[name]=len(placed)
        if placed:
            # Tiny courthouse/church footprint: an illustrative town landmark.
            u,v=placed[0]
            roof(draw,u,v,4.0,2.8,scale,rng)
            draw_line(draw,[(u,v-2),(u,v+2)],scale,(236,224,193,255),1.3)
    return report

def paint_city(pic,waterfront,scale):
    if not waterfront:return 0
    draw=ImageDraw.Draw(pic,'RGBA');rng=random.Random(18630518)
    for x,y,a,b,h,kind,angle in waterfront['homes']:
        # Registered existing scenery is retained; footprints are illustrative.
        roof(draw,x,y,a,b,scale,rng)
        if kind in {'court','church'}:
            draw.ellipse(((x-1.8)*scale,(y-1.8)*scale,(x+1.8)*scale,(y+1.8)*scale),fill=(236,223,182,255),outline=(61,51,35,255),width=max(1,round(scale*.6)))
    for x,y,length,width in waterfront['piers']:
        draw_line(draw,[(x,y),(x-length,y)],scale,(46,36,26,240),width+2)
        draw_line(draw,[(x,y),(x-length,y)],scale,(192,158,105,255),width)
        for k in range(round(length)):
            draw_line(draw,[(x-k,y-width*.45),(x-k,y+width*.45)],scale,(79,58,37,235),.5)
    return len(waterfront['homes'])

def paint_works(pic,board,waterfront,scale):
    draw=ImageDraw.Draw(pic,'RGBA');names=[]
    def parapet(pts):
        draw_line(draw,[(x+1.0,y+1.3) for x,y in pts],scale,(39,31,22,180),5.4)
        draw_line(draw,pts,scale,(115,72,44,255),4.3)
        draw_line(draw,[(x-.7,y-.7) for x,y in pts],scale,(218,183,115,255),1.5)
        draw_line(draw,[(x+.5,y+.7) for x,y in pts],scale,(59,38,26,255),.8)
    if waterfront:
        for pts in waterfront['scenicWorks']:parapet(pts)
    for cell in board['Cells']:
        if not cell.get('MajorWork'):continue
        x,y=point(board,cell);name=cell.get('Label','Works');names.append(name)
        size=12 if board['Key']=='Assaults' else 14
        if 'Redan' in name or name=='Salient Work':shape=[(-.8,-1),(0,-1),(1.1,0),(0,1),(-.8,1)]
        elif 'Lunette' in name:shape=[(-.9,-1),(0,-1),(1,-.5),(1,.5),(0,1),(-.9,1)]
        else:shape=[(-.9,-.8),(.8,-.8),(1,-.4),(1,.6),(.7,.9),(-.9,.9),(-.9,-.8)]
        pts=[(x+a*size,y+b*size) for a,b in shape]
        draw.polygon([(u*scale,v*scale) for u,v in pts],fill=(169,128,78,145));parapet(pts)
        for a,b in zip(pts,pts[1:]):
            length=math.dist(a,b)
            if length==0:continue
            nx,ny=-(b[1]-a[1])/length,(b[0]-a[0])/length
            for t in [.15,.34,.53,.72,.91]:
                u,v=a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t
                draw_line(draw,[(u,v),(u+nx*3,v+ny*3)],scale,(75,49,29,210),.7)
    return names

def paint_bluffs(pic,board,scale):
    rivers=[c for c in board['Cells'] if c.get('Kind')=='River' and not c.get('Bridge')]
    if not rivers:return 0
    positions=[point(board,c) for c in rivers];draw=ImageDraw.Draw(pic,'RGBA');count=0
    for cell in board['Cells']:
        if cell.get('Kind') in {'River','Water'}:continue
        x,y=point(board,cell)
        index=min(range(len(rivers)),key=lambda i:(positions[i][0]-x)**2+(positions[i][1]-y)**2)
        distance=math.dist((x,y),positions[index]);river=rivers[index]
        if not 12<distance<65 or cell.get('z',0)-river.get('z',0)<16:continue
        u,v=point(board,river);dx,dy=(u-x)/distance,(v-y)/distance
        # Terrain-height hachures follow the downhill direction toward water.
        rng=random.Random(str(cell.get('id',(x,y))))
        for j in range(-5,6):
            along=j*1.7+rng.uniform(-.5,.5);shift=rng.uniform(-1.2,1.2);length=rng.uniform(2,6)
            a,b=x-dy*along+dx*shift,y+dx*along+dy*shift
            draw_line(draw,[(a,b),(a+dx*length*.5-dy*.3,b+dy*length*.5+dx*.3),(a+dx*length,b+dy*length)],scale,(62,57,36,88),.45)
            draw_line(draw,[(a-dx,b-dy),(a-dx*2,b-dy*2)],scale,(238,209,149,75),.5)
        count+=1
    return count

def enhance(board,pic,waterfront):
    size,scale=((5292,3968),2) if board['Key']=='Campaign' else ((6000,6540),3)
    if pic.size!=size:raise ValueError('Wrong registered dimensions: '+str(pic.size))
    image=ImageEnhance.Contrast(pic.convert('RGB')).enhance(1.055)
    image=image.filter(ImageFilter.UnsharpMask(radius=1.0,percent=80,threshold=4))
    bluffs=paint_bluffs(image,board,scale)
    paint_transport(image,board,scale)
    settlements=paint_settlements(image,board,scale)
    city=paint_city(image,waterfront,scale) if board['Key']=='Assaults' else 0
    works=paint_works(image,board,waterfront if board['Key']=='Assaults' else None,scale)
    return image,{'map':board['Key'],'dimensions':size,'routeEdges':{k:len(v) for k,v in board['RouteEdges'].items()},'settlementBuildings':settlements,'registeredCityBuildings':city,'majorWorks':works,'bluffHachureGroups':bluffs,'geography':'Existing source anchors, route edges and elevations; decorative structure footprints are interpretive.'}

def main():
    p=argparse.ArgumentParser();p.add_argument('maps',type=Path);p.add_argument('waterfront',type=Path);p.add_argument('stage',type=Path);p.add_argument('output',type=Path);a=p.parse_args()
    maps=json.loads(a.maps.read_text(encoding='utf-8-sig'));waterfront=json.loads(a.waterfront.read_text());a.output.mkdir(parents=True,exist_ok=True)
    reports=[]
    for board in maps:
        name='Vicksburg '+board['Key']+' Ground.jpg';source=a.stage/'Landscape'/name
        result,report=enhance(board,Image.open(source),waterfront)
        out=a.output/'ANA-Vicksburg/Landscape'/name;out.parent.mkdir(parents=True,exist_ok=True)
        result.save(out,quality=94,subsampling=0,optimize=True)
        report['sha256']=hashlib.sha256(out.read_bytes()).hexdigest();reports.append(report)
        overview=result.copy();overview.thumbnail((1300,1300));overview.save(a.output/(board['Key']+'-detail-overview.jpg'),quality=93)
        bounds=(950,570,1540,1040) if board['Key']=='Assaults' else (760,620,1420,900)
        scale=3 if board['Key']=='Assaults' else 2
        crop=result.crop(tuple(v*scale for v in bounds));crop.thumbnail((1500,1100));crop.save(a.output/(board['Key']+'-detail-close.jpg'),quality=95)
        print(board['Key'],len(report['settlementBuildings']),'settlements,',sum(report['settlementBuildings'].values())+report['registeredCityBuildings'],'structures,',len(report['majorWorks']),'works,',report['bluffHachureGroups'],'bluff groups')
    (a.output/'map-detail-receipt.json').write_text(json.dumps(reports,indent=2),encoding='utf-8')

if __name__=='__main__':main()
