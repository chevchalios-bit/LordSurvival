import bpy, sys, collections, math
from mathutils import Vector, Quaternion
from mathutils.bvhtree import BVHTree
a=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.fps=60
bpy.ops.import_scene.gltf(filepath=a[0])
A=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; M=[o for o in bpy.data.objects if o.type=='MESH' and o.find_armature()==A][0]
bpy.ops.import_scene.gltf(filepath=a[1])
act=bpy.data.actions[a[2]]; A.animation_data_create(); A.animation_data.action=act
if act.slots: A.animation_data.action_slot=act.slots[0]
sc.frame_set(0); basis={pb.name:pb.rotation_quaternion.copy() for pb in A.pose.bones}; A.animation_data.action=None
for pb in A.pose.bones: pb.rotation_quaternion=basis[pb.name]
me=M.data; vg={g.index:g.name for g in M.vertex_groups}
T=[max(((g.weight,vg[g.group]) for g in v.groups),default=(0,''))[1] for v in me.vertices]
me.calc_loop_triangles(); tris=[tuple(t.vertices) for t in me.loop_triangles]
sub=[t for t in tris if all(T[v] in ('hand_r','thumb_01_r','thumb_02_r','thumb_03_r','index_01_r') for v in t)]
MI=Vector((-0.04443,0.0687,0.01337)); AX=Vector((0.6919,0.191,0.69628))
thumbv=[i for i,t in enumerate(T) if t.startswith('thumb') and t.endswith('_r')]
def mess():
  ev=M.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); P=[v.co.copy() for v in ev.vertices]
  bvh=BVHTree.FromPolygons(P,sub,all_triangles=True)
  n=sum(1 for i,j in bvh.overlap(bvh) if i<j and not set(sub[i])&set(sub[j]) and ({T[sub[i][0]][:4],T[sub[j][0]][:4]}=={'hand','thum'}))
  Mw=A.matrix_world@A.pose.bones['hand_r'].matrix; m=Mw@MI; ax=(Mw.to_3x3()@AX).normalized()
  import os
  E=[float(x) for x in os.environ.get('ELL','0.0175,0.0175').split(',')]
  nn=Mw.to_3x3()@Vector((-0.67735,0.50558,0.5344)); nn=(nn-ax*nn.dot(ax)).normalized(); bq=ax.cross(nn)
  def gp(p):
    p=(p-m); p=p-ax*p.dot(ax); r=max(p.length,1e-6); c=p.dot(nn)/r; s_=p.dot(bq)/r
    return r-E[0]*E[1]/math.sqrt((E[1]*c)**2+(E[0]*s_)**2)
  g=min(gp(P[i]) for i in thumbv)
  return n,g
print('START',mess())
best=None
for b in ('thumb_01_r','thumb_02_r'):
  pass
res=[]
def ach(q):
  ax,an=q.to_axis_angle(); return ax if an>0.05 else Vector((1,0,0))
for dx,dz in ((-15,-5),(-10,-5),(-15,-10),(-20,-5),(-15,0)):
  A.pose.bones['thumb_01_r'].rotation_quaternion=basis['thumb_01_r']@Quaternion((1,0,0),math.radians(dx))@Quaternion((0,0,1),math.radians(dz))
  for d2 in range(-40,11,5):
    for d3 in (-30,-20,-10,0,10):
      for b,d in (('thumb_02_r',d2),('thumb_03_r',d3)):
        q=basis[b]; A.pose.bones[b].rotation_quaternion=Quaternion(ach(q),q.to_axis_angle()[1]+math.radians(d))
      n,g=mess(); res.append((n if g>=0.0003 else 999,round(g*1000,1),dx,dz,d2,d3))
res.sort()
for r in res[:10]: print('VAR',r)
