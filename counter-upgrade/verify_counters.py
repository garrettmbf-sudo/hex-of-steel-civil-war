import csv, hashlib, json
from pathlib import Path
from PIL import Image
from build_counters import ROOT, SOURCE, OUT, roster, identity

rows, placed, portraits=roster()
m=json.loads((OUT/'counter-manifest.json').read_text(encoding='utf-8'))
expected={(r['Country'],r['Name']) for r in rows}
actual={(p.parent.name,p.stem) for p in (OUT/'A-Nation-Asunder/Graphics/Units').rglob('*.png')}
assert len(actual)==111 and actual==expected
fonts=[]
for r in rows:
    k=r['Country']+'/'+r['Name'];rec=m[k];path=OUT/rec['png']
    assert hashlib.sha256(path.read_bytes()).hexdigest()==rec['sha256']
    with Image.open(path) as source:
        assert source.mode in ('RGBA','P') and source.size==(1024,1024)
        im=source.convert('RGBA')
        assert im.getchannel('A').getextrema()==(0,255)
        box=im.getchannel('A').getbbox()
        assert 75<=box[0]<=90 and 180<=box[1]<=195 and 930<=box[2]<=950 and 840<=box[3]<=855,box
    t=rec['typography'];assert t['name']['fontPixels512']>=29 and t['role']['fontPixels512']>=26 and t['detail']['fontPixels512']>=19
    assert t['name']['width']<=370 and t['role']['width']<=365 and t['detail']['width']<=368
    fonts.append(t['name']['fontPixels512'])
    if r['Name'] in portraits:
        provenance=rec['provenance'];assert provenance['portrait']==portraits[r['Name']]['name']
        cutout=SOURCE/'Portraits'/provenance['cutout']
        source_hashes=json.loads((SOURCE/'Portraits/SHA256.json').read_text())
        assert hashlib.sha256(cutout.read_bytes()).hexdigest()==source_hashes[provenance['cutout']]
    if not rec['named']: assert 'GENERIC' in rec['sub']
for a,b in [('baird-2','reynolds-2'),('negley-1','vancleve-1')]:
    pair=[next(x for x in m.values() if x['id']==key)['main'] for key in (a,b)]
    assert pair[0]!=pair[1]
assert next(x for x in m.values() if x['id']=='gists-1')['main']=='COLQUITT'
payload=list((OUT/'A-Nation-Asunder').rglob('*'))
assert all(p.suffix=='.png' for p in payload if p.is_file()),'Gameplay files entered the art overlay'
result={'counterFiles':len(actual),'namedColorPortraits':len(portraits),'minimumNameFontPixels512':min(fonts),
        'minimumRoleFontPixels512':min(x['typography']['role']['fontPixels512'] for x in m.values()),
        'portraitSourceHashesVerified':True,'nativeKeysUnchanged':True,'allLabelsFit':True,
        'gameplayFilesIncluded':False,'liveClientVerification':'Not performed for this counter upgrade.'}
(OUT/'verification.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
