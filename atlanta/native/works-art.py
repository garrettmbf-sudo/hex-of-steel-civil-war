"""Transparent works plates, laid into the native hex or over Painted Ground.
A stylized segment denotes a fortified sector, not a surveyed parapet trace.
"""
from PIL import Image, ImageDraw
from math import hypot
import random


def works_plate(row):
    size = 512
    im = Image.new('RGBA', (size, size))
    d = ImageDraw.Draw(im)
    # Native source image is rotated by the client's existing map renderer.
    pts = {
        'bend': [(175,118),(190,191),(212,250),(262,274),(295,346)],
        'straight': [(247,114),(245,176),(252,236),(248,298),(260,393)],
        'return': [(252,139),(234,186),(248,241),(221,280),(196,284),(187,322)],
    }[row['course']]
    rng = random.Random(row['cell'])
    stone = row['material'] == 'stone'
    def strip(dx,dy,colour,width):
        d.line([(x+dx,y+dy) for x,y in pts],fill=colour,width=width,joint='curve')
    strip(8,6,(39,29,20,150),30)
    strip(6,3,(54,40,27,220),26)
    strip(0,0,(102,91,70,255) if stone else (132,93,52,255),20)
    strip(-4,-2,(166,151,120,255) if stone else (179,137,87,255),8)
    for a,b in zip(pts,pts[1:]):
        ax,ay=a; bx,by=b
        length=hypot(bx-ax,by-ay)
        for j in range(6,int(length),9):
            u=j/length
            x,y=ax+u*(bx-ax)+rng.randint(-4,4),ay+u*(by-ay)+rng.randint(-4,4)
            w,h=rng.randint(2,6),rng.randint(2,4)
            colour=rng.choice([(195,174,137,220),(132,112,90,220),(83,71,59,255)] if stone else
                              [(192,153,99,240),(113,76,41,230),(154,110,61,218)])
            d.ellipse((x-w,y-h,x+w,y+h),fill=colour)
    return im


def ford_plate():
    """An old ford marked by a low, broken line of gravel and shallows."""
    im = Image.new('RGBA', (512, 512))
    d = ImageDraw.Draw(im)
    path = [(106,333),(170,305),(216,276),(265,253),(317,230),(373,195),(405,173)]
    d.line(path,fill=(119,156,152,145),width=65,joint='curve')
    d.line(path,fill=(173,172,124,205),width=28,joint='curve')
    rng=random.Random(5148)
    for a,b in zip(path,path[1:]):
        dx,dy=b[0]-a[0],b[1]-a[1]
        for t in range(2,20):
            x=round(a[0]+dx*t/20)+rng.randint(-10,10)
            y=round(a[1]+dy*t/20)+rng.randint(-8,8)
            w,h=rng.randint(2,5),rng.randint(1,3)
            d.ellipse((x-w,y-h,x+w,y+h),fill=rng.choice([(209,193,146,205),
                       (166,150,112,230),(107,100,75,210),(232,217,177,180)]))
    return im
