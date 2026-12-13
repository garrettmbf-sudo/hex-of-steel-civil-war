from pathlib import Path
import urllib.request, urllib.parse, json, hashlib
ROOT=Path(__file__).resolve().parents[1]; OUT=ROOT/'reference'; OUT.mkdir(parents=True,exist_ok=True)
bbox='-88.553,34.922,-88.485,34.979'
url='https://elevation.nationalmap.gov/arcgis/rest/services/3DEPElevation/ImageServer/exportImage?'+urllib.parse.urlencode({'f':'json','bbox':bbox,'bboxSR':4326,'imageSR':4326,'size':'220,220','format':'tiff','pixelType':'F32','interpolation':'RSP_BilinearInterpolation','renderingRule':json.dumps({'rasterFunction':'None'})})
with urllib.request.urlopen(url,timeout=45) as r: meta=r.read()
(OUT/'elevation.json').write_bytes(meta)
with urllib.request.urlopen(json.loads(meta)['href'],timeout=45) as r: data=r.read()
(OUT/'elevation.tif').write_bytes(data)
(OUT/'elevation-provenance.json').write_text(json.dumps(dict(url=url,sha256=hashlib.sha256(data).hexdigest(),bytes=len(data),use='modern landform reference; not a surveyed 1862 surface'),indent=2))
print('Elevation downloaded',len(data))
