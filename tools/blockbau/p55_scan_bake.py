"""BB2 p55 Stufe 1 (Blender/bpy): CC0-Scan (Poly Haven) -> reduziertes Netz + gebackene Texturen je Zustand.

Aufruf:  /tmp/bpyenv/bin/python tools/blockbau/p55_scan_bake.py -- <job.json> <ausgabeordner>
Job: {"quelle": gltf, "objekte": [namen] | null, "anordnung": [[name, x, y, rotz_grad, skala, rotx, roty]...] | null,
      "skala": f, "faces": Ziel-Dreiecke, "albedo": [{"name": .., "zustand": .., "farbe": "grau|rotweiss|gelbschwarz", "saat": n}],
      "geometrie": [{"name": .., "art": "ganz|abplatzer|bruch", "saat": n}], "aufloesung": 2048}
Ausgabe je Geometrie <name>.npz (P Y-oben, N, UV, I, mat 0=Scan 1=Bruchflaeche; meta) und je Albedo <name>_alb.jpg,
einmal nor.jpg (Tangentenraum, OpenGL) und orm.jpg. Koordinaten: x Laenge, y oben, z Tiefe (vorn +z), Mitte x/z = 0, Boden y = 0.
Zustaende werden in Objektkoordinaten gebacken (Schmutzsaum, Laeufer, Moos, Warnanstrich mit Abrieb), Geometrie bleibt Scan."""
import bpy, bmesh, sys, os, json, math, random
import numpy as np
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:]
JOB = json.load(open(args[0])); OUT = args[1]; os.makedirs(OUT, exist_ok=True)
RES = JOB.get("aufloesung", 2048)

if JOB["quelle"].endswith(".blend"): bpy.ops.wm.open_mainfile(filepath=JOB["quelle"])
else: bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 1
sc.render.bake.margin = 8

# ---------------------------------------------------------------- Scan laden, anordnen, zu einem Objekt vereinen
if not JOB["quelle"].endswith(".blend"): bpy.ops.import_scene.gltf(filepath=JOB["quelle"])
src = {o.name: o for o in bpy.data.objects if o.type == "MESH"}
teile = []
if JOB.get("anordnung"):
    for (nm, x, y, rz, s, rx, ry) in JOB["anordnung"]:
        o = src[nm].copy(); o.data = src[nm].data.copy(); bpy.context.collection.objects.link(o)
        o.matrix_world = Matrix.Identity(4)
        # Stein auf eigenen Mittelpunkt / Boden setzen
        cs = [v.co for v in o.data.vertices]; c = sum(cs, Vector()) / len(cs); zmin = min(v.z for v in cs)
        o.data.transform(Matrix.Translation((-c.x, -c.y, -zmin)))
        R = Matrix.Rotation(math.radians(rz), 4, "Z") @ Matrix.Rotation(math.radians(rx), 4, "X") @ Matrix.Rotation(math.radians(ry), 4, "Y")
        o.data.transform(Matrix.Scale(s, 4) @ R if True else R)
        zmin = min(v.co.z for v in o.data.vertices); zmax = max(v.co.z for v in o.data.vertices)
        o.data.transform(Matrix.Translation((x, y, -zmin - 0.22 * (zmax - zmin))))   # 22 % der Hoehe eingesunken (unregelmaessige Unterseite, kein Schweben)
        teile.append(o)
    for o in src.values(): bpy.data.objects.remove(o)
else:
    for o in src.values():
        o.data.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4); teile.append(o)
for o in list(bpy.data.objects):
    if o.type != "MESH": bpy.data.objects.remove(o)
bpy.ops.object.select_all(action="DESELECT")
for o in teile: o.select_set(True)
bpy.context.view_layer.objects.active = teile[0]
if len(teile) > 1: bpy.ops.object.join()
hoch = bpy.context.view_layer.objects.active; hoch.name = "hoch"
s = JOB.get("skala", 1.0)
if s != 1.0: hoch.data.transform(Matrix.Scale(s, 4))
cs = [v.co for v in hoch.data.vertices]
lo = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); hi = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
hoch.data.transform(Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z if not JOB.get("anordnung") else 0)))
cs = [v.co for v in hoch.data.vertices]
LO = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); HI = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
print("Masse hoch", [round(v, 3) for v in (HI - LO)], len(hoch.data.polygons), "Flaechen", flush=True)
mat_src = hoch.data.materials[0]

# ---------------------------------------------------------------- Niedrig-Netz
nied = hoch.copy(); nied.data = hoch.data.copy(); bpy.context.collection.objects.link(nied); nied.name = "nied"
nf = len(nied.data.polygons); ziel = JOB["faces"]
if nf > ziel:
    m = nied.modifiers.new("dec", "DECIMATE"); m.ratio = ziel / nf; m.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = nied; bpy.ops.object.modifier_apply(modifier="dec")
bm = bmesh.new(); bm.from_mesh(nied.data); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(nied.data); bm.free()
for p in nied.data.polygons: p.use_smooth = True
print("Niedrig", len(nied.data.polygons), "Dreiecke", flush=True)


# ---------------------------------------------------------------- Zustands-Material auf dem Hoch-Netz (Objektkoordinaten = Blockmeter)
def knoten_bild(nt, typ):
    for n in nt.nodes:
        if n.type == "TEX_IMAGE" and n.image and typ in n.image.name.lower(): return n
    return None


def zustand_mat(alb):
    """Kopie des Scan-Materials: Emission = Albedo mit Zustandsschicht (alb), fuer EMIT-Bake."""
    m = mat_src.copy(); nt = m.node_tree; N = nt.nodes; L = nt.links
    diff = knoten_bild(nt, "diff")
    out = [n for n in N if n.type == "OUTPUT_MATERIAL"][0]
    tc = N.new("ShaderNodeTexCoord"); sep = N.new("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], sep.inputs[0])
    geo = N.new("ShaderNodeNewGeometry"); sepn = N.new("ShaderNodeSeparateXYZ"); L.new(geo.outputs["Normal"], sepn.inputs[0])
    saat = alb.get("saat", 1)

    def rausch(skala, det=4.0, streck=(1, 1, 1), off=0.0):
        mp = N.new("ShaderNodeMapping"); L.new(tc.outputs["Object"], mp.inputs[0]); mp.inputs["Scale"].default_value = streck
        mp.inputs["Location"].default_value = (saat * 3.1 + off, saat * 1.7, saat * 0.9)
        nz = N.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = skala; nz.inputs["Detail"].default_value = det
        L.new(mp.outputs[0], nz.inputs["Vector"]); return nz.outputs["Fac"]

    def mathe(op, a, b=None, c=None, clamp=False):
        n = N.new("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
        for i, v in enumerate((a, b, c)):
            if v is None: continue
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L.new(v, n.inputs[i])
        return n.outputs[0]

    def mische(farbe_a, farbe_b, fac):
        n = N.new("ShaderNodeMix"); n.data_type = "RGBA"
        L.new(fac, n.inputs["Factor"]) if not isinstance(fac, (int, float)) else n.inputs.__setitem__
        if isinstance(fac, (int, float)): n.inputs["Factor"].default_value = fac
        for slot, f in ((6, farbe_a), (7, farbe_b)):
            if isinstance(f, tuple): n.inputs[slot].default_value = f + (1.0,) if len(f) == 3 else f
            else: L.new(f, n.inputs[slot])
        return n.outputs[2]

    farbe = diff.outputs["Color"]
    z = sep.outputs["Z"]; hoehe = HI.z - LO.z
    zr = mathe("DIVIDE", z, hoehe)                                                       # 0 unten .. 1 oben
    st = {"heil": 0.0, "verwittert": 1.0, "beschaedigt": 1.25, "zerstoert": 1.5}[alb["zustand"]]
    lum = N.new("ShaderNodeRGBToBW"); L.new(farbe, lum.inputs[0])
    # Warnanstrich (Schraegstreifen 45 Grad, 0,33 m), Abrieb an Kanten/unten + Abplatzer bis auf den Beton
    if alb.get("farbe") in ("rotweiss", "gelbschwarz", "schwarzweiss"):
        fa, fb = {"rotweiss": ((0.50, 0.035, 0.03), (0.78, 0.77, 0.73)), "gelbschwarz": ((0.62, 0.42, 0.02), (0.035, 0.033, 0.03)),
                  "schwarzweiss": ((0.03, 0.03, 0.028), (0.74, 0.73, 0.70))}[alb["farbe"]]
        diag = mathe("ADD", sep.outputs["X"], z); fr = mathe("FRACT", mathe("DIVIDE", diag, 0.66)); streif = mathe("GREATER_THAN", fr, 0.5)
        anstrich = mische(fa, fb, streif)
        tint = mathe("ADD", mathe("MULTIPLY", lum.outputs[0], 0.9), 0.62)                 # Scan-Struktur durch den Lack
        tn = N.new("ShaderNodeMix"); tn.data_type = "RGBA"; tn.blend_type = "MULTIPLY"; tn.inputs["Factor"].default_value = 1.0
        L.new(anstrich, tn.inputs[6]); cmb = N.new("ShaderNodeCombineXYZ")
        for k in range(3): L.new(tint, cmb.inputs[k])
        L.new(cmb.outputs[0], tn.inputs[7])
        band = mathe("MULTIPLY", mathe("GREATER_THAN", zr, 0.1), mathe("LESS_THAN", zr, 0.93))
        ab = rausch(9.0, 6.0); chip = mathe("GREATER_THAN", ab, 0.70 - 0.03 * st)
        fein = rausch(55.0, 2.0, off=5.0); chip2 = mathe("GREATER_THAN", fein, 0.80 - 0.03 * st)
        lack = mathe("MULTIPLY", band, mathe("SUBTRACT", 1.0, mathe("MAXIMUM", chip, chip2), clamp=True))
        farbe = mische(farbe, tn.outputs[2], lack)
    # Schmutzsaum unten (Spritzwasser), wolkig
    w = rausch(4.0, 5.0)
    saum = mathe("POWER", mathe("DIVIDE", mathe("SUBTRACT", mathe("ADD", 0.2, mathe("MULTIPLY", w, 0.12)), zr), 0.22, clamp=True), 1.4)
    farbe = mische(farbe, (0.075, 0.062, 0.045), mathe("MULTIPLY", saum, 0.6 + 0.25 * st))
    if st > 0:
        # Regenlaeufer von oben: Rauschen stark in z gestreckt
        lf = rausch(30.0, 3.0, streck=(1.0, 1.0, 0.06), off=11.0)
        lauf = mathe("MULTIPLY", mathe("GREATER_THAN", lf, 0.6), mathe("MULTIPLY", zr, 0.35 * st))
        farbe = mische(farbe, (0.10, 0.095, 0.085), lauf)
        # Moos/Algen auf oben liegenden Flaechen und am Fuss
        mo = rausch(6.0, 8.0, off=21.0)
        oben = mathe("GREATER_THAN", sepn.outputs["Z"], 0.45)
        fuss = mathe("LESS_THAN", zr, mathe("ADD", 0.08, mathe("MULTIPLY", w, 0.1)))
        moos = mathe("MULTIPLY", mathe("MAXIMUM", oben, fuss), mathe("GREATER_THAN", mo, 0.62 - 0.05 * st))
        moosfein = rausch(90.0, 3.0, off=41.0)                                             # Moos aufgerissen statt Farbklecks
        farbe = mische(farbe, (0.045, 0.055, 0.022), mathe("MULTIPLY", mathe("MULTIPLY", moos, 0.55), mathe("GREATER_THAN", moosfein, 0.42)))
        # Flechten (hell-gruenlich, klein) verstreut
        fl = rausch(40.0, 2.0, off=31.0)
        farbe = mische(farbe, (0.32, 0.34, 0.22), mathe("MULTIPLY", mathe("GREATER_THAN", fl, 0.76), 0.5 * st))
    em = N.new("ShaderNodeEmission"); L.new(farbe, em.inputs["Color"])
    L.new(em.outputs[0], out.inputs["Surface"])
    return m


def orm_mat():
    m = mat_src.copy(); nt = m.node_tree; N = nt.nodes; L = nt.links
    arm = knoten_bild(nt, "arm") or knoten_bild(nt, "rough"); out = [n for n in N if n.type == "OUTPUT_MATERIAL"][0]
    sp = N.new("ShaderNodeSeparateColor"); L.new(arm.outputs["Color"], sp.inputs[0])
    cb = N.new("ShaderNodeCombineColor"); L.new(sp.outputs[0], cb.inputs[0]); L.new(sp.outputs[1], cb.inputs[1]); cb.inputs[2].default_value = 0.0
    em = N.new("ShaderNodeEmission"); L.new(cb.outputs[0], em.inputs["Color"]); L.new(em.outputs[0], out.inputs["Surface"])
    return m


def bild(name, nonc):
    im = bpy.data.images.new(name, RES if name != "orm" else RES // 2, RES if name != "orm" else RES // 2, alpha=False)
    if nonc: im.colorspace_settings.name = "Non-Color"
    return im


def backe(typ, mat_hoch, im):
    hoch.data.materials[0] = mat_hoch
    lm = bpy.data.materials.new("lowbake"); lm.use_nodes = True
    t = lm.node_tree.nodes.new("ShaderNodeTexImage"); t.image = im; lm.node_tree.nodes.active = t
    nied.data.materials.clear(); nied.data.materials.append(lm)
    bpy.ops.object.select_all(action="DESELECT"); hoch.select_set(True); nied.select_set(True); bpy.context.view_layer.objects.active = nied
    b = sc.render.bake; b.use_selected_to_active = True; b.cage_extrusion = 0.03; b.max_ray_distance = 0.08
    if typ == "NORMAL": b.normal_space = "TANGENT"
    bpy.ops.object.bake(type=typ, use_selected_to_active=True, cage_extrusion=0.03, max_ray_distance=0.08)
    pfad = os.path.join(OUT, im.name + ".png"); im.filepath_raw = pfad; im.file_format = "PNG"; im.save()
    print("gebacken", im.name, flush=True)


hoch_orig = mat_src
backe("NORMAL", hoch_orig, bild("nor", True))
backe("EMIT", orm_mat(), bild("orm", True))
for a in JOB["albedo"]:
    backe("EMIT", zustand_mat(a), bild(a["name"] + "_alb", False))


# ---------------------------------------------------------------- Geometrie je Zustand
def zacken_schneider(name, mitte, normal, rng, gross=3.0, amp=0.05, dick=None):
    """Grosse, gezackte Schnittplatte (ein Halbraum): Gitter in der Ebene mit Rauschversatz, nach einer Seite dick gemacht."""
    bm = bmesh.new(); n = Vector(normal).normalized(); u = n.orthogonal().normalized(); v = n.cross(u)
    k = 28; vs = []
    for j in range(k + 1):
        row = []
        for i in range(k + 1):
            a = (i / k - 0.5) * gross; b = (j / k - 0.5) * gross
            d = amp * (math.sin(a * 23 + rng.random() * 6) * 0.5 + rng.uniform(-1, 1))
            row.append(bm.verts.new(Vector(mitte) + u * a + v * b + n * d))
        vs.append(row)
    for j in range(k):
        for i in range(k):
            bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]))
    ext = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    for e in ext["geom"]:
        if isinstance(e, bmesh.types.BMVert): e.co += n * (dick or gross)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    bm2 = bpy.data.materials.new("bruch"); me.materials.append(bm2)
    return o


def brocken_schneider(name, c, r, rng):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r)
    for vv in bm.verts:
        vv.co *= 1 + rng.uniform(-0.25, 0.25); vv.co.z *= 0.7
        vv.co += Vector(c)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    me.materials.append(bpy.data.materials.new("bruch")); return o


def boolesch(ziel, schneider, op):
    m = ziel.modifiers.new("b", "BOOLEAN"); m.operation = op; m.object = schneider; m.solver = "EXACT"
    m.material_mode = "TRANSFER"
    bpy.context.view_layer.objects.active = ziel; bpy.ops.object.modifier_apply(modifier="b")


def lose_teile_weg(o, anteil=0.03):
    """Nach Booleschen Schnitten: kleine abgetrennte Inseln entfernen (schwebende Brocken)."""
    bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table()
    gesehen = set(); gruppen = []
    for f in bm.faces:
        if f.index in gesehen: continue
        st = [f]; g = []; gesehen.add(f.index)
        while st:
            x = st.pop(); g.append(x)
            for e in x.edges:
                for y in e.link_faces:
                    if y.index not in gesehen: gesehen.add(y.index); st.append(y)
        gruppen.append(g)
    n = len(bm.faces); weg = [f for g in gruppen if len(g) < anteil * n for f in g]
    if weg: bmesh.ops.delete(bm, geom=weg, context="FACES")
    bm.to_mesh(o.data); bm.free()


def exportiere(obj_list, name, meta):
    if JOB.get("lose_weg"):
        for (o, _) in obj_list: lose_teile_weg(o)                               # nur bei geschlossenen Eigen-Hochnetzen (Scans haben mehrere Schalen)
    P = []; Nn = []; UV = []; I = []; MT = []; off = 0
    for (o, Mx) in obj_list:
        me = o.data; me.calc_loop_triangles(); uvl = me.uv_layers.active.data if me.uv_layers else None
        Nm = Mx.to_3x3().inverted().transposed()
        mats = [mm.name.startswith("bruch") if mm else False for mm in me.materials]
        for tri in me.loop_triangles:
            for li in tri.loops:
                lp = me.loops[li]; co = Mx @ me.vertices[lp.vertex_index].co
                nn = (Nm @ (lp.normal if tri.use_smooth else tri.normal)).normalized()
                P.append((co.x, co.z, -co.y)); Nn.append((nn.x, nn.z, -nn.y))
                UV.append((uvl[li].uv.x, 1 - uvl[li].uv.y) if uvl else (0, 0))
            I.append((off, off + 1, off + 2)); off += 3
            MT.append(1 if (tri.material_index < len(mats) and mats[tri.material_index]) else 0)
    np.savez_compressed(os.path.join(OUT, name + ".npz"), P=np.array(P, np.float32), N=np.array(Nn, np.float32), UV=np.array(UV, np.float32),
                        I=np.array(I, np.int32), MT=np.array(MT, np.int8), meta=json.dumps(meta))
    print("export", name, len(I), "Dreiecke", flush=True)


nied.data.materials.clear(); nied.data.materials.append(bpy.data.materials.new("scan"))
for g in JOB["geometrie"]:
    rng = random.Random(g.get("saat", 1))
    o = nied.copy(); o.data = nied.data.copy(); bpy.context.collection.objects.link(o); o.name = g["name"]
    meta = {"lo": list(LO), "hi": list(HI)}
    if g["art"] == "ganz":
        exportiere([(o, Matrix.Identity(4))], g["name"], meta)
    elif g["art"] == "abplatzer":                                                       # Abplatzer an Kanten (Krone, Stirn, Fuss)
        for k in range(g.get("n", 5)):
            kante = rng.choice(["krone", "stirn", "fuss", "krone"])
            x = rng.uniform(LO.x + 0.1, HI.x - 0.1); y = rng.choice([LO.y, HI.y]) * 0.95
            if kante == "krone": c = (x, rng.uniform(LO.y, HI.y) * 0.8, HI.z)
            elif kante == "stirn": c = (rng.choice([LO.x, HI.x]), y * rng.uniform(0.2, 0.9), rng.uniform(0.2, 0.9) * HI.z)
            else: c = (x, y, LO.z + 0.03)
            sch = brocken_schneider("b%d" % k, c, rng.uniform(0.06, 0.13), rng); boolesch(o, sch, "DIFFERENCE"); bpy.data.objects.remove(sch)
        exportiere([(o, Matrix.Identity(4))], g["name"], meta)
    elif g["art"] == "kopf":                                                            # Kopf abgeschlagen: schraeger Bruch, obere Teil fehlt
        yb = rng.uniform(0.6, 0.72) * HI.z
        nrm = Vector((rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), 1.0)).normalized()
        sa = zacken_schneider("sk", (0, 0, yb), nrm, rng, gross=2.0, amp=0.04)
        boolesch(o, sa, "DIFFERENCE"); bpy.data.objects.remove(sa)
        for k in range(g.get("n", 6)):
            ang = rng.uniform(0, 6.283); c = (math.cos(ang) * 0.13, math.sin(ang) * 0.13, yb + rng.uniform(-0.02, 0.03))
            sch = brocken_schneider("k%d" % k, c, rng.uniform(0.05, 0.09), rng); boolesch(o, sch, "DIFFERENCE"); bpy.data.objects.remove(sch)
        meta.update(kopf_y=yb, kopf_n=list(nrm))
        exportiere([(o, Matrix.Identity(4))], g["name"], meta)
    elif g["art"] == "bruch":                                                           # in zwei Stuecke gebrochen, B verkantet, beide in der Zelle
        xs = rng.uniform(-0.12, 0.15) * (HI.x - LO.x)
        nrm = Vector((1.0, rng.uniform(-0.25, 0.25), rng.uniform(-0.35, 0.35))).normalized()
        sa = zacken_schneider("sa", (xs, 0, (HI.z + LO.z) / 2), nrm, rng, amp=0.035)
        b = o.copy(); b.data = o.data.copy(); bpy.context.collection.objects.link(b)
        boolesch(o, sa, "DIFFERENCE"); boolesch(b, sa, "INTERSECT"); bpy.data.objects.remove(sa)
        for k in range(g.get("n", 3)):                                                  # Abplatzer an der Bruchkante
            c = (xs + rng.uniform(-0.05, 0.05), rng.uniform(LO.y, HI.y) * 0.9, rng.uniform(0.3, 1.0) * HI.z)
            sch = brocken_schneider("c%d" % k, c, rng.uniform(0.05, 0.1), rng)
            boolesch(o if k % 2 else b, sch, "DIFFERENCE"); bpy.data.objects.remove(sch)
        # Stueck B: um die ferne Fusskante gekippt (Wurzel bleibt am Boden), leicht verdreht, nach aussen in der Zelle
        kipp = math.radians(rng.uniform(5, 9)); dreh = math.radians(rng.uniform(-6, 6))
        piv = Vector((HI.x, 0, 0))
        Mb = Matrix.Translation(piv + Vector((0.02, 0, 0))) @ Matrix.Rotation(dreh, 4, "Z") @ Matrix.Rotation(-kipp, 4, "Y") @ Matrix.Translation(-piv)
        meta.update(bruch_x=xs, bruch_n=list(nrm), kipp_b=math.degrees(kipp))
        exportiere([(o, Matrix.Identity(4)), (b, Mb)], g["name"], meta)
print("FERTIG", flush=True)
