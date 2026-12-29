# quick views of a head: shot.py -- <fbx> <out prefix> [views az list]; textures by material name beside the fbx
import bpy,sys,os,math
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:]; f,out=a[:2]; views=[float(x) for x in (a[2].split(',') if len(a)>2 else ['0','45','90','180'])]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f); d=os.path.dirname(os.path.abspath(f))
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); b=lambda n:arm.matrix_world@arm.data.bones[n].head_local
eL,eR=b('Bip01 LEye'),b('Bip01 REye'); mid=(eL+eR)/2; hd=mid-b('Bip01 Head'); fwd=Vector((hd.x,hd.y,0)).normalized()
for m in bpy.data.materials:
    m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); p=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(p.outputs[0],o.inputs[0])
    hair=m.name.endswith(('_opacity','_hair')); p.inputs['Roughness'].default_value=.75 if hair else .55; p.inputs['Specular IOR Level'].default_value=.25
    for ext in ('jpg','png'):
        q=f'{d}/{m.name}_color.{ext}'
        if os.path.exists(q):
            t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(q); nt.links.new(t.outputs[0],p.inputs['Base Color'])
            if hair: nt.links.new(t.outputs[1],p.inputs['Alpha'])
            break
    q=next((f'{d}/{m.name}_normal.{e}' for e in ('jpg','png') if os.path.exists(f'{d}/{m.name}_normal.{e}')),None)
    if q:
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(q); t.image.colorspace_settings.name='Non-Color'; n=nt.nodes.new('ShaderNodeNormalMap'); n.inputs[0].default_value=.8; nt.links.new(t.outputs[0],n.inputs[1]); nt.links.new(n.outputs[0],p.inputs['Normal'])
# hair cards the library drew twice, face to face, are shown once here (the game draws each side by itself; Cycles makes black of the two)
import numpy as np, bmesh
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    d_=o.data; mi={i for i,m in enumerate(d_.materials) if m and m.name.split('.')[0].endswith(('_opacity','_hair'))}; seen={}; bad=[]
    for p_ in d_.polygons:
        if p_.material_index in mi:
            k=tuple(np.round(np.array(p_.center)*2e4).astype(int)); g_=sum(d_.corner_normals[l].vector.dot(p_.normal) for l in p_.loop_indices)
            if k in seen: bad.append(p_.index if seen[k][1]>=g_ else seen[k][0]); seen[k]=max(seen[k],(p_.index,g_),key=lambda x:x[1])
            else: seen[k]=(p_.index,g_)
    if bad: bm=bmesh.new(); bm.from_mesh(d_); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[bm.faces[i] for i in set(bad)],context='FACES_ONLY'); bm.to_mesh(d_); bm.free()
s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.samples=int(os.environ.get('SM','24')); s.cycles.use_denoising=False; s.cycles.device='CPU'; s.render.threads_mode='FIXED'; s.render.threads=int(os.environ.get('TH','2'))
W=int(os.environ.get('PX','420')); s.render.resolution_x=W; s.render.resolution_y=int(W*1.2); s.view_settings.view_transform='AgX' if False else 'Standard'
w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.42,.45,.5,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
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
    k=(fwd*math.cos(r-.7)+side*math.sin(r-.7))+Vector((0,0,.8)); light(k*1.2,28,.6); k2=-(fwd*math.cos(r-.9)+side*math.sin(r-.9))+Vector((0,0,.7)); light(k2*1.2,22,.5,(.85,.92,1))
    co.location=c+v*dist; co.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler(); s.render.filepath=f'{out}_{int(az)}.png'; bpy.ops.render.render(write_still=True)
