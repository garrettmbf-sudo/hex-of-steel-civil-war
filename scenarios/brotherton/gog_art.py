"""Port the actual GOG printed chits and badges to the exact native ANA keys."""
from pathlib import Path
import hashlib, io, json, os, sys, zipfile
from PIL import Image, ImageDraw, ImageFont
HERE=Path(__file__).resolve().parent
mod,work=map(Path,sys.argv[1:])
# Git blob IDs additionally bind the exact archive bytes, not just the name.
def archived(name,sha):
    b=(HERE/"gog"/name).read_bytes()
    assert hashlib.sha1(b"blob "+str(len(b)).encode()+b"\0"+b).hexdigest()==sha
    return zipfile.ZipFile(io.BytesIO(b))
counters=archived("Command Counters.zip","490d23c7a80752c0a417d24cfcf041c0e288210e")
flags=archived("Faction Colors.zip","34a499c036c2f44dc6a66ebc149fd0fe01e85196")
def asset(zip, suffix):
    members=[n for n in zip.namelist() if n.endswith(suffix)]
    assert len(members)==1,(suffix,members)
    return zip.read(members[0])
def digest(b):return hashlib.sha256(b).hexdigest()
def font(n,serif=False):
    # GOG's original metal, art and panel pixels remain unchanged; use local
    # bold faces for the new names. Fonts are not redistributed.
    win=Path(os.environ.get("WINDIR","C:/Windows"))/"Fonts"
    paths=[win/("georgiab.ttf" if serif else "arialbd.ttf"),
        Path("/usr/share/fonts/truetype/dejavu")/("DejaVuSerif-Bold.ttf" if serif else "DejaVuSansCondensed-Bold.ttf"),
        Path("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf")]
    for p in paths:
        if p.is_file():return ImageFont.truetype(str(p),n)
    raise RuntimeError("No suitable installed font")
def title(draw,s,xy,w,maxsize,minsize,serif=False,fill="#fff2d6"):
    for n in range(maxsize,minsize-1,-1):
        f=font(n,serif)
        if draw.textlength(s,font=f)<=w:
            draw.text(xy,s,anchor="mm",font=f,fill=fill);return n
    raise ValueError("Text does not fit "+s)
rows=[
 ("Union","ANA Cruft Brigade [palmer-1]","CRUFT","BRIGADE","PALMER’S DIVISION","GOG Cox’s Division [cox].png"),
 ("Union","ANA Hazen Brigade [palmer-2]","HAZEN","BRIGADE","PALMER’S DIVISION","GOG Cox’s Division [cox].png"),
 ("Union","ANA Grose Brigade [palmer-3]","GROSE","BRIGADE","PALMER’S DIVISION","GOG Cox’s Division [cox].png"),
 ("Union","ANA Battery F, 1st Ohio [palmer-battery]","COCKERILL","BATTERY F · 1ST OHIO","PALMER’S DIVISION","GOG Cumberland Field Artillery [cumberland-guns].png"),
 ("Union","ANA John M. Palmer [HQ palmer]","JOHN M. PALMER","DIVISION COMMAND","XXI CORPS","GOG George H. Thomas [thomas].png"),
 ("Confederacy","ANA Brown Brigade [stewart-1]","BROWN","BRIGADE","STEWART’S DIVISION","GOG Cleburne’s Division [cleburne].png"),
 ("Confederacy","ANA Clayton Brigade [stewart-2]","CLAYTON","BRIGADE","STEWART’S DIVISION","GOG Cleburne’s Division [cleburne].png"),
 ("Confederacy","ANA Bate Brigade [stewart-3]","BATE","BRIGADE","STEWART’S DIVISION","GOG Cleburne’s Division [cleburne].png"),
 ("Confederacy","ANA Fenner’s Louisiana Battery [stewart-battery]","OLIVER","EUFAULA ARTILLERY","STEWART’S DIVISION","GOG Hardee Corps Artillery [hardee-guns].png"),
 ("Confederacy","ANA Alexander P. Stewart [HQ stewart]","A. P. STEWART","DIVISION COMMAND","BUCKNER’S CORPS","GOG William J. Hardee [hardee].png")]
report={"sourceCommit":"418014b73586cdca5f77b6f259c07af8e6915478","flags":[],"counters":[],"liveClient":False}
proof=Image.new("RGB",(1250,675),"#b0ab99")
pd=ImageDraw.Draw(proof)
pd.text((28,15),"BROTHERTON FIELD  /  GATES OF GEORGIA PRINTED COUNTERS",font=font(26,True),fill="#292820")
pd.text((28,50),"Actual packaged artwork · full-size and 64-pixel proof · not a client screenshot",font=font(15),fill="#403d35")
for i,(side,key,name,role,parent,template) in enumerate(rows):
    p=mod/"Graphics/Units"/("ANA "+side)/(key+".png")
    original=p.read_bytes()
    raw=asset(counters,"/Graphics/Units/GOG "+side+"/"+template)
    im=Image.open(io.BytesIO(raw)).convert("RGBA")
    assert im.size==(384,384)
    d=ImageDraw.Draw(im)
    # Preserve the original rounded frame, body art, keyline and panel.
    band="#28485f" if side=="Union" else "#684735"
    lower="#23292e" if side=="Union" else "#352d28"
    d.rectangle((42,32,342,65),fill=band)
    d.rectangle((42,291,342,329),fill=lower)
    d.rectangle((63,329,321,348),fill=lower)
    if role=="DIVISION COMMAND":
        # Original 0.9.1 HQ is a 1024px plate with a 172x182 oval on the
        # underlying 512px grid. Preserve the named original likeness,
        # not the unrelated commander in the borrowed frame.
        old=Image.open(io.BytesIO(original)).convert("RGBA")
        assert old.size==(1024,1024)
        crop=old.crop((336,294,680,658)).resize((200,200),Image.Resampling.LANCZOS)
        mask=Image.new("L",(200,200));ImageDraw.Draw(mask).ellipse((0,0,199,199),fill=255)
        im.paste(crop,(92,80),mask)
        # Ensure every original borrowed portrait pixel is covered; the
        # GOG portrait itself was 199px at (92,80).
    picture=im.crop((43,68,341,290)).resize((202,150),Image.Resampling.LANCZOS)
    d.rectangle((42,32,342,102),fill=band)
    d.rectangle((42,103,342,253),fill="#c9b38e")
    im.paste(picture,(91,103),picture)
    d.rectangle((42,254,342,348),fill=lower)
    d.line((44,254,340,254),fill="#b5a07b",width=2)
    d.line((44,302,340,302),fill="#776b58",width=1)
    short={"JOHN M. PALMER":"PALMER","A. P. STEWART":"STEWART"}.get(name,name)
    category="DIVISION HQ" if role=="DIVISION COMMAND" else "INFANTRY" if role=="BRIGADE" else "ARTILLERY"
    a=title(d,category,(192,86),292,20,16,fill="#f4e8cf")
    b=title(d,short,(192,56),300,52,32,False)
    assert im.getchannel("A").getextrema()==(0,255)
    if key.endswith("[stewart-battery]"):
        oldpath=p
        key="ANA Eufaula Artillery [stewart-battery]"
        p=oldpath.with_name(key+".png")
        assert not p.exists()
        im.save(p,optimize=True)
        oldpath.unlink()
    else:im.save(p,optimize=True)
    check=Image.open(p);assert check.size==(384,384);check.verify()
    report["counters"].append({"nativeKey":key,"faction":side,"sourceTemplate":template,"sourceSHA256":digest(raw),"previousSHA256":digest(original),"sha256":digest(p.read_bytes()),"titlePixels":b,"parentPixels":a})
    x=26+245*(i%5);y=82+236*(i//5)
    thumb=im.resize((208,208),Image.Resampling.LANCZOS);proof.paste(thumb,(x,y),thumb)
    pd.text((x+104,y+217),name,font=font(14),anchor="mm",fill="#292820")
    small=im.resize((64,64),Image.Resampling.LANCZOS);proof.paste(small,(28+81*i,562),small)
for j,side in enumerate(("Union","Confederacy")):
    raw=asset(flags,"/Graphics/Flags/GOG "+side+"/Flag.png")
    flag=Image.open(io.BytesIO(raw)).convert("RGBA");assert flag.size==(200,100)
    p=mod/"Graphics/Flags"/("ANA "+side)/"Flag.png";p.parent.mkdir(parents=True,exist_ok=True)
    if side=="Confederacy":
        before=flag.copy()
        for y in range(13,22):
            for x in range(64,137):
                top=before.getpixel((100,12));bottom=before.getpixel((100,24))
                f=(y-12)/12
                flag.putpixel((x,y),tuple(round(a+(b-a)*f) for a,b in zip(top,bottom)))
        assert all(flag.getpixel((x,y))==before.getpixel((x,y)) for y in range(100) for x in range(200) if not (64<=x<137 and 13<=y<22))
        flag.save(p,optimize=True)
    else:p.write_bytes(raw)
    report["flags"].append({"country":"ANA "+side,"sourceSHA256":digest(raw),"sha256":digest(p.read_bytes()),"byteIdenticalGOG":p.read_bytes()==raw,"battleHonorRemoved":side=="Confederacy"})
    small=flag.resize((150,75),Image.Resampling.LANCZOS);proof.paste(small,(864+169*j,556),small)
assert len(report["counters"])==10 and len(report["flags"])==2
proof.save(work/"Counter proof.png")
(work/"GOG ART CHECK.json").write_text(json.dumps(report,indent=2),encoding="utf-8")
print("PASS: ten overlay-ready GOG chits; Confederate battle honor removed")
