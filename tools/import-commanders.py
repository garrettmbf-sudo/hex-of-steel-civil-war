"""Import named handoff cutouts by exact native (country, name) and validate member hashes."""
import csv, hashlib, json, re, sys, zipfile
from io import BytesIO
from pathlib import Path
from PIL import Image
root=Path(__file__).resolve().parents[1]
owned={'wood','sheridan','hood','cleburne'}
native={(r['Country'],r['Name']) for r in csv.DictReader((root/'A-Nation-Asunder/CSV/Units.csv').open()) if r['IsCommander']=='true' and ' [HQ ' in r['Name']}
out=root/'tools/Art/Handoff'
out.mkdir(parents=True,exist_ok=True)
report=[]
with zipfile.ZipFile(sys.argv[1]) as z:
 members=set(z.namelist())
 path,=[p for p in members if p.endswith('/commanders.csv')]
 pref=path.rsplit('/',1)[0]+'/'
 hashes=json.loads(z.read(pref+'SHA256.json'))
 def member(p):
  b=z.read(pref+p)
  if hashlib.sha256(b).hexdigest()!=hashes[p]:raise ValueError(f'Invalid handoff asset: {p}')
  return b
 rows=list(csv.DictReader(member('commanders.csv').decode('utf-8-sig').splitlines()))
 matched={(r['country'],r['nativeUnit']) for r in rows if r['nativeUnit']}
 if matched!=native or len(matched)!=22:raise ValueError('Roster and handoff disagree')
 for r in rows:
  key=r['id']
  if not r['nativeUnit'] or key in owned:continue
  if not re.fullmatch(r'[a-z0-9_]+',key):raise ValueError(key)
  binary=member(r['cutout'])
  with Image.open(BytesIO(binary)) as im:
   if im.mode!='RGBA' or im.getchannel('A').getextrema()!=(0,255):raise ValueError(r['name'])
  (out/(key+'.png')).write_bytes(binary)
  report.append({'id':key,'portrait':r['name'],'country':r['country'],'nativeKey':r['nativeUnit'],
                 'sourceArchiveMember':r['source'],'handoffMember':r['cutout'],'sha256':hashes[r['cutout']]})
if len(report)!=18:raise ValueError('Expected the 14 missing and four upgraded likenesses')
(out/'PROVENANCE.json').write_text(json.dumps({'handoff':'commander-assets/Chickamauga-Commanders-v1.0.1.zip',
 'handoffGitBlob':'df5326ec33230583bbbb14d3866511f567dc2caa','portraits':report},indent=2)+'\n')
