"""A small reader of C3D motion files (markers only; Intel byte order, integer or float), numpy alone. The files are untrusted: sizes are checked.

    python3 -I tools/qa/calibration/c3d.py <file.c3d>
"""
import struct, numpy as np
def load(p):
    b=open(p,'rb').read(); assert b[1]==0x50
    par=(b[0]-1)*512; npts,nana=struct.unpack('<HH',b[2:6]); f0,f1=struct.unpack('<HH',b[6:10]); scale=struct.unpack('<f',b[12:16])[0]; data=(struct.unpack('<H',b[16:18])[0]-1)*512; aper=struct.unpack('<H',b[18:20])[0]; rate=struct.unpack('<f',b[20:24])[0]
    assert b[par+3]==84,b[par+3]
    G={}; P={}; q=par+4
    while True:
        nl,gid=struct.unpack('<bb',b[q:q+2])
        if nl==0: break
        n=abs(nl); name=b[q+2:q+2+n].decode('latin1').upper(); o=q+2+n; nxt=struct.unpack('<h',b[o:o+2])[0]
        if gid<0: G[-gid]=name
        else:
            t=struct.unpack('<b',b[o+2:o+3])[0]; nd=b[o+3]; dims=list(b[o+4:o+4+nd]); d=o+4+nd; c=int(np.prod(dims)) if nd else 1
            raw=b[d:d+abs(t)*c]
            P[(gid,name)]=(t,dims,raw)
        if nxt==0: break
        q=o+nxt
    ids={v:k for k,v in G.items()}
    def get(g,n): return P.get((ids.get(g),n))
    lab=[]; k=1
    while True:
        x=get('POINT','LABELS' if k==1 else f'LABELS{k}')
        if x is None: break
        t,dims,raw=x; w=dims[0]; lab+=[raw[i*w:(i+1)*w].decode('latin1').strip() for i in range(dims[1])]; k+=1
    fr=get('POINT','FRAMES'); n=f1-f0+1
    fl=scale<0; per=npts*4+nana; dt=np.dtype('<f4' if fl else '<i2'); a=np.frombuffer(b,dtype=dt,offset=data,count=((len(b)-data)//dt.itemsize)); n=min(len(a)//per, len(a)//per if n>=65535 or n<1 else n); a=a[:n*per].reshape(n,per)
    x=a[:,:npts*4].reshape(n,npts,4).astype(float); xyz=x[...,:3]*(1.0 if fl else scale); ok=x[...,3]>=0; xyz[~ok]=np.nan
    return {'rate':rate,'labels':lab,'xyz':xyz,'n':n}
if __name__=='__main__':
    import sys
    d=load(sys.argv[1]); print(d['rate'],d['n'],len(d['labels'])); print(d['labels'][:140])
    for l in ('LTOE','LHEE','LANK','LELB','LWRA'):
        i=[k for k,x in enumerate(d['labels']) if x.split(':')[-1]==l]
        if i: v=d['xyz'][:,i[0]]; print(l,np.isnan(v).mean().round(3),np.nanmin(v,0).round(0),np.nanmax(v,0).round(0))
