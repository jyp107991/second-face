import io,subprocess,glob,re,json,numpy as np
from PIL import Image,ImageDraw
S='/tmp/claude-0/s/249632833858/scratchpad/'; G=S+'n4/unity/Assets/SecondFace/People/Rocketbox/'
def load(p): return Image.open(p).convert('RGB').resize((512,512),Image.LANCZOS)
def g(i): a=np.asarray(i.convert('L'),float)[165:285,185:327]; return (a-a.mean())/a.std()
W={}
for q in glob.glob(G+'own_*/*_head_color.jpg'):
    i=q.split('/')[-2]; s=open(q,'rb').read()
    if len(s)>1000 and re.search(r'/s?m\d+_head',q): W[i]=g(load(q))
c=['Construction_Male_01','Fire_Male_03','Fire_Male_04','Fire_Male_06','Male_Adult_15','Male_Adult_17','Male_Adult_18','Male_Adult_19','Male_Adult_21','Military_Male_01','Military_Male_02','Military_Male_06','Pilot_Male_02','Police_Male_01','Sports_Male_02']
o=Image.new('RGB',(5*300,3*300)); d=ImageDraw.Draw(o); n=0
for k in c:
    q=[f for f in glob.glob(S+'pf/rblib/%s/**/*head_color*'%k,recursive=True)]
    if not q: print(k,'no picture'); continue
    im=load(q[0]); a=g(im); r=sorted(((float((a*b).mean()),i) for i,b in W.items()),reverse=True)[:3]; print('%-22s'%k,' '.join('%s %.2f'%(i,x) for x,i in r))
    o.paste(im.crop((95,40,417,362)).resize((300,300),Image.LANCZOS),(n%5*300,n//5*300)); d.text((n%5*300+4,n//5*300+4),k,fill=(255,255,0)); n+=1
o.save('z.jpg',quality=88); print(len(W),'own men')
