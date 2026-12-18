"""BB4-Bibliothek (bpy 5.0): prozedurale Materialien -> Bake auf eigenes UV-Atlas -> GLB im Block-Knotenvertrag.
Master v19 Kap. 04d / S19 / S21: 1 Einheit = 1 m, Ursprung unten Mitte, Front = glTF +Z (Blender -Y), keine Emission.
Texturen nur CC0 (Poly Haven), Quelle je Material in extras textur_quelle."""
import bpy, math, os, json
from mathutils import Vector, Matrix

Q = os.environ.get("BB4_Q", "/home/user/bb4/q/tex/")


def neu():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"
    return sc


def srgb(c):
    """sRGB 0..255 -> linear."""
    def f(v):
        v = v / 255.0
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    return (f(c[0]), f(c[1]), f(c[2]), 1.0)


# ---------- Geometrie ----------
def lathe(name, prof, segs=48, smooth=True, z0=0.0, cap_top=True, cap_bot=True):
    """Drehkoerper aus Profil [(r, z), ...] von unten nach oben (r=0 erlaubt)."""
    import bmesh
    me = bpy.data.meshes.new(name); bm = bmesh.new(); rings = []
    for (r, z) in prof:
        if r <= 1e-6: rings.append([bm.verts.new((0, 0, z + z0))]); continue
        rings.append([bm.verts.new((r * math.cos(2 * math.pi * i / segs), r * math.sin(2 * math.pi * i / segs), z + z0)) for i in range(segs)])
    for a, b in zip(rings, rings[1:]):
        if len(a) == 1 and len(b) == 1: continue
        if len(a) == 1:
            for i in range(segs): bm.faces.new((a[0], b[i], b[(i + 1) % segs]))
        elif len(b) == 1:
            for i in range(segs): bm.faces.new((a[i], b[0], a[(i + 1) % segs])[::-1] if False else (a[(i + 1) % segs], a[i], b[0]))
        else:
            for i in range(segs): bm.faces.new((a[i], a[(i + 1) % segs], b[(i + 1) % segs], b[i]))
    if cap_bot and len(rings[0]) > 1: bm.faces.new(list(reversed(rings[0])))
    if cap_top and len(rings[-1]) > 1: bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if smooth: glatt(o)
    return o


def glatt(o, winkel=40):
    for p in o.data.polygons: p.use_smooth = True
    try:
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.select_all(action="DESELECT"); o.select_set(True)
        bpy.ops.object.shade_auto_smooth(angle=math.radians(winkel))
    except Exception:
        pass


def wuerfel(name, x0, x1, y0, y1, z0, z1, fase=0.0, segs=2):
    bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object; o.name = name
    o.scale = (x1 - x0, y1 - y0, z1 - z0); o.location = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)
    bpy.ops.object.transform_apply(location=True, scale=True)
    if fase > 0:
        m = o.modifiers.new("f", "BEVEL"); m.width = fase; m.segments = segs; m.limit_method = "ANGLE"
        bpy.ops.object.modifier_apply(modifier=m.name)
    glatt(o, 35)
    return o


def zyl(name, r, z0, z1, segs=32, x=0, y=0, fase=0.0, achse="Z"):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=z1 - z0, vertices=segs); o = bpy.context.object; o.name = name
    if achse == "X": o.rotation_euler = (0, math.pi / 2, 0)
    if achse == "Y": o.rotation_euler = (math.pi / 2, 0, 0)
    bpy.ops.object.transform_apply(rotation=True)
    if achse == "Z": o.location = (x, y, (z0 + z1) / 2)
    bpy.ops.object.transform_apply(location=True)
    if fase > 0:
        m = o.modifiers.new("f", "BEVEL"); m.width = fase; m.segments = 2; m.limit_method = "ANGLE"
        bpy.ops.object.modifier_apply(modifier=m.name)
    glatt(o, 35)
    return o


def verbinden(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = name; o.data.name = name
    return o


def anwenden(o):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


# ---------- Material-Bausteine ----------
class NB:
    """Knotenbaukasten fuer ein Material; out(farbe, rauh, metall, normal) setzt Principled + merkt Ausgaenge fuers Backen."""
    def __init__(self, name):
        self.m = bpy.data.materials.new(name); self.m.use_nodes = True; self.nt = self.m.node_tree; self.N = self.nt.nodes; self.L = self.nt.links
        for n in list(self.N): self.N.remove(n)
        self.co = self.N.new("ShaderNodeTexCoord").outputs["Object"]
        self.geo = self.N.new("ShaderNodeNewGeometry")

    def n(self, typ, **kw):
        x = self.N.new(typ)
        for k, v in kw.items():
            if hasattr(x, k): setattr(x, k, v)
            else: x.inputs[k].default_value = v
        return x

    def link(self, a, b): self.L.new(a, b); return b

    def wert(self, v):
        x = self.n("ShaderNodeValue"); x.outputs[0].default_value = v; return x.outputs[0]

    def mathe(self, op, a, b=None, clamp=False):
        x = self.n("ShaderNodeMath", operation=op); x.use_clamp = clamp
        for i, v in enumerate((a, b)):
            if v is None: continue
            if isinstance(v, (int, float)): x.inputs[i].default_value = v
            else: self.link(v, x.inputs[i])
        return x.outputs[0]

    def mix(self, fac, a, b, typ="MIX"):
        x = self.n("ShaderNodeMix", data_type="RGBA", blend_type=typ); x.clamp_factor = True
        for sock, v in ((x.inputs[0], fac), (x.inputs[6], a), (x.inputs[7], b)):
            if isinstance(v, (int, float)): sock.default_value = v
            elif isinstance(v, tuple): sock.default_value = v
            else: self.link(v, sock)
        return x.outputs[2]

    def mixf(self, fac, a, b):
        x = self.n("ShaderNodeMix", data_type="FLOAT"); x.clamp_factor = True
        for sock, v in ((x.inputs[0], fac), (x.inputs[2], a), (x.inputs[3], b)):
            if isinstance(v, (int, float)): sock.default_value = v
            else: self.link(v, sock)
        return x.outputs[0]

    def vek(self, skala=(1, 1, 1), versatz=(0, 0, 0), co=None):
        m = self.n("ShaderNodeMapping"); m.inputs["Scale"].default_value = skala; m.inputs["Location"].default_value = versatz
        self.link(co or self.co, m.inputs["Vector"]); return m.outputs[0]

    def rausch(self, skala, detail=4, rauh=0.55, vek=None, w=0.0, dim="3D"):
        x = self.n("ShaderNodeTexNoise"); x.noise_dimensions = dim; x.inputs["Scale"].default_value = skala; x.inputs["Detail"].default_value = detail
        x.inputs["Roughness"].default_value = rauh
        if dim == "4D": x.inputs["W"].default_value = w
        self.link(vek or self.co, x.inputs["Vector"]); return x.outputs["Fac"]

    def voronoi(self, skala, vek=None, feature="F1", aus="Distance"):
        x = self.n("ShaderNodeTexVoronoi", feature=feature); x.inputs["Scale"].default_value = skala
        self.link(vek or self.co, x.inputs["Vector"]); return x.outputs[aus]

    def stufe(self, v, a, b):
        """smoothstep(a, b, v)"""
        x = self.n("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP"); self.link(v, x.inputs["Value"])
        x.inputs["From Min"].default_value = a; x.inputs["From Max"].default_value = b; return x.outputs[0]

    def bild(self, pid, k, skala=1.0, farbe=True, vek=None, blend=0.25):
        p = Q + "%s_%s_2k.jpg" % (pid, k)
        t = self.n("ShaderNodeTexImage"); t.image = bpy.data.images.load(p, check_existing=True); t.projection = "BOX"; t.projection_blend = blend
        if not farbe: t.image.colorspace_settings.name = "Non-Color"
        self.link(vek or self.vek((skala, skala, skala)), t.inputs["Vector"]); return t

    def scan(self, pid, skala=1.0, vek=None):
        """(farbe, rauheit, metall, normal-farbe) eines Poly-Haven-Sets."""
        v = vek or self.vek((skala, skala, skala))
        d = self.bild(pid, "diff", vek=v); a = self.bild(pid, "arm", farbe=False, vek=v); nn = self.bild(pid, "nor_gl", farbe=False, vek=v)
        sp = self.n("ShaderNodeSeparateColor"); self.link(a.outputs["Color"], sp.inputs["Color"])
        return d.outputs["Color"], sp.outputs["Green"], sp.outputs["Blue"], nn.outputs["Color"]

    def normal(self, farbe, staerke=1.0, hoehe=None, hstaerke=0.3, hdist=0.002):
        nm = self.n("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = staerke; self.link(farbe, nm.inputs["Color"]); nrm = nm.outputs["Normal"]
        if hoehe is not None:
            b = self.n("ShaderNodeBump"); b.inputs["Strength"].default_value = hstaerke; b.inputs["Distance"].default_value = hdist
            self.link(hoehe, b.inputs["Height"]); self.link(nrm, b.inputs["Normal"]); nrm = b.outputs["Normal"]
        return nrm

    def kante(self, radius=0.004):
        """0 = Flaeche, 1 = scharfe konvexe Kante (Bevel-Normale gegen Geometrienormale)."""
        bv = self.n("ShaderNodeBevel"); bv.samples = 8; bv.inputs["Radius"].default_value = radius
        d = self.n("ShaderNodeVectorMath", operation="DOT_PRODUCT"); self.link(bv.outputs[0], d.inputs[0]); self.link(self.geo.outputs["Normal"], d.inputs[1])
        return self.mathe("SUBTRACT", 1.0, d.outputs["Value"], clamp=True)

    def hoehe_z(self):
        s = self.n("ShaderNodeSeparateXYZ"); self.link(self.co, s.inputs[0]); return s.outputs["X"], s.outputs["Y"], s.outputs["Z"]

    def out(self, farbe, rauh, metall, nrm=None, alpha=None):
        b = self.n("ShaderNodeBsdfPrincipled")
        for k, v in (("Base Color", farbe), ("Roughness", rauh), ("Metallic", metall), ("Normal", nrm), ("Alpha", alpha)):
            if v is None: continue
            if isinstance(v, (int, float, tuple)): b.inputs[k].default_value = v
            else: self.link(v, b.inputs[k])
        o = self.n("ShaderNodeOutputMaterial"); self.link(b.outputs[0], o.inputs["Surface"])
        self.bsdf, self.ausgang = b, o
        # fuer Metall-Bake: Emission an Metall
        e = self.n("ShaderNodeEmission"); self._metall_em = e
        if isinstance(metall, (int, float)): e.inputs["Color"].default_value = (metall, metall, metall, 1)
        else: self.link(metall, e.inputs["Color"])
        return self.m


# ---------- Backen ----------
def uv_atlas(o, rand=0.004, winkel=60):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(winkel), island_margin=rand, area_weight=0.0, scale_to_bounds=False)
    try: bpy.ops.uv.pack_islands(margin=rand, rotate=True)
    except Exception: pass
    bpy.ops.object.mode_set(mode="OBJECT")


def backen(o, groesse, ziel, name, ao=True, spp_ao=48):
    """Backt Farbe, Rauheit, Metall, Normal (+AO) des Objekts in Bilder; ersetzt dann alle Materialien durch EIN Bake-Material."""
    sc = bpy.context.scene; os.makedirs(ziel, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    mats = [s.material for s in o.material_slots if s.material]
    def img(k, farbe):
        im = bpy.data.images.new("%s_%s" % (name, k), groesse, groesse, alpha=False, float_buffer=False)
        if not farbe: im.colorspace_settings.name = "Non-Color"
        return im
    def ziel_knoten(im):
        for m in mats:
            t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = im; t.name = "_bake"; m.node_tree.nodes.active = t
    def weg():
        for m in mats:
            for n in [n for n in m.node_tree.nodes if n.name.startswith("_bake")]: m.node_tree.nodes.remove(n)
    sc.render.bake.margin = 8; sc.render.bake.use_selected_to_active = False
    res = {}
    # Farbe
    im = img("albedo", True); ziel_knoten(im); sc.cycles.samples = 4
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}); weg(); res["albedo"] = im
    im = img("rauh", False); ziel_knoten(im); bpy.ops.object.bake(type="ROUGHNESS"); weg(); res["rauh"] = im
    im = img("normal", False); ziel_knoten(im); sc.cycles.samples = 8; bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT"); weg(); res["normal"] = im
    # Metall per Emission
    for m in mats:
        m.node_tree.links.new(m._dummy if False else [n for n in m.node_tree.nodes if n.bl_idname == "ShaderNodeEmission"][-1].outputs[0], [n for n in m.node_tree.nodes if n.bl_idname == "ShaderNodeOutputMaterial"][0].inputs["Surface"])
    im = img("metall", False); ziel_knoten(im); sc.cycles.samples = 1; bpy.ops.object.bake(type="EMIT"); weg(); res["metall"] = im
    for m in mats:   # Ausgang wieder auf das BSDF (Material wird evtl. von weiteren Objekten genutzt)
        nt_ = m.node_tree; bs = [n for n in nt_.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled"]
        if bs: nt_.links.new(bs[-1].outputs[0], [n for n in nt_.nodes if n.bl_idname == "ShaderNodeOutputMaterial"][0].inputs["Surface"])
    if ao:
        im = img("ao", False); ziel_knoten(im); sc.cycles.samples = spp_ao; bpy.ops.object.bake(type="AO"); weg(); res["ao"] = im
    # ORM zusammensetzen (R=AO, G=Rauheit, B=Metall)
    import numpy as np
    def arr(im):
        a = np.empty(groesse * groesse * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(groesse, groesse, 4)
    r = arr(res["rauh"]); mt = arr(res["metall"]); a = arr(res["ao"]) if ao else np.ones_like(r)
    orm = bpy.data.images.new("%s_orm" % name, groesse, groesse, alpha=False); orm.colorspace_settings.name = "Non-Color"
    o_ = np.stack([np.clip(a[..., 0] * 0.6 + 0.4, 0, 1), r[..., 0], mt[..., 0], np.ones_like(r[..., 0])], -1)
    orm.pixels.foreach_set(o_.ravel())
    pf = {}
    for k, im in (("albedo", res["albedo"]), ("normal", res["normal"]), ("orm", orm)):
        p = os.path.join(ziel, "%s_%s.png" % (name, k)); im.filepath_raw = p; im.file_format = "PNG"; im.save(); pf[k] = p
    # Ein Material
    bm = bpy.data.materials.new(name); bm.use_nodes = True; nt = bm.node_tree; b = nt.nodes["Principled BSDF"]
    def tex(p, farbe):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p)
        if not farbe: t.image.colorspace_settings.name = "Non-Color"
        return t
    ta = tex(pf["albedo"], True); nt.links.new(ta.outputs["Color"], b.inputs["Base Color"])
    to = tex(pf["orm"], False); sp = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(to.outputs["Color"], sp.inputs["Color"])
    nt.links.new(sp.outputs["Green"], b.inputs["Roughness"]); nt.links.new(sp.outputs["Blue"], b.inputs["Metallic"])
    # glTF-Exporter erkennt Occlusion ueber eine Gruppe "glTF Material Output"; AO liegt im R-Kanal der ORM, Spiel liest ORM direkt
    tn = tex(pf["normal"], False); nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    o.data.materials.clear(); o.data.materials.append(bm)
    return pf


def kollision_box(name, x0, x1, y0, y1, z0, z1, eltern):
    o = wuerfel(name, x0, x1, y0, y1, z0, z1); o.data.materials.clear(); o.parent = eltern; return o


def export(pfad, wurzel, extras):
    for k, v in extras.items(): wurzel[k] = v
    bpy.ops.object.select_all(action="DESELECT")
    wurzel.select_set(True)
    for c in wurzel.children_recursive: c.select_set(True)
    os.makedirs(os.path.dirname(pfad), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=pfad, export_format="GLB", use_selection=True, export_extras=True, export_yup=True,
                              export_image_format="JPEG", export_jpeg_quality=90, export_apply=True, export_animations=False)


# ---------- gemeinsame Materialien (aus h01 verallgemeinert) ----------
def lack(name, S, basis, dunkel, bleich, spr=(62, 30, 20), wolke_skala=4.5, rauh0=0.52, chip_k=1.0, laeufer_z=(0.40, 0.12), schmutz_z=(0.34, 0.09),
         mikro="blue_metal_plate", spr_dichte=0.0):
    """Lack auf Metall mit Wolken, Sprenkeln, Kantenabplatzern (Rostkern dunkelbraun), Laeufern unten, Spritzschmutz, Ausbleichen oben.
    S = Zustandsstaerke 0..1. Farben sRGB."""
    b = NB(name)
    x, y, z = b.hoehe_z()
    wolke = b.stufe(b.rausch(wolke_skala, 7, 0.62), 0.40, 0.66)
    farbe = b.mix(b.mathe("MULTIPLY", wolke, 0.9), srgb(basis), srgb(dunkel))
    farbe = b.mix(b.mathe("MULTIPLY", b.stufe(b.rausch(16, 5, 0.6), 0.55, 0.75), 0.4), farbe, srgb(dunkel))
    bl = b.mathe("MULTIPLY", b.stufe(z, 0.3, 2.0), S * 0.55)
    farbe = b.mix(b.mathe("MULTIPLY", bl, b.stufe(b.rausch(5, 3), 0.3, 0.7)), farbe, srgb(bleich))
    sp = b.stufe(b.rausch(140, 2, 0.5), 0.70 - S * 0.06 - spr_dichte, 0.76 - S * 0.06 - spr_dichte)
    farbe = b.mix(b.mathe("MULTIPLY", sp, 0.7), farbe, srgb(spr))
    kn = b.kante(0.006)
    ab = b.mathe("ADD", b.mathe("MULTIPLY", kn, 1.8), b.mathe("MULTIPLY", b.rausch(28, 5, 0.65), 0.55))
    t0 = 1.18 - S * 0.42 * chip_k
    chip = b.stufe(ab, t0, t0 + 0.06)
    rc, rr, _, rn = b.scan("rusty_metal_02", 3.0)
    rostkern = b.mix(0.62, rc, srgb((54, 33, 22)))
    grund = b.mix(b.stufe(ab, t0 + 0.08, t0 + 0.18), srgb((46, 42, 40)), rostkern)
    farbe = b.mix(chip, farbe, grund)
    la = b.mathe("MULTIPLY", b.stufe(b.rausch(1.0, 4, 0.6, vek=b.vek((26, 26, 1.6))), 0.55 - S * 0.12, 0.75), b.stufe(z, laeufer_z[0], laeufer_z[1]))
    la = b.mathe("MULTIPLY", la, max(0.0, min(1.0, -0.1 + 1.0 * S)))
    farbe = b.mix(b.mathe("MULTIPLY", la, 0.55), farbe, srgb((70, 34, 22)))
    sm = b.mathe("MULTIPLY", b.stufe(z, schmutz_z[0], schmutz_z[1]), b.stufe(b.rausch(9, 5), 0.35, 0.65))
    farbe = b.mix(b.mathe("MULTIPLY", sm, 0.35 + 0.5 * S), farbe, srgb((70, 60, 48)))
    r = b.mathe("ADD", rauh0 + 0.2 * S, b.mathe("MULTIPLY", wolke, 0.12))
    r = b.mixf(chip, r, 0.78); r = b.mixf(sm, r, 0.9)
    _, _, _, pn = b.scan(mikro, 4.0)
    nrm = b.normal(pn, 0.25, b.mathe("SUBTRACT", 0.0, chip), 0.35, 0.0015)
    return b.out(farbe, r, 0.0, nrm)


def einfach(name, farbe, rauh=0.6, metall=0.0, scan=None, skala=4.0, mischen=0.6, nstaerke=0.5):
    b = NB(name)
    if scan:
        c, r, m, n = b.scan(scan, skala)
        f = b.mix(mischen, c, srgb(farbe))
        return b.out(f, rauh, metall, b.normal(n, nstaerke))
    return b.out(srgb(farbe), rauh, metall)


def bild_mat(name, pfad, rauh=0.5, metall=0.0, alpha=False):
    """Material aus fertigem Bild (UV), z. B. Schild, Glas. alpha=True -> Bildalpha, BLEND."""
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(pfad, check_existing=True)
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = rauh; b.inputs["Metallic"].default_value = metall
    if alpha:
        nt.links.new(t.outputs["Alpha"], b.inputs["Alpha"])
        try: m.surface_render_method = "BLENDED"
        except Exception: m.blend_method = "BLEND"
    return m


def flaeche(name, p0, eu, ev, mat=None):
    """Rechteck p0 + u*eu + v*ev mit UV 0..1 (u nach rechts, v nach oben)."""
    import bmesh
    me = bpy.data.meshes.new(name); bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    p0 = Vector(p0); eu = Vector(eu); ev = Vector(ev)
    vs = [bm.verts.new(p0), bm.verts.new(p0 + eu), bm.verts.new(p0 + eu + ev), bm.verts.new(p0 + ev)]
    f = bm.faces.new(vs)
    for l, uv in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uvl].uv = uv
    bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if mat: o.data.materials.append(mat)
    return o


def glas_bild(pfad, S, saat, bruch=0, w=1024, h=1024, ton=(72, 80, 78), alpha0=0.24):
    """Glas-RGBA (numpy/PIL): Grundton, Schmutzwolken unten/Rand, Regenlaeufer, bruch 0 = heil, 1 = Spinnennetz mit Loch, 2 = weitgehend raus (Scherben am Rahmen)."""
    import numpy as np
    from PIL import Image, ImageDraw, ImageFilter
    rng = np.random.default_rng(saat)
    def wolken(sk, okt=5):
        a = np.zeros((h, w), np.float32)
        for o in range(okt):
            n = max(2, int(sk * 2 ** o)); g = rng.random((n + 1, n + 1)).astype(np.float32)
            a += np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32) / 255 / 2 ** o
        return a / a.max()
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); vy = 1 - yy / h
    rand = np.minimum(np.minimum(xx, w - 1 - xx) / w, np.minimum(yy, h - 1 - yy) / h)
    sch = np.clip((wolken(3) - 0.45) * 2.2, 0, 1) * (0.35 + 0.65 * np.clip(1 - vy * 1.6, 0, 1)) + np.clip(1 - rand / 0.06, 0, 1) * 0.6
    sch = np.clip(sch * (0.35 + 0.9 * S), 0, 1)
    # Regenlaeufer
    lauf = np.zeros((h, w), np.float32)
    for i in range(int(25 + 60 * S)):
        x0 = rng.integers(0, w); l = rng.integers(h // 8, h // 2); y0 = rng.integers(0, h // 3)
        lauf[y0:y0 + l, max(0, x0 - 1):x0 + 2] += rng.uniform(0.15, 0.4)
    lauf = np.asarray(Image.fromarray((np.clip(lauf, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)), np.float32) / 255
    c = np.array(ton, np.float32) / 255; dreck = np.array((92, 84, 70), np.float32) / 255
    rgb = c[None, None, :] * (1 - sch[..., None] * 0.8) + dreck[None, None, :] * sch[..., None] * 0.8
    rgb = rgb * (1 - lauf[..., None] * 0.3) + lauf[..., None] * 0.3 * np.array((0.55, 0.53, 0.48))
    a = alpha0 + sch * 0.5 + lauf * 0.2
    img = Image.fromarray((np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)]) * 255).astype(np.uint8), "RGBA")
    if bruch:
        lay = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
        cx, cy = rng.uniform(0.3, 0.7) * w, rng.uniform(0.35, 0.65) * h
        strahlen = [rng.uniform(0, 2 * np.pi) for _ in range(int(rng.integers(9, 15)))]
        for ang in strahlen:
            pts = [(cx, cy)]; r = 0
            while r < w * 1.2:
                r += rng.uniform(25, 70); ang2 = ang + rng.normal(0, 0.06)
                pts.append((cx + np.cos(ang2) * r, cy + np.sin(ang2) * r))
            d.line(pts, fill=(225, 230, 228, 200), width=2)
        for k in range(1, 5):
            rr = k * rng.uniform(40, 70)
            for ang in strahlen:
                a2 = ang + rng.uniform(0.2, 0.5)
                d.line([(cx + np.cos(ang) * rr, cy + np.sin(ang) * rr), (cx + np.cos(a2) * rr * 1.05, cy + np.sin(a2) * rr * 1.05)], fill=(220, 225, 222, 170), width=1)
        img = Image.alpha_composite(img, lay)
        loch = Image.new("L", (w, h), 0); dl = ImageDraw.Draw(loch)
        if bruch == 1:
            r0 = rng.uniform(0.07, 0.12) * w
            poly = [(cx + np.cos(t) * r0 * rng.uniform(0.5, 1.3), cy + np.sin(t) * r0 * rng.uniform(0.5, 1.3)) for t in np.linspace(0, 2 * np.pi, 14, endpoint=False)]
            dl.polygon(poly, fill=255)
        else:
            # fast alles raus, gezackte Scherben am Rahmen bleiben
            pts = []
            for t in np.linspace(0, 1, 40, endpoint=False):
                for seite in range(4): pass
            inner = []
            n = 48
            for i in range(n):
                t = i / n * 2 * np.pi; ex, ey = np.cos(t), np.sin(t)
                s_ = 1 / max(abs(ex) / (w / 2), abs(ey) / (h / 2))
                tief = rng.uniform(0.04, 0.22) * (w if abs(ex) > abs(ey) else h)
                rr = s_ - tief
                inner.append((w / 2 + ex * rr, h / 2 + ey * rr))
            dl.polygon(inner, fill=255)
        ar = np.asarray(img).copy(); m_ = np.asarray(loch) > 0; ar[m_, 3] = 0
        # heller Bruchrand
        kante = np.asarray(loch.filter(ImageFilter.MaxFilter(5)), np.uint8) > 0
        rk = kante & ~m_; ar[rk, :3] = (200, 206, 204); ar[rk, 3] = 230
        img = Image.fromarray(ar, "RGBA")
    img.save(pfad)
    return pfad
