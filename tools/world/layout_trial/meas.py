import os
# how a place reads on the ground, the same measures on today's maps and the trials (0.5 m raster; "things" are not walls)
import json,math,numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import uniform_filter
D=os.environ['OUT'].rstrip('/')+'/'; K=2
print('place built% | open run, median m | biggest open circle m | share of 28x18 m views with <15% walls | walls off the grid %')
for n in ('market_now','market_new','rich_now','rich_new','shale_now','shale_new'):
    d=json.load(open(D+n+'.json')); W,H=d['W']*K,d['D']*K; im=Image.new('L',(W,H),0); g=ImageDraw.Draw(im); ang=0; tot=0
    for b in d['b']:
        c,s=math.cos(b['a']),math.sin(b['a']); g.polygon([((b['x']+c*i*b['w']/2-s*j*b['d']/2)*K,(b['z']+s*i*b['w']/2+c*j*b['d']/2)*K) for i,j in((-1,-1),(1,-1),(1,1),(-1,1))],fill=1)
        t=b['w']+b['d']; tot+=t; a=abs((b['a']+math.pi/4)%(math.pi/2)-math.pi/4); ang+=t*(a>math.radians(4))
    B=np.array(im)>0; r=np.random.default_rng(1); zs,xs=np.where(~B); pick=r.integers(0,len(xs),1500); run=[]
    for i in pick:
        for t in np.linspace(0,2*math.pi,12,endpoint=False):
            m=0; x,z=xs[i]+.5,zs[i]+.5
            while 0<=x<W and 0<=z<H and not B[int(z),int(x)] and m<60*K: x+=math.cos(t); z+=math.sin(t); m+=1
            run.append(m/K)
    from scipy.ndimage import distance_transform_edt as e
    P=np.pad(~B,1); circ=e(P).max()*2/K; f=uniform_filter(B.astype(float),(18*K,28*K),mode='constant')[9*K:-9*K,14*K:-14*K]
    print(f"{n:11s} {B.mean()*100:4.0f} | {np.median(run):5.1f} | {circ:5.1f} | {(f<.15).mean()*100:4.0f} | {ang/tot*100:4.0f}")
