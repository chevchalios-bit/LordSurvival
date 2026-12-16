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
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as W

W.RAL.update({"signalgelb": (0.86, 0.66, 0.10)})
BREITE, X_S = 3.9, 1.62   # Gesamtbreite, Saeulenmitte


def zylinder(B, mat, x, y, z0, z1, r, name=None, achse="Z", n=20):
    bpy.ops.mesh.primitive_cylinder_add(vertices=n, radius=r, depth=z1 - z0)
    o = bpy.context.object
    if achse == "X": o.rotation_euler = (0, math.radians(90), 0)
    o.location = (x, y, (z0 + z1) / 2) if achse == "Z" else (x, y, z0)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.data.materials.append(mat)
    o.name = name or "zyl"; o.data.name = o.name
    bm = bmesh.new(); bm.from_mesh(o.data); uv = bm.loops.layers.uv.new("UVMap") if not bm.loops.layers.uv else bm.loops.layers.uv[0]
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x + l.vert.co.y, l.vert.co.z)
    bm.to_mesh(o.data); bm.free()
    B.obs.append(o); return o


def drehen(objs, winkel, um):
    m = Matrix.Translation(um) @ Matrix.Rotation(math.radians(winkel), 4, "Z") @ Matrix.Translation(-um)
    for o in objs: o.data.transform(m)


def saeule(B, sx, G, Dk, A, hoehe):
    """Omega-Profil, Schlitz zur Mitte (Richtung -sx). Bodenplatte mit Ankern, Rastleiste, Abdeckkappe."""
    x0, x1 = sx * X_S - 0.15, sx * X_S + 0.15; y0, y1 = -0.13, 0.13; t = 0.008
    aussen = x1 if sx > 0 else x0
    B.box(G, aussen - (t if sx > 0 else 0), aussen + (0 if sx > 0 else t), y0, y1, 0.02, hoehe, fase=0.003)   # Rueckwand (aussen)
    for y in (y0, y1 - t):
        B.box(G, x0, x1, y, y + t, 0.02, hoehe, fase=0.003)                                               # Flansche
    innen = x0 if sx > 0 else x1
    for y in (y0, y1 - 0.07):
        B.box(G, innen - t / 2, innen + t / 2, y, y + 0.07, 0.02, hoehe, fase=0.002)                     # Lippen, Schlitz 0,12
    B.box(Dk, min(x0, x1) - 0.09, max(x0, x1) + 0.09, -0.21, 0.21, 0.0, 0.02, fase=0.004)                # Bodenplatte
    for dx in (-0.2, 0.2):
        for dy in (-0.16, 0.16):
            zylinder(B, A, sx * X_S + dx, dy, 0.02, 0.05, 0.012)                                          # Anker
    B.box(Dk, x0 - 0.01, x1 + 0.01, y0 - 0.01, y1 + 0.01, hoehe, hoehe + 0.012, fase=0.003)               # Kappe
    for k in range(int((hoehe - 0.6) / 0.10)):                                                            # Rastleiste innen
        z = 0.45 + k * 0.10
        B.box(A, sx * X_S - 0.035, sx * X_S + 0.035, -0.02, 0.02, z, z + 0.012, fase=0.0)


def schlitten(B, sx, G, Dk, A, Gu, nr, arm_winkel):
    """Schlitten im Saeulenschlitz + zwei Teleskoparme mit Gummitellern; alles Knoten hub_<nr>."""
    n = f"hub_{nr}"; xs = sx * X_S - sx * 0.17
    B.box(G, xs - 0.10, xs + 0.10, -0.11, 0.11, 0.10, 0.85, fase=0.004, name=n)                       # Schlitten
    B.box(Dk, xs - 0.10, xs + 0.10, -0.115, 0.115, 0.70, 0.74, fase=0.002, name=n)                     # Verriegelung
    for sy in (-1, 1):
        a0 = len(B.obs)
        piv = Vector((xs - sx * 0.06, sy * 0.08, 0))
        lang = 0.95
        # Arm: Aussenrohr + Teleskop, liegt flach (Unterkante 0,09 m, ueberfahrbar)
        B.box(G, piv.x - 0.05, piv.x + 0.05, piv.y, piv.y + sy * lang * 0.62, 0.09, 0.17, fase=0.006, name=n)
        B.box(Dk, piv.x - 0.035, piv.x + 0.035, piv.y + sy * lang * 0.55, piv.y + sy * lang, 0.10, 0.16, fase=0.005, name=n)
        zylinder(B, Dk, piv.x, piv.y, 0.09, 0.18, 0.055, name=n)                                     # Gelenk
        tx, ty = piv.x, piv.y + sy * (lang - 0.05)
        zylinder(B, A, tx, ty, 0.16, 0.20, 0.035, name=n)                                             # Spindel
        zylinder(B, Gu, tx, ty, 0.20, 0.225, 0.075, name=n, n=28)                                     # Gummiteller
        for o in B.obs[a0:]:
            if o.name.split(".")[0] != n: o.name = n
        drehen(B.obs[a0:], sx * sy * arm_winkel, piv)   # Arme zur Mitte (unter das Fahrzeug)


def hebebuehne(name, farbe, traverse=True, arm_winkel=30):
    W.reset(); B = W.Bau(name)
    G = W.mat_lack(farbe); Dk = W.mat_lack("anthrazit"); A = W.mat_einfach("stahl_verzinkt", (0.60, 0.61, 0.62), 0.35, 1.0)
    Gu = W.mat_einfach("gummi_schwarz", (0.025, 0.025, 0.025), 0.85, 0.0); K = W.mat_einfach("kunststoff_schwarz", (0.03, 0.03, 0.03), 0.6, 0.0)
    H = 4.0 if traverse else 3.0
    hs = H - 0.012 if traverse else H
    for sx in (-1, 1):
        saeule(B, sx, G, Dk, A, hs - (0.14 if traverse else 0))
    if traverse:
        B.box(G, -X_S - 0.15, X_S + 0.15, -0.06, 0.06, H - 0.14, H, fase=0.004)                       # Traverse 4,00
        B.box(Dk, -1.1, 1.1, -0.03, 0.03, H - 0.30, H - 0.26, fase=0.004)                            # Abschaltbuegel
        B.box(K, -1.1, 1.1, -0.035, 0.035, H - 0.305, H - 0.255, fase=0.006) if False else None
        for x in (-1.1, 1.1):
            B.box(Dk, x - 0.01, x + 0.01, -0.01, 0.01, H - 0.26, H - 0.14, fase=0.0)
        B.box(K, -X_S, X_S, 0.065, 0.085, H - 0.10, H - 0.08, fase=0.004)                            # Hydraulikschlauch oben
    else:
        B.box(Dk, -X_S + 0.25, X_S - 0.25, -0.20, 0.20, 0.0, 0.035, fase=0.008)                       # Bodenabdeckung (Schlauchkanal)
    # Hydraulikaggregat + Steuerkasten an der Bediensaeule (links, aussen)
    xa = -X_S - 0.15
    B.box(Dk, xa - 0.22, xa, -0.10, 0.10, 0.95, 1.35, fase=0.006)                                    # Tank
    zylinder(B, G, xa - 0.11, 0.0, 1.35, 1.62, 0.075)                                                # Motor
    B.box(K, xa - 0.18, xa - 0.04, -0.06, 0.06, 1.62, 1.66, fase=0.004)                               # Lueftergitter
    B.box(Dk, xa - 0.16, xa, -0.13, 0.13, 1.40, 1.70, fase=0.006) if False else None
    B.box(W.mat_lack("lichtgrau"), xa - 0.12, xa, -0.24, -0.12, 1.15, 1.45, fase=0.006)               # Steuerkasten vorn
    for i, (fb, z) in enumerate(((W.mat_einfach("taster_gruen", (0.05, 0.45, 0.12), 0.4, 0.0), 1.36), (W.mat_einfach("taster_rot", (0.6, 0.05, 0.04), 0.4, 0.0), 1.29))):
        zylinder(B, fb, xa - 0.06, -0.245, z, z + 0.03, 0.016)
    zylinder(B, W.mat_einfach("not_aus_gelb", (0.86, 0.66, 0.10), 0.5, 0.0), xa - 0.06, -0.245, 1.20, 1.235, 0.028)
    B.box(K, xa - 0.03, xa, -0.02, 0.02, 0.05, 0.95, fase=0.004)                                      # Leitung nach unten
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
