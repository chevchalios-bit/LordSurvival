"""P53 (Block-Bauer 3): Spinde und Blechschraenke (BlenderKit-Zuteilung 17.12. Nr 80 Rust Cabinet, 71 Old Tin Cabinet, 55 Iron cabinet
nur als Formvorlage; Eigenbau, Lord 15.12.: eigene Bloecke vor Fremdmodell). Container (Lord 16.12. 11:36): jede Tuer = Knoten tuer_n
mit Clips open/close (p36), Ruhelage zu.
Vorbild echte Stahlblech-Spinde (Umkleide/Werkstatt): Korpus 0,8-1 mm Blech, gekantete Tueren mit Lueftungsschlitzen oben/unten,
Drehriegel mit Vorhaengeschloss-Lasche, Namensschild-Rahmen, 3 Baender je Tuer, Sockel 10 cm, innen Hutboden + Kleiderstange;
Werkstattschrank mit 4 Fachboeden; niedriger Blechschrank (Tin Cabinet) mit zwei Fluegeln und Drehgriff.
Charakter (Lord 18:35/20:08): Aufkleber, Kreide-/Edding-Namen, verbogene Tuerkante, Delle, Gebrauchsspuren per p30 (heil_stufe werkstatt).
Raster: B x H (Tiefe <= 1), Spind 1x2, niedriger Schrank 1x1.
Aufruf: python p53_spind.py -- <aus> <texordner> [nur=<id>]"""
import bpy, bmesh, os, sys, json, math, random
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB
import p44_kfz_werkbank as K

# id, Breite, Tiefe, Hoehe, Tueren, Farbe, Innen (kleid|faecher), Lueftung, Aufkleber
VARIANTEN = [
    ("ls_block_spind_einzel_1x2", 0.50, 0.50, 1.80, 1, "spind_graublau", "kleid", True, "47"),
    ("ls_block_spind_doppel_1x2", 0.82, 0.50, 1.80, 2, "gruen_verblasst", "kleid", True, "12 | 13"),
    ("ls_block_spind_dreifach_1x2", 0.93, 0.50, 1.80, 3, "spind_taubenblau", "kleid", True, "BRANDT|KOWALSKI|"),
    ("ls_block_werkstattschrank_1x2", 0.95, 0.50, 1.90, 2, "anthrazit", "faecher", False, "NUR WERKZEUG"),
    ("ls_block_blechschrank_niedrig_1x1", 0.80, 0.40, 0.72, 2, "spind_creme", "faecher", False, ""),
]


def spind(name, W, D, H, nt, farbe, innen, lueft, text, seed, schaden=0):
    WB.RAL["spind_graublau"] = (0.36, 0.39, 0.41); WB.RAL["spind_creme"] = (0.56, 0.52, 0.41)
    WB.RAL["gruen_verblasst"] = (0.30, 0.36, 0.31); WB.RAL["spind_taubenblau"] = (0.33, 0.38, 0.43)   # Pruefstelle 18.12.: gedeckte Farben
    r = random.Random(seed)
    WB.reset(); B = WB.Bau(name)
    lack = WB.mat_lack(farbe); dunkel = WB.mat_einfach("innen_dunkel", (0.05, 0.05, 0.055), 0.8, 0.0)
    innen_m = WB.mat_einfach("innen_lack_grau", (0.30, 0.30, 0.29), 0.7, 0.0)   # BB1 1812b: Innenraum im Spiel tiefschwarz -> helle Rueckwand
    stahl = WB.mat_einfach("stahl_verzinkt_beschlag", (0.48, 0.49, 0.50), 0.4, 1.0)
    schwarz = WB.mat_einfach("kunststoff_griff_schwarz", (0.03, 0.03, 0.03), 0.55, 0.0)
    messing = WB.mat_einfach("messing_schloss", (0.55, 0.42, 0.18), 0.35, 1.0)
    papier = WB.mat_einfach("papier_namensschild", (0.62, 0.58, 0.48), 0.9, 0.0)
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    zs = 0.10 if H > 1.0 else 0.05; w = 0.012
    # Korpus (hohl, Front offen), Sockel zurueckgesetzt, Dachkante
    for (a, b, c, d, e, f) in ((x0, x0 + w, y0, y1, zs, H), (x1 - w, x1, y0, y1, zs, H), (x0, x1, y0, y1, zs, zs + w),
                               (x0, x1, y0, y1, H - w, H), (x0, x1, y1 - w, y1, zs, H)):
        B.box(lack, a, b, c, d, e, f, fase=0.003)
    B.box(innen_m, x0 + w, x1 - w, y1 - w - 0.002, y1 - w, zs + w, H - w, fase=0.0)
    B.box(lack, x0 + 0.02, x1 - 0.02, y0 + 0.04, y1 - 0.02, 0.0, zs, fase=0.003)                      # Sockel
    for k in range(1, nt):                                                                         # Mittelstege
        xm = x0 + k * W / nt
        B.box(lack, xm - 0.008, xm + 0.008, y0, y1 - w, zs, H - w, fase=0.002)
    # Innen
    tb = W / nt
    for k in range(nt):
        xa, xb = x0 + k * tb + 0.012, x0 + (k + 1) * tb - 0.012
        if innen == "kleid":
            zh = H - 0.30
            B.box(lack, xa, xb, y0 + 0.03, y1 - w, zh, zh + 0.012, fase=0.001)                   # Hutboden
            st = B.box(stahl, xa + 0.005, xb - 0.005, -0.006, 0.006, zh - 0.07, zh - 0.058, fase=0.002)   # Kleiderstange
            for hx in (xa + 0.05, (xa + xb) / 2, xb - 0.05):                                       # Haken
                B.box(stahl, hx - 0.004, hx + 0.004, -0.03, 0.0, zh - 0.09, zh - 0.06, fase=0.001)
        else:
            nf = 4 if H > 1.0 else 1
            for f_ in range(1, nf + 1):
                zf = zs + f_ * (H - zs) / (nf + 1)
                B.box(lack, xa, xb, y0 + 0.03, y1 - w, zf, zf + 0.012, fase=0.001)
                B.box(lack, xa, xb, y0 + 0.03, y0 + 0.045, zf - 0.02, zf + 0.012, fase=0.001)       # Abkantung vorn
    # Tueren (Knoten tuer_n), Griff/Riegel auf der Oeffnungsseite, Baender auf der Gegenseite
    yf = y0 - 0.018
    for k in range(nt):
        n = f"tuer_{k + 1}"; xa, xb = x0 + k * tb + 0.004, x0 + (k + 1) * tb - 0.004
        rechts_auf = (k % 2 == 0) if nt != 3 else True         # Doppeltuer: links Band links, rechts Band rechts
        if nt == 2: rechts_auf = k == 0
        za, zb = zs + 0.004, H - 0.006
        B.box(lack, xa, xb, yf, y0, za, zb, fase=0.003, name=n)
        # Kantung innen (Tuerrahmen 2 cm), sichtbar bei offener Tuer
        for (a, b, c, d) in ((xa, xb, za, za + 0.02), (xa, xb, zb - 0.02, zb), (xa, xa + 0.02, za, zb), (xb - 0.02, xb, za, zb)):
            B.box(lack, a, b, y0, y0 + 0.02, c, d, fase=0.001, name=n)
        if lueft:   # Lueftungsschlitze: dunkle Schlitze + vorstehende Kiemenlippe
            for zz0 in (zb - 0.22, za + 0.08):
                for s in range(6):
                    zz = zz0 + s * 0.022
                    B.box(dunkel, xa + 0.05, xb - 0.05, yf - 0.0006, yf + 0.002, zz, zz + 0.008, fase=0.0, name=n)
                    B.box(lack, xa + 0.05, xb - 0.05, yf - 0.006, yf, zz + 0.008, zz + 0.011, fase=0.0008, name=n)
        # Pragung (Versteifungssicke) in der Tuermitte
        B.box(lack, xa + 0.04, xb - 0.04, yf - 0.003, yf, (za + zb) / 2 - 0.10, (za + zb) / 2 + 0.10, fase=0.003, name=n)
        gx = xb - 0.045 if rechts_auf else xa + 0.045
        bx = xa - 0.004 if rechts_auf else xb + 0.004
        gz = (za + zb) / 2 + (0.15 if H > 1 else 0.0)
        # Drehriegel mit Vorhaengeschloss-Lasche (steht am weitesten vor -> Anschlag gegenueber, p36)
        B.box(schwarz, gx - 0.012, gx + 0.012, yf - 0.040, yf, gz - 0.035, gz + 0.035, fase=0.004, name=n)
        B.box(schwarz, gx - 0.009, gx + 0.009, yf - 0.048, yf - 0.040, gz - 0.06, gz + 0.012, fase=0.003, name=n)
        B.box(stahl, gx - 0.006 if rechts_auf else gx - 0.035, gx + 0.035 if rechts_auf else gx + 0.006, yf - 0.012, yf, gz - 0.09, gz - 0.075, fase=0.001, name=n)
        if r.random() < 0.5:   # Vorhaengeschloss haengt an manchen Tueren
            B.box(messing, gx - 0.016, gx + 0.016, yf - 0.03, yf - 0.012, gz - 0.13, gz - 0.095, fase=0.004, name=n)
            B.box(stahl, gx - 0.010, gx + 0.010, yf - 0.024, yf - 0.018, gz - 0.095, gz - 0.072, fase=0.002, name=n)
        # Namensschild-Rahmen mit Papier
        if H > 1.0:
            B.box(stahl, (xa + xb) / 2 - 0.045, (xa + xb) / 2 + 0.045, yf - 0.004, yf, zb - 0.30, zb - 0.26, fase=0.001, name=n)
            if not (schaden == 2 and k == 0):   # beschaedigt: Schild der ersten Tuer abgerissen, nur Rahmen bleibt
                # Pruefstelle 18.12.: Papier vergilbt, je Tuer anders (Name, Nummer, leer, Kritzel)
                pt = r.choice(("", "M. S.", "Nr. 4", "frei!", "Jansen", "X", "B-7"))
                pb = r.choice(((196, 178, 128), (178, 160, 112), (205, 192, 150), (160, 146, 110)))
                pm = K.aufkleber_mat(f"{name[9:]}_schild{k}", pt, pb, (58, 48, 40)) if pt else WB.mat_einfach(f"papier_vergilbt_{pb[0]}", tuple((c / 255.0) ** 2.2 for c in pb), 0.9, 0.0)
                o = B.box(pm, (xa + xb) / 2 - 0.038, (xa + xb) / 2 + 0.038, yf - 0.0048, yf - 0.004, zb - 0.296, zb - 0.264, fase=0.0, name=n); K.flaeche_uv(o, 0, 2)
        # Baender (am Korpus fest, nicht an der Tuer)
        for bz in ((za + 0.12, (za + zb) / 2, zb - 0.12) if H > 1 else (za + 0.08, zb - 0.08)):
            B.box(stahl, bx - 0.006, bx + 0.006, yf - 0.006, y0, bz - 0.03, bz + 0.03, fase=0.002)
    # Charakter: Aufkleber / Edding-Namen
    if text:
        teile = text.split("|") if "|" in text else [text]
        for k, t in enumerate(teile[:nt]):
            if not t.strip(): continue
            xa, xb = x0 + k * tb + 0.004, x0 + (k + 1) * tb - 0.004; xm = (xa + xb) / 2
            mk = K.aufkleber_mat(f"{name[9:]}_{k}", t.strip(), (176, 164, 128) if H > 1 else (190, 60, 40), (30, 28, 24))
            zz = H - 0.37 if H > 1 and len(teile) > 1 else (H * 0.62 if H > 1 else H * 0.6)
            o = B.box(mk, xm - 0.06, xm + 0.06, yf - 0.0052, yf - 0.0046, zz, zz + 0.05, fase=0.0, name=f"tuer_{k + 1}"); K.flaeche_uv(o, 0, 2)
    if schaden:   # Pruefstelle 18.12.: Stufen klar trennen -> echte Dellen im Tuerblech (Quelle fuer verwittert/beschaedigt)
        rs = random.Random(name + str(schaden)); felder = []
        for k in range(nt):
            xa, xb = x0 + k * tb + 0.004, x0 + (k + 1) * tb - 0.004
            for _ in range(1 if schaden == 1 else 2):
                if schaden == 1 and rs.random() < 0.4: continue
                felder.append((k, rs.uniform(xa + 0.08, xb - 0.08), rs.uniform(zs + 0.15, H * (0.55 if schaden == 1 else 0.8)),
                               0.02 if schaden == 1 else rs.uniform(0.038, 0.05), rs.uniform(0.07, 0.10), rs.uniform(0.09, 0.14)))
        def tief(k, x, z):
            t = 0.0
            for (kk, cx, cz, dd, sx, sz) in felder:
                if kk != k: continue
                g = math.exp(-((x - cx) / sx) ** 2 - ((z - cz) / sz) ** 2); t += dd * g
                if schaden >= 2: t += 0.010 * math.exp(-((z - cz - 0.4 * (x - cx)) / 0.012) ** 2) * math.exp(-((x - cx) / (2.2 * sx)) ** 2)   # Knick
            return min(t, 0.05)   # Mitte darf tiefer (dahinter Innenraum), Rand bleibt flach
        for o in list(B.obs):
            nm_ = o.name.split(".")[0]
            if not nm_.startswith("tuer_"): continue
            k = int(nm_.split("_")[1]) - 1
            bm = bmesh.new(); bm.from_mesh(o.data); mw = o.matrix_world
            dims = o.dimensions
            lange = [e for e in bm.edges if e.calc_length() > 0.04]   # alle Tuerteile unterteilen (Sicke, Kiemen folgen der Delle statt zu schweben)
            if lange: bmesh.ops.subdivide_edges(bm, edges=lange, cuts=14 if (dims.x > 0.2 and dims.z > 0.4) else 10, use_grid_fill=True)
            for v in bm.verts:
                w_ = mw @ v.co
                if w_.y < y0 + 0.021: v.co.y += tief(k, w_.x, w_.z)
            bm.to_mesh(o.data); bm.free(); o.data.update()
            for pl in o.data.polygons: pl.use_smooth = pl.normal.y < -0.5   # Tuerblatt glatt schattiert (Lichtkante der Delle)
            if schaden == 2 and k == 0:   # Tuer verzogen: obere Ecke auf der Oeffnungsseite steht 14 mm vor (Spalt mit Schatten)
                xa_, xb_ = x0 + 0.004, x0 + tb - 0.004; auf_r = True if nt != 2 else True
                for v in o.data.vertices:
                    w_ = mw @ v.co; fx = (w_.x - xa_) / (xb_ - xa_); fz = max(0.0, (w_.z - zs) / (H - zs))
                    v.co.y -= 0.014 * fz * fz * max(0.0, fx)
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
    masse = [round(W, 3), round(H, 3), round(D + 0.05, 3)]
    print("FERTIG", name, masse)
    return {name: {"pfad": p, "masse_m": masse, "zustand": "heil", "textur_quelle": "cc0:rusty_metal_02 (Poly Haven, Lack ueber p32)"}}


if __name__ == "__main__":
    opt = dict(a.split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if "=" in a)
    erg = {}
    for i, v in enumerate(VARIANTEN):
        if opt.get("nur") and opt["nur"] != v[0]: continue
        erg.update(spind(*v, seed=530 + i))
        for sch in (1, 2):   # Quellen fuer verwittert (_bauschaden0) und beschaedigt (_bauschaden1)
            spind(*v, seed=530 + i, schaden=sch)
    json.dump(erg, open(os.path.join(WB.AUS, "spind_ergebnis.json"), "w"), indent=1)
