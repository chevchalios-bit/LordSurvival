"""P52 (Block-Bauer 3): Oelfass-Regal mit Auffangwanne (Plan 06 Rudis Werkstatt / Massprufung-Ausstattung "Oelfass-Rack", Prio A).
Vorbild echte Fassregale (Werkstatt/Tankstelle): 200-l-Stahlfaesser liegend, Achse nach vorn, auf Sattelauflagen; Gestell aus
Vierkantrohr; verzinkte Auffangwanne mit Gitterrost darunter; Messing-Zapfhaehne in der unteren Spundoeffnung, darunter
Messkanne und Trichter. Charakter (Lord 18:35/20:08): eigene Lore-Etiketten (LANDTANK Motoroel/Getriebeoel), Kreidedaten,
Oelpfuetze und Laufspuren in der Wanne, Lappen, Trichter am Haken, ein Fass fehlt (Var. 4), Gebrauchsspuren per p30.
Raster: 2x1 (B 1,96 x T 0,96), 1 oder 2 Ebenen (H 0,80 / 1,45), Einzelstaender 1x1. Container offen (Oel/Schmierstoffe).
Quellen: Faesser Poly Haven barrel_03 (CC0, Albedo pixelweise eingefaerbt), Rest Eigenbau (p32-Baukasten).
Aufruf: python p52_oelfass_rack.py -- <aus> <texordner>"""
import bpy, bmesh, os, sys, json, math
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB
import p44_kfz_werkbank as K
from p48_reifenregal import stab
from p50_montiermaschine import zyl

WB.RAL.setdefault("militaer_oliv", (0.33, 0.31, 0.16))
FASS_FARBEN = {"blau": (0.10, 0.22, 0.45), "rot": (0.50, 0.08, 0.06), "gruen": (0.12, 0.30, 0.14), "schwarz": (0.07, 0.07, 0.07),
               "grau": (0.35, 0.36, 0.37), "gelb": (0.60, 0.42, 0.05)}
ETIKETT = {"blau": "LANDTANK\nMOTOROEL", "rot": "LANDTANK\nGETRIEBEOEL", "gruen": "LANDTANK\nHYDRAULIK", "schwarz": "ALTOEL",
           "grau": "KETTENOEL", "gelb": "LANDTANK\n2-TAKT"}

# name, Zellen breit, Ebenen, Gestellfarbe (None = verzinkt), Faesser je Ebene (None = Luecke), Haehne
VARIANTEN = [
    ("ls_block_oelfass_rack_2x2", 2, 2, "enzianblau", [["blau", "rot"], ["blau", "schwarz"]], True),
    ("ls_block_oelfass_rack_einfach_2x1", 2, 1, "anthrazit", [["gruen", "blau"]], True),
    ("ls_block_oelfass_rack_1x1", 1, 1, "feuerrot", [["schwarz"]], True),
    ("ls_block_oelfass_rack_verzinkt_2x2", 2, 2, None, [["gelb", None], ["grau", "gruen"]], True),
    ("ls_block_oelfass_rack_oliv_2x1", 2, 1, "militaer_oliv", [["grau", "schwarz"]], False),
]


def fass(B, farbe, c, seed):
    """Liegendes 200-l-Fass, Achse y, Deckel vorn (-y), Mitte c; Etikett auf dem Mantel."""
    import random
    r = random.Random(seed)
    def eigene_bilder(neu):   # jedes Fass eigene Material-/Bildkopie, sonst faerbt das erste Fass alle anderen mit
        for ob in neu:
            if ob.type != "MESH": continue
            for sl in ob.material_slots:
                m = sl.material.copy(); sl.material = m
                for n in m.node_tree.nodes:
                    if n.type == "TEX_IMAGE" and n.image: n.image = n.image.copy()
    K.ph_modell(B, "barrel_03", 0.58, (0, 0, 0), farbe=FASS_FARBEN[farbe], vorher=eigene_bilder)
    o = B.obs[-1]
    h = max(v.co.z for v in o.data.vertices)
    o.data.transform(Matrix.Translation(c) @ Matrix.Rotation(r.uniform(0, 6.28), 4, "Y") @ Matrix.Rotation(math.pi / 2, 4, "X") @ Matrix.Translation((0, 0, -h / 2)))
    et = K.aufkleber_mat(f"etikett_{farbe}", ETIKETT[farbe], (190, 178, 142), (35, 32, 28))   # vergilbt, Charakter wie Wucht-Logo
    a = r.uniform(-0.5, 0.3)   # Etikett auf dem Mantel, leicht gedreht
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.293, depth=0.26, end_fill_type="NOTHING", location=c, rotation=(math.pi / 2, 0, 0))
    e = bpy.context.object; bpy.ops.object.transform_apply(location=True, rotation=True, scale=False)
    bm = bmesh.new(); bm.from_mesh(e.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if math.atan2(v.co.z - c.z, v.co.x - c.x) - (math.pi / 2 + a) > 0.55 or
                                 math.atan2(v.co.z - c.z, v.co.x - c.x) - (math.pi / 2 + a) < -0.55], context="VERTS")
    bm.to_mesh(e.data); bm.free(); e.data.materials.append(et); B.obs.append(e)
    if e.data.polygons:
        uv = e.data.uv_layers[0].data
        for p in e.data.polygons:
            for li in p.loop_indices:
                v = e.data.vertices[e.data.loops[li].vertex_index].co
                w = math.atan2(v.z - c.z, v.x - c.x) - (math.pi / 2 + a)
                uv[li].uv = (0.5 - w / 1.1, (v.y - c.y) / 0.26 + 0.5)
    return h


def hahn(B, messing, gummi, c):
    """Messing-Fasshahn in der unteren Spundoeffnung (Deckel vorn), Auslauf nach unten."""
    zyl(B, messing, c + Vector((0, -0.015, 0)), 0.022, 0.03, "Y", 14)
    zyl(B, messing, c + Vector((0, -0.045, 0)), 0.016, 0.04, "Y", 12)
    zyl(B, messing, c + Vector((0, -0.058, -0.03)), 0.011, 0.05, "Z", 10)
    stab(B, messing, c + Vector((0, -0.05, 0.02)), c + Vector((0.05, -0.055, 0.06)), 0.009)
    zyl(B, gummi, c + Vector((0.055, -0.055, 0.065)), 0.012, 0.03, "X", 10)


def regal(name, zellen, ebenen, gestell, belegung, haehne, seed):
    import random
    r = random.Random(seed)
    WB.reset(); B = WB.Bau(name)
    rahmen = WB.mat_lack(gestell) if gestell else WB.mat_einfach("stahl_verzinkt", (0.56, 0.57, 0.58), 0.42, 1.0)
    zink = WB.mat_einfach("stahl_verzinkt_wanne", (0.36, 0.37, 0.37), 0.6, 1.0)   # stumpf verzinkt, gebraucht
    dunkel = WB.mat_einfach("stahl_gitterrost_dunkel", (0.20, 0.20, 0.21), 0.55, 1.0)
    oel = WB.mat_einfach("matte_oelpfuetze", (0.010, 0.009, 0.007), 0.08, 0.0)
    messing = WB.mat_einfach("messing_hahn", (0.62, 0.46, 0.20), 0.3, 1.0)
    gummi = WB.mat_einfach("gummi_schwarz", (0.025, 0.025, 0.025), 0.75, 0.0)
    kanne = WB.mat_einfach("kunststoff_messkanne_weiss", (0.72, 0.72, 0.66), 0.4, 0.0)
    trichter = WB.mat_einfach("kunststoff_trichter_gelb", (0.70, 0.52, 0.08), 0.45, 0.0)
    lap = WB.mat_einfach("stoff_putzlappen_rot", (0.30, 0.05, 0.04), 0.95, 0.0)
    kreide = WB.mat_einfach("kunststoff_kreide_weiss", (0.50, 0.50, 0.47), 0.95, 0.0)   # Kreide verwischt, nicht leuchtend weiss
    BB = zellen - 0.04; T = 0.96; xr = BB / 2 - 0.03; yf, yb = -T / 2 + 0.03, T / 2 - 0.03
    wz = 0.25                                                                                  # Wannenhoehe 25 cm (Herstellerangabe Fasswanne, BB1 17.12.)
    # --- Auffangwanne (Blech, Kanten gekantet) + Gitterrost + Oelpfuetze ---
    B.box(zink, -BB / 2, BB / 2, -T / 2, T / 2, 0.0, 0.008, fase=0.002)
    for (a0, a1, b0, b1) in ((-BB / 2, BB / 2, -T / 2, -T / 2 + 0.006), (-BB / 2, BB / 2, T / 2 - 0.006, T / 2),
                             (-BB / 2, -BB / 2 + 0.006, -T / 2, T / 2), (BB / 2 - 0.006, BB / 2, -T / 2, T / 2)):
        B.box(zink, a0, a1, b0, b1, 0.0, wz, fase=0.002)
    for (a0, a1, b0, b1) in ((-BB / 2 - 0.01, BB / 2 + 0.01, -T / 2 - 0.01, -T / 2 + 0.01), (-BB / 2 - 0.01, BB / 2 + 0.01, T / 2 - 0.01, T / 2 + 0.01)):
        B.box(zink, a0, a1, b0, b1, wz - 0.01, wz, fase=0.003)                                # Umbugkante
    bm = bmesh.new(); pts = []
    for k in range(28):
        a = k / 28 * 2 * math.pi; rad = 0.22 + r.uniform(-0.05, 0.06)
        pts.append(bm.verts.new((r.uniform(-0.1, 0.1) + rad * 1.6 * math.cos(a) * (zellen / 2), -0.10 + rad * math.sin(a), 0.010)))
    bm.faces.new(pts); bm.loops.layers.uv.new("UVMap")
    me = bpy.data.meshes.new("oel"); bm.to_mesh(me); bm.free(); me.materials.append(oel)
    o = bpy.data.objects.new("oel", me); bpy.context.scene.collection.objects.link(o); B.obs.append(o)
    nst = int(BB / 0.033)
    for k in range(nst):                                                                       # Gitterrost (Tragstaebe)
        x = -BB / 2 + 0.02 + k * (BB - 0.04) / (nst - 1)
        B.box(dunkel, x - 0.0015, x + 0.0015, -T / 2 + 0.01, T / 2 - 0.01, wz - 0.03, wz - 0.002, fase=0.0)
    for y in (-0.3, -0.1, 0.1, 0.3):
        B.box(dunkel, -BB / 2 + 0.01, BB / 2 - 0.01, y - 0.002, y + 0.002, wz - 0.012, wz - 0.002, fase=0.0)

    # --- Gestell: Steher, Laengs-/Quertraversen je Ebene, Sattelauflagen ---
    eh = [wz + 0.04 + e * 0.66 for e in range(ebenen)]                                         # Auflagehoehe je Ebene
    ho = eh[-1] + 0.10
    xs = [-xr, xr] + ([0.0] if zellen == 2 else [])
    for x in xs:
        for y in (yf, yb):
            B.box(rahmen, x - 0.025, x + 0.025, y - 0.025, y + 0.025, wz, ho, fase=0.003)
            B.box(rahmen, x - 0.045, x + 0.045, y - 0.045, y + 0.045, wz, wz + 0.006, fase=0.002)   # Fussplatte
    nf = len(belegung[0])
    for z in eh:
        for y in (yf, yb):
            B.box(rahmen, -xr, xr, y - 0.02, y + 0.02, z - 0.05, z, fase=0.003)
        for x in xs:
            B.box(rahmen, x - 0.02, x + 0.02, yf, yb, z - 0.05, z, fase=0.003)
        for i in range(nf):                                                                    # 2 Sattelschienen je Fass
            cx = 0.0 if nf == 1 else (-0.45 if i == 0 else 0.45) * zellen / 2
            for sx in (-1, 1):
                B.box(rahmen, cx + sx * 0.17 - 0.02, cx + sx * 0.17 + 0.02, yf, yb, z, z + 0.035, fase=0.003)
    # Diagonalen seitlich (Aussteifung)
    for x in (-xr, xr):
        stab(B, rahmen, (x, yf + 0.03, wz + 0.05), (x, yb - 0.03, ho - 0.06), 0.02)

    # --- Faesser, Haehne, Kreide ---
    for e, reihe in enumerate(belegung):
        for i, f in enumerate(reihe):
            if f is None: continue
            cx = 0.0 if nf == 1 else (-0.45 if i == 0 else 0.45) * zellen / 2
            c = Vector((cx, 0.02, eh[e] + 0.035 + 0.29 - 0.03))
            fl = fass(B, f, c, seed * 10 + e * 3 + i) / 2
            if haehne and e == 0:
                hahn(B, messing, gummi, Vector((cx + 0.17, c.y - fl, c.z - 0.20)))
            for k in range(r.randint(2, 4)):                                                    # Kreide-Striche (Datum/Fuellstand)
                B.box(kreide, cx - 0.12 + k * 0.022, cx - 0.115 + k * 0.022, c.y - fl - 0.004, c.y - fl, c.z + 0.05, c.z + 0.11, fase=0.0)

    # --- Messkanne, Trichter am Haken, Lappen ---
    if haehne:
        cx = 0.0 if nf == 1 else -0.45 * zellen / 2
        k = Vector((cx + 0.17, -0.38, wz))
        zyl(B, kanne, k + Vector((0, 0, 0.09)), 0.065, 0.18, "Z", 20)
        zyl(B, oel, k + Vector((0, 0, 0.12)), 0.061, 0.002, "Z", 20)
        stab(B, kanne, k + Vector((0.06, 0, 0.16)), k + Vector((0.10, 0, 0.10)), 0.015)
    hx = xs[0] + 0.13
    if ebenen > 1:   # Trichter am Haken (Steher vorn)
        stab(B, rahmen, (hx - 0.03, yf + 0.10, ho - 0.15), (hx - 0.06, yf + 0.10, ho - 0.14), 0.008)
        tc, rot = Vector((hx - 0.07, yf + 0.10, ho - 0.24)), (0, 0, 0)
    else:            # Trichter kopfueber auf dem Gitterrost hinten
        tc, rot = Vector((hx - 0.02, yb - 0.14, wz + 0.065)), (math.pi, 0, 0)
    bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=0.09, radius2=0.012, depth=0.13, location=tc, rotation=rot)
    o = bpy.context.object; bpy.ops.object.transform_apply(location=True, rotation=True, scale=False)
    md = o.modifiers.new("d", "SOLIDIFY"); md.thickness = 0.003; bpy.ops.object.modifier_apply(modifier="d")
    o.data.materials.append(trichter); B.obs.append(o)
    zyl(B, trichter, tc + Vector((0, 0, -0.09 if ebenen > 1 else 0.09)), 0.012, 0.06, "Z", 10)
    print("FASSLAENGE", round(2 * fl, 3) if belegung else None)
    lx = xs[1] - 0.12                                                                          # Lappen ueber der vorderen Traverse
    B.box(lap, lx - 0.05, lx + 0.05, yf - 0.032, yf - 0.022, eh[0] - 0.17, eh[0] - 0.03, fase=0.004)
    B.box(lap, lx - 0.05, lx + 0.05, yf - 0.032, yf + 0.03, eh[0] - 0.005, eh[0] + 0.008, fase=0.004)

    # --- Knoten, Kollision, Export ---
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    WB.BW.knoten_bilden(B.obs, name, root, fest_name=name + "_korpus")
    bm = bmesh.new(); m = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    for v in m: v.co = Vector((v.co.x * BB, v.co.y * T, (v.co.z + 0.5) * ho))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
    for o in [x for x in bpy.data.objects if x.type == "MESH" and "col" not in x.name]:
        for c in o.bound_box:
            w_ = o.matrix_world @ Vector(c); lo = Vector(map(min, lo, w_)); hi = Vector(map(max, hi, w_))
    bpy.ops.object.select_all(action="SELECT")
    pfad = os.path.join(WB.AUS, name + ".glb"); WB.BW.export_gltf(pfad, export_image_format="AUTO")
    masse = [round(hi.x - lo.x, 3), round(hi.z, 3), round(hi.y - lo.y, 3)]
    print("FERTIG", name, masse)
    return {name: {"pfad": pfad, "masse_m": [float(zellen), 2.0 if ho > 1.0 else 1.0, 1.0], "masse_modell": masse, "zustand": "heil"}}


if __name__ == "__main__":
    erg = {}
    for i, v in enumerate(VARIANTEN):
        erg.update(regal(*v, seed=70 + i))
    json.dump(erg, open(os.path.join(WB.AUS, "oelfass_ergebnis.json"), "w"), indent=1)
