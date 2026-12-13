from pathlib import Path
import ast, hashlib, json, re, zipfile, shutil
ROOT=Path(__file__).resolve().parents[1]; OUT=ROOT/'reference'; OUT.mkdir(parents=True,exist_ok=True)
SRC=Path('C:/Users/garre/Desktop/HoS Files/Shiloh HoS Files')
html=SRC/'The_Road_to_Shiloh_Polished.html'; text=html.read_text(encoding='utf-8')
def array(prefix):
 start=text.index(prefix)+len(prefix); dec=json.JSONDecoder()
 return dec.raw_decode(text[start:])[0]
places=ast.literal_eval(re.search(r'const places=(\[.*?\]);',text).group(1))
placeby={p[0]:p[1:3] for p in places}
routes=[]
for match in re.finditer(r"connect\((\[.*?\]),'(road|rail)'(?:,'([^']*)')?\);",text):
 anchors=ast.literal_eval(match[1]); points=[placeby[a] if isinstance(a,str) else a for a in anchors]
 routes.append(dict(kind=match[2],names=[a for a in anchors if isinstance(a,str)],points=points,source=match[3] or 'attachment survey-derived; not independently surveyed'))
creeks=array('D.creeks='); landmarks=array('D.landmarks='); farms=array('D.farms=')
data=dict(places=[dict(name=p[0],lon=p[1],lat=p[2],kind=p[3]) for p in places],routes=routes,creeks=creeks,landmarks=landmarks,farms=farms,interpretiveLandCover=True,originalMetersPerHex=1828.8,sourceRulesImported=False)
(OUT/'geography.json').write_text(json.dumps(data,indent=2,ensure_ascii=False),encoding='utf-8')
image=next(SRC.glob('*LOC_99448459.jpg')); shutil.copy2(image,OUT/'thompson-corinth-shiloh-source.jpg')
provenance=[]
for p in [SRC/'The_Road_to_Shiloh.zip',html,image]:
 provenance.append(dict(name=p.name,bytes=p.stat().st_size,sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
with zipfile.ZipFile(SRC/'The_Road_to_Shiloh.zip') as z:
 assert z.testzip() is None
 (OUT/'archive-inventory.json').write_text(json.dumps([dict(path=i.filename,bytes=i.file_size) for i in z.infolist()],indent=2))
 (OUT/'archive-readme-reference.txt').write_bytes(z.read('Read_Me.txt'))
(OUT/'provenance.json').write_text(json.dumps(provenance,indent=2,ensure_ascii=False),encoding='utf-8')
print(json.dumps(dict(routes=len(routes),places=len(places),creeks=len(creeks),landmarks=len(landmarks),farms=len(farms),zipCRC='PASS',sourceHTMLexecuted=False)))
