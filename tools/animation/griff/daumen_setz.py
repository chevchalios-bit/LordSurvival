"""daumen_setz.py -- Daumen der Stiel-Griffposen aus dem Handballen lösen (gerechnet, Animations-Regie 8.12.)
python daumen_setz.py -- ein.glb aus.glb clip:dx,dz,d2,d3 [clip:...]
thumb_01 lokal um X (dx) und Z (dz) gedreht, thumb_02/03 um ihre Beugeachse (d2/d3), Grad. Gilt für clip, clip_r; links gespiegelt (w,x,-y,-z) für clip, clip_l.
Werte aus daumen2.py (Schnitte Handballen/Daumen gezählt, Lücke Daumen-Griff >= 0,3 mm)."""
import bpy, sys, math
from mathutils import Vector, Quaternion
a=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.fps=60
bpy.ops.import_scene.gltf(filepath=a[0]); arm=bpy.data.objects['spieler']
def fcs(x):
  out=[]
  for L in x.layers:
    for s in L.strips:
      for cb in s.channelbags: out+=list(cb.fcurves)
  return out
def lies(x,b):
  q=[0,0,0,0]
  for fc in fcs(x):
    if fc.data_path==f'pose.bones["{b}"].rotation_quaternion': q[fc.array_index]=fc.evaluate(0)
  return Quaternion(q)
def schreib(x,b,q):
  for fc in fcs(x):
    if fc.data_path==f'pose.bones["{b}"].rotation_quaternion':
      for kp in fc.keyframe_points: kp.co[1]=kp.handle_left[1]=kp.handle_right[1]=q[fc.array_index]
      fc.update()
def ach(q):
  ax,an=q.to_axis_angle(); return ax if an>0.05 else Vector((1,0,0))
for spec in a[2:]:
  clip,w=spec.split(':'); dx,dz,d2,d3=map(float,w.split(','))
  base=bpy.data.actions[clip]; neu={}
  q=lies(base,'thumb_01_r'); neu['thumb_01_r']=q@Quaternion((1,0,0),math.radians(dx))@Quaternion((0,0,1),math.radians(dz))
  for b,d in (('thumb_02_r',d2),('thumb_03_r',d3)):
    q=lies(base,b); neu[b]=Quaternion(ach(q),q.to_axis_angle()[1]+math.radians(d))
  for suf in ('','_r','_l'):
    x=bpy.data.actions[clip+suf]
    for b,q in neu.items():
      if suf in ('','_r'): schreib(x,b,q)
      if suf in ('','_l'): schreib(x,b[:-2]+'_l',Quaternion((q.w,q.x,-q.y,-q.z)))
  print('GESETZT',clip,dx,dz,d2,d3)
for x in bpy.data.actions: x.use_fake_user=True
for o in list(bpy.data.objects):
  if o.type=='EMPTY': bpy.data.objects.remove(o)
arm.animation_data_create(); arm.animation_data.action=None
for t_ in list(arm.animation_data.nla_tracks): arm.animation_data.nla_tracks.remove(t_)
for x in bpy.data.actions:
  tr=arm.animation_data.nla_tracks.new(); tr.name=x.name; tr.strips.new(x.name,int(x.frame_range[0]),x); tr.mute=True
bpy.ops.export_scene.gltf(filepath=a[1], export_format='GLB', export_animations=True, export_animation_mode='NLA_TRACKS',
  export_force_sampling=True, export_frame_step=1, export_optimize_animation_size=False, export_anim_single_armature=True,
  export_def_bones=False, export_current_frame=False)
print('EXPORT ok')
