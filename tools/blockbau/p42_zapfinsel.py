"""P42 (Block-Bauer 3): Zapfinsel-Sockel (Master v19 S23 Tankstelle). Neue Familie; alte welle19-Platten
bleiben (Lord 16.12. 17:36).
Foto-Referenz: Zapfinseln deutscher Tankstellen: Ortbeton-Insel ~20 cm hoch, Kanten mit Stahlwinkel 60x60 (gelb-schwarz
schraeg gestreift, Folie/Lack), Inselkopf halbrund mit Anfahrschutzbuegel (Stahlrohr 89 mm, gelb, ~1,0 m hoch, im Beton
eingespannt), Montagerahmen fuer die Zapfsaeule (Stahlrahmen mit Kabel-/Rohrdurchfuehrung). Beton = Poly Haven concrete_wall_006
(CC0, wie Preismast-Sockel). Masse im 1-m-Raster: gerade 2x1, kurz 1x1, Ende 2x1 (Kopf rund), Ecke 2x2 (L), Montage 2x1.
Zustaende danach mit p30_zustaende.py (Beton rostet nicht, Stahl ja).
Aufruf: python p42_zapfinsel.py -- <aus> <texordner>"""
import bpy, bmesh, sys, os, json, math
import numpy as np
from mathutils import Vector, Matrix
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p38_preismast as P

W = P.W
HS = 0.20          # Inselhoehe
KW = 0.06          # Kantenwinkel
KNICK = [0.0]      # Grad, nur Quelle fuer den Zustand zerstoert (Anfahrschutz eingedrueckt)


def mat_warn():
    """Warnanstrich gelb-schwarz 45 Grad, Streifen 10 cm (Kachel 0,4 m), Kantenabrieb aus Scan."""
    m = bpy.data.materials.get("lack_warnstreifen")
    if m: return m
    gr = 512; yy, xx = np.mgrid[0:gr, 0:gr]
    band = ((xx + yy) // (gr // 4)) % 2
    g = np.asarray(Image.open(f"{W.TEX}/rusty_metal_02/rough.jpg").convert("L").resize((gr, gr)), np.float32) / 255
    g = (g - g.mean()) / (g.std() + 1e-6)
    gelb = np.array([0.86, 0.66, 0.10]); schwarz = np.array([0.07, 0.07, 0.07])
    a = np.where(band[..., None] == 0, gelb, schwarz) * (1 + 0.012 * g[..., None])
    pa = "/tmp/warnstreifen_alb.png"; Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(pa)
    m = bpy.data.materials.new("lack_warnstreifen"); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = W.bild(pa); L.new(t.outputs[0], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.5; b.inputs["Metallic"].default_value = 0.0
    return m


def platte(B, Bt, poly, z0, z1, uvm=0.5):
    """Prisma aus Grundriss-Polygon (x,y) von z0 bis z1, Box-UV in Metern, Kanten leicht gefast."""
    bm = bmesh.new()
    unten = [bm.verts.new((x, y, z0)) for x, y in poly]; oben = [bm.verts.new((x, y, z1)) for x, y in poly]
    bm.faces.new(list(reversed(unten))); bm.faces.new(oben)
    n = len(poly)
    for i in range(n):
        bm.faces.new((unten[i], unten[(i + 1) % n], oben[(i + 1) % n], oben[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if all(v.co.z > z1 - 1e-6 for v in e.verts)], offset=0.012, segments=2, affect="EDGES", profile=0.7)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        ax = max(range(3), key=lambda i: abs(f.normal[i]))
        for l in f.loops:
            c = l.vert.co; u, v = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][ax]
            l[uv].uv = (u * uvm, v * uvm)
    me = bpy.data.meshes.new("insel"); bm.to_mesh(me); bm.free(); me.materials.append(Bt)
    ob = bpy.data.objects.new("insel", me); bpy.context.scene.collection.objects.link(ob); B.obs.append(ob); return ob


def kante(B, Wn, a, b, aussen):
    """Stahlwinkel auf der Oberkante von a nach b (2D), Schenkel nach aussen (Einheitsvektor) und nach unten."""
    a, b, o = Vector((*a, 0)), Vector((*b, 0)), Vector((*aussen, 0))
    d = (b - a); L = d.length; d.normalize()
    bm = bmesh.new()
    def quader(p0, p1):   # p0/p1 = (u, s, z) mit u laengs, s nach aussen
        v = []
        for zz in (p0[2], p1[2]):
            for uu, ss in ((p0[0], p0[1]), (p1[0], p0[1]), (p1[0], p1[1]), (p0[0], p1[1])):
                v.append(bm.verts.new(a + d * uu + o * ss + Vector((0, 0, zz))))
        for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            bm.faces.new([v[i] for i in q])
    quader((0, -KW, HS), (L, 0.0, HS + 0.006))          # waagrechter Schenkel (auf der Insel)
    quader((0, 0.0, HS - KW), (L, 0.006, HS + 0.006))   # senkrechter Schenkel (Stirn)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops:
            c = l.vert.co; l[uv].uv = (((c - a).dot(d) + c.z) * 2.5, (c - a).dot(o) * 2.5)
    me = bpy.data.meshes.new("kante"); bm.to_mesh(me); bm.free(); me.materials.append(Wn)
    ob = bpy.data.objects.new("kante", me); bpy.context.scene.collection.objects.link(ob); B.obs.append(ob)


def buegel(B, Gb, A, x, y, breite, richtung="x", hoehe=1.0, r=0.0445):
    """Anfahrschutzbuegel: Stahlrohr 89 mm, U-Form mit Rundboegen, Fussplatten mit Ankern."""
    cu = bpy.data.curves.new("buegel", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = 4; cu.resolution_u = 12
    sp = cu.splines.new("POLY"); h = hoehe - r; rb = 0.18; pts = []
    pts.append((-breite / 2, HS)); pts.append((-breite / 2, h - rb))
    for k in range(1, 8):
        t = math.pi - k * math.pi / 2 / 8; pts.append((-breite / 2 + rb + rb * math.cos(t), h - rb + rb * math.sin(t)))
    pts.append((-breite / 2 + rb, h)); pts.append((breite / 2 - rb, h))
    for k in range(1, 8):
        t = math.pi / 2 - k * math.pi / 2 / 8; pts.append((breite / 2 - rb + rb * math.cos(t), h - rb + rb * math.sin(t)))
    pts.append((breite / 2, h - rb)); pts.append((breite / 2, HS))
    sp.points.add(len(pts) - 1)
    for p, (u, z) in zip(sp.points, pts):
        p.co = ((x + u, y, z, 1) if richtung == "x" else (x, y + u, z, 1))
    o = bpy.data.objects.new("buegel", cu); bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.convert(target="MESH"); o = bpy.context.object; o.select_set(False)
    o.data.materials.clear(); o.data.materials.append(Gb)
    if KNICK[0]:   # zerstoert: Anfahrschaden, Rohr ab 15 cm ueber dem Fuss nach innen (-x) geknickt, eine Seite staerker
        for v in o.data.vertices:
            u = (v.co.y - y) if richtung == "y" else (v.co.x - x)
            dz = max(0.0, v.co.z - HS - 0.15)
            v.co.x -= dz * math.tan(math.radians(KNICK[0])) * (1.0 + 0.5 * u / breite)
            v.co.z -= dz * 0.06
    bm = bmesh.new(); bm.from_mesh(o.data); uv = bm.loops.layers.uv[0] if bm.loops.layers.uv else bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x + l.vert.co.y, l.vert.co.z)
    bm.to_mesh(o.data); bm.free(); B.obs.append(o)
    for s in (-1, 1):   # Fussplatten
        fx, fy = (x + s * breite / 2, y) if richtung == "x" else (x, y + s * breite / 2)
        B.box(A, fx - 0.09, fx + 0.09, fy - 0.09, fy + 0.09, HS, HS + 0.012, fase=0.003)
        for dx in (-0.06, 0.06):
            for dy in (-0.06, 0.06):
                bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.011, depth=0.014, location=(fx + dx, fy + dy, HS + 0.016))
                c = bpy.context.object; c.data.materials.append(A); B.obs.append(c)


def montagerahmen(B, A, Dk, x0, x1, y0, y1):
    """Stahl-Montagerahmen der Zapfsaeule (Saeule steht separat), Rohr-/Kabeldurchfuehrungen mit Deckel."""
    for xa, xb, ya, yb in ((x0, x1, y0, y0 + 0.05), (x0, x1, y1 - 0.05, y1), (x0, x0 + 0.05, y0, y1), (x1 - 0.05, x1, y0, y1)):
        B.box(A, xa, xb, ya, yb, HS, HS + 0.015, fase=0.003)
    B.box(Dk, x0 + 0.05, x1 - 0.05, y0 + 0.05, y1 - 0.05, HS - 0.004, HS + 0.002, fase=0.0)                # Verguss
    for xx in (x0 + 0.20, (x0 + x1) / 2, x1 - 0.20):
        bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.045, depth=0.02, location=(xx, (y0 + y1) / 2, HS + 0.008))
        c = bpy.context.object; c.data.materials.append(Dk); B.obs.append(c)
    for xx in (x0 + 0.025, x1 - 0.025):
        for yy in (y0 + 0.025, y1 - 0.025):
            bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.012, depth=0.016, location=(xx, yy, HS + 0.022))
            c = bpy.context.object; c.data.materials.append(A); B.obs.append(c)


def bogen(cx, cy, r, a0, a1, n=12):
    return [(cx + r * math.cos(a0 + (a1 - a0) * k / n), cy + r * math.sin(a0 + (a1 - a0) * k / n)) for k in range(n + 1)]


def insel(name, form):
    W.reset(); B = W.Bau(name)
    Bt = P.mat_beton(); Wn = mat_warn(); A = W.mat_einfach("stahl_verzinkt", (0.60, 0.61, 0.62), 0.35, 1.0)
    Gb = W.mat_einfach("lack_anfahrschutz_gelb", (0.78, 0.42, 0.015), 0.42, 0.0)   # RAL 1003 linear
    Dk = W.mat_lack("anthrazit")
    hy = 0.42   # halbe Inselbreite (Rand 8 cm zur Zellkante: Fuge zum Fahrbahnbelag)
    if form in ("gerade", "montage"):
        poly = [(-1.0, -hy), (1.0, -hy), (1.0, hy), (-1.0, hy)]
        platte(B, Bt, poly, 0.0, HS)
        for s in (-1, 1): kante(B, Wn, (-1.0, s * hy), (1.0, s * hy), (0, s))
        if form == "montage": montagerahmen(B, A, Dk, -0.40, 0.40, -0.26, 0.26)
    elif form == "kurz":
        poly = [(-0.5, -hy), (0.5, -hy), (0.5, hy), (-0.5, hy)]
        platte(B, Bt, poly, 0.0, HS)
        for s in (-1, 1): kante(B, Wn, (-0.5, s * hy), (0.5, s * hy), (0, s))
    elif form == "ende":   # Inselkopf rund bei +x, Anschluss bei -x
        poly = [(-1.0, -hy), (1.0 - hy, -hy)] + bogen(1.0 - hy, 0.0, hy, -math.pi / 2, math.pi / 2, 16)[1:-1] + [(1.0 - hy, hy), (-1.0, hy)]
        platte(B, Bt, poly, 0.0, HS)
        for s in (-1, 1): kante(B, Wn, (-1.0, s * hy), (1.0 - hy, s * hy), (0, s))
        pk = bogen(1.0 - hy, 0.0, hy, -math.pi / 2, math.pi / 2, 16)
        a0 = len(B.obs)
        for p, q in zip(pk[:-1], pk[1:]):
            m = Vector((((p[0] + q[0]) / 2) - (1.0 - hy), (p[1] + q[1]) / 2, 0)).normalized()
            kante(B, Wn, p, q, (m.x, m.y))
        teile = B.obs[a0:]; del B.obs[a0:]          # Bogenwinkel als EIN Teil (sonst zerfaellt er in p30 als Kleinteile)
        bpy.ops.object.select_all(action="DESELECT")
        for o in teile: o.select_set(True)
        bpy.context.view_layer.objects.active = teile[0]; bpy.ops.object.join(); B.obs.append(bpy.context.object)
        buegel(B, Gb, A, 0.25, 0.0, 0.62, richtung="y", hoehe=1.0)
    elif form == "ecke":   # L: Schenkel entlang x (y in [-1,0]) und entlang y (x in [0,1]) in einer 2x2-Zelle
        poly = [(-1.0, -0.5 - hy), (0.5 + hy, -0.5 - hy), (0.5 + hy, 1.0), (0.5 - hy, 1.0), (0.5 - hy, -0.5 + hy), (-1.0, -0.5 + hy)]
        platte(B, Bt, poly, 0.0, HS)
        segs = [((-1.0, -0.5 - hy), (0.5 + hy, -0.5 - hy), (0, -1)), ((0.5 + hy, -0.5 - hy), (0.5 + hy, 1.0), (1, 0)),
                ((0.5 - hy, 1.0), (0.5 - hy, -0.5 + hy), (-1, 0)), ((0.5 - hy, -0.5 + hy), (-1.0, -0.5 + hy), (0, 1))]
        for a, b, o in segs: kante(B, Wn, a, b, o)
        buegel(B, Gb, A, 0.5, -0.5, 0.50, richtung="x", hoehe=1.0)
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    for o in B.obs: o.parent = root
    xs = [v[0] for v in poly]; ys = [v[1] for v in poly]
    P.kollision(root, name, [((min(xs), min(ys), 0.0), (max(xs), max(ys), HS))] + ([] if form not in ("ende", "ecke") else
                [(((0.25 - 0.36, -0.05, HS), (0.25 + 0.36, 0.05, 1.0)) if form == "ende" else ((0.5 - 0.30, -0.55, HS), (0.5 + 0.30, -0.45, 1.0)))]))
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(W.AUS, name + ".glb")
    W.BW.export_gltf(p, export_image_format="AUTO")
    vs = [o.matrix_world @ v.co for o in bpy.data.objects if o.type == "MESH" and "col" not in o.name for v in o.data.vertices]
    masse = [round(max(v.x for v in vs) - min(v.x for v in vs), 3), round(max(v.z for v in vs) - min(v.z for v in vs), 3), round(max(v.y for v in vs) - min(v.y for v in vs), 3)]
    print("FERTIG", name, masse)
    return p, masse


# Neue IDs (Lord 16.12. 17:36: alte zapfinsel_sockel_* bleiben, werden im alten Look remastert)
VARIANTEN = [("ls_block_zapfinsel_beton_gerade_2x1", "gerade"), ("ls_block_zapfinsel_beton_ende_2x1", "ende"),
             ("ls_block_zapfinsel_beton_ecke_2x2", "ecke"), ("ls_block_zapfinsel_beton_kurz_1x1", "kurz"),
             ("ls_block_zapfinsel_beton_montage_2x1", "montage")]

if __name__ == "__main__":
    if "--knick" in sys.argv:   # Quellen fuer zerstoert: Buegel geknickt (Ende, Ecke), Rest wie heil
        KNICK[0] = 16.0; W.AUS = os.path.join(W.AUS, "knick"); os.makedirs(W.AUS, exist_ok=True)
        for n, f in VARIANTEN:
            if f in ("ende", "ecke"): insel(n, f)
        sys.exit(0)
    erg = {}
    for n, f in VARIANTEN:
        p, m = insel(n, f); erg[n] = {"pfad": p, "masse_m": m, "zustand": "heil"}
    json.dump(erg, open(os.path.join(W.AUS, "zapfinsel_ergebnis.json"), "w"), indent=1)
