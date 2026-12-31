# same.py: every library woman's face photograph against every face women wear in the game (skin between brow and chin, no hair)
import subprocess,io,numpy as np,glob,json,re
from PIL import Image
S='/tmp/claude-0/s/249632833858/scratchpad/'; N=S+'n4'; G='unity/Assets/SecondFace/People/Rocketbox/'
def load(b): return Image.open(io.BytesIO(b)).convert('RGB').resize((512,512),Image.LANCZOS)
def g(i): a=np.asarray(i.convert('L'),float)[165:285,185:327]; return (a-a.mean())/a.std()
L={}
for p in open(S+'hw/fh.txt').read().split():
    b=subprocess.run(['git','-C',N,'show','HEAD:'+p],capture_output=True).stdout
    if b: L[p[len(G):].split('/')[0]]=load(b)
W={}
for i in json.load(open(S+'r1/women.json')):
    q=sorted(glob.glob(N+'/'+G+'own_%s/*_head_color.jpg'%i))
    if q: W[i]=load(open(q[0],'rb').read())
A={k:g(v) for k,v in W.items()}
for k,v in L.items():
    a=g(v); r=sorted(((float((a*b).mean()),i) for i,b in A.items()),reverse=True)[:4]; print('%-24s'%k,' '.join('%s %.2f'%(i,c) for c,i in r))
pick=['Construction_Female_01','Medical_Female_01','Medical_Female_02','Female_Adult_09','Medical_Female_03','Business_Female_04']; C=380
o=Image.new('RGB',(3*C,2*C))
from PIL import ImageDraw
d=ImageDraw.Draw(o)
for n,k in enumerate(pick):
    if k in L: o.paste(L[k].crop((95,55,417,377)).resize((C,C),Image.LANCZOS),(n%3*C,n//3*C)); d.text((n%3*C+5,n//3*C+4),k,fill=(255,255,0))
o.save(S+'hw/z.jpg',quality=88); print(len(L),'library,',len(W),'worn')
