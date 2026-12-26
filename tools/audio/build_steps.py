import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
from scan import find
def cut(x,t,dur,hpf=60,red=10,noise=None,th=-45,fade=.05,pre=.03):
    a=max(0,int((t-pre)*SR)); s=x[a:int((t+dur)*SR)].copy()
    if red: s=denoise(s,noise if noise is not None else quietest(x),red)
    s=hp(s,hpf); s=trim(s,th); return tail(s,-42,fade)
def snr(x,t,dur,fl): e,h=env(x[int(t*SR):int((t+dur)*SR)]); return e.max()-fl
SETS={ # name:(item,substring,[times],window s,hp,shelf dB above 2 kHz)
 'dirt':('Red_Library_Footsteps_4','Deep Dirt',[3.63,4.70,5.80,6.79,17.36],.42,55,5),
 'gravel':('Red_Library_Footsteps_3','11-03-Walking on Gravel',[0.28,1.05,1.96,2.92,3.91],.36,55,2),
 'grass':('designers-choice-complete','Footsteps, On Grass',[2.19,2.78,3.91,6.06,6.62],.36,70,-5),
 'wood':('Red_Library_Footsteps_1','10-24',[1.20,1.84,3.98,5.50,7.30],.38,50,0),
 'metal':('Red_Library_Footsteps_2','Metal Staircase',[1.20,1.72,2.24,2.77,4.89],.40,60,2),
 'concrete':('designers-choice-complete','Footsteps On Concrete',[1.66,2.89,4.29,5.58,6.71],.28,70,0),
 'water':('designers-choice-complete','Cold Puddle',[1.73,5.00,8.91,10.16,11.95],.40,70,0),
 'snow':('designers-choice-complete','Footsteps, Snow',[3.36,6.56,8.52,13.38,14.75],.38,90,-2)}
def main(only=None):
    for k,(item,sub,ts,w,h,sh) in SETS.items():
        if only and k not in only: continue
        n=find(item,sub)[0]; x=load(ia(item,n)); e,_=env(x); fl=np.percentile(e,15); q=quietest(x)
        for i,t in enumerate(ts,1):
            y=cut(x,t,w,h,10,q,th=-26 if k in('water','concrete') else -45); y=shelf(y,2000,sh) if sh else y
            y=tail(y,-42,.05)
            r=save(y,'step_%s_%d'%(k,i),'step',src_ia(item,n),'cut at %.2f s; spectral noise reduction 10 dB; high-pass %d Hz%s; trimmed, faded, peak set'%(t,h,'; shelf %+d dB above 2 kHz'%sh if sh else ''),
              'single step: onset SNR %.0f dB; %s; voiced share %.2f'%(snr(x,t,w,fl),feats(y),voiced(y)))
            print(r['file'],r['seconds'],r['level'],r['evidence'])
if __name__=='__main__': main(sys.argv[1:])
