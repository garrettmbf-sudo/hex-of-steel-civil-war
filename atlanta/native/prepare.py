"""Translate the published Atlanta survey into a stock-engine scenario input.
Usage: python prepare.py ATLANTA_ROOT AUTHORED_CHICKAMAUGA_MOD BUILD_DIRECTORY
No proprietary client assets or DLLs are copied.
"""
import csv, json, math, sys, shutil, heapq
from datetime import date
from pathlib import Path
from collections import defaultdict
try:
    from pyproj import Transformer
    projection=Transformer.from_crs(4326,32616,always_xy=True).transform
except ImportError:
    from osgeo import osr
    a,b=osr.SpatialReference(),osr.SpatialReference()
    a.ImportFromEPSG(4326);b.ImportFromEPSG(32616)
    a.SetAxisMappingStrategy(osr.OAMS_TRADITIONAL_GIS_ORDER)
    tr=osr.CoordinateTransformation(a,b)
    def projection(x,y): return tr.TransformPoint(x,y)[:2]
from PIL import Image, ImageDraw, ImageFont
import importlib.util
art_spec=importlib.util.spec_from_file_location('works_art',Path(__file__).with_name('works-art.py'))
works_art=importlib.util.module_from_spec(art_spec)
art_spec.loader.exec_module(works_art)
engineer_spec=importlib.util.spec_from_file_location('engineer_art',Path(__file__).with_name('engineer-art.py'))
engineer_art=importlib.util.module_from_spec(engineer_spec)
engineer_spec.loader.exec_module(engineer_art)

root, art, out = (Path(a).resolve() for a in sys.argv[1:])
atlas=json.loads((root/'geography/registered-corridors.json').read_text())
base=json.loads((root/'geography/registered-theater.json').read_text())
reinforcements=json.loads(Path(__file__).with_name('reinforcements.json').read_text())
rome_line=json.loads(Path(__file__).with_name('rome-rail.json').read_text())
east_line=json.loads(Path(__file__).with_name('georgia-rail.json').read_text())
opening=json.loads(Path(__file__).with_name('opening.json').read_text())
engineers=json.loads(Path(__file__).with_name('engineer-opening.json').read_text())
ford=json.loads(Path(__file__).with_name('roswell-ford.json').read_text())
resaca=json.loads(Path(__file__).with_name('resaca-crossings.json').read_text())
future_works=json.loads(Path(__file__).with_name('later-works.json').read_text())['sites']
assert len({w['cell'] for w in future_works})==8
works_book=json.loads(Path(__file__).with_name('dalton-works.json').read_text())
assert works_book['date']=='1864-05-07'
works={w['cell']:w for w in works_book['sectors']}
assert len(works)==4
worked_deployments={w['opening']:i for i,w in works.items() if 'opening' in w}
forest=json.loads(Path(__file__).with_name('landcover-proxy.json').read_text())['forest_percent']
period_cover={int(i): row for i,row in json.loads(Path(__file__).with_name('period-cover.json').read_text())['cells'].items()}
xy=[v[:2] for v in base['cells_easting_northing_height_m']]
ht=base['height']; n=len(xy)
source=out/'source'; source.mkdir(parents=True,exist_ok=True)
mod=out/'A-Nation-Asunder'
for path in ('CSV','Graphics/Tiles/Summer','Graphics/Units','Graphics/Flags','Sounds'):
    (mod/path).mkdir(parents=True,exist_ok=True)
def load_csv(p):
    with p.open(newline='',encoding='utf-8-sig') as f: r=csv.DictReader(f); return r.fieldnames,list(r)
def save_csv(p,fields,rows):
    with p.open('w',newline='',encoding='utf8') as f:
        w=csv.DictWriter(f,fieldnames=fields,quoting=csv.QUOTE_ALL); w.writeheader(); w.writerows(rows)
# Keep these keys separate from other ANA releases so they can coexist.
countries={'us':'GOG Union','cs':'GOG Confederacy'}
prefix='GOG '
assert len(forest)==n and all(0<=f<=100 for f in forest)
types={'Meadow':'ANA Meadow','Road':'ANA Road','Ridge':'ANA Ridge','Water':'ANA Creek','Bridge':'ANA Bridge',
       'Open Ridge':'ANA Ridge','Woodland':'ANA Woods','Wooded Ridge':'ANA Deep Woods',
       'Woodland Road':'ANA Woodland Road','Dug Gap':'ANA Woodland Road'}
fields,templates=load_csv(art/'CSV/Tiles.csv')
templates={r['Name']:r for r in templates}
rows=[]
for key,template in types.items():
    name=prefix+key
    row={**templates[template],'Name':name}
    if key=='Wooded Ridge':row.update(Type='Hill',FilterType='FilterAll',MPCost=4,DamageModificator=24)
    if key=='Dug Gap':row.update(Type='Hill',FilterType='FilterAll',MPCost=3,DamageModificator=24)
    rows.append(row)
    shutil.copyfile(art/'Graphics/Tiles/Summer'/f'{template}.png',mod/'Graphics/Tiles/Summer'/f'{name}.png')
for cross in (resaca['wagon'],resaca['lay']):
    name=prefix+cross['name']
    rows.append({**templates['ANA Bridge'],'Name':name})
    shutil.copyfile(mod/'Graphics/Tiles/Summer'/'GOG Bridge.png',mod/'Graphics/Tiles/Summer'/f'{name}.png')
works_art_dir=mod/'Landscape/Works'
works_art_dir.mkdir(parents=True,exist_ok=True)
for i,work in works.items():
    name=prefix+'Works - '+work['key']
    substrate=prefix+work['from']
    row=next(r for r in rows if r['Name']==substrate)
    assert int(row['MPCost'])==work['cost'] and work['cover']>int(row['DamageModificator'])
    rows.append({**row,'Name':name,'DamageModificator':work['cover']})
    plate=works_art.works_plate(work)
    plate.save(works_art_dir/f'{i}.png',optimize=True)
    with Image.open(mod/'Graphics/Tiles/Summer'/f'{substrate}.png') as base_art:
        im=base_art.convert('RGBA').resize(plate.size,Image.Resampling.LANCZOS)
    im.alpha_composite(plate)
    im.save(mod/'Graphics/Tiles/Summer'/f'{name}.png',optimize=True)
ford_key=prefix+ford['name']
rows.append({**templates['ANA Meadow'],'Name':ford_key,'MPCost':ford['movement'],'DamageModificator':0})
ford_plate=works_art.ford_plate()
ford_plate.save(works_art_dir/f"{ford['cell']}.png",optimize=True)
with Image.open(mod/'Graphics/Tiles/Summer'/'GOG Water.png') as base_art:
    ford_art=base_art.convert('RGBA').resize(ford_plate.size,Image.Resampling.LANCZOS)
ford_art.alpha_composite(ford_plate)
ford_art.save(mod/'Graphics/Tiles/Summer'/f'{ford_key}.png',optimize=True)
fieldwork_resources=[]
for work in future_works:
    name=prefix+'Fieldworks - '+work['key']
    substrate=prefix+work['from']
    row=next(r for r in rows if r['Name']==substrate)
    old=int(row['DamageModificator']);cover=old+10
    rows.append({**row,'Name':name,'DamageModificator':cover})
    fieldwork_resources.append(f"{work['cell']}|{work['key']}|{substrate}|{old}|{cover}")
    plate=works_art.works_plate(work)
    plate.save(works_art_dir/f"{work['cell']}.png",optimize=True)
    with Image.open(mod/'Graphics/Tiles/Summer'/f'{substrate}.png') as base_art:
        im=base_art.convert('RGBA').resize(plate.size,Image.Resampling.LANCZOS)
    im.alpha_composite(plate)
    im.save(mod/'Graphics/Tiles/Summer'/f'{name}.png',optimize=True)
(source/'fieldworks.txt').write_text('\n'.join(fieldwork_resources)+'\n',encoding='utf8')
# The stock editor action appends this suffix, and Unity loads this asset.
# A destroyed span keeps the same terrain classification and bridge flag.
with Image.open(mod/'Graphics/Tiles/Summer'/'GOG Bridge.png') as span, Image.open(mod/'Graphics/Tiles/Summer'/'GOG Water.png') as water:
    engineer_art.broken_span(span,water).save(mod/'Graphics/Tiles/Summer'/'GOG Bridge destroyed.png',optimize=True)
for cross in (resaca['wagon'],resaca['lay']):
    dest=mod/'Graphics/Tiles/Summer'/f"GOG {cross['name']} destroyed.png"
    shutil.copyfile(mod/'Graphics/Tiles/Summer'/'GOG Bridge destroyed.png',dest)
save_csv(mod/'CSV/Tiles.csv',fields,rows)
save_csv(mod/'CSV/Countries.csv',['Country'],[{'Country':c} for c in countries.values()])
for side,new in countries.items():
    old='ANA Union' if side=='us' else 'ANA Confederacy'
    (mod/'Graphics/Units'/new).mkdir(exist_ok=True)
    shutil.copytree(art/'Graphics/Flags'/old,mod/'Graphics/Flags'/new,dirs_exist_ok=True)
shutil.copytree(art/'Sounds',mod/'Sounds',dirs_exist_ok=True)
(mod/'Manifest.json').write_text(json.dumps({'modName':'The Gates of Georgia - Atlanta 1864 Preview','modVersion':'0.6.7','modAuthor':'A Nation Asunder','supportedGameVersion':'8.5.2+','dependencies':'None','modDescription':'Native campaign preview with the Roswell ford, Dalton works and crossing-aware Union planning. HarmonyCore enables conditional arrivals, rail supply, campaign returns and infantry terrain cover.'},indent=2)+'\n')
roads={i for r in atlas['roads'].values() for i in r['cells']}
rail_sequences={k:list(v['cells']) for k,v in atlas['rail'].items()}
# A triangle in the native Etowah raster would let units bypass the bridge
# between two protected track cells. Reroute only the adjacent approach cell;
# preserve the historical bridge edge. Use one documented board-scale deviation.
wa=rail_sequences['Western & Atlantic']
ix=wa.index(4456)
assert wa[ix-1:ix+3]==[4389,4456,4457,4524]
wa[ix]=4390
rails={i for r in rail_sequences.values() for i in r}
for r in rail_sequences.values():
    assert all(abs(math.dist(xy[a],xy[b])-base['center_m'])<.03 for a,b in zip(r,r[1:]))
# Each intended open crossing gets one real Bridge terrain tile. Conditional sites
# stay blocked. Crossing edges are a separate reference; stock river cells are a
# geographic approximation and can't express every bank restriction exactly.
gates=atlas['crossings']
wet={(min(a,b),max(a,b)):list(names) for a,b,names in atlas['river_edges']}
open_edges={tuple(g['edge']):g['id'] for g in gates.values() if g['opening']=='intact'}
ford_edge=tuple(ford['edge'])
assert tuple(gates[ford['key']]['edge'])==ford_edge and ford_edge in wet and ford['cell'] in ford_edge
assert wet[ford_edge]==['Chattahoochee River'] and ford_edge not in open_edges
closed_edges=set(wet)-set(open_edges)-{ford_edge}
neighbors=defaultdict(set)
for a,b in closed_edges:neighbors[a].add(b);neighbors[b].add(a)
labels={'chattanooga':('us',54),'ringgold':('us',3),'dalton':('cs',2),'resaca':('cs',2),'rome':('cs',2),'kingston':('cs',2),'cartersville':('cs',2),'marietta':('cs',3),'atlanta':('cs',8),'east-point':('cs',3),'jonesborough':('cs',3),'lovejoy':('cs',3)}
# Rome Railroad diverges at Kingston. Fit the old registered track to
# contiguous north-bank cells; crossing the Etowah to trace a curve is illegal.
def axial(i):
    x,y=divmod(i,ht);return y-(x+1)//2,x
cell_id={axial(i):i for i in range(n)}
def near(i):
    q,r=axial(i)
    return (cell_id[k] for dq,dr in ((0,1),(1,0),(1,-1),(0,-1),(-1,0),(-1,1)) if (k:=(q+dq,r+dr)) in cell_id)
projected=[projection(*p) for p in rome_line['lonlat']]
samples=projected[:]
for a,b in zip(projected,projected[1:]):
    for t in (.2,.4,.6,.8):samples.append((a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1])))
rome=base['places']['rome']['cell']
kingston=base['places']['kingston']['cell']
if kingston not in rails:
    kingston=min(rails,key=lambda i:math.dist(xy[i],xy[kingston]))
constraints={i:min(math.dist(xy[i],p) for p in samples) for i in range(n)
             if 666000<xy[i][0]<691000 and 3785000<xy[i][1]<3799000}
q=[(0.,rome)]; costs={rome:0.}; previous={}
while q:
    best,a=heapq.heappop(q)
    if best!=costs[a]:continue
    if a==kingston:break
    for b in near(a):
        e=tuple(sorted((a,b)))
        if e in wet or constraints.get(b,100000)>2600:continue
        score=best+1+(constraints[b]/1000)**2
        if score<costs.get(b,float('inf')):
            costs[b]=score;previous[b]=a;heapq.heappush(q,(score,b))
assert kingston in previous,'No contiguous dry Rome Railroad'
route=[kingston]
while route[-1]!=rome:route.append(previous[route[-1]])
rail_sequences['Rome Railroad']=route[::-1];rails.update(route)
chatt=base['places']['chattanooga']['cell']
if chatt not in rails:
    attach=[i for i in near(chatt) if i in rails and tuple(sorted((chatt,i))) not in wet]
    assert attach
    rail_sequences['Chattanooga depot lead']=[chatt,min(attach,key=lambda i:math.dist(xy[chatt],xy[i]))]
    rails.add(chatt)
# Add the historic eastern Georgia Railroad as a genuinely separate feeder
# so taking Jonesborough is not enough by itself to isolate the city.
east_points=[projection(*p) for p in east_line['lonlat']]
atlanta=base['places']['atlanta']['cell']
stone=min(range(n),key=lambda i:math.dist(xy[i],east_points[-1]))
decatur=base['places']['decatur']['cell']
east_samples=east_points[:]
for a,b in zip(east_points,east_points[1:]):
    for frac in (.2,.4,.6,.8):east_samples.append((a[0]+frac*(b[0]-a[0]),a[1]+frac*(b[1]-a[1])))
east_dist={i:min(math.dist(xy[i],p) for p in east_samples) for i in range(n)
           if xy[atlanta][0]-2500<xy[i][0]<xy[stone][0]+2500 and abs(xy[i][1]-xy[atlanta][1])<11000}
def east_native(start,finish):
    costs={start:0.}; before={}; q=[(0.,start)]
    while q:
        cost,a=heapq.heappop(q)
        if cost!=costs[a]:continue
        if a==finish:break
        for b in near(a):
            d=east_dist.get(b,100000)
            if d>2500 or tuple(sorted((a,b))) in wet:continue
            c=cost+1+(d/750)**2
            if c<costs.get(b,float('inf')):
                costs[b]=c;before[b]=a;heapq.heappush(q,(c,b))
    assert finish in before,(start,finish)
    line=[finish]
    while line[-1]!=start:line.append(before[line[-1]])
    return line[::-1]
east_route=east_native(atlanta,decatur)+east_native(decatur,stone)[1:]
assert len(east_route)==len(set(east_route)) and set(east_route)&rails=={atlanta}
rail_sequences['Georgia Railroad']=east_route
rails.update(east_route)
labels['decatur']=('cs',2)
places={v['cell']:{'name':v['name'],'owner':labels[k][0],'value':labels[k][1], 'primary':False} for k,v in base['places'].items() if k in labels}
places[stone]={'name':'Stone Mountain Station','owner':'cs','value':3,'primary':False}
forced=rails|set(places)
open_banks={i for e in open_edges for i in e}|set(ford_edge)
forced|=open_banks
blocked=set()
# Block a cell on each ordinary river edge, preferring a low, non-road,
# highly connected cell, and avoid removing any through rail or open bridge bank.
uncovered=set(closed_edges)
while uncovered:
    count=defaultdict(int)
    for a,b in uncovered:
        if a not in forced:count[a]+=1
        if b not in forced:count[b]+=1
    if not count:break
    v=max(count,key=lambda i:(count[i]*(.52 if i in roads else 1),-atlas['terrain'][i][0],-i))
    blocked.add(v);uncovered={e for e in uncovered if v not in e}
bridge_by_cell={}
for e,k in sorted(open_edges.items()):
    v=max(e,key=lambda i:(sum(j in blocked for j in neighbors[i]),-atlas['terrain'][i][0],-i))
    if v in bridge_by_cell:raise ValueError('Two bridges need one native tile')
    bridge_by_cell[v]=k
assert not blocked & forced and not blocked & set(bridge_by_cell)
assert not uncovered, uncovered
assert all((a in blocked or b in blocked) for a,b in closed_edges)
assert all(gates[g]['opening']=='intact' for g in bridge_by_cell.values())
assert all(i in roads for i in [g['cell'] for k,g in atlas['gaps'].items() if k!='allatoona'])
cells=[]
for i,loc in enumerate(xy):
    x,y=divmod(i,ht)
    relief=atlas['terrain'][i][1]
    kind='River' if i in blocked or i in bridge_by_cell else 'Road' if i in roads else 'Hill' if relief>=85 else 'Plain'
    wooded=(forest[i]>=72 or i in period_cover) and i not in places and i not in rails
    paint='Water' if i in blocked else 'Bridge' if i in bridge_by_cell else {
        'Road':'Woodland Road' if wooded else 'Road',
        'Hill':'Wooded Ridge' if wooded else 'Open Ridge',
        'Plain':'Woodland' if wooded else 'Meadow'
    }[kind]
    if i==ford['cell']:
        assert i not in rails|set(places)|set(bridge_by_cell)|blocked
        kind,paint='Ford',ford['name']
    if paint=='Woodland':kind='Woods'
    if period_cover.get(i,{}).get('classification')=='rugged-pass':
        assert kind=='Road' and i not in rails and relief>=85
        kind,paint='Hill','Dug Gap'
    if i in works:
        assert paint==works[i]['from'] and i not in rails|set(places)|blocked|set(bridge_by_cell) and (i not in roads or paint=='Dug Gap'), (i,paint)
        paint='Works - '+works[i]['key']
    c={'id':str(i),'X':x,'Y':y,'q':y-(x+1)//2,'r':x,'Kind':kind,'Artwork':prefix+paint,'Rail':i in rails,'Bridge':i in bridge_by_cell,'HeightM':atlas['terrain'][i][0],'ReliefM':relief}
    if kind=='Ford':c['Ford']=True
    if i not in blocked:c['Owner']='us' if loc[1]>=min(3859500,3832400+.85*(loc[0]-645000)) else 'cs'
    if i in places:
        p=places[i];c.update(Label=p['name'],Owner=p['owner'],Depot=p['value'],Primary=p['primary'])
    if i in works:
        assert c.get('Owner')=='cs'
        c['Works']=True
    cells.append(c)

for cross in (resaca['wagon'],resaca['lay']):
    i=cross['cell']; c=cells[i]
    assert c['Artwork']=='GOG Water' and not c['Rail'] and not c['Bridge']
    assert all(b in near(a) for a,b in zip(cross['approach'],cross['approach'][1:]))
    c.update(Artwork=prefix+cross['name'],Bridge=True,Owner='cs')
    if cross==resaca['lay']: c['BridgeDestroyed']=True
for work in future_works:
    i=work['cell'];c=cells[i]
    assert c['Artwork']==prefix+work['from'] and not c['Rail'] and not c['Bridge'] and i not in places
    assert c['Kind'] not in ('River','Ford') and i not in works
uf,units=load_csv(art/'CSV/Units.csv')
if 'CustomManpowerCost' not in uf:uf.append('CustomManpowerCost')
rules=[]; deployed=[]; used=set()
profile={'HQ':(7,1,6,4),'Infantry':(12,5,5,6),'Artillery':(8,6,4,5),'Cavalry':(9,4,7,5),'Engineer':(5,2,4,4)}
def role(u):
    if u['IsCommander']=='true':return 'HQ'
    if u['IsEngineers']=='true':return 'Engineer'
    return 'Cavalry' if u['IsCavalry']=='true' else u['Type']
def generic_art(folder, typ, country, row):
    # Starter artwork is a representative uniform, never an invented likeness.
    default='ANA '+{'Cavalry':'Cavalry Brigade','Artillery':'Field Battery','Infantry':'Infantry Brigade'}[typ]
    f=folder/(default+'.png'); return f if f.exists() else folder/(row['Name']+'.png')
font_dir=Path('/usr/share/fonts/truetype/dejavu')
def fnt(px):
    p=font_dir/'DejaVuSans-Bold.ttf'
    return ImageFont.truetype(str(p),px) if p.exists() else ImageFont.load_default()
union_start=base['places']['chattanooga']['cell']
ringgold=base['places']['ringgold']['cell']
gate_cells={'rome':rome,'kingston':kingston, 'chattanooga':union_start,'ringgold':ringgold}
assert all(gate_cells[k] in rails and gate_cells[k] not in blocked for k in gate_cells),[(k,v,v in rails,v in blocked,v in places) for k,v in gate_cells.items()]
assert all(gate_cells[k] in places for k in gate_cells)
staged={}; records=[]
all_formations=list(opening['formations'])+engineers['formations']
start=date.fromisoformat(reinforcements['opening'])
for wave in reinforcements['groups']:
    due=(date.fromisoformat(wave['available'])-start).days+1
    for id,label,parent,typ in wave['formations']:
        assert id not in staged
        all_formations.append([wave['side'],id,label,parent,typ,None,None])
        staged[id]=(due,gate_cells[wave['source_depot']],gate_cells[wave['alternate_depot']])
for side,id,label,parent,typ,lon,lat in all_formations:
    country=countries[side]
    old='ANA Union' if side=='us' else 'ANA Confederacy'
    row=next(u for u in units if u['Country']==old and role(u)==typ)
    key=prefix+label+' ['+id+']'
    hp,dmg,mp,ammo=profile[typ]
    profile_patch={'CustomManpowerCost':{'HQ':400,'Infantry':4800,'Artillery':1200,'Cavalry':3600,'Engineer':1200}[typ]}
    if typ=='Cavalry':
        # Stoneman is the Union's scouting specialist. All mounted units have
        # longer view than infantry; the two non-recon profiles can exert ZoC.
        recon=id=='stoneman'
        profile_patch.update(IsRecon=str(recon).lower(),Visibility=4 if recon else 3)
    if typ=='Artillery':profile_patch.update(Visibility=1)
    if typ=='Engineer':profile_patch.update(IsEngineers='true',NoCapture='true')
    rules.append({**row,**profile_patch,'Name':key,'Country':country,'MaxHP':hp,'SoftDamage':dmg,'MaxMP':mp,'MaxAmmo':ammo,'Range':2 if typ=='Artillery' else 1})
    if id in staged:
        due,ix,alt=staged[id];error=0
        assert cells[ix]['Owner']==side and cells[alt]['Owner']==side
        records.append(f'{key}|{country}|{due}|{ix}|{alt}')
    else:
        due=1
        at=projection(lon,lat)
        if id in worked_deployments:
            ix=worked_deployments[id]
            assert ix not in used and cells[ix].get('Owner')==side and cells[ix]['Works']
        else:
            candidates=[i for i,c in enumerate(cells) if c.get('Owner')==side and i not in used and
                        i not in worked_deployments.values() and c['Kind']!='River']
            ix=min(candidates,key=lambda i:math.dist(at,xy[i]))
        error=math.dist(at,xy[ix])
        if error>3400:raise ValueError(f'Formation outside its assembly area: {label} {error}')
        used.add(ix)
    deployed.append({'Name':key,'Pos':str(ix),'Side':side,'Type':typ,'Round':due,'Formation':parent,'AssemblyErrorM':round(error)})
    folder=art/'Graphics/Units'/old
    dest=mod/'Graphics/Units'/country/(key+'.png')
    if typ=='Engineer':
        engineer_art.counter(side).save(dest,optimize=True)
    elif typ!='HQ':
        shutil.copyfile(generic_art(folder,typ,country,row),dest)
    else:
        # No recycled portrait of a different commander. A unique neutral HQ
        # marker makes it clear this is command staff, not vetted portrait art.
        im=Image.new('RGBA',(256,256));d=ImageDraw.Draw(im); fill='#374f64' if side=='us' else '#665344'
        d.rounded_rectangle((26,28,230,228),radius=35,fill=fill,outline='#d0b581',width=7)
        initials=''.join(w[0] for w in label.split() if w.strip('.'))[:4]
        d.text((128,108),initials,font=fnt(62),anchor='mm',fill='#fcf0d1')
        d.text((128,182),'COMMAND',font=fnt(24),anchor='mm',fill='#e3c892')
        im.save(dest)
save_csv(mod/'CSV/Units.csv',uf,rules)
date='1864-05-07'
scenario={'Key':'Campaign Return Preview','Title':'The Gates of Georgia | Atlanta 1864','Description':'Atlanta decides the campaign at the deadline. Its capture alone does not end the game. Full theater, first-pass May 7 assembly areas. Dalton opens with four mapped sectors of the works at Rocky Face, Crow Valley and Dug Gap. Cheatham and Stevenson hold the northern line, with Hood’s guns on its eastern spur. Dug Gap begins unoccupied at division scale. Roswell Shallow Ford is a slow non-rail crossing; this scenario assumes passable water levels. Stoneman is the long-range scout; McCook and Wheeler can screen with stock Zone of Control. Use HarmonyCore for artillery sightlines: keep batteries where the ground gives them a clear view and let forward troops spot at range. Wood boundaries outside three documented battlefield anchors are a conservative modern proxy, not a historical vegetation survey. HarmonyCore lets infantry benefit from terrain cover against other infantry. No historical battle is forced. HarmonyCore enables the railhead depot rules and six conditional reinforcement arrivals and the final campaign report; without it those units stay off-board. Enable Manpower and Finite Manpower with HarmonyCore: replacements come from starting reserves and finite weekly receipts. Engineer details can repair or demolish the six standing bridges and the unbuilt Lay’s Ferry pontoon site through the stock bridge action. Supplied infantry can make lasting fieldworks at eight later campaign sectors by holding its prepared position. Use as a development preview, not a balanced release.',
    'Date':date,'Columns':base['width'],'Rows':base['height'],'Days':1,'Turns':135,'First':'us','Deadline':'Atlanta','Stores':{'us':72,'cs':48},'RailStart':chatt, 'RailEnd':rail_sequences['Macon & Western'][-1], 'RailBridges':[i for i,k in bridge_by_cell.items() if gates[k]['type']=='rail_bridge'],'Cells':cells,'Units':deployed}
def observation_screen(i,c):
    # Relief within a hex is a blocker only where the registered profile
    # is a crest. Woods add a second, lower screen. Roads through a gap are
    # not treated like the high spur next to them.
    is_crest=c['Kind']=='Hill'
    cover=c['Artwork'] in ('GOG Woodland','GOG Wooded Ridge','GOG Woodland Road',
       'GOG Works - Rocky Face')
    crest=min(45,round(c['ReliefM']/4)) if is_crest else 0
    return crest+(16 if cover else 0)
(source/'observation.txt').write_text(''.join(f"{c['HeightM']}|{observation_screen(i,c)}\n" for i,c in enumerate(cells)))
(source/'native-maps.json').write_text(json.dumps([scenario],separators=(',',':'))+'\n')
rail_edges={tuple(sorted((a,b))) for path in rail_sequences.values() for a,b in zip(path,path[1:])}
assert all((e not in wet or e in open_edges) and not set(e)&blocked for e in rail_edges)
(source/'arrivals.txt').write_text('\n'.join(records+[f'edge|{a}|{b}' for a,b in sorted(rail_edges)])+'\n',encoding='utf8')
heads={chatt:'GOG Union',base['places']['lovejoy']['cell']:'GOG Confederacy',stone:'GOG Confederacy'}
assert set(heads)<=set(places) and set(places)<=rails
rail_adjacency=defaultdict(set)
for a,b in rail_edges:rail_adjacency[a].add(b);rail_adjacency[b].add(a)
def country(i):return {'us':'GOG Union','cs':'GOG Confederacy'}.get(cells[i].get('Owner'))
def opening_fed(side):
    seen={i for i,name in heads.items() if name==side and country(i)==side};q=list(seen)
    while q:
        a=q.pop()
        for b in rail_adjacency[a]:
            if b not in seen and country(b)==side:
                seen.add(b);q.append(b)
    return seen
fed={side:opening_fed(side) for side in heads.values()}
entries=[]
for i in sorted(places):
    side=country(i); assert side
    receives=i in fed[side]
    entries.append(f'{i},{"U" if side=="GOG Union" else "C"},{6 if receives else 2},{int(receives)}')
scenario['SupplyLedgerOpening']='1|'+';'.join(entries)
assert base['places']['atlanta']['cell'] in fed['GOG Confederacy']
(source/'native-maps.json').write_text(json.dumps([scenario],separators=(',',':'))+'\n')
(source/'depots.txt').write_text('\n'.join(f'{i}|{p["name"]}|{heads.get(i,"")}' for i,p in sorted(places.items()))+'\n',encoding='utf8')
aims={k:base['places'][k]['cell'] for k in ('chattanooga','ringgold','dalton','resaca','cartersville','marietta',
 'east-point','jonesborough','decatur','atlanta')}
aims.update(snake=base['places']['snake-creek-gap']['cell'],stone=stone,
            dallas=base['places']['dallas']['cell'],kennesaw=base['places']['kennesaw']['cell'])
assert len(set(aims.values()))==14
assert all(cells[i]['Kind']!='River' or cells[i]['Bridge'] for i in aims.values())
(source/'ai-waypoints.txt').write_text('\n'.join(f'{k}|{i}' for k,i in aims.items())+'\n',encoding='utf8')
from collections import Counter
assert all(cells[i]['Artwork'] in ('GOG Woodland','GOG Wooded Ridge','GOG Woodland Road','GOG Works - Dug Gap') for i in period_cover), [
    (i,cells[i]['Artwork']) for i in period_cover]
report={'cells':n,'terrain_profiles':dict(sorted(Counter(c['Artwork'] for c in cells).items())),
 'opening_works':list(works.values()), 'engineer_details':engineers, 'ford_opening':ford, 'later_fieldwork_sites':future_works, 'period_cover_cells':dict((i,cells[i]['Artwork']) for i in period_cover), 'forest_threshold':72,'ai_waypoint_count':len(aims),'georgia_branch_cells':len(east_route),'georgia_branch_route':east_route,'depot_count':len(places),'rail_sources':heads,'opening_formations':len(used),'later_formations':len(records),'rome_branch_cells':len(route),'roads':len(roads-blocked),'rails':len(rails),'water':len(blocked),'bridge_tiles':bridge_by_cell,'blocked_conditional_crossings':[g['id'] for g in gates.values() if g['opening']!='intact' and g['id']!=ford['key']],
 'resaca_crossings':resaca, 'native_etowah_approach_adjustment':{'survey_cell':4456,'native_cell':4390}, 'bank_approximation_edges':[{'a':a,'b':b,'rivers':wet[a,b]} for a,b in sorted(uncovered)],
 'source_note':'Tile based approximation; uncovered edges are known differences from geographic bank control. See native README.'}
(source/'native-map-report.json').write_text(json.dumps(report,indent=2)+'\n')
print({k:v for k,v in report.items() if k!='bank_approximation_edges'})
print(f'{len(uncovered)} geographic river-edge restrictions not representable without splitting active routes or a custom movement rule.')




