"""Aggregate projected USGS Annual NLCD land cover into registered hexes.
Usage: sample-woodland.py registered-theater.json cover-utm16.tif output.json
Raster must cover the entire board and use nearest-neighbor classes.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from osgeo import gdal, osr

gdal.UseExceptions()
atlas = json.loads(Path(sys.argv[1]).read_text())
ds = gdal.Open(sys.argv[2])
srs = osr.SpatialReference()
srs.ImportFromEPSG(32616)
assert ds.GetSpatialRef().IsSame(srs), 'Cover raster must use UTM 16N'
x0, dx, sx, y0, sy, dy = ds.GetGeoTransform()
assert sx == sy == 0 and 0 < dx <= 90 and -90 <= dy < 0
band = ds.GetRasterBand(1)
classes = band.ReadAsArray()
s = atlas['center_m']
r = s / math.sqrt(3)
out = []
for x,y,_ in atlas['cells_easting_northing_height_m']:
    a,b = math.floor((x-r-x0)/dx), math.ceil((x+r-x0)/dx)
    c,d = math.floor((y+s/2-y0)/dy), math.ceil((y-s/2-y0)/dy)
    assert 0 <= a < b <= ds.RasterXSize and 0 <= c < d <= ds.RasterYSize, (x,y)
    px = abs(x0 + (np.arange(a,b)+.5)*dx-x)
    py = abs(y0 + (np.arange(c,d)+.5)*dy-y)[:,None]
    vals = classes[c:d,a:b][(py <= s/2) & (px + py/math.sqrt(3) <= r)]
    assert len(vals) >= 300 and np.all(vals>0), (x,y)
    out.append(round(100*np.isin(vals, (41,42,43)).mean()))
Path(sys.argv[3]).write_text(json.dumps({
    'source': 'USGS Annual NLCD 2023, Collection 1.1; Stanford-hosted GeoTIFF',
    'grid': 'EPSG:32616, 2,000 yards center-to-center',
    'samples': 'Whole-hex pixel centers, 60 m nearest-neighbor resample; forest classes 41, 42 and 43 only',
    'limitation': 'Present-day proxy, not 1864 vegetation; historically documented locations override where stated',
    'forest_percent':out
},separators=(',',':'))+'\n')
