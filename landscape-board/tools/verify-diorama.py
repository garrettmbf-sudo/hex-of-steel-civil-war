import csv,hashlib,json,math,re,sys
from pathlib import Path
from PIL import Image
b,csvdir,art,src=map(Path,sys.argv[1:])
d=json.loads(b.read_text());m=json.loads((art/'Chickamauga Landscape.json').read_text())
rows=d['Rows'];cols=d['Columns']
assert (cols,rows,len(d['Cells']))==(35,30,1015)
def read(name):return list(csv.DictReader((csvdir/name).open()))
tiles={r['Name']:r for r in read('Tiles.csv')}
units={(r['Country'],r['Name']) for r in read('Units.csv')}
assert len(d['Units'])==97 and all((u['Country'],u['Unit']) in units for u in d['Units'])
lookup={c['id']:c for c in d['Cells']}
roads=0
for path in d['RoadChains'].values():
    for name in path:
        c=lookup[name]; t=tiles[c['Artwork']]
        assert t['MPCost']==('2' if c['Bridge'] else '1')
    for n1,n2 in zip(path,path[1:]):
        a,b=map(lookup.__getitem__,(n1,n2))
        deltaX=(a['X']-b['X'])*4.42
        deltaY=(a['Y']-b['Y']+.5*((a['X']%2==0)-(b['X']%2==0)))*5.1
        assert abs(math.hypot(deltaX,deltaY)-5.1)<.01
        roads+=1
woods=[tiles[c['Artwork']] for c in d['Cells'] if c['Name']=='Forest']
assert len(woods)==348 and all(t['MPCost']=='3' and t['DamageModificator']=='20' for t in woods)
bridges={c['id'] for c in d['Cells'] if c['Bridge'] and tiles[c['Artwork']]['Bridge']=='true'}
assert set(sum(m['crossings'],[]))==bridges and len(bridges)==4 and m['crossingCenterlineProbes']==480
stored=list(map(int,re.findall(r'\d+',src.read_text().split('GroundElevation = {',1)[1])))
assert len(stored)==rows*cols
assert all(stored[c['X']*rows+c['Y']]==c['z'] for c in d['Cells'])
assert sum(i==0 for i in stored)==35
for edition,size in [('HD',(4713,4682)),('SD',(3142,3121))]:
    artpath=art/f'Chickamauga Diorama {edition}.jpg'
    with Image.open(artpath) as im:assert im.size==size
    if edition=='HD':assert hashlib.sha256(artpath.read_bytes()).hexdigest()==m['artSHA256']
print(f"1,015 terrain elevations match; {roads} road-chain edges, 97 unit keys, four bridge cells; 480 crossing centerline probes.")
print("Native move costs and wood protection unchanged. Both plate sizes and HD hash verified.")
