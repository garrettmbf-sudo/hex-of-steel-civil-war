"""Operational-scale settlement ink and visually enhanced period-river relief.
No game-state or movement edits. Urban footprints are interpretive map symbols.
"""
import math
import random

# (long axis, cross axis, rotation in screen degrees, target roof count, role)
TOWNS = {
    'Vicksburg': (25, 18, -71, 50, 'port'),
    'Jackson': (23, 19, -10, 47, 'capital'),
    'Port Gibson': (12, 8, -30, 14, 'county'),
    'Raymond': (10, 8, 10, 12, 'county'),
    'Canton': (12, 7, -68, 14, 'rail'),
    'Clinton': (9, 6, 10, 10, 'rail'),
    'Edwards': (8, 5, 3, 8, 'rail'),
    'Bolton': (6, 4, 3, 6, 'rail'),
    'Bovina': (6, 4, 5, 5, 'rail'),
    'Grand Gulf': (9, 5, -66, 8, 'port'),
    'Warrenton': (7, 4, -70, 6, 'port'),
    'Milliken’s Bend': (8, 4, -57, 5, 'landing'),
    'Hard Times': (6, 4, -55, 4, 'landing'),
    'Bruinsburg': (6, 4, -61, 4, 'landing'),
}
PALETTES = {
    'port': ('#926348','#a87354','#795847','#b8946c','#596462'),
    'capital': ('#91594d','#986951','#b08861','#7b5a51','#646965'),
    'county': ('#8c654d','#a78260','#957854','#747264'),
    'rail': ('#805e4e','#aa8765','#937959','#786b57'),
    'landing': ('#92765b','#a08d68','#7e755f'),
}

def paint_towns(cells, pt, d, stroke, net, water, relief, k):
    result = {}
    for c in sorted(cells, key=lambda a:a.get('Label','')):
        name=c.get('Label')
        if name not in TOWNS:
            continue
        x,y=pt(c)
        a,b,ang,count,role=TOWNS[name]
        t=math.radians(ang)
        ux,uy=math.cos(t),math.sin(t)
        def rot(i,j):return (x+i*ux-j*uy,y+i*uy+j*ux)
        def dry(u,v):
            i,j=round(u*k),round(v*k)
            return 0<=j<water.shape[0] and 0<=i<water.shape[1] and water[j,i]==0
        def clear(points,margin):
            return all(dry(u,v) and net.query((u,v))[0]>margin for u,v in points)
        g=random.Random(1863+sum(map(ord,name)))
        def box(i,j,w,h):
            return [rot(i-w,j-h),rot(i+w,j-h),rot(i+w,j+h),rot(i-w,j+h)]
        # Compact street blocks, not identical scatters. Keep grounds and
        # full roof/shadow footprints clear of the existing routes and water.
        if role!='landing':
            for i in range(-int(a)+3,int(a)-1,6):
                for j in range(-int(b)+2,int(b),5):
                    p=box(i,j,2.7,2.0)
                    if (i/a)**2+(j/b)**2<.86 and clear(p+[rot(i,j)],3):
                        d.polygon(p,fill=(206,183,139,114))
        placed=[]
        for z in range(count*75):
            if z<36:
                i,j=g.choice((-1,1))*(4.5+g.random()*3),g.uniform(-5,5)
            else:
                i,j=g.uniform(-a,a),g.uniform(-b,b)
            if (i/a)**2+(j/b)**2>1:continue
            u,v=rot(i,j)
            if any(math.dist((u,v),p)<(3.1 if not placed else 2.9) for p in placed):continue
            civic=not placed and role in ('capital','county')
            w,h=(2.8,1.8) if civic else (g.uniform(1.05,1.85),g.uniform(.7,1.13))
            roof=box(i,j,w,h); mid=[rot(i-w,j),rot(i+w,j)]
            shadow=[(p+.9,q+1.15) for p,q in roof]
            if not clear(roof+mid+shadow+[(u,v)],3.0):continue
            if abs(relief[round(v*k),round(u*k)])>2.9 and role=='port':continue
            d.polygon(shadow,fill=(49,37,29,127))
            colors=PALETTES[role]
            d.polygon(roof,fill=g.choice(colors[:3]))
            d.polygon([mid[0],mid[1],roof[2],roof[3]],fill=g.choice(colors[2:]))
            stroke(mid,(233,212,163,172),1)
            if civic:
                d.ellipse((u-.75,v-1.8,u+.8,v-.1),fill='#e1c89e')
            placed.append((u,v))
            if len(placed)==count:break
        result[name]=len(placed)
    return result
