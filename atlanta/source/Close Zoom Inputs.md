# Higher-resolution elevation inputs

USGS 3DEP ImageServer `https://elevation.nationalmap.gov/arcgis/rest/services/3DEPElevation/ImageServer/exportImage`. TIFFs are government data, separate from the authored art. Each request uses `format=tiff&pixelType=F32&interpolation=RSP_BilinearInterpolation&f=image`.

| Path | Parameters |
|---|---|
| `detail/north.tif` | `bbox=656271.9342407754,3812380.967128317,705774.8868748673,3861883.9217624087&bboxSR=32616&imageSR=32616&size=1600,1600` |
| `detail/mid.tif` | `bbox=-85.00,34.035,-84.60,34.275&bboxSR=4326&imageSR=4326&size=1550,1400` |
| `detail/south.tif` | `bbox=-84.72,33.69,-84.25,34.03&bboxSR=4326&imageSR=4326&size=1550,1400` |

The north georeference above is recovered from the previously downloaded Resaca survey GeoTIFF. The service is live and may refresh inputs or encode differently. Published proof source checksums:

```
8308280995fdd28ddd7a239a23dcb02c3e9eeaceca780622ecedcecdf24214c3  detail/north.tif
190a7b2b36accb8406ed9c68831101a12ff3ff5ae9384b72da73612ba375c525  detail/mid.tif
a20ec149ed7b27d1fa82fff18eeecfd21dd2801ef833e7253835a2ae107e2f59  detail/south.tif
```

Acworth (1909) and Cartersville (1890) georeferenced USGS PDFs are linked in the corridor source records. The historic rail exception was digitized from those sheets as ground coordinates; the digitized control points are included. Modern lake-surface elevations were NOT replaced with a speculative pre-dam terrain model.
