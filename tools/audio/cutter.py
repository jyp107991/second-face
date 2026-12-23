"""spec-driven one-shot cutter. A part = (source, t, dur, opts); a name = one or more parts mixed (all from the named source files)."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
from scan import find
import sb
_c={}
def source(s):
    """'item|substr' (archive.org), 'sb:slug' or 'fsd:id' -> samples, src dict"""
    if s in _c: return _c[s]
    if s.startswith('nps:'):
        f=s[4:]; p=os.path.join(RAW,'nps',f+'.mp3')
        if not os.path.exists(p): fetch('https://www.nps.gov/nps-audiovideo/legacy/mp3/imr/avElement/%s.mp3'%f,p)
        r=dict(title='Coyotes Howling, near Blacktail Pond (%s)'%f,author='National Park Service & MSU Acoustic Atlas / Jennifer Jerrett',page='https://www.nps.gov/yell/learn/photosmultimedia/sounds-coyote.htm',lic='Public domain (National Park Service)',licurl='https://www.nps.gov/yell/learn/photosmultimedia/soundlibrary.htm')
    elif s.startswith('fsd:'):
        import fsd; p,r=fsd.get_fsd(s[4:])
    elif s.startswith('sb:'):
        r=sb.src_sb(s[3:]); p=sb.get_sb(s[3:])[0]
    else:
        item,sub=s.split('|'); f=[n for n in find(item,sub) if not n.lower().endswith(('.mp3','.png','.afpk','.xml'))]
        if not f: raise SystemExit('no file for '+s)
        r=src_ia(item,f[0],author=AUTH.get(item)); p=ia(item,f[0])
    x=load(p,1); _c[s]=(x,r); return _c[s]
AUTH={'wood-hit-1':'Ayetherah','ayetherah-dust-grass-v1':'Ayetherah','Djt002-Graphite412FoleyAndProductionTools':'graphite412'}
def part(s,t,dur,lim=0,hpf=60,lpf=None,nr=10,sh=0,shf=2000,rate=1.0,pre=.012,th=-45,tl=-45,fade=.06,low=0,lof=150,glide=None,fin=0):
    x,r=source(s); a=max(0,int((t-pre)*SR)); b=min(len(x),int((t+dur)*SR)); y=x[a:b].copy(); ch='cut %.2f-%.2f s'%(a/SR,b/SR)
    e,_=env(x); sn=env(y)[0].max()-np.percentile(e,15)
    if nr and sn<58: y=denoise(y,quietest(x),nr); ch+='; noise reduction %d dB'%nr
    if hpf: y=hp(y,hpf); ch+='; high-pass %d Hz'%hpf
    if lpf: y=lp(y,lpf); ch+='; low-pass %d Hz'%lpf
    if sh: y=shelf(y,shf,sh); ch+='; %+d dB above %d Hz'%(sh,shf)
    if low: y=shelf(y,lof,low,'low'); ch+='; %+d dB below %d Hz'%(low,lof)
    if rate!=1:
        from fractions import Fraction
        f=Fraction(1/rate).limit_denominator(100); y=signal.resample_poly(y,f.numerator,f.denominator); ch+='; pitch and speed x%.2f'%rate
    if glide:
        u=np.linspace(0,1,int(len(y)/np.sqrt(glide[0]*glide[1]))); f=glide[0]*(glide[1]/glide[0])**u; k=np.cumsum(f); k=k/k[-1]*(len(y)-1); y=np.interp(k,np.arange(len(y)),y); ch+='; pitch slid from x%.2f to x%.2f'%glide
    if lim: m=np.abs(y).max(); y=limit(y/m*10**(lim/20),0.0); ch+='; opening spike limited %d dB'%lim
    y=trim(y,th); y=tail(y,tl,fade)
    if fin: y=fadein(y,fin); ch+='; fade in %.1f s'%fin
    if fade>.3: ch+='; fade out %.1f s'%fade
    return y,r,ch,sn
def make(name,kind,parts,note='',maxd=None,fadeend=None):
    """parts: list of (src,t,dur,opts) ; opts may hold gain (dB) and delay (s)"""
    ys=[];chs=[];srcs=[];sn=[]
    for s,t,d,o in parts:
        o=dict(o); g=o.pop('gain',0); dl=o.pop('delay',0); y,r,c,q=part(s,t,d,**o); y=y/np.abs(y).max()*10**(g/20); ys.append((y,dl)); sn.append(q)
        chs.append(c+('' if len(parts)==1 else '; layered at %+d dB, %.3f s'%(g,dl))); srcs.append(r)
    n=max(len(y)+int(dl*SR) for y,dl in ys); z=np.zeros(n)
    for y,dl in ys: k=int(dl*SR); z[k:k+len(y)]+=y
    if maxd: z=z[:int(maxd*SR)]; z=fadeout(z,fadeend or min(.15,maxd/3)); chs.append('shortened to %.2f s'%maxd)
    f=sorted({q[0][4:] for q in parts if q[0].startswith('fsd:')})
    if f: note+='; the recording taken from the FSD50K dataset (doi 10.5281/zenodo.4060432), clip '+', '.join(f)
    src=dict(srcs[0]); ti=[]; [ti.append(r['title']) for r in srcs if r['title'] not in ti]
    assert len({r['lic'] for r in srcs})==1,(name,srcs); au=[]; [au.append(r['author']) for r in srcs if r['author'] not in au]; src['author']=' ; '.join(au)
    pg=[]; [pg.append(r['page']) for r in srcs if r['page'] not in pg]; src['title']=' + '.join(ti); src['page']=' ; '.join(pg)
    chs=(' | '.join('%s: %s'%(r['title'],c) for r,c in zip(srcs,chs)) if len(parts)>1 else '; '.join(chs))+'; mono, trimmed to 5 ms, faded, peak set'
    r=save(z,name,kind,src,chs,'SNR %s dB; %s; voiced share %.2f%s'%('/'.join('%.0f'%q for q in sn),feats(z),voiced(z),('; '+note) if note else ''))
    rm=env(z/np.abs(z).max(),.05,.01)[0].max()-3; print('%-18s %5.2fs %6.1f rms50 %.0f SNR %s  c%.0f r%.0f v%.2f'%(name,r['seconds'],float(r['level']),rm,'/'.join('%.0f'%q for q in sn),centroid(z),rolloff(z),voiced(z)),flush=True)
def run(S,only):
    for n,(k,p,*rest) in S.items():
        if only and not any(n.startswith(o) for o in only): continue
        try: make(n,k,p,*rest)
        except Exception as e: print('FAIL',n,repr(e)[:300],flush=True)
