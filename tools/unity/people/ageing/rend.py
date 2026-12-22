import sys, os, ctypes; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bake import *
SO=A+'work/raster.so'
if not os.path.exists(SO):
    import subprocess; subprocess.check_call(['cc','-O3','-ffast-math','-shared','-fPIC','-o',SO,HERE+'raster.c','-lm'])
L_=ctypes.CDLL(SO); F=lambda a:a.ctypes.data_as(ctypes.POINTER(ctypes.c_float)); I=lambda a:a.ctypes.data_as(ctypes.POINTER(ctypes.c_int))
c32=lambda a:np.ascontiguousarray(a,np.float32); un=lambda v:np.asarray(v,float)/np.linalg.norm(v)
def mesh(n,ks,folder='heads/'):
    h=np.load(A+folder+n+'.npz'); V=h['V'].astype(np.float32).copy()
    for k,w in (ks or {}).items():
        if 'key_'+k in h.files: V+=w*h['key_'+k]
    tri=np.concatenate([h['ht'],h['ot']]) if len(h['ot']) else h['ht']; uv=np.concatenate([h['huv'],h['ouv']]) if len(h['ot']) else h['huv']; N=np.concatenate([h['hn'],h['on']]) if len(h['ot']) else h['hn']
    if ks:                                                              # normals turned with the shape: old corner normal + (new less old smooth normal)
        def sm(P):
            f=np.cross(P[tri[:,1]]-P[tri[:,0]],P[tri[:,2]]-P[tri[:,0]]); s=np.zeros_like(P); [np.add.at(s,tri[:,k],f) for k in range(3)]; return s/np.maximum(np.linalg.norm(s,axis=1,keepdims=True),1e-12)
        d=(sm(V)-sm(h['V'].astype(np.float32)))[tri]; N=N+d; N/=np.maximum(np.linalg.norm(N,axis=-1,keepdims=True),1e-9)
    return V,tri,uv,N,np.r_[np.zeros(len(h['ht']),np.int32),np.ones(len(h['ot']),np.int32)].astype(np.int32)
def draw(n,r=None,ks=None,yaw=0.,W=300,H=375,ss=2,target=(0,0,-.03),lens=1.55,folder='heads/'):
    V,tri,uv,N,mat=mesh(n,ks,folder); fw=np.array([0,-1.,0]); a=np.radians(yaw); d=np.array([np.sin(a),-np.cos(a),0]); O=np.array(target)+d*.95+[0,0,.01]
    B=un(O-np.array(target)); Rr=un(np.cross([0,0,1],B)); U=np.cross(B,Rr); w,hh=W*ss,H*ss; cam=c32(np.r_[Rr,U,B,O,hh*lens*1.55])
    key=un([.55,-1.,.55]); li=c32(np.r_[key,1.05,un([-.8,-1,.1]),.30,un([-.4,.9,.6]),.5]); LR=un(np.cross([0,0,1],key)); LU=np.cross(key,LR); S=900
    col=lin(r['col']) if r else lin(tex(n)); nrm=r['nrm'] if r else tex(n,'head_normal'); f=file(n,'opacity_color')
    card=(r or {}).get('card'); 
    if card is None: card=np.asarray(Image.open(f).convert('RGBA'),np.float32)/255 if f else np.zeros((4,4,4),np.float32)
    card=np.concatenate([lin(card[...,:3]),card[...,3:]],-1); out=np.zeros((hh,w,4),np.float32); sh=np.zeros((S,S),np.float32)
    P3,N3,UV,M,co,nm,ca,lc=c32(V[tri]),c32(N),c32(uv),np.ascontiguousarray(mat),c32(col),c32(nrm),c32(card),c32(np.r_[LR,LU,key])
    L_.render(len(tri),F(P3),F(N3),F(UV),I(M),F(cam),w,hh,F(co),co.shape[1],co.shape[0],F(nm),nm.shape[1],nm.shape[0],F(ca),ca.shape[1],ca.shape[0],F(li),F(out),F(sh),S,F(lc),ctypes.c_float(S/.42))
    x=out[...,:3]*out[...,3:]+(1-out[...,3:])*np.array([.055,.057,.06],np.float32); x=x.reshape(H,ss,W,ss,3).mean((1,3)); x=x*.82; x=np.where(x>.6,.6+.4*np.tanh((x-.6)/.4),x); return (srgb(x)*255+.5).astype(np.uint8)
def aged(n,y): r=bake(n,y,shipped('m' if P[n]['male'] else 'f')); return r,keys(n,y)
def row(n,ref=None,years=(0,19,41),yaws=(0,35),**k):
    v=[(None,None) if y==0 else aged(n,y) for y in years]; ims=[draw(n,r,ks,yaw=w,**k) for w in yaws for r,ks in v]
    if ref: ims+=[draw(ref,yaw=w,**k) for w in yaws]
    return np.concatenate(ims,1)
def sheet(rows,out,refs=None,**k):
    from PIL import ImageDraw
    a=[]
    for i,n in enumerate(rows):
        m=row(n,refs[i] if refs else None,**k); s=Image.new('RGB',(m.shape[1],14),'white'); d=ImageDraw.Draw(s); d.text((3,1),f"{n}  {P[n]['people']}, looks {P[n]['age']}: as shipped, +19, +41 (front, three-quarter)"+(f";  library's own: {refs[i]}, {P[refs[i]]['age']}" if refs else ''),fill='black'); a+=[np.asarray(s),m]
    Image.fromarray(np.concatenate(a,0)).save(A+'out/'+out,quality=90)
if __name__=='__main__': sheet(sys.argv[2].split(','),sys.argv[1],refs=sys.argv[3].split(',') if len(sys.argv)>3 else None)
