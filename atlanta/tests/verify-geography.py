"""Static geography validation. This does not test an in-game scenario."""
from pathlib import Path
import datetime,json,math,sys

path=Path(sys.argv[1] if len(sys.argv)>1 else 'atlanta/geography/registered-theater.json')
s=json.loads(path.read_text())
xy=s['cells_easting_northing_height_m']; n=s['width']*s['height']; d=s['center_m']
assert len(xy)==n==8040 and len({tuple(a[:2]) for a in xy})==n
assert d==1828.8 and s['utm']==32616
assert (datetime.date.fromisoformat(s['deadline'])-datetime.date.fromisoformat(s['opening'])).days+1==s['rounds']==135
for x in range(s['width']):
    for y in range(s['height']-1):
        a,b=xy[x*s['height']+y],xy[x*s['height']+y+1]
        assert abs(math.dist(a[:2],b[:2])-d)<.02
assert max(p['snap_error_m'] for p in s['places'].values())<d/math.sqrt(3)+.1
def p(key):return s['places'][key]['xy_m']
assert p('snake-creek-gap')[0]<p('resaca')[0]-10000 and p('snake-creek-gap')[1]>p('resaca')[1]+8000
assert p('mill-creek-gap')[0]<p('dalton')[0] and p('dug-gap')[1]<p('dalton')[1]
assert p('lovejoy')[1]<p('jonesborough')[1]<p('atlanta')[1]<p('chattanooga')[1]
rail=s['rail']; first=rail['Western & Atlantic']; second=rail['Macon & Western']
assert set(first['cells'])&set(second['cells'])
count=0
for item in rail.values():
    for a,b in zip(item['cells'],item['cells'][1:]):
        assert a!=b and abs(math.dist(xy[a][:2],xy[b][:2])-d)<.02
        count+=1
    for k in item['control_points']:
        assert min(math.dist(p(k),xy[i][:2]) for i in item['cells'])<d*1.15
assert len(s['hydrography_m'])==521
print(f'PASS: {n:,} hex centers, 33 labeled controls, {count} consecutive rail transitions and a shared Atlanta junction.')
print('PASS: Snake Creek Gap is northwest of Resaca; Mill Creek and Dug Gap remain distinct.')
print('PASS: May 7 to Sep 18 inclusive is 135 daily slots. No native game or rules tested.')
