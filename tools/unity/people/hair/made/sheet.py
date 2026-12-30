# sheet.py -- <sheet npz> <out png> <px> <samples> : the flat sheet of strands seen from straight above, clear where there is no hair
import bpy,os,sys,numpy as np
a=sys.argv[sys.argv.index('--')+1:]; z=np.load(a[0]); bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene
c=bpy.data.hair_curves.new('h'); c.add_curves([int(x) for x in z['N']]); c.position_data.foreach_set('vector',(z['P']/1000).ravel()); r=c.attributes.get('radius') or c.attributes.new('radius','FLOAT','POINT'); r.data.foreach_set('value',z['R']/1000)
m=bpy.data.materials.new('h'); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); h=nt.nodes.new('ShaderNodeBsdfHairPrincipled'); h.parametrization='MELANIN'; h.inputs['Melanin'].default_value=float(__import__('os').environ.get('MELANIN','.965')); h.inputs['Melanin Redness'].default_value=.45; h.inputs['Roughness'].default_value=.45; h.inputs['Radial Roughness'].default_value=.6; h.inputs['Random Color'].default_value=.35; nt.links.new(h.outputs[0],o.inputs[0]); c.materials.append(m)
s.collection.objects.link(bpy.data.objects.new('h',c)); s.render.engine='CYCLES'; s.cycles.samples=int(a[3]); s.cycles.use_denoising=False; s.cycles.max_bounces=6; s.cycles_curves.shape='RIBBONS'; s.render.resolution_x=s.render.resolution_y=int(a[2]); s.render.film_transparent=True; s.view_settings.view_transform='Raw'; s.render.image_settings.file_format='OPEN_EXR'; s.render.image_settings.color_mode='RGBA'
w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(1,.98,.95,1); w.node_tree.nodes['Background'].inputs[1].default_value=1. if len(a)<5 else .22
if len(a)>4:
    l=bpy.data.lights.new('k','SUN'); l.energy=float(a[4]); l.angle=.25; q=bpy.data.objects.new('k',l); q.rotation_euler=(.75,.35,.4); s.collection.objects.link(q)
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; cam.ortho_scale=2*float(z['half'])/1000; co=bpy.data.objects.new('c',cam); co.location=(0,0,.3); s.collection.objects.link(co); s.camera=co; s.render.filepath=a[1]; bpy.ops.render.render(write_still=True)

im=bpy.data.images.load(a[1]); im.colorspace_settings.name='Non-Color'; p=np.empty(im.size[0]*im.size[1]*4,'f4'); im.pixels.foreach_get(p); os.remove(a[1]); np.save(a[1][:-4]+'.npy',p.reshape(im.size[1],im.size[0],4)[::-1].astype('f2'))

os.remove(a[0])   # the strands are made again in seconds, the disk is small (the picture goes before its copy is written)
