"""schnitt.py -- Selbstdurchdringung der Hände in einer Clip-Pose finden und per Korrekturform lösen (gerechnet, Animations-Regie 8.12.)
python schnitt.py -- spieler_arme.glb pose.glb clip [aus.glb]
Paare sich schneidender Dreiecke (ohne gemeinsame Ecke) an den Händen. Lösen: die Ecken der Fingerseite (Gewicht nicht hand_*)
werden schrittweise 0,5 mm entlang der Gegenflächen-Normale nach innen geschoben, bis kein Schnitt mehr; Rückrechnung in den Ruheraum als Formschlüssel faust_korrektur."""
import bpy, sys, bmesh, collections
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
a=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.fps=60
bpy.ops.import_scene.gltf(filepath=a[0]); eigene=set(bpy.data.objects)
A=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; M=[o for o in bpy.data.objects if o.type=='MESH' and o.find_armature()==A][0]
bpy.ops.import_scene.gltf(filepath=a[1]); fremd=set(bpy.data.objects)-eigene
act=bpy.data.actions[a[2]]; A.animation_data_create(); A.animation_data.action=act
if act.slots: A.animation_data.action_slot=act.slots[0]
sc.frame_set(0)
me=M.data; vg={g.index:g.name for g in M.vertex_groups}
HAND=('hand','thumb','index','middle','ring','pinky')
def top(i):
  gs=[(g.weight,vg[g.group]) for g in me.vertices[i].groups]; return max(gs)[1] if gs else ''
T=[top(i) for i in range(len(me.vertices))]
ev=M.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); ev.calc_loop_triangles()
tris=[tuple(t.vertices) for t in ev.loop_triangles]
hand_t=[k for k,t in enumerate(tris) if all(T[v].split('_')[0] in HAND for v in t)]
P=[v.co.copy() for v in ev.vertices]
def schnitte(P):
  sub=[tris[k] for k in hand_t]
  bvh=BVHTree.FromPolygons(P,sub,all_triangles=True)
  out=[]
  for i,j in bvh.overlap(bvh):
    if i<j and not set(sub[i])&set(sub[j]): out.append((sub[i],sub[j]))
  return out
S=schnitte(P)
c=collections.Counter(tuple(sorted({T[t1[0]],T[t2[0]]})) for t1,t2 in S)
print('SCHNITTE',len(S)); [print('PAAR',n,k) for k,n in c.most_common(12)]
if len(a)<4: sys.exit()
Q=[p.copy() for p in P]
def nrm(t): return (Q[t[1]]-Q[t[0]]).cross(Q[t[2]]-Q[t[0]]).normalized()
for it in range(40):
  S=schnitte(Q)
  if not S: break
  for t1,t2 in S:
    h1=any(T[v].startswith('hand') for v in t1); h2=any(T[v].startswith('hand') for v in t2)
    # bewegt wird die Fingerseite (bzw. die weiter distale), gegen die Normale der anderen Fläche
    mv,ref=(t2,t1) if (h1 and not h2) else (t1,t2) if (h2 and not h1) else ((t2,t1) if max(T[v] for v in t2)>max(T[v] for v in t1) else (t1,t2))
    n=nrm(ref)
    for v in mv: Q[v]=Q[v]-n*0.0005
print('SCHNITTE_NACH',len(schnitte(Q)),'ITER',it)
bones={b.name:(A.pose.bones[b.name].matrix@b.matrix_local.inverted()).to_3x3() for b in A.data.bones}
delta={}
for i in range(len(P)):
  d=Q[i]-P[i]
  if d.length<1e-7: continue
  S_=Matrix(((0,0,0),(0,0,0),(0,0,0))); ws=0
  for g in me.vertices[i].groups:
    if vg[g.group] in bones: S_=S_+bones[vg[g.group]]*g.weight; ws+=g.weight
  delta[i]=(S_*(1/ws)).inverted()@d
print('VERSCHOBEN',len(delta),'MAX_MM',round(max(d.length for d in delta.values())*1000,1))
A.animation_data.action=None
for pb in A.pose.bones: pb.rotation_quaternion=(1,0,0,0)
if not me.shape_keys: M.shape_key_add(name='Basis')
sk=M.shape_key_add(name='faust_korrektur')
for i,d in delta.items(): sk.data[i].co=me.vertices[i].co+d
A.animation_data.action=act; sc.frame_set(0); sk.value=1
ev2=M.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
print('PRUEF_MIT_FORM',len(schnitte([v.co.copy() for v in ev2.vertices])))
sk.value=0; A.animation_data.action=None
for pb in A.pose.bones: pb.rotation_quaternion=(1,0,0,0)
for o in fremd: bpy.data.objects.remove(o)
for x in list(bpy.data.actions): bpy.data.actions.remove(x)
bpy.ops.export_scene.gltf(filepath=a[3], export_format='GLB', export_animations=False, export_morph=True, export_def_bones=False)
print('EXPORT ok')
