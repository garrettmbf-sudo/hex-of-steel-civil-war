"""Original procedural water and road layers, registered to native terrain."""
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import distance_transform_edt,map_coordinates
from geometry import water_mask


def water_surface(im,centers,top,water_material):
    width,height=im.size
    wet=water_mask((width,height+160),[(x,y-top+80) for x,y in centers],132)[80:80+height]
    shore=np.clip((6-distance_transform_edt(wet<.5))/6,0,1)*(1-wet)
    yy,xx=np.mgrid[top:top+height,:width].astype('float32')
    grain=np.stack([map_coordinates(water_material[:,:,i],(yy*.8,xx*.8),order=1,mode='reflect',prefilter=False) for i in range(3)],axis=-1)*.26
    ripple=1.7*np.sin(xx*.37+yy*.04)+1.1*np.sin(xx*.09-yy*.12)
    water=grain+np.array([79,123,132],dtype='float32')+ripple[...,None]
    pixels=np.asarray(im,dtype='float32')
    pixels+=(np.array([139,143,119])-pixels)*shore[...,None]*.65
    pixels+=(water-pixels)*wet[...,None]
    surface=Image.fromarray(np.uint8(pixels.clip(0,255)))
    return surface,wet,np.asarray(surface).copy()


def dry_roads(im,wet,paths,top):
    roads=Image.new('RGBA',im.size);draw=ImageDraw.Draw(roads)
    for path in paths:
        if min(p[1] for p in path)>top+im.height+20 or max(p[1] for p in path)<top-20:continue
        points=[(x,y-top) for x,y in path]
        for color,width in [('#857456',8),('#b79e74',6),('#ceb68b',3)]:
            draw.line(points,fill=color,width=width,joint='curve')
            for x,y in points:draw.ellipse((x-width/2,y-width/2,x+width/2,y+width/2),fill=color)
    alpha=np.asarray(roads.getchannel('A'),dtype='float32')*(1-wet)
    roads.putalpha(Image.fromarray(np.uint8(alpha)))
    return Image.alpha_composite(im.convert('RGBA'),roads).convert('RGB')


def restore_water(im,water,wet):
    # A deck comes from its state-specific plate, never a permanent painted road.
    pixels=np.asarray(im,dtype='float32')
    return Image.fromarray(np.uint8((pixels*(1-wet[...,None])+water*wet[...,None]).clip(0,255)))
