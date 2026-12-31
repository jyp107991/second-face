# wear.py <npz>: the goggles at her throat as eyewear.py makes them, for shot.py's WEAR
import sys,os,numpy as np
S='/tmp/claude-0/s/249632833858/scratchpad/n4/tools/unity/people'; sys.path.insert(0,S); os.chdir(S); import eyewear as E
Z=np.load('eyewear_heads.npz'); kw={k:float(v) for k,v in (a.split('=') for a in sys.argv[2:])}; sh,say=E.hung(Z['own_W6_B'].astype(float),Z['own_W6_BT'],Z['own_W6_BS'],E.LENS['own_W6'],**kw); P,N,C,e,M,B,T=sh.done(); np.savez(sys.argv[1],P=P,C=C,T=np.asarray(T).reshape(-1,3)); print(say,len(P),np.asarray(T).size//3)
