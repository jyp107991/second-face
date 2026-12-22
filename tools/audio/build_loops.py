import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
import bed as B; from build_beds import join,tones
def lp1(name,x,src,ch,N,X,hpf=50,lpf=None,sh=0,shf=2000,nr=0,tonal=False,note=''):
    """x mono, at least N+X s (plus .1 s when tonal)"""
    if nr: x=denoise(x,quietest(x,.4),nr); ch+='; noise reduction %d dB'%nr
    x=hp(x,hpf); ch+='; high-pass %d Hz'%hpf
    if lpf: x=lp(x,lpf); ch+='; low-pass %d Hz'%lpf
    if sh: x=shelf(x,shf,sh); ch+='; %+d dB above %d Hz'%(sh,shf)
    y=loop_tonal(x,N*SR,X*SR) if tonal else loop(x,N*SR,X*SR); a,b,c=join(y)
    ev='level steady within %.1f dB; onset spread %.1f dB; voiced share %.2f; centroid %.0f Hz; join step %.2f of the 99.9th centile, level step %.1f dB against %.1f dB inside; %s'%(np.ptp([lufs(y[k:k+SR]) for k in range(0,len(y)-SR,SR)]),np.std(env(y,.05,.02)[0]),voiced(y),centroid(y),a,b,c,note)
    r=save(y,name,'loop',src,ch+'; mono; seamless with a %g s %s'%(X,'phase-matched linear crossfade' if tonal else 'equal-power crossfade'),ev); print('%-18s %4.1fs %6.1f %5.0fkB | %s'%(name,r['seconds'],r['level'],r['bytes']/1e3,ev),flush=True)
def aporee(i,t,d): p,s,_=B.get(i); return load(p,1,start=t,dur=d),s,'cut %.1f-%.1f s'%(t,t+d)
from scan import find
def ar(item,sub,t,d): n=find(item,sub)[0]; return load(ia(item,n),1,start=t,dur=d),src_ia(item,n),'cut %.1f-%.1f s'%(t,t+d)
def L(name,item,sub,t,N,X,**k): lp1(name,*ar(item,sub,t,N+X+.2),N,X,**k)
OURS=dict(title='synthesised (tools/build_loops.py, seed 7)',author='ours',page='tools/build_loops.py',lic='ours (made for this library)',licurl='')
def static():
    r=np.random.default_rng(7); N=10; n=(N+2)*SR; w=signal.sosfilt(signal.butter(2,[250,3600],'band',fs=SR,output='sos'),r.standard_normal(n)); t=np.arange(n)/SR
    f=lp(r.standard_normal(n),1.2,2); f=np.clip(f/(2*f.std()),-1,1); w=w/w.std()*(1+.5*f)
    c=np.zeros(n); k=r.integers(0,n-400,int(14*(N+2))); c[k]=r.exponential(1,len(k))*r.choice([-1,1],len(k)); c=signal.sosfilt(signal.butter(2,[500,5000],'band',fs=SR,output='sos'),c); c/=np.abs(c).max()
    d=lp(r.standard_normal(n),.4,2); d=np.clip(d/(2*d.std()),-1,1); h=np.sin(2*np.pi*np.cumsum(1150+130*d)/SR)*(.10+.08*np.roll(f,SR)); m=np.sin(2*np.pi*120*t)*.12
    x=w*.28+c*7+h+m; lp1('loop_radio_static',x,OURS,'band-limited noise 250-3600 Hz, slow fading, crackle, a faint drifting carrier whistle, 120 Hz hum',N,2,hpf=90,note='ours: no station, voice or music can be in it')
def saw():
    n=find('designers-choice-complete','Hand Saw, Looped')[0]; x=load(ia('designers-choice-complete',n),1); best=None
    for T in np.arange(3.2,3.52,.01):
        for a in (0,.05,.1):
            y=loop(x[int(a*SR):],int(T*SR),int(.12*SR)); e=env(np.concatenate([y,y]),.03,.01)[0]; k=len(e)//2; q=abs(e[k-3:k+3].mean()-np.percentile(e,30))
            if best is None or q<best[0]: best=(q,T,a)
    _,T,a=best; x=shelf(hp(x,90),700,10); x=shelf(x,250,-5,'low'); y=loop(x[int(a*SR):],int(T*SR),int(.12*SR)); y=np.tile(y,2); j=join(y)
    r=save(y,'loop_saw','loop',src_ia('designers-choice-complete',n),'the author\'s own loop, joined afresh between strokes (0.12 s equal-power crossfade, %.2f s) and played twice; high-pass 90 Hz; +10 dB above 700 Hz; -5 dB below 250 Hz; mono'%T,'title: hand saw, looped; strokes stand %.0f dB above the gaps; centroid %.0f Hz; voiced share %.2f; join step %.2f of the 99.9th centile, level step %.1f dB against %.1f dB inside'%(np.ptp(np.percentile(env(y,.05,.02)[0],[10,90])),centroid(y),voiced(y),*j)); print(r['file'],r['seconds'],r['level'],r['evidence'])
LP=dict(loop_saw=saw,loop_neon=lambda:lp1('loop_neon',*aporee('aporee_33854_38945',40,10),8,1,hpf=60,sh=6,shf=1500,tonal=True,note='notes: electrical hum of a transformer; steady mains tone'),
 loop_fire=lambda:L('loop_fire','Red_Library_Fire','R09-67',4,16,3,note='title: small crackling fire'),
 loop_generator=lambda:L('loop_generator','SSE_Library_MACHINES','Generator building',2,14,3,note='title: generator building'),
 loop_engine=lambda:L('loop_engine','Red_Library_Machines_1','R16-55',10,14,1,tonal=True,note='title: outdoor small gas engine'),
 loop_stream=lambda:L('loop_stream','SSE_Library_WATER','Mountain stream',3,18,4,note='title: mountain stream gurgling'),
 loop_fan=lambda:L('loop_fan','designers-choice-complete','MCU_Large, Turn On',40,12,2,hpf=60,note='title: large fan, running'),
 loop_steam=lambda:L('loop_steam','SSE_Library_WATER','Steam or air hissing',3,14,3,hpf=150,note='title: steam or air hissing'),
 loop_radio_static=static)
if __name__=='__main__':
    for n in sys.argv[1:]: LP[n]()
