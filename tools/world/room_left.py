"""How many more towns and small places a world still has room for. Use: python3 room_left.py <folder holding out100, out50 and out40, each with the generator's control.bin and places.json>"""
import json,math,struct,sys
import numpy as np
S=sys.argv[1]+'/'; N=['sallow','glass_flats','rail_corridor','drowned_shore','meridian','teeth','ashlands','northern_wet']
for n in ('100','50','40'):
    b=open(S+'out%s/control.bin'%n,'rb').read(); _,_,w,h,t=struct.unpack('<4siiii',b[:20]); a=np.frombuffer(b[20:],dtype='<u2').reshape(h,w,4).astype(float); H=a[...,0]/65535*600-50; B=np.clip(np.round(a[...,2]/4096).astype(int),0,7); W=(H<=0.5)|(a[...,3]/65535>.3)
    gy,gx=np.gradient(H,t); ok=~W&(np.hypot(gx,gy)<.10); P=json.load(open(S+'out%s/places.json'%n))['places']; P=list(P.values()); built=sum(p['size'][0]*p['size'][1] for p in P)/1e6; land=(~W).sum()*t*t/1e6
    yy,xx=np.mgrid[0:h,0:w]*t
    for name,sw,sd,gap in (('town',160,120,300),('small place',60,50,150)):
        free=ok.copy(); free[:3]=free[-3:]=False; free[:,:3]=free[:,-3:]=False
        for p in P: free&=~((np.abs(xx-p['centre'][0])<(p['size'][0]+sw)/2+gap)&(np.abs(yy-p['centre'][1])<(p['size'][1]+sd)/2+gap))
        c=[0]*8
        while True:
            i=np.argmax(free)
            if not free.flat[i]: break
            j,k=divmod(int(i),w); c[B[j,k]]+=1; free&=~((np.abs(xx-k*t)<sw+gap)&(np.abs(yy-j*t)<sd+gap))
        print('%s%%: built on %.2f of %.0f km2 = %.1f%%; room for %d more %s, %d m clear on every side: '%(n,built,land,built/land*100,sum(c),name,gap)+' '.join('%s %d'%(N[q][:8],c[q]) for q in range(8)))
