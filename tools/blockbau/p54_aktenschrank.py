"""P54 (Block-Bauer 3): Akten- und Schubladenschraenke aus Stahlblech (BlenderKit-Zuteilung 17.12. Nr 39/38 File cabinets, 37 Drawer
Cabinet nur als Formvorlage; Eigenbau). Buero, Polizei, Praxis, Werkstattbuero. Container (Lord 16.12. 11:36): jede Schublade = Knoten
schublade_n mit Clips open/close (p36: Auszug nach vorn), Ruhelage zu.
Vorbild echte Haengeregistraturschraenke: Korpus 0,47 x 0,62 m, Schubladen-Front mit Griffmulde und Etikettrahmen, Zentralschloss
oben rechts, Vollauszug; Schubladenschrank (Kleinteile) mit 2 Spalten flacher Schubladen und Kartenhaltern.
Charakter (Lord 18:35/20:08): vergilbte Etiketten, Kreide/Edding, eine Schublade leicht schief, Gebrauchsspuren per p30.
Raster B x H (Tiefe <= 1). Aufruf: python p54_aktenschrank.py -- <aus> <texordner> [nur=<id>]"""
import bpy, bmesh, os, sys, json, random
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB
import p44_kfz_werkbank as K

# id, Breite, Tiefe, Hoehe, Spalten, Schubladen je Spalte, Farbe, Etiketten
VARIANTEN = [
    ("ls_block_aktenschrank_4fach_1x2", 0.47, 0.62, 1.32, 1, 4, "akten_hellgrau", ["A-F", "G-L", "M-R", "S-Z"]),
    ("ls_block_aktenschrank_3fach_1x1", 0.47, 0.62, 0.99, 1, 3, "gruen_verblasst", ["1998", "1999", "2000"]),
    ("ls_block_aktenschrank_2fach_1x1", 0.47, 0.62, 0.72, 1, 2, "akten_beige", ["RECHN.", "LIEF."]),
    ("ls_block_aktenschrank_doppel_1x2", 0.94, 0.62, 1.32, 2, 4, "anthrazit", ["AKTEN", "", "VERSCHL.", "", "", "ALT", "", ""]),
    ("ls_block_schubladenschrank_kleinteile_1x2", 0.95, 0.49, 1.80, 2, 10, "taubenblau", ["M6", "M8", "M10", "U-SCH.", "SPLINT", "O-RING", "", "SICH.", "KABEL", "",
                                                                                     "SCHL.", "DUEB.", "", "NIETE", "", "", "FEDER", "", "", ""]),
]


def schrank(name, W, D, H, ns, nz, farbe, etik, seed, schaden=0):
    WB.RAL["akten_hellgrau"] = (0.50, 0.50, 0.47); WB.RAL["akten_beige"] = (0.55, 0.50, 0.40)
    WB.RAL["gruen_verblasst"] = (0.27, 0.36, 0.28); WB.RAL.setdefault("taubenblau", (0.22, 0.32, 0.43))
    r = random.Random(seed)
    WB.reset(); B = WB.Bau(name)
    lack = WB.mat_lack(farbe); dunkel = WB.mat_einfach("innen_dunkel", (0.05, 0.05, 0.055), 0.8, 0.0)
    alu = WB.mat_einfach("alu_griff_gebuerstet", (0.55, 0.56, 0.57), 0.35, 1.0)
    stahl = WB.mat_einfach("stahl_verzinkt_beschlag", (0.48, 0.49, 0.50), 0.4, 1.0)
    papier = WB.mat_einfach("papier_namensschild", (0.62, 0.58, 0.48), 0.9, 0.0)
    pappe = WB.mat_einfach("pappe_haengemappe", (0.45, 0.33, 0.16), 0.9, 0.0)
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    zs = 0.04; w = 0.012
    for (a, b, c, d, e, f) in ((x0, x0 + w, y0, y1, zs, H), (x1 - w, x1, y0, y1, zs, H), (x0, x1, y0, y1, zs, zs + w),
                               (x0, x1, y0, y1, H - w, H), (x0, x1, y1 - w, y1, zs, H)):
        B.box(lack, a, b, c, d, e, f, fase=0.003)
    B.box(dunkel, x0 + w, x1 - w, y1 - w - 0.002, y1 - w, zs + w, H - w, fase=0.0)
    B.box(lack, x0 + 0.015, x1 - 0.015, y0 + 0.03, y1 - 0.02, 0.0, zs, fase=0.002)
    B.box(lack, x0 - 0.003, x1 + 0.003, y0 - 0.003, y1 + 0.003, H - 0.003, H + 0.004, fase=0.003)        # Deckblech mit Kantung
    sb = W / ns
    for k in range(1, ns):
        B.box(lack, x0 + k * sb - 0.006, x0 + k * sb + 0.006, y0, y1 - w, zs, H - w, fase=0.001)
    # Zentralschloss oben rechts
    B.box(stahl, x1 - 0.05, x1 - 0.02, y0 - 0.006, y0, H - 0.05, H - 0.02, fase=0.003)
    B.box(dunkel, x1 - 0.037, x1 - 0.033, y0 - 0.0065, y0 - 0.006, H - 0.042, H - 0.028, fase=0.0)
    zh = (H - 0.03 - zs) / nz
    schief = r.randrange(ns * nz)   # Charakter: eine Schublade hakt leicht
    yf = y0 - 0.016; n_ = 0
    for c in range(ns):
        xa, xb = x0 + c * sb + 0.006, x0 + (c + 1) * sb - 0.006
        for s in range(nz):
            n_ += 1; n = f"schublade_{n_}"
            zb = H - 0.03 - s * zh - 0.002; za = zb - zh + 0.004
            dz = 0.004 if (n_ - 1) == schief else 0.0
            B.box(lack, xa, xb, yf, y0, za - dz, zb - dz, fase=0.003, name=n)
            # Griffmulde (Hohlgriff) unter Etikett, Alu-Griffleiste darueber
            gm = (xa + xb) / 2; gb = min(0.16, (xb - xa) * 0.55)
            gz = zb - min(0.07, zh * 0.35) - dz
            B.box(dunkel, gm - gb / 2, gm + gb / 2, yf - 0.0006, yf + 0.006, gz - 0.018, gz, fase=0.0, name=n)
            B.box(alu, gm - gb / 2 - 0.005, gm + gb / 2 + 0.005, yf - 0.016, yf, gz - 0.003, gz + 0.006, fase=0.002, name=n)
            # Etikettrahmen + Papier
            eb = min(0.10, (xb - xa) * 0.45); ez = gz + (0.012 if zh < 0.2 else 0.025)
            B.box(stahl, gm - eb / 2, gm + eb / 2, yf - 0.003, yf, ez, ez + 0.03, fase=0.001, name=n)
            t = etik[n_ - 1] if n_ - 1 < len(etik) else ""
            if t:
                mk = K.aufkleber_mat(f"{name[9:]}_{n_}", t, (198, 186, 150), (35, 32, 28))
                o = B.box(mk, gm - eb / 2 + 0.004, gm + eb / 2 - 0.004, yf - 0.0036, yf - 0.003, ez + 0.004, ez + 0.026, fase=0.0, name=n); K.flaeche_uv(o, 0, 2)
            else:
                B.box(papier, gm - eb / 2 + 0.004, gm + eb / 2 - 0.004, yf - 0.0036, yf - 0.003, ez + 0.004, ez + 0.026, fase=0.0, name=n)
            # Schubladenkasten + Inhalt (Haengemappen bzw. Kleinteilboxen)
            ka, kb, kt = xa + 0.012, xb - 0.012, y1 - w - 0.02; kz0, kz1 = za + 0.01, zb - 0.02
            for (a, b, c_, d, e, f) in ((ka, kb, y0, kt, kz0, kz0 + 0.003), (ka, ka + 0.003, y0, kt, kz0, kz1), (kb - 0.003, kb, y0, kt, kz0, kz1),
                                        (ka, kb, kt - 0.003, kt, kz0, kz1)):
                B.box(lack, a, b, c_, d, e - dz, f - dz, fase=0.0, name=n)
            if zh > 0.2:
                for m in range(r.randint(6, 14)):
                    yy = y0 + 0.04 + m * (D - 0.12) / 14
                    B.box(pappe, ka + 0.01, kb - 0.01, yy, yy + 0.004, kz0 + 0.02 - dz, kz1 - 0.01 - dz - r.uniform(0, 0.04), fase=0.0, name=n)
            else:
                for m in range(3):
                    yy = y0 + 0.03 + m * (D - 0.08) / 3
                    B.box(stahl, ka + 0.01, kb - 0.01, yy, yy + 0.002, kz0, kz0 + (kz1 - kz0) * 0.7, fase=0.0, name=n)   # Trennbleche
    if schaden:   # Pruefstelle 18.12.: echte Dellen in den Schubladenfronten (Lichtkante), Quelle fuer verwittert/beschaedigt
        import p58_dellen as DL
        DL.eindruecken(B.obs, DL.felder_wuerfeln(name, schaden, x0, x1, zs + 0.06, H - 0.06), schaden, yf, (y0 - yf) + 0.003, 0.03,
                       nur=lambda n: n.startswith("schublade_"))
        name = name + f"_bauschaden{schaden - 1}"
    # Zusammenfuehren, Clips, Kollision
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    teile = WB.BW.knoten_bilden(B.obs, name, root, fest_name=name + "_korpus")
    WB.BW.animieren(teile, name)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * W, v.co.y * (D + 0.02) - 0.01, (v.co.z + 0.5) * H))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(WB.AUS, name + ".glb"); WB.BW.export_gltf(p, export_image_format="AUTO")
    masse = [round(W, 3), round(H + 0.004, 3), round(D + 0.03, 3)]
    print("FERTIG", name, masse)
    return {name: {"pfad": p, "masse_m": masse, "zustand": "heil", "textur_quelle": "cc0:rusty_metal_02 (Poly Haven, Lack ueber p32)"}}


if __name__ == "__main__":
    opt = dict(a.split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if "=" in a)
    erg = {}
    for i, v in enumerate(VARIANTEN):
        if opt.get("nur") and opt["nur"] != v[0]: continue
        erg.update(schrank(*v, seed=540 + i))
        for sch in (1, 2):   # Quellen fuer verwittert (_bauschaden0) und beschaedigt/zerstoert (_bauschaden1)
            schrank(*v, seed=540 + i, schaden=sch)
    json.dump(erg, open(os.path.join(WB.AUS, "akten_ergebnis.json"), "w"), indent=1)
