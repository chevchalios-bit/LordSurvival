"""Block-Bauer 15.12.2026, Veredelungsrunde: wandelt fertige PBR-Props (Poly Haven CC0, Fab-Bibliothek) in Spielbloecke um.
Aufruf: blender -b -P konvertiere_props.py -- <konfig.json> <ausgabeordner>
Konfig: Liste {src, id, tris, tex} - Decimate auf Zieldreiecke, Fusspunkt unten Mitte, Texturen auf tex px, Kollision als <id>-convcolonly (Konvex-Huelle <= 120 Flaechen)."""
import bpy, bmesh, sys, os, json, math, hashlib
from mathutils import Vector

a = sys.argv[sys.argv.index("--") + 1:]
cfg = json.load(open(a[0], encoding="utf-8")); out = a[1]; os.makedirs(out, exist_ok=True)
res = []

def bind_textures(tex_dir):
    """Bindet PBR-Texturen aus tex_dir an Materialien ohne Basisfarb-Bild (FBX-Importe). Zuordnung ueber Materialname im Dateinamen, sonst Einzelmaterial."""
    exts = (".png", ".jpg", ".jpeg", ".tga")
    files = []
    for r, _, fs in os.walk(tex_dir):
        files += [os.path.join(r, f) for f in fs if f.lower().endswith(exts)]
    kinds = {"base": ("basecolor", "base_color", "diffuse", "albedo", "color", "_d."), "rough": ("roughness", "rough", "_r."), "metal": ("metallic", "metalic", "metal", "_m."), "normal": ("normal", "nrm", "_n.")}
    mats = [m for o in bpy.context.scene.objects if o.type == "MESH" for m in o.data.materials if m]
    mats = list(dict.fromkeys(mats))
    for m in mats:
        m.use_nodes = True; nt = m.node_tree
        bs = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bs is None: continue
        if bs.inputs["Base Color"].is_linked: continue
        key = m.name.lower().replace(" ", "").replace(".001", "")
        def pick(kind):
            cands = [f for f in files if any(t in os.path.basename(f).lower() for t in kinds[kind]) and "ambient" not in f.lower() and "_ao" not in f.lower() and "orm" not in os.path.basename(f).lower()]
            sub = [f for f in cands if key and key[:6] in os.path.basename(f).lower().replace(" ", "").replace("_", "")]
            if sub: return sorted(sub)[0]
            if len(mats) == 1 and cands: return sorted(cands)[0]
            return None
        for kind in ("base", "rough", "metal", "normal"):
            f = pick(kind)
            if not f: continue
            im = bpy.data.images.load(f); tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = im
            if kind != "base": im.colorspace_settings.name = "Non-Color"
            if kind == "base": nt.links.new(tn.outputs["Color"], bs.inputs["Base Color"])
            elif kind == "normal":
                nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], bs.inputs["Normal"])
            else:
                sp = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(tn.outputs["Color"], sp.inputs["Color"])
                nt.links.new(sp.outputs["Green" if kind == "rough" else "Blue"], bs.inputs["Roughness" if kind == "rough" else "Metallic"])

def run(c):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    (bpy.ops.import_scene.fbx(filepath=c["src"]) if c["src"].lower().endswith(".fbx") else bpy.ops.import_scene.gltf(filepath=c["src"]))
    sc = bpy.context.scene
    if c.get("tex_dir"): bind_textures(c["tex_dir"])
    objs = [o for o in sc.objects if o.type == "MESH"]
    for o in list(objs):
        if "col" in o.name.lower().replace("color", ""):
            bpy.data.objects.remove(o, do_unlink=True)
    objs = [o for o in sc.objects if o.type == "MESH"]
    for o in sc.objects: o.select_set(False)
    # Transformationen anwenden (Eltern loesen, Welttransformation fest)
    for o in objs:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    for o in sc.objects:
        if o.type == "EMPTY": bpy.data.objects.remove(o, do_unlink=True)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    sk = c.get("scale", 1.0)
    if sk != 1.0:
        for o in objs: o.scale = (o.scale[0] * sk, o.scale[1] * sk, o.scale[2] * sk); o.location = o.location * sk
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    total = sum(len(o.data.polygons) for o in objs)   # grob (Quads/Tris gemischt)
    tri0 = 0
    for o in objs:
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); tri0 += len(o.data.polygons)
    ratio = min(1.0, c["tris"] / max(tri0, 1))
    if ratio < 1.0:
        for o in objs:
            bpy.context.view_layer.objects.active = o
            m = o.modifiers.new("dec", "DECIMATE"); m.decimate_type = "COLLAPSE"; m.ratio = ratio; m.use_collapse_triangulate = True
            bpy.ops.object.modifier_apply(modifier="dec")
    tri1 = sum(len(o.data.polygons) for o in objs)
    # Fusspunkt unten Mitte
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    sh = Vector((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z))
    for o in objs:
        o.location = o.location + sh
    bpy.context.view_layer.update()
    for o in objs: o.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    # Texturen verkleinern
    for img in bpy.data.images:
        if img.size[0] > c.get("tex", 1024):
            f = c.get("tex", 1024) / img.size[0]; img.scale(int(img.size[0] * f), int(img.size[1] * f))
    # Kollision: Konvex-Huelle des Ergebnisses, danach auf <= 120 Flaechen eindampfen
    bm = bmesh.new()
    for o in objs:
        me = o.data.copy(); bm2 = bmesh.new(); bm2.from_mesh(me); bmesh.ops.transform(bm2, matrix=o.matrix_world, verts=bm2.verts); tmp = bpy.data.meshes.new("t"); bm2.to_mesh(tmp); bm2.free(); bm.from_mesh(tmp)
    h = bmesh.ops.convex_hull(bm, input=bm.verts[:]); bmesh.ops.delete(bm, geom=h["geom_interior"] + h["geom_unused"], context="VERTS") if (h["geom_interior"] or h["geom_unused"]) else None
    for ang in (0.05, 0.1, 0.2, 0.3, 0.45, 0.6, 0.8):
        if len(bm.faces) <= 120: break
        bmesh.ops.dissolve_limit(bm, angle_limit=ang, verts=bm.verts[:], edges=bm.edges[:])
    vmaxz = max(p.z for p in pts) + sh.z
    if len(bm.faces) > 120 or max(v.co.z for v in bm.verts) > vmaxz + 0.03:   # Notfall/Ueberstand: Quader um das sichtbare Modell
        xs = [p.x + sh.x for p in pts]; ys = [p.y + sh.y for p in pts]; zs = [p.z + sh.z for p in pts]
        bm.clear(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts: v.co.x = (min(xs) if v.co.x < 0 else max(xs)); v.co.y = (min(ys) if v.co.y < 0 else max(ys)); v.co.z = (min(zs) if v.co.z < 0 else max(zs))
    colme = bpy.data.meshes.new("col"); bm.to_mesh(colme); bm.free()
    col = bpy.data.objects.new(c["id"] + "-convcolonly", colme); sc.collection.objects.link(col)
    bpy.context.view_layer.objects.active = col; col.select_set(True)
    # Wurzel
    root = bpy.data.objects.new(c["id"], None); sc.collection.objects.link(root)
    for o in objs + [col]: o.parent = root
    for i, o in enumerate(objs): o.name = c["id"] + "_mesh" + (str(i) if i else "")
    for o in sc.objects: o.select_set(True)
    for im in bpy.data.images:
        if im.name not in ("Render Result", "Viewer Node"): im.name = "t" + hashlib.md5((c["id"] + im.name).encode()).hexdigest()[:8]
    p = os.path.join(out, c["id"] + ".glb")
    bpy.ops.export_scene.gltf(filepath=p, export_format="GLB", export_image_format="JPEG", export_jpeg_quality=88, export_apply=True, export_yup=True, use_selection=False)
    dims = [round(hi[i] - lo[i], 3) for i in range(3)]
    res.append(dict(id=c["id"], src=c["src"], tris_vorher=tri0, tris_nachher=tri1, dims_blender_xyz=dims, mb=round(os.path.getsize(p) / 1e6, 2)))
    print("OK", c["id"], tri0, "->", tri1, dims, round(os.path.getsize(p) / 1e6, 2), "MB", flush=True)
for c in cfg:
    try: run(c)
    except Exception as e: print('FAIL', c['id'], str(e)[:100], flush=True)
json.dump(res, open(os.path.join(out, "..", "konvertierung.json"), "w", encoding="utf-8"), indent=1)
