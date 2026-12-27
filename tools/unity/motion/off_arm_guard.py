"""off_arm_guard.py <clip.fbx> <guard.fbx> <out.fbx> <new name> [plain]: a captured clip with its left arm (shoulder, upper arm, forearm, hand) as the guard's loop holds it, key for key (30 a second).
Both clips are of one skeleton (checked: every bone's rest, parent and name). Nothing else of the clip is touched. 'plain' writes the clip back unchanged (the writer's own check)."""
import struct,zlib,sys
import numpy as np
ARM=('LeftShoulder','LeftUpperArm','LeftLowerArm','LeftHand')
SC={'Y':'<h','C':'<?','I':'<i','F':'<f','D':'<d','L':'<q'}; AR={'f':'<f4','d':'<f8','l':'<i8','i':'<i4','b':'?'}
class N:
    __slots__=('name','props','kids','sentinel')
def read(p):
    b=open(p,'rb').read(); ver=struct.unpack('<I',b[23:27])[0]; big=ver>=7500; H='<QQQ' if big else '<III'; hz=struct.calcsize(H)
    def node(pos):
        end,n,pl=struct.unpack(H,b[pos:pos+hz]); pos+=hz; ln=b[pos]; pos+=1; name=b[pos:pos+ln]; pos+=ln
        if end==0: return None,pos
        x=N(); x.name=name; x.props=[]; x.kids=[]; x.sentinel=False; q=pos
        for _ in range(n):
            t=chr(b[q]); q+=1
            if t in SC: z=struct.calcsize(SC[t]); x.props.append([t,b[q:q+z]]); q+=z
            elif t in 'SR': z=struct.unpack('<I',b[q:q+4])[0]; q+=4; x.props.append([t,b[q:q+z]]); q+=z
            else: c,enc,z=struct.unpack('<III',b[q:q+12]); q+=12; x.props.append([t,(c,enc,b[q:q+z])]); q+=z
        assert q==pos+pl; pos=q
        while pos<end:
            k,pos=node(pos)
            if k is None: x.sentinel=True; break
            x.kids.append(k)
        assert pos==end,(name,pos,end); return x,end
    out=[]; pos=27
    while True:
        k,pos=node(pos)
        if k is None: break
        out.append(k)
    return b[:27],ver,out,b[pos:]
def write(p,head,ver,nodes,foot):
    big=ver>=7500; H='<QQQ' if big else '<III'; hz=struct.calcsize(H); o=bytearray(head)
    def put(x):
        at=len(o); o.extend(b'\0'*hz); o.append(len(x.name)); o.extend(x.name); a=len(o)
        for t,v in x.props:
            o.append(ord(t))
            if t in SC: o.extend(v)
            elif t in 'SR': o.extend(struct.pack('<I',len(v))); o.extend(v)
            else: o.extend(struct.pack('<III',v[0],v[1],len(v[2]))); o.extend(v[2])
        pl=len(o)-a
        for k in x.kids: put(k)
        if x.sentinel: o.extend(b'\0'*(hz+1))
        o[at:at+hz]=struct.pack(H,len(o),len(x.props),pl)
    for x in nodes: put(x)
    o.extend(b'\0'*(hz+1))
    # the footer: its 16 bytes and 4 zeros, zeros to a round 16, the version, 120 zeros, the mark
    o.extend(foot[:20]); pad=((len(o)+15)&~15)-len(o); o.extend(b'\0'*(pad or 16)); o.extend(foot[-(4+120+16):])
    open(p,'wb').write(o)
def arr(pr):
    t,(c,enc,d)=pr; return np.frombuffer(zlib.decompress(d) if enc else d,AR[t])
def setarr(pr,v):
    t,(c,enc,d)=pr; raw=np.asarray(v,AR[t]).tobytes(); pr[1]=(len(v),enc,zlib.compress(raw,1) if enc else raw)
def kid(x,n): return next(k for k in x.kids if k.name==n)
def scene(nodes):
    obj=next(k for k in nodes if k.name==b'Objects'); con=next(k for k in nodes if k.name==b'Connections'); q=lambda pr:struct.unpack(SC[pr[0]],pr[1])[0]
    models={q(o.props[0]):o for o in obj.kids if o.name==b'Model'}; cur={q(o.props[0]):o for o in obj.kids if o.name==b'AnimationCurve'}; nod={q(o.props[0]) for o in obj.kids if o.name==b'AnimationCurveNode'}
    name={i:o.props[1][1].split(b'\0')[0].decode() for i,o in models.items()}; par={}; cn={}; cc={}
    for c in con.kids:
        a,b=q(c.props[1]),q(c.props[2]); t=c.props[0][1]
        if t==b'OO' and a in models and b in models: par[name[a]]=name[b]
        if t==b'OP' and a in nod and b in models: cn[(name[b],c.props[3][1].decode())]=a
        if t==b'OP' and a in cur and b in nod: cc[(b,c.props[3][1].decode())]=cur[a]
    rest={}
    for i,o in models.items():
        rest[name[i]]={k.props[0][1].decode():[round(struct.unpack('<d',v)[0],4) for t,v in k.props[4:] if t=='D'] for k in kid(o,b'Properties70').kids if k.props[0][1] in(b'Lcl Translation',b'Lcl Rotation',b'PreRotation',b'Lcl Scaling')}
    def curve(bone,axis,kind='Lcl Rotation'): return cc.get((cn.get((bone,kind)),'d|'+axis))
    return name,par,rest,curve,cn
if __name__=='__main__':
    src,guard,out,new=sys.argv[1:5]; head,ver,nodes,foot=read(src)
    old=src.split('/')[-1][:-4]
    if 'plain' in sys.argv[5:]: write(out,head,ver,nodes,foot); print('same bytes as read:',open(src,'rb').read()==open(out,'rb').read()); sys.exit()
    _,_,gn,_=read(guard); gname=guard.split('/')[-1][:-4]
    name,par,rest,curve,cn=scene(nodes); _,gpar,grest,gcurve,gcn=scene(gn)
    ren=lambda s:'root' if s in(old,gname) else s
    A={ren(k):v for k,v in rest.items()}; B={ren(k):v for k,v in grest.items()}
    assert set(A)==set(B) and {ren(k):ren(v) for k,v in par.items()}=={ren(k):ren(v) for k,v in gpar.items()},'not one skeleton'
    far=max((abs(x-y) for k in A for f in A[k] for x,y in zip(A[k][f],B[k].get(f,[9e9]*3)) if k!='root'),default=0); print('the two skeletons rest within',far)
    assert far<0.06,'the rests differ'
    for bone in ARM:
        assert not any(k[0]==bone and k[1]!='Lcl Rotation' and gcurve(bone,'X',k[1]) is not None and np.ptp(arr(kid(gcurve(bone,'X',k[1]),b'KeyValueFloat').props[0]))>1e-4 for k in gcn),bone+' is moved by more than its turn'
        for ax in 'XYZ':
            c=curve(bone,ax); g=arr(kid(gcurve(bone,ax),b'KeyValueFloat').props[0]); v=kid(c,b'KeyValueFloat').props[0]; n=len(arr(v)); m=len(g)-1
            assert abs(g[0]-g[-1])<0.05,'the guard is no loop'
            setarr(v,[g[i%m] for i in range(n)])
            df=[k for k in c.kids if k.name==b'Default']
            if df: df[0].props[0][1]=struct.pack('<d',float(g[0]))
    def rename(x):
        for pr in x.props:
            if pr[0]=='S' and old.encode() in pr[1]: pr[1]=pr[1].replace(old.encode(),new.encode())
        for k in x.kids: rename(k)
    for x in nodes: rename(x)
    write(out,head,ver,nodes,foot); print('written',out,len(open(out,'rb').read()))
