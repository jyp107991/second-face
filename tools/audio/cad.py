"""cad.py spec ... : onsets and triad of the last 12 s and the first 12 s of a piece (to find stings)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from build_music import *
NN='C C# D D# E F F# G G# A A# B'.split()
def chroma(m):
    S=np.abs(np.fft.rfft(m*np.hanning(len(m)),2**18)); f=np.fft.rfftfreq(2**18,1/SR); k=(f>80)&(f<2000); c=np.zeros(12); np.add.at(c,(np.round(12*np.log2(f[k]/440)).astype(int)+9)%12,S[k]**1.0); return c/c.sum()
def triad(c):
    b=[(c[r]+c[(r+t)%12]+c[(r+7)%12],NN[r]+('' if t==4 else 'm')) for r in range(12) for t in(3,4)]; b=sorted(b)[::-1]; return ' '.join('%s %.2f'%(n,v) for v,n in b[:2])
def ons(m):
    f,t,S=signal.stft(m,SR,nperseg=2048,noverlap=1536); o=np.maximum(np.diff(np.log1p(300*np.abs(S)),axis=1),0).mean(0); o/=o.std(); p,_=signal.find_peaks(o,height=2.2,distance=12); return p*512/SR
if __name__=='__main__':
    for sp in sys.argv[1:]:
        p,s,d=get(sp); x=load(p,2); a,b=ends(x); m=mono(x)[a:b]; L=len(m)/SR
        for nm,t0 in(('end',L-14),('start',0)):
            q=m[int(t0*SR):int((t0+14)*SR)]; o=ons(q); print('%-22s %-5s t0 %.1f onsets %s'%(sp[:22],nm,t0+a/SR,' '.join('%.1f'%v for v in o)))
            print('      ',' | '.join('%d-%d %.0f %s'%(k,k+2,db(np.sqrt((q[k*SR:(k+2)*SR]**2).mean())),triad(chroma(q[k*SR:(k+2)*SR]))) for k in range(0,14,2)))
