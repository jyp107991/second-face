import cv2,sys,numpy as np
# where the hair begins over the middle of the brow, measured on the head's own picture: <npz> <picture> <dark below>
z=np.load(sys.argv[1]); im=cv2.imread(sys.argv[2]).mean(2); n,w=im.shape; P,T,UV,mi=z['P'],z['T'],z['UV'],z['mi']; H=(mi==z['k']) if 'k' in z else (mi==1); H&=~(z['drop'] if 'drop' in z else np.zeros(len(T),bool))
out={}
for t,uv in zip(P[T[H]],UV[H]%1):
    if t[:,1].min()>75 or t[:,2].max()<18: continue
    for a in np.random.default_rng(1).dirichlet([1,1,1],12):
        p=a@t; u=a@uv; out.setdefault((int(round(p[0]/12)),int(p[2]//3)),[]).append(im[min(int((1-u[1])*n),n-1),min(int(u[0]*w),w-1)])
for c in(-4,-3,-2,-1,0,1,2,3,4):
    k=sorted(z_ for (x,z_) in out if x==c); print('x',c*12,' '.join(f"{z_*3}:{np.mean(out[(c,z_)]):.0f}" for z_ in k))
