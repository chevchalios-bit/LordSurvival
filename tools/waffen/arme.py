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
    def stoff_col(r, g, b):
        return b > r * 0.95 or (r < 0.25 and g < 0.25) or (r > 0.3 and (r - b) / r > 0.6)
    def stoff(f):
        # Mitte oder eine Ecke im Stoff (Sägezahnrand an der Ärmelnaht), Ecken leicht nach innen gezogen
        uc = sum(l[uvl].uv.x for l in f.loops) / len(f.loops); vc = sum(l[uvl].uv.y for l in f.loops) / len(f.loops)
        pts = [(uc, vc)] + [(uc + (l[uvl].uv.x - uc) * 0.8, vc + (l[uvl].uv.y - vc) * 0.8) for l in f.loops]
        return any(stoff_col(*col(u, v)) for u, v in pts)
    low_g = {g.index for g in body.vertex_groups if g.name.startswith(('lowerarm', 'hand', 'index', 'middle', 'ring', 'pinky', 'thumb'))}
    def loww(v):
        d = v[dl]; tot = sum(d.values()) or 1.0
        return sum(w for k, w in d.items() if k in low_g) / tot
    st = [f for f in bm.faces if stoff(f)]
    # am Unterarm/Handgelenk (Bänder, Uhr): Fläche behalten, nur mit Haut-UV der Nachbarn belegen, damit keine flache Kappe entsteht
    keep2 = {f for f in st if sum(loww(v) for v in f.verts) / len(f.verts) > 0.5}
    kill2 = [f for f in st if f not in keep2]
    todo = set(keep2)
    for _ in range(40):
        if not todo: break
        done = set()
        for f in todo:
            src = None
            for l in f.loops:
                for ol in l.vert.link_loops:
                    if ol.face not in todo and ol.face not in kill2: src = ol[uvl].uv.copy(); break
                if src is not None: break
            if src is None: continue
            for l in f.loops:
                o = [ol for ol in l.vert.link_loops if ol.face not in todo and ol.face not in kill2]
                l[uvl].uv = o[0][uvl].uv if o else src
            done.add(f)
        todo -= done
    print('AERMEL_FLAECHEN', len(kill2), 'UMGEFAERBT', len(keep2))
    bmesh.ops.delete(bm, geom=kill2, context='FACES')
# lose Splitter entfernen und offene Schnittkanten schließen
bm.verts.ensure_lookup_table()
res = bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
uvl = bm.loops.layers.uv.active
# Kappe bekommt Haut-UV: Mittelpunkt einer sicheren Hautfläche am selben Arm (Randpunkte liegen oft im Hemdstoff)
skin_uv = None
for f in bm.faces:
    if f in res['faces']: continue
    u = sum(l[uvl].uv.x for l in f.loops) / len(f.loops); v = sum(l[uvl].uv.y for l in f.loops) / len(f.loops)
    if img is not None:
        r, g, b = col(u, v)
        if r > b * 1.25 and r > 0.5 and (r - b) / r < 0.45: skin_uv = (u, v); break
for f in res['faces']:
    for l in f.loops:
        if skin_uv: l[uvl].uv = skin_uv
bmesh.ops.triangulate(bm, faces=res['faces'])
bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))   # Kappen nach außen (sonst dunkel/innen)
print('KAPPEN', len(res['faces']))
# Hautton angleichen: Unterarm-Inseln im Albedo auf Farbe/Kontrast der Handinseln ziehen (sonst Farbsprung am Handgelenk)
if img is not None:
    import numpy as np
    W, H = img.size
    a = np.empty(W * H * 4, dtype=np.float32); img.pixels.foreach_get(a); a = a.reshape(H, W, 4)
    hand_g = {g.index for g in body.vertex_groups if g.name.startswith(('hand', 'index', 'middle', 'ring', 'pinky', 'thumb'))}
    def handw(v):
        d = v[dl]; tot = sum(d.values()) or 1.0
        return sum(w for k, w in d.items() if k in hand_g) / tot
    mask_h = np.zeros((H, W), bool); mask_a = np.zeros((H, W), bool)
    def fill(mask, uvs):
        p = np.array([(u * W, v * H) for u, v in uvs])
        x0, y0 = np.floor(p.min(0)).astype(int); x1, y1 = np.ceil(p.max(0)).astype(int)
        x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, W - 1), min(y1, H - 1)
        if x1 < x0 or y1 < y0: return
        ys, xs = np.mgrid[y0:y1 + 1, x0:x1 + 1]; q = np.stack([xs + 0.5, ys + 0.5], -1)
        for i in range(1, len(p) - 1):
            A, B, C = p[0], p[i], p[i + 1]
            def side(P, Q): return (Q[0] - P[0]) * (q[..., 1] - P[1]) - (Q[1] - P[1]) * (q[..., 0] - P[0])
            s1, s2, s3 = side(A, B), side(B, C), side(C, A)
            ins = ((s1 >= 0) & (s2 >= 0) & (s3 >= 0)) | ((s1 <= 0) & (s2 <= 0) & (s3 <= 0))
            mask[y0:y1 + 1, x0:x1 + 1] |= ins
    for f in bm.faces:
        if f in res['faces']: continue
        hw = sum(handw(v) for v in f.verts) / len(f.verts)
        fill(mask_h if hw > 0.7 else mask_a, [tuple(l[uvl].uv) for l in f.loops])
    rgb = a[..., :3]
    skin = (rgb[..., 0] > rgb[..., 2] * 1.05) & (rgb[..., 0] > 0.25)
    mh, sh = rgb[mask_h & skin].mean(0), rgb[mask_h & skin].std(0)
    ma, sa = rgb[mask_a & skin].mean(0), rgb[mask_a & skin].std(0)
    k = np.clip(sh / np.maximum(sa, 1e-3), 1.0, 1.15)
    m = mask_a & ~mask_h
    rgb[m] = np.clip((rgb[m] - ma) * k + mh, 0, 1)
    # Inselränder um 24 px nach außen auffüllen
    bg = rgb.sum(-1) < 0.06
    for _ in range(24):
        if not bg.any(): break
        acc = np.zeros_like(rgb); cnt = np.zeros(bg.shape, np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            src = np.roll(np.roll(rgb, dy, 0), dx, 1); ok = ~np.roll(np.roll(bg, dy, 0), dx, 1)
            acc += src * ok[..., None]; cnt += ok
        grow = bg & (cnt > 0)
        rgb[grow] = acc[grow] / cnt[grow][:, None]; bg &= ~grow
    a[..., :3] = rgb; img.pixels.foreach_set(a.ravel()); img.update()
    print('HAUTTON hand', mh.round(3), 'arm vorher', ma.round(3), 'kontrast', k.round(2), 'pixel', int(m.sum()))
bmesh.update_edit_mesh(body.data); bpy.ops.object.mode_set(mode='OBJECT')
body.name = 'arme'
print('ARME_TRIS', sum(len(p.vertices) - 2 for p in body.data.polygons))
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); body.select_set(True)
bpy.ops.export_scene.gltf(filepath=dst, use_selection=True, export_format='GLB', export_animations=False, export_skins=True,
                          export_yup=True, export_tangents=True, export_image_format='JPEG', export_jpeg_quality=90)
