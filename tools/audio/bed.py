"""bed.py id[|file substring] ... : fetch a field recording (whole if small, else its first 24 MB as MP3), print a 10 s table and the steadiest 75 s windows"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
AU=('.flac','.wav','.mp3','.aif','.aiff','.ogg','.m4a')
def meta(i):
    p=os.path.join(RAW,'meta',i+'.json'); fetch('https://archive.org/metadata/'+i,p); m=json.load(open(p)); 
    if 'files' in m and len(open(p).read())>40000: pass
    return m
def pick(m,sub=None):
    f=[x for x in m['files'] if x['name'].lower().endswith(AU) and (not sub or sub.lower() in x['name'].lower())]
    f=[dict(x,size=int(x.get('size') or 0)) for x in f]; o=[x for x in f if x.get('source')=='original'] or f
    s=[x for x in f if x['size']<=34e6 and x['name'].lower().endswith(('.flac','.wav','.aif','.aiff'))]
    if s: return min(s,key=lambda x:x['size']),False
    mp=[x for x in f if x['name'].lower().endswith('.mp3') and '64Kb' not in x.get('format','')]
    if mp: x=max(mp,key=lambda x:x['size']) if min(y['size'] for y in mp)>34e6 else max([y for y in mp if y['size']<=34e6],key=lambda x:x['size']); return x,x['size']>34e6
    return min(f,key=lambda x:x['size']),True
def get(i,sub=None,skip=0):
    """returns path, title, author, licence, licence url, page, file name"""
    m=meta(i); md=m['metadata']; lic=md.get('licenseurl',''); x,part=pick(m,sub)
    if 'publicdomain/mark' in lic: L='Public Domain Mark 1.0'
    elif 'publicdomain/zero' in lic: L='CC0 1.0'
    elif 'licenses/publicdomain' in lic: L='Public domain (CC PD dedication)'
    elif re.search(r'licenses/by/[34]\.0',lic): L='CC BY '+re.search(r'by/([34]\.0)',lic).group(1)
    else: raise SystemExit('licence refused: %s %s'%(i,lic))
    p=os.path.join(RAW,'beds',i,safe(x['name'])+('.part%d'%skip if part else ''))
    if not os.path.exists(p):
        import space; space.check(24 if part else x['size']/1e6)
        os.makedirs(os.path.dirname(p),exist_ok=True); r=['curl','-sSL','--retry','3','-A',UA['User-Agent'],'-o',p]
        if part: a=int(skip*1e6); r+=['-r','%d-%d'%(a,a+24000000)]
        subprocess.run(r+[ia_url(i,x['name'])],check=True); time.sleep(1)
    a=md.get('creator','unknown'); a=a if isinstance(a,str) else ', '.join(a)
    return p,dict(title=md.get('title',i),author=re.sub(r'@.*','',a),page='https://archive.org/details/'+i,lic=L,licurl=lic if lic.startswith('http') else ''),x['name']
def table(x,w=10):
    n=int(w*SR); R=[]
    for k in range(0,len(x)-n+1,n):
        s=x[k:k+n]; m=mono(s); e,h=env(m,.05,.025); R.append((lufs(s),np.percentile(e,99)-np.median(e),speechmod(m)[0],speechmod(m)[1],voiced(m),centroid(m)))
    return np.array(R)
def show(i,sub=None,skip=0):
    p,s,n=get(i,sub,skip); x=load(p,2); T=table(x)
    print('## %s | %s | %s | %s | %.0fs %.0fMB clip %.4f'%(i,s['title'][:80],s['author'][:24],s['lic'],len(x)/SR,os.path.getsize(p)/1e6,(np.abs(x)>.985).mean()))
    if len(T)==0: return
    st=mono(x[:SR*60]); sd=(x[:SR*60,0]-x[:SR*60,1]); print('   width %.2f'%(sd.std()/(st.std()+1e-9)),' rows t: LUFS/evt/sp/depth/voiced/centroid')
    T2=T if len(T)<=30 else T[::int(np.ceil(len(T)/30))]; q=10*(1 if len(T)<=30 else int(np.ceil(len(T)/30)))
    print('   '+' '.join('%d:%.0f/%.0f/%.2f/%.2f/%.2f/%.1fk'%(k*q,*r[:5],r[5]/1000) for k,r in enumerate(T2)))
    W=min(7,len(T)); sc=[]
    for k in range(len(T)-W+1):
        t=T[k:k+W]; sc.append((t[:,0].std()+t[:,1].mean()*.25+t[:,2].mean()*6*t[:,3].mean()+t[:,4].mean()*4+ (t[:,0].max()-t[:,0].min())*.2,k*10))
    print('   best: '+' '.join('%ds(%.1f)'%(k,v) for v,k in sorted(sc)[:4]))
if __name__=='__main__':
    for a in sys.argv[1:]:
        q=a.split('|')
        i=q[0] if not re.match(r'^\d+_\d+$',q[0]) else 'aporee_'+q[0]
        try: show(i,q[1] if len(q)>1 and q[1] else None,float(q[2]) if len(q)>2 else 0)
        except (Exception,SystemExit) as e: print('FAIL',a,repr(e)[:200])
