"""P40 (Block-Bauer 3): Tankstellen-Dach (Zapfinsel-Ueberdachung) als Blockfamilie (Fehlliste TK-02/TK-03, Plan 01 Landtank
"Zapfinsel-Vordach 14x8 aus Modulen", Master v19 S23 Tankstelle).
Referenz (Fotos Tankstellen-Ueberdachungen, Herstellerangaben Stahl-Flachdach mit Paneeldecke): Flachdach auf Stahltraegern IPE,
Untersicht aus weissen Stahl-Paneelen (Lamellen 300 mm mit Schattenfuge), quadratische Einbauleuchten 0,5 x 0,5 m mit opalem
Diffusor, umlaufende Blende (Alu-Verbund in Markenfarbe, ~1,0 m) mit Alu-Kappenprofilen und Zierstreifen, Rechteckstuetzen
0,40 x 0,40 m verkleidet, Fuss mit Anfahrschutz gelb/schwarz und Betonsockel. Dachhaut oben Bitumen/Kies, Attika an der Blende.
Rasterregel: jedes Teil fuellt genau eine Zelle 1x1x1; Untersicht liegt auf z=0 der Dachzelle (Stuetze darunter stoesst stumpf an),
Dachhaut bei 0,86, Blende bis 1,00. Traeger liegen auf den Zellraendern halbiert (Nachbarzellen ergaenzen sich zum ganzen IPE).
Teile: feld, feld_leuchte, rand (Blende vorn), rand_ecke (Blende vorn + rechts), rand_rinne (Blende + Rinnenstutzen mit Fallrohr-
anschluss), stuetze (Schaftzelle), stuetze_fuss (Sockel + Anfahrschutz). Blendenfarbe je Marke (Lore-Namen wie P38).
Aufruf: blender-python p40_tankdach.py -- <aus> <texordner>"""
import bpy, bmesh, sys, os, json, math, random, zlib
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as W
import p38_preismast as P

TIEF = 0.86   # Oberkante Dachhaut
ZUSTAND = {"z": "heil", "seed": 1}


def traeger_halb(B, mat, achse, pos, l0, l1, seite):
    """Halber IPE 240 auf einer Zellkante (achse 'x' = laeuft in x bei y=pos), seite +1/-1 = welche Haelfte in der Zelle liegt."""
    h0, h1 = 0.04, 0.04 + 0.24; tf, tw, bf = 0.0098, 0.0062, 0.12
    if achse == "x":
        y_in = pos + seite * bf / 2
        ya, yb = sorted((pos, y_in))
        B.box(mat, l0, l1, ya, yb, h0, h0 + tf, fase=0.0)                       # Untergurt
        B.box(mat, l0, l1, ya, yb, h1 - tf, h1, fase=0.0)                       # Obergurt
        ya, yb = sorted((pos, pos + seite * tw / 2))
        B.box(mat, l0, l1, ya, yb, h0, h1, fase=0.0)                            # Steg (Haelfte)
    else:
        x_in = pos + seite * bf / 2
        xa, xb = sorted((pos, x_in))
        B.box(mat, xa, xb, l0, l1, h0, h0 + tf, fase=0.0)
        B.box(mat, xa, xb, l0, l1, h1 - tf, h1, fase=0.0)
        xa, xb = sorted((pos, pos + seite * tw / 2))
        B.box(mat, xa, xb, l0, l1, h0, h1, fase=0.0)


def deck(B, M, leuchte=False, L=None, x0=-0.5, x1=0.5, y0=-0.5, y1=0.5):
    """Untersicht-Lamellen (je 0,30 m, Schattenfuge 12 mm), Traeger an den Zellkanten, Pfetten, Trapezblech + Dachhaut."""
    weiss, stahl, dach, fuge = M["weiss"], M["stahl"], M["dach"], M["fuge"]
    rng = random.Random(ZUSTAND["seed"]); zst = ZUSTAND["z"]
    weg_p, haeng_p = {"heil": (0, 0), "verwittert": (0, 0), "beschaedigt": (0.12, 0.10), "zerstoert": (0.45, 0.20)}[zst]
    n = int(round((y1 - y0) / 0.25)); bl = (y1 - y0) / n
    for k in range(n):
        ya = y0 + k * bl + 0.006; yb = y0 + (k + 1) * bl - 0.006
        r = rng.random()
        if r < weg_p: continue                                                    # Lamelle fehlt -> Traeger/Daemmung sichtbar
        stuecke = [(xa, xb) for xa, xb in ((x0, -0.255), (0.255, x1)) if xb - xa > 0.02] if (leuchte and -0.25 < (ya + yb) / 2 < 0.25) else [(x0, x1)]
        for xa, xb in stuecke:
            a0 = len(B.obs)
            B.box(fuge, xa, xb, ya - 0.006, yb + 0.006, 0.026, 0.030, fase=0.0)    # Fugenhinterlage
            B.box(weiss, xa, xb, ya, yb, 0.0, 0.026, fase=0.003)                  # Lamelle mit Kantung
            if r < weg_p + haeng_p and (xb - xa) > 0.5:                           # aus der Klemmschiene gerissen, um die Laengskante
                kante = ya if rng.random() < 0.5 else yb                           # nach oben in die Dachzelle geklappt (Zellregel: nie unter z=0)
                w = math.radians(rng.uniform(25, 60)) * (1 if kante == ya else -1)
                piv = Vector((0, kante, 0.0))
                m = Matrix.Translation(piv) @ Matrix.Rotation(w, 4, "X") @ Matrix.Translation(-piv)
                for o in B.obs[a0:]: o.data.transform(m)
    for x in (x0, x1):
        traeger_halb(B, stahl, "y", x, y0, y1, 1 if x == x0 else -1)
    for y in (y0, y1):
        traeger_halb(B, stahl, "x", y, x0, x1, 1 if y == y0 else -1)
    for x in (-0.25, 0.25):                                                       # Abhaenger Untersicht
        B.box(stahl, x - 0.01, x + 0.01, -0.01, 0.01, 0.03, 0.28, fase=0.0)
    B.box(stahl, x0, x1, -0.03, 0.03, 0.28, 0.34, fase=0.002)                     # Pfette
    # Trapezblech 35/207 (Rippen in x) + Daemmung + Dachhaut
    for k in range(int((x1 - x0) / 0.207) + 1):
        xa = x0 + k * 0.207
        if xa >= x1: break
        B.box(stahl, xa, min(x1, xa + 0.10), y0, y1, 0.34, 0.375, fase=0.0)
        B.box(stahl, min(x1, xa + 0.10), min(x1, xa + 0.207), y0, y1, 0.34, 0.345, fase=0.0)
    B.box(M["daemm"], x0, x1, y0, y1, 0.375, TIEF - 0.01, fase=0.0)
    B.box(dach, x0, x1, y0, y1, TIEF - 0.01, TIEF, fase=0.0)
    if leuchte:
        al = P.mat_alu()
        B.box(al, -0.255, 0.255, -0.255, 0.255, 0.0, 0.012, fase=0.002) if False else None
        for (xa, xb, ya, yb) in ((-0.255, 0.255, -0.255, -0.235), (-0.255, 0.255, 0.235, 0.255), (-0.255, -0.235, -0.235, 0.235), (0.235, 0.255, -0.235, 0.235)):
            B.box(al, xa, xb, ya, yb, -0.004, 0.03, fase=0.002)                   # Rahmen
        if ZUSTAND["z"] != "zerstoert": B.box(M["opal"], -0.235, 0.235, -0.235, 0.235, 0.004, 0.012, fase=0.0)   # Diffusor opal (zerstoert: fehlt)
        B.box(al, -0.22, 0.22, -0.22, 0.22, 0.03, 0.14, fase=0.004)              # Gehaeuse
        if L is not None: L.append(Vector((0, 0, 0.02)))


def blende(B, M, x0, x1, y, lack, ak, seite=-1, achse="x"):
    """Blende: Alu-Verbund 4 mm (Markenfarbe), Kappenprofile oben/unten mit Tropfkante, Zierstreifen, Unterkonstruktion."""
    al = P.mat_alu()
    def bx(mat, a0, a1, d0, d1, z0, z1, fase=0.0):
        if achse == "x": B.box(mat, a0, a1, d0, d1, z0, z1, fase=fase)
        else: B.box(mat, d0, d1, a0, a1, z0, z1, fase=fase)
    d_aus = y if seite < 0 else y - 0.004
    f0, f1 = (d_aus + 0.003, d_aus + 0.006) if seite < 0 else (d_aus - 0.002, d_aus + 0.001)
    for xa, xb in ((x0, x0 + 0.02), (x1 - 0.02, x1)):
        bx(M["fuge"], xa, xb, f0, f1, 0.06, 0.95)                                 # dunkle Hinterlage nur in den Fugen
    a_p = len(B.obs)
    if ZUSTAND["z"] == "zerstoert":   # Paneel in drei Felder gerissen (Trennkante = Knickstelle)
        xs = [x0 + 0.004, x0 + 0.31, x0 + 0.66, x1 - 0.004]
        for i in range(3): bx(lack, xs[i], xs[i + 1] - (0.003 if i < 2 else 0), d_aus, d_aus + 0.004, 0.06, 0.95)
    else:
        bx(lack, x0 + 0.004, x1 - 0.004, d_aus, d_aus + 0.004, 0.06, 0.95)       # Paneel (Fuge 8 mm an den Zellkanten)
    s0, s1 = (d_aus - 0.0015, d_aus) if seite < 0 else (d_aus + 0.004, d_aus + 0.0055)
    if ZUSTAND["z"] != "zerstoert":
        xs1 = x1 if ZUSTAND["z"] != "beschaedigt" else x0 + 0.55                  # Folie teils abgeloest
        bx(ak, x0 + 0.004, xs1 - 0.004, s0, s1, 0.16, 0.22)                         # Zierstreifen (Folie)
        bx(ak, x0 + 0.004, x1 - 0.004, s0, s1, 0.25, 0.27)
    if ZUSTAND["z"] in ("beschaedigt", "zerstoert"):   # Paneel unten aus der Klemmung, leicht nach innen gedrueckt (max. 2,5 cm, Deck ab 0,45)
        winkel = [0.8] if ZUSTAND["z"] == "beschaedigt" else [0.7, 1.6, 1.1]
        teile = B.obs[a_p:]
        for i, o in enumerate(teile):
            w = math.radians(winkel[min(i, len(winkel) - 1)] if ZUSTAND["z"] == "zerstoert" and i < 3 else winkel[0]) * (1 if seite < 0 else -1)
            if achse == "x": m = Matrix.Translation((0, d_aus, 0.95)) @ Matrix.Rotation(w, 4, "X") @ Matrix.Translation((0, -d_aus, -0.95))
            else: m = Matrix.Translation((d_aus, 0, 0.95)) @ Matrix.Rotation(-w, 4, "Y") @ Matrix.Translation((-d_aus, 0, -0.95))
            o.data.transform(m)
    k0, k1 = (y - 0.012, y + 0.05) if seite < 0 else (y - 0.05, y + 0.012)
    bx(al, x0, x1, k0, k1, 0.95, 1.00, fase=0.004)                                # Attika-Kappe
    if ZUSTAND["z"] != "zerstoert": bx(al, x0, x1, k0, k1, 0.0, 0.06, fase=0.004)   # Unterkappe mit Tropfkante (zerstoert: abgefallen)
    u0, u1 = (y + 0.004, y + 0.07) if seite < 0 else (y - 0.07, y - 0.004)
    bx(M["stahl"], x0, x1, u0, u1, 0.40, 0.44)                                    # Unterkonstruktion Riegel
    bx(M["stahl"], x0, x1, u0, u1, 0.80, 0.84)


def rinne(B, M, x, y):
    """Rinnenstutzen hinter der Blende + Fallrohranschluss nach unten (Fallrohr laeuft in der Stuetze)."""
    zk = P.W.mat_einfach("zink_rinne", (0.55, 0.57, 0.58), 0.45, 1.0)
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.05, depth=0.50, location=(x, y, 0.62))
    o = bpy.context.object; o.data.materials.append(zk); B.obs.append(o)
    B.box(zk, x - 0.30, x + 0.30, y - 0.06, y + 0.06, TIEF - 0.05, TIEF + 0.01, fase=0.004)   # Kastenrinne
    B.box(M["fuge"], x - 0.28, x + 0.28, y - 0.045, y + 0.045, TIEF, TIEF + 0.012, fase=0.0) if False else None


def stuetze(B, M, lack, ak, fuss=False):
    """Rechteckstuetze 0,40 x 0,40: HEB-Kern + Alu-Verbund-Verkleidung mit Eckprofilen; Fuss: Betonsockel + Anfahrschutz."""
    al = P.mat_alu(); s = 0.20
    B.box(M["stahl"], -0.10, 0.10, -0.10, 0.10, 0.0, 1.0, fase=0.0)               # HEB 200 (vereinfacht Kern)
    z0 = 0.30 if fuss else 0.0
    for i, (xa, xb, ya, yb) in enumerate(((-s, s, -s, -s + 0.004), (-s, s, s - 0.004, s), (-s, -s + 0.004, -s, s), (s - 0.004, s, -s, s))):
        if ZUSTAND["z"] == "zerstoert" and i == 0 and not fuss:   # Verkleidung vorn unten abgerissen -> HEB-Kern sichtbar
            pass
        B.box(lack, xa, xb, ya, yb, z0, 1.0, fase=0.0)
    for sx in (-1, 1):
        for sy in (-1, 1):
            xa, xb = (sx * s - 0.012, sx * s + 0.004) if sx > 0 else (sx * s - 0.004, sx * s + 0.012)
            ya, yb = (sy * s - 0.012, sy * s + 0.004) if sy > 0 else (sy * s - 0.004, sy * s + 0.012)
            B.box(al, xa, xb, ya, yb, z0, 1.0, fase=0.003)   # Eckprofile
    if fuss:
        B.box(M["beton"], -0.26, 0.26, -0.26, 0.26, 0.0, 0.30, fase=0.015, uvm=0.5)   # Sockel
        gelb = P.W.mat_einfach("warn_gelb", (0.86, 0.66, 0.10), 0.5, 0.0); sw = P.W.mat_lack("anthrazit")
        for k in range(5):   # Anfahrschutz: Stahlrohrbuegel rund um den Schaft, Warnringe
            z = 0.32 + k * 0.10
            bpy.ops.mesh.primitive_torus_add(major_radius=0.30, minor_radius=0.03, major_segments=4, minor_segments=10, location=(0, 0, z), rotation=(0, 0, math.radians(45))) if False else None
        for k, (za, zb) in enumerate(((0.30, 0.50), (0.50, 0.70), (0.70, 0.90))):   # Rammschutz-Kragen (Stahlblech 3 mm, gelb/schwarz)
            m = gelb if k != 1 else sw
            for (xa, xb, ya, yb) in ((-0.235, 0.235, -0.235, -0.215), (-0.235, 0.235, 0.215, 0.235), (-0.235, -0.215, -0.215, 0.215), (0.215, 0.235, -0.215, 0.215)):
                B.box(m, xa, xb, ya, yb, za, zb, fase=0.006)


def mat_alt(nm, farbe, art, rau=0.45, metall=0.0):
    """Zustandsmaterial (1 Kachel = 1 m, Box-UV in Metern): Grundton + Alterung je ZUSTAND.
    art 'verbund' (Alu-Verbund: Kreiden, Laeufer, Abplatzer blank), 'lamelle' (Stahlpaneel weiss: Vergilben, Rostpunkte an Fugen),
    'stahl' (Traeger anthrazit: Flugrost-Flecken)."""
    z = ZUSTAND["z"]
    if z == "heil": return P.W.mat_lack(nm) if nm in P.W.RAL else P.W.mat_einfach(nm, farbe, rau, metall)
    key = f"{nm}_{art}_{z}"; m = bpy.data.materials.get(key)
    if m: return m
    from PIL import Image
    import numpy as np
    st = {"verwittert": 0.35, "beschaedigt": 0.65, "zerstoert": 1.0}[z]
    gr = 1024; rng = np.random.default_rng(zlib.crc32(key.encode()))
    g0 = P._scan((gr, gr))
    def weich(n, roll):   # niederfrequente Flecken (Scan klein -> gross), sonst "Sternenhimmel"-Punkte
        k = Image.fromarray(np.uint8(np.clip(np.roll(g0, roll, (0, 1)) * 40 + 128, 0, 255))).resize((n, n), Image.BILINEAR).resize((gr, gr), Image.BICUBIC)
        x = np.asarray(k, np.float32); return (x - x.mean()) / (x.std() + 1e-6)
    g = 0.6 * weich(48, (0, 0)) + 0.4 * g0; g2 = weich(24, (311, 517))
    a = np.ones((gr, gr, 3), np.float32) * np.array(farbe, np.float32)
    lum = a.mean(axis=2, keepdims=True)
    a = a * (1 - 0.18 * st) + (lum * 0.5 + 0.5 * 0.75) * 0.18 * st                     # Kreiden/Ausbleichen
    v = np.linspace(0, 1, gr, dtype=np.float32)[:, None, None]                          # Zeile 0 = oben (Bild), v=1 -> unten
    if art in ("verbund", "lamelle"):
        m_l = np.zeros((gr, gr), np.float32)
        for _ in range(int(22 * st)):   # Laeufer von oben (Kachel nahtlos: Spalten wrap)
            x = int(rng.integers(0, gr)); bw = int(rng.integers(3, 12)); ln = int(gr * rng.uniform(0.3, 1.0))
            prof = np.linspace(1, 0.2, ln, dtype=np.float32) * rng.uniform(0.3, 0.9)
            cols = np.arange(x, x + bw) % gr
            m_l[:ln, cols] = np.maximum(m_l[:ln, cols], prof[:, None])
        a = a * (1 - 0.30 * st * m_l[..., None] * np.array([1.0, 1.04, 1.12]))
    schm = np.clip(0.5 + 0.5 * g, 0, 1) * (0.25 + 0.75 * v[..., 0] ** 2)
    a = a * (1 - 0.16 * st * schm[..., None])
    rough = np.full((gr, gr), rau, np.float32) + 0.12 * st * np.clip(g, -1, 1)
    met = np.full((gr, gr), metall, np.float32)
    if art in ("lamelle", "stahl"):   # Rostflecken (dunkelbraun, Lehre BB1-Spielbefund)
        fl = (g2 > (2.6 - 0.8 * st)) | ((v[..., 0] > 0.975 - 0.02 * st) & (g > 1.6 - 0.6 * st))   # sparsam, an der Fugenkante
        a[fl] = a[fl] * 0.25 + np.array([0.20, 0.11, 0.06]) * 0.75
        rough[fl] = 0.85; met[fl] = 0.0
    if art == "verbund" and z != "verwittert":   # Abplatzer: Lack weg, Alu blank
        fl = g2 > (3.2 - 0.7 * st)
        a[fl] = np.array([0.62, 0.63, 0.63]); rough[fl] = 0.35; met[fl] = 1.0
    pa = f"/tmp/p40_{key}_alb.png"; pr = f"/tmp/p40_{key}_arm.png"
    Image.fromarray((np.clip(a, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8) if False else (np.clip(a, 0, 1) * 255).astype(np.uint8)).save(pa)
    Image.fromarray((np.dstack([np.ones_like(rough), np.clip(rough, 0, 1), np.clip(met, 0, 1)]) * 255).astype(np.uint8)).save(pr)
    m = bpy.data.materials.new(key); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = P.W.bild(pa); L.new(t.outputs[0], b.inputs["Base Color"])
    ar = N.new("ShaderNodeTexImage"); ar.image = P.W.bild(pr, True); sp = N.new("ShaderNodeSeparateColor"); L.new(ar.outputs[0], sp.inputs[0])
    L.new(sp.outputs[1], b.inputs["Roughness"]); L.new(sp.outputs[2], b.inputs["Metallic"])
    return m


def materialien(marke):
    return {"weiss": mat_alt("signalweiss", P.W.RAL["signalweiss"], "lamelle"), "stahl": mat_alt("anthrazit", P.W.RAL["anthrazit"], "stahl"),
            "dach": P.W.mat_einfach("bitumen_dachhaut", (0.07, 0.07, 0.07), 0.9, 0.0),
            "daemm": P.W.mat_einfach("daemmung_pir", (0.78, 0.70, 0.45), 0.9, 0.0),
            "fuge": P.W.mat_einfach("fuge_dunkel", (0.02, 0.02, 0.02), 0.8, 0.0),
            "opal": P.W.mat_einfach("kunststoff_opal", (0.86, 0.86, 0.84), 0.25, 0.0),
            "beton": P.mat_beton()}


def bauen(name, teil, marke):
    W.reset(); B = W.Bau(name); M = materialien(marke)
    if ZUSTAND["z"] == "heil":
        lack = W.mat_lack(P.MARKEN[marke][2]).copy(); lack.name = "verbund_" + P.MARKEN[marke][2]   # Alu-Verbund: rostet nicht
    else:
        lack = mat_alt("verbund_" + P.MARKEN[marke][2], W.RAL[P.MARKEN[marke][2]], "verbund", rau=0.42)
    ak = W.mat_einfach("akzent_" + marke, P.MARKEN[marke][3], 0.45, 0.0)
    L = []; koll = [((-0.5, -0.5, 0.0), (0.5, 0.5, TIEF))]
    if teil in ("feld", "feld_leuchte"):
        deck(B, M, leuchte=(teil == "feld_leuchte"), L=L)
    elif teil in ("rand", "rand_rinne"):
        deck(B, M, y0=-0.45)
        blende(B, M, -0.5, 0.5, -0.488, lack, ak)
        if teil == "rand_rinne": rinne(B, M, 0.0, -0.36)
        koll = [((-0.5, -0.5, 0.0), (0.5, 0.5, 1.0))]
    elif teil == "rand_ecke":
        deck(B, M, y0=-0.45, x1=0.45)
        blende(B, M, -0.5, 0.5, -0.488, lack, ak)
        blende(B, M, -0.5, 0.5, 0.488, lack, ak, seite=1, achse="y")   # rechte Seite (+x), Sicht nach +x
        koll = [((-0.5, -0.5, 0.0), (0.5, 0.5, 1.0))]
    elif teil in ("stuetze", "stuetze_fuss"):
        stuetze(B, M, lack, ak, fuss=(teil == "stuetze_fuss"))
        koll = [((-0.30, -0.30, 0.0), (0.30, 0.30, 1.0))] if teil == "stuetze_fuss" else [((-0.2, -0.2, 0.0), (0.2, 0.2, 1.0))]
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    for o in B.obs: o.select_set(True)
    bpy.context.view_layer.objects.active = B.obs[0]; bpy.ops.object.join()
    ob = bpy.context.object; ob.name = name + "_mesh"; ob.data.name = ob.name; ob.parent = root
    for p in L:
        mk = bpy.data.objects.new("ls_light", None); bpy.context.scene.collection.objects.link(mk); mk.location = p; mk.parent = root
    P.kollision(root, name, koll)
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(W.AUS, name + ".glb")
    bpy.ops.export_scene.gltf(filepath=p, use_selection=True, export_format="GLB", export_image_format="AUTO", export_yup=True)
    vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
    masse = [round(max(v.x for v in vs) - min(v.x for v in vs), 3), round(max(v.z for v in vs) - min(v.z for v in vs), 3), round(max(v.y for v in vs) - min(v.y for v in vs), 3)]
    print("FERTIG", name, masse)
    return p, masse, bool(L)


MARKEN_DACH = ("landtank", "freie_tankstelle", "tank_und_rast")
VARIANTEN = ([("ls_block_tankdach_feld_1x1", "feld", "landtank"), ("ls_block_tankdach_feld_leuchte_1x1", "feld_leuchte", "landtank")]
             + [(f"ls_block_tankdach_{t}_{m}_1x1", t, m) for m in MARKEN_DACH for t in ("rand", "rand_ecke", "rand_rinne", "stuetze", "stuetze_fuss")])

if __name__ == "__main__":
    erg = {}; LZ = {"heil": "an", "verwittert": "an", "beschaedigt": "flackert", "zerstoert": "aus"}
    basis = W.AUS
    for z in ("heil", "verwittert", "beschaedigt", "zerstoert"):
      for name0, teil, marke in VARIANTEN:
        ZUSTAND["z"] = z; ZUSTAND["seed"] = zlib.crc32((name0 + z).encode())
        name = name0 + ("" if z == "heil" else "_" + z)
        p, masse, licht = bauen(name, teil, marke)
        e = {"pfad": p, "masse_m": masse, "zustand": z}
        if licht:
            e.update({"braucht_strom": True, "licht": {"art": "einbau_flaeche", "farbe": [1.0, 0.97, 0.92], "energie": 2.5, "reichweite_m": 9.0, "hoehe_rel": 0.0, "richtung": "unten"},
                      "licht_zustand": LZ[z]})
        erg[name] = e
    json.dump(erg, open(os.path.join(W.AUS, "ergebnis.json"), "w"), indent=1, ensure_ascii=False)
