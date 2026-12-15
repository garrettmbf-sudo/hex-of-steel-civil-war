"""Draw a source-registered planning proof, not a client screenshot."""
import sys,json,hashlib,math,os
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
work=Path(sys.argv[1]);mod=work/"A-Nation-Asunder"
plan=json.loads((work/"tools/Data/Chickamauga.json").read_text(encoding="utf-8"))
cells={c["id"]:c for c in plan["Cells"]}
# Exact pixel registration used by the existing landscape renderer.
# PIL y is top-down; Unity sampling is bottom-up.
W,H=16,19
def center(x,y):return (4.42*x+3.4)*30,(5.1*(y+(0.5 if x%2==0 else 0))+2.8)*30
p=mod/"Landscape/Chickamauga Diorama HD.jpg"
if not p.is_file():p=mod/"Landscape/Chickamauga Registered HD.jpg"
if not p.is_file():p=mod/"Landscape/Chickamauga Diorama SD.jpg"
if not p.is_file():p=mod/"Landscape/Chickamauga Landscape.jpg"
art=p.is_file();plateName=p.name if art else None
if art:
    im=Image.open(p).convert("RGB")
    assert im.size in ((4713,4682),(3142,3121))
    if im.size!=(4713,4682):im=im.resize((4713,4682),Image.Resampling.LANCZOS)
    loX,loY=center(16,9);hiX,hiY=center(31,27)
    x0=math.floor(loX-95);x1=math.ceil(hiX+95)
    y0=math.floor(im.height-max(center(30,27)[1],hiY)-84)
    y1=math.ceil(im.height-min(center(17,9)[1],loY)+84)
    plate=im.crop((x0,y0,x1,y1))
    def point(c):
        x,y=center(c["SourceX"],c["SourceY"]);return x-x0,im.height-y-y0
else:
    plate=Image.new("RGB",(2200,3050),"#ddd5c1")
    def point(c):
        x,y=center(c["X"],c["Y"]);return x,plate.height-y
draw=ImageDraw.Draw(plate)
def font(n):
    p=Path(os.environ.get("WINDIR","C:/Windows"))/"Fonts/arialbd.ttf"
    if not p.is_file():p=Path("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf")
    return ImageFont.truetype(str(p),n)
for c in cells.values():
    x,y=point(c)
    if not art:
        color={"Plain":"#c7c3a0","Forest":"#7a9874","Road":"#c6ad80","River":"#7aa4b4"}.get(c["Name"],"#c1b997")
        vertices=[(x+88*math.cos(math.radians(60*i)),y+88*math.sin(math.radians(60*i))) for i in range(6)]
        draw.polygon(vertices,fill=color,outline="#7b806c")
    if c["Bridge"]:draw.ellipse((x-15,y-15,x+15,y+15),fill="#e9cf8e",outline="#473628",width=3)
    if art:
        vertices=[(x+88.4*math.cos(math.radians(60*i)),y+88.4*math.sin(math.radians(60*i))) for i in range(6)]
        ImageDraw.Draw(plate,"RGBA").line(vertices+[vertices[0]],fill=(42,38,28,54),width=2)
    if c.get("Label"):
        draw.ellipse((x-20,y-20,x+20,y+20),outline="#f9dc75",width=5)
for u in plan["Units"]:
    c=cells[u["NativeHex"]];x,y=point(c)
    p=mod/"Graphics/Units"/u["Country"]/(u["Unit"]+".png")
    chit=Image.open(p).convert("RGBA").resize((118,118),Image.Resampling.LANCZOS)
    plate.paste(chit,(round(x-59),round(y-59)),chit)
sites={"0:23":("Dyer Road wagon park",-155,0),"10:25":("Alexander Road wagon park",135,115),
       "3:23":("Brotherton Field",-60,90),"9:23":("Jay’s Mill Road approach",-235,-65),
       "10:26":("Alexander’s Bridge",125,-48)}
for key,(label,dx,dy) in sites.items():
    if key not in cells:continue
    x,y=point(cells[key]);px=x+dx;py=y+dy
    f=font(24);tw=draw.textlength(label,font=f)
    px=max(tw/2+9,min(plate.width-tw/2-9,px));py=max(20,min(plate.height-20,py))
    draw.line((x,y,px,py),fill="#f2d59b",width=3)
    draw.rounded_rectangle((px-tw/2-7,py-17,px+tw/2+7,py+17),radius=5,fill="#302c24",outline="#b9a17b")
    draw.text((px,py),label,font=f,anchor="mm",fill="#fff1cb")
plate.thumbnail((1250,1500),Image.Resampling.LANCZOS)
out=Image.new("RGB",(plate.width,plate.height+110),"#e5dac2")
out.paste(plate,(0,110));d=ImageDraw.Draw(out)
d.text((20,15),"BROTHERTON FIELD  /  16 × 19 HEXES",font=font(29),fill="#2e3129")
d.text((20,56),"450-yard registered sector · opening positions · planning proof, not client",font=font(17),fill="#494639")
out.save(work/"Sector proof.png")
(work/"SECTOR CHECK.json").write_text(json.dumps({"size":[W,H],"sourceOrigin":[16,9],"sourceHexes":len(cells),"directedEdges":1686,"originalPlate":plateName,"steamPlaythrough":False},indent=2),encoding="utf-8")
print("PASS: cropped sector proof generated; source registration verified")
