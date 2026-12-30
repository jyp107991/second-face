"""yoke.py -- <finished person.fbx> <out.fbx> <head picture>: the last step for a head whose long moulded hair hid the back of the neck (own_F3, Female_Adult_08): there the library has no neck between
the hairline and the shirt, the shirt lies open 9 cm down the back, and small slits stand between neck and collar. With hair to the collar the game would show nothing there.
Adds, in the person's own two pictures: skin down the back of the neck, from its open edge to under the shirt; cloth from the shirt's edge up to where a collar lies; skin over the slits.
Everything is laid over what is there and nothing of it is moved. The shadow of the old hair on the shirt's picture goes first (cloth.py). Lengths in mm, from between the eyes; y is to the back."""
import bpy,sys,bmesh,numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
a=sys.argv[sys.argv.index('--')+1:]; COLLAR=float(a[3]) if len(a)>3 else -158.
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=a[0]); arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); md=me.data
eye=(arm.matrix_world@arm.data.bones['Bip01 LEye'].head_local+arm.matrix_world@arm.data.bones['Bip01 REye'].head_local)/2; M=me.matrix_world; Mi=M.inverted(); nm=[m.name.split('.')[0] for m in md.materials]; B,H=[next(n for n,x in enumerate(nm) if x.endswith(e)) for e in ('_body','_head')]
P=np.array([(M@v.co-eye)[:] for v in md.vertices])*1000; K=np.array([p.material_index for p in md.polygons]); back=float(np.sign((arm.matrix_world@arm.data.bones['Bip01 LEye'].head_local).x-(arm.matrix_world@arm.data.bones['Bip01 REye'].head_local).x)); P[:,1]*=back; P[:,0]*=back
T=np.array([p.vertices[:] for p in md.polygons]); LI=np.array([p.loop_indices[:] for p in md.polygons]); ul=md.uv_layers[0].data; UV=np.array([x.uv[:] for x in ul])[LI]; NL=np.array([x.vector[:] for x in md.corner_normals]); R=np.array(M.to_3x3()); R=R/np.cbrt(np.linalg.det(R)); NW=NL@R.T; NW[:,:2]*=back; C=P[T].mean(1)
img=bpy.data.images.load(a[2]); w,h=img.size; px=np.array(img.pixels[:]).reshape(h,w,-1)[...,:3].mean(2); lum=lambda u:px[(u[...,1]%1*(h-1)).astype(int),(u[...,0]%1*(w-1)).astype(int)]
_,wd=np.unique(np.round(P/.12).astype(int),axis=0,return_inverse=True); wd=wd.ravel(); X=np.zeros((wd.max()+1,3)); X[wd]=P
def edges(fs):
    e=np.sort(wd[T[fs]][:,[[0,1],[1,2],[2,0]]].reshape(-1,2),1); e=e[e[:,0]!=e[:,1]]; u,n=np.unique(e,axis=0,return_counts=True); return u[n==1]
def rings(E):
    adj={}
    for p,q in E: adj.setdefault(p,set()).add(q); adj.setdefault(q,set()).add(p)
    seen=set(); out=[]
    for s in adj:
        if s in seen: continue
        st=[s]; c=[]
        while st:
            x=st.pop()
            if x in seen: continue
            seen.add(x); c.append(x); st+=adj[x]
        out.append((c,adj))
    return out
new=[]      # (three points, three uv, three normals, material)
skin=np.where((K==H)&(C[:,2]<-60)&(C[:,2]>-215)&(lum(UV).min(1)>.40))[0]; sv=T[skin].ravel(); su=UV[skin].reshape(-1,2); clear=np.min([lum(su+np.array([x,y])/1024.) for x in (-14,-7,0,7,14) for y in (-14,-7,0,7,14)],0)>.40; sv,su=sv[clear],su[clear]; print('YOKE points of clear skin to borrow from',len(sv)); tree=KDTree(len(sv)); [tree.insert(P[v],i) for i,v in enumerate(sv)]; tree.balance()
# slits by the collar
from mathutils.geometry import tessellate_polygon
slits=0
def slit(lo):
    global slits
    if len(lo)<3: return
    m=X[lo].mean(0); n=np.array([m[0],m[1]-70,60.]); n/=np.linalg.norm(n); slits+=1
    for t in tessellate_polygon([[Vector(X[i]) for i in lo]]):
        q=X[[lo[i] for i in t]]-n*.25; q=q if np.dot(np.cross(q[1]-q[0],q[2]-q[0]),n)>0 else q[::-1]; new.append((q,np.array([su[tree.find(v)[1]] for v in q]),np.repeat(n[None],3,0),H))
for c,adj in rings(edges(np.where((K==H)|(K==B))[0])):
    p=X[c]
    if not(4<=len(c)<=18) or p[:,2].max()>-120 or p[:,2].min()<-215 or np.ptp(p,0).max()>75: continue
    left={tuple(sorted((u,v))) for u in c for v in adj[u]}; loops=[]
    while left:      # (two slits may touch in one point: loop by loop, every edge once)
        u,v=left.pop(); lo=[u,v]
        while lo[-1]!=lo[0]:
            q=next((x for x in adj[lo[-1]] if tuple(sorted((x,lo[-1]))) in left),None)
            if q is None: break
            left.discard(tuple(sorted((q,lo[-1])))); lo.append(q)
            if q in lo[:-1]: loops.append(lo[lo.index(q):-1]); lo=lo[:lo.index(q)+1]
            if len(lo)==1: break
    for lo in loops: slit(lo)
# the back of the neck: phi is the way round, 0 = straight back
AX=70.; phi=np.arange(-78,78.1,6.); at=lambda p:np.degrees(np.arctan2(p[:,0],p[:,1]-AX))
def low_edge(E,sel,f):      # along each direction the edge's own radius and height
    s=X[E]; s=s[sel(s.mean(1))]; r=[]
    for g in phi:
        q=[]
        for u,v in s:
            x,y=at(np.array([u,v]))
            if abs(x-y)<90 and min(x,y)<=g<=max(x,y) and x!=y: w_=u+(v-u)*(g-x)/(y-x); q.append((np.hypot(w_[0],w_[1]-AX),w_[2]))
        r.append(f(q,key=lambda k:k[1]) if q else (np.nan,np.nan))
    return np.array(r)
SH=low_edge(edges(np.where(K==B)[0]),lambda m:(m[:,1]>AX)&(m[:,2]<-125)&(m[:,2]>-240)&(np.abs(m[:,0])<95),min); NK=low_edge(edges(np.where(K==H)[0]),lambda m:(m[:,1]>AX)&(m[:,2]<-85)&(m[:,2]>-200),min)
for g,s,n in zip(phi,SH,NK): print('YOKE way %4.0f  shirt r %.0f z %.0f | neck r %.0f z %.0f'%(g,*s,*n))
ok=np.isfinite(SH[:,0])&np.isfinite(NK[:,0])&(NK[:,1]>SH[:,1]-2); lo_,hi_=np.where(ok)[0][[0,-1]]; phi=phi[lo_:hi_+1]; SH,NK=SH[lo_:hi_+1],NK[lo_:hi_+1]
for j in (0,1): SH[:,j]=np.interp(phi,phi[np.isfinite(SH[:,j])],SH[:,j][np.isfinite(SH[:,j])]); NK[:,j]=np.interp(phi,phi[np.isfinite(NK[:,j])],NK[:,j][np.isfinite(NK[:,j])])
def surf(i,z):      # the line of the back between neck and shirt: steep at the neck, leaning out to the shoulders
    (rn,zn),(rs,zs)=NK[i],SH[i]; t=np.clip((zn-z)/max(zn-zs,1e-6),-.3,1.3); r=rn+(rs-rn)*np.sign(t)*np.abs(t)**1.6; return r
def grid(top,bot,off,rows,mat,uvf):
    G=np.zeros((rows+1,len(phi),3))
    for i,g in enumerate(phi):
        for k in range(rows+1):
            z=top[i]+(bot[i]-top[i])*k/rows; r=surf(i,z)+off(i,z); a_=np.radians(g); G[k,i]=(np.sin(a_)*r,AX+np.cos(a_)*r,z)
    du=np.gradient(G,axis=1); dv=np.gradient(G,axis=0); N=np.cross(du,dv); N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-9; N*=np.sign((N*(G-np.array([0,AX,0]))*[1,1,0]).sum(2,keepdims=True)); return G,N
def put(G,N,U,mat):
    for k in range(G.shape[0]-1):
        for i in range(G.shape[1]-1):
            for t in (((k,i),(k,i+1),(k+1,i)),((k,i+1),(k+1,i+1),(k+1,i))):
                q=np.array([G[x] for x in t]); n=np.array([N[x] for x in t]); u=np.array([U(x,phi[i]+3) for x in t]); f=np.cross(q[1]-q[0],q[2]-q[0])
                if np.linalg.norm(f)<.2: continue
                if f@n.mean(0)<0: q,n,u=q[::-1],n[::-1],u[::-1]
                new.append((q,u,n,mat))
# skin: her own neck's picture from the side, folded over at the edge of what she has
top=NK[:,1]+5; bot=np.minimum(np.maximum(SH[:,1]-4,COLLAR-20),NK[:,1]-2); G,N=grid(top,bot,lambda i,z:-1.2 if z>NK[i,1]-4 else -1.8,10,H,None); sa=np.degrees(np.arctan2(P[sv][:,0],P[sv][:,1]-AX)); edge=np.array([np.abs(sa[(sa*s>0)&(P[sv][:,2]<-85)]).min() for s in (1,-1)]); print('YOKE her neck has skin round to',edge.round())
fold=KDTree(len(sv)); [fold.insert((sa[i],P[v][2]*.8,0),i) for i,v in enumerate(sv)]; fold.balance()
def us(x,side):
    g=phi[x[1]]; s=1 if side>=0 else -1; e=max(edge[0 if s>0 else 1],46.); q=fold.find_n((s*(2*e-abs(g)) if abs(g)<e else g,max(G[x][2],-150.)*.8,0),4); w_=np.array([1/(d+.5) for _,_,d in q]); j=[i for _,i,_ in q]; k=[i for i in j if np.abs(su[i]-su[j[0]]).max()<.06]; w_=w_[[j.index(i) for i in k]]; return (su[k]*w_[:,None]).sum(0)/w_.sum()
put(G,N,us,H); n_skin=len(new)
# gaps behind the ears and at the nape: where a line from the middle of the neck outwards meets nothing of the head, skin lies just under what is round it
from mathutils.bvhtree import BVHTree
hf=np.where(K==H)[0]; add=[(q,m) for q,_,_,m in new if m==H]; vv=[Vector(v) for v in P]+[Vector(v) for q,_ in add for v in q]; ff=[tuple(int(i) for i in T[f]) for f in hf]+[tuple(range(len(P)+3*i,len(P)+3*i+3)) for i in range(len(add))]; bvh=BVHTree.FromPolygons(vv,ff); keep_phi=phi; AY=90.; zz=np.arange(-20,-151,-5.); pp=np.arange(-112,112.1,5.); Rr=np.full((len(zz),len(pp)),np.nan)
for i,z in enumerate(zz):
    for j,g in enumerate(pp):
        d_=Vector((np.sin(np.radians(g)),np.cos(np.radians(g)),0)); hit=bvh.ray_cast(Vector((0,AY,z))+d_*28,d_,75)
        if hit[0] is not None: Rr[i,j]=hit[3]+28
miss=np.isnan(Rr); F_=np.where(miss,np.nanmedian(Rr),Rr)
for _ in range(600):
    pad=np.pad(F_,1,'edge'); F_=np.where(miss,(pad[:-2,1:-1]+pad[2:,1:-1]+pad[1:-1,:-2]+pad[1:-1,2:])/4,Rr)
near_=miss.copy()
for _ in range(1): pad=np.pad(near_,1); near_=pad[1:-1,1:-1]|pad[:-2,1:-1]|pad[2:,1:-1]|pad[1:-1,:-2]|pad[1:-1,2:]
F_=F_-np.where(miss,1.2,2.0); a_=np.radians(pp); G=np.stack([np.sin(a_)*F_,AY+np.cos(a_)*F_,np.repeat(zz[:,None],len(pp),1)],2); N=np.stack([np.repeat(np.sin(a_)[None],len(zz),0),np.repeat(np.cos(a_)[None],len(zz),0),np.zeros(F_.shape)],2); phi=pp; b4=len(new)
def put_gap():
    for k in range(len(zz)-1):
        for i in range(len(pp)-1):
            if not miss[k:k+2,i:i+2].any(): continue
            for t in (((k,i),(k,i+1),(k+1,i)),((k,i+1),(k+1,i+1),(k+1,i))):
                q=np.array([G[x] for x in t]); n=np.array([N[x] for x in t]); u=np.array([us(x,pp[i]+2) for x in t]); f=np.cross(q[1]-q[0],q[2]-q[0])
                if f@n.mean(0)<0: q,n,u=q[::-1],n[::-1],u[::-1]
                new.append((q,u,n,H))
put_gap(); phi=keep_phi; print('YOKE gaps: directions without skin',int(miss.sum()),'of',miss.size,'faces',len(new)-b4); [print('YOKE   z %4.0f '%z+''.join('.' if m else '#' for m in r)) for z,r in zip(zz,miss)]; n_skin=len(new)
# cloth: goes on in the picture where the shirt under it ends
eb=edges(np.where(K==B)[0]); eb=eb[(X[eb].mean(1)[:,2]<-120)&(X[eb].mean(1)[:,2]>-245)]; c,adj=max(rings(eb),key=lambda r:len(r[0])); far=min((i for i in c if X[i][1]>AX+60),key=lambda i:abs(X[i][0])); run=[]
for q in adj[far]:      # from the middle of the back both ways, up to where the edge comes to the neck
    r=[far,q]
    while np.hypot(X[r[-1]][0],X[r[-1]][1]-AX)>83.5 and len(r)<60:
        z=[x for x in adj[r[-1]] if x not in r]
        if not z: break
        r.append(z[0])
    run.append(r)
run=[r if X[r[-1]][0]<0 else None for r in run]+[r for r in run if X[r[-1]][0]>0]; run=[r for r in run if r]; L_=X[run[0][::-1]+run[1][1:]]; d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(L_,axis=0),axis=1))]; g0,g1=at(L_[[0,-1]]); ends=(L_[0],L_[-1]); print('YOKE the shirt\'s edge at the back',len(L_),'points,',d[-1].round(),'mm, from',g0.round(),'to',g1.round())
ss=np.unique(np.r_[np.linspace(0,1,23),d/d[-1]]); ss=ss[np.r_[True,np.diff(ss)>.004]]; ed=np.stack([np.interp(ss*d[-1],d,L_[:,j]) for j in range(3)],1); gg=g0+(g1-g0)*ss; mm=np.abs(2*ss-1); zc=COLLAR+(np.interp(ss,[0,1],[ends[0][2],ends[1][2]])-COLLAR)*mm**2.4
rc=np.array([surf(int(np.abs(phi-g).argmin()),z) for g,z in zip(gg,zc)])+1.8; rc=np.convolve(np.pad(rc,2,'edge'),np.ones(5)/5,'valid'); col=np.stack([np.sin(np.radians(gg))*rc,AX+np.cos(np.radians(gg))*rc,zc],1); col[0],col[-1]=ed[0],ed[-1]
tt=[-.10,0.,.12,.3,.5,.75,1.]; Gc=np.array([ed+(col-ed)*t for t in tt[::-1]]); Gc[-1]-=np.array([0,1.6,0]); du=np.gradient(Gc,axis=1); dv=np.gradient(Gc,axis=0); Nc=np.cross(du,dv); Nc/=np.linalg.norm(Nc,axis=2,keepdims=True)+1e-9; Nc*=np.sign((Nc*(Gc-np.array([0,AX,-230.]))).sum(2,keepdims=True)); phi=gg
cl=np.where((K==B)&(np.abs(C[:,0])<75)&(C[:,2]<SH[:,1].min()+6)&(C[:,2]>SH[:,1].min()-110)&(C[:,1]>90))[0]; Q=P[T[cl]].reshape(-1,3); A=np.c_[Q[:,0],Q[:,2],np.ones(len(Q))]; W=np.linalg.lstsq(A,UV[cl].reshape(-1,2),rcond=None)[0]; print('YOKE the shirt under it: faces',len(cl),'picture fits within px of 1024',(np.abs(A@W-UV[cl].reshape(-1,2)).max(0)*1024).round(1))
bt=np.where((K==B)&(C[:,2]>-260)&(C[:,1]>60))[0]; bv=T[bt].ravel(); bn=NW[LI[bt].ravel()]; bk=KDTree(len(bv)); [bk.insert(P[v],i) for i,v in enumerate(bv)]; bk.balance()
for k in range(Gc.shape[0]):
    for i in range(Gc.shape[1]):
        _,j,d=bk.find(Gc[k,i]); f=np.exp(-(d/9)**2); v=Nc[k,i]*(1-f)+bn[j]*f; Nc[k,i]=v/np.linalg.norm(v)
put(Gc,Nc,lambda x,side:np.array([Gc[x][0],Gc[x][2],1.])@W,B); print('YOKE slits closed',slits,'| skin faces',n_skin,'cloth faces',len(new)-n_skin,'| collar at',COLLAR)
# beside the neck the new skin stands over the shoulder, and from the front one looks at its inner side, which the game does not draw: there it gets an inner side of its own (1.2 mm in: two faces in one place are merged into one)
b4=len(new)
for q,u,n,m in new[:n_skin]:
    c9=q.mean(0)
    if m==H and abs(c9[0])>40 and c9[2]<-112: new.append(((q-n*1.2)[::-1],u[::-1],-n[::-1],H))
print('YOKE inner sides by the shoulders',len(new)-b4)
# into the model, with the weights of the nearest points
nf,nl=len(md.polygons),len(md.loops); o=bmesh.new(); o.from_mesh(md); o.verts.ensure_lookup_table(); dl=o.verts.layers.deform.verify(); lay=o.loops.layers.uv.active; base=[i for i in range(len(P))]; near=KDTree(len(P)); use=np.unique(T[(K==H)|(K==B)]); [near.insert(P[i],int(i)) for i in use]; near.balance(); wt={int(i):dict(o.verts[int(i)][dl].items()) for i in use}; mk={}; NN=[]
un=lambda q:Mi@(Vector((q[0]*back,q[1]*back,q[2]))/1000+eye)
for q,u,n,m in new:
    vs=[]
    for v in q:
        key=(m,)+tuple(np.round(v/.05).astype(int))
        if key not in mk:
            x=o.verts.new(un(v)); mk[key]=x; tot={}
            for _,j,d in near.find_n(Vector(v),4):
                for g,y in wt[j].items(): tot[g]=tot.get(g,0)+y/(d+1.)
            top4=sorted(tot.items(),key=lambda k:-k[1])[:4]; s9=sum(y for _,y in top4)
            for g,y in top4: x[dl][g]=y/s9
        vs.append(mk[key])
    if len(set(vs))<3 or o.faces.get(vs): continue
    f=o.faces.new(vs); f.material_index=m; f.smooth=True
    for l,uu in zip(f.loops,u): l[lay].uv=uu
    NN.append(n)
o.to_mesh(md); o.free(); Rn=np.concatenate(NN); Rn[:,:2]*=back; Rn=Rn@R; assert len(md.loops)==nl+len(Rn); md.normals_split_custom_set([Vector(x).normalized() for x in np.r_[NL,Rn]])
print('YOKE done, triangles',len(md.polygons),'where',nf); bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=a[1],use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
