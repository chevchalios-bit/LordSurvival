# finger.py -- arme.glb pose.glb clip mitte achse : je Glied min. Hautabstand + Knochenabstand zur Achse
import bpy, sys
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps=60
bpy.ops.import_scene.gltf(filepath=a[0])
A=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; M=[o for o in bpy.data.objects if o.type=='MESH' and o.find_armature()==A][0]
bpy.ops.import_scene.gltf(filepath=a[1])
act=[x for x in bpy.data.actions if x.name.startswith(a[2])][0]
A.animation_data_create(); A.animation_data.action=act
if act.slots: A.animation_data.action_slot=act.slots[0]
bpy.context.scene.frame_set(int(a[5]) if len(a)>5 else 0)
Mw=A.matrix_world@A.pose.bones['hand_r'].matrix
m=Mw@Vector(map(float,a[3].split(','))); ax=(Mw.to_3x3()@Vector(map(float,a[4].split(',')))).normalized()
def d(p): p=p-m; t=p.dot(ax); return (p-ax*t).length*1000, t*1000
ev=M.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); vg={g.index:g.name for g in M.vertex_groups}
best={}
for v in M.data.vertices:
  gs=[(g.weight,vg[g.group]) for g in v.groups]
  if not gs: continue
  w,top=max(gs)
  if w<0.6: continue
  r,t=d(M.matrix_world@ev.vertices[v.index].co)
  if top not in best or r<best[top][0]: best[top]=(r,t)
for f in ('thumb','index','middle','ring','pinky'):
  for k in ('01','02','03'):
    b=f'{f}_{k}_r'; pb=A.pose.bones[b]; h=d(A.matrix_world@pb.head)
    print(f'GLIED {b:12s} Knochen {h[0]:5.1f} mm  Haut min {best.get(b,(0,0))[0]:5.1f} mm')
print('GLIED hand_r Haut min', round(best['hand_r'][0],1))
