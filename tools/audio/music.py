"""music.py km:Title | sb:slug | js:File ... : fetch a piece, read the licence on its own page, print level, tempo and shape"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
import json,html
B4='https://creativecommons.org/licenses/by/4.0/'
def dl(url,path,mb=14):
    if os.path.exists(path): return path
    import space; space.check(mb); os.makedirs(os.path.dirname(path),exist_ok=True); fetch(url,path); time.sleep(2); return path
def page(url,path):
    dl(url,path,1); s=open(path,encoding='utf8',errors='replace').read()
    if not re.search(r'creativecommons\.org/licenses/by/4\.0|Attribution 4\.0|CC.?BY.?4\.0',s): raise SystemExit('no CC BY 4.0 on '+url)
    return s
def get(spec):
    k,n=spec.split(':',1)
    if k=='km':
        p={q['title']:q for q in json.load(open(os.path.join(RAW,'pieces.json')))}[n]; u='https://incompetech.com/music/royalty-free/index.html?isrc='+p['isrc']
        page(u,os.path.join(RAW,'web','km_%s.html'%p['isrc'])); f=dl('https://incompetech.com/music/royalty-free/mp3-royaltyfree/'+urllib.parse.quote(p['filename']),os.path.join(RAW,'music','km_'+safe(p['filename'])))
        return f,dict(title=n,author='Kevin MacLeod (incompetech.com)',page=u,lic='CC BY 4.0',licurl=B4),'%s; %s; %s bpm'%(p['instruments'],p['feel'],p['bpm'])
    if k=='sb':
        u='https://www.scottbuckley.com.au/library/%s/'%n; s=page(u,os.path.join(RAW,'web','sbi_%s.html'%n)); m=[x for x in re.findall(r'https?://[^"\' ]+?\.mp3',s) if 'nomelody' not in x.lower()][0]
        t=html.unescape(re.search(r'og:title" content="([^"]+)"',s).group(1)); d=html.unescape((re.search(r'og:description" content="([^"]+)"',s) or [0,''])[1])
        return dl(m,os.path.join(RAW,'music','sb_%s.mp3'%n)),dict(title=t,author='Scott Buckley',page=u,lic='CC BY 4.0',licurl=B4),d[:160]
    if k=='js':
        u='https://audionautix.com/creative-commons-music'; page(u,os.path.join(RAW,'web','ancc.html')); d=''
        for q in os.listdir(os.path.join(RAW,'web')):
            if q.startswith('an_'):
                s=open(os.path.join(RAW,'web',q),encoding='utf8',errors='replace').read(); i=s.find('/'+n+'.mp3')
                if i>0: d=re.sub(r'\s+',' ',re.sub('<[^>]+>',' ',s[max(0,i-1500):i].rsplit('<',1)[0])).strip()[-110:]; c=q[3:-5]; break
        t=html.unescape(re.sub(r'(?<=[a-z])(?=[A-Z0-9])',' ',n))
        return dl('https://audionautix.com/Music/%s.mp3'%n,os.path.join(RAW,'music','js_%s.mp3'%n)),dict(title=t,author='Jason Shaw (audionautix.com)',page='https://audionautix.com/free-music/%s ; licence: %s'%(c,u),lic='CC BY 4.0',licurl=B4),d
def tempo(m):
    f,t,S=signal.stft(m,SR,nperseg=2048,noverlap=2048-512); L=np.log1p(1000*np.abs(S)); o=np.maximum(np.diff(L,axis=1),0).mean(0); fr=SR/512; o=o-signal.medfilt(o,87); o=np.maximum(o,0)
    o=o-o.mean(); a=signal.correlate(o,o,'full',method='fft')[len(o)-1:]; a/=a[0]+1e-12; b=np.arange(50,181); v=np.array([np.interp(60*fr/x,np.arange(len(a)),a) for x in b]); w=v*np.exp(-.5*(np.log2(b/95)/.7)**2); k=int(np.argmax(w))
    pk,_=signal.find_peaks(o/(o.std()+1e-9),height=1.8,distance=5); return b[k],v[k],len(pk)/(len(m)/SR)
def show(spec):
    p,s,d=get(spec); x=load(p,2); m=mono(x); n=10*SR; T=[lufs(x[k:k+n]) for k in range(0,len(x)-n//2,n)]; b,v,r=tempo(m); lf=np.sqrt((lp(m,200)**2).mean())/np.sqrt((m**2).mean())
    print('## %s | %s | %.0fs %.0fMB | %.1f LUFS | tempo %d (strength %.2f) onsets %.1f/s | centroid %.0f low-share %.2f clip %.5f | sp %.2f/%.2f | %s'%(spec,s['author'][:14],len(x)/SR,os.path.getsize(p)/1e6,lufs(x),b,v,r,centroid(m),lf,(np.abs(x)>.999).mean(),*speechmod(m),d))
    print('   '+' '.join('%d:%.0f'%(k*10,q) for k,q in enumerate(T)))
if __name__=='__main__':
    for a in sys.argv[1:]:
        try: show(a)
        except (Exception,SystemExit) as e: print('FAIL',a,repr(e)[:200])
