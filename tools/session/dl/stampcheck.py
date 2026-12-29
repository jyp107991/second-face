"""stampcheck.py <tree> [WORK]: SkinStamps.json of the tree's HEAD (WORK: files on disk first) against its files: what derived_guard.mjs checks, for a sparse tree"""
import sys,os,json,hashlib,subprocess
t=sys.argv[1]; work='WORK' in sys.argv; G=lambda *a:subprocess.run(['git','-C',t,*a],capture_output=True).stdout
R='unity/Assets/SecondFace/People/Rocketbox/'; names=set(G('ls-tree','-r','--name-only','HEAD',R,'unity/Assets/SecondFace/Editor/Build','unity/Assets/SecondFace/Game/People','unity/ProjectSettings').decode().split('\n'))
p=subprocess.Popen(['git','-C',t,'cat-file','--batch'],stdin=subprocess.PIPE,stdout=subprocess.PIPE)
def read(f):
    if work and os.path.exists(t+'/'+f): return open(t+'/'+f,'rb').read()
    if f not in names: return None
    p.stdin.write(f'HEAD:{f}\n'.encode()); p.stdin.flush(); n=int(p.stdout.readline().split()[2]); b=p.stdout.read(n); p.stdout.read(1); return b
def h(f):
    b=read(f)
    if b is None: return 'missing'
    if os.path.splitext(f)[1].lower() in('.cs','.meta','.txt','.json'): b=b.replace(b'\r',b'')
    return hashlib.sha256(b).hexdigest()[:16]
d=json.loads(read(R+'SkinStamps.json')); B=hashlib.sha256(''.join(f'{f}:{h("unity/"+f)};' for f in d['builderFiles']).encode()).hexdigest()[:16]
E=next(v for k,v in d.items() if isinstance(v,dict) and len(v)>50); bad=[]
for i,e in E.items():
    e={k.lower():v for k,v in e.items()}; w=[]
    if e['builder']!=B: w.append('builder')
    for part in('sources','products'): w+=[n for n,x in e[part].items() if h(R+i+'/'+n)!=x]
    dyes={n.rsplit('/',1)[1] for n in names if n.startswith(R+i+'/') and n.endswith('_dye.png')}
    if dyes-set(e['sources']): w.append('a dye not recorded')
    if w: bad.append((i,w))
print(os.path.basename(t),len(E),'bodies,',len(bad),'out of date',bad[:3])
