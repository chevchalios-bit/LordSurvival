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
# Ärmelreste (Hemdstoff) entfernen: Flächen, deren Farbe im Albedo nicht Haut ist (blau/grau statt rötlich)
img = None
for m in body.data.materials:
    for n in (m.node_tree.nodes if m and m.use_nodes else []):
        if n.type == 'TEX_IMAGE' and n.image and 'albedo' in n.image.name.lower(): img = n.image
if img is None:
    for m in body.data.materials:
        for n in (m.node_tree.nodes if m and m.use_nodes else []):
            if n.type == 'TEX_IMAGE' and n.image: img = n.image; break
if img is not None:
    W, H = img.size; px = list(img.pixels)
    uvl = bm.loops.layers.uv.active
    def col(u, v):
        x = min(W - 1, max(0, int(u * W))); y = min(H - 1, max(0, int(v * H))); i = (y * W + x) * 4
        return px[i], px[i + 1], px[i + 2]
    def stoff(f):
        u = sum(l[uvl].uv.x for l in f.loops) / len(f.loops); v = sum(l[uvl].uv.y for l in f.loops) / len(f.loops)
        r, g, b = col(u, v)
        return b > r * 0.95 or (r < 0.25 and g < 0.25)
    kill2 = [f for f in bm.faces if stoff(f)]
    print('AERMEL_FLAECHEN', len(kill2))
    bmesh.ops.delete(bm, geom=kill2, context='FACES')
# lose Splitter entfernen und offene Schnittkanten schließen
bm.verts.ensure_lookup_table()
res = bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
uvl = bm.loops.layers.uv.active
for f in res['faces']:
    for l in f.loops:   # Kappe bekommt die Hautfarbe ihres Randpunkts
        other = [ol for ol in l.vert.link_loops if ol.face is not f]
        if other: l[uvl].uv = other[0][uvl].uv
print('KAPPEN', len(res['faces']))
bmesh.update_edit_mesh(body.data); bpy.ops.object.mode_set(mode='OBJECT')
body.name = 'arme'
print('ARME_TRIS', sum(len(p.vertices) - 2 for p in body.data.polygons))
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); body.select_set(True)
bpy.ops.export_scene.gltf(filepath=dst, use_selection=True, export_format='GLB', export_animations=False, export_skins=True,
                          export_yup=True, export_tangents=True, export_image_format='JPEG', export_jpeg_quality=90)
