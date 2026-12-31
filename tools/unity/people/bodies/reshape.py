"""reshape.py -- <in.fbx> <out.fbx> <shapes.json> <id>: a library body made another woman's: her own height, build, lips and chin; the skeleton goes along, the photographs stay.
The owner, 2026-12-31: "bodies are far too homogeneous to be realistic and defeats point of multiple options". All the library's women stand on one skeleton (172 to 174 cm in their shoes, shoulder joints 34.4 cm apart).
A row of shapes.json: height (cm, barefoot; the soles are added), legs (their length against the trunk's, 1 = as it is), shoulders / chest / waist / hips (the body's width there, 1 = as it is), deep (the same, front to back: {"waist":..}), belly (cm outwards), bust and seat (cm outwards), arms / thighs / calves (thickness),
upper / lower (height of the red of the lips, times), lipw (the mouth's width, times), lipout (mm forward), chin (mm shorter), chinw (the chin's width, times), under (mm the lower lip and the chin go back), jaw (width at the corners, times).
The head's size follows the height as in life (ANSUR II, Bodies.HeadAllometry .25): scaled whole with the body a short woman's head would be a child's."""
import bpy,sys,json,numpy as np
from mathutils import Vector
src,out,shapes,who=sys.argv[sys.argv.index('--')+1:][:4]; K=json.load(open(shapes))[who]; g=lambda k,d=1.:K.get(k,d)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src); arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); assert not me.data.shape_keys
M=np.array(me.matrix_world); n=len(me.data.vertices); c=np.zeros(n*3); me.data.vertices.foreach_get('co',c); P=(c.reshape(-1,3)@M[:3,:3].T+M[:3,3])*100; J=lambda b:np.array(arm.matrix_world@arm.data.bones[b].head_local)*100
par={b.name:b.parent.name if b.parent else None for b in arm.data.bones}
def part(b):       # 0 trunk, 1 2 arms, 3 4 legs, 5 head
    while b:
        if b=='Bip01 Head': return 5
        for k,i in (('L UpperArm',1),('R UpperArm',2),('L Thigh',3),('R Thigh',4)):
            if b=='Bip01 '+k: return i
        b=par[b]
    return 0
W=np.zeros((n,6)); pg=[part(q.name) if q.name in par else 0 for q in me.vertex_groups]
for v in me.data.vertices:
    for q in v.groups: W[v.index,pg[q.group]]+=q.weight
W/=np.maximum(W.sum(1),1e-9)[:,None]
smooth=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
hipz=J('Bip01 L Thigh')[2]; shz=J('Bip01 L UpperArm')[2]; neckz=J('Bip01 Neck')[2]; f=lambda t:hipz+(shz-hipz)*t      # the trunk's own measure: 0 the hip joints, 1 the shoulder joints
def prof(z,**k):   # a smooth line through the places of the trunk
    zs=[f(-.55),f(-.12),f(.30),f(.42),f(.70),f(1.),neckz+1]; ys=[k['h'],k['h'],k['w'],k['w'],k['c'],k['s'],1.]
    o=np.interp(z,zs,ys); h=2.2; return (o+2*np.interp(z-h,zs,ys)+2*np.interp(z+h,zs,ys)+np.interp(z-2*h,zs,ys)+np.interp(z+2*h,zs,ys))/7
d=K.get('deep',{}); KX=lambda z:prof(z,h=g('hips'),w=g('waist'),c=g('chest'),s=g('shoulders')); KY=lambda z:prof(z,h=d.get('hips',1+(g('hips')-1)*.6),w=d.get('waist',1+(g('waist')-1)*.8),c=d.get('chest',1+(g('chest')-1)*.7),s=d.get('shoulders',1.))
tr=(W[:,0]>.8)&(P[:,2]>f(-.1))&(P[:,2]<f(1.)); zz=np.arange(f(-.1),f(1.),2.); yc=np.array([np.median(P[tr&(abs(P[:,2]-z)<2.5)][:,1]) if (tr&(abs(P[:,2]-z)<2.5)).any() else 0 for z in zz]); mid=lambda z:np.interp(z,zz,np.convolve(np.pad(yc,2,'edge'),np.ones(5)/5,'valid'))
front=lambda z,x,w=3.:min((p[1] for p in P[tr] if abs(p[2]-z)<w and abs(p[0]-x)<w),default=0.)
zb=max(np.arange(f(.60),f(.86),.8),key=lambda z:mid(z)-front(z,8.)); lt=g('legs'); tt=(1-(hipz/172.)*lt)/(1-hipz/172.)     # legs longer, trunk shorter: the whole stays as high
def body(P,W):
    x,y,z=P.T; m=mid(z); T=np.stack([x*KX(z),m+(y-m)*KY(z),z],1); back=np.clip((y-m)/6,-1,1)
    if g('bust',0): 
        for s in (-1,1): w=np.exp(-((x-s*8.)/6.5)**2-((z-zb+1)/6.5)**2)*np.clip(-back,0,1); T[:,1]-=w*g('bust',0); T[:,0]+=s*w*g('bust',0)*.22; T[:,2]-=w*g('bust',0)*.18
    if g('belly',0): w=np.exp(-((z-f(.18))/9.)**2-(x/13.)**2)*np.clip(-back,0,1); T[:,1]-=w*g('belly',0)
    seat=np.zeros(len(P))
    if g('seat',0): seat=np.exp(-((z-f(-.06))/9.)**2-((abs(x)-7.)/8.)**2)*np.clip(back,0,1)*g('seat',0)
    T[:,1]+=seat; O=W[:,[0]]*T+W[:,[5]]*P
    for i,s,L in ((1,1,'L'),(2,-1,'R')):
        j,e,h=J(f'Bip01 {L} UpperArm'),J(f'Bip01 {L} Forearm'),J(f'Bip01 {L} Hand'); a=h-j; a/=np.linalg.norm(a); r=P-j; al=(r@a)[:,None]*a; k=1+(g('arms')-1)*(1-smooth(.75,1.02,(r@a)/np.linalg.norm(h-j))*.75); O+=W[:,[i]]*(j*[KX(np.array([j[2]]))[0],1,1]+al+(r-al)*k[:,None])
    for i,s,L in ((3,1,'L'),(4,-1,'R')):
        j,k0,a0=J(f'Bip01 {L} Thigh'),J(f'Bip01 {L} Calf'),J(f'Bip01 {L} Foot'); ax=np.stack([np.interp(z,[a0[2],k0[2],j[2]],[a0[q],k0[q],j[q]]) for q in range(3)],1); ax[:,2]=z; k=np.interp(z,[a0[2]*.9,a0[2]*1.6,(a0[2]+k0[2])*.62,k0[2],k0[2]*1.35,j[2]-4,j[2]+6],[1,1+(g('calves')-1)*.5,g('calves'),1+(g('calves')+g('thighs')-2)*.35,g('thighs'),max(g('thighs'),1)*.5+g('hips')*.5,g('hips')])
        n2=ax.copy(); n2[:,0]+=j[0]*(g('hips')-1)*.8*np.clip(z/j[2],0,1)**1.5; q=n2+(P-ax)*np.stack([k,1+(k-1)*.85,np.ones_like(k)],1); q[:,1]+=seat; O+=W[:,[i]]*q
    zz2=O[:,2]; up=hipz*lt+(zz2-hipz)*tt; O[:,2]=np.where(zz2<hipz,zz2*lt,up); return O
# the face, in mm from the middle of the mouth (x to her left, y back, z up), by the places every library photograph shares
me.data.calc_loop_triangles(); mats=[m.name.split('.')[0] for m in me.data.materials]; uv=np.zeros(len(me.data.loops)*2); me.data.uv_layers[0].data.foreach_get('uv',uv); uv=uv.reshape(-1,2); ft=[t for t in me.data.loop_triangles if mats[t.material_index].endswith('_head')]; T=np.array([t.vertices for t in ft]); U=uv[np.array([t.loops for t in ft])]*[1024,-1024]+[0,1024]
def at(q):
    a,b,c=U[:,0],U[:,1],U[:,2]; D=(b[:,1]-c[:,1])*(a[:,0]-c[:,0])+(c[:,0]-b[:,0])*(a[:,1]-c[:,1]); D=np.where(abs(D)<1e-9,1e-9,D); u=((b[:,1]-c[:,1])*(q[0]-c[:,0])+(c[:,0]-b[:,0])*(q[1]-c[:,1]))/D; v=((c[:,1]-a[:,1])*(q[0]-c[:,0])+(a[:,0]-c[:,0])*(q[1]-c[:,1]))/D; w=1-u-v; k=int(np.argmax(np.minimum(np.minimum(u,v),w))); return u[k]*P[T[k,0]]+v[k]*P[T[k,1]]+w[k]*P[T[k,2]]
lo,up,mm,lc,rc=at((514,426)),at((514,391)),at((514,407)),at((452,408)),at((576,408)); hu,hl,hw=(up-mm)[2]*10,(mm-lo)[2]*10,abs(lc-rc)[0]*5
def face(P):
    F=(P-mm)*10; x,y,z=F.T; O=F.copy(); depth=np.exp(-(np.clip(y,0,None)/34.)**2); wide=lambda a:np.exp(-(np.clip(abs(x)-hw*.55,0,None)/a)**2)
    for k,h,s in ((g('upper'),hu,1),(g('lower'),hl,-1)):
        t=np.clip(s*z/h,0,None); O[:,2]+=s*(k-1)*h*np.where(t<1,t,np.exp(-((t-1)*h/13.)**2))*wide(9.)*depth*(s*z>0); O[:,1]-=(g('lipout',0)+(k-1)*2.4)*np.exp(-((t-.5)/.62)**2)*wide(8.)*depth*(s*z>=0)
    O[:,0]+=x*(g('lipw')-1)*np.exp(-(z/15.)**2)*np.exp(-(np.clip(abs(x)-hw,0,None)/13.)**2)*depth
    down=smooth(-hl,-hl-26,z)*np.exp(-(np.clip(y-4,0,None)/46.)**2)*np.exp(-(np.clip(-z-62,0,None)/22.)**2); side=np.exp(-(x/44.)**2); O[:,2]+=g('chin',0)*down*side
    O[:,0]+=x*(g('chinw')-1)*smooth(-hl-6,-hl-24,z)*np.exp(-(np.clip(y-2,0,None)/34.)**2)*np.exp(-(np.clip(abs(x)-24,0,None)/16.)**2)*np.exp(-(np.clip(-z-62,0,None)/22.)**2)
    O[:,1]+=g('under',0)*smooth(0,-7,z)*np.exp(-(np.clip(y,0,None)/40.)**2)*np.exp(-(x/40.)**2)*np.exp(-(np.clip(-z-60,0,None)/20.)**2)
    O[:,0]+=x*(g('jaw')-1)*np.exp(-((z+14)/26.)**2)*smooth(14,40,y)*np.exp(-(np.clip(y-75,0,None)/20.)**2)
    return O/10+mm
isface=(W[:,5]>.02)&(abs(P[:,0]-mm[0])<9)&(P[:,2]>mm[2]-11)&(P[:,2]<mm[2]+4.5)&(P[:,1]<mm[1]+11); Q=P.copy(); Q[isface]+=(face(P[isface])-P[isface])*np.clip(W[isface,5]*1.6,0,1)[:,None]
if g('hairin',0) or g('crown',0):      # hairin: the ends drawn in to the neck (.5 = half as far from it); crown: cm more over the top, none at the hairline
    hv=np.zeros(n,bool)
    for q in me.data.polygons:
        if mats[q.material_index].endswith('_hair'): hv[list(q.vertices)]=True
    ax=J('Bip01 Neck')[:2]*.4+J('Bip01 Head')[:2]*.6; r=Q[hv][:,:2]-ax; l=np.linalg.norm(r,axis=1); z=Q[hv][:,2]; k=1-(1-g('hairin',1.))*smooth(mm[2]+4,mm[2]-5.5,z); l2=np.where(l>6.3,6.3+(l-6.3)*k,l); Q[hv,:2]=ax+r*(l2/np.maximum(l,1e-6))[:,None]
    tz=P[np.unique(T)][:,2].max(); Q[hv,2]+=g('crown',0)*smooth(tz-7,tz,Q[hv,2])*smooth(mm[1]+1,mm[1]+7,Q[hv,1])
top=P[np.unique(T)][:,2].max(); sole=2.4; piv=J('Bip01 Head')
pv=body(piv[None],np.array([[1.,0,0,0,0,0]]))[0]; crown=top-piv[2]; H=K.get('height',top-sole)+sole; s=H/top
for _ in range(20): h=s**.25; s=(H-crown*h)/pv[2]
h=s**.25
def mix(P,W):      # the part of a point that is not the head's is worked out as if it were all body, so that a neck point keeps its place
    w=W[:,[5]]; V=W.copy(); V[:,5]=0; t=V.sum(1,keepdims=True); V=np.where(t>1e-6,V/np.maximum(t,1e-6),np.array([1.,0,0,0,0,0])); return (1-w)*body(P,V)*s+w*(pv*s+(P-piv)*h)
N=mix(Q,W); Mi=me.matrix_world.inverted()
for i in range(n): me.data.vertices[i].co=Mi@Vector(N[i]/100)
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT'); A=arm.matrix_world.inverted()
for b in arm.data.edit_bones:
    p=np.array(arm.matrix_world@b.head)*100; w=np.zeros((1,6)); w[0,part(b.name)]=1
    if w[0,5] and b.name!='Bip01 Head' and abs(p[0])<9 and p[2]>mm[2]-11 and p[2]<mm[2]+4.5: p=face(p[None])[0]
    q=mix(p[None],w)[0]; t=(b.tail-b.head)*(h if w[0,5] else s); b.use_connect=False; b.head=A@Vector(q/100); b.tail=b.head+t
bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
print('RESHAPE',who,'height %.1f with soles, body x %.3f, head x %.3f, trunk x %.3f, bust line at %.0f cm; lips %.1f and %.1f mm before'%(N[np.unique(T)][:,2].max(),s,h,tt,zb,hu,hl))
