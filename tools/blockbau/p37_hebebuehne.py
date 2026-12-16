"""P37 (Block-Bauer 3): Zweisaeulen-Hebebuehne fuer Werkstatt (Master v19 S23: "4,02-m-Zweisaeulen-Hebebuehne" vor dem Rolltor;
Kap. Fahrzeuge: Module an der Hebebuehne tauschen) als Eigenbau.
Foto-/Datenblattreferenz: Zweisaeulen-Hebebuehnen 3,5-4 t (Bauart clear-floor mit oberer Traverse und Abschaltbuegel, Saeulen
Omega-Profil ~300x260 mm, Durchfahrt ~2,6 m, Arme teleskopierbar 0,7-1,1 m, Gummi-Teller, Hydraulikaggregat mit Steuerkasten an
der Bediensaeule, Rastleiste, Bodenplatten mit 4 Ankern). Masse: Breite 3,9 m (4 Zellen), Hoehe 4,00 m, Arme in Ruhelage bis
+/-0,95 m (Tiefe 2 Zellen, Arme ueberfahrbar ohne Kollision).
Funktion: animiert (Knoten hub_1/hub_2 = Schlitten + Arme, Clip open hebt 1,80 m), Station (Fahrzeug-Wartung).
Varianten: Saeulenfarbe enzianblau/feuerrot/signalgelb/lichtgrau, plus Bodenplatten-Bauart ohne Traverse (3 m Saeulen).
Aufruf: python p37_hebebuehne.py <aus> <texordner>"""
import bpy, bmesh, sys, os, json, math
import numpy as np
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as W

W.RAL.update({"signalgelb": (0.86, 0.66, 0.10)})
BREITE, X_S = 3.9, 1.62   # Gesamtbreite, Saeulenmitte


def zylinder(B, mat, x, y, z0, z1, r, name=None, achse="Z", n=20):
    bpy.ops.mesh.primitive_cylinder_add(vertices=n, radius=r, depth=z1 - z0)
    o = bpy.context.object
    if achse == "X": o.rotation_euler = (0, math.radians(90), 0)
    if achse == "Y": o.rotation_euler = (math.radians(90), 0, 0)
    o.location = (x, y, (z0 + z1) / 2) if achse == "Z" else (x, y, z0)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.data.materials.append(mat)
    o.name = name or "zyl"; o.data.name = o.name
    bm = bmesh.new(); bm.from_mesh(o.data); uv = bm.loops.layers.uv.new("UVMap") if not bm.loops.layers.uv else bm.loops.layers.uv[0]
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x + l.vert.co.y, l.vert.co.z)
    bm.to_mesh(o.data); bm.free()
    B.obs.append(o); return o


FONT_B = "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"
FONT_R = "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"


def etikett_mat(art):
    """Aufkleber/Schilder nach Fotoreferenz (DE-Werkstatt): Typenschild Alu, Tragkraft-Schild, Warndreieck, Hinweis."""
    from PIL import Image, ImageDraw, ImageFont
    nm = "etikett_" + art
    m = bpy.data.materials.get(nm)
    if m: return m
    gr = {"typ": (480, 320), "last": (560, 400), "warn": (400, 360), "hinweis": (400, 560)}[art]
    bg = {"typ": (176, 178, 176), "last": (238, 236, 228), "warn": (236, 236, 230), "hinweis": (240, 196, 30)}[art]
    im = Image.new("RGB", gr, bg); d = ImageDraw.Draw(im); w, h = gr
    fb = lambda g: ImageFont.truetype(FONT_B, g); fr = lambda g: ImageFont.truetype(FONT_R, g)
    if art == "typ":
        d.rectangle((6, 6, w - 7, h - 7), outline=(60, 60, 60), width=3)
        d.text((w / 2, 46), "LS-LIFT 2.40 T", font=fb(44), fill=(25, 25, 25), anchor="mm")
        for i, t in enumerate(("Tragkraft  4000 kg", "Hub  1900 mm", "Baujahr  2009", "Masch.-Nr.  04117", "400 V  3~  50 Hz  2,2 kW")):
            d.text((24, 100 + i * 42), t, font=fr(30), fill=(30, 30, 30))
        for cx, cy in ((18, 18), (w - 18, 18), (18, h - 18), (w - 18, h - 18)): d.ellipse((cx - 7, cy - 7, cx + 7, cy + 7), fill=(120, 120, 118))
    elif art == "last":
        d.rectangle((10, 10, w - 11, h - 11), outline=(20, 20, 20), width=8)
        d.text((w / 2, h * 0.40), "4000 kg", font=fb(150), fill=(15, 15, 15), anchor="mm")
        d.text((w / 2, h * 0.78), "max. 1000 kg je Arm", font=fb(40), fill=(15, 15, 15), anchor="mm")
    elif art == "warn":
        d.polygon([(w / 2, 20), (w - 24, h - 30), (24, h - 30)], fill=(20, 20, 20))
        d.polygon([(w / 2, 62), (w - 66, h - 54), (66, h - 54)], fill=(240, 190, 20))
        d.text((w / 2, h * 0.62), "!", font=fb(170), fill=(20, 20, 20), anchor="mm")
    else:
        d.rectangle((10, 10, w - 11, h - 11), outline=(20, 20, 20), width=6)
        for i, t in enumerate(("Nur von", "unterwiesenem", "Personal", "bedienen.", "", "Arme vor dem", "Absenken", "einschwenken!")):
            d.text((w / 2, 60 + i * 60), t, font=fb(44), fill=(20, 20, 20), anchor="mm")
    # leichte Gebrauchsspuren: Staub am Rand, vergilbt
    a = np.asarray(im, np.float32); yy, xx = np.mgrid[0:h, 0:w]
    rand = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)) / (0.12 * min(w, h))
    rng = np.random.default_rng(len(art) * 7); nz = rng.random((h // 8 + 1, w // 8 + 1)).repeat(8, 0).repeat(8, 1)[:h, :w]
    f = 1 - 0.10 * np.clip(1 - rand, 0, 1) * (0.6 + 0.4 * nz)
    a = a * f[..., None] * np.array([1.0, 0.985, 0.94])
    pa = f"/tmp/hb_etikett_{art}.png"; Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(pa)
    m = bpy.data.materials.new(nm); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = W.bild(pa); L.new(t.outputs[0], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.42 if art != "typ" else 0.35; b.inputs["Metallic"].default_value = 1.0 if art == "typ" else 0.0
    return m


def etikett(B, art, xm, zm, b, h, y, name=None):
    """Aufkleber auf einer -y-Flaeche (Vorderseite), UV 0..1 auf der Sichtseite."""
    ob = B.box(etikett_mat(art), xm - b / 2, xm + b / 2, y - 0.0015, y, zm - h / 2, zm + h / 2, fase=0.0, name=name)
    bm = bmesh.new(); bm.from_mesh(ob.data); uv = bm.loops.layers.uv[0]
    for f in bm.faces:
        for l in f.loops:
            c = l.vert.co
            l[uv].uv = ((c.x - xm + b / 2) / b, (c.z - zm + h / 2) / h) if f.normal.y < -0.5 else (0.01, 0.01)
    bm.to_mesh(ob.data); bm.free(); return ob


def drehen(objs, winkel, um):
    m = Matrix.Translation(um) @ Matrix.Rotation(math.radians(winkel), 4, "Z") @ Matrix.Translation(-um)
    for o in objs: o.data.transform(m)


def saeule(B, sx, G, Dk, A, hoehe, Gu, K):
    """Omega-Profil, Schlitz zur Mitte (Richtung -sx). Bodenplatte mit Knotenblechen und Ankern, Rastleiste, Hydraulikzylinder
    im Schlitz sichtbar, Langloecher in der Rueckwand, Tuerkantenschutz (Schaum) an der Innenkante, Aufkleber vorn."""
    x0, x1 = sx * X_S - 0.15, sx * X_S + 0.15; y0, y1 = -0.13, 0.13; t = 0.008
    aussen = x1 if sx > 0 else x0
    B.box(G, aussen - (t if sx > 0 else 0), aussen + (0 if sx > 0 else t), y0, y1, 0.02, hoehe, fase=0.003)   # Rueckwand (aussen)
    for y in (y0, y1 - t):
        B.box(G, x0, x1, y, y + t, 0.02, hoehe, fase=0.003)                                               # Flansche
    innen = x0 if sx > 0 else x1
    for y in (y0, y1 - 0.07):
        B.box(G, innen - t / 2, innen + t / 2, y, y + 0.07, 0.02, hoehe, fase=0.002)                     # Lippen, Schlitz 0,12
    for y in (y0 - 0.004, y1 - 0.004):                                                                    # Kantenverstaerkung Lippe
        B.box(G, innen - sx * 0.012, innen + sx * 0.004, y, y + 0.008, 0.02, hoehe, fase=0.002)
    # Langloecher (Montage/Einstellung) in der Rueckwand, dunkel
    for k in range(int((hoehe - 0.4) / 0.45)):
        z = 0.40 + k * 0.45
        for dy in (-0.06, 0.06):
            B.box(Dk, aussen + sx * 0.0005 - 0.0015, aussen + sx * 0.0005 + 0.0015, dy - 0.012, dy + 0.012, z, z + 0.07, fase=0.004)
    B.box(Dk, min(x0, x1) - 0.09, max(x0, x1) + 0.09, -0.21, 0.21, 0.0, 0.02, fase=0.004)                # Bodenplatte
    for dx in (-0.2, 0.2):
        for dy in (-0.16, 0.16):
            zylinder(B, A, sx * X_S + dx, dy, 0.02, 0.045, 0.014, n=6)                                    # Ankermutter
            zylinder(B, A, sx * X_S + dx, dy, 0.045, 0.06, 0.008)                                        # Gewindeende
    for dy in (-0.10, 0.10):                                                                              # Knotenbleche aussen (gestuft = Dreieck)
        for st in range(3):
            xa, xb = sorted((aussen, aussen + sx * (0.07 - st * 0.022)))
            B.box(G, xa, xb, dy - 0.004, dy + 0.004, 0.02 + st * 0.045, 0.065 + st * 0.045, fase=0.0015)
    B.box(Dk, x0 - 0.01, x1 + 0.01, y0 - 0.01, y1 + 0.01, hoehe, hoehe + 0.012, fase=0.003)               # Kappe
    for k in range(int((hoehe - 0.6) / 0.10)):                                                            # Rastleiste innen
        z = 0.45 + k * 0.10
        B.box(A, sx * X_S - 0.035, sx * X_S + 0.035, -0.02, 0.02, z, z + 0.012, fase=0.0)
    # Hydraulikzylinder (durch den Schlitz sichtbar) + Kolbenstange + Umlenkrolle oben
    xc = sx * X_S + sx * 0.06
    zylinder(B, Dk, xc, 0.0, 0.04, 2.10, 0.048, n=24)
    zylinder(B, A, xc, 0.0, 2.10, 2.16, 0.056, n=24)                                                     # Zylinderkopf
    zylinder(B, W.mat_einfach("chrom", (0.80, 0.80, 0.80), 0.12, 1.0), xc, 0.0, 2.16, min(hoehe - 0.35, 3.3), 0.022, n=16)
    zylinder(B, A, xc, -0.02, min(hoehe - 0.35, 3.3), min(hoehe - 0.35, 3.3) + 0.012, 0.07, achse="Y", n=24)   # Kettenrolle
    zylinder(B, K, xc + sx * 0.03, 0.0, 0.04, 0.10, 0.018)                                               # Anschluss unten
    # Tuerkantenschutz (Schaum) an der Innenkante vorn
    B.box(Gu, innen, innen + sx * 0.06, y0 - 0.022, y0, 0.45, 1.65, fase=0.006) if sx > 0 else \
        B.box(Gu, innen - 0.06, innen, y0 - 0.022, y0, 0.45, 1.65, fase=0.006)
    # Aufkleber vorn (aussen neben dem Schaum)
    xe = sx * (X_S + 0.035)
    etikett(B, "last", xe, 2.35, 0.14, 0.10, y0)
    etikett(B, "warn", xe, 2.05, 0.11, 0.10, y0)


def schlitten(B, sx, G, Dk, A, Gu, nr, arm_winkel):
    """Schlitten im Saeulenschlitz + zwei Teleskoparme (Kastenprofil, zweistufig) mit Zahnsegment-Arretierung,
    Spindelteller (Gummi gerippt) und Hoehenadapter; alles Knoten hub_<nr>."""
    n = f"hub_{nr}"; xs = sx * X_S - sx * 0.17
    B.box(G, xs - 0.10, xs + 0.10, -0.115, 0.115, 0.10, 0.88, fase=0.006, name=n)                      # Schlitten
    for y in (-0.122, 0.115):
        B.box(G, xs - 0.10, xs + 0.10, y, y + 0.007, 0.12, 0.84, fase=0.002, name=n)                    # Seitenbleche
        for z in (0.30, 0.55):
            zylinder(B, A, xs - sx * 0.05, y + (0.0 if y < 0 else 0.007), z, z + 0.012, 0.012, achse="Y", name=n, n=6)  # Schrauben
    B.box(Dk, xs - 0.10, xs + 0.10, -0.12, 0.12, 0.70, 0.74, fase=0.002, name=n)                       # Verriegelung
    B.box(Dk, xs - sx * 0.02 - 0.03, xs - sx * 0.02 + 0.03, -0.14, -0.12, 0.74, 0.86, fase=0.004, name=n)   # Klinkenhebel
    zylinder(B, A, xs - sx * 0.02, -0.13, 0.86, 0.90, 0.010, name=n)                                     # Zugseil-Oese
    for sy in (-1, 1):
        a0 = len(B.obs)
        piv = Vector((xs - sx * 0.06, sy * 0.08, 0))
        lang = 0.91
        # Zahnsegment (Armarretierung) unter dem Gelenk
        zylinder(B, Dk, piv.x, piv.y, 0.075, 0.088, 0.13, name=n, n=32)
        for k in range(11):
            zz = B.box(A, piv.x - 0.007, piv.x + 0.007, piv.y + 0.125, piv.y + 0.145, 0.075, 0.088, fase=0.0, name=n)
            drehen([zz], -75 + k * 15, piv)
        # Arm: Aussenrohr (Kastenprofil 130x100) + Teleskop (100x75) + Endstueck
        B.box(G, piv.x - 0.065, piv.x + 0.065, piv.y, piv.y + sy * lang * 0.62, 0.09, 0.19, fase=0.008, name=n)
        B.box(Dk, piv.x - 0.066, piv.x + 0.066, piv.y + sy * lang * 0.60, piv.y + sy * lang * 0.62, 0.088, 0.192, fase=0.003, name=n)   # Stirnkragen
        B.box(A, piv.x - 0.05, piv.x + 0.05, piv.y + sy * lang * 0.55, piv.y + sy * (lang - 0.06), 0.10, 0.175, fase=0.005, name=n)
        B.box(G, piv.x - 0.07, piv.x + 0.07, piv.y + sy * (lang - 0.12), piv.y + sy * (lang + 0.02), 0.09, 0.20, fase=0.008, name=n)   # Endstueck
        zylinder(B, Dk, piv.x, piv.y, 0.088, 0.205, 0.07, name=n, n=28)                              # Gelenk
        zylinder(B, A, piv.x, piv.y, 0.205, 0.225, 0.032, name=n, n=6)                                # Bolzenmutter
        tx, ty = piv.x, piv.y + sy * (lang - 0.05)
        zylinder(B, A, tx, ty, 0.20, 0.245, 0.032, name=n, n=6)                                       # Spindel (Sechskant)
        zylinder(B, Dk, tx, ty, 0.245, 0.26, 0.07, name=n, n=28)                                      # Tellertraeger
        zylinder(B, Gu, tx, ty, 0.26, 0.29, 0.075, name=n, n=28)                                      # Gummiteller
        for k in range(4):                                                                            # Rippen
            r = B.box(Gu, tx - 0.065, tx + 0.065, ty - 0.006, ty + 0.006, 0.29, 0.297, fase=0.002, name=n)
            drehen([r], k * 45, Vector((tx, ty, 0)))
        zylinder(B, G, piv.x + sx * 0.085, piv.y + sy * lang * 0.35, 0.12, 0.22, 0.04, name=n, n=20)  # Hoehenadapter in Halter
        B.box(Dk, piv.x + sx * 0.065 - 0.003, piv.x + sx * 0.065 + 0.003, piv.y + sy * lang * 0.30, piv.y + sy * lang * 0.40, 0.11, 0.16, fase=0.0, name=n)
        for o in B.obs[a0:]:
            if o.name.split(".")[0] != n: o.name = n
        drehen(B.obs[a0:], sx * sy * arm_winkel, piv)   # Arme zur Mitte (unter das Fahrzeug)


def hebebuehne(name, farbe, traverse=True, arm_winkel=30):
    W.reset(); B = W.Bau(name)
    G = W.mat_lack(farbe); Dk = W.mat_lack("anthrazit"); A = W.mat_einfach("stahl_verzinkt", (0.60, 0.61, 0.62), 0.35, 1.0)
    Gu = W.mat_einfach("gummi_schwarz", (0.025, 0.025, 0.025), 0.85, 0.0); K = W.mat_einfach("kunststoff_schwarz", (0.03, 0.03, 0.03), 0.6, 0.0)
    H = 4.0 if traverse else 3.0
    hs = H - 0.012
    for sx in (-1, 1):
        saeule(B, sx, G, Dk, A, hs - (0.14 if traverse else 0), W.mat_einfach("schaum_schwarz", (0.03, 0.03, 0.032), 0.9, 0.0), K)
    if traverse:
        B.box(G, -X_S - 0.15, X_S + 0.15, -0.06, 0.06, H - 0.14, H, fase=0.004)                       # Traverse 4,00
        B.box(G, -X_S + 0.15, X_S - 0.15, -0.075, -0.06, H - 0.14, H - 0.125, fase=0.002)              # Untergurt vorn
        B.box(G, -X_S + 0.15, X_S - 0.15, 0.06, 0.075, H - 0.14, H - 0.125, fase=0.002)                # Untergurt hinten
        for sx in (-1, 1):                                                                            # Eckbleche Traverse/Saeule
            for st in range(3):
                xa, xb = sorted((sx * (X_S - 0.15), sx * (X_S - 0.15 - (0.18 - st * 0.06))))
                B.box(G, xa, xb, -0.004, 0.004, H - 0.14 - (st + 1) * 0.05, H - 0.14 - st * 0.05, fase=0.0015)
        zylinder(B, W.mat_einfach("schaum_gelb", (0.86, 0.62, 0.08), 0.9, 0.0), 0.0, 0.0, H - 0.28, H - 0.28 + 2.16, 0.035, achse="X", n=16)  # Abschaltbuegel Schaumrohr
        for x in (-1.1, 1.1):
            B.box(Dk, x - 0.012, x + 0.012, -0.012, 0.012, H - 0.30, H - 0.14, fase=0.0)
        B.box(K, -1.1 - 0.05, -1.1 + 0.02, -0.045, 0.045, H - 0.20, H - 0.15, fase=0.004)            # Endschalter
        # Hydraulikschlauch oben auf der Traverse, an den Saeulen hinten herunter, mit Schellen
        sch = W.mat_einfach("schlauch_schwarz", (0.02, 0.02, 0.02), 0.55, 0.0)
        zylinder(B, sch, 0.0, 0.075, H - 0.07, H - 0.07 + 2 * (X_S + 0.08), 0.012, achse="X", n=10)
        for sx in (-1, 1):
            xh = sx * (X_S + 0.08)
            zylinder(B, sch, xh, 0.11, H - 0.07, H - 0.07 + 0.07, 0.012, achse="Y", n=10)
            zylinder(B, sch, xh, 0.145, 0.25, H - 0.07, 0.012, n=10)
            for z in (0.6, 1.4, 2.2, 3.0):
                B.box(A, xh - 0.02, xh + 0.02, 0.13, 0.16, z, z + 0.02, fase=0.002)                     # Schellen
        for x in (-0.8, 0.0, 0.8):
            B.box(A, x - 0.01, x + 0.01, 0.06, 0.09, H - 0.09, H - 0.05, fase=0.002)                     # Schlauchhalter
    else:
        B.box(Dk, -X_S + 0.25, X_S - 0.25, -0.20, 0.20, 0.0, 0.035, fase=0.008)                       # Bodenabdeckung (Schlauchkanal)
        for x in range(-12, 13):                                                                      # Riffelblech-Rippen
            B.box(Dk, x * 0.10 - 0.01, x * 0.10 + 0.01, -0.18, 0.18, 0.035, 0.040, fase=0.002)
    # Hydraulikaggregat + Steuerkasten an der Bediensaeule (links, aussen)
    xa = -X_S - 0.15
    B.box(Dk, xa - 0.22, xa, -0.10, 0.10, 0.95, 1.35, fase=0.006)                                    # Tank
    B.box(W.mat_einfach("schauglas", (0.35, 0.22, 0.05), 0.15, 0.0), xa - 0.15, xa - 0.07, -0.1015, -0.0995, 1.05, 1.25, fase=0.0)  # Oelschauglas
    zylinder(B, K, xa - 0.05, 0.05, 1.35, 1.39, 0.022)                                                # Einfuelldeckel
    zylinder(B, G, xa - 0.11, 0.0, 1.35, 1.62, 0.075)                                                # Motor
    for k in range(7):                                                                                # Kuehlrippen
        zylinder(B, G, xa - 0.11, 0.0, 1.39 + k * 0.03, 1.40 + k * 0.03, 0.082, n=24)
    B.box(K, xa - 0.18, xa - 0.04, -0.06, 0.06, 1.62, 1.66, fase=0.004)                               # Lueftergitter
    B.box(K, xa - 0.20, xa - 0.15, -0.04, 0.04, 1.42, 1.52, fase=0.004)                               # Klemmkasten Motor
    B.box(W.mat_lack("lichtgrau"), xa - 0.12, xa, -0.24, -0.12, 1.15, 1.45, fase=0.006)               # Steuerkasten vorn
    for i, (fb, z) in enumerate(((W.mat_einfach("taster_gruen", (0.05, 0.45, 0.12), 0.4, 0.0), 1.36), (W.mat_einfach("taster_rot", (0.6, 0.05, 0.04), 0.4, 0.0), 1.29))):
        zylinder(B, fb, xa - 0.06, -0.24, z + 0.015, z + 0.035, 0.016, achse="Y")
        B.box(Dk, xa - 0.09, xa - 0.03, -0.2405, -0.2395, z - 0.012, z + 0.042, fase=0.0)              # Tasterrahmen
    zylinder(B, W.mat_einfach("not_aus_gelb", (0.86, 0.66, 0.10), 0.5, 0.0), xa - 0.06, -0.245, 1.215, 1.226, 0.035, achse="Y", n=24)
    zylinder(B, W.mat_einfach("taster_rot", (0.6, 0.05, 0.04), 0.4, 0.0), xa - 0.06, -0.26, 1.215, 1.24, 0.024, achse="Y", n=24)  # Not-Aus Pilz
    zylinder(B, Dk, xa - 0.06, -0.24, 1.42, 1.442, 0.018, achse="Y", n=20)                            # Hauptschalter
    B.box(K, xa - 0.03, xa, -0.02, 0.02, 0.05, 0.95, fase=0.004)                                      # Leitung nach unten
    zylinder(B, K, xa - 0.20, 0.06, 0.25, 0.95, 0.012, n=10)                                          # Druckschlauch zur Saeule
    etikett(B, "typ", -X_S - 0.035, 1.78, 0.12, 0.08, -0.13)                                           # Typenschild Bediensaeule
    etikett(B, "hinweis", -X_S - 0.035, 1.05, 0.10, 0.14, -0.13)                                       # Bedienhinweis Bediensaeule
    # Schlitten mit Armen
    for nr, sx in ((1, -1), (2, 1)):
        schlitten(B, sx, G, Dk, A, Gu, nr, arm_winkel)
    # Warnmarkierung schwarz-gelb an den Saeulenfuessen
    for sx in (-1, 1):
        for k in range(4):
            z = 0.06 + k * 0.08
            mat = W.mat_einfach("warn_gelb", (0.86, 0.66, 0.10), 0.5, 0.0) if k % 2 == 0 else Dk
            B.box(mat, sx * X_S - 0.152, sx * X_S + 0.152, -0.132, -0.130, z, z + 0.08, fase=0.0)
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    teile = W.BW.knoten_bilden(B.obs, name, root)
    W.BW.animieren(teile, name)
    # Kollision: nur Saeulen (+ Traverse), Arme ueberfahrbar
    def kasten(nm, a, b):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts: v.co = Vector(((a[0] + b[0]) / 2 + v.co.x * (b[0] - a[0]), (a[1] + b[1]) / 2 + v.co.y * (b[1] - a[1]), (a[2] + b[2]) / 2 + v.co.z * (b[2] - a[2])))
        me = bpy.data.meshes.new(nm); bm.to_mesh(me); bm.free()
        co = bpy.data.objects.new(nm, me); bpy.context.scene.collection.objects.link(co); co.parent = root
    kasten(name + "_saeule_l-colonly", (-X_S - 0.40, -0.21, 0), (-X_S + 0.15, 0.21, H))
    kasten(name + "_saeule_r-colonly", (X_S - 0.15, -0.21, 0), (X_S + 0.24, 0.21, H))
    if traverse: kasten(name + "_traverse-colonly", (-X_S, -0.06, H - 0.30), (X_S, 0.06, H))
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(W.AUS, name + ".glb")
    W.BW.export_gltf(p, export_image_format="AUTO")
    vs = [o.matrix_world @ v.co for o in bpy.data.objects if o.type == "MESH" and "col" not in o.name for v in o.data.vertices]
    masse = [round(max(v.x for v in vs) - min(v.x for v in vs), 3), round(max(v.z for v in vs) - min(v.z for v in vs), 3), round(max(v.y for v in vs) - min(v.y for v in vs), 3)]
    print("FERTIG", name, masse)
    return p, masse


VARIANTEN = [("ls_block_hebebuehne_2saeulen_enzianblau_4x2", "enzianblau", True, 30),
             ("ls_block_hebebuehne_2saeulen_feuerrot_4x2", "feuerrot", True, 18),
             ("ls_block_hebebuehne_2saeulen_signalgelb_4x2", "signalgelb", True, 40),
             ("ls_block_hebebuehne_2saeulen_lichtgrau_4x2", "lichtgrau", True, 30),
             ("ls_block_hebebuehne_2saeulen_bodenplatte_enzianblau_4x2", "enzianblau", False, 25)]

if __name__ == "__main__":
    erg = {}
    for n, f, tr, aw in VARIANTEN:
        p, m = hebebuehne(n, f, tr, aw); erg[n] = {"pfad": p, "masse_m": m, "zustand": "heil"}
    json.dump(erg, open(os.path.join(W.AUS, "hebebuehne_ergebnis.json"), "w"), indent=1)
