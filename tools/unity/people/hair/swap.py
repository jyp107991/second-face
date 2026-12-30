"""swap.py -- <person fbx> <body fbx> <out fbx>: this person's head and neck (and brows, lashes) on another library body.
The body keeps its own neck up to where the person's skin takes over; the person's neck closes onto it. Everything hangs on the body's bones,
the face's own bones set where the person's are."""
import bpy,bmesh,sys,os,numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
pf,bf,out=sys.argv[sys.argv.index('--')+1:][:3]
bpy.ops.wm.read_factory_settings(use_empty=True)
def load(f):
    was=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f); new=[o for o in bpy.data.objects if o not in was]
    arm=next(o for o in new if o.type=='ARMATURE'); ms=[o for o in new if o.type=='MESH']; me=max(ms,key=lambda o:len(o.data.vertices))
    for o in ms:
        if o is not me: bpy.data.objects.remove(o)
    if me.data.shape_keys: bpy.context.view_layer.objects.active=me; me.shape_key_clear()
    for m in list(me.modifiers): m.name='Arm'
    return arm,me
aA,mA=load(pf); aB,mB=load(bf); bone=lambda a,n:np.array(a.matrix_world@a.data.bones[n].head_local)
mats=lambda m:[x.name.split('.')[0] for x in m.data.materials]; idx=lambda m,e:next((i for i,n in enumerate(mats(m)) if n.endswith(e)),-1)
W=lambda m:np.array([m.matrix_world@v.co for v in m.data.vertices]); d=bone(aB,'Bip01 Head')-bone(aA,'Bip01 Head'); PA=W(mA)+d; PB=W(mB)
ez=os.path.join(os.path.dirname(os.path.abspath(bf)),'ease.npz')
if os.path.exists(ez): PB=PB+np.load(ez)['D']
fa=[(tuple(p.vertices),p.material_index) for p in mA.data.polygons]; fb=[(tuple(p.vertices),p.material_index) for p in mB.data.polygons]
hA,hB,bA,bB=idx(mA,'_head'),idx(mB,'_head'),idx(mA,'_body'),idx(mB,'_body')
def ring(P,F,h,b):      # points where the skin of the head's texture meets the body's
    key=lambda p:tuple(np.round(p*2e3).astype(int)); H={key(P[i]):P[i] for f,m in F if m==h for i in f}; B={key(P[i]) for f,m in F if m==b for i in f}; 
    o=[v for k,v in H.items() if k in B]
    if len(o)<8:        # (a body whose neck was closed over once already: its own two skins lie near one another, not on the same points)
        t=BVHTree.FromPolygons([tuple(p) for p in P],[f for f,m in F if m==b]); o=[v for v in H.values() if (lambda n:n[0] is not None and n[3]<.006)(t.find_nearest(Vector(v)))]
    return np.array(o)
rA,rB=ring(PA,fa,hA,bA),ring(PB,fb,hB,bB); ax=(bone(aB,'Bip01 Neck')+bone(aB,'Bip01 Head'))/2; c0=np.array([rB[:,0].mean(),(rB[:,1].min()+rB[:,1].max())/2])
def pol(P): q=P[:,:2]-c0; return np.arctan2(q[:,1],q[:,0]),np.hypot(q[:,0],q[:,1])
def around(R,val):      # a quantity of the ring as a function of the angle round the neck
    t,_=pol(R); o=np.argsort(t); t,v=t[o],val[o]; return lambda a:np.interp(a,np.r_[t-2*np.pi,t,t+2*np.pi],np.r_[v,v,v])
zA,zB=around(rA,rA[:,2]),around(rB,rB[:,2]); rad=around(rB,pol(rB)[1])
neck=[f for f,m in fb if m==hB]; tree=BVHTree.FromPolygons([tuple(p) for p in PB],neck)
def bodyneck(a,z):      # how far out the body's own neck stands at this angle and height; under its collar, just inside the collar
    o=np.empty(len(a))
    for i,(t,h) in enumerate(zip(a,z)):
        u=Vector((np.cos(t),np.sin(t),0)); lo=float(zB(t)); r=float(rad(t))-.0015
        hit=tree.ray_cast(Vector((c0[0],c0[1],h)),u,.2)      # (a throat bare below the collar's height, in a deep neckline, is there to be followed too)
        if hit[0] and (h>=lo or np.sin(t)<0): r=(hit[0]-Vector((c0[0],c0[1],h))).length+.0004
        o[i]=r
    return o
V=sorted({i for f,m in fa if m==hA for i in f}); V=np.array(V); a,r=pol(PA[V]); z=PA[V][:,2]; join=np.maximum(zA(a),zB(a)); up=.045; near=z<join+up
s=np.clip((join+up-z)/up,0,1); s=s*s*(3-2*s); tz=np.minimum(z,join+up); rn=r.copy(); q=np.where(near)[0]; want=bodyneck(a[q],z[q]); far=np.clip((want-r[q]-.008)/.006,0,1); far=np.where(z[q]>zB(a[q]),far*far*(3-2*far),0); rn[q]=r[q]+(want-r[q])*s[q]*(1-far)      # (what stands well off the body's neck is a hairdo at the nape, no neck)
HV=np.load(os.environ['HAIRV'])['hair'] if os.environ.get('HAIRV') else np.zeros(len(PA),bool)      # (the hair that came with the head hangs over the collar as it did: it is not drawn in to the neck)
assert len(HV)==len(PA); rn[HV[V]]=r[HV[V]]
stray=np.abs(rn-r)>.02; print('SWAP points that would go over 2 cm, left where they are',int((stray&~HV[V]).sum())); rn[stray]=r[stray]      # (a tall collar hides the body's neck, and the skin under the jaw beside it was sent down to its foot: a spike of beard from chin to collar, own_P26, 2026-12-30)
PN=PA.copy(); PN[V,0]=c0[0]+rn*np.cos(a); PN[V,1]=c0[1]+rn*np.sin(a)
slope=0
# (where the neck runs out flat into the shoulder, "how far out at this height" says little: a point sent more than 5 mm so goes to the nearest of the body's skin, if that is nearer)
for j,k in enumerate(q):
    if s[k]>.9 and not HV[V[k]] and abs(rn[k]-r[k])>.005:
        n_=tree.find_nearest(Vector(PA[V[k]]))
        if n_[0] and n_[3]<abs(rn[k]-r[k])*.8: PN[V[k]]=np.array(n_[0])+np.array([0,0,.0004]); slope+=1
print('SWAP to the nearest skin on the slope',slope); moved=np.abs(rn-r)[q]; print('SWAP neck moved, mm: middle',round(float(np.median(moved))*1e3,1),'most',round(float(moved.max())*1e3,1),'ring heights',round(float((zA(rB[:,0]*0)-zB(rB[:,0]*0)).mean())*1e3))
# (only outward: there the old head's nape hair stands; a neck wider than the body's always comes in to it, or it ends in a step)
def cen(P,f): return P[list(f)].mean(0)
keepA=[]; off_=set(); aA=next(o for o in bpy.data.objects if o.type=='ARMATURE' and any(md.type=='ARMATURE' and md.object==o for md in mA.modifiers)); eyeA=np.mean([np.array(aA.matrix_world@aA.data.bones[n].head_local) for n in('Bip01 LEye','Bip01 REye')],0)
if os.environ.get('HOOPS')=='off':       # rings moulded into the head and painted turquoise: off
    pa_=list(range(len(PA)))
    def ra(i):
        while pa_[i]!=i: pa_[i]=pa_[pa_[i]]; i=pa_[i]
        return i
    s_={}
    for i,p in enumerate(PA): k=tuple(np.round(p*1e4).astype(int)); pa_[ra(i)]=ra(s_.setdefault(k,i))
    for f,m in fa:
        for i in f[1:]: pa_[ra(i)]=ra(f[0])
    import glob; im=bpy.data.images.load(next(p for p in glob.glob(os.path.dirname(os.path.abspath(pf))+'/*_head_color.jpg'))); w_,h_=im.size; px=np.empty(w_*h_*4,np.float32); im.pixels.foreach_get(px); px=px.reshape(h_,w_,4); uv=mA.data.uv_layers[0].data; col={}
    for p in mA.data.polygons:
        if p.material_index==hA: u=np.mean([uv[l].uv for l in p.loop_indices],0)%1; col.setdefault(ra(p.vertices[0]),[]).append(px[int(u[1]*(h_-1)),int(u[0]*(w_-1)),:3])
    off_={r for r,c in col.items() if (lambda q:q[2]>q[0]+.12 and len(c)<600)(np.median(c,0))}
    print('SWAP painted rings off',len(off_),[len(col[r]) for r in off_])
for k,(f,m) in enumerate(fa):
    if m==bA or mats(mA)[m].endswith(('_glasses','_helmet','_equipment','_combat_knife','_stetoskop','_mask','_flashlight','_tools','_pistol','_radio')) or off_ and ra(f[0]) in off_: continue
    if os.environ.get('WISPS')=='off' and mats(mA)[m].endswith('_opacity') and np.linalg.norm(cen(PA,f)-eyeA)>.075: continue
    if m==hA:
        c=cen(PA,f); t=pol(c[None])[0]; 
        if os.environ.get('HOOPS')=='off' and c[1]-eyeA[1]>.17 and c[2]-eyeA[2]<-.13: continue      # (and the end of a tail of hair left hanging behind the back)
        if c[2]<zB(t)[0]-.02 and not HV[list(f)].all(): continue
    keepA.append(k)
if HV.any():               # hair that lies on the shoulders lies on these clothes, not in them
    cl=BVHTree.FromPolygons([tuple(p) for p in PB],[f for f,m in fb if m==bB]); out_=0
    for i in np.where(HV&(PN[:,2]<rB[:,2].max()+.03))[0]:
        p=Vector(PN[i]); l,nr,_,dd=cl.find_nearest(p,.06)
        if l and (p-l).dot(nr)<.004: PN[i]=np.array(l+nr*.005); out_+=1
    print('SWAP hair laid on the clothes',out_)
# loose pieces of the body that hang about its old head (earrings, a headset's wire): off
par=list(range(len(PB))); 
def root(i):
    while par[i]!=i: par[i]=par[par[i]]; i=par[i]
    return i
seen={}
for i,p in enumerate(PB):
    k=tuple(np.round(p*1e4).astype(int)); par[root(i)]=root(seen.setdefault(k,i))
for f,m in fb:
    for i in f[1:]: par[root(i)]=root(f[0])
rt=np.array([root(i) for i in range(len(PB))]); lowz={r:PB[rt==r][:,2].min() for r in set(rt[list({i for f,m in fb if m==bB for i in f})])}; loose={r for r,z in lowz.items() if z>rB[:,2].min()+.02 and (rt==r).sum()<400}; print('SWAP loose pieces about the head off',len(loose))
skinA=BVHTree.FromPolygons([tuple(p) for p in PN],[fa[k][0] for k in keepA if fa[k][1]==hA])
def bare(f):            # part of a face of the throat has none of the person's own skin before it: without it there is a hole
    c=cen(PB,f)
    for q in [c]+[c+(PB[i]-c)*.85 for i in f]:
        t,r_=pol(q[None]); u=Vector((np.cos(t[0]),np.sin(t[0]),0)); 
        if q[2]<zA(t)[0]+.03 and not skinA.ray_cast(Vector((c0[0],c0[1],q[2])),u,.25)[0]: return True
    return False
keepB=[]; hairB=0; near_=[]
for k,(f,m) in enumerate(fb):
    if m==hB:
        cb=cen(PB,f)
        if cb[1]>c0[1]+.085 and cb[2]<rB[:,2].min()+.2: hairB+=1; continue      # (a braid of the old head's that hangs down the back)
        c=cen(PB,f); t=pol(c[None])[0]
        if (max(PB[i][2] for i in f)>zA(t)[0]+.018 or zA(t)[0]+.004<zB(t)[0]) and not bare(f): continue
        if pol(c[None])[1][0]>bodyneck(t,np.array([c[2]]))[0]+.005 and c[2]>zB(t)[0]+.004 and c[1]>c0[1]+.01: hairB+=1; continue
    elif m!=bB:
        n=mats(mB)[m]
        if n.endswith(('_opacity','_hair','_helmet','_stetoskop','_mask','_flashlight','_tools','_pistol','_radio')) or cen(PB,f)[2]>float(zB(0)): continue
    if m==bB and rt[f[0]] in loose: continue
    keepB.append(k)
print('SWAP the old head\'s nape hair off',hairB); print('SWAP faces of the head',len(keepA),'of the body',len(keepB),'its neck',sum(fb[k][1]==hB for k in keepB))
# (each corner's own normal goes with it: a hairdo's cards are lit as the library made them, only the neck that moved is lit anew)
mvd=np.zeros(len(PA),bool); mvd[V[np.abs(rn-r)>2e-4]]=True
for m,mv in((mA,mvd),(mB,np.zeros(len(PB),bool))):
    me_=m.data; n_=np.zeros(len(me_.loops)*3,np.float32); me_.corner_normals.foreach_get('vector',n_); n_=n_.reshape(-1,3)@np.array(m.matrix_world.to_3x3().inverted_safe()); n_/=np.maximum(np.linalg.norm(n_,axis=1,keepdims=True),1e-9); vi=np.empty(len(me_.loops),int); me_.loops.foreach_get('vertex_index',vi)
    n_[mv[vi]]=0; at=me_.attributes.new('own_nrm','FLOAT_VECTOR','CORNER'); at.data.foreach_set('vector',n_.astype(np.float32).ravel())
for m,P,keep in((mA,PN,set(keepA)),(mB,PB,set(keepB))):
    Mi=(m.matrix_world if m is mA else m.matrix_world).inverted(); bm=bmesh.new(); bm.from_mesh(m.data); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    for v in bm.verts: v.co=Mi@Vector(P[v.index])
    bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.index not in keep],context='FACES'); bm.to_mesh(m.data); bm.free()
# the face's bones where this person's are, on the body's skeleton
kids=lambda b:[c.name for c in b.children_recursive]; face=kids(aA.data.bones['Bip01 Head']); src={n:(aA.matrix_world@aA.data.bones[n].head_local+Vector(d),aA.matrix_world@aA.data.bones[n].tail_local+Vector(d)) for n in face}
miss=[n for n in face if n not in aB.data.bones]; bpy.context.view_layer.objects.active=aB; bpy.ops.object.mode_set(mode='EDIT'); Bi=aB.matrix_world.inverted()
for n in face:
    if n in aB.data.edit_bones:
        e=aB.data.edit_bones[n]; roll=e.matrix.to_3x3(); e.use_connect=False; h=Bi@src[n][0]; e.tail=h+(e.tail-e.head); e.head=h
bpy.ops.object.mode_set(mode='OBJECT'); print('SWAP face bones',len(face),'missing on the body',miss)
# one mesh on the body's bones
hm=mB.data.materials[hB]; mB.data.materials[hB]=mA.data.materials[hA]; mA.data.uv_layers[0].name=mB.data.uv_layers[0].name
Mw=mA.matrix_world.copy(); mA.parent=mB.parent; mA.matrix_world=Mw
for m in list(mA.modifiers): mA.modifiers.remove(m)
for m in (mA,mB):
    if m.data.has_custom_normals: m.data.normals_split_custom_set([(0,0,0)]*len(m.data.loops))
bpy.ops.object.select_all(action='DESELECT'); mA.select_set(True); mB.select_set(True); bpy.context.view_layer.objects.active=mB; bpy.ops.object.join(); bpy.ops.object.material_slot_remove_unused()
me_=mB.data; n_=np.zeros(len(me_.loops)*3,np.float32); me_.attributes['own_nrm'].data.foreach_get('vector',n_); n_=n_.reshape(-1,3)@np.array(mB.matrix_world.to_3x3()); n_/=np.maximum(np.linalg.norm(n_,axis=1,keepdims=True),1e-9); n_[np.abs(n_).sum(1)<.5]=0; me_.normals_split_custom_set([tuple(x) for x in n_.tolist()]); me_.attributes.remove(me_.attributes['own_nrm'])
for o in list(bpy.data.objects):
    if o not in (aB,mB) and o.type in('ARMATURE','MESH'): bpy.data.objects.remove(o)
# names as the library has them (Blender numbers the second of a kind, and the game finds textures and bones by name)
def named(x,pool):
    n=x.name.split('.')[0]
    for y in list(pool):
        if y is not x and y.name==n: y.name='was_'+n
    x.name=n
for m in mB.data.materials: named(m,bpy.data.materials)
named(aB,bpy.data.objects); named(aB.data,bpy.data.armatures); named(mB,bpy.data.objects); named(mB.data,bpy.data.meshes)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
print('SWAP done',[m.name for m in mB.data.materials],sum(len(p.vertices)-2 for p in mB.data.polygons),'groups without a bone',[g.name for g in mB.vertex_groups if g.name not in aB.data.bones][:5])
