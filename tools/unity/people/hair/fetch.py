# a library person into rbpop/fbx and rblib/<id> (its textures as jpg/png at SIZE)
import subprocess,io,os,sys
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
S='/tmp/claude-0/s/249632833858/scratchpad/'; L=S+'rbx/lib'; P=S+'pf/'
SIZE=int(os.environ.get('SIZE',2048))
T=subprocess.run(['git','-C',L,'ls-tree','-r','--name-only','HEAD','Assets/Avatars'],capture_output=True,text=True).stdout.split('\n')
def cat(p): return subprocess.run(['git','-C',L,'show','HEAD:'+p],capture_output=True,timeout=110).stdout
def one(a):
    u,p=a; d=P+f'rblib/{u}/'; os.makedirs(d,exist_ok=True); n=p.split('/')[-1]
    if p.endswith('.fbx'):
        o=P+f'rbpop/fbx/{u}.fbx'
        if not os.path.exists(o): open(o,'wb').write(cat(p))
        if not os.path.exists(d+u+'.fbx'): os.link(o,d+u+'.fbx')
        return u,n
    al='opacity' in n; o=d+n[:-4]+('.png' if al else '.jpg')
    if os.path.exists(o): return u,n,'had'
    im=Image.open(io.BytesIO(cat(p))); s=im.size
    im=im.convert('RGBA' if al else 'RGB'); 
    if max(s)>SIZE: im=im.resize((SIZE*s[0]//max(s),SIZE*s[1]//max(s)),1)
    im.save(o,**({} if al else dict(quality=95,subsampling=0))); return u,n,s
J=[]
for u in sys.argv[1:]:
    J+=[(u,p) for p in T if p.endswith(f'/{u}/Export/{u}.fbx')]
    J+=[(u,p) for p in T if f'/{u}/Textures/' in p and p.endswith('.tga') and not any(w in p for w in ('specular','Specular'))]
with ThreadPoolExecutor(4) as ex:
    for r in ex.map(one,J): print(*r,flush=True)
