# look18.py <old zip> <new zip> : every person's upper body before | now (torso18_<n>.jpg), and the new faces front | side | back (face18.jpg)
import sys,zipfile,cv2,numpy as np
S='/tmp/claude-0/s/249632833858/scratchpad/r1/'; o,n=[zipfile.ZipFile(p) for p in sys.argv[1:3]]
def names(z): return {x.split('/')[-1]:x for x in z.namelist()}
O,N=names(o),names(n)
def g(z,m,k): return cv2.imdecode(np.frombuffer(z.read(m[k]),'u1'),1) if k in m else None
ids=sorted((k[8:-4] for k in N if k.startswith('own_own_')),key=lambda s:(s[0],int(''.join(c for c in s if c.isdigit()) or 0))); print(len(ids),'now; gone:',sorted(set(k[8:-4] for k in O if k.startswith('own_own_'))-set(ids)),'new:',[i for i in ids if 'own_own_%s.jpg'%i not in O])
def torso(z,m,i):
    a=g(z,m,'own_own_%s.jpg'%i); return np.zeros((300,252,3),'u1') if a is None else cv2.resize(a[225:425,1023:1191],(252,300),interpolation=cv2.INTER_CUBIC)
cells=[]
for i in ids:
    c=np.hstack([torso(o,O,i),torso(n,N,i)]); cv2.putText(c,i,(6,24),0,.8,(255,255,255),2); c[:,-3:]=255; cells.append(c)
while len(cells)%4: cells.append(np.zeros_like(cells[0]))
rows=[np.hstack(cells[k:k+4]) for k in range(0,len(cells),4)]
for k in range(0,len(rows),4): cv2.imwrite(S+'torso18_%d.jpg'%(k//4),np.vstack(rows[k:k+4]),[1,86])
r=[]
for i in 'P17 P60 P76 P29 P56 P39 P49 P30 P52 P80'.split():
    a=g(n,N,'own_own_%s.jpg'%i)
    if a is None: print('no',i); continue
    c=np.hstack([cv2.resize(a[30:510,10:470],(364,380)),cv2.resize(a[550:960,70:500],(398,380)),cv2.resize(a[550:960,490:920],(398,380))]); cv2.putText(c,i,(8,30),0,1,(255,255,255),2); r.append(c)
if len(r)%2: r.append(np.zeros_like(r[0]))
cv2.imwrite(S+'face18.jpg',np.vstack([np.hstack(r[k:k+2]) for k in range(0,len(r),2)]),[1,88]); print('torso sheets',(len(rows)+3)//4)
