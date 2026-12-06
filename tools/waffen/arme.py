"""Arme für die Ich-Sicht aus der Spielerfigur-Rohfassung (spieler.glb) schneiden.
Behält das ganze Skelett, aber nur die Flächen, deren Eckpunkte überwiegend an Ober-/Unterarm, Hand oder Fingern hängen.
Aufruf: python arme.py <spieler.glb> <ziel.glb>   (bpy als pip-Paket)"""
import sys, bpy, bmesh
src, dst = sys.argv[-2], sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
body = bpy.data.objects['spieler_Koerper']
for o in list(bpy.data.objects):
    if o not in (arm, body): bpy.data.objects.remove(o, do_unlink=True)
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
keep = ('upperarm', 'lowerarm', 'hand', 'index', 'middle', 'ring', 'pinky', 'thumb')
gi = {g.index for g in body.vertex_groups if g.name.startswith(keep)}
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode='EDIT')
bm = bmesh.from_edit_mesh(body.data); dl = bm.verts.layers.deform.active
def armw(v):
    d = v[dl]; tot = sum(d.values()) or 1.0
    return sum(w for k, w in d.items() if k in gi) / tot
kill = [f for f in bm.faces if min(armw(v) for v in f.verts) < 0.5]
bmesh.ops.delete(bm, geom=kill, context='FACES')
bmesh.update_edit_mesh(body.data); bpy.ops.object.mode_set(mode='OBJECT')
body.name = 'arme'
print('ARME_TRIS', sum(len(p.vertices) - 2 for p in body.data.polygons))
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); body.select_set(True)
bpy.ops.export_scene.gltf(filepath=dst, use_selection=True, export_format='GLB', export_animations=False, export_skins=True,
                          export_yup=True, export_tangents=True, export_image_format='JPEG', export_jpeg_quality=90)
