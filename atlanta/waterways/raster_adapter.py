"""Small rasterio equivalent of the GDAL calls in the authored terrain scripts."""
import numpy as np
import rasterio
from rasterio.warp import reproject,Resampling
from rasterio.transform import from_bounds

class _Array:
    def __init__(self,value):self.value=value
    def ReadAsArray(self):return self.value

class gdal:
    @staticmethod
    def UseExceptions():pass
    @staticmethod
    def Open(path):return rasterio.open(path)
    @staticmethod
    def Warp(destination,source,**kw):
        owned=isinstance(source,(str,bytes))
        f=rasterio.open(source) if owned else source
        try:
            width,height=kw['width'],kw['height']
            out=np.full((height,width),kw.get('dstNodata',-9999),dtype='float32')
            reproject(rasterio.band(f,1),out,src_transform=f.transform,src_crs=f.crs,
                      src_nodata=f.nodata,dst_transform=from_bounds(*kw['outputBounds'],width,height),
                      dst_crs=kw['dstSRS'],dst_nodata=kw.get('dstNodata',-9999),
                      resampling=Resampling.bilinear,num_threads=4)
            return _Array(out)
        finally:
            if owned:f.close()
