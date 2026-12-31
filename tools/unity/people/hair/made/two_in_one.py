"""two_in_one.py <a head's photograph> <another man's, laid on it: skin_of.py with WHOLE=1> <out.jpg> [share of the other .5] [the same in the fine detail .5] [whose tone: a third photograph]: a third man out of two of
the library's photographs of men of like people. The broad light and colour (brows, beard, cheeks) are mixed; the fine detail (pores, single hairs) is not averaged, which would blur it, but taken at each place from the
one that has more of it. The other's skin is first brought to the head's own tone; the whole then to the third photograph's, whose hands and neck it goes with. The shape goes the same way: soften.py FACE=1, the same share.
BARE=1: nothing of the other's round the mouth, for a bare lip and a man with a moustache whose mouth is wider (own_P52). Else only for two with a like beard: a full moustache over a bare lip leaves a ghost of a mouth (own_P27 with own_P79's)."""
import os,sys,numpy as np,cv2
N=1024; V=sys.argv; read=lambda p:cv2.cvtColor(cv2.resize(cv2.imread(p),(N,N),interpolation=cv2.INTER_AREA).astype('f4')/255,cv2.COLOR_BGR2LAB)
la,lb=read(V[1]),read(V[2]); s=float(V[4]) if len(V)>4 else .5; h=float(V[5]) if len(V)>5 else .5; G=lambda v,r:cv2.GaussianBlur(v,(0,0),r)
med=lambda l:np.median(np.concatenate([l[325:375,375:430].reshape(-1,3),l[325:375,594:649].reshape(-1,3)]),0)      # (the cheeks)
# what skin_of.py's marks leave between the two (the brows' outer ends stood double, 5 to 10 px apart) is brought together by the flow from the one to the other; brows and lids alone: round a mouth a beard against bare
# skin leads it astray (own_P29's lips came out double)
g=[cv2.createCLAHE(3.,(8,8)).apply(G((l[...,0]*2.55).clip(0,255).astype('uint8'),2.)) for l in (la,lb)]; f=cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM).calc(g[0],g[1],None)
f=G(np.clip(f,-10,10),14.)*np.interp(np.arange(N),[330,370],[1,0]).astype('f4')[:,None,None]; y,x=np.mgrid[:N,:N].astype('f4'); lb=cv2.remap(lb,x+f[...,0],y+f[...,1],cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)
lit=lambda l:np.clip(G(l[...,:1],2.)/med(l)[0],0,1)[...,None]      # (a change of tone is the skin's: hair takes it by its light, or black hair turns orange)
lb=lb+(med(la)-med(lb))*lit(lb); A,B=G(la,3.),G(lb,3.); da,db=la-A,lb-B; ea,eb=[np.sqrt(G(d[...,0]**2,5.))+.3 for d in (da,db)]; w=np.clip((eb*h-ea*(1-h))/(eb*h+ea*(1-h))*2.5+.5,0,1)[...,None]
o=A*(1-s)+B*s+da*(1-w)+db*w; k=med(read(V[6]))-med(o) if len(V)>6 else np.zeros(3,'f4'); o=o+k*lit(o); la[:745]+=(k*lit(la))[:745]      # (the lids too, or they stand orange in the new skin)
m=np.zeros((N,N),'f4'); m[:745]=1; m[262:312,406:478]=0; m[262:312,546:618]=0; m[391:426,452:576]=0; m=G(m,4.)[...,None]*(1-G(np.pad(np.ones((90,240),'f4'),((352,582),(394,390))),9.)[...,None]*bool(os.environ.get('BARE')))      # (the eyes' sockets, the lips, and the eyeballs and teeth under the neck: the head's own. Two mouths averaged stood puffy and pale at the edge, own_P56)
i=np.clip(cv2.cvtColor((la*(1-m)+o*m).astype('f4'),cv2.COLOR_LAB2BGR),0,1); cv2.imwrite(V[3],(i*255+.5).astype('uint8'),[1,95])
print('TWO share',s,'flow at the brows',np.round(np.abs(f[210:320,370:655]).mean(),1),'px, tone moved',np.round(k,1))
