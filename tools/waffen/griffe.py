"""Griffposen aus Ego-Animationen auslesen (Waffen-Plan W1, Lord 6.12.: Hände realistisch).
Liest die Fingerlagen eines Bildes aus einer Quelle (glb/fbx, Benennung UE/Manny oder bumstrum) und schreibt die
Richtung jedes Fingerglieds im anatomischen Handrahmen [Griffachse Zeige->Klein, Fingerrichtung, Normale] nach JSON.
So lässt sich die Pose auf jedes Skelett übertragen, unabhängig von Knochenachsen und Proportionen (ArmRig.ApplyGrip).
Aufruf: python griffe.py <quelle> <bild> <seite r|l> <name> <ziel.json>"""
import sys, json, bpy
from mathutils import Vector
src, frame, side, name, dst = sys.argv[-5], int(sys.argv[-4]), sys.argv[-3].lower(), sys.argv[-2], sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
if src.lower().endswith('.fbx'): bpy.ops.import_scene.fbx(filepath=src)
else: bpy.ops.import_scene.gltf(filepath=src)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
if arm.animation_data and arm.animation_data.action is None and bpy.data.actions:
    arm.animation_data.action = bpy.data.actions[0]
bpy.context.scene.frame_set(frame); bpy.context.view_layer.update()
mw = arm.matrix_world
B = arm.pose.bones
ue = f'hand_{side}' in B
def bn(f, k):
    if ue: return f'{f}_0{k}_{side}'
    S = side.upper(); f = {'index': 'point', 'pinky': 'pink'}.get(f, f)
    return f'{S}_{f}{k}'
wrist = f'hand_{side}' if ue else f'{side.upper()}_wrist'
def head(b): return mw @ B[b].head
def rot(b): return (mw @ B[b].matrix).to_quaternion()
w = head(wrist)
i1, p1, m1 = head(bn('index', 1)), head(bn('pinky', 1)), head(bn('middle', 1))
handle = (i1 - p1).normalized()
fing = (m1 - w); fing = (fing - handle * fing.dot(handle)).normalized()
n = fing.cross(handle).normalized()
def loc(v): v = v.normalized(); return [round(v.dot(handle), 5), round(v.dot(fing), 5), round(v.dot(n), 5)]
out = {}
for f in ('thumb', 'index', 'middle', 'ring', 'pinky'):
    j = [head(bn(f, k)) for k in (1, 2, 3)]
    d1, d2 = j[1] - j[0], j[2] - j[1]
    # Endglied: Drehung 2->3 der Quelle auf die Richtung des Mittelglieds anwenden (keine Spitzenknochen nötig)
    d3 = (rot(bn(f, 3)) @ rot(bn(f, 2)).inverted()) @ d2
    out[f] = [loc(d1), loc(d2), loc(d3)]
try: data = json.load(open(dst))
except Exception: data = {"_info": "Griffposen: Richtung jedes Fingerglieds im anatomischen Handrahmen [Griffachse Zeige->Klein, Fingerrichtung, Normale = Finger x Griffachse]. Erzeugt mit tools/waffen/griffe.py aus Ego-Animationen.", "posen": {}}
data["posen"].setdefault(name, {})[side] = {"quelle": src.split('/')[-1], "bild": frame, "finger": out}
json.dump(data, open(dst, 'w'), indent=1, ensure_ascii=False)
print('GRIFF', name, side, {k: v[1] for k, v in out.items()})
