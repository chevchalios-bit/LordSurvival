"""Echter Wanddurchbruch per Boolean (Lord 15.12.): blender -b -P bruchwand_blender.py -- <glb-ordner> <ausgabe-ordner> <art> <satz-nr>
Setzt aus den echten Wandset-Bloecken eine 5x4-Wand zusammen, schneidet einen verformten Trichter-Koerper (vorn breit, hinten schmal, Displace) per Boolean heraus,
weist die Schnittflaechen dem Bruchmaterial zu und teilt die Wand an den 1-m-Grenzen wieder in Bloecke (Randbloecke passen so automatisch aneinander)."""
import bpy, bmesh, sys, os, math, re, random
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index("--") + 1:]; src, dst, art, satz = a[0], a[1], a[2], int(a[3]); os.makedirs(dst, exist_ok=True)
random.seed(satz * 17 + 3)
bpy.ops.wm.read_factory_settings(use_empty=True)
V = "verwittert"; W, H = 5, 4
def base(n): return re.sub(r"\.\d{3}$", "", n)
objs = []
for j in range(H):
    for i in range(W):
        form = "krone" if j == H - 1 else "voll"
        n = f"ls_block_wandset_{art}_{form}_1x1_{V}.glb"
        before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(src, n))
        new = [o for o in bpy.data.objects if o not in before]
        for o in new:
            if o.type == "MESH" and "col" in o.name.lower().split("_mesh")[-1].replace("-", "_"): bpy.data.objects.remove(o); continue
        for o in [o for o in bpy.data.objects if o not in before and o.type == "MESH"]:
            mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix.Translation((i, 0, j)) @ mw
            for k, sl in enumerate(o.material_slots):
                if sl.material: sl.material = bpy.data.materials.get(base(sl.material.name), sl.material)
            objs.append(o)
        for o in [o for o in bpy.data.objects if o not in before and o.type != "MESH"]: bpy.data.objects.remove(o)
bpy.ops.object.select_all(action="DESELECT")
for o in objs: o.select_set(True)
bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); wand = bpy.context.object; wand.name = "wand"
print("Wand Dreiecke", sum(len(p.vertices) - 2 for p in wand.data.polygons), flush=True)
# Bruchmaterial (Schnittflaeche): vorhandenes Ziegelwand-Material (Bricks097, Planar-UV per Cube-Projektion)
bm_ = next((m for m in bpy.data.materials if m.name.startswith("ls_ziegelwand")), list(bpy.data.materials)[0]); print("Bruchmaterial", bm_.name)
mk_ = bm_.copy(); mk_.name = "ls_bruchflaeche_ziegel"; bidx = len(wand.data.materials)
wand.data.materials.append(mk_)
# Trichter-Schneidkoerper: 3 ueberlappende, verformte Ellipsoide (vorn breit, hinten schmaler) -> unregelmaessige, nicht runde Kontur
def schneide_koerper(cx, cz, R, sx, sz, seed):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=5, radius=R, location=(cx, -0.75, cz)); cut = bpy.context.object
    cut.data.materials.append(mk_)
    cut.scale = (sx, 2.6, sz); bpy.ops.object.transform_apply(scale=True)
    for k, (sz_, st) in enumerate(((1.1, 0.6), (0.45, 0.32), (0.22, 0.2))):
        t = bpy.data.textures.new(f"t{seed}_{k}", "VORONOI" if k == 2 else "CLOUDS"); t.noise_scale = sz_ * (0.8 + 0.4 * random.random())
        if k < 2: t.noise_depth = 2
        dm = cut.modifiers.new(f"d{k}", "DISPLACE"); dm.texture = t; dm.strength = st; dm.mid_level = 0.5
        bpy.ops.object.modifier_apply(modifier=dm.name)
    return cut
cx = 2.5 + random.uniform(-0.5, 0.5); cz = 1.7 + random.uniform(-0.3, 0.3)
for n_, (dx, dz, R, sx, sz) in enumerate(((0, 0, 0.95, 1.1, 1.0), (random.uniform(0.5, 0.9) * random.choice((-1, 1)), random.uniform(-0.6, 0.7), 0.6, 1.0, 0.9), (random.uniform(-0.8, 0.8), random.choice((-1, 1)) * random.uniform(0.6, 0.9), 0.5, 1.2, 0.8))):
    cut = schneide_koerper(cx + dx, cz + dz, R + 0.15 * random.random(), sx, sz, n_)
    bpy.context.view_layer.objects.active = wand
    bo = wand.modifiers.new("b", "BOOLEAN"); bo.operation = "DIFFERENCE"; bo.object = cut; bo.solver = "EXACT"; bo.use_self = True; bo.material_mode = "TRANSFER"
    bpy.ops.object.modifier_apply(modifier=bo.name)
    bpy.data.objects.remove(cut)
print("nach Boolean", len(wand.data.polygons), "Flaechen", flush=True)
# Flaechen ohne UV/mit Cutter-Material (Material-Index der Boolean-Schnittflaeche = letzter Slot oder 0): Cube-Projektion auf Flaechen mit Nullflaeche
me = wand.data; uv = me.uv_layers.active
bm = bmesh.new(); bm.from_mesh(me); uvl = bm.loops.layers.uv.active
nz = 0
for f in bm.faces:
    u0 = f.loops[0][uvl].uv; z = f.material_index == bidx
    if z:
        f.material_index = bidx; nz += 1; n = f.normal; ax = max(range(3), key=lambda k: abs(n[k]))
        for l in f.loops:
            p = l.vert.co; u, v = [(p.y, p.z), (p.x, p.z), (p.x, p.y)][ax]; l[uvl].uv = (u, v)
bm.to_mesh(me); bm.free(); print("Bruchflaechen", nz, flush=True)
# zerlegen in Bloecke
def schneide(i, j):
    bm = bmesh.new(); bm.from_mesh(me)
    for (co, no, inner) in (((i - 0.5, 0, 0), (1, 0, 0), True), ((i + 0.5, 0, 0), (1, 0, 0), False), ((0, 0, j), (0, 0, 1), True), ((0, 0, j + 1), (0, 0, 1), False)):
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=co, plane_no=no, clear_inner=inner, clear_outer=not inner)
    return bm
for j in range(H):
    for i in range(W):
        bm = schneide(i, j)
        if len(bm.faces) < 12: bm.free(); continue
        bmesh.ops.translate(bm, verts=bm.verts, vec=(-i, 0, -j))
        name = f"ls_block_wandset_{art}_loch{satz}_{i}{j}_1x1_{V}"
        m2 = bpy.data.meshes.new(name + "_mesh"); bm.to_mesh(m2)
        for mt in me.materials: m2.materials.append(mt)
        ob = bpy.data.objects.new(name + "_mesh", m2); root = bpy.data.objects.new(name, None); bpy.context.collection.objects.link(root); bpy.context.collection.objects.link(ob); ob.parent = root
        # Kollision: 0,25-m-Saeulen ueber belegte Spalten
        cells = {}
        for v in bm.verts:
            kx = min(3, max(0, int((v.co.x + 0.5) * 4))); kz = min(3, max(0, int(v.co.z * 4)))
            c = cells.setdefault((kx, kz), [9, -9]); c[0] = min(c[0], v.co.y); c[1] = max(c[1], v.co.y)
        cv, cf = [], []
        for (kx, kz), (y0, y1) in cells.items():
            if y1 - y0 < 0.04: continue
            x0 = -0.5 + kx * 0.25; z0 = kz * 0.25; b0 = len(cv)
            cv += [(x0 + dx, y0 + dy * (y1 - y0), z0 + dz) for dx in (0, 0.25) for dy in (0, 1) for dz in (0, 0.25)]
            for f_ in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)): cf.append(tuple(b0 + q for q in f_))
        cm = bpy.data.meshes.new(name + "-col"); cm.from_pydata(cv, [], cf); co_ = bpy.data.objects.new(name + "-col", cm); bpy.context.collection.objects.link(co_); co_.parent = root
        bm.free()
        bpy.ops.object.select_all(action="DESELECT"); root.select_set(True); ob.select_set(True); co_.select_set(True)
        bpy.ops.export_scene.gltf(filepath=os.path.join(dst, name + ".glb"), use_selection=True, export_format="GLB", export_yup=True, export_apply=True, export_materials="EXPORT")
        print("OK", name, flush=True)
