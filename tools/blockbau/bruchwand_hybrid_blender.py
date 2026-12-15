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
i_blk = -1
for j in range(H):
    for i in range(W):
        i_blk += 1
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
            ml = o.data.uv_layers; idl = ml[1] if len(ml) > 1 else None
            if idl is not None:
                at = o.data.attributes.new('bid', 'FLOAT', 'CORNER'); buf = [0.0] * (2 * len(o.data.loops)); idl.data.foreach_get('uv', buf)
                at.data.foreach_set('value', [buf[2 * i] + (i_blk + 1) * 1000000.0 for i in range(len(o.data.loops))]); ml.remove(idl)
            objs.append(o)
        for o in [o for o in bpy.data.objects if o not in before and o.type != "MESH"]: bpy.data.objects.remove(o)
bpy.ops.object.select_all(action="DESELECT")
for o in objs: o.select_set(True)
bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); wand = bpy.context.object; wand.name = "wand"
print("Wand Dreiecke", sum(len(p.vertices) - 2 for p in wand.data.polygons), flush=True)
# Bruchmaterial (Schnittflaeche): vorhandenes Ziegelwand-Material (Bricks097, Planar-UV per Cube-Projektion)
bm_ = next((m for m in bpy.data.materials if m.name.startswith("ls_ziegelwand")), list(bpy.data.materials)[0]); print("Bruchmaterial", bm_.name)
mk_ = bm_.copy(); mk_.name = "ls_bruchflaeche_ziegel"
for nd in mk_.node_tree.nodes:
    if nd.type == "BSDF_PRINCIPLED": nd.inputs["Metallic"].default_value = 0.0; nd.inputs["Roughness"].default_value = 0.92
bidx = len(wand.data.materials)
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
import mathutils
from mathutils.bvhtree import BVHTree
cuts = []
for n_, (dx, dz, R, sx, sz) in enumerate(((0, 0, 0.95, 1.1, 1.0), (random.uniform(0.5, 0.9) * random.choice((-1, 1)), random.uniform(-0.6, 0.7), 0.6, 1.0, 0.9), (random.uniform(-0.8, 0.8), random.choice((-1, 1)) * random.uniform(0.6, 0.9), 0.5, 1.2, 0.8))):
    G_ = 1.55 if satz >= 4 else 1.0   # Satz 4+: grosses Loch (Lord: darf auch groesser sein)
    cuts.append(schneide_koerper(cx + dx * G_, cz + dz * G_, (R + 0.15 * random.random()) * G_, sx, sz, n_))
dg = bpy.context.evaluated_depsgraph_get()
trees = [BVHTree.FromObject(c, dg) for c in cuts]
def inside(p, scale=1.0):
    """Punkt in einem der Bruchkoerper? (Strahlen-Paritaet, 3 Richtungen, Mehrheit)"""
    q = Vector((cx + (p.x - cx) * scale, p.y, cz + (p.z - cz) * scale))
    for t in trees:
        vote = 0
        for d in (Vector((0, -1, 0)), Vector((1, 0.1, 0.2)), Vector((0, 0.3, 1))):
            n = 0; o = q.copy(); dd = d.normalized()
            for _ in range(40):
                h = t.ray_cast(o, dd)
                if h[0] is None: break
                n += 1; o = h[0] + dd * 1e-4
            vote += n % 2
        if vote >= 2: return True
    return False
def nearest(p):
    best = None
    for t in trees:
        h = t.find_nearest(p)
        if h[0] is not None and (best is None or h[3] < best[3]): best = h
    return best
for c in cuts: c.hide_render = True
me = wand.data
bm = bmesh.new(); bm.from_mesh(me); uvl = bm.loops.layers.uv.active
bm.verts.ensure_lookup_table()
# Komponenten = Einzelteile ueber die Teil-ID (bid je Ecke)
bidl = bm.loops.layers.float.get("bid"); groups = {}
for f in bm.faces:
    key = f.loops[0][bidl]; groups.setdefault(key, []).append(f)
comps = []
for key, fs in groups.items():
    vs = list({v for f in fs for v in f.verts}); comps.append((vs, fs))
print("Komponenten", len(comps), flush=True)
matname = lambda f: me.materials[f.material_index].name if f.material_index < len(me.materials) else ""
rem_v = []; cutn = 0; jit = 0; rng = random.Random(satz)
for comp, cfaces in comps:
    cc = sum((v.co for v in comp), Vector()) / len(comp)
    if cc.y > 0.0: hole = inside(cc, 1.28)       # Hintermauerwerk: kleinerer Ausbruch (Tiefenstaffelung)
    else: hole = inside(cc)
    isbrick = matname(cfaces[0]).startswith("ls_klinker")
    if hole:
        rem_v += list(comp); continue
    nr = nearest(cc)
    if nr is None or nr[3] > 0.6: continue
    if isbrick and nr[3] < 0.2 and rng.random() < 0.32:                 # Randziegel: echter Bruch im Stein
        nrm = (nr[0] - cc); nrm = nrm.normalized() if nrm.length > 1e-6 else Vector((0, -1, 0))
        # Schnittebene durch den Ziegel, schief, Teil zur Oeffnung hin abtrennen
        tilt = Vector((rng.uniform(-0.5, 0.5), rng.uniform(-0.3, 0.3), rng.uniform(-0.5, 0.5)))
        no = (nrm + tilt).normalized(); co = cc + no * rng.uniform(-0.02, 0.025)
        faces = list(cfaces); edges = list({e for f in cfaces for e in f.edges})
        r = bmesh.ops.bisect_plane(bm, geom=list(comp) + edges + faces, plane_co=co, plane_no=no, clear_outer=True)
        cut_edges = [g for g in r["geom_cut"] if isinstance(g, bmesh.types.BMEdge)]
        if len(cut_edges) >= 3:
            try:
                nf = bmesh.ops.contextual_create(bm, geom=cut_edges)["faces"]
                for f in nf:
                    f.material_index = bidx
                    for l in f.loops: p = l.vert.co; ax = max(range(3), key=lambda k: abs(f.normal[k])); u, v_ = [(p.y, p.z), (p.x, p.z), (p.x, p.y)][ax]; l[uvl].uv = (u, v_)
            except Exception as ex: pass
        cutn += 1
    elif isbrick and nr[3] < 0.25 and rng.random() < 0.28:             # ragt heraus / verdreht
        ang = rng.uniform(-0.09, 0.09); R_ = Matrix.Rotation(ang, 3, "Z"); sh = Vector((0, -rng.uniform(0.005, 0.03), 0))
        for v in comp: v.co = cc + R_ @ (v.co - cc) + sh
        jit += 1
# Moertel ohne Halt: Frontschicht-Kernzellen (Moertelflaeche) entfernen, wenn kein Ziegel mehr davor steht -> Hintermauerwerk liegt frei
rem_set = set(rem_v); brick_xz = []
for comp, cfaces in comps:
    comp = [v for v in comp if v.is_valid]; cfaces = [f for f in cfaces if f.is_valid]
    if not comp or not cfaces or comp[0] in rem_set: continue
    if matname(cfaces[0]).startswith("ls_klinker"):
        cc = sum((v.co for v in comp), Vector()) / len(comp); brick_xz.append((cc.x, cc.z))
import bisect
brick_xz.sort(); xs_ = [b[0] for b in brick_xz]; mor = 0
for comp, cfaces in comps:
    comp = [v for v in comp if v.is_valid]; cfaces = [f for f in cfaces if f.is_valid]
    if not comp or comp[0] in rem_set or not cfaces or not any(matname(f).startswith("ls_moertel") for f in cfaces): continue
    cc = sum((v.co for v in comp), Vector()) / len(comp)
    lo = bisect.bisect_left(xs_, cc.x - 0.16); hi = bisect.bisect_right(xs_, cc.x + 0.16)
    if not any(abs(bz - cc.z) < 0.05 for bx, bz in brick_xz[lo:hi]): rem_set.update(comp); mor += 1
print("Moertelzellen ohne Ziegel entfernt", mor, flush=True)
bmesh.ops.delete(bm, geom=[v for v in rem_set if v.is_valid], context="VERTS")
bm.to_mesh(me); bm.free()
for c in cuts: bpy.data.objects.remove(c)
print("entfernt", len(rem_v), "Randbrueche", cutn, "verschoben", jit, "Flaechen", len(me.polygons), flush=True)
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
