from pathlib import Path
from PIL import Image
import sys,zipfile,hashlib
folder,z=map(Path,sys.argv[1:])
for file,size in (('Vicksburg Campaign Transport Atlas.jpg',(5292,3968)),
                  ('Vicksburg Campaign Transport Atlas SD.jpg',(2646,1984))):
    with Image.open(folder/file) as im:
        assert im.size==size
        k=im.width/2646
        for px,py in ((828,709.8921168),(810,678.7152016)):
            r,g,b=im.getpixel((round(px*k),round(py*k)))
            assert min(g,b)>r+15,(px,py,r,g,b)
with zipfile.ZipFile(z) as zip:
    assert zip.testzip() is None
    assert {n for n in zip.namelist() if not n.endswith('/')}=={
        'ANA-Vicksburg/Libraries/Ana.VicksAtlas.dll',
        'ANA-Vicksburg/Landscape/Vicksburg Campaign Transport Atlas.jpg',
        'ANA-Vicksburg/Landscape/Vicksburg Campaign Transport Atlas SD.jpg','READ ME.md'}
    for file in folder.glob('Vicksburg Campaign Transport Atlas*.jpg'):
        assert hashlib.sha256(file.read_bytes()).digest()==hashlib.sha256(zip.read('ANA-Vicksburg/Landscape/'+file.name)).digest()
print('HD and SD: dimensions and two period-bend water markers passed. ZIP CRCs, installed files and byte identity passed.')
