"""bands.py file... : octave band levels (dB re total) of the loudest 150 ms and of the quietest 250 ms"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
B=[63,125,250,500,1000,2000,4000,8000,14000]
def bands(s):
    f,p=signal.welch(s,SR,nperseg=min(4096,len(s))); return [10*np.log10(p[(f>=b/1.414)&(f<b*1.414)].sum()*(f[1]-f[0])+1e-14) for b in B]
if __name__=='__main__':
    print(' '*46,B)
    for a in sys.argv[1:]:
        x=load(a); e,h=env(x,.05,.01); k=int(np.argmax(e))*h; 
        print('%-46s'%os.path.basename(a)[:46],' '.join('%4.0f'%v for v in bands(x[max(0,k-1000):k+6600])),'| floor',' '.join('%4.0f'%v for v in bands(quietest(x))))
