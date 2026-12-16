"""P41 (Block-Bauer 3): Zapfsaeulen fuer die Tankstelle (Master v19 S23 Tankstelle/Gewerbe). Neue Familie mit eigenen IDs;
die alten welle19-Saeulen bleiben (Lord 16.12. 17:36: alter Look wird remastert, nicht ersetzt). Eigenbau, keine CC0-Vorlage in Spielqualitaet (Quellenpruefung QS_CHECK).
Foto-/Datenblattreferenz: Mehrprodukt-Zapfsaeulen der Bauart Tokheim Quantium 510 / Wayne Helix (Datenblaetter tsg-solutions.com,
doverfuelingsolutions.com): Sockelrahmen, Hydraulikteil mit Edelstahl-Lueftungstueren, Rechnerkopf mit LCD (Betrag/Liter/Preis je
Liter), Produkt-Topper, seitliche Zapfventil-Halter, Schlaeuche haengend. Masse hier Korpus 0,76 x 1,96 x 0,50 m, mit Ventilen <= 1,0 m breit (1x1-Zelle, 2 hoch).
Varianten: super (E10/Super/Diesel, 3 Marken), diesel (LKW-Diesel + AdBlue, Gross-Zapfventil), propan (Autogas, LPG-Kupplung).
Funktion: braucht_strom (Rechner/Pumpe), spaeter Treibstoffquelle. Zustaende danach mit p30_zustaende.py (Display/Topper sind
schild_*-Materialien und werden von p30 nicht berostet).
Aufruf: python p41_zapfsaeule.py -- <aus> <texordner>"""
import bpy, bmesh, sys, os, json, math
import numpy as np
from mathutils import Vector, Matrix
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p38_preismast as P

W = P.W
MONO = "/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf"
BR, TI = 0.76, 0.50          # Breite (x), Tiefe (y)
PRODUKTE = {"super": (("SUPER E10", (0.10, 0.45, 0.20), "1,71"), ("SUPER", (0.10, 0.45, 0.20), "1,79"), ("DIESEL", (0.08, 0.08, 0.08), "1,64")),
            "diesel": (("LKW-DIESEL", (0.08, 0.08, 0.08), "1,62"), ("AdBlue", (0.10, 0.30, 0.65), "0,89")),
            "propan": (("AUTOGAS LPG", (0.10, 0.30, 0.60), "0,89"),)}


def display_bild(marke, art, b_m, h_m):
    """LCD-Rechnerfeld: Betrag/Liter/Preis je Liter in Siebensegment-Optik, Produkttasten darunter."""
    B, H = int(b_m * P.PX_M), int(h_m * P.PX_M)
    farbe = tuple(int(c * 255) for c in W.RAL[P.MARKEN[marke][2]])
    im = Image.new("RGB", (B, H), (52, 54, 56)); hm = Image.new("L", (B, H), 100)
    d = ImageDraw.Draw(im); dh = ImageDraw.Draw(hm)
    d.rectangle([0, 0, B, int(H * 0.10)], fill=farbe)
    kopf = " ".join(t for t in P.MARKEN[marke][:2] if t)
    f0 = P._font_passend(kopf, P.FONT_B, B * 0.8, H * 0.07)
    P._text(d, (B / 2, H * 0.05), kopf, f0, (240, 240, 236))
    preis = PRODUKTE[art][0][2]
    zeilen = (("BETRAG EUR", "  0,00"), ("LITER", "  0,00"), ("PREIS EUR/l", preis + "9"))
    for i, (lab, wert) in enumerate(zeilen):
        y0 = H * (0.14 + i * 0.19); y1 = y0 + H * 0.16
        d.rectangle([B * 0.06, y0, B * 0.94, y1], fill=(150, 162, 140)); dh.rectangle([B * 0.06, y0, B * 0.94, y1], fill=70)   # LCD vertieft
        fl = P._font_passend(lab, P.FONT_B, B * 0.26, (y1 - y0) * 0.28)
        P._text(d, (B * 0.09, (y0 + y1) / 2), lab, fl, (40, 44, 38), anchor="lm")
        fw = P._font_passend("8888,88", MONO, B * 0.52, (y1 - y0) * 0.80)
        d.text((B * 0.91, (y0 + y1) / 2), "8888,88"[:len(wert) + 1].rjust(len(wert)), font=fw, fill=(138, 150, 128), anchor="rm")   # Segment-Geister
        d.text((B * 0.91, (y0 + y1) / 2), wert, font=fw, fill=(28, 32, 26), anchor="rm")
    # Produkttasten / Produktfelder
    prod = PRODUKTE[art]; n = len(prod); y0, y1 = H * 0.73, H * 0.93
    for i, (nm, fb, _) in enumerate(prod):
        x0 = B * 0.06 + i * (B * 0.88 / n); x1 = x0 + B * 0.88 / n - B * 0.02
        d.rounded_rectangle([x0, y0, x1, y1], radius=8, fill=tuple(int(c * 255) for c in fb)); dh.rounded_rectangle([x0, y0, x1, y1], radius=8, fill=150)
        ft = P._font_passend(nm, P.FONT_B, (x1 - x0) * 0.86, (y1 - y0) * 0.36)
        P._text(d, ((x0 + x1) / 2, (y0 + y1) / 2), nm, ft, (245, 245, 240), h=dh, hw=170)
    return P._fertig(im, hm, f"zs_display_{marke}_{art}_{B}x{H}", staerke=5.0, schmutz=0.04)


def topper_bild(marke, art, b_m, h_m):
    """Produkt-Topper (Leuchtkasten): Markenfeld links, Produktnamen auf weissem Band."""
    B, H = int(b_m * P.PX_M), int(h_m * P.PX_M)
    farbe = tuple(int(c * 255) for c in W.RAL[P.MARKEN[marke][2]]); akz = tuple(int(c * 255) for c in P.MARKEN[marke][3])
    im = Image.new("RGB", (B, H), (238, 238, 232)); hm = Image.new("L", (B, H), 90)
    d = ImageDraw.Draw(im); dh = ImageDraw.Draw(hm)
    d.rectangle([0, 0, B, int(H * 0.28)], fill=farbe); d.rectangle([0, int(H * 0.28), B, int(H * 0.33)], fill=akz)
    nm = " ".join(t for t in P.MARKEN[marke][:2] if t)
    f = P._font_passend(nm, P.FONT_B, B * 0.9, H * 0.20); P._text(d, (B / 2, H * 0.14), nm, f, akz, h=dh, hw=140)
    prod = PRODUKTE[art]; n = len(prod)
    for i, (pn, fb, _) in enumerate(prod):
        x0 = B * 0.04 + i * (B * 0.92 / n); x1 = x0 + B * 0.92 / n - B * 0.02
        d.rectangle([x0, H * 0.42, x1, H * 0.92], fill=tuple(int(c * 255) for c in fb))
        ft = P._font_passend(pn, P.FONT_B, (x1 - x0) * 0.88, H * 0.26)
        P._text(d, ((x0 + x1) / 2, H * 0.67), pn, ft, (245, 245, 240), h=dh, hw=140)
    return P._fertig(im, hm, f"zs_topper_{marke}_{art}_{B}x{H}", staerke=4.0, schmutz=0.03)


def zyl(B, mat, a, b, r, n=16, name=None):
    """Zylinder von Punkt a nach Punkt b."""
    a, b = Vector(a), Vector(b); d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=n, radius=r, depth=d.length, location=(a + b) / 2)
    o = bpy.context.object; o.rotation_mode = "QUATERNION"; o.rotation_quaternion = d.to_track_quat("Z", "Y")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.data.materials.append(mat); o.name = name or "zyl"
    bm = bmesh.new(); bm.from_mesh(o.data); uv = bm.loops.layers.uv[0] if bm.loops.layers.uv else bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x + l.vert.co.y, l.vert.co.z)
    bm.to_mesh(o.data); bm.free(); B.obs.append(o); return o


def schlauch(B, mat, punkte, r=0.0135):
    """Haengender Schlauch als Bezier-Kurve mit Rundprofil, in Netz umgewandelt."""
    cu = bpy.data.curves.new("schlauch", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = 3; cu.resolution_u = 10
    sp = cu.splines.new("BEZIER"); sp.bezier_points.add(len(punkte) - 1)
    for bp, p in zip(sp.bezier_points, punkte):
        bp.co = p; bp.handle_left_type = bp.handle_right_type = "AUTO"
    o = bpy.data.objects.new("schlauch", cu); bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    bpy.ops.object.convert(target="MESH"); o = bpy.context.object; o.select_set(False)
    o.data.materials.clear(); o.data.materials.append(mat)
    bm = bmesh.new(); bm.from_mesh(o.data); uv = bm.loops.layers.uv[0] if bm.loops.layers.uv else bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x + l.vert.co.y, l.vert.co.z)
    bm.to_mesh(o.data); bm.free(); B.obs.append(o); return o


def zapfventil(B, sx, y, z, griff, art, Dk, Al):
    """Zapfventil im Halter an der Seite sx (+-1): Griffkoerper mit farbiger Griffhuelse, Auslaufrohr nach unten in den Halter."""
    xo = sx * (BR / 2 + 0.035)
    gross = art == "diesel" and abs(y) < 0.01
    B.box(Dk, xo - 0.022, xo + 0.022, y - 0.035, y + 0.035, z, z + 0.17, fase=0.008)                       # Ventilkoerper
    B.box(griff, xo - 0.026, xo + 0.026, y - 0.040, y + 0.040, z + 0.17, z + 0.25, fase=0.010)             # Griffhuelse (Produktfarbe)
    B.box(Al, xo - 0.006, xo + 0.006, y - 0.045, y + 0.045, z + 0.02, z + 0.035, fase=0.002)               # Abzugbuegel
    zyl(B, Al, (xo, y, z), (xo - sx * 0.02, y, z - (0.15 if gross else 0.12)), 0.016 if gross else 0.011)  # Auslaufrohr
    if art == "propan":
        zyl(B, Dk, (xo, y, z + 0.25), (xo, y, z + 0.29), 0.028, n=20)                                     # LPG-Kupplung
    return Vector((xo, y, z + 0.25))


def zapfsaeule(name, marke, art):
    W.reset(); B = W.Bau(name)
    lack = W.mat_lack(P.MARKEN[marke][2]); Dk = W.mat_lack("anthrazit")
    Es = P.mat_alu("edelstahl_gebuerstet", (0.62, 0.62, 0.60), 0.30); Al = P.mat_alu()
    Gu = W.mat_einfach("gummi_schwarz", (0.025, 0.025, 0.025), 0.75, 0.0); Sch = W.mat_einfach("schlauch_schwarz", (0.02, 0.02, 0.02), 0.5, 0.0)
    fuge = W.mat_einfach("fuge_dunkel", (0.02, 0.02, 0.02), 0.8, 0.0)
    x0, x1, y0, y1 = -BR / 2 + 0.035, BR / 2 - 0.035, -TI / 2 + 0.02, TI / 2 - 0.02
    # Sockelrahmen
    B.box(Dk, x0 - 0.02, x1 + 0.02, y0 - 0.02, y1 + 0.02, 0.0, 0.10, fase=0.006)
    for x in (x0 + 0.06, x1 - 0.06):
        for y in (y0 + 0.04, y1 - 0.04): zyl(B, Al, (x, y, 0.10), (x, y, 0.115), 0.013, n=6)               # Ankermuttern
    # Hydraulikteil: Korpus + Edelstahltueren mit Lueftungsschlitzen vorn/hinten
    if P.ZUSTAND[0] == "zerstoert":   # Hydraulikteil vorn hohl (Tuer aufgebrochen): Rueckteil + Seitenwaende
        B.box(lack, x0, x1, y0 + 0.19, y1 - 0.01, 0.10, 0.92, fase=0.006)
        for xa, xb in ((x0, x0 + 0.012), (x1 - 0.012, x1)):
            B.box(lack, xa, xb, y0 + 0.01, y0 + 0.20, 0.10, 0.92, fase=0.002)
    else:
        B.box(lack, x0, x1, y0 + 0.01, y1 - 0.01, 0.10, 0.92, fase=0.006)
    stufe = P.ZUSTAND[0]
    for seite, y in ((-1, y0 + 0.01), (1, y1 - 0.01)):
        ya, yb = (y - 0.006, y) if seite < 0 else (y, y + 0.006)
        if stufe == "zerstoert" and seite < 0:   # Tuer aufgebrochen: Innenraum (Messwerk, Rohre) sichtbar
            yi = y0 + 0.19
            B.box(fuge, x0 + 0.012, x1 - 0.012, yi - 0.001, yi, 0.10, 0.92, fase=0.0)
            B.box(Dk, x0 + 0.08, x0 + 0.30, yi - 0.12, yi, 0.30, 0.52, fase=0.006)                          # Messwerk
            B.box(Dk, x1 - 0.30, x1 - 0.10, yi - 0.10, yi, 0.12, 0.34, fase=0.006)                          # Pumpe
            for xx, za in ((x0 + 0.19, 0.52), (x1 - 0.20, 0.34)):
                zyl(B, Al, (xx, yi - 0.06, za), (xx, yi - 0.06, 0.92), 0.018)                               # Steigrohre
            zyl(B, Al, (x0 + 0.19, yi - 0.06, 0.12), (x0 + 0.19, yi - 0.06, 0.30), 0.024)                   # Saugleitung
        a0 = len(B.obs)
        B.box(Es, x0 + 0.03, x1 - 0.03, ya, yb, 0.14, 0.88, fase=0.003)                                     # Tuer
        B.box(fuge, x0 + 0.027, x1 - 0.027, (ya + yb) / 2 - 0.002, (ya + yb) / 2 + 0.002, 0.137, 0.883, fase=0.0)   # Tuerfuge
        for k in range(9):                                                                                 # Lueftungslamellen
            z = 0.66 + k * 0.022
            B.box(fuge, x0 + 0.09, x1 - 0.09, (ya if seite < 0 else yb) - 0.0008, (ya if seite < 0 else yb) + 0.0008, z, z + 0.010, fase=0.0)
        zyl(B, Al, (x1 - 0.08, (ya if seite < 0 else yb), 0.50), (x1 - 0.08, (ya if seite < 0 else yb) + seite * 0.010, 0.50), 0.014)   # Schloss
        # Eichplakette / Hinweis (kleines weisses Feld)
        B.box(W.mat_einfach("plakette_weiss", (0.85, 0.85, 0.80), 0.4, 0.0), x0 + 0.08, x0 + 0.16, *sorted(((ya if seite < 0 else yb), (ya if seite < 0 else yb) + seite * 0.0015)), 0.80, 0.84, fase=0.0)
        if stufe == "zerstoert" and seite < 0:   # Tuerblatt um das linke Band 20 Grad aufgeschwenkt (bleibt in der Zelle)
            tuer = [o for o in B.obs[a0:] if not (o.data.materials and o.data.materials[0].name == "fuge_dunkel" and o.dimensions.z > 0.5)]   # ohne Tuerfuge
            um = Vector((x0 + 0.03, ya, 0))
            m = Matrix.Translation(um) @ Matrix.Rotation(math.radians(-20), 4, "Z") @ Matrix.Translation(-um)
            for o in tuer: o.data.transform(m)
    B.box(Dk, x0 - 0.01, x1 + 0.01, y0, y1, 0.92, 0.96, fase=0.004)                                         # Trennblech
    # Rechnerkopf mit Displays vorn/hinten
    B.box(lack, x0, x1, y0 + 0.02, y1 - 0.02, 0.96, 1.62, fase=0.008)
    da, dn = display_bild(marke, art, x1 - x0 - 0.10, 0.56); md = P.mat_schild("schild_zs_display", da, dn, rau=0.22)
    for seite, y in ((-1, y0 + 0.02), (1, y1 - 0.02)):
        P.feld(B, md, x0 + 0.05, x1 - 0.05, 1.01, 1.57, y + seite * 0.004, seite)
        P.rahmen(B, Al, x0 + 0.05, x1 - 0.05, 1.01, 1.57, y + seite * 0.004, seite, br=0.018, vor=0.008)
        B.box(W.mat_einfach("glas_display", (0.05, 0.06, 0.06), 0.06, 0.0), x0 + 0.06, x1 - 0.06, y + seite * 0.0105 - 0.0005, y + seite * 0.0105 + 0.0005, 1.02, 1.56, fase=0.0) if False else None
    # Topper
    ta, tn = topper_bild(marke, art, x1 - x0 + 0.02, 0.30); mt = P.mat_schild("schild_zs_topper", ta, tn, rau=0.28)
    B.box(lack, x0 - 0.01, x1 + 0.01, y0 + 0.04, y1 - 0.04, 1.62, 1.94, fase=0.006)
    for seite, y in ((-1, y0 + 0.04), (1, y1 - 0.04)):
        P.feld(B, mt, x0 - 0.005, x1 + 0.005, 1.63, 1.93, y + seite * 0.003, seite)
    B.box(Al, x0 - 0.02, x1 + 0.02, y0 + 0.03, y1 - 0.03, 1.94, 1.96, fase=0.004)                           # Abdeckprofil
    # Zapfventil-Halter + Ventile + Schlaeuche an beiden Seiten
    prod = PRODUKTE[art]; n = len(prod)
    ys = [0.0] if n == 1 else ([-0.09, 0.09] if n == 2 else [-0.13, 0.0, 0.13])
    for sx in (-1, 1):
        xs = sx * (x1 if sx > 0 else -x0)
        B.box(Dk, min(xs, xs + sx * 0.035), max(xs, xs + sx * 0.035), -0.20, 0.20, 0.96, 1.30, fase=0.006)   # Halterblende
        for i_p, ((pn, fb, _), y) in enumerate(zip(prod, ys)):
            fehlt = (sx > 0 and i_p == 0 and stufe in ("beschaedigt", "zerstoert")) or (sx < 0 and i_p == n - 1 and stufe == "zerstoert")
            griff = W.mat_einfach("griff_" + pn.lower().replace(" ", "_").replace("-", "_"), fb, 0.55, 0.0)
            oben = None if fehlt else zapfventil(B, sx, y, 1.02, griff, art, Dk, Al)
            # Schlauch: Austritt oben am Rechnerkopf, durchhaengend, zurueck zum Ventil
            xa = sx * (BR / 2 - 0.02)
            r = 0.017 if (art == "diesel" and abs(y) < 0.01) else 0.0135
            zyl(B, Al, (xa, y, 1.70), (xa + sx * 0.03, y, 1.70), 0.022)                                   # Schlauchtuelle
            schlauch(B, Sch, [Vector((xa + sx * 0.03, y, 1.70)), Vector((sx * (BR / 2 + 0.05), y + 0.02, 1.40)),
                               Vector((sx * (BR / 2 + 0.055), y - 0.03, 0.55))] + ([Vector((sx * (BR / 2 + 0.05), y, 0.80)), oben + Vector((0, 0, 0.005))] if oben is not None else
                               [Vector((sx * (BR / 2 + 0.045), y + 0.05, 0.16)), Vector((sx * (BR / 2 + 0.02), y + 0.14, 0.11))]), r=r)   # abgerissen: Ende liegt am Boden
    # Not-Halt-Hinweis/Anfahrschutz gehoert zur Insel (eigener Block)
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    for o in B.obs: o.parent = root
    P.kollision(root, name, [((x0 - 0.02, y0 - 0.02, 0.0), (x1 + 0.02, y1 + 0.02, 1.96))])
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(W.AUS, name + ".glb")
    W.BW.export_gltf(p, export_image_format="AUTO")
    vs = [o.matrix_world @ v.co for o in bpy.data.objects if o.type == "MESH" and "col" not in o.name for v in o.data.vertices]
    masse = [round(max(v.x for v in vs) - min(v.x for v in vs), 3), round(max(v.z for v in vs) - min(v.z for v in vs), 3), round(max(v.y for v in vs) - min(v.y for v in vs), 3)]
    print("FERTIG", name, masse)
    return p, masse


# Neue IDs (Lord 16.12. 17:36: alte Bloecke behalten ihren Look, werden nur remastert -> alte zapfsaeule_*_1x2 bleiben unberuehrt)
VARIANTEN = [("ls_block_zapfsaeule_mpd_super_landtank_1x2", "landtank", "super"),
             ("ls_block_zapfsaeule_mpd_diesel_landtank_1x2", "landtank", "diesel"),
             ("ls_block_zapfsaeule_mpd_propan_landtank_1x2", "landtank", "propan"),
             ("ls_block_zapfsaeule_mpd_super_freie_tankstelle_1x2", "freie_tankstelle", "super"),
             ("ls_block_zapfsaeule_mpd_super_tank_und_rast_1x2", "tank_und_rast", "super")]

if __name__ == "__main__":
    _a = sys.argv[sys.argv.index("--") + 1:]
    if len(_a) > 2 and _a[2] != "heil":   # Zustandslauf: Display/Topper gealtert, Tuer/Ventile je Stufe -> danach p30 (Rost/Dellen)
        P.ZUSTAND[0] = _a[2]; W.AUS = os.path.join(W.AUS, _a[2]); os.makedirs(W.AUS, exist_ok=True)
        P.TAUSCH = os.path.join(W.AUS, "tausch"); os.makedirs(P.TAUSCH, exist_ok=True)
        for n, m, a in VARIANTEN: zapfsaeule(n, m, a)
        sys.exit(0)
    erg = {}
    for n, m, a in VARIANTEN:
        p, ms = zapfsaeule(n, m, a); erg[n] = {"pfad": p, "masse_m": ms, "zustand": "heil", "braucht_strom": True}
    json.dump(erg, open(os.path.join(W.AUS, "zapfsaeule_ergebnis.json"), "w"), indent=1)
