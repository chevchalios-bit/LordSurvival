"""P51 (Block-Bauer 3): Reifen-Wuchtmaschine 1x1 (Plan 22 RB-03 / Rudis Werkstatt WSx-05, Prio A).
Vorbild echte PKW-Wuchtmaschinen: Schrankgehaeuse mit Gewichteablage oben (Faecher mit Klebe-/Schlaggewichten), Anzeige-/
Bedienpult hinten oben (Variante alt: zwei Zeigerinstrumente), Messwelle links mit Gewindeschaft und Schnellspannmutter,
Zentrierkegel auf Haltebolzen an der Seitenwand, Radschutzhaube (Halbschale an der Rueckseite angelenkt, unten = Messlauf,
oben = Rad wechseln), Abstands-Messarm, Bremspedal. Charakter (Lord 20:08): Gewichte unordentlich im Fach, Gewichtezange,
Aufkleber "RABENMARK RM-W3", Kreidezahlen, Gebrauchsspuren per p30, Rad auf der Welle (Var. 1).
Masse 0,98 x 1,40 x 0,98 m (1x1, 2 Zellen hoch). Station werkbank/spezial auswuchten, Strom 400 W.
Quellen: Reifen Poly Haven old_tyre (CC0), Felge = p48-Eigenbau, Rest Eigenbau (p32-Baukasten).
Aufruf: python p51_wuchtmaschine.py -- <aus> <texordner>"""
import bpy, bmesh, os, sys, json, math
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB
import p44_kfz_werkbank as K
from p48_reifenregal import stab, felge
from p50_montiermaschine import zyl, fleck

WB.RAL.setdefault("verkehrsgelb", (0.93, 0.68, 0.10))
B_, T_, H_ = 0.98, 0.98, 1.40

# name, Lackfarbe, Haube (unten|oben), Rad auf der Welle, Pult (digital|analog)
VARIANTEN = [
    ("ls_block_wuchtmaschine_1x2", "maschinengrau", "unten", True, "digital"),
    ("ls_block_wuchtmaschine_blau_1x2", "taubenblau", "oben", False, "digital"),
    ("ls_block_wuchtmaschine_rot_1x2", "werkstattrot", "oben", False, "digital"),
    ("ls_block_wuchtmaschine_gruen_alt_1x2", "gruen_verblasst", "oben", False, "analog"),
    ("ls_block_wuchtmaschine_gelb_1x2", "werkstattgelb", "unten", False, "digital"),
]


def zifferblatt_mat(k, r):
    """Vergilbtes Zifferblatt mit Skala, Ziffern, Zeiger, Staub und Glasreflex (eigene Grafik, nicht heller als Typenschild-Weiss)."""
    from PIL import Image, ImageDraw, ImageFont, ImageFilter
    nm = f"zifferblatt_{k}"; m = bpy.data.materials.get(nm)
    if m: return m
    S = 512; im = Image.new("RGB", (S, S), (30, 30, 30)); d = ImageDraw.Draw(im); c = S / 2
    d.ellipse((6, 6, S - 6, S - 6), fill=(188, 178, 142))
    f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 34); fk = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 26)
    a0, a1 = math.radians(225), math.radians(-45)
    for i in range(51):
        a = a0 + (a1 - a0) * i / 50; lg = 34 if i % 10 == 0 else (22 if i % 5 == 0 else 12)
        r0, r1 = 200, 200 - lg
        d.line((c + r0 * math.cos(a), c - r0 * math.sin(a), c + r1 * math.cos(a), c - r1 * math.sin(a)), fill=(28, 26, 22), width=5 if i % 10 == 0 else 3)
        if i % 10 == 0:
            t = str(i * 2); tw = d.textlength(t, font=f)
            d.text((c + 135 * math.cos(a) - tw / 2, c - 135 * math.sin(a) - 18), t, fill=(30, 28, 24), font=f)
    d.arc((c - 186, c - 186, c + 186, c + 186), 4, 45, fill=(150, 40, 30), width=10)   # roter Bereich 85-100 (PIL: Grad im Uhrzeigersinn ab 3 Uhr)
    t = "g" if k == 0 else "UNWUCHT"; tw = d.textlength(t, font=fk); d.text((c - tw / 2, c + 70), t, fill=(40, 38, 32), font=fk)
    az = a0 + (a1 - a0) * (0.18 + 0.5 * r.random())
    d.line((c - 30 * math.cos(az), c + 30 * math.sin(az), c + 175 * math.cos(az), c - 175 * math.sin(az)), fill=(20, 18, 16), width=7)
    d.ellipse((c - 16, c - 16, c + 16, c + 16), fill=(25, 23, 20))
    st = Image.new("L", (S, S), 0); sd = ImageDraw.Draw(st)
    for _ in range(26):   # Staub am Rand / Glas
        x, y = r.randrange(S), r.randrange(S); rr = r.randint(20, 70); sd.ellipse((x - rr, y - rr, x + rr, y + rr), fill=r.randint(20, 55))
    st = st.filter(ImageFilter.GaussianBlur(18)); im = Image.composite(Image.new("RGB", (S, S), (120, 108, 82)), im, st)
    gl = Image.new("L", (S, S), 0); gd = ImageDraw.Draw(gl); gd.ellipse((90, 60, 330, 190), fill=38); gl = gl.filter(ImageFilter.GaussianBlur(25))
    im = Image.composite(Image.new("RGB", (S, S), (205, 200, 185)), im, gl)   # Glasreflex, gedaempft
    rand = Image.new("L", (S, S), 0); ImageDraw.Draw(rand).ellipse((6, 6, S - 6, S - 6), outline=170, width=26); rand = rand.filter(ImageFilter.GaussianBlur(10))
    im = Image.composite(Image.new("RGB", (S, S), (70, 62, 46)), im, rand)   # Schmutzrand innen am Ring
    p = os.path.join(WB.AUS, nm + ".png"); im.save(p)
    m = bpy.data.materials.new(nm); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p); m.node_tree.links.new(t.outputs[0], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.22
    return m


def drehen(B, ab, M):
    """Teile ab Index ab mit Matrix M (Welt) bewegen und Transformation anwenden."""
    neu = B.obs[ab:]
    for o in neu: o.matrix_world = M @ o.matrix_world
    bpy.ops.object.select_all(action="DESELECT")
    for o in neu: o.select_set(True)
    bpy.context.view_layer.objects.active = neu[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def maschine(name, farbe, haube, rad, pult, seed, schaden=0):
    WB.RAL["werkstattrot"] = (0.52, 0.137, 0.118)
    # gleiche gealterte Toene wie p50 (Pruefstelle 16./17.12.: Normfarben zu satt/frisch)
    WB.RAL.setdefault("taubenblau", (0.22, 0.32, 0.43)); WB.RAL["werkstattgelb"] = (0.58, 0.45, 0.16)   # Pruefstelle 17.12.: Richtung Ocker gedaempft
    WB.RAL["maschinengrau"] = (0.40, 0.40, 0.385); WB.RAL.setdefault("gruen_verblasst", (0.27, 0.36, 0.28))
    import random
    r = random.Random(seed)
    WB.reset(); B = WB.Bau(name)
    lack = WB.mat_lack(farbe); dunkel = WB.mat_lack("anthrazit")
    stahl = WB.mat_einfach("stahl_blank_geoelt", (0.50, 0.50, 0.52), 0.32, 1.0)
    chrom = WB.mat_einfach("stahl_verchromt_welle", (0.34, 0.34, 0.36), 0.52, 1.0)   # dunkles, leicht mattes Chrom (Pruefstelle v5: Welle wirkte weiss gestrichelt)
    gewinde = WB.mat_einfach("stahl_gewinde_dunkel", (0.22, 0.22, 0.23), 0.45, 1.0)
    gummi = WB.mat_einfach("gummi_schwarz", (0.025, 0.025, 0.025), 0.75, 0.0)
    haube_m = WB.mat_einfach("kunststoff_haube_grau", (0.20, 0.21, 0.22), 0.72, 0.0)   # matter, damit Staub/Abrieb sichtbar werden
    zink = WB.mat_einfach("stahl_wuchtgewicht_zink", (0.58, 0.58, 0.60), 0.45, 1.0)
    blei = WB.mat_einfach("stahl_wuchtgewicht_blei", (0.33, 0.33, 0.35), 0.55, 1.0)
    glas = WB.mat_einfach("kunststoff_anzeige_dunkel", (0.03, 0.04, 0.04), 0.12, 0.0)
    kreide = WB.mat_einfach("kunststoff_kreide_weiss", (0.82, 0.82, 0.78), 0.9, 0.0)

    # --- Gehaeuse rechts, Gewichteablage oben, Fuesse, Bremspedal ---
    x0, x1, y0, y1 = -0.06, 0.40, -0.30, 0.30
    B.box(lack, x0, x1, y0, y1, 0.04, 0.86, fase=0.03)   # Pruefstelle v4: Korpus mit gerundeten Kanten
    for k in range(7):   # Lueftungsschlitze rechte Seitenwand unten
        B.box(dunkel, x1 - 0.002, x1 + 0.001, y0 + 0.10 + k * 0.05, y0 + 0.13 + k * 0.05, 0.14, 0.26, fase=0.002)
    B.box(dunkel, x0 - 0.01, x1 + 0.01, y0 - 0.01, y1 + 0.01, 0.86, 0.88, fase=0.006)
    for sx in (x0 + 0.05, x1 - 0.05):
        for sy in (y0 + 0.05, y1 - 0.05):
            B.box(gummi, sx - 0.03, sx + 0.03, sy - 0.03, sy + 0.03, 0.0, 0.04, fase=0.004)
    # Faecher: Boden + Stege, darin Gewichte unordentlich
    B.box(dunkel, x0 + 0.02, x1 - 0.02, y0 + 0.02, y1 - 0.22, 0.88, 0.895, fase=0.002)
    nx = 6
    for k in range(nx + 1):
        xx = x0 + 0.02 + k * (x1 - x0 - 0.04) / nx
        B.box(dunkel, xx - 0.003, xx + 0.003, y0 + 0.02, y1 - 0.22, 0.88, 0.93, fase=0.0)
    for yy in (y0 + 0.02, y0 + 0.17, y1 - 0.22):
        B.box(dunkel, x0 + 0.02, x1 - 0.02, yy - 0.003, yy + 0.003, 0.88, 0.93, fase=0.0)
    fw = (x1 - x0 - 0.04) / nx
    for k in range(nx):
        for reihe in range(2):
            for n in range(r.randint(1, 5)):
                cx = x0 + 0.02 + (k + 0.5) * fw + r.uniform(-0.015, 0.015)
                cy = y0 + 0.095 + reihe * 0.15 + r.uniform(-0.04, 0.04)
                m = zink if (k + reihe) % 3 else blei
                a = r.uniform(0, math.pi); M_ = Matrix.Translation((cx, cy, 0.895 + n * 0.004)) @ Matrix.Rotation(a, 4, "Z")
                if (k + n) % 2:   # Schlaggewicht mit Klemmbuegel (Pruefstelle v6)
                    l = r.choice((0.025, 0.035, 0.045))
                    o = B.box(m, -l / 2, l / 2, -0.006, 0.006, 0.0, 0.008, fase=0.002); o.data.transform(M_)
                    o = B.box(stahl, -0.004, 0.004, -0.009, 0.007, 0.006, 0.010, fase=0.0008); o.data.transform(M_)
                else:             # Klebegewichtsstreifen: Segmente auf duennem Traeger
                    seg = r.choice((3, 4, 6))
                    o = B.box(gummi, -seg * 0.0055, seg * 0.0055, -0.008, 0.008, 0.0, 0.0012, fase=0.0); o.data.transform(M_)
                    for q in range(seg):
                        o = B.box(zink, -seg * 0.0055 + q * 0.011 + 0.0006, -seg * 0.0055 + (q + 1) * 0.011 - 0.0006, -0.007, 0.007, 0.0012, 0.0052, fase=0.0008); o.data.transform(M_)
    # Gewichtezange quer auf der Ablage
    stab(B, stahl, (x0 + 0.08, y1 - 0.15, 0.89), (x0 + 0.30, y1 - 0.08, 0.895), 0.014)
    stab(B, gummi, (x0 + 0.20, y1 - 0.12, 0.893), (x0 + 0.30, y1 - 0.08, 0.897), 0.02)
    zyl(B, stahl, (x0 + 0.07, y1 - 0.155, 0.892), 0.018, 0.01, "Z", 12)
    # Schranktuer vorn mit schwarzem Buegelgriff (Echtfoto-Abgleich BB1 17.12.: wuchtmaschine_1/_2)
    tx0, tx1, tz0, tz1 = x0 + 0.05, x1 - 0.05, 0.14, 0.66
    for (a0, a1, b0, b1) in ((tx0, tx1, tz0, tz0 + 0.004), (tx0, tx1, tz1 - 0.004, tz1),
                             (tx0, tx0 + 0.004, tz0, tz1), (tx1 - 0.004, tx1, tz0, tz1)):
        B.box(dunkel, a0, a1, y0 - 0.0012, y0 + 0.002, b0, b1, fase=0.0)                      # Tuerfuge
    for bz in (tz0 + 0.07, tz1 - 0.07):
        B.box(dunkel, tx0 + 0.006, tx0 + 0.022, y0 - 0.008, y0, bz - 0.025, bz + 0.025, fase=0.002)   # Scharnier
    gx = tx1 - 0.05
    for gz in (tz1 - 0.17, tz1 - 0.05):
        B.box(gummi, gx - 0.008, gx + 0.008, y0 - 0.035, y0, gz - 0.008, gz + 0.008, fase=0.002)
    stab(B, gummi, (gx, y0 - 0.032, tz1 - 0.178), (gx, y0 - 0.032, tz1 - 0.042), 0.016)     # Buegelgriff
    # Bremspedal unten vorn
    B.box(stahl, 0.15, 0.25, y0 - 0.10, y0 + 0.02, 0.05, 0.065, fase=0.004)
    B.box(gummi, 0.14, 0.26, y0 - 0.12, y0 - 0.04, 0.06, 0.08, fase=0.006)
    # Aufkleber, Typenschild, Kreidezahl
    if schaden < 2:   # kleines Logo (Pruefstelle: kein Grossschild), bei Schaden halb abgezogen
        mk = K.aufkleber_mat(name[9:30] + "_logo", "RABENMARK", (176, 164, 128), (40, 36, 30))   # vergilbt statt weiss (Pruefstelle v5)
        o = B.box(mk, x1 - 0.06 - (0.09 if schaden == 0 else 0.05), x1 - 0.06, y0 - 0.0015, y0, 0.77, 0.79, fase=0.0); K.flaeche_uv(o, 0, 2)
    oel = WB.mat_einfach("matte_oelfleck", (0.012, 0.011, 0.010), 0.12, 0.0)
    fleck(B, oel, (0.15, y0 + 0.05), 0.13, 0.0015, seed + 1, (1.5, 0.8))
    for k in range(3 + 5 * schaden):   # heruntergefallene Gewichte am Boden
        o = B.box(zink if k % 2 else blei, -0.02, 0.02, -0.006, 0.006, 0.0, 0.007, fase=0.0015)
        o.data.transform(Matrix.Translation((x0 + 0.05 + r.random() * (x1 - x0 - 0.1), y0 - 0.06 + r.random() * 0.08, 0.0)) @ Matrix.Rotation(r.uniform(0, 3.1), 4, "Z"))
    ts = K.aufkleber_mat("typenschild_rmw", "TYP RM-W3\n230 V 0,4 kW", (190, 192, 195), (25, 25, 28))
    o = B.box(ts, x1, x1 + 0.0015, 0.04, 0.16, 0.66, 0.72, fase=0.0); K.flaeche_uv(o, 1, 2)
    # Kreidestriche entfernt (wirkten wie ein Logo)

    # --- Bedienpult hinten oben ---
    pz0 = 0.88
    B.box(lack, x0 + 0.04, x1 - 0.04, y1 - 0.20, y1 - 0.02, pz0, pz0 + 0.36, fase=0.012)
    B.box(dunkel, x0 + 0.04, x1 - 0.04, y1 - 0.205, y1 - 0.195, pz0 + 0.03, pz0 + 0.33, fase=0.004)
    if pult == "digital":
        xm = (x0 + x1) / 2   # zwei Anzeigen dicht nebeneinander in einem Feld (vorher wirkten sie mit Mittelfeld wie ein Gesicht)
        B.box(dunkel, xm - 0.16, xm + 0.16, y1 - 0.207, y1 - 0.204, pz0 + 0.19, pz0 + 0.30, fase=0.004)
        for k, xx in enumerate((xm - 0.075, xm + 0.075)):
            B.box(glas, xx - 0.07, xx + 0.07, y1 - 0.208, y1 - 0.205, pz0 + 0.20, pz0 + 0.29, fase=0.0)
            if schaden >= 1 and k == 1:   # Anzeige eingeschlagen: Glas mit Sprunglinien
                for a_, l_ in ((0.6, 0.09), (-0.9, 0.06), (2.2, 0.05)):
                    o = B.box(kreide, -l_ / 2, l_ / 2, -0.0004, 0.0004, -0.0007, 0.0007, fase=0.0)
                    o.data.transform(Matrix.Translation((xx + 0.01, y1 - 0.2087, pz0 + 0.245)) @ Matrix.Rotation(a_, 4, "Y") @ Matrix.Translation((l_ / 2 - 0.01, 0, 0)))
                continue
            ld = K.aufkleber_mat(f"anzeige_{k}", "0 0 0", (60, 18, 14), (230, 60, 40))
            o = B.box(ld, xx - 0.06, xx + 0.06, y1 - 0.2095, y1 - 0.208, pz0 + 0.215, pz0 + 0.275, fase=0.0); K.flaeche_uv(o, 0, 2)
        for k in range(8):
            xx = x0 + 0.10 + k * 0.045
            B.box(gummi if k % 3 else lack, xx - 0.015, xx + 0.015, y1 - 0.212, y1 - 0.205, pz0 + 0.07, pz0 + 0.10, fase=0.003)
    else:   # alt: zwei Zeigerinstrumente, Drehknoepfe
        for k, xx in enumerate((x0 + 0.13, x1 - 0.13)):
            zyl(B, chrom, (xx, y1 - 0.21, pz0 + 0.22), 0.075, 0.02, "Y", 28)   # Chromring
            sk = zifferblatt_mat(k, r)   # Pruefstelle 17.12.: echte Zifferblaetter statt weisser Scheiben
            o = zyl(B, sk, (xx, y1 - 0.2215, pz0 + 0.22), 0.066, 0.002, "Y", 28); K.flaeche_uv(o, 0, 2)
            zyl(B, gummi, (xx, y1 - 0.22, pz0 + 0.08), 0.025, 0.03, "Y", 16)
    # Kabel vom Pult zur Rueckwand
    stab(B, gummi, (x1 - 0.08, y1 - 0.02, pz0 + 0.05), (x1 - 0.06, y1 + 0.02, 0.10), 0.012)

    # --- Messwelle links, Gewindeschaft, Schnellspannmutter, Kegel an der Seitenwand, Messarm ---
    wz = 0.62; wy = -0.02
    zyl(B, dunkel, (x0 - 0.03, wy, wz), 0.075, 0.06, "X", 28)                                  # Flansch
    zyl(B, stahl, (x0 - 0.07, wy, wz), 0.06, 0.02, "X", 28)
    zyl(B, chrom, (x0 - 0.22, wy, wz), 0.019, 0.30, "X", 18)                                  # Welle mit Gewinde
    for k in range(16):   # feines Gewinde: viele schmale dunkle Gaenge, kaum ueber der Welle
        zyl(B, gewinde, (x0 - 0.11 - k * 0.012, wy, wz), 0.0198, 0.005, "X", 18)
    for k, (yy, zz) in enumerate(((-0.17, 0.66), (-0.05, 0.66), (0.07, 0.66), (0.19, 0.66))):   # Kegel auf Bolzen (Seitenwand rechts)
        zyl(B, stahl, (x1 + 0.03, yy, zz), 0.008, 0.06, "X", 10)
        if k < schaden * 2: continue   # Kegel fehlen
        bpy.ops.mesh.primitive_cone_add(vertices=24, radius1=0.045 - 0.004 * k, radius2=0.022, depth=0.05, location=(x1 + 0.035, yy, zz - 0.1), rotation=(0, math.pi / 2, 0))
        o = bpy.context.object; bpy.ops.object.transform_apply(location=False, rotation=True, scale=False); o.data.materials.append(stahl); B.obs.append(o)
    zyl(B, stahl, (x1 + 0.03, 0.0, 0.48), 0.008, 0.06, "X", 10)
    zyl(B, gummi, (x1 + 0.04, 0.0, 0.48), 0.05, 0.045, "X", 24)                               # Schnellspannmutter (abgelegt)
    stab(B, stahl, (x0 - 0.005, wy - 0.10, wz - 0.12), (x0 - 0.14, wy - 0.10, wz - 0.12), 0.016)  # Abstands-Messarm
    B.box(gummi, x0 - 0.17, x0 - 0.13, wy - 0.12, wy - 0.08, wz - 0.14, wz - 0.10, fase=0.004)

    if not rad:   # Pruefstelle v4: Spannkonus + Schnellspannmutter mit Griffen auf der Welle
        bpy.ops.mesh.primitive_cone_add(vertices=28, radius1=0.055, radius2=0.024, depth=0.06, location=(x0 - 0.16, wy, wz), rotation=(0, -math.pi / 2, 0))
        o = bpy.context.object; bpy.ops.object.transform_apply(location=True, rotation=True, scale=False); o.data.materials.append(stahl); B.obs.append(o)
        if schaden < 2:
            zyl(B, gummi, (x0 - 0.27, wy, wz), 0.048, 0.05, "X", 24)
            zyl(B, stahl, (x0 - 0.30, wy, wz), 0.03, 0.012, "X", 20)
            for sg in (-1, 1):
                stab(B, gummi, (x0 - 0.27, wy, wz + sg * 0.04), (x0 - 0.27, wy, wz + sg * 0.11), 0.016)
    # --- Rad auf der Welle (Var. 1): Reifen + Felge, Achse x ---
    if rad:
        ab = len(B.obs)
        rc = Vector((x0 - 0.24, wy, wz))
        K.ph_modell(B, "old_tyre", 0.60, (rc.x, rc.y, rc.z - 0.30))
        B.bolzen = stahl; B.ventil = gummi
        felge(B, WB.mat_einfach("alu_felge_silber", (0.52, 0.53, 0.55), 0.24, 1.0), WB.mat_einfach("alu_felgenbett_bremsstaub", (0.16, 0.15, 0.14), 0.6, 1.0), (rc.x, rc.y, rc.z), dreh=0.3)
        drehen(B, ab, Matrix.Translation(rc) @ Matrix.Rotation(-math.pi / 2, 4, "Z") @ Matrix.Translation(-rc))
        zyl(B, gummi, (rc.x - 0.13, wy, wz), 0.05, 0.05, "X", 24)                            # Spannmutter vor der Felge
        for g in range(2):                                                                     # Klebegewichte innen am Felgenbett
            o = B.box(zink, -0.008, 0.008, -0.03, 0.03, -0.004, 0.004, fase=0.001)
            o.data.transform(Matrix.Translation((rc.x + 0.03, wy + 0.17 * math.cos(1.1 + g * 0.3), wz + 0.17 * math.sin(1.1 + g * 0.3))))

    # --- Radschutzhaube (Halbschale ueber der Welle, Gelenk hinten) ---
    ab = len(B.obs)
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.40, depth=0.29, end_fill_type="NOTHING", location=(x0 - 0.225, wy, wz), rotation=(0, math.pi / 2, 0))
    o = bpy.context.object; bpy.ops.object.transform_apply(location=True, rotation=True, scale=False)
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < wz - 0.02 or v.co.y < wy - 0.30], context="VERTS")
    bm.to_mesh(o.data); bm.free()
    md = o.modifiers.new("dicke", "SOLIDIFY"); md.thickness = 0.008; bpy.ops.object.modifier_apply(modifier="dicke")
    uvl = o.data.uv_layers[0].data if o.data.uv_layers else None
    o.data.materials.append(haube_m); B.obs.append(o)
    for pg in o.data.polygons: pg.use_smooth = True   # sonst Stufen im gebackenen Staub (Normal-Z je Facette)
    for xx in (x0 - 0.36, x0 - 0.09):                                                          # Versteifungsrippen
        bpy.ops.mesh.primitive_torus_add(major_radius=0.40, minor_radius=0.008, major_segments=40, minor_segments=6, location=(xx, wy, wz), rotation=(0, math.pi / 2, 0))
        t = bpy.context.object; bpy.ops.object.transform_apply(location=True, rotation=True, scale=False)
        bm = bmesh.new(); bm.from_mesh(t.data)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < wz - 0.02 or v.co.y < wy - 0.30], context="VERTS")
        bm.to_mesh(t.data); bm.free(); t.data.materials.append(haube_m); B.obs.append(t)
        for pg in t.data.polygons: pg.use_smooth = True
    for xx in (x0 - 0.37, x0 - 0.084):   # Vorab 17.12.: Haube 3 cm schmaler, Maschine passt in 1 Zelle (vorher 1,064 m)
    #   # Pruefstelle v4: Halbschale mit Seitenwangen (Ringsegment)
        bm = bmesh.new(); vs = []
        for i in range(25):
            th = 2.42 * i / 24
            vs.append((bm.verts.new((xx, wy + 0.40 * math.cos(th), wz + 0.40 * math.sin(th))), bm.verts.new((xx, wy + 0.26 * math.cos(th), wz + 0.26 * math.sin(th)))))
        for i in range(24):
            bm.faces.new((vs[i][0], vs[i + 1][0], vs[i + 1][1], vs[i][1]))
        me = bpy.data.meshes.new("wange"); bm.to_mesh(me); bm.free()
        w = bpy.data.objects.new("wange", me); bpy.context.scene.collection.objects.link(w)
        bpy.context.view_layer.objects.active = w
        md = w.modifiers.new("d", "SOLIDIFY"); md.thickness = 0.008; md.offset = 0
        bpy.ops.object.select_all(action="DESELECT"); w.select_set(True); bpy.ops.object.modifier_apply(modifier="d")
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(); bpy.ops.object.mode_set(mode="OBJECT")
        w.data.materials.append(haube_m); B.obs.append(w)
    stab(B, dunkel, (x0 - 0.04, wy + 0.40, wz), (x0 - 0.075, wy + 0.12, wz + 0.30), 0.026)   # Klapparm Gelenk -> Wange
    hk = K.aufkleber_mat("haube_hinweis", "HAUBE\nSCHLIESSEN", (170, 150, 60), (25, 22, 18))   # vergilbter Warnaufkleber
    o = B.box(hk, x0 - 0.0795, x0 - 0.0785, wy + 0.18, wy + 0.27, wz + 0.16, wz + 0.21, fase=0.0); K.flaeche_uv(o, 1, 2)
    for q in range(5):   # Gummi-Schleifspuren innen in Drehrichtung: unregelmaessige Boegen aus kurzen Stuecken (Pruefstelle v7)
        th0 = r.uniform(0.3, 1.9); n_ = r.randint(3, 9); xx = x0 - 0.225 + r.uniform(-0.10, 0.10); bb = r.uniform(0.006, 0.02)
        for k in range(n_):
            th = th0 + k * 0.055; rr = 0.391 - r.uniform(0, 0.0008); xx += r.uniform(-0.004, 0.004)
            o = B.box(gummi, -bb / 2, bb / 2, -0.0005, 0.0005, -0.012, 0.012, fase=0.0)
            o.data.transform(Matrix.Translation((xx, wy + rr * math.cos(th), wz + rr * math.sin(th))) @ Matrix.Rotation(th - math.pi / 2, 4, "X"))
    zyl(B, dunkel, (x0 - 0.225, wy + 0.40, wz), 0.014, 0.31, "X", 12)                            # Scharnierrohr an der Haubenkante (dreht mit)
    o = B.box(dunkel, x0 - 0.10, x0 - 0.02, wy + 0.30, wy + 0.43, wz - 0.025, wz + 0.035, fase=0.008)   # Haubenhebel bis ins Gelenk (dreht mit)
    if schaden == 2:   # Haube abgerissen: liegt schraeg vor der Maschine am Boden (in der Zelle)
        piv = Vector((x0 - 0.225, wy, wz))
        drehen(B, ab, Matrix.Translation((0.10, -0.02, -0.30)) @ Matrix.Translation(piv) @ Matrix.Rotation(1.35, 4, "X") @ Matrix.Rotation(0.3, 4, "Z") @ Matrix.Translation(-piv))
    elif schaden == 1:   # verbogen: halb heruntergeklappt und verdreht (Pruefstelle v4)
        piv = Vector((0, wy + 0.40, wz))
        drehen(B, ab, Matrix.Translation(piv) @ Matrix.Rotation(-0.55 if haube == "oben" else -0.12, 4, "X") @ Matrix.Rotation(0.07, 4, "Y") @ Matrix.Translation(-piv))
    elif haube == "oben":   # hochgeklappt: Schale um das Gelenk (Achse x) nach hinten oben drehen
        piv = Vector((0, wy + 0.40, wz))
        drehen(B, ab, Matrix.Translation(piv) @ Matrix.Rotation(-0.85, 4, "X") @ Matrix.Translation(-piv))
    # Gelenk + Lagerarm sind fest am Korpus (drehen nicht mit), sonst schwebt die Haube
    if schaden == 2:   # abgerissen: Lagerarm mit Bruchstummel bleibt stehen
        stab(B, dunkel, (x0 - 0.02, wy + 0.40, wz - 0.01), (x0 + 0.02, y1 - 0.02, wz - 0.06), 0.03)
    else:
        zyl(B, dunkel, (x0 - 0.04, wy + 0.40, wz), 0.03, 0.06, "X", 16)                         # Gelenk
        stab(B, dunkel, (x0 - 0.04, wy + 0.40, wz), (x0 + 0.02, y1 - 0.02, wz - 0.06), 0.03)
    B.box(dunkel, x0 - 0.005, x0 + 0.01, y1 - 0.10, y1 - 0.01, wz - 0.12, wz + 0.02, fase=0.004)   # Lagerplatte am Korpus

    # --- Knoten, Kollision, Mitte in die Zelle, Export ---
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    WB.BW.knoten_bilden(B.obs, name, root, fest_name=name + "_korpus")
    lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
    for o in [x for x in bpy.data.objects if x.type == "MESH" and "col" not in x.name]:
        for c in o.bound_box:
            w_ = o.matrix_world @ Vector(c); lo = Vector(map(min, lo, w_)); hi = Vector(map(max, hi, w_))
    bm = bmesh.new()
    for (a0, a1, b0, b1, c0, c1) in ((x0, x1, y0, y1, 0.0, pz0), (x0 + 0.04, x1 - 0.04, y1 - 0.20, y1 - 0.02, pz0, pz0 + 0.36),
                                     (lo.x, x0, wy - 0.32, wy + 0.42, wz - 0.32, hi.z if haube == "oben" else wz + 0.40)):
        m = bmesh.ops.create_cube(bm, size=1.0)["verts"]
        for v in m: v.co = Vector(((a0 + a1) / 2 + v.co.x * (a1 - a0), (b0 + b1) / 2 + v.co.y * (b1 - b0), (c0 + c1) / 2 + v.co.z * (c1 - c0)))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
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
        for sch in ([int(opt["schaden"])] if "schaden" in opt else (0, 1, 2)):
            erg.update(maschine(*v, seed=60 + i, schaden=sch))
    json.dump(erg, open(os.path.join(WB.AUS, "wucht_ergebnis.json"), "w"), indent=1)
