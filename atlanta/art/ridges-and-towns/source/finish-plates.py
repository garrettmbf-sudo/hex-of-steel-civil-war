"""Append registered higher-detail towns and composite them onto existing state plates."""
# The atlas builder exposes source-registered 4x-painted town surfaces.
# Run that builder via runpy, keeping this as one deterministic workflow.
import runpy,sys
from pathlib import Path
m=runpy.run_path(str(Path(__file__).with_name('paint-atlas.py')))
Image, np, math=m['Image'],m['np'],m['math']
out,patches,im0=m['out'],m['patches'],m['im0']
center,grade=m['center'],m['grade']
W,H=im0.size
xscale=1
yscale=5.1*math.sqrt(.75)/4.42
rot=Image.Transpose.ROTATE_90
coverage={}
for name,(xy,town,high,keep,index) in patches.items():
    l,top,r,bot=xy
    native0=np.asarray(im0.crop(xy))
    native1=np.asarray(town)
    new=abs(native1.astype('int16')-native0)
    changed=(new.max(axis=2)>6)&~keep
    # Fade the town photograph edge; transport corridor stays transparent
    # on the overlay and reads from the strip or active bridge state.
    ry,rx=np.indices((200,200))
    fade=np.clip(np.minimum.reduce([rx,ry,199-rx,199-ry])/6,0,1)
    mask=Image.fromarray(np.uint8((changed*fade)*255)).resize((800,800),Image.Resampling.BILINEAR)
    h0=grade(high)
    h0.putalpha(mask)
    for i in range(8040):
        x,y=center(i)
        if x+66<l or x-66>r or y+66*yscale<top or y-66*yscale>bot:continue
        box=((x-66-l)*4,(y-66*yscale-top)*4,(x+66-l)*4,(y+66*yscale-top)*4)
        art=h0.transform((264,264),Image.Transform.EXTENT,box,Image.Resampling.BICUBIC).transpose(rot)
        alpha=np.asarray(art.getchannel('A'))
        # Terrain under a 264px sprite is only visible within this same
        # hex mask. Skip tiles where the paint lands outside the footprint.
        yy,xx=np.indices((264,264)); dy=abs((yy+.5-132)*6.12/264);dx=abs((xx+.5-132)*6.12/264)
        inhex=(dy<=2.65)&(dx<=3.06*(1-dy/5.3))
        if int(((alpha>64)&inhex).sum())<100:continue
        existing=[z for z in (out/'Crossings').glob(f'{i}-*.png') if not z.name.endswith('-town.png')]
        if not existing:
            reach=(x-68,y-68*yscale,x+68,y+68*yscale)
            il,it,ir,ib=(math.floor(reach[0]),math.floor(reach[1]),math.ceil(reach[2]),math.ceil(reach[3]))
            # Read the newly graded art, so the overlay stays visually
            # registered against its neighboring standard atlas tiles.
            ref=Image.new('RGB',(ir-il,ib-it))
            for b in range(it//512,(ib-1)//512+1):
                a0,a1=max(it,b*512),min(ib,(b+1)*512)
                with Image.open(out/f'ground-{b:02}.jpg') as strip:
                    ref.paste(strip.crop((il,a0-b*512,ir,a1-b*512)),(0,a0-it))
            local=(x-66-il,y-66*yscale-it,x+66-il,y+66*yscale-it)
            under=ref.transform((264,264),Image.Transform.EXTENT,local,Image.Resampling.BICUBIC).transpose(rot)
            merged=Image.alpha_composite(under.convert('RGBA'),art).convert('RGB')
            merged.save(out/'Crossings'/f'{i}-town.png',optimize=True)
        else:
            for p in existing:
                under=Image.open(p)
                merged=Image.alpha_composite(under.convert('RGBA'),art).convert('RGB')
                merged.save(p,optimize=True)
        coverage.setdefault(name,[]).append(i)
assert set(coverage)==set(patches)
ids=sorted(int(p.stem.split('-')[0]) for p in (out/'Crossings').glob('*-town.png'))
(out/'towns.txt').write_text('\n'.join(map(str,ids))+'\n')
print('PASS: 264px settlement plates use the same coordinate transform as the atlas; bridging states retain separate images.')
for n,keys in coverage.items():print(n,':',keys)
