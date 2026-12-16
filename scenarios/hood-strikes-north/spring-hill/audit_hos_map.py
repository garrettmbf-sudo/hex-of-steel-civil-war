"""Export native HoS terrain/objectives as inert records; never execute save types.

Requires the accompanying nrbf.py from this project's existing inert reader.
Does not change a save, run Unity, infer historical positions, or prove movement.
"""
from pathlib import Path
import argparse, collections, csv, hashlib, json, re, zlib
from nrbf import Document

def read_document(path):
    data=path.read_bytes()
    if len(data)>64*1024*1024:
        raise ValueError('Input exceeds the 64 MiB audit limit')
    if data[:5]==b'\x00\x01\x00\x00\x00':
        return Document(data),data,'raw NRBF'
    inflater=zlib.decompressobj(-15)
    decoded=inflater.decompress(data,256*1024*1024+1)
    if len(decoded)>256*1024*1024 or not inflater.eof or inflater.unused_data or inflater.unconsumed_tail:
        raise ValueError('Unsupported/truncated/oversized raw-deflate input')
    return Document(decoded),data,'raw-deflate NRBF'

def audit(save,definitions=None):
    doc,raw,encoding=read_document(save)
    def fields(value):
        obj=doc.deref(value)
        if not isinstance(obj,dict) or 'fields' not in obj:
            raise ValueError('Expected an inert class record')
        return {doc.clean(k):doc.deref(v) for k,v in obj['fields'].items()}
    maps=[o for o in doc.objects.values() if isinstance(o,dict) and o.get('class')=='Map']
    if len(maps)!=1:
        raise ValueError('Expected exactly one Map record')
    map_data=fields(maps[0]);columns,rows=map_data['SizeX'],map_data['SizeY']
    tiles=map_data['TilesTable']
    if columns<1 or rows<1 or len(tiles)!=columns*rows:
        raise ValueError('Map dimensions do not match TilesTable')
    wanted=('Name','Type','FilterType','Season','MPCost','DamageModificator','CityName','IsVictoryPoint','PrimaryObjective','SecondaryObjective','IsReinforcementTile','OwnerName','OriginalCountryOwner','Bridge','IsBridgeDestroyed','Railroad','Capturable')
    cells=[]
    for i,ref in enumerate(tiles):
        if doc.deref(ref) is None:
            raise ValueError('Null native tile at '+str(i)+'; inspect this format before extending the reader')
        values=fields(ref)
        cells.append({'id':i,'native_x':i//rows,'native_y':i%rows,**{k:values.get(k) for k in wanted}})
    objectives=[c for c in cells if c['IsVictoryPoint']]
    labels=collections.Counter(c['CityName'] for c in objectives if c['CityName'])
    checks={
        'blankObjectiveNames':[c['id'] for c in objectives if not (c['CityName'] or '').strip()],
        'genericObjectiveNames':[c['id'] for c in objectives if re.match(r'^Objective\s+\d+',c['CityName'] or '',re.I)],
        'duplicateObjectiveLabels':{name:count for name,count in labels.items() if count>1},
        'waterTypeObjectives':[c['id'] for c in objectives if c['Type'] in ('River','Sea') and not c['Bridge']],
    }
    mismatches=[]
    if definitions:
        with definitions.open(encoding='utf-8-sig',newline='') as f:
            profiles={}
            for row in csv.DictReader(f):
                key=(row['Name'],row['Season'])
                if key in profiles:raise ValueError('Duplicate terrain profile '+str(key))
                profiles[key]=row
        for cell in cells:
            profile=profiles.get((cell['Name'],cell['Season']))
            if profile is None:
                mismatches.append({'id':cell['id'],'field':'Name/Season','native':cell['Name'],'profile':'missing from supplied CSV'})
                continue
            for key in ('Type','FilterType','MPCost','DamageModificator','Bridge','Railroad','Capturable'):
                if key not in profile or cell[key] is None:continue
                expected=profile[key].strip();actual=str(cell[key])
                equal=actual.lower()==expected.lower() if key in ('Bridge','Railroad','Capturable') else actual==expected
                if not equal:
                    mismatches.append({'id':cell['id'],'field':key,'native':actual,'profile':expected})
    report={'schema':1,'scenario':map_data.get('ScenarioName'),'inputSHA256':hashlib.sha256(raw).hexdigest(),
        'encoding':encoding,'columns':columns,'rows':rows,'cells':len(cells),'objectives':len(objectives),
        'types':dict(collections.Counter(c['Type'] for c in cells)),
        'bridgeCells':sum(bool(c['Bridge']) for c in cells),'railCells':sum(bool(c['Railroad']) for c in cells),
        'reviewFlags':checks,'profileMismatchCount':len(mismatches),
        'limits':'Coordinates are native TilesTable indices, not source-map pixels. Profile differences and flags require review; no pathfinding, UI, AI, supply or historical placement acceptance is implied.'}
    if hashlib.sha256(save.read_bytes()).hexdigest()!=report['inputSHA256']:
        raise RuntimeError('Input changed during audit')
    return report,cells,objectives,mismatches

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('save',type=Path);p.add_argument('--tiles-csv',type=Path);p.add_argument('--out',type=Path,required=True)
    args=p.parse_args();report,cells,objectives,mismatches=audit(args.save,args.tiles_csv)
    out=args.out.resolve();source=args.save.resolve()
    names=('audit.json','terrain.csv','objectives.csv','profile-differences.csv')
    if any(out/name==source or args.tiles_csv and out/name==args.tiles_csv.resolve() for name in names):
        raise ValueError('Audit outputs must not replace source inputs')
    out.mkdir(parents=True,exist_ok=True)
    (out/'audit.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf-8')
    for name,data in [('terrain.csv',cells),('objectives.csv',objectives),('profile-differences.csv',mismatches)]:
        fields=list(data[0]) if data else ['id']
        with (out/name).open('w',encoding='utf-8-sig',newline='') as f:
            writer=csv.DictWriter(f,fieldnames=fields);writer.writeheader();writer.writerows(data)
    print(json.dumps(report,indent=2,ensure_ascii=True))

if __name__=='__main__':main()
