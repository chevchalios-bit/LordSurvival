# Schnellvorschau: r.py -- datei out.png [kam=x,y,z] [ziel=x,y,z] [b=700] [h=700] [spp=24]
import bpy,sys,math,os
from mathutils import Vector
a=dict(x.split('=',1) for x in sys.argv[sys.argv.index('--')+3:]); f=sys.argv[sys.argv.index('--')+1]; out=sys.argv[sys.argv.index('--')+2]
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
for p in f.split(','):
    bpy.ops.import_scene.gltf(filepath=p.split('@')[0])
    if '@' in p:
        dx=float(p.split('@')[1])
        for o in bpy.context.selected_objects:
            if o.parent is None: o.location.x+=dx
for o in sc.objects:
    if o.type=='MESH' and (o.name.split('.')[0].endswith(('-colonly','-convcolonly')) or (o.name.split('.')[0].endswith('-col') and not any(o.data.materials))): o.hide_render=True
bpy.ops.mesh.primitive_plane_add(size=40); g=bpy.context.object; m=bpy.data.materials.new('b'); m.use_nodes=True
bs=m.node_tree.nodes['Principled BSDF']; bs.inputs['Base Color'].default_value=(0.16,0.16,0.15,1); bs.inputs['Roughness'].default_value=0.9; g.data.materials.append(m)
w=bpy.data.worlds.new('w'); w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(0.55,0.62,0.75,1); w.node_tree.nodes['Background'].inputs[1].default_value=0.9; sc.world=w
bpy.ops.object.light_add(type='SUN',rotation=(math.radians(50),0,math.radians(float(a.get('sonne','35'))))); bpy.context.object.data.energy=3.2; bpy.context.object.data.angle=0.05
k=Vector([float(v) for v in a.get('kam','2,-2.4,1.5').split(',')]); z=Vector([float(v) for v in a.get('ziel','0,0,0.55').split(',')])
bpy.ops.object.camera_add(location=k); c=bpy.context.object; c.rotation_euler=(z-k).to_track_quat('-Z','Y').to_euler(); c.data.lens=float(a.get('lens','50')); sc.camera=c
sc.render.engine='CYCLES'; sc.cycles.samples=int(a.get('spp','24')); sc.cycles.use_denoising=True; sc.cycles.device='CPU'
sc.render.resolution_x=int(a.get('b','700')); sc.render.resolution_y=int(a.get('h','700')); sc.view_settings.view_transform='AgX'
if 'frame' in a: sc.frame_set(int(a['frame']))
if 'clip' in a:
    for o in sc.objects:
        ad=o.animation_data
        if ad is None: continue
        for act in bpy.data.actions:
            if act.name.startswith(a['clip']) and (o.name.split('.')[0] in act.name or True):
                try:
                    ad.action=act
                    if hasattr(ad,'action_suggested_slot') or True:
                        for sl in act.slots:
                            if o.name.split('.')[0] in sl.name_display: ad.action_slot=sl
                except Exception as e: print('clip',e)
    sc.frame_set(int(a.get('frame','1')))
sc.render.filepath=out; bpy.ops.render.render(write_still=True)
