# grey.py -- <hair npz> <out prefix> <azimuth[:up],...> [px] : the shape alone in grey, head and hair, no picture on either (README: no hair is drawn before this holds from every side)
import bpy,sys,numpy as np
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:]; z=np.load(a[0]); bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene
def mesh(n,P,F,col,own=None):
    me=bpy.data.meshes.new(n); me.from_pydata((P/1000).tolist(),[],F.tolist()); m=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs[0].default_value=(*col,1); b.inputs['Roughness'].default_value=.7; me.materials.append(m); me.polygons.foreach_set('use_smooth',[True]*len(F)); o=bpy.data.objects.new(n,me); s.collection.objects.link(o)
    if own is not None: me.normals_split_custom_set_from_vertices(own.tolist())
mesh('head',z['P'],z['T'][z['H']],(.62,.60,.58)); mesh('hair',z['V'],z['F'],(.20,.21,.23),z['N'])
s.render.engine='CYCLES'; s.cycles.samples=20; s.cycles.use_denoising=False; s.render.resolution_x=s.render.resolution_y=int(a[3]) if len(a)>3 else 460; s.view_settings.view_transform='Standard'
w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.5,.53,.58,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
mid=Vector((0,.075,.0)); cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; cam.ortho_scale=.30; co=bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera=co; l=bpy.data.lights.new('l','AREA'); l.energy=22; l.size=.5; lo=bpy.data.objects.new('l',l); s.collection.objects.link(lo)
for i,az in enumerate(a[2].split(',')):
    az,up=(az.split(':')+['.06'])[:2]; t=np.radians(float(az)); v=Vector((np.sin(t),-np.cos(t),float(up))).normalized(); co.location=mid+v; co.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler(); L=Vector((np.sin(t-.7),-np.cos(t-.7),.9)); lo.location=mid+L; lo.rotation_euler=(-L).to_track_quat('-Z','Y').to_euler(); s.render.filepath=f'{a[1]}{i}.png'; bpy.ops.render.render(write_still=True)
