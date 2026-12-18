"""P50 (Block-Bauer 3): Reifenmontiermaschine 1x2 (Plan 22 RB-03 / Rudis Werkstatt WSx-05, Prio A Massprufung-Ausstattung).
Vorbild echte PKW-Montiermaschinen (Kippsaeulen- und Schwenkarm-Bauart, Herstellerangaben ~0,95 x 0,75 m Grundflaeche,
Arbeitshoehe Teller ~0,8 m, Saeule ~1,8 m): Gehaeuse mit schraeger Front und gerundeten Kanten, breite Pedale, Drehteller mit
4 Spannbacken, kraeftige Saeule mit Gussfuss, Gasfeder und Rueckholfeder, Sechskantarme, deutlicher Montierkopf mit Rolle,
langer Abdrueckarm seitlich mit grosser Schaufel, Rueckholfeder und Zylinder, Gummipuffer an der Wand, Fuellmesser, Wartungseinheit.
Charakter (Lord 18:35/20:08, Pruefstelle 16.12. 20:39): kleines verkratztes Logo statt Grossschild, Pastenschmiere und
Gummiabrieb am Teller, blank gelaufene Pedale/Hebel, Oelfleck am Fuss, Pastentopf mit Pinsel, Montiereisen, Lappen.
Schaden (Bauparameter, dazu Alterung p30): 1 = Schlauch abgerissen, Manometerglas kaputt, Spannbacke fehlt, Logo halb ab;
2 = Seitenklappe fehlt (Motor/Getriebe sichtbar), Abdrueckarm verbogen, Arm verdreht, Pedal fehlt, Manometer haengt.
Masse ~0,95 x 1,82 x 0,95 m (Name 1x2 = B x H, Tiefe <= 1). Station werkbank/spezial reifen, Strom 1100 W, Druckluft.
Quellen: Reifen Poly Haven old_tyre (CC0), Rest Eigenbau (p32-Baukasten, Lack aus Poly-Haven-Scan-Variation).
Aufruf: python p50_montiermaschine.py -- <aus> <texordner> [nur=<name>] [schaden=0|1|2]"""
import bpy, bmesh, os, sys, json, math
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB
import p44_kfz_werkbank as K
from p48_reifenregal import stab

WB.RAL.setdefault("verkehrsgelb", (0.93, 0.68, 0.10))
B_, T_, H_ = 0.98, 0.98, 1.86

# name, Lackfarbe, Saeulenart, Hilfsarm, Reifen auf dem Teller, Fuellmesser
VARIANTEN = [
    ("ls_block_reifenmontiermaschine_1x2", "werkstattrot", "kipp", False, True, True),
    ("ls_block_reifenmontiermaschine_blau_1x2", "taubenblau", "schwenk", False, False, True),
    ("ls_block_reifenmontiermaschine_grau_hilfsarm_1x2", "maschinengrau", "kipp", True, False, True),
    ("ls_block_reifenmontiermaschine_gruen_alt_1x2", "gruen_verblasst", "kipp", False, True, False),
    ("ls_block_reifenmontiermaschine_gelb_hilfsarm_1x2", "werkstattgelb", "schwenk", True, False, True),
]


def zyl(B, mat, c, r, h, achse="Z", n=24, name=None):
    rot = {"Z": (0, 0, 0), "X": (0, math.pi / 2, 0), "Y": (math.pi / 2, 0, 0)}[achse]
    bpy.ops.mesh.primitive_cylinder_add(vertices=n, radius=r, depth=h, location=c, rotation=rot)
    o = bpy.context.object; bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    o.data.materials.append(mat); B.obs.append(o)
    if name: o.name = name
    return o


def sechskant(B, mat, a, b, s):
    a, b = Vector(a), Vector(b); d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=s / 2, depth=d.length, location=(a + b) / 2)
    o = bpy.context.object; o.rotation_mode = "QUATERNION"; o.rotation_quaternion = d.to_track_quat("Z", "Y")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    o.data.materials.append(mat); B.obs.append(o); return o


def profil(B, mat, x0, x1, pts, fase=0.03):
    """Gehaeuse aus yz-Profil (Liste (y, z)) zwischen x0 und x1 extrudiert; senkrechte Kanten gerundet; UV in Metern."""
    bm = bmesh.new()
    a = [bm.verts.new((x0, y, z)) for y, z in pts]; b = [bm.verts.new((x1, y, z)) for y, z in pts]
    bm.faces.new(list(reversed(a))); bm.faces.new(b)
    n = len(pts)
    for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if abs(e.verts[0].co.x - e.verts[1].co.x) < 1e-6], offset=min(fase, (x1 - x0) / 3), segments=4, affect="EDGES", profile=0.5)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        ax = max(range(3), key=lambda i: abs(f.normal[i]))
        for l in f.loops:
            c = l.vert.co; l[uv].uv = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][ax]
    me = bpy.data.meshes.new("gehaeuse"); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new("gehaeuse", me); bpy.context.scene.collection.objects.link(o); B.obs.append(o); return o


def feder(B, mat, a, b, r, draht, windungen):
    """Schraubenfeder von a nach b (Rohrnetz entlang einer Wendel)."""
    a, b = Vector(a), Vector(b); d = b - a; q = d.to_track_quat("Z", "Y")
    pts = []
    n = int(windungen * 12)
    for k in range(n + 1):
        t = k / n; w = t * windungen * 2 * math.pi
        pts.append(a + q @ Vector((r * math.cos(w), r * math.sin(w), d.length * t)))
    cu = bpy.data.curves.new("feder", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = draht / 2; cu.bevel_resolution = 2
    sp = cu.splines.new("POLY"); sp.points.add(len(pts) - 1)
    for p, c in zip(sp.points, pts): p.co = (c.x, c.y, c.z, 1)
    o = bpy.data.objects.new("feder", cu); bpy.context.scene.collection.objects.link(o)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.convert(target="MESH"); o = bpy.context.object; o.data.materials.append(mat)
    if not o.data.uv_layers: o.data.uv_layers.new(name="UVMap")
    B.obs.append(o); return o


def fleck(B, mat, c, rad, z, seed, streck=(1.0, 1.0), n=22):
    """Unregelmaessiger flacher Fleck (Paste, Oel, Gummiabrieb)."""
    import random
    r = random.Random(seed); bm = bmesh.new(); pts = []
    for k in range(n):
        a = k / n * 2 * math.pi; rr = rad * (1 + r.uniform(-0.35, 0.35))
        pts.append(bm.verts.new((c[0] + rr * streck[0] * math.cos(a), c[1] + rr * streck[1] * math.sin(a), z)))
    bm.faces.new(pts); uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x * 3, l.vert.co.y * 3)
    me = bpy.data.meshes.new("fleck"); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new("fleck", me); bpy.context.scene.collection.objects.link(o); B.obs.append(o); return o


def maschine(name, farbe, saeule, hilfsarm, reifen, fuell, seed, schaden=0):
    WB.RAL["werkstattrot"] = (0.52, 0.137, 0.118)
    WB.RAL.setdefault("taubenblau", (0.22, 0.32, 0.43))      # Pruefstelle 16.12.: Enzianblau zu satt
    WB.RAL.setdefault("gruen_verblasst", (0.27, 0.36, 0.28))   # Resedagruen wirkte mintfrisch (Pruefstelle v1)
    WB.RAL["werkstattgelb"] = (0.66, 0.50, 0.137)   # verblasstes Gelb Richtung Ocker (Pruefstelle v1: noch zu satt -> dunkler)
    WB.RAL["maschinengrau"] = (0.40, 0.40, 0.385)   # sRGB-Albedo; Cache hatte 0,58 = im Bild fast weiss (Pruefstelle v3: Ziel ~150/150/145 im Bild)
    import random
    r = random.Random(seed)
    WB.reset(); B = WB.Bau(name)
    lack = WB.mat_lack(farbe); dunkel = WB.mat_lack("anthrazit")
    stahl = WB.mat_einfach("stahl_blank_geoelt", (0.50, 0.50, 0.52), 0.32, 1.0)
    blank = WB.mat_einfach("stahl_blank_gelaufen", (0.62, 0.61, 0.60), 0.25, 1.0)
    guss = WB.mat_einfach("stahl_guss_dunkel", (0.12, 0.12, 0.13), 0.6, 1.0)
    chrom = WB.mat_einfach("stahl_verchromt_spannbacke", (0.70, 0.70, 0.72), 0.18, 1.0)
    gummi = WB.mat_einfach("gummi_schwarz", (0.025, 0.025, 0.025), 0.75, 0.0)
    kunst = WB.mat_einfach("kunststoff_montierkopf", (0.05, 0.05, 0.055), 0.45, 0.0)
    schlauch = WB.mat_einfach("kunststoff_luftschlauch_rot", (0.55, 0.08, 0.06), 0.5, 0.0)
    glas = WB.mat_einfach("kunststoff_manometerglas", (0.85, 0.85, 0.82), 0.15, 0.0)
    paste = WB.mat_einfach("kunststoff_montierpaste_weiss", (0.80, 0.80, 0.74), 0.6, 0.0)
    schmiere = WB.mat_einfach("kunststoff_pastenschmiere", (0.36, 0.34, 0.29), 0.5, 0.0)   # Pruefstelle: weisse Flecken wirkten wie Papier
    abrieb = WB.mat_einfach("matte_gummiabrieb", (0.03, 0.03, 0.03), 0.85, 0.0)
    oel = WB.mat_einfach("matte_oelfleck", (0.012, 0.011, 0.010), 0.12, 0.0)
    pinsel = WB.mat_einfach("holz_pinselstiel", (0.45, 0.30, 0.16), 0.7, 0.0)
    innen = WB.mat_einfach("stahl_innen_dunkel", (0.06, 0.06, 0.065), 0.7, 0.6)

    # --- Gehaeuse: Pedalnische unten, schraege Front, gerundete Kanten ---
    x0, x1, y0, y1 = -0.36, 0.36, -0.40, 0.32
    pts = [(y0 + 0.13, 0.03), (y0 + 0.13, 0.15), (y0 + 0.02, 0.22), (y0, 0.62), (y0 + 0.06, 0.78), (y1, 0.78), (y1, 0.03)]
    if schaden < 2:
        korpus = profil(B, lack, x0, x1, pts)
    else:   # Seitenklappe rechts fehlt: Innenleben sichtbar
        korpus = profil(B, lack, x0, x1 - 0.18, pts)
        B.box(lack, x1 - 0.20, x1, y1 - 0.02, y1, 0.03, 0.78, fase=0.004)                     # Rueckwand-Rest
        B.box(lack, x1 - 0.20, x1, y0 + 0.06, y1, 0.76, 0.78, fase=0.004)                     # Deckelrand
        zyl(B, guss, (x1 - 0.09, 0.0, 0.32), 0.085, 0.24, "Z", 20)                             # Motor
        B.box(guss, x1 - 0.17, x1 - 0.02, -0.12, 0.10, 0.48, 0.62, fase=0.01)                  # Getriebe
        zyl(B, stahl, (x1 - 0.09, 0.0, 0.70), 0.03, 0.16, "Z", 12)
        for k in range(3): stab(B, schlauch if k == 0 else gummi, (x1 - 0.06, 0.12, 0.20 + 0.05 * k), (x1 - 0.03, y1 - 0.05, 0.55 - 0.08 * k), 0.012)
        B.box(lack, x1 - 0.17, x1 - 0.02, y0 + 0.14, y1 - 0.04, 0.03, 0.042, fase=0.003)     # abgefallene Klappe im Gehaeuse
    B.box(dunkel, x0 - 0.005, x1 + 0.005, y0 + 0.055, y1 + 0.005, 0.78, 0.80, fase=0.006)      # Deckplatte
    for sx in (-1, 1):
        for sy in (y0 + 0.18, y1 - 0.05):
            B.box(gummi, sx * 0.30 - 0.035, sx * 0.30 + 0.035, sy - 0.035, sy + 0.035, 0.0, 0.03, fase=0.004)
    # breite Pedale (blank gelaufen), Pedalachse
    zyl(B, stahl, (0.0, y0 + 0.16, 0.08), 0.015, 0.50, "X", 12)
    for k, x in enumerate((-0.17, 0.0, 0.17)):
        if schaden == 2 and k == 2: continue
        B.box(dunkel, x - 0.03, x + 0.03, y0 + 0.02, y0 + 0.17, 0.06, 0.085, fase=0.004)
        B.box(blank, x - 0.055, x + 0.055, y0 - 0.06, y0 + 0.04, 0.07 + 0.01 * k, 0.085 + 0.01 * k, fase=0.008)
        for g in range(5):
            B.box(guss, x - 0.05, x + 0.05, y0 - 0.055 + g * 0.02, y0 - 0.048 + g * 0.02, 0.085 + 0.01 * k, 0.088 + 0.01 * k, fase=0.0)
    if schaden == 2:   # abgefallene Teile liegen in der Zelle (Pruefstelle 17.12.): Pedalplatte links, Spannbacke vorn
        B.box(blank, -0.465, -0.375, -0.12, -0.02, 0.0, 0.012, fase=0.004)
        B.box(chrom, -0.30, -0.235, -0.475, -0.425, 0.0, 0.045, fase=0.006)
        B.box(stahl, -0.215, -0.20, -0.47, -0.44, 0.0, 0.01, fase=0.002)
    # Lueftungsgitter seitlich, kleines Logo (bei Schaden halb ab), Warnaufkleber, Typenschild
    for k in range(7):
        B.box(guss, x0 - 0.002, x0, y1 - 0.30 + k * 0.03, y1 - 0.287 + k * 0.03, 0.20, 0.34, fase=0.0)
    if schaden < 2:
        mk = K.aufkleber_mat(name[9:30] + "_logo", "RABENMARK", (176, 164, 128), (40, 36, 30))   # vergilbt (Pruefstelle v3)
        lb = 0.10 if schaden == 0 else 0.07
        dx = r.uniform(-0.05, 0.02); dz = r.uniform(-0.05, 0.02)   # Lage je Variante leicht anders
        # Logo auf der schraegen Front (Front von z 0,22 bis 0,62 senkrecht bei y0)
        o = B.box(mk, x1 - 0.07 - lb + dx, x1 - 0.07 + dx, y0 - 0.0015, y0, 0.535 + dz, 0.56 + dz, fase=0.0); K.flaeche_uv(o, 0, 2)
    wd = K.aufkleber_mat("warn_quetsch", "! QUETSCH-\nGEFAHR", (240, 190, 30), (20, 20, 20))
    o = B.box(wd, x0 + 0.06, x0 + 0.14, y0 - 0.0015, y0, 0.45, 0.50, fase=0.0); K.flaeche_uv(o, 0, 2)
    ts = K.aufkleber_mat("typenschild_rm", "TYP RM-24\n400 V 1,1 kW", (190, 192, 195), (25, 25, 28))
    o = B.box(ts, x0 - 0.0015, x0, y1 - 0.14, y1 - 0.04, 0.55, 0.60, fase=0.0); K.flaeche_uv(o, 1, 2)
    # Oelfleck am Fuss, Gummikruemel
    fleck(B, oel, (0.08, y0 + 0.10), 0.16, 0.0015, seed + 1, (1.6, 0.8))
    for k in range(9):
        xx, yy = -0.4 + r.random() * 0.8, y0 - 0.06 + r.random() * 0.12
        B.box(abrieb, xx, xx + 0.012, yy, yy + 0.006, 0.0, 0.003, fase=0.0)

    # Gebrauchsspuren auch bei heil (Pruefstelle 17.12. v5): Oelschlieren oben und Laeufer ueber die Frontkante,
    # Staubrand unten am Kasten
    for k, (ox, oy, rad) in enumerate(((-0.22, -0.30, 0.07), (0.20, -0.32, 0.05), (0.25, 0.18, 0.06), (-0.12, 0.22, 0.045))):
        fleck(B, oel, (ox, oy), rad, 0.7812, seed + 20 + k, (1.5, 0.7))
    for k in range(2):
        lx = -0.20 + 0.32 * k + r.uniform(-0.03, 0.03); ll = r.uniform(0.04, 0.10)
        zz0 = 0.62 - ll
        B.box(WB.mat_einfach("matte_oellaeufer", (0.05, 0.042, 0.032), 0.3, 0.0), lx, lx + r.uniform(0.004, 0.007), y0 - 0.0014 + 0.02 * (0.62 - 0.62) / 0.40, y0 - 0.0004, zz0, 0.62, fase=0.0)
    staub = WB.mat_einfach("matte_staubrand", (0.24, 0.22, 0.19), 0.95, 0.0)
    for sx in (x0 - 0.0012, x1):
        B.box(staub, sx, sx + 0.0012, y0 + 0.13, y1, 0.03, 0.075, fase=0.0)
    B.box(staub, x0, x1, y1, y1 + 0.0012, 0.03, 0.075, fase=0.0)
    if schaden >= 1:   # sichtbare Delle in der Kastenfront mit Lackabplatzer im Zentrum
        # Delle direkt in die Gehaeusefront druecken (v6b: aufgesetzte Flaeche bekam beim Backen einen Rostrahmen an ihrer Kante)
        bm = bmesh.new(); bm.from_mesh(korpus.data); n = 18
        for i in range(1, n):
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0.02 + 0.24 * i / n, 0, 0), plane_no=(1, 0, 0))
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0.30 + 0.22 * i / n), plane_no=(0, 0, 1))
        for v in bm.verts:
            xx, zz = v.co.x, v.co.z
            if not (0.02 <= xx <= 0.26 and 0.30 <= zz <= 0.52): continue
            yf = y0 + 0.02 - 0.02 * (zz - 0.22) / 0.40
            if abs(v.co.y - yf) > 0.002: continue          # nur Punkte auf der Frontflaeche
            g = math.exp(-(((xx - 0.14) / 0.06) ** 2 + ((zz - 0.41) / 0.055) ** 2))
            v.co.y += 0.048 * max(0.0, g - 0.02) / 0.98
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)   # v6b: ein Viereck unter der Delle zeigte nach innen (schwarzes Quadrat)
        for f in bm.faces: f.smooth = True
        bm.to_mesh(korpus.data); bm.free()
        for pg in korpus.data.polygons: pg.use_smooth = abs(pg.normal.y) > 0.3 and pg.center.y < y0 + 0.03 and 0.29 < pg.center.z < 0.53
        bm = bmesh.new(); pts = []
        for k in range(14):   # Abplatzer: blankes Blech, unregelmaessig, in der Dellenmitte
            a = k / 14 * 2 * math.pi; rr = 0.028 * (1 + r.uniform(-0.4, 0.4))
            xx = 0.14 + rr * math.cos(a) * 1.3; zz = 0.41 + rr * math.sin(a)
            dd = math.exp(-(((xx - 0.14) / 0.06) ** 2 + ((zz - 0.41) / 0.055) ** 2)) * 0.97
            pts.append(bm.verts.new((xx, y0 + 0.02 - 0.02 * (zz - 0.22) / 0.40 - 0.0014 + 0.048 * max(0.0, dd - 0.02) / 0.98, zz)))
        bm.faces.new(pts); uvl = bm.loops.layers.uv.new("UVMap")
        for f in bm.faces:
            for l in f.loops: l[uvl].uv = (l.vert.co.x * 3, l.vert.co.z * 3)
        me = bpy.data.meshes.new("abplatzer"); bm.to_mesh(me); bm.free(); me.materials.append(WB.mat_einfach("matte_grundierung_grau", (0.21, 0.21, 0.20), 0.6, 0.2))   # graue Grundierung statt dunklem Kern
        o = bpy.data.objects.new("abplatzer", me); bpy.context.scene.collection.objects.link(o); B.obs.append(o)
        riss = WB.mat_einfach("matte_lackriss", (0.10, 0.095, 0.09), 0.8, 0.0)
        bm = bmesh.new()
        for k in range(7):   # sternfoermige Lackrisse vom Abplatzer weg, flach auf der Mulde
            a_ = k / 7 * 2 * math.pi + r.uniform(-0.3, 0.3); l0, l1 = 0.03, 0.03 + r.uniform(0.02, 0.045)
            pts = []
            for (ll, wd) in ((l0, 0.0012), (l1, 0.0003)):
                for sg in (-1, 1):
                    xx = 0.14 + ll * math.cos(a_) * 1.2 - sg * wd * math.sin(a_); zz = 0.41 + ll * math.sin(a_) + sg * wd * math.cos(a_)
                    g = math.exp(-(((xx - 0.14) / 0.06) ** 2 + ((zz - 0.41) / 0.055) ** 2))
                    pts.append(bm.verts.new((xx, y0 + 0.02 - 0.02 * (zz - 0.22) / 0.40 - 0.0009 + 0.048 * max(0.0, g - 0.02) / 0.98, zz)))
            bm.faces.new((pts[0], pts[2], pts[3], pts[1]))
        uvl = bm.loops.layers.uv.new("UVMap")
        for f in bm.faces:
            for l in f.loops: l[uvl].uv = (l.vert.co.x * 3, l.vert.co.z * 3)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        for f in bm.faces:
            if f.normal.y > 0: f.normal_flip()
        me = bpy.data.meshes.new("lackriss"); bm.to_mesh(me); bm.free(); me.materials.append(riss)
        o = bpy.data.objects.new("lackriss", me); bpy.context.scene.collection.objects.link(o); B.obs.append(o)

    # --- Drehteller, Spannbacken, Paste/Abrieb ---
    tc = Vector((0.0, -0.05, 0.80))
    zyl(B, guss, tc + Vector((0, 0, 0.025)), 0.27, 0.05, n=48)
    for k in range(4):   # schwarzer Gummiabrieb um die Spannbacken
        a_ = math.pi / 4 + k * math.pi / 2 + 0.25
        fleck(B, abrieb, (tc.x + 0.19 * math.cos(a_), tc.y + 0.19 * math.sin(a_)), 0.045, tc.z + 0.0505, seed + 40 + k, (1.3, 0.8))
    zyl(B, stahl, tc + Vector((0, 0, 0.055)), 0.05, 0.012, n=20)
    for k in range(4):
        if schaden >= 1 and k == 1: continue
        a = math.pi / 4 + k * math.pi / 2; ca, sa = math.cos(a), math.sin(a)
        for rr0, rr1, z0, z1, m in ((0.05, 0.27, 0.050, 0.062, stahl), (0.17 - 0.01 * (k % 2), 0.235 - 0.01 * (k % 2), 0.062, 0.125, chrom)):
            bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
            for v in bm.verts:
                lx = (rr0 + rr1) / 2 + v.co.x * (rr1 - rr0); ly = v.co.y * 0.055
                v.co = Vector((tc.x + lx * ca - ly * sa, tc.y + lx * sa + ly * ca, tc.z + (z0 + z1) / 2 + v.co.z * (z1 - z0)))
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.003, segments=1, affect="EDGES")
            uv = bm.loops.layers.uv.new("UVMap")
            for f in bm.faces:
                for l in f.loops: l[uv].uv = (l.vert.co.x * 2, l.vert.co.y * 2 + l.vert.co.z)
            me = bpy.data.meshes.new("backe"); bm.to_mesh(me); bm.free(); me.materials.append(m)
            ob = bpy.data.objects.new("backe", me); bpy.context.scene.collection.objects.link(ob); B.obs.append(ob)
    for k in range(4):   # Pastenschmiere + Gummiabrieb auf dem Teller
        a = r.uniform(0, 6.28); rr = r.uniform(0.10, 0.22)
        fleck(B, schmiere, (tc.x + rr * math.cos(a), tc.y + rr * math.sin(a)), r.uniform(0.015, 0.03), tc.z + 0.0505, seed + 10 + k, (1.4, 0.7))
    for rg in (0.115, 0.255):   # Teller-Profil: Rillen
        bpy.ops.mesh.primitive_torus_add(major_radius=rg, minor_radius=0.004, major_segments=48, minor_segments=6, location=tc + Vector((0, 0, 0.050)))
        t = bpy.context.object; t.data.materials.append(gummi); B.obs.append(t)
    zyl(B, gummi, tc + Vector((0, 0, 0.0615)), 0.026, 0.002, n=20)   # Mittelbohrung
    bpy.ops.mesh.primitive_torus_add(major_radius=0.21, minor_radius=0.022, major_segments=48, minor_segments=4, location=tc + Vector((0, 0, 0.0503)))
    t = bpy.context.object; t.scale.z = 0.02; bpy.ops.object.transform_apply(scale=True); t.data.materials.append(abrieb); B.obs.append(t)

    # --- Saeule: Gussfuss, Gasfeder, Kopf, Sechskantarme, Rueckholfeder, Montierkopf ---
    sy_ = 0.22
    if saeule == "kipp":
        B.box(guss, -0.11, 0.11, sy_ - 0.10, sy_ + 0.09, 0.80, 0.94, fase=0.02)                  # Kippgelenk-Guss
        stab(B, stahl, (-0.12, sy_ - 0.02, 0.88), (0.12, sy_ - 0.02, 0.88), 0.04)
        B.box(lack, -0.075, 0.075, sy_ - 0.065, sy_ + 0.065, 0.92, 1.68, fase=0.015)
        zyl(B, stahl, (0.0, sy_ + 0.12, 0.86), 0.04, 0.16, "Y", 16)                              # Kippzylinder
        stab(B, chrom, (0.0, sy_ + 0.08, 0.95), (0.0, sy_ + 0.075, 1.30), 0.02)                 # Gasfeder Stange
        zyl(B, guss, (0.0, sy_ + 0.08, 1.02), 0.025, 0.14, "Z", 12)
        B.box(lack, -0.09, 0.09, sy_ - 0.16, sy_ + 0.07, 1.62, 1.74, fase=0.03)                 # Kopf: Gusskoerper mit Rundungen
        zyl(B, lack, (0.0, sy_ - 0.045, 1.74), 0.115, 0.18, "X", 32)                             # gerundeter Kopfdeckel
        B.box(guss, -0.092, 0.092, sy_ - 0.165, sy_ - 0.15, 1.64, 1.76, fase=0.006)
        B.box(stahl, -0.082, 0.082, sy_ - 0.072, sy_ + 0.072, 0.92, 0.936, fase=0.006)          # Schweissnaht am Saeulenfuss
        for zz in (1.50, 1.58):                                                                   # Anschlagschrauben
            sechskant(B, stahl, (0.075, sy_ - 0.02, zz), (0.10, sy_ - 0.02, zz), 0.026)
        stab(B, schlauch, (0.05, sy_ + 0.075, 0.82), (0.05, sy_ + 0.075, 1.60), 0.011)          # Luftschlauch an der Saeule
        for zz in (1.05, 1.30, 1.52):
            B.box(stahl, 0.035, 0.068, sy_ + 0.064, sy_ + 0.09, zz, zz + 0.02, fase=0.003)
    else:
        zyl(B, guss, (0.0, sy_, 0.86), 0.11, 0.12, n=24)
        zyl(B, lack, (0.0, sy_, 1.26), 0.07, 0.80, n=24)
        B.box(lack, -0.09, 0.09, sy_ - 0.15, sy_ + 0.08, 1.64, 1.79, fase=0.025)
        zyl(B, guss, (0.0, sy_, 1.815), 0.055, 0.05, n=16)
        zyl(B, guss, (0.0, sy_ + 0.085, 1.00), 0.03, 0.16, n=14)   # Schwenkzylinder hinten (Spiralfeder entfernt, Pruefstelle 16.12.)
    hz = 1.71; vx = 0.0; vy = -0.12
    sechskant(B, blank, (0.0, sy_ - 0.15, hz), (0.0, vy, hz), 0.06)                              # Horizontalarm
    B.box(lack, -0.065, 0.065, vy - 0.065, vy + 0.065, hz - 0.07, hz + 0.07, fase=0.012)
    vk = Vector((0, 0, 0)) if schaden < 2 else Vector((0.05, 0.03, 0))
    sechskant(B, blank, (vx, vy, hz + 0.08), (vx + vk.x, vy + vk.y, 1.00), 0.05)                 # Vertikalschaft
    zyl(B, dunkel, (vx, vy, hz + 0.09), 0.03, 0.03, n=16)
    # Rueckholfeder sitzt innen im Arm (Pruefstelle 16.12.: Spirale um den Schaft wirkte falsch)
    stab(B, blank, (0.06, vy, hz + 0.03), (0.20, vy - 0.06, hz + 0.08), 0.02)                    # Klemmhebel (blank gegriffen)
    zyl(B, gummi, (0.205, vy - 0.063, hz + 0.083), 0.02, 0.06, "X", 12)
    mh = Vector((vx + vk.x, vy + vk.y, 0.96))                                                    # Montierkopf: Koerper, Zunge, Rolle
    B.box(kunst, mh.x - 0.045, mh.x + 0.045, mh.y - 0.05, mh.y + 0.05, mh.z - 0.02, mh.z + 0.06, fase=0.015)
    B.box(kunst, mh.x - 0.03, mh.x + 0.03, mh.y - 0.11, mh.y - 0.04, mh.z - 0.05, mh.z + 0.0, fase=0.012)
    B.box(stahl, mh.x - 0.025, mh.x + 0.025, mh.y + 0.04, mh.y + 0.09, mh.z - 0.06, mh.z - 0.02, fase=0.008)
    zyl(B, kunst, (mh.x, mh.y + 0.06, mh.z - 0.065), 0.022, 0.03, "X", 16)

    # --- Abdrueckarm rechts: lang, Schaufel gross, Zylinder, Feder, Puffer ---
    B.box(gummi, x1, x1 + 0.04, -0.30, 0.10, 0.14, 0.60, fase=0.014)   # Gummipuffer gross
    piv = Vector((x1 + 0.07, y1 - 0.02, 0.70))
    ax = 0.13 if hilfsarm else 0.20   # Zellbreite <= 1,0 m (Hilfsarm links braucht Platz)
    tip = Vector((x1 + ax, -0.40, 0.42)) if schaden < 2 else Vector((x1 + ax - 0.03, -0.34, 0.18))  # verbogen/abgesackt
    mitte = (piv + tip) / 2 + (Vector((0.03, 0.0, 0.05)) if schaden < 2 else Vector((0.03, 0.0, -0.06)))
    stab(B, lack, piv, mitte, 0.075); stab(B, lack, mitte, tip, 0.07)
    zyl(B, guss, piv, 0.05, 0.11, "X", 20)
    zyl(B, stahl, (x1 + 0.06, y1 - 0.08, 0.30), 0.05, 0.08, "X", 18)                             # Zylinderlager
    stab(B, stahl, (x1 + 0.06, y1 - 0.08, 0.30), (x1 + 0.12, -0.10, 0.50), 0.09)              # Abdrueckzylinder
    stab(B, chrom, (x1 + 0.12, -0.10, 0.50), mitte + Vector((0, 0.02, -0.02)), 0.03)
    feder(B, stahl, (x1 + 0.03, y1 - 0.04, 0.62), mitte + Vector((-0.04, 0.0, 0.0)), 0.016, 0.005, 10)
    sch = tip + Vector((-0.02, -0.02, -0.05))
    B.box(blank, sch.x - 0.014, sch.x + 0.014, sch.y - 0.09, sch.y + 0.10, sch.z - 0.13, sch.z + 0.07, fase=0.008)   # Schaufel gross
    B.box(stahl, sch.x + 0.014, sch.x + 0.04, sch.y - 0.03, sch.y + 0.04, sch.z - 0.04, sch.z + 0.05, fase=0.006)   # Schaufelhalter
    B.box(gummi, sch.x - 0.02, sch.x - 0.012, sch.y - 0.05, sch.y + 0.07, sch.z - 0.09, sch.z - 0.02, fase=0.004)
    stab(B, gummi, tip + Vector((0.0, 0.0, 0.03)), tip + Vector((0.02, -0.04, 0.12)), 0.035)    # Handgriff
    lap = WB.mat_einfach("stoff_putzlappen_blau", (0.10, 0.16, 0.30), 0.95, 0.0)
    if schaden < 2:
        lp = mitte + Vector((0.0, -0.08, 0.0))
        B.box(lap, lp.x - 0.022, lp.x + 0.022, lp.y - 0.05, lp.y + 0.05, lp.z - 0.005, lp.z + 0.04, fase=0.01)
        B.box(lap, lp.x + 0.012, lp.x + 0.026, lp.y - 0.045, lp.y + 0.045, lp.z - 0.17, lp.z + 0.01, fase=0.004)

    # --- Hilfsarm ---
    if hilfsarm:
        B.box(lack, x0 - 0.10, x0 - 0.01, sy_ - 0.05, sy_ + 0.05, 0.60, 1.52, fase=0.012)
        B.box(guss, x0 - 0.10, x0 + 0.06, sy_ - 0.05, sy_ + 0.05, 0.60, 0.70, fase=0.01)
        sechskant(B, blank, (x0 - 0.055, sy_, 1.48), (x0 - 0.055, -0.18, 1.48), 0.045)
        sechskant(B, blank, (x0 - 0.055, -0.18, 1.52), (x0 - 0.055, -0.18, 1.06), 0.04)
        zyl(B, kunst, (x0 - 0.055, -0.18, 1.03), 0.05, 0.045, "X", 20)
        zyl(B, stahl, (x0 - 0.055, sy_ + 0.02, 1.30), 0.03, 0.34, "Z", 14)

    # --- Fuellmesser + Schlauch, Wartungseinheit ---
    if fuell:
        g = Vector((x0 + 0.04, y1 + 0.005, 1.10)) if schaden < 2 else Vector((x0 + 0.02, y1 + 0.01, 0.62))
        B.box(dunkel, g.x - 0.07, g.x + 0.07, g.y - 0.01, g.y + 0.05, g.z - 0.13, g.z + 0.08, fase=0.008)
        zyl(B, stahl, (g.x, g.y - 0.02, g.z), 0.055, 0.025, "Y", 24)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.049, minor_radius=0.005, major_segments=32, minor_segments=8, location=(g.x, g.y - 0.034, g.z), rotation=(math.pi / 2, 0, 0))
        t = bpy.context.object; bpy.ops.object.transform_apply(rotation=True); t.data.materials.append(chrom); B.obs.append(t)   # Chromring (Glas offen sichtbar)
        zg = WB.mat_einfach("stahl_zeiger_rot", (0.6, 0.05, 0.03), 0.4, 0.0)
        o = B.box(zg, -0.002, 0.002, -0.0006, 0.0006, 0.0, 0.035, fase=0.0)
        o.data.transform(Matrix.Translation((g.x, g.y - 0.0345, g.z)) @ Matrix.Rotation(-0.9 if schaden == 0 else 2.2, 4, "Y"))
        mz = K.aufkleber_mat("manometer_skala", "0  bar  10", (235, 235, 230), (20, 20, 20), rund=True)
        o = zyl(B, mz, (g.x, g.y - 0.0335, g.z), 0.045, 0.001, "Y", 24); K.flaeche_uv(o, 0, 2)
        if schaden < 2:
            pts = [Vector((g.x, g.y - 0.01, g.z - 0.13))]
            m = 9 if schaden == 0 else 4
            for k in range(1, m):
                t = k / 8; pts.append(Vector((g.x - 0.07 * math.sin(t * 3.0), y1 - 0.10 * t - 0.02, g.z - 0.13 - 0.62 * t + 0.25 * t * t)))
            for a, b in zip(pts, pts[1:]): stab(B, schlauch, a, b, 0.012)
            if schaden == 0: zyl(B, stahl, pts[-1] - Vector((0, 0, 0.03)), 0.01, 0.07, "Z", 10)
        if schaden >= 1:   # Glassplitter auf dem Deckel
            for k in range(4):
                xx, yy = x0 + 0.05 + r.random() * 0.2, y1 - 0.2 + r.random() * 0.1
                B.box(glas, xx, xx + 0.01, yy, yy + 0.008, 0.80, 0.802, fase=0.0)
    w = Vector((x1 - 0.06, y1 + 0.03, 0.66))
    B.box(dunkel, w.x - 0.05, w.x + 0.05, w.y - 0.03, w.y + 0.02, w.z - 0.02, w.z + 0.05, fase=0.006)
    zyl(B, glas, (w.x, w.y - 0.005, w.z - 0.07), 0.022, 0.09, "Z", 16)
    zyl(B, stahl, (w.x, w.y - 0.005, w.z + 0.09), 0.025, 0.02, "Y", 16)

    # --- Pastentopf mit Pinsel, Montiereisen, Ventilkappen ---
    p = Vector((x0 + 0.09, y1 - 0.08, 0.80))
    zyl(B, paste, p + Vector((0, 0, 0.055)), 0.06, 0.11, n=20)
    zyl(B, dunkel, p + Vector((0, 0, 0.112)), 0.062, 0.006, n=20)
    stab(B, pinsel, p + Vector((0.01, 0, 0.08)), p + Vector((0.06, 0.03, 0.27)), 0.014)
    zyl(B, dunkel, p + Vector((0.014, 0.002, 0.10)), 0.018, 0.05, n=10)
    fleck(B, schmiere, (p.x + 0.05, p.y - 0.06), 0.03, 0.8015, seed + 30, (1.5, 0.8))
    stab(B, blank, (x0 + 0.03, y0 + 0.12, 0.81), (x0 + 0.04, y0 + 0.45, 0.82), 0.018)          # Montiereisen
    for k in range(3):
        zyl(B, gummi, (x1 - 0.10 - 0.025 * k, y0 + 0.14 + r.uniform(-0.02, 0.02), 0.807), 0.008, 0.014, n=10)

    if reifen and schaden < 2:   # Reifen auf dem Teller (halb montiert, schraeg)
        K.ph_modell(B, "old_tyre", 0.62, (0.0, 0.0, 0.0))
        o = B.obs[-1]
        o.data.transform(Matrix.Translation((tc.x, tc.y, tc.z + 0.12 + 0.10)) @ Matrix.Rotation(r.uniform(0.05, 0.1), 4, "Y")
                         @ Matrix.Rotation(r.uniform(0, 6.28), 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X") @ Matrix.Translation((0, 0, -0.31)))

    # --- Knoten, Kollision, Export ---
    dx = -0.04 if hilfsarm else -0.10   # Platz fuer den Abdrueckarm rechts in der Zelle
    for o in B.obs: o.location.x += dx
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    WB.BW.knoten_bilden(B.obs, name, root, fest_name=name + "_korpus")
    bm = bmesh.new()
    for (a0, a1, b0, b1, c0, c1) in ((x0 + dx, x1 + dx, y0, y1, 0.0, 0.80), (-0.10 + dx, 0.10 + dx, -0.20, 0.31, 0.80, 1.80)):
        m = bmesh.ops.create_cube(bm, size=1.0)["verts"]
        for v in m: v.co = Vector(((a0 + a1) / 2 + v.co.x * (a1 - a0), (b0 + b1) / 2 + v.co.y * (b1 - b0), (c0 + c1) / 2 + v.co.z * (c1 - c0)))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
    for o in [x for x in bpy.data.objects if x.type == "MESH" and "col" not in x.name]:
        for c in o.bound_box:
            w_ = o.matrix_world @ Vector(c); lo = Vector(map(min, lo, w_)); hi = Vector(map(max, hi, w_))
    root.location = (-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, 0)
    bpy.ops.object.select_all(action="SELECT")
    sfx = {0: "", 1: "_bauschaden1", 2: "_bauschaden2"}[schaden]
    pfad = os.path.join(WB.AUS, name + sfx + ".glb"); WB.BW.export_gltf(pfad, export_image_format="AUTO")
    masse = [round(hi.x - lo.x, 3), round(hi.z, 3), round(hi.y - lo.y, 3)]
    print("FERTIG", name + sfx, masse)
    return {name + sfx: {"pfad": pfad, "masse_m": [B_, H_, T_], "masse_modell": masse, "zustand": "heil"}}


if __name__ == "__main__":
    opt = dict(a.split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if "=" in a)
    erg = {}
    for i, v in enumerate(VARIANTEN):
        if opt.get("nur") and opt["nur"] != v[0]: continue
        for s in ([int(opt["schaden"])] if "schaden" in opt else (0, 1, 2)):
            erg.update(maschine(*v, seed=50 + i, schaden=s))
    json.dump(erg, open(os.path.join(WB.AUS, "montier_ergebnis.json"), "w"), indent=1)
