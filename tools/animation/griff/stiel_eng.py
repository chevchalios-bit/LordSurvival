"""stiel_eng.py -- engere Stiel-Faust für Stielradius R ohne Durchdringung (gerechnet, Animations-Regie 8.12.)
python stiel_eng.py -- spieler_arme.glb ego_nahkampf.glb aus.glb mitte_r achse_r R
Finger index..pinky: Beugung der Glieder 01 (d1) und 02+03 (d2) um ihre eigene Beugeachse nachgezogen, Gittersuche:
jede Haut des Fingers >= R+0,3 mm von der Stielachse, Ziel Mittel-/Endglied R+1 mm. Daumen: Glied 03 nachgezogen.
Links gespiegelt (lokal w,x,-y,-z). Ersetzt die Fingerkanäle in ego_nahkampf_stiel / _stiel_r / _stiel_l."""
import bpy, sys, json, math
from mathutils import Vector, Quaternion
a=sys.argv[sys.argv.index('--')+1:]
ARME, POSE, AUS = a[0], a[1], a[2]
MI=Vector(map(float,a[3].split(','))); AX=Vector(map(float,a[4].split(','))); R=float(a[5])
import os
ELL=[float(x) for x in os.environ['ELL'].split(',')] if os.environ.get('ELL') else [R,R]   # Halbachsen längs Handflächennormale, quer
NEU=os.environ.get('NEU')   # neuer Clipname statt Ersetzen (z. B. ego_nahkampf_stielflach)
NO=Vector((-0.67735,0.50558,0.5344))
ZIEL=0.001; MIN=0.0003
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps=60
bpy.ops.import_scene.gltf(filepath=ARME)
A=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; M=[o for o in bpy.data.objects if o.type=='MESH' and o.find_armature()==A][0]
n0=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=POSE)
act=bpy.data.actions['ego_nahkampf_stiel']
A.animation_data_create(); A.animation_data.action=act
if act.slots: A.animation_data.action_slot=act.slots[0]
sc=bpy.context.scene; sc.frame_set(0)
basis={pb.name: pb.rotation_quaternion.copy() for pb in A.pose.bones}
A.animation_data.action=None
for pb in A.pose.bones: pb.rotation_quaternion=basis[pb.name]
vg={g.index:g.name for g in M.vertex_groups}
grp={}
for v in M.data.vertices:
    gs=[(g.weight,vg[g.group]) for g in v.groups]
    if gs:
        w,t=max(gs)
        if w>=0.5 and t.endswith('_r'): grp.setdefault(t,[]).append(v.index)
def achse(q):
    ax,ang=q.to_axis_angle(); return ax if ang>0.05 else Vector((1,0,0))
def messen(bones):
    dg=bpy.context.evaluated_depsgraph_get(); ev=M.evaluated_get(dg).to_mesh()
    Mw=A.matrix_world@A.pose.bones['hand_r'].matrix; m=Mw@MI; ax=(Mw.to_3x3()@AX).normalized(); W=M.matrix_world
    nn=(Mw.to_3x3()@NO); nn=(nn-ax*nn.dot(ax)).normalized(); bq=ax.cross(nn)
    def gap(i):
        p=W@ev.vertices[i].co-m; p=p-ax*p.dot(ax); r=max(p.length,1e-6); c=p.dot(nn)/r; s_=p.dot(bq)/r
        A_,B_=ELL; return r-A_*B_/math.sqrt((B_*c)**2+(A_*s_)**2)
    out={}
    for b in list(bones)+['hand_r']:
        out[b]=min((gap(i) for i in grp.get(b,[])),default=9)
    return out
def setz(b,d):
    q=basis[b]; ax=achse(q); ang=q.to_axis_angle()[1]
    A.pose.bones[b].rotation_quaternion=Quaternion(ax,ang+d)
neu={}; bericht={}
vor=messen([f'{f}_{k}_r' for f in ('thumb','index','middle','ring','pinky') for k in ('01','02','03')])
for f in ('index','middle','ring','pinky'):
    bs=[f'{f}_0{k}_r' for k in (1,2,3)]; best=None
    for d1 in range(-10,31,2):
        for d2 in range(-10,31,2):
            setz(bs[0],math.radians(d1)); setz(bs[1],math.radians(d2)); setz(bs[2],math.radians(d2))
            r=messen(bs)
            if min(r[b] for b in bs)<MIN: continue
            c=(r[bs[1]]-ZIEL)**2+(r[bs[2]]-ZIEL)**2+0.25*(r[bs[0]]-ZIEL)**2
            if best is None or c<best[0]: best=(c,d1,d2,r)
    c,d1,d2,r=best
    setz(bs[0],math.radians(d1)); setz(bs[1],math.radians(d2)); setz(bs[2],math.radians(d2))
    bericht[f]=dict(d1=d1,d2=d2,mm={b:round(r[b]*1000,1) for b in bs})
b='thumb_03_r'; best=None
for d in range(0,41,2):
    setz(b,math.radians(d)); r=messen(['thumb_02_r',b])
    if min(r.values())<MIN: continue
    c=(r[b]-ZIEL)**2
    if best is None or c<best[0]: best=(c,d,r)
setz(b,math.radians(best[1])); bericht['thumb']=dict(d3=best[1],mm={k:round(v*1000,1) for k,v in best[2].items()})
nach=messen(list(vor))
print('ELL',ELL,'(Werte = Lücke Haut-Griff in mm)')
print('VORHER', {k:round(v*1000,1) for k,v in vor.items()})
print('NACHHER', {k:round(v*1000,1) for k,v in nach.items()})
print('BERICHT', json.dumps(bericht))
neu={pb.name:pb.rotation_quaternion.copy() for pb in A.pose.bones if pb.name.split('_')[0] in ('thumb','index','middle','ring','pinky') and pb.name.endswith('_r')}
# --- in ego_nahkampf.glb übertragen
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.fps=60
bpy.ops.import_scene.gltf(filepath=POSE)
arm=bpy.data.objects['spieler']
def fcs(x):
    if hasattr(x,'fcurves') and not hasattr(x,'layers'): return x.fcurves
    out=[]
    for L in x.layers:
        for s in L.strips:
            for cb in s.channelbags: out+=list(cb.fcurves)
    return out
def ersetze(x,bone,q):
    for fc in fcs(x):
        if fc.data_path==f'pose.bones["{bone}"].rotation_quaternion':
            for kp in fc.keyframe_points: kp.co[1]=q[fc.array_index]; kp.handle_left[1]=kp.handle_right[1]=q[fc.array_index]
            fc.update()
ziel={}
for suf in ('','_r','_l'):
    x=bpy.data.actions['ego_nahkampf_stiel'+suf]
    if NEU: x=x.copy(); x.name=NEU+suf
    ziel[suf]=x
for suf,x in ziel.items():
    for b,q in neu.items():
        if suf in ('','_r'): ersetze(x,b,q)
        if suf in ('','_l'): ersetze(x,b[:-2]+'_l',Quaternion((q.w,q.x,-q.y,-q.z)))
for x in bpy.data.actions: x.use_fake_user=True
for o in list(bpy.data.objects):
    if o.type=='EMPTY': bpy.data.objects.remove(o)
arm.animation_data_create(); arm.animation_data.action=None
for t_ in list(arm.animation_data.nla_tracks): arm.animation_data.nla_tracks.remove(t_)
for x in bpy.data.actions:
    tr=arm.animation_data.nla_tracks.new(); tr.name=x.name; tr.strips.new(x.name,int(x.frame_range[0]),x); tr.mute=True
bpy.ops.export_scene.gltf(filepath=AUS, export_format='GLB', export_animations=True, export_animation_mode='NLA_TRACKS',
    export_force_sampling=True, export_frame_step=1, export_optimize_animation_size=False, export_anim_single_armature=True,
    export_def_bones=False, export_current_frame=False)
print('EXPORT ok')
