from pathlib import Path
import json, hashlib, urllib.request
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'research'; OUT.mkdir(parents=True,exist_ok=True)
sources={
 'coffeeville-usgs-1955.pdf':'https://prd-tnm.s3.amazonaws.com/StagedProducts/Maps/HistoricalTopo/PDF/MS/62500/MS_Coffeeville_336857_1955_62500_geo.pdf',
 'battle-account.html':'https://www.angelfire.com/ms2/grantshilohvicksburg/Chapters/3TheBattleOfCoffeeville.html',
 'coffeeville-usgs-2015.pdf':'https://prd-tnm.s3.amazonaws.com/StagedProducts/Maps/USTopo/PDF/MS/MS_Coffeeville_20150615_TM_geo.pdf',
}
products=OUT/'topo-products.json'
if products.exists():
 for item in json.loads(products.read_text()).get('items',[]):
  if item['title']=='USGS 1:62500-scale Quadrangle for Water Valley, MS 1954':
   sources['water-valley-usgs-1954.pdf']=item['downloadURL']; break
records=[]
for name,url in sources.items():
 p=OUT/name
 try:
  if not p.exists():
   with urllib.request.urlopen(url,timeout=45) as r: p.write_bytes(r.read())
  records.append(dict(file=name,url=url,bytes=p.stat().st_size,sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
  print(name,p.stat().st_size,flush=True)
 except Exception as e: records.append(dict(file=name,url=url,error=str(e))); print(name,str(e),flush=True)
(OUT/'downloads.json').write_text(json.dumps(records,indent=2))
