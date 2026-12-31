# quick views of a head: shot.py -- <fbx> <out prefix> [views az list]; textures by material name beside the fbx
import bpy,sys,os,math
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:]; f,out=a[:2]; views=[float(x) for x in (a[2].split(',') if len(a)>2 else ['0','45','90','180'])]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f); d=os.path.dirname(os.path.abspath(f))
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); b=lambda n:arm.matrix_world@arm.data.bones[n].head_local
eL,eR=b('Bip01 LEye'),b('Bip01 REye'); mid=(eL+eR)/2; hd=mid-b('Bip01 Head'); fwd=Vector((hd.x,hd.y,0)).normalized()
for m in bpy.data.materials:
    m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); p=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(p.outputs[0],o.inputs[0])
    hair=m.name.endswith(('_opacity','_hair')); p.inputs['Roughness'].default_value=.75 if hair else .55; p.inputs['Specular IOR Level'].default_value=float(os.environ.get('SPEC','.25'))
    for ext in ('jpg','png'):
        q=f'{d}/{m.name}_color.{ext}'
        if os.path.exists(q):
            t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(q); nt.links.new(t.outputs[0],p.inputs['Base Color'])
            if m.name.split('.')[0].endswith('_hair'):      # made hair as the game draws it: a face from its front alone, and lit from both sides (a card that leans away from the light is not black there)
                ge=nt.nodes.new('ShaderNodeNewGeometry'); ma=nt.nodes.new('ShaderNodeMath'); ma.operation='SUBTRACT'; ma.use_clamp=True; nt.links.new(t.outputs[1],ma.inputs[0]); lp=nt.nodes.new('ShaderNodeLightPath'); nc=nt.nodes.new('ShaderNodeMath'); nc.operation='SUBTRACT'; nc.inputs[0].default_value=1; nt.links.new(lp.outputs['Is Camera Ray'],nc.inputs[1]); xo=nt.nodes.new('ShaderNodeMath'); xo.operation='SUBTRACT'; nt.links.new(ge.outputs['Backfacing'],xo.inputs[0]); nt.links.new(nc.outputs[0],xo.inputs[1]); ab=nt.nodes.new('ShaderNodeMath'); ab.operation='ABSOLUTE'; nt.links.new(xo.outputs[0],ab.inputs[0]); nt.links.new(ab.outputs[0],ma.inputs[1]);      # (as the game: a face casts shadow from the side that is drawn, its back casts none)
                tr=nt.nodes.new('ShaderNodeBsdfTranslucent'); nt.links.new(t.outputs[0],tr.inputs[0]); m1=nt.nodes.new('ShaderNodeMixShader'); m1.inputs[0].default_value=.5; cl=nt.nodes.new('ShaderNodeBsdfTransparent'); m2=nt.nodes.new('ShaderNodeMixShader')
                nt.links.new(p.outputs[0],m1.inputs[1]); nt.links.new(tr.outputs[0],m1.inputs[2]); nt.links.new(ma.outputs[0],m2.inputs[0]); nt.links.new(cl.outputs[0],m2.inputs[1]); nt.links.new(m1.outputs[0],m2.inputs[2]); nt.links.new(m2.outputs[0],o.inputs[0])
            elif hair: nt.links.new(t.outputs[1],p.inputs['Alpha'])
            break
    q=next((f'{d}/{m.name}_normal.{e}' for e in ('jpg','png') if os.path.exists(f'{d}/{m.name}_normal.{e}')),None)
    if q:
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(q); t.image.colorspace_settings.name='Non-Color'; n=nt.nodes.new('ShaderNodeNormalMap'); n.inputs[0].default_value=.8; nt.links.new(t.outputs[0],n.inputs[1]); nt.links.new(n.outputs[0],p.inputs['Normal'])
# every strand is in the library twice, back to back in one place: the game draws the side that is seen, Cycles steps past the twin and loses it. Here one of the two stays, the one facing out of the head
import numpy as np, bmesh
for m in bpy.data.materials:      # skin and cloth are drawn from their outer side only, as in the game: with both sides drawn, the inside of a neck in a wide collar stood in every picture as torn orange skin, which nobody sees in the game
    if m.name.split('.')[0].endswith(('_body','_head')) and m.use_nodes:
        nt=m.node_tree; o=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'); was=o.inputs[0].links[0].from_socket; ge=nt.nodes.new('ShaderNodeNewGeometry'); cl=nt.nodes.new('ShaderNodeBsdfTransparent'); mx=nt.nodes.new('ShaderNodeMixShader'); nt.links.new(ge.outputs['Backfacing'],mx.inputs[0]); nt.links.new(was,mx.inputs[1]); nt.links.new(cl.outputs[0],mx.inputs[2]); nt.links.new(mx.outputs[0],o.inputs[0])
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    d_=o.data; mi={i for i,m in enumerate(d_.materials) if m and m.name.split('.')[0].endswith(('_opacity','_hair'))}
    if not mi: continue
    W_=o.matrix_world; N_=W_.to_3x3().inverted().transposed(); ctr=mid-fwd*.085+Vector((0,0,.03)); seen={}; bad=[]
    for p_ in d_.polygons:
        if p_.material_index in mi:
            k=tuple(sorted(tuple(np.round(np.array(d_.vertices[v].co)*1e4/ max(1e-9,1)).astype(int)) for v in p_.vertices)); g_=(N_@p_.normal).normalized().dot((W_@p_.center-ctr).normalized())
            if k in seen:
                q=seen[k]; bad.append(q[0] if g_>q[1] else p_.index); seen[k]=(p_.index,g_) if g_>q[1] else q
            else: seen[k]=(p_.index,g_)
    B_=set(bad); nn_=[tuple(d_.corner_normals[l].vector) for p_ in d_.polygons if p_.index not in B_ for l in p_.loop_indices]      # (the models' own shading stays)
    bm=bmesh.new(); bm.from_mesh(d_); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[bm.faces[i] for i in set(bad)],context='FACES_ONLY'); bm.to_mesh(d_); bm.free(); d_.normals_split_custom_set(nn_) if len(nn_)==len(d_.loops) else print('SHOT Error normals',len(nn_),len(d_.loops)); print('SHOT twins',len(set(bad)),'of',len(seen)+len(bad))
for o in [o for o in bpy.data.objects if o.type=='MESH']:      # strands cast no shadow on one another: every one is there twice, back to back
    if any(m and m.name.split('.')[0].endswith(('_opacity','_hair')) for m in o.data.materials) and len(o.data.materials)>1:
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.separate(type='MATERIAL'); bpy.ops.object.mode_set(mode='OBJECT')
for o in bpy.data.objects:
    if o.type=='MESH' and any(p_.material_index<len(o.data.materials) and o.data.materials[p_.material_index].name.split('.')[0].endswith(('_opacity','_hair')) for p_ in list(o.data.polygons)[:3]): o.visible_shadow=False
if os.environ.get('TURN'):      # TURN=<to the left, down, to the shoulder[, the neck ahead and the head back on it, as people stand in the game: about 20]; degrees>: the head turned as the game turns it, two fifths in the neck and three in the head, to see what the hair does at the collar
    from mathutils import Matrix
    yw,nd,tl,ln=[math.radians(float(x)) for x in (os.environ['TURN']+',0').split(',')[:4]]; sd_=fwd.cross(Vector((0,0,1)))
    for bn,sh in (('Bip01 Neck',.4),('Bip01 Head',.6)):
        pb=arm.pose.bones[bn]; M=arm.matrix_world@pb.matrix; pv=M.translation.copy(); R=Matrix.Rotation(yw*sh,4,'Z')@Matrix.Rotation(-nd*sh-(ln if bn.endswith('Neck') else -ln),4,sd_)@Matrix.Rotation(tl*sh,4,fwd); pb.matrix=arm.matrix_world.inverted()@Matrix.Translation(pv)@R@Matrix.Translation(-pv)@M; bpy.context.view_layer.update()
if os.environ.get('ARMS'):      # ARMS=<degrees>: the arms let down by so much, as anybody stands in the game: at rest they are held out, and the back and shoulders under long hair lie elsewhere
    from mathutils import Matrix
    for sd_ in 'LR':
        for bn,sh in (('Bip01 %s Clavicle'%sd_,.12),('Bip01 %s UpperArm'%sd_,.88)):
            pb=arm.pose.bones[bn]; M=arm.matrix_world@pb.matrix; pv=M.translation.copy(); ha_=(arm.matrix_world@arm.pose.bones['Bip01 %s Hand'%sd_].matrix).translation-pv; ax=ha_.cross(Vector((0,0,-1))).normalized(); pb.matrix=arm.matrix_world.inverted()@Matrix.Translation(pv)@Matrix.Rotation(math.radians(float(os.environ['ARMS']))*sh,4,ax)@Matrix.Translation(-pv)@M; bpy.context.view_layer.update()
if os.environ.get('WEAR'):      # WEAR=<npz of P (x, up, ahead from the feet), C, T>: something eyewear.py made for the throat, on the person
    z_=np.load(os.environ['WEAR']); q_=z_['P']; me_=bpy.data.meshes.new('wear'); me_.from_pydata(np.c_[-q_[:,0],-q_[:,2],q_[:,1]].tolist(),[],z_['T'].tolist()); ca=me_.color_attributes.new('c','FLOAT_COLOR','POINT'); ca.data.foreach_set('color',np.c_[z_['C'],np.ones(len(q_))].astype('f4').ravel())
    o_=bpy.data.objects.new('wear',me_); bpy.context.scene.collection.objects.link(o_); g_=bpy.data.materials.new('wear'); g_.use_nodes=True; v_=g_.node_tree.nodes.new('ShaderNodeVertexColor'); v_.layer_name='c'; b_=g_.node_tree.nodes['Principled BSDF']; g_.node_tree.links.new(v_.outputs[0],b_.inputs['Base Color']); b_.inputs['Roughness'].default_value=.4; me_.materials.append(g_)
s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.transparent_max_bounces=40; s.cycles.samples=int(os.environ.get('SM','24')); s.cycles.use_denoising=False; s.cycles.device='CPU'; s.render.threads_mode='FIXED'; s.render.threads=int(os.environ.get('TH','2'))
W=int(os.environ.get('PX','420')); s.render.resolution_x=W; s.render.resolution_y=int(W*1.2); s.view_settings.view_transform='AgX' if False else 'Standard'
w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.42,.45,.5,1); w.node_tree.nodes['Background'].inputs[1].default_value=float(os.environ.get('SKY','.7'))
def light(v,e,sz,c=(1,.96,.9)):
    l=bpy.data.lights.new('l','AREA'); l.energy=e; l.size=sz; l.color=c; o=bpy.data.objects.new('l',l); s.collection.objects.link(o); o.location=mid+v; o.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler()
side=fwd.cross(Vector((0,0,1)))
cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera=co; cam.lens=85
c=mid+Vector((0,0,float(os.environ.get('CZ','.0'))))-fwd*.06
dist=float(os.environ.get('DIST','1.05'))
ls=[]
for az in views:
    for o in [o for o in bpy.data.objects if o.type=='LIGHT']: bpy.data.objects.remove(o)
    r=math.radians(az); pit=math.radians(float(os.environ.get('PITCH','8')))
    v=(fwd*math.cos(r)+side*math.sin(r))*math.cos(pit)+Vector((0,0,math.sin(pit)))
    k=(fwd*math.cos(r-.7)+side*math.sin(r-.7))+Vector((0,0,.8)); light(k*1.2,float(os.environ.get('KEY','28')),.6); k2=-(fwd*math.cos(r-.9)+side*math.sin(r-.9))+Vector((0,0,.7)); light(k2*1.2,float(os.environ.get('RIM','9')),.9,(.9,.95,1))
    
    if os.environ.get('SUN'):      # (one hard light from the front and above and the sky, as in the game: shows the shadows of single tufts, which soft light hides)
        for o in [o for o in bpy.data.objects if o.type=='LIGHT']: bpy.data.objects.remove(o)
        l=bpy.data.lights.new('l','SUN'); l.energy=float(os.environ['SUN']); l.angle=.004; l.color=(1,.96,.9); o=bpy.data.objects.new('l',l); s.collection.objects.link(o); k3=fwd*.62-side*.45+Vector((0,0,.82)); o.rotation_euler=k3.to_track_quat('Z','Y').to_euler()
    co.location=c+v*dist; co.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler(); s.render.filepath=f'{out}_{int(az)}.png'; bpy.ops.render.render(write_still=True)
