"""wear_in.py -- <person fbx> <head npz (cap2)> <hair npz> <out folder> <slot>: her reshaped head, the mirrored side and the made hair in the game's own model.
Points not moved keep their own normals and weights; the mirrored side takes its twin's weights, left for right; the hair moves with the scalp under it."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import bpy,bmesh,sys,os,re,numpy as np
from mathutils.bvhtree import BVHTree
from mathutils.interpolate import poly_3d_calc
from mathutils import Vector
from mathutils.kdtree import KDTree
src,hn,gn,out,slot=sys.argv[sys.argv.index('--')+1:][:5]; h=np.load(hn); g=np.load(gn); D=np.load(WORK+'head.npz'); R,mid=D['R'],D['mid']; ps=np.load(WORK+'patch_src.npy')
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); md=me.data; M=np.array(me.matrix_world); Mi=np.linalg.inv(M); nv,nf=len(md.vertices),len(md.polygons); assert nv==len(D['P']) and nf==len(D['T'])
own=lambda X:((X/1000@R+mid)-M[:3,3])@Mi[:3,:3].T; P,T,UV,H=h['P'],h['T'],h['UV'],h['H']; Q=own(P); hm=int(np.unique(D['mi'][H[:nf]])[0]); op=next((i for i,m in enumerate(md.materials) if m.name.endswith('_opacity')),-1)      # (some men's heads have no lashes or wisps of their own)
nl=np.zeros(len(md.loops)*3,'f4'); md.corner_normals.foreach_get('vector',nl); nl=nl.reshape(-1,3).copy(); Lv=np.zeros(len(md.loops),'i4'); md.loops.foreach_get('vertex_index',Lv); uvn=md.uv_layers[0].name
# new normals, a point that sits in the mesh several times counted once
keep=H.copy(); a,b,c=[P[T[keep][:,i]] for i in range(3)]; fn=np.cross(b-a,c-a); key=np.round(P/.04).astype(int); _,w=np.unique(key,axis=0,return_inverse=True); w=w.ravel(); A=np.zeros((w.max()+1,3)); [np.add.at(A,w[T[keep][:,i]],fn) for i in range(3)]; N=A[w]; N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9)
used=np.zeros(len(P),bool); used[np.unique(T[keep])]=True; kt=[KDTree(int(used[:nv].sum())),KDTree(int(used[nv:].sum()))]
for s,t in ((slice(0,nv),kt[0]),(slice(nv,None),kt[1])):
    for i in np.arange(len(P))[s][used[s]]: t.insert(P[i],int(i))
    t.balance()
N1=N.copy()
for i in np.where(used)[0]:                                     # where the two skins lie on each other they are lit alike
    r=(kt[0] if i>=nv else kt[1]).find_n(P[i],4); r=[(j,d) for _,j,d in r if d<5]
    if r: q=N[i]+sum(N[j]*np.exp(-(d/2.5)**2) for j,d in r); N1[i]=q/max(np.linalg.norm(q),1e-9)
near=np.array([used[i] and (i>=nv or (len(P)>nv and bool(kt[1].find(P[i])[2]<5))) for i in range(len(P))]); mv=np.r_[np.linalg.norm(P[:nv]-D['P'],axis=1)>.05,np.ones(len(P)-nv,bool)]|near
toL=lambda X:(lambda y:y/np.maximum(np.linalg.norm(y,axis=1,keepdims=True),1e-9))((X@R)@M[:3,:3]); NL=toL(N1)
bm=bmesh.new(); bm.from_mesh(md); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table(); dl=bm.verts.layers.deform.verify(); uvl=bm.loops.layers.uv[uvn]; tag=bm.faces.layers.int.new('was'); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
for i,f in enumerate(bm.faces): f[tag]=i+1
gi={x.name:x.index for x in me.vertex_groups}; tw={x.index:gi.get(re.sub(r'^(Bip01 )([LR])(?=[A-Z ])',lambda m:m.group(1)+'RL'['LR'.index(m.group(2))],x.name),x.index) for x in me.vertex_groups}
# nothing on the front of a face follows the neck: seven points at one corner of the library's Female_Adult_11's mouth did (a tenth of it) and stuck out as a dark notch when she looked up
n_=0
for i in np.unique(D['T'][D['mi']==hm]):
    if P[i,2]>-76 and P[i,1]<30:
        d=bm.verts[int(i)][dl]; x=sum(d[g_] for g_ in (gi.get('Bip01 Neck'),gi.get('Bip01 Spine2')) if g_ in d)
        if 0<x<.5: [d.__delitem__(g_) for g_ in (gi.get('Bip01 Neck'),gi.get('Bip01 Spine2')) if g_ in d]; d[gi['Bip01 Head']]=d.get(gi['Bip01 Head'],0.)+x; n_+=1
print('FACE points taken off the neck',n_)
for i in range(nv):
    if mv[i] and used[i]: bm.verts[i].co=Vector(Q[i])
xt=np.arange(nv+len(ps),len(P)); xs=np.where(used[:nv])[0]; ps=np.r_[ps,[-1-int(xs[np.linalg.norm(P[xs]-P[i],axis=1).argmin()]) for i in xt]].astype(int); own_=ps<0; ps=np.where(own_,-1-ps,ps); srcw=[dict(bm.verts[int(s)][dl].items()) for s in ps]      # (below nought: her own point, not a mirrored one)
for k,q in enumerate(srcw):
    v=bm.verts.new(Vector(Q[nv+k]))
    for a_,x in q.items(): v[dl][a_ if own_[k] else tw[a_]]=x
bm.verts.index_update(); bm.verts.ensure_lookup_table()
_z=np.load(WORK+'pressed.npz'); _l=np.where(_z['lent'][:nf]|(_z['reuv'][:nf] if 'reuv' in _z else False))[0] if 'lent' in _z else []      # her own faces that were given another place on her picture (press.py): written too, or the change is lost
for j in _l:
    for l,u in zip(bm.faces[int(j)].loops,UV[j]): l[uvl].uv=u
if len(_l): print('IN faces given her own skin',len(_l))
for j in np.where(H)[0]:
    if j<nf: continue
    f=bm.faces.new([bm.verts[int(x)] for x in T[j]]); f.material_index=hm; f.smooth=True; f[tag]=-int(j)
    for l,u in zip(f.loops,UV[j]): l[uvl].uv=u
# what goes: the old side, and the loose wisps and tie of the old hair (brows and lashes stay)
bm.faces.ensure_lookup_table(); gone=[bm.faces[int(j)] for j in np.where((D['mi']==hm)&~H[:nf])[0]]; seen=set(); wis=0
for f0 in bm.faces:
    if f0.material_index!=op or f0 in seen: continue
    st=[f0]; seen.add(f0); isl=[]
    while st:
        f=st.pop(); isl.append(f)
        for v in f.verts:
            for x in v.link_faces:
                if x not in seen and x.material_index==op: seen.add(x); st.append(x)
    c=np.array([D['P'][v.index] for f in isl for v in f.verts]); eye=c[:,2].max()<26 and c[:,2].min()>-26 and c[:,1].max()<30 and np.abs(c[:,0]).max()<62
    if not eye: gone+=isl; wis+=len(isl)
bmesh.ops.delete(bm,geom=gone,context='FACES'); bm.verts.index_update(); left=np.array([[f[tag]]+[v.index for v in f.verts] for f in bm.faces])
bm.to_mesh(md); bm.free(); print('IN old side',int(((D['mi']==hm)&~H[:nf]).sum()),'wisps',wis,'new side',int(H[nf:].sum()))
# normals corner by corner: an untouched point keeps its own
co=np.zeros(len(md.vertices)*3); md.vertices.foreach_get('co',co); co=co.reshape(-1,3); kd=KDTree(len(P)); [kd.insert(Vector(q),i) for i,q in enumerate(Q)]; kd.balance(); was=[x.value for x in md.attributes['was'].data]; CN=np.zeros((len(md.loops),3))
for p,j in zip(md.polygons,was):
    for n_,li in enumerate(p.loop_indices):
        if j>0:
            o=(j-1)*3+n_; v=Lv[o]; CN[li]=NL[v] if mv[v] and used[v] else nl[o]
        else: CN[li]=NL[T[-j][n_]]
md.attributes.remove(md.attributes['was']); md.normals_split_custom_set([tuple(map(float,x)) for x in CN])
# the hair, with an inner side along the hairline: the game draws a face from its front alone, and past the edge of a shell with no inside the background shows between hair and skin
g={k:g[k] for k in g.files}; cap_=int(g['cap']); nh=len(g['V']); sk_=np.unique(T[H&~h['hair']]) if cap_ else np.zeros(0,int); ke=KDTree(len(sk_)); [ke.insert(P[i],int(i)) for i in sk_]; ke.balance(); hem=np.array([ke.find(q)[2]<27 for q in g['V'][:cap_]],bool); fi=g['F'][(g['F']<cap_).all(1)]; fi=fi[hem[fi].any(1)]; vi,iv=np.unique(fi,return_inverse=True); iv=iv.reshape(-1,3)
e_=np.sort(np.r_[iv[:,[0,1]],iv[:,[1,2]],iv[:,[2,0]]],1); ue,ec=np.unique(e_,axis=0,return_counts=True); rim=np.zeros(len(vi),bool); rim[ue[ec==1]]=True; Vi=g['V'][vi].copy()      # it ends 5 mm short of the hairline: past it, it would shade the forehead
for i in np.where(rim)[0]:
    nb=ue[(ue==i).any(1)].ravel(); nb=nb[(nb!=i)&~rim[nb]]
    if len(nb): q_=Vi[nb]-Vi[i]; l_=np.linalg.norm(q_,axis=1); j_=l_.argmin(); Vi[i]=Vi[i]+q_[j_]*min(5/l_[j_],.8)
low=np.r_[np.arange(nh)<cap_,np.ones(len(vi),bool)]; g['F']=np.r_[g['F'],iv[:,::-1]+nh]; g['V']=np.r_[g['V'],Vi-g['N'][vi]*.3]; dk=(577/1024,1-300/1024) if 'neck' in g or 'rows' in g else (352/1024,1-352/1024); g['uv']=np.r_[g['uv'],np.tile(np.array([dk]),(len(vi),1))];      # (its picture: plain hair in shadow, a spot of either sheet that is closed)
g['N']=np.r_[g['N'],g['N'][vi]]; print('IN inner side, triangles',len(fi))
if 'neck' in g: g['free']=np.r_[g['free'],np.zeros(len(vi))] if 'free' in g else np.zeros(len(g['neck'])+len(vi)); g['neck']=np.r_[g['neck'],np.zeros(len(vi))]; g['chest']=np.r_[g['chest'],np.zeros(len(vi))] if 'chest' in g else np.zeros(len(g['neck']))
hd=bpy.data.meshes.new('hair'); hd.from_pydata(own(g['V']).tolist(),[],g['F'].tolist()); u=hd.uv_layers.new(name=uvn); u.data.foreach_set('uv',g['uv'][g['F']].astype('f4').ravel()); mt=bpy.data.materials.new(slot+'_hair'); hd.materials.append(mt); hd.polygons.foreach_set('use_smooth',[True]*len(hd.polygons)); hd.normals_split_custom_set_from_vertices(toL(g['N']).tolist())
o=bpy.data.objects.new('hair',hd); bpy.context.collection.objects.link(o); o.matrix_world=me.matrix_world; skin=[i for i in np.where(used[:nv])[0]]; ks=KDTree(len(skin)); [ks.insert(P[i],int(i)) for i in skin]; ks.balance(); src_w={}
arm_=bpy.data.objects.get('Bip01'); W=np.load(hn)
bpy.ops.object.select_all(action='DESELECT'); names={x.index:x.name for x in me.vertex_groups}
mvw=[{names[a.group]:a.weight for a in v.groups} for v in md.vertices]; bp=[tuple(p.vertices) for p in md.polygons if p.material_index!=op]; bk=BVHTree.FromPolygons([Vector(q) for q in co],bp); cok=KDTree(len(co)); [cok.insert(Vector(q),i) for i,q in enumerate(co)]; cok.balance(); hv={v for p in md.polygons if p.material_index==hm for v in p.vertices}; ck=KDTree(len(hv)); [ck.insert(Vector(co[i]),i) for i in hv]; ck.balance(); acc={}
for i,q in enumerate(own(g['V'])):
    if not low[i]:                  # free braids hang from the head; the low ends of long ones go partly with the neck
        c_=float(g['chest'][i]) if 'neck' in g else 0.; k_=(float(g['neck'][i]) if 'neck' in g else 0.)*(1-c_); w_={'Bip01 Head':1.-k_-c_,'Bip01 Neck':k_}
        if c_>.01 and g['free'][i]>0: w_['Bip01 Spine2']=c_*float(g['free'][i]); c_-=w_['Bip01 Spine2']
        if c_>.01:      # (hair that lies on her shoulders goes with whatever moves the skin there: hung on the chest's bone alone it sank into her own coat as soon as the arms hung down, own_F5 and own_F6 in run 52872630480)
            at_,_,t_,_=bk.find_nearest(Vector(q)); V3=bp[t_]      # (the very spot of the triangle under it: these are centimetres wide, and by the nearest points it left the cloth between the shoulder blades)
            for j,b_ in zip(V3,poly_3d_calc([Vector(co[v]) for v in V3],at_)):
                for n_,x in mvw[j].items(): w_[n_]=w_.get(n_,0)+c_*x*b_
        w_=dict(sorted(((n_,x) for n_,x in w_.items() if x>.01 or n_=='Bip01 Head'),key=lambda x:-x[1])[:4]); t_=sum(w_.values())
        for n_,x in w_.items(): acc.setdefault(n_,[]).append((i,x/t_))
        continue
    r=ck.find_n(Vector(q),3); s=sum(1/(d+1e-6) for _,_,d in r); w_={}
    for _,j,d in r:
        for n_,x in mvw[j].items(): w_[n_]=w_.get(n_,0)+x/(d+1e-6)/s
    w_=dict(sorted(w_.items(),key=lambda x:-x[1])[:4]); t_=sum(w_.values())
    for n_,x in w_.items(): acc.setdefault(n_,[]).append((i,x/t_))
for n_,L in acc.items():
    gg=o.vertex_groups.new(name=n_); [gg.add([i],float(x),'REPLACE') for i,x in L]
print('IN hair hangs on',{k:len(v) for k,v in acc.items()}); o.select_set(True); me.select_set(True); bpy.context.view_layer.objects.active=me; bpy.ops.object.join()
bpy.ops.object.select_all(action='SELECT'); os.makedirs(out,exist_ok=True); bpy.ops.export_scene.fbx(filepath=out+'/p.fbx',use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP'); print('IN done, triangles',len(me.data.polygons),'points',len(me.data.vertices),[m.name for m in me.data.materials])
