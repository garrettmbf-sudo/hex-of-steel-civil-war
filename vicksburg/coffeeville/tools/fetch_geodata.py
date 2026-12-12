from pathlib import Path
import urllib.request, urllib.parse, json, hashlib
ROOT=Path(__file__).resolve().parents[1]; OUT=ROOT/'research'; OUT.mkdir(parents=True,exist_ok=True)
bbox='-89.70,33.965,-89.63,34.025'
jobs={
 'elevation-service.json':('https://elevation.nationalmap.gov/arcgis/rest/services/3DEPElevation/ImageServer',{'f':'json'}),
 'elevation.json':('https://elevation.nationalmap.gov/arcgis/rest/services/3DEPElevation/ImageServer/exportImage',{'f':'json','bbox':bbox,'bboxSR':4326,'imageSR':4326,'size':'160,160','format':'tiff','pixelType':'F32','noDataInterpretation':'esriNoDataMatchAny','interpolation':'+RSP_BilinearInterpolation','renderingRule':json.dumps({'rasterFunction':'None'})}),
 'topo-products.json':('https://tnmaccess.nationalmap.gov/api/v1/products',{'bbox':bbox,'datasets':'Historical Topographic Maps','max':30}),
 'hydro-service.json':('https://hydro.nationalmap.gov/arcgis/rest/services/nhd/MapServer',{'f':'json'}),
 'streams.json':('https://hydro.nationalmap.gov/arcgis/rest/services/nhd/MapServer/6/query',{'f':'json','geometry':bbox,'geometryType':'esriGeometryEnvelope','inSR':4326,'outSR':4326,'spatialRel':'esriSpatialRelIntersects','outFields':'GNIS_Name,FType,FCode','returnGeometry':'true','where':'1=1'}),
}
for name,(url,params) in jobs.items():
 try:
  full=url+'?'+urllib.parse.urlencode(params)
  with urllib.request.urlopen(full,timeout=40) as r: data=r.read()
  (OUT/name).write_bytes(data); print(name,len(data),flush=True)
  obj=json.loads(data)
  if name=='elevation.json' and obj.get('href'):
   with urllib.request.urlopen(obj['href'],timeout=40) as r: elev=r.read()
   (OUT/'elevation.tif').write_bytes(elev); print('elevation.tif',len(elev),flush=True)
 except Exception as e: print(name,str(e),flush=True)
