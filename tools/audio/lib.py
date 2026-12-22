"""Shared toolkit: download, decode, analyse, cut, loop, normalise, encode, manifest. Plain numpy/scipy + ffmpeg."""
import os,sys,csv,json,re,subprocess,time,urllib.request,urllib.parse,hashlib
import numpy as np
from scipy import signal
A=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..'))
RAW=os.path.join(A,'raw'); OUT=os.path.join(A,'out'); MAN=os.path.join(A,'manifest.csv'); SR=44100
COLS=['file','kind','seconds','bytes','level','level_type','source_title','author','source_page','licence','licence_url','download_date','changes','evidence']
UA={'User-Agent':'audio-library-fetch/1.0'}
CC0='https://creativecommons.org/publicdomain/zero/1.0/'; PDM='https://creativecommons.org/publicdomain/mark/1.0/'
_last={}
def fetch(url,path,pause=1.0):
    if os.path.exists(path) and os.path.getsize(path)>0: return path
    import space; space.check(6)
    os.makedirs(os.path.dirname(path),exist_ok=True)
    host=urllib.parse.urlparse(url).netloc; w=pause-(time.time()-_last.get(host,0))
    if w>0: time.sleep(w)
    for k in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(url,headers=UA),timeout=120) as r, open(path+'.part','wb') as f:
                space.check(int(r.headers.get('Content-Length') or 0)/1e6)
                while True:
                    b=r.read(1<<18)
                    if not b: break
                    f.write(b)
            os.replace(path+'.part',path); _last[host]=time.time(); return path
        except Exception as e:
            err=e; time.sleep(3*(k+1))
    raise RuntimeError('%s: %s'%(url,err))
def ia_url(item,name): return 'https://archive.org/download/%s/%s'%(item,urllib.parse.quote(name))
def safe(s): return re.sub(r'[^A-Za-z0-9._-]+','_',s)[-110:]
def ia(item,name):
    return fetch(ia_url(item,name),os.path.join(RAW,safe(item),safe(name)))
def load(path,ch=1,start=None,dur=None):
    c=['nice','-n','15','ffmpeg','-v','error']
    if start is not None: c+=['-ss',str(start)]
    if dur is not None: c+=['-t',str(dur)]
    c+=['-i',path,'-map','0:a:0','-f','f32le','-ac',str(ch),'-ar',str(SR),'-']
    b=subprocess.run(c,stdout=subprocess.PIPE,stderr=subprocess.PIPE)
    if not b.stdout: raise RuntimeError(b.stderr.decode()[:300])
    x=np.frombuffer(b.stdout,np.float32).astype(np.float64)
    return x if ch==1 else x.reshape(-1,ch)
def db(v): return 20*np.log10(np.maximum(v,1e-9))
def mono(x): return x if x.ndim==1 else x.mean(1)
def env(x,win=0.01,hop=0.0025):
    x=mono(x); w=int(win*SR); h=int(hop*SR); c=np.concatenate([[0],np.cumsum(x*x)])
    i=np.arange(0,max(1,len(x)-w),h); return db(np.sqrt((c[i+w]-c[i])/w)),h
def centroid(x):
    x=mono(x)
    if len(x)<256: x=np.pad(x,(0,256-len(x)))
    f,p=signal.welch(x,SR,nperseg=min(2048,len(x))); return float((f*p).sum()/(p.sum()+1e-20))
def rolloff(x,q=.95):
    f,p=signal.welch(mono(x),SR,nperseg=min(4096,len(mono(x)))); c=np.cumsum(p); return float(f[np.searchsorted(c,q*c[-1])])
def events(x,prom=8,dist=0.12,floor=None,drop=26,maxlen=2.0):
    """transient events: (t0,t1,peak dBFS,snr,centroid)"""
    e,h=env(x); fl=np.percentile(e,15) if floor is None else floor
    pk,_=signal.find_peaks(e,prominence=prom,distance=int(dist*SR/h),height=fl+prom); r=[]
    for n,p in enumerate(pk):
        lim=max(fl+4,e[p]-drop); lo=pk[n-1] if n else 0; hi=pk[n+1] if n+1<len(pk) else len(e)-1
        a=p
        while a>lo and e[a]>lim: a-=1
        if n and a<=lo: a=lo+int(np.argmin(e[lo:p+1]))
        b=p
        while b<hi and e[b]>lim and (b-p)*h<maxlen*SR: b+=1
        if n+1<len(pk) and b>=hi: b=p+int(np.argmin(e[p:hi+1]))
        s=mono(x)[a*h:b*h+int(.01*SR)]
        r.append((a*h/SR,b*h/SR+.01,db(np.abs(s).max()),e[p]-fl,centroid(s)))
    return r,fl
def voiced(x):
    """share of 40 ms frames that are strongly periodic at 80-400 Hz with energy: a voice/tone detector"""
    x=mono(x); x=signal.sosfilt(signal.butter(4,[80,3000],'band',fs=SR,output='sos'),x)[::4]; sr=SR/4; n=int(.04*sr); k=0; t=0
    e=np.array([np.sqrt((x[i:i+n]**2).mean()) for i in range(0,len(x)-n,n)]);
    if len(e)==0: return 0.
    th=max(e.max()*.05,1e-4)
    for j,i in enumerate(range(0,len(x)-n,n)):
        if e[j]<th: continue
        t+=1; s=x[i:i+n]*np.hanning(n); f=np.fft.rfft(s,4*n); ac=np.fft.irfft(np.abs(f)**2); ac/=ac[0]+1e-12
        a,b=int(sr/400),int(sr/80); w=1-np.arange(a,b)/n
        if (ac[a:b]/np.maximum(w,.3)).max()>.62: k+=1
    return k/max(t,1)
def speechmod(x):
    """speech index: 2-8 Hz modulation energy of the 300-3000 Hz band over 0.25-16 Hz (speech ~ >0.45 with high depth), and depth dB"""
    x=mono(x); y=signal.sosfilt(signal.butter(4,[300,3000],'band',fs=SR,output='sos'),x)
    h=int(SR/100); n=len(y)//h; e=np.sqrt((y[:n*h].reshape(n,h)**2).mean(1)+1e-14); l=e/e.mean()
    if n<200: return 0.,0.
    f,p=signal.welch(l-1,100,nperseg=min(512,n)); g=lambda a,b:p[(f>=a)&(f<b)].sum()
    return float(g(2,8)/(g(.25,16)+1e-12)), float(np.std(l))
def hp(x,f,o=2): return signal.sosfiltfilt(signal.butter(o,f,'high',fs=SR,output='sos'),x,axis=0)
def lp(x,f,o=4): return signal.sosfiltfilt(signal.butter(o,f,'low',fs=SR,output='sos'),x,axis=0)
def shelf(x,f,g,kind='high'):
    """gentle tilt: add a filtered copy"""
    k=10**(g/20)-1; y=signal.sosfiltfilt(signal.butter(1,f,kind,fs=SR,output='sos'),x,axis=0); return x+k*y
def denoise(x,noise,red=12,n=1024):
    """spectral gate from a noise-only excerpt; red dB of reduction"""
    noise=mono(noise)
    if len(noise)<n*2: noise=np.tile(noise,int(np.ceil(n*2/len(noise)))+1)
    _,_,N=signal.stft(noise,SR,nperseg=n); th=np.sqrt((np.abs(N)**2).mean(1))*2.0
    def one(c):
        L=len(c); f,t,X=signal.stft(np.pad(c,(n,n)),SR,nperseg=n); m=np.abs(X); g=np.clip((m/(th[:,None]+1e-12)-1)/1.5,0,1)
        g=signal.convolve2d(g,np.ones((3,3))/9,mode='same',boundary='symm'); g=10**(-red/20)+(1-10**(-red/20))*g
        _,y=signal.istft(X*g,SR,nperseg=n); return y[n:n+L]
    return one(x) if x.ndim==1 else np.stack([one(x[:,i]) for i in range(x.shape[1])],1)
def quietest(x,dur=.25):
    x=mono(x); w=int(dur*SR); c=np.concatenate([[0],np.cumsum(x*x)]); i=np.arange(0,max(1,len(x)-w),441)
    e=(c[np.minimum(i+w,len(x))]-c[i]); e=np.where(e<=w*1e-14,np.inf,e); k=i[np.argmin(e)]; return x[k:k+w]
def trim(x,th=-45,pre=.005):
    """front trimmed to pre seconds before the first sample window over th dB re peak"""
    e,h=env(x,.002,.0005); pk=e.max(); i=np.argmax(e>pk+th); a=max(0,i*h-int(pre*SR)); return x[a:]
def tail(x,th=-50,fade=.03):
    e,h=env(x,.01,.002); pk=e.max(); k=np.nonzero(e>pk+th)[0]; b=min(len(x),(k[-1]*h if len(k) else 0)+int(.02*SR)+int(fade*SR)); x=x[:b].copy()
    n=min(int(fade*SR),len(x)//2); w=np.cos(np.linspace(0,np.pi/2,n))**2; x[-n:]*=w if x.ndim==1 else w[:,None]
    m=min(int(.001*SR),len(x)); r=np.linspace(0,1,m); x[:m]*=r if x.ndim==1 else r[:,None]; return x
def fadeout(x,t):
    x=x.copy(); n=min(int(t*SR),len(x)); w=np.cos(np.linspace(0,np.pi/2,n))**2; x[-n:]*=w if x.ndim==1 else w[:,None]; return x
def fadein(x,t):
    x=x.copy(); n=min(int(t*SR),len(x)); w=np.sin(np.linspace(0,np.pi/2,n))**2; x[:n]*=w if x.ndim==1 else w[:,None]; return x
def loop(x,N,X):
    """seamless loop of N samples from x[0:N+X]; equal-power crossfade, the exact continuation at the join"""
    N=int(N);X=int(X); assert len(x)>=N+X,(len(x),N,X); y=x[:N].copy(); t=np.linspace(0,np.pi/2,X); a,b=np.sin(t),np.cos(t)
    if x.ndim>1: a,b=a[:,None],b[:,None]
    y[:X]=x[:X]*a+x[N:N+X]*b; return y
def loop_tonal(x,N,X,search=.05):
    """as loop, but shifts N by up to search s for the best phase match and fades linearly"""
    N=int(N);X=int(X);s=int(search*SR); r=mono(x)[:X]; m=mono(x)[N-s:N+s+X]; c=signal.fftconvolve(m,r[::-1],'valid')
    e=np.sqrt(np.convolve(m*m,np.ones(X),'valid')+1e-12); k=int(np.argmax(c/e)); N=N-s+k; y=x[:N].copy(); a=np.linspace(0,1,X); b=1-a
    if x.ndim>1:a,b=a[:,None],b[:,None]
    y[:X]=x[:X]*a+x[N:N+X]*b; return y
def lufs(x):
    x=x[:,None] if x.ndim==1 else x; w=[]
    b1,a1=[1.5308412300503478,-2.6509799951547297,1.1690790799215869],[1,-1.6636551132560202,0.7125954280732254]
    b2,a2=[1,-2,1],[1,-1.9891696736297957,0.9891990357870394]
    y=signal.lfilter(b2,a2,signal.lfilter(b1,a1,x,axis=0),axis=0); n=int(.4*SR); h=int(.1*SR)
    if len(y)<n: y=np.pad(y,((0,n-len(y)),(0,0)))
    c=np.concatenate([np.zeros((1,y.shape[1])),np.cumsum(y*y,0)]); i=np.arange(0,len(y)-n+1,h); p=((c[i+n]-c[i])/n).sum(1); l=-.691+10*np.log10(p+1e-14)
    g=p[l>-70]
    if len(g)==0: return -99.
    r=-.691+10*np.log10(g.mean())-10; g=p[(l>-70)&(l>r)]; return float(-.691+10*np.log10(g.mean()))
def limit(x,ceil=-1.0):
    """smooth look-ahead peak limiter (used only where the level target would push rare peaks over)"""
    c=10**(ceil/20); m=np.abs(x) if x.ndim==1 else np.abs(x).max(1); g=np.minimum(1,c/np.maximum(m,1e-9)); w=int(.005*SR)
    from scipy.ndimage import minimum_filter1d,uniform_filter1d
    g=uniform_filter1d(minimum_filter1d(g,2*w+1),2*w+1) if g.min()<1 else g; return x*(g if x.ndim==1 else g[:,None])
def encode(x,name,q):
    p=os.path.join(OUT,name+'.ogg'); ch=1 if x.ndim==1 else x.shape[1]
    r=subprocess.run(['nice','-n','15','ffmpeg','-v','error','-y','-f','f32le','-ar',str(SR),'-ac',str(ch),'-i','-','-map_metadata','-1','-c:a','libvorbis','-q:a',str(q),p],input=x.astype(np.float32).tobytes(),stderr=subprocess.PIPE)
    if r.returncode: raise RuntimeError(r.stderr.decode())
    return p
def seam(x):
    r=0
    for c in (x.T if x.ndim>1 else [x]):
        h=np.abs(np.diff(np.concatenate([c[-8:],c[:8]]),2))[4:10].max(); r=max(r,h/(np.percentile(np.abs(np.diff(c,2)),99.99)+1e-12),abs(c[0]-c[-1])/(np.percentile(np.abs(np.diff(c)),99.9)+1e-12))
    return r
def save(x,name,kind,src,changes,evidence=''):
    """kind: oneshot|step|ui|bed|loop|music|sting. src: dict title,author,page,lic,licurl,date"""
    q={'oneshot':5,'step':5,'ui':5,'bed':4,'loop':4,'music':4,'sting':4}[kind]
    if kind in('oneshot','step','ui'):
        t={'oneshot':-3,'step':-12,'ui':-10}[kind]; x=mono(x); y=x*10**(t/20)/np.abs(x).max(); 
        best=None
        for _ in range(6):
            p=encode(y,name,q); d=load(p,1); e=t-db(np.abs(d).max())
            if best is None or abs(e)<best[0]: best=(abs(e),y)
            if abs(e)<.12: break
            y=y*10**(e/20)
        if best[0]>.2:                      # the codec moves short peaks about: try a fine grid of levels
            y0=best[1]
            for g in np.arange(-1.0,1.01,.08):
                y=y0*10**(g/20); d=load(encode(y,name,q),1); e=t-db(np.abs(d).max())
                if abs(e)<best[0]: best=(abs(e),y)
                if best[0]<.1: break
        if abs(e)>best[0]: p=encode(best[1],name,q); d=load(p,1)
        lev=db(np.abs(d).max()); lt='dBFS peak'; ch=1
    else:
        t={'bed':-30,'loop':-26,'music':-20,'sting':-20}[kind]; ch=1 if kind=='loop' else 2
        if ch==1: x=mono(x)
        y=x*10**((t-lufs(x))/20); lim=False
        for _ in range(4):
            if db(np.abs(y).max())>-1.0: y=limit(y,-1.2); lim=True
            p=encode(y,name,q); d=load(p,ch); e=t-lufs(d)
            if abs(e)<.15: break
            y=y*10**(e/20)
        if kind in('bed','loop') and seam(d)>.7:     # the codec can leave a tiny kink at the file's ends: start the loop elsewhere
            c=[(seam(d),0)]
            for k in range(1,13):
                sh=int(len(y)*k/13); dd=load(encode(np.roll(y,-sh,0),name,q),ch); c.append((seam(dd),sh))
                if c[-1][0]<.4: break
            sh=min(c)[1]; p=encode(np.roll(y,-sh,0) if sh else y,name,q); d=load(p,ch)
            if sh: changes+='; loop started %.1f s later so that the codec leaves no kink at the join'%(sh/SR)
        if lim: changes+='; rare peaks limited to -1 dBFS'
        lev=lufs(d); lt='LUFS'
    row=dict(file=name+'.ogg',kind=kind,seconds=round(len(d)/SR,3),bytes=os.path.getsize(p),level=round(float(lev),2),level_type=lt,source_title=src['title'],author=src['author'],source_page=src['page'],licence=src['lic'],licence_url=src['licurl'],download_date=src.get('date') or time.strftime('%Y-%m-%d',time.gmtime()),changes=changes,evidence=evidence)
    manifest(row); return row
def manifest(row=None,drop=None):
    rows={}
    if os.path.exists(MAN):
        with open(MAN,newline='') as f:
            for r in csv.DictReader(f): rows[r['file']]=r
    if row: rows[row['file']]=row
    if drop: rows.pop(drop,None)
    with open(MAN+'.tmp','w',newline='') as f:
        w=csv.DictWriter(f,COLS); w.writeheader(); [w.writerow(rows[k]) for k in sorted(rows)]
    os.replace(MAN+'.tmp',MAN)
IT={'S':('USC Cinema / Sunset Editorial (SSE) collection','CC0'),'R':('USC Cinema "Red Library" collection','CC0')}
def src_ia(item,name,author=None,lic='CC0 1.0',licurl=CC0):
    if author is None: author='USC Cinematic Arts / Sunset Editorial collection (Internet Archive)' if item.startswith(('SSE_','Red_')) else {'designers-choice-complete':"Nicholas A. Judy (The Designer's Choice)"}[item]
    return dict(title=os.path.splitext(os.path.basename(name))[0].replace('_Nicholas Judy_TDC','').replace('_CS_USC',''),author=author,page='https://archive.org/details/'+item,lic=lic,licurl=licurl)
def feats(x):
    return 'dur %.2fs centroid %.0fHz rolloff95 %.0fHz'%(len(x)/SR,centroid(x),rolloff(x))
