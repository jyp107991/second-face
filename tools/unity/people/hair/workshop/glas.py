import sys,os,numpy as np
S='/tmp/claude-0/s/249632833858/scratchpad/n4/tools/unity/people'; sys.path.insert(0,S); import eyewear as E
Z=np.load(sys.argv[1]); sh,say=E.glasses(Z['own_F3_P'].astype(float),Z['own_F3_T']); r=sh.done(); P,C,T=r[0],r[2],r[6]; np.savez(sys.argv[2],P=P+[0,.0005,.0091]+np.array([0,1.6121,.0294]),C=C,T=np.asarray(T).reshape(-1,3)); print(say,len(P),'arms out to mm',abs(P[:,0]).max()*1000)
