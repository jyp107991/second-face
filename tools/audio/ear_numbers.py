"""ear_numbers.py FILE... : numbers a listener would notice (silence before the sound, clicks at the ends, clipping, loop join, hum, loudness), one line a file"""
import sys,os,glob; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
def look(p,name=None):
    n=name or os.path.basename(p)[:-4]; ch=2 if n.startswith(('bed_','mus_','sting_')) else 1; x=load(p,ch); m=mono(x); r={}
    long=n.startswith(('bed_','loop_')); a=np.abs(m); pk=a.max(); r['sec']=len(m)/SR; r['peak']=db(pk); r['lufs']=lufs(x)
    e,h=env(m,.005,.001); th=e.max()-35; on=np.argmax(e>th)*h/SR; r['head_ms']=on*1000 if not long else 0
    # a click at the ends: the level of the very first/last 1 ms against the file's peak
    r['start_db']=db(a[:44].max()/pk); r['end_db']=db(a[-44:].max()/pk)
    # clipping: 4 or more samples in a row within 1.5% of the peak, where the wave is cut flat: a round top is about 3.2 times as wide at 85% of the peak
    r['clip_run']=0
    for q in np.split(np.nonzero(a>=pk*.985)[0],np.nonzero(np.diff(np.nonzero(a>=pk*.985)[0])>1)[0]+1):
        if len(q)<4: continue
        l=q[0]; k=q[-1]; g=np.sign(m[l])
        while l>0 and m[l-1]*g>=pk*.85: l-=1
        while k<len(m)-1 and m[k+1]*g>=pk*.85: k+=1
        if (k-l+1)/len(q)<1.8: r['clip_run']=max(r['clip_run'],len(q))
    if long: r['seam']=seam(x)
    # hum: 50/60 Hz comb over its neighbourhood, dB
    if len(m)>SR*2:
        f,P=signal.welch(m,SR,nperseg=SR); q=0
        for b in(50,60):
            v=[]
            for k in(1,2,3,4,5):
                c=b*k; pkk=P[c-1:c+2].max(); nb=np.median(np.r_[P[c-12:c-3],P[c+4:c+13]]); v.append(db(np.sqrt(pkk/nb)))
            q=max(q,np.median(v))
        r['hum_db']=q
    # bandwidth
    r['roll95']=rolloff(m); r['cent']=centroid(m)
    # onsets within the file (rounds of a burst)
    ev,_=events(m,prom=5,dist=.045); r['onsets']=sum(1 for q in ev if q[2]>r['peak']-12); return r
if __name__=='__main__':
    for p in sorted(sys.argv[1:]):
        n=os.path.basename(p)[:-4]; r=look(p); print('%-20s'%n,' '.join('%s %.4g;'%(k,v) for k,v in r.items()),flush=True)
