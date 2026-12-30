# on.py -- <cap npz> <head texture> <cap png> <out prefix> <azimuths> [w h] [extra npz png]... : her head with the cap (and the puff) on, lit like the portrait
import bpy,sys,numpy as np
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:]; z=np.load(a[0]); bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene
def mesh(n,P,F,uv,png,hairy,Nn=None):
    me=bpy.data.meshes.new(n); me.from_pydata((P/1000).tolist(),[],F.tolist()); u=me.uv_layers.new(); u.data.foreach_set('uv',uv.astype('f4').ravel()); m=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=.55 if hairy else .6; b.inputs['Specular IOR Level'].default_value=.14 if hairy else .25
    t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(png); m.node_tree.links.new(t.outputs[0],b.inputs[0])
    if hairy:   # light comes through hair from behind
        nt=m.node_tree; tr=nt.nodes.new('ShaderNodeBsdfTranslucent'); nt.links.new(t.outputs[0],tr.inputs[0]); mx=nt.nodes.new('ShaderNodeMixShader'); mx.inputs[0].default_value=.45; nt.links.new(b.outputs[0],mx.inputs[1]); nt.links.new(tr.outputs[0],mx.inputs[2]); cl=nt.nodes.new('ShaderNodeBsdfTransparent'); ma=nt.nodes.new('ShaderNodeMixShader'); nt.links.new(t.outputs[1],ma.inputs[0]); nt.links.new(cl.outputs[0],ma.inputs[1]); nt.links.new(mx.outputs[0],ma.inputs[2]); nt.links.new(ma.outputs[0],nt.nodes['Material Output'].inputs[0])
    me.materials.append(m); me.polygons.foreach_set('use_smooth',[True]*len(F)); o=bpy.data.objects.new(n,me); s.collection.objects.link(o)
    if Nn is None: bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=2e-5); bpy.ops.object.mode_set(mode='OBJECT'); o.select_set(False)
    else: me.normals_split_custom_set_from_vertices(Nn.tolist())
    return o
H=z['H']; mesh('head',z['P'],z['T'][H],z['UV'][H],a[1],False); mesh('cap',z['V'],z['F'],z['uv'][z['F']],a[2],True,z['N'] if 'N' in z.files else None)
W,Ht=(int(a[5]),int(a[6])) if len(a)>6 else (460,520)
for k in range(7,len(a)-1,2): e=np.load(a[k]); mesh('x%d'%k,e['V'],e['F'],e['uv'][e['F']],a[k+1],True,e['N'])
s.render.engine='CYCLES'; s.cycles.samples=28; s.cycles.transparent_max_bounces=160; s.cycles.max_bounces=5; s.cycles.use_denoising=False; s.render.resolution_x=W; s.render.resolution_y=Ht; s.view_settings.view_transform='Standard'
w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.42,.45,.5,1); w.node_tree.nodes['Background'].inputs[1].default_value=.8
mid=Vector(tuple(float(x) for x in __import__('os').environ.get('MID','0,.075,0').split(','))); cam=bpy.data.cameras.new('c'); cam.lens=85; co=bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera=co
l=bpy.data.lights.new('l','AREA'); l.energy=24; l.size=.7; l.color=(1,.96,.9); lo=bpy.data.objects.new('l',l); s.collection.objects.link(lo)
for i,az in enumerate(a[4].split(',')):
    up=.06
    if ':' in az: az,up=az.split(':')
    t=np.radians(float(az)); v=Vector((np.sin(t),-np.cos(t),float(up))).normalized(); co.location=mid+v*float(__import__('os').environ.get('FAR','1.02')); co.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler(); L=Vector((np.sin(t-.7),-np.cos(t-.7),.9)); lo.location=mid+L; lo.rotation_euler=(-L).to_track_quat('-Z','Y').to_euler(); s.render.filepath=f'{a[3]}{i}.png'; bpy.ops.render.render(write_still=True)
