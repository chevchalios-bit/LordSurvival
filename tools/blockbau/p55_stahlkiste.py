"""P55 (Block-Bauer 3): Stahl- und Transportkisten mit Klappdeckel (BlenderKit-Zuteilung 17.12. Nr 87/88 Scan Abandoned iron box nur als
Formvorlage; Eigenbau). Werkstatt, Lager, Militaer/Einsatz. Container (Lord 16.12. 11:36): Deckel = Knoten tuer_1 (liegend -> p36 klappt
ihn um die hintere Laengskante hoch), Ruhelage zu.
Vorbild echte Stahlblechkisten/Transportkisten: gekanteter Kasten mit umlaufender Sicke, Deckel mit Stuelprand und Gummidichtung,
Klappgriffe seitlich, Spannverschluesse vorn, Ueberwurf fuer Vorhaengeschloss, Eckschutzkappen, Stapelfuesse.
Charakter (Lord 18:35/20:08): Schablonenschrift, Kreidezahl, Delle, Gebrauchsspuren per p30. Militaerkiste in MILITAER-Oliv.
Raster liegend B x T. Aufruf: python p55_stahlkiste.py -- <aus> <texordner> [nur=<id>]"""
import bpy, bmesh, os, sys, json, random
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB
import p44_kfz_werkbank as K

# id, Breite, Tiefe, Hoehe, Farbe, Spannverschluesse, Aufschrift
VARIANTEN = [
    ("ls_block_stahlkiste_klein_1x1", 0.70, 0.37, 0.42, "kiste_rotbraun", 2, "WERKZ. 3"),
    ("ls_block_stahlkiste_gross_1x1", 0.95, 0.60, 0.62, "anthrazit", 2, "LAGER B"),
    ("ls_block_stahlkiste_lang_2x1", 1.80, 0.60, 0.55, "taubenblau", 3, "KETTEN / SEILE"),
    ("ls_block_transportkiste_militaer_1x1", 0.92, 0.52, 0.46, "militaer_oliv", 2, "MUN. 7,62"),
    ("ls_block_transportkiste_feuerwehr_1x1", 0.92, 0.52, 0.46, "kiste_feuerrot", 2, "FW RABENMARK"),
]


def kiste(name, W, D, H, farbe, nv, text, seed, schaden=0):
    WB.RAL["kiste_rotbraun"] = (0.30, 0.11, 0.08); WB.RAL["kiste_feuerrot"] = (0.48, 0.10, 0.07)
    WB.RAL.setdefault("taubenblau", (0.22, 0.32, 0.43)); WB.RAL["militaer_oliv"] = (0.23, 0.22, 0.11)   # BB2-Regel: MILITAER_OLIV (84,78,40) x dunkel 0,7
    r = random.Random(seed)
    WB.reset(); B = WB.Bau(name)
    lack = WB.mat_lack(farbe); dunkel = WB.mat_einfach("innen_dunkel", (0.05, 0.05, 0.055), 0.8, 0.0)
    stahl = WB.mat_einfach("stahl_verzinkt_beschlag", (0.48, 0.49, 0.50), 0.4, 1.0)
    gummi = WB.mat_einfach("gummi_schwarz", (0.025, 0.025, 0.025), 0.75, 0.0)
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    zf = 0.02; w = 0.010; hd = 0.09 if H > 0.5 else 0.07; zk = H - hd     # Fuss, Wand, Deckelhoehe, Kastenoberkante
    # Kasten (oben offen) mit Sicken und Stapelfuessen
    for (a, b, c, d) in ((x0, x0 + w, y0, y1), (x1 - w, x1, y0, y1), (x0, x1, y0, y0 + w), (x0, x1, y1 - w, y1)):
        B.box(lack, a, b, c, d, zf, zk, fase=0.003)
    B.box(lack, x0, x1, y0, y1, zf, zf + w, fase=0.003)
    B.box(dunkel, x0 + w, x1 - w, y0 + w, y1 - w, zf + w, zf + w + 0.002, fase=0.0)
    for zz in (zf + (zk - zf) * 0.33, zf + (zk - zf) * 0.66):                                  # umlaufende Sicken
        B.box(lack, x0 - 0.006, x1 + 0.006, y0 - 0.006, y1 + 0.006, zz - 0.008, zz + 0.008, fase=0.004)
    for sx in (x0 + 0.05, x1 - 0.05):
        for sy in (y0 + 0.05, y1 - 0.05):
            B.box(gummi, sx - 0.035, sx + 0.035, sy - 0.035, sy + 0.035, 0.0, zf, fase=0.004)
    for sx in (x0, x1):                                                                         # Eckschutzkappen unten
        for sy in (y0, y1):
            dx = 0.03 if sx < 0 else -0.03; dy = 0.03 if sy < 0 else -0.03
            B.box(stahl, min(sx - 0.004 * (1 if sx < 0 else -1), sx + dx), max(sx - 0.004 * (1 if sx < 0 else -1), sx + dx),
                  min(sy - 0.004 * (1 if sy < 0 else -1), sy + dy), max(sy - 0.004 * (1 if sy < 0 else -1), sy + dy), zf, zf + 0.06, fase=0.003)
    # Klappgriffe seitlich (Buegel + Halter)
    for sx, s in ((x0, -1), (x1, 1)):
        gz = zk - 0.10
        for hy in (-0.06, 0.06):
            B.box(stahl, sx + s * 0.0 - (0.012 if s > 0 else 0), sx + (0.012 if s > 0 else 0), hy - 0.012, hy + 0.012, gz - 0.015, gz + 0.015, fase=0.002)
        B.box(stahl, sx + (0.010 if s > 0 else -0.022), sx + (0.022 if s > 0 else -0.010), -0.07, 0.07, gz - 0.06, gz - 0.048, fase=0.004)
    # Deckel (tuer_1) mit Stuelprand, Dichtung, Verstaerkungssicken
    n = "tuer_1"
    B.box(lack, x0 - 0.008, x1 + 0.008, y0 - 0.008, y1 + 0.008, H - 0.012, H, fase=0.004, name=n)
    for (a, b, c, d) in ((x0 - 0.008, x0, y0 - 0.008, y1 + 0.008), (x1, x1 + 0.008, y0 - 0.008, y1 + 0.008),
                         (x0 - 0.008, x1 + 0.008, y0 - 0.008, y0), (x0 - 0.008, x1 + 0.008, y1, y1 + 0.008)):
        B.box(lack, a, b, c, d, zk - 0.004, H, fase=0.002, name=n)
    B.box(gummi, x0 + 0.004, x1 - 0.004, y0 + 0.004, y1 - 0.004, zk + 0.004, zk + 0.012, fase=0.0, name=n)
    for k in range(1, 4 if W > 1.2 else 3):
        xx = x0 + k * W / (4 if W > 1.2 else 3)
        B.box(lack, xx - 0.02, xx + 0.02, y0 + 0.03, y1 - 0.03, H, H + 0.006, fase=0.004, name=n)
    # Spannverschluesse vorn (Unterteil am Kasten, Haken am Deckel) + Ueberwurf
    for k in range(nv):
        vx = x0 + (k + 1) * W / (nv + 1)
        B.box(stahl, vx - 0.03, vx + 0.03, y0 - 0.020, y0 - 0.002, zk - 0.07, zk - 0.012, fase=0.004)
        B.box(stahl, vx - 0.022, vx + 0.022, y0 - 0.030, y0 - 0.020, zk - 0.05, zk + 0.005, fase=0.003)
        B.box(stahl, vx - 0.018, vx + 0.018, y0 - 0.020, y0 - 0.008, zk + 0.004, zk + 0.03, fase=0.003, name=n)
    B.box(stahl, -0.02, 0.02, y0 - 0.026, y0 - 0.008, zk - 0.03, zk + 0.035, fase=0.003, name=n)       # Ueberwurf (Deckel)
    B.box(stahl, -0.012, 0.012, y0 - 0.034, y0 - 0.002, zk - 0.05, zk - 0.03, fase=0.003)              # Oese (Kasten)
    # Inhalt angedeutet (Lumpen/Kleinteile) - sichtbar bei offenem Deckel
    B.box(WB.mat_einfach("stoff_putzlappen_rot", (0.30, 0.05, 0.04), 0.95, 0.0), x0 + 0.05, x0 + 0.20, y0 + 0.05, y0 + 0.17, zf + w, zf + w + 0.03, fase=0.006)
    # Schablonenschrift vorn + Kreidezahl Deckel
    if text:
        mk = K.aufkleber_mat(f"{name[9:]}_schrift", text, (40, 40, 42) if "militaer" not in farbe else (84, 79, 40), (190, 186, 170) if "militaer" not in farbe else (215, 210, 180))
        bw = min(W * 0.55, 0.5)
        o = B.box(mk, -bw / 2, bw / 2, y0 - 0.0012, y0 - 0.0004, zf + 0.08, zf + 0.08 + bw / 4, fase=0.0); K.flaeche_uv(o, 0, 2)
    kr = K.aufkleber_mat(f"{name[9:]}_kreide", str(r.randint(2, 48)), (62, 62, 60), (200, 200, 190))
    o = B.box(kr, x1 - 0.20, x1 - 0.08, -0.04, 0.02, H + 0.0004, H + 0.0012, fase=0.0, name=n); K.flaeche_uv(o, 0, 1)
    if schaden:   # Pruefstelle 18.12.: echte Dellen in der Vorderwand (Lichtkante), Quelle fuer verwittert/beschaedigt
        import p58_dellen as DL
        DL.eindruecken(B.obs, DL.felder_wuerfeln(name, schaden, x0, x1, zf + 0.04, zk - 0.04), schaden, y0, 0.012, 0.035, nur=lambda n: not n.startswith("tuer_"))
        name = name + f"_bauschaden{schaden - 1}"
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    teile = WB.BW.knoten_bilden(B.obs, name, root, fest_name=name + "_korpus")
    WB.BW.animieren(teile, name)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * W, v.co.y * D, (v.co.z + 0.5) * H))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(WB.AUS, name + ".glb"); WB.BW.export_gltf(p, export_image_format="AUTO")
    masse = [round(W + 0.05, 3), round(H + 0.006, 3), round(D + 0.07, 3)]
    print("FERTIG", name, masse)
    return {name: {"pfad": p, "masse_m": masse, "zustand": "heil", "textur_quelle": "cc0:rusty_metal_02 (Poly Haven, Lack ueber p32)"}}


if __name__ == "__main__":
    opt = dict(a.split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if "=" in a)
    erg = {}
    for i, v in enumerate(VARIANTEN):
        if opt.get("nur") and opt["nur"] != v[0]: continue
        erg.update(kiste(*v, seed=550 + i))
        for sch in (1, 2):   # Quellen fuer verwittert (_bauschaden0) und beschaedigt/zerstoert (_bauschaden1)
            kiste(*v, seed=550 + i, schaden=sch)
    json.dump(erg, open(os.path.join(WB.AUS, "kiste_ergebnis.json"), "w"), indent=1)
