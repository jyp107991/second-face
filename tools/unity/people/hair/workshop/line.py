import cv2,numpy as np,sys
S='/tmp/claude-0/s/249632833858/scratchpad/hw/'; r=[]
for k,v in enumerate(sys.argv[2:]):
    a=cv2.imread(S+v+'/v.jpg'); a=cv2.resize(a,(520,int(a.shape[0]*520/a.shape[1]))); cv2.rectangle(a,(0,0),(34,34),(60,60,60),-1); cv2.putText(a,chr(65+k),(8,27),0,.9,(255,255,255),2); r.append(a)
h=min(a.shape[0] for a in r); r=[a[:h] for a in r]; cv2.imwrite(S+sys.argv[1],np.vstack([np.hstack(r[i:i+3]) for i in range(0,len(r),3)]),[1,92])
