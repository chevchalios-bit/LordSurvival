"""P50 (Block-Bauer 3): Reifenmontiermaschine 1x1 (Plan 22 RB-03 / Rudis Werkstatt WSx-05, Prio A Massprufung-Ausstattung).
Vorbild echte PKW-Montiermaschinen (Kippsaeulen- und Schwenkarm-Bauart): Unterschrank mit Pedalen (Drehteller, Spannbacken,
Abdrueckzylinder), Drehteller mit 4 Spannbacken, Saeule hinten, Horizontal-/Vertikalarm mit Montierkopf, Abdrueckschaufel
seitlich mit Gummipuffer an der Schrankwand, Fuellmesser mit Luftschlauch, Druckluft-Wartungseinheit, Montierpaste mit Pinsel.
Charakter (Lord 18:35/20:08, auch fuer neue Bloecke): Lack abgeschabt an Pedalen/Kanten (Alterung p30), Gummiabrieb, eigener
Lore-Aufkleber "RABENMARK REIFENTECHNIK", Warndreieck, Typenschild, Pastentopf mit Pinsel, Montiereisen, Reifen auf dem Teller (Var. 1/4).
Masse: 0,88 x 1,81 x 0,92 m (Name 1x2 = B x H, Tiefe <= 1, vorab_pruefung Regel a). Funktion: Station werkbank/spezial reifen, Strom 1100 W.
Quellen: Reifen Poly Haven old_tyre (CC0), Rest Eigenbau (p32-Baukasten, Lack aus Poly-Haven-Scan-Variation).
Aufruf: python p50_montiermaschine.py -- <aus> <texordner>"""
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
    ("ls_block_reifenmontiermaschine_1x2", "feuerrot", "kipp", False, True, True),
    ("ls_block_reifenmontiermaschine_blau_1x2", "enzianblau", "schwenk", False, False, True),
    ("ls_block_reifenmontiermaschine_grau_hilfsarm_1x2", "lichtgrau", "kipp", True, False, True),
    ("ls_block_reifenmontiermaschine_gruen_alt_1x2", "resedagruen", "kipp", False, True, False),
    ("ls_block_reifenmontiermaschine_gelb_hilfsarm_1x2", "verkehrsgelb", "schwenk", True, False, True),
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


def maschine(name, farbe, saeule, hilfsarm, reifen, fuell, seed):
    import random
    r = random.Random(seed)
    WB.reset(); B = WB.Bau(name)
    lack = WB.mat_lack(farbe); dunkel = WB.mat_lack("anthrazit")
    stahl = WB.mat_einfach("stahl_blank_geoelt", (0.50, 0.50, 0.52), 0.32, 1.0)
    chrom = WB.mat_einfach("stahl_verchromt_spannbacke", (0.70, 0.70, 0.72), 0.18, 1.0)
    gummi = WB.mat_einfach("gummi_schwarz", (0.025, 0.025, 0.025), 0.75, 0.0)
    kunst = WB.mat_einfach("kunststoff_montierkopf", (0.06, 0.06, 0.065), 0.45, 0.0)
    schlauch = WB.mat_einfach("kunststoff_luftschlauch_rot", (0.55, 0.08, 0.06), 0.5, 0.0)
    glas = WB.mat_einfach("kunststoff_manometerglas", (0.85, 0.85, 0.82), 0.15, 0.0)
    paste = WB.mat_einfach("kunststoff_montierpaste_weiss", (0.80, 0.80, 0.74), 0.6, 0.0)
    pinsel = WB.mat_einfach("holz_pinselstiel", (0.45, 0.30, 0.16), 0.7, 0.0)

    # --- Unterschrank: vorn schraeg abgekantet, Deckel dunkel, Fuesse ---
    x0, x1, y0, y1 = -0.36, 0.36, -0.42, 0.30
    B.box(lack, x0, x1, y0 + 0.06, y1, 0.04, 0.78, fase=0.012)
    B.box(lack, x0 + 0.01, x1 - 0.01, y0, y0 + 0.07, 0.16, 0.78, fase=0.012)            # Front ueber dem Pedalraum
    B.box(dunkel, x0 - 0.005, x1 + 0.005, y0 - 0.005, y1 + 0.005, 0.78, 0.80, fase=0.006)  # Deckplatte
    for sx in (-1, 1):
        for sy in (y0 + 0.10, y1 - 0.04):
            B.box(gummi, sx * 0.31 - 0.03, sx * 0.31 + 0.03, sy - 0.03, sy + 0.03, 0.0, 0.04, fase=0.004)
    # Pedale (Teller drehen / Spannbacken / Abdruecker) im Pedalraum, Pedalkappen mit Riffelung
    for k, x in enumerate((-0.16, 0.0, 0.16)):
        B.box(stahl, x - 0.035, x + 0.035, y0 - 0.02, y0 + 0.14, 0.045, 0.06, fase=0.004)
        B.box(gummi, x - 0.04, x + 0.04, y0 - 0.08, y0 + 0.0, 0.05 + 0.01 * k, 0.07 + 0.01 * k, fase=0.006)
        for g in range(4):
            B.box(gummi, x - 0.04, x + 0.04, y0 - 0.075 + g * 0.02, y0 - 0.068 + g * 0.02, 0.07 + 0.01 * k, 0.074 + 0.01 * k, fase=0.0)
    # Lueftungsschlitze seitlich, Typenschild + Aufkleber
    for k in range(6):
        B.box(dunkel, x0 - 0.002, x0, y1 - 0.30 + k * 0.035, y1 - 0.285 + k * 0.035, 0.18, 0.34, fase=0.0)
    mk = K.aufkleber_mat(name[9:30] + "_marke", "RABENMARK\nRM-24", (235, 235, 228), (30, 30, 32))
    o = B.box(mk, -0.20, 0.20, y0 - 0.0015, y0, 0.56, 0.70, fase=0.0); K.flaeche_uv(o, 0, 2)
    wd = K.aufkleber_mat("warn_quetsch", "!  QUETSCH-\nGEFAHR", (240, 190, 30), (20, 20, 20))
    o = B.box(wd, 0.22, 0.33, y0 - 0.0015, y0, 0.60, 0.66, fase=0.0); K.flaeche_uv(o, 0, 2)
    ts = K.aufkleber_mat("typenschild_rm", "TYP RM-24\n400 V 1,1 kW", (190, 192, 195), (25, 25, 28))
    o = B.box(ts, x1, x1 + 0.0015, y1 - 0.16, y1 - 0.04, 0.60, 0.66, fase=0.0); K.flaeche_uv(o, 1, 2)

    # --- Drehteller mit 4 Spannbacken ---
    tc = Vector((0.0, -0.08, 0.80))
    zyl(B, dunkel, tc + Vector((0, 0, 0.025)), 0.27, 0.05, n=40)
    zyl(B, stahl, tc + Vector((0, 0, 0.055)), 0.05, 0.012, n=20)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2; ca, sa = math.cos(a), math.sin(a)
        for rr0, rr1, z0, z1, m in ((0.05, 0.26, 0.050, 0.062, stahl), (0.17 - 0.01 * (k % 2), 0.23 - 0.01 * (k % 2), 0.062, 0.115, chrom)):
            bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
            for v in bm.verts:
                lx = (rr0 + rr1) / 2 + v.co.x * (rr1 - rr0); ly = v.co.y * 0.05
                v.co = Vector((tc.x + lx * ca - ly * sa, tc.y + lx * sa + ly * ca, tc.z + (z0 + z1) / 2 + v.co.z * (z1 - z0)))
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.003, segments=1, affect="EDGES")
            uv = bm.loops.layers.uv.new("UVMap")
            for f in bm.faces:
                for l in f.loops: l[uv].uv = (l.vert.co.x * 2, l.vert.co.y * 2 + l.vert.co.z)
            me = bpy.data.meshes.new("backe"); bm.to_mesh(me); bm.free(); me.materials.append(m)
            ob = bpy.data.objects.new("backe", me); bpy.context.scene.collection.objects.link(ob); B.obs.append(ob)

    # --- Saeule hinten, Kopf, Horizontal- und Vertikalarm, Montierkopf ---
    sx_, sy_ = 0.0, 0.22
    if saeule == "kipp":
        B.box(lack, sx_ - 0.07, sx_ + 0.07, sy_ - 0.06, sy_ + 0.06, 0.80, 1.66, fase=0.006)
        B.box(dunkel, sx_ - 0.09, sx_ + 0.09, sy_ - 0.09, sy_ + 0.08, 0.80, 0.90, fase=0.008)        # Kippgelenk-Gehaeuse
        stab(B, stahl, (sx_ - 0.08, sy_, 0.86), (sx_ + 0.08, sy_, 0.86), 0.035)
        zyl(B, stahl, (sx_ + 0.10, sy_ + 0.05, 0.72), 0.035, 0.30, "Y", 16)                        # Kippzylinder hinten
        B.box(lack, sx_ - 0.10, sx_ + 0.10, sy_ - 0.16, sy_ + 0.08, 1.62, 1.80, fase=0.012)          # Kopf
    else:
        zyl(B, lack, (sx_, sy_, 1.24), 0.065, 0.88, n=20)                                         # runde Schwenksaeule
        zyl(B, dunkel, (sx_, sy_, 0.84), 0.09, 0.08, n=20)
        B.box(lack, sx_ - 0.09, sx_ + 0.09, sy_ - 0.14, sy_ + 0.09, 1.64, 1.78, fase=0.012)
        zyl(B, dunkel, (sx_, sy_, 1.81), 0.05, 0.06, n=16)                                        # Schwenklager
    hz = 1.71
    sechskant(B, stahl, (sx_, sy_ - 0.14, hz), (sx_, -0.14, hz), 0.055)                         # Horizontalarm
    B.box(lack, sx_ - 0.06, sx_ + 0.06, -0.20, -0.08, hz - 0.06, hz + 0.06, fase=0.008)           # Fuehrungsblock
    sechskant(B, stahl, (sx_, -0.14, hz + 0.10), (sx_, -0.14, 1.02), 0.045)                      # Vertikalschaft
    B.box(dunkel, sx_ - 0.012, sx_ + 0.012, -0.20, -0.08, hz + 0.06, hz + 0.09, fase=0.004)
    stab(B, stahl, (sx_ + 0.05, -0.14, hz + 0.02), (sx_ + 0.17, -0.20, hz + 0.08), 0.018)        # Klemmhebel
    zyl(B, gummi, (sx_ + 0.175, -0.203, hz + 0.083), 0.018, 0.05, "X", 12)
    B.box(kunst, sx_ - 0.035, sx_ + 0.035, -0.19, -0.09, 0.94, 1.02, fase=0.012)                  # Montierkopf (Kunststoff-Schutz)
    B.box(kunst, sx_ - 0.025, sx_ + 0.025, -0.21, -0.15, 0.91, 0.95, fase=0.010)                  # Nase

    # --- Abdrueckschaufel rechts, Gummipuffer an der Schrankwand ---
    B.box(gummi, x1, x1 + 0.03, -0.20, 0.12, 0.18, 0.50, fase=0.01)
    piv = Vector((x1 + 0.06, y1 - 0.02, 0.50)); tip = Vector((x1 + 0.08, -0.40, 0.42))
    stab(B, lack, piv, tip, 0.05)
    stab(B, stahl, (x1 + 0.05, y1 - 0.06, 0.20), (x1 + 0.07, -0.05, 0.44), 0.06)                # Abdrueckzylinder
    stab(B, stahl, tip, (x1 + 0.04, -0.42, 0.35), 0.03)
    B.box(stahl, x1 + 0.025, x1 + 0.045, -0.47, -0.35, 0.28, 0.40, fase=0.004)                  # Schaufel
    zyl(B, stahl, piv, 0.035, 0.09, "X", 16)
    stab(B, gummi, (x1 + 0.09, -0.36, 0.44), (x1 + 0.11, -0.47, 0.47), 0.03)                     # Handgriff

    lap = WB.mat_einfach("stoff_putzlappen_blau", (0.10, 0.16, 0.30), 0.95, 0.0)               # Putzlappen ueber dem Abdrueckarm
    B.box(lap, x1 + 0.065, x1 + 0.105, -0.36, -0.27, 0.43, 0.47, fase=0.01)
    B.box(lap, x1 + 0.095, x1 + 0.108, -0.355, -0.275, 0.26, 0.44, fase=0.004)

    # --- Hilfsarm (Presszylinder links, Rolle) ---
    if hilfsarm:
        B.box(lack, x0 - 0.09, x0 - 0.01, sy_ - 0.05, sy_ + 0.05, 0.60, 1.52, fase=0.006)
        B.box(dunkel, x0 - 0.09, x0 + 0.06, sy_ - 0.04, sy_ + 0.04, 0.60, 0.68, fase=0.006)
        sechskant(B, stahl, (x0 - 0.05, sy_, 1.48), (x0 - 0.05, -0.18, 1.48), 0.045)
        sechskant(B, stahl, (x0 - 0.05, -0.18, 1.52), (x0 - 0.05, -0.18, 1.06), 0.04)
        zyl(B, kunst, (x0 - 0.05, -0.18, 1.03), 0.05, 0.045, "X", 20)
        zyl(B, stahl, (x0 - 0.05, sy_ + 0.02, 1.30), 0.03, 0.34, "Z", 14)

    # --- Fuellmesser + Luftschlauch, Wartungseinheit hinten links ---
    if fuell:
        g = Vector((x0 + 0.04, y1 + 0.005, 1.10))
        B.box(dunkel, g.x - 0.07, g.x + 0.07, g.y - 0.01, g.y + 0.06, g.z - 0.13, g.z + 0.08, fase=0.006)
        zyl(B, stahl, (g.x, g.y - 0.02, g.z), 0.055, 0.025, "Y", 24)
        zyl(B, glas, (g.x, g.y - 0.034, g.z), 0.047, 0.004, "Y", 24)
        mz = K.aufkleber_mat("manometer_skala", "0  bar  10", (235, 235, 230), (20, 20, 20), rund=True)
        o = zyl(B, mz, (g.x, g.y - 0.0365, g.z), 0.045, 0.001, "Y", 24); K.flaeche_uv(o, 0, 2)
        pts = [Vector((g.x, g.y - 0.01, g.z - 0.13))]
        for k in range(1, 9):
            t = k / 8; pts.append(Vector((g.x - 0.07 * math.sin(t * 3.0), y1 - 0.10 * t - 0.02, g.z - 0.13 - 0.62 * t + 0.25 * t * t)))
        for a, b in zip(pts, pts[1:]): stab(B, schlauch, a, b, 0.012)
        zyl(B, stahl, pts[-1] - Vector((0, 0, 0.03)), 0.01, 0.07, "Z", 10)
    w = Vector((x1 - 0.06, y1 + 0.03, 0.66))                                                     # Druckluft-Wartungseinheit
    B.box(dunkel, w.x - 0.05, w.x + 0.05, w.y - 0.03, w.y + 0.02, w.z - 0.02, w.z + 0.05, fase=0.004)
    zyl(B, glas, (w.x, w.y - 0.005, w.z - 0.07), 0.022, 0.09, "Z", 16)
    zyl(B, stahl, (w.x, w.y - 0.005, w.z + 0.09), 0.025, 0.02, "Y", 16)

    # --- Pastentopf mit Pinsel, Montiereisen, Ventilkappen ---
    p = Vector((x0 + 0.09, y1 - 0.08, 0.80))
    zyl(B, paste, p + Vector((0, 0, 0.055)), 0.06, 0.11, n=20)
    zyl(B, dunkel, p + Vector((0, 0, 0.112)), 0.062, 0.006, n=20)
    stab(B, pinsel, p + Vector((0.01, 0, 0.08)), p + Vector((0.06, 0.03, 0.27)), 0.014)
    zyl(B, dunkel, p + Vector((0.014, 0.002, 0.10)), 0.018, 0.05, n=10)
    stab(B, stahl, (x0 + 0.02, y0 + 0.08, 0.80), (x0 + 0.03, y0 + 0.40, 0.815), 0.016)          # Montiereisen auf dem Deckel
    for k in range(3):
        zyl(B, gummi, (x1 - 0.10 - 0.025 * k, y0 + 0.12 + r.uniform(-0.02, 0.02), 0.807), 0.008, 0.014, n=10)

    # --- Reifen auf dem Teller (halb montiert, leicht schraeg) ---
    if reifen:
        K.ph_modell(B, "old_tyre", 0.62, (0.0, 0.0, 0.0))
        o = B.obs[-1]
        o.data.transform(Matrix.Translation((tc.x, tc.y, tc.z + 0.11 + 0.10)) @ Matrix.Rotation(r.uniform(0.04, 0.09), 4, "Y")
                         @ Matrix.Rotation(r.uniform(0, 6.28), 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X") @ Matrix.Translation((0, 0, -0.31)))

    # --- Knoten, Kollision (Schrank + Saeule/Arm), Export ---
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    WB.BW.knoten_bilden(B.obs, name, root, fest_name=name + "_korpus")
    bm = bmesh.new()
    for (a0, a1, b0, b1, c0, c1) in ((x0, x1, y0, y1, 0.0, 0.80), (-0.10, 0.10, -0.20, 0.31, 0.80, 1.80)):
        m = bmesh.ops.create_cube(bm, size=1.0)["verts"]
        for v in m: v.co = Vector(((a0 + a1) / 2 + v.co.x * (a1 - a0), (b0 + b1) / 2 + v.co.y * (b1 - b0), (c0 + c1) / 2 + v.co.z * (c1 - c0)))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    # Block mittig in die 1x1-Zelle schieben (Teller vorn, Saeule hinten)
    lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
    for o in [x for x in bpy.data.objects if x.type == "MESH" and "col" not in x.name]:
        for c in o.bound_box:
            w_ = o.matrix_world @ Vector(c); lo = Vector(map(min, lo, w_)); hi = Vector(map(max, hi, w_))
    root.location = (-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, 0)
    bpy.ops.object.select_all(action="SELECT")
    pfad = os.path.join(WB.AUS, name + ".glb"); WB.BW.export_gltf(pfad, export_image_format="AUTO")
    masse = [round(hi.x - lo.x, 3), round(hi.z, 3), round(hi.y - lo.y, 3)]
    print("FERTIG", name, masse)
    return {name: {"pfad": pfad, "masse_m": [B_, H_, T_], "masse_modell": masse, "zustand": "heil"}}


if __name__ == "__main__":
    erg = {}
    for i, v in enumerate(VARIANTEN):
        erg.update(maschine(*v, seed=50 + i))
    json.dump(erg, open(os.path.join(WB.AUS, "montier_ergebnis.json"), "w"), indent=1)
