"""Compact edge antialiasing to fit the Library quota; keep all visible RGB."""
from pathlib import Path
from PIL import Image
import numpy as np
from collections import Counter
from io import BytesIO
import sys
M=Path('Package/Hood-Strikes-North-Columbia/Graphics/Tiles/Summer')
def compact(path,step):
    original=path.read_bytes()
    i=Image.open(BytesIO(original)).convert('RGBA')
    a=np.array(i)
    alpha=a[:,:,3]
    new=alpha.copy()
    edge=(alpha>0)&(alpha<255)
    new[edge]=((alpha[edge].astype('uint16')+step//2)//step*step).clip(1,254)
    a[alpha==0,:3]=0
    a[:,:,3]=new
    colors, idx=np.unique(a.reshape(-1,4).view('<u4').ravel(),return_inverse=True)
    if len(colors)>256:return original,0,0
    palette=colors.view('uint8').reshape(-1,4)
    out=Image.fromarray(idx.reshape(a.shape[:2]).astype('uint8'),'P')
    out.putpalette(palette[:,:3].ravel().tolist())
    b=BytesIO()
    out.save(b,format='PNG',transparency=palette[:,3].tobytes(),optimize=True,bits=8 if len(colors)>16 else 4)
    blob=b.getvalue()
    if len(blob)>=len(original):return original,0,0
    check=np.array(Image.open(BytesIO(blob)).convert('RGBA'))
    src=np.array(i)
    assert np.array_equal(src[:,:,3]>0,check[:,:,3]>0) and np.array_equal(src[:,:,3]==255,check[:,:,3]==255)
    assert np.array_equal(src[src[:,:,3]>0,:3],check[src[:,:,3]>0,:3])
    delta=np.abs(check[:,:,3].astype('int16')-src[:,:,3])
    assert delta.max()<=step//2
    return blob,int(delta.max()),len(original)-len(blob)

if __name__=='__main__':
    p=sorted(M.glob('HSN *.png'))
    assert len(p)==2540
    if '--sample' in sys.argv:
        import random
        sample=random.Random(571).sample(p,120)
        for step in (4,6,8,12,16):
            results=[compact(f,step) for f in sample]
            print(step,sum(t[2] for t in results),round(sum(t[2] for t in results)/len(sample)*len(p)),flush=True)
    else:
        step=int(sys.argv[1]); total=changed=worst=0
        for f in p:
            data,d,save=compact(f,step)
            if save:f.write_bytes(data); total+=save; changed+=1; worst=max(worst,d)
        print(f'PASS {changed} compacted terrain tiles; {total} bytes saved; visible RGB, occupied shape and solid centers exact; max edge alpha change {worst}/255.')
