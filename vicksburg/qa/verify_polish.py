"""Read native saves as inert NRBF records and compare the corrected release."""
from pathlib import Path
from collections import deque
import argparse,copy,csv,datetime,hashlib,json,sys,zlib

def audit(mod,source,reader_dir,output):
    sys.path.insert(0,str(reader_dir));from nrbf import Document
    original=json.loads(source.read_text(encoding='utf-8-sig'))
    modified=copy.deepcopy(original);records={};changes=[]
    expected_cells={}
    for stage in modified:
        cells=stage['Cells'];byid={c['id']:c for c in cells};units={u['Name']:u for u in stage['Units']}
        for side in ['Confederate','Union']:
            title='ANA - Vicksburg 1863 - '+stage['Key']+' - '+side
            path=mod/'Maps'/(title+'.sav');doc=Document(zlib.decompress(path.read_bytes(),-15))
            def field(obj,name,default=None):
                obj=doc.deref(obj)
                if obj is None:return default
                for k,v in obj['fields'].items():
                    if doc.clean(k)==name:return doc.deref(v)
                return default
            def sequence(obj):
                obj=doc.deref(obj)
                if isinstance(obj,list):return [doc.deref(x) for x in obj]
                items=field(obj,'_items',[]);size=field(obj,'_size',len(items))
                return [doc.deref(x) for x in items[:size]]
            game=doc.deref(doc.root);board=field(game,'map')
            assert field(board,'ScenarioName')==title
            assert (field(board,'SizeX'),field(board,'SizeY'))==(stage['Columns'],stage['Rows'])
            assert field(board,'NumberOfDaysThatGoesByPerTurn')==stage['Days']
            assert field(board,'NumberOfTurnsToWin')==stage['Turns']
            people=sequence(field(game,'listOfPlayers'))
            humans=[p for p in people if not field(p,'IsComputer')]
            assert len(humans)==1 and field(humans[0],'Country')==('ANA Confederacy' if side=='Confederate' else 'ANA Union')
            grid=field(board,'TilesTable');seen={};positions={};delta=[]
            for cell in cells:
                tile=doc.deref(grid[cell['X']*stage['Rows']+cell['Y']]);name=field(tile,'Name')
                assert field(tile,'CityName','') in ('',cell.get('Label'))
                assert bool(field(tile,'Bridge'))==cell['Bridge'] and bool(field(tile,'Railroad'))==cell['Rail']
                if name!=cell['Artwork']:
                    assert stage['Key']=='Campaign' and not any(cell.get(k) for k in ['Road','Rail','Bridge','Works','Label'])
                    wet=name=='ANA Vicks Water' or name.startswith('ANA Vicks River ')
                    delta.append({'id':cell['id'],'old':cell['Artwork'],'new':name,'toWater':wet})
                    if side=='Confederate':
                        cell['Artwork']=name;cell['Kind']='River' if wet else 'Bottom' if ' Bottom ' in name else 'Plain'
                        owner=field(tile,'OwnerName');cell['Owner']='us' if owner=='Army of the Tennessee' else 'cs' if owner=='Department of Mississippi' else None
                unit=field(tile,'GroundUnit')
                if unit:
                    uname=field(unit,'Name');ident=field(unit,'ID');assert uname in units and uname not in seen
                    assert units[uname]['Round']==1 and 0<field(unit,'CurrHP')<=field(unit,'MaxHP')
                    assert field(unit,'Country')==('ANA Union' if units[uname]['Side']=='us' else 'ANA Confederacy')
                    positions[uname]=cell['id'];seen[uname]=ident
            if stage['Key']=='Campaign':
                if side=='Confederate':
                    assert sum(d['toWater'] for d in delta)==17 and sum(not d['toWater'] for d in delta)==8
                    changes=delta
                else:assert not delta
            else:assert not delta
            for uname,pos in positions.items():
                if units[uname]['Pos']!=pos:
                    assert stage['Key']=='Campaign' and uname=='ANA Vaughn Brigade [op-vaughn]' and units[uname]['Pos']=='11:22' and pos=='13:21'
                    units[uname]['Pos']=pos
            arrivals=sequence(field(board,'Events'))
            for event in arrivals:
                actions=sequence(field(event,'EventActions'));assert len(actions)==1
                action=actions[0];unit=field(action,'Unit');uname=field(unit,'Name')
                assert uname in units and uname not in seen and field(event,'ExecutionsLeft')==1
                assert field(event,'CheckTurnCount')==units[uname]['Round']
                cell=byid[units[uname]['Pos']]
                assert (field(action,'PosX'),field(action,'PosY'))==(cell['X'],cell['Y'])
                assert cell['Kind']!='River' or cell['Bridge']
                seen[uname]=field(unit,'ID')
            assert set(seen)==set(units) and len(set(seen.values()))==len(seen)
            held=field(board,'listOfVPThatNeedsToBeHeld');pairs=field(held,'KeyValuePairs',[])
            assert len(pairs)==1 and field(field(doc.deref(pairs[0]),'key'),'CityName')==stage['Deadline']
            if stage['Key']=='Campaign':
                for x,y in [(22,22),(21,22)]:
                    name=field(doc.deref(grid[x*73+y]),'Name');assert name=='ANA Vicks Water' or name.startswith('ANA Vicks River ')
            records[title]={'cells':len(cells),'openingUnits':len(positions),'arrivals':len(arrivals),'turns':stage['Turns'],'daysPerTurn':stage['Days'],'sha256':hashlib.sha256(path.read_bytes()).hexdigest()}
        coords={(c['q'],c['r']):c for c in cells};labels={c['Label']:c for c in cells if c.get('Label')}
        def neighbors(cell):
            for dq,dr in [(1,0),(1,-1),(0,-1),(-1,0),(-1,1),(0,1)]:
                n=coords.get((cell['q']+dq,cell['r']+dr))
                if n:yield n
        def reach(start,allowed):
            found={start['id']};queue=deque([start])
            while queue:
                for nxt in neighbors(queue.popleft()):
                    if nxt['id'] not in found and allowed(nxt):found.add(nxt['id']);queue.append(nxt)
            return found
        land=lambda c:c['Kind']!='River' or c['Bridge']
        for kind,edges in stage['RouteEdges'].items():
            for a,b in edges:assert byid[b] in list(neighbors(byid[a])) and land(byid[a]) and land(byid[b])
        if stage['Key']=='Campaign':
            connected=reach(labels['Bruinsburg'],land)
            assert all(labels[n]['id'] in connected for n in ['Port Gibson','Raymond','Jackson','Champion Hill','Vicksburg'])
            assert labels['Hard Times']['id'] not in connected
            assert labels['Jackson']['id'] not in reach(labels['Vicksburg'],lambda c:c['Kind']!='River')
            assert all(labels[n]['id'] in reach(labels['Vicksburg'],lambda c:c['Rail'] and land(c)) for n in ['Canton','Jackson','Edwards','Big Black Railroad Bridge'])
        else:assert sum(bool(c.get('MajorWork')) for c in cells)==9
    for row in csv.DictReader((mod/'CSV/Units.csv').open(encoding='utf-8-sig')):
        assert (mod/'Graphics/Units'/row['Country']/(row['Name']+'.png')).is_file()
        for kind in ['Movement','Attack']:assert (mod/'Sounds'/kind/(row[kind+'Sound']+'.wav')).is_file()
    for row in csv.DictReader((mod/'CSV/Tiles.csv').open(encoding='utf-8-sig')):assert (mod/'Graphics/Tiles/Summer'/(row['Name']+'.png')).is_file()
    output.mkdir(parents=True,exist_ok=True)
    (output/'native-maps.json').write_text(json.dumps(modified,separators=(',',':')),encoding='utf-8')
    report={'maps':records,'campaignTerrainChanges':changes,'nativeAndArtMarkers':True,'topology':'Landing objectives reachable; Mississippi blocks direct crossing; Big Black needs a registered bridge; rail network connected.','assets':'All declared terrain, counters and movement/attack sounds exist.'}
    (output/'native-audit.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print(json.dumps(report,indent=2))

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('mod',type=Path);p.add_argument('source',type=Path);p.add_argument('reader_dir',type=Path);p.add_argument('output',type=Path);a=p.parse_args();audit(a.mod,a.source,a.reader_dir,a.output)
