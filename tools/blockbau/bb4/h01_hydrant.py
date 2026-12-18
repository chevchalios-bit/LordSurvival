"""BB4 h01: Oberflurhydrant 1x1 (alte ID ls_block_hydrant_oberflur_1x1, Welle 9) im alten Look auf AAA (Skill ls-block-remaster).
Master v19 Kap. 04d (Bloecke), S21 (Zustaende), S19 (Raster). Masse aus der alten GLB (Teile vermessen), Hoehe auf 1,0 m gekappt.
Aufruf: python h01_hydrant.py -- <zustand> <ausgabe.glb> [bake=1024]"""
import bpy, sys, math, os, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bb4lib as L
from mathutils import Vector, Matrix, Euler

a = sys.argv[sys.argv.index("--") + 1:]
ZUST, OUT = a[0], a[1]; BG = int(a[2]) if len(a) > 2 else 2048
S = {"heil": 0.15, "verwittert": 0.42, "beschaedigt": 0.66, "zerstoert": 0.9}[ZUST]
ID = "ls_block_hydrant_oberflur_1x1" + ("" if ZUST == "heil" else "_" + ZUST)
sc = L.neu(); rnd = random.Random(7)
ROT = (110, 14, 10)           # Original lack_hydrant_albedo Mittel (sRGB)

# ---------------- Geometrie (Masse der alten GLB, z ab Plattenoberkante 0,08) ----------------
P0 = 0.08
teile = []
# Fussflansch + Uebergangskonus + Schaft + Kopfring + Haube als ein Drehkoerper (Gussform, weiche Uebergaenge)
prof = [(0.0, 0.0), (0.168, 0.0), (0.170, 0.004), (0.170, 0.026), (0.166, 0.030), (0.150, 0.031), (0.140, 0.040), (0.128, 0.070),
        (0.118, 0.120), (0.114, 0.170), (0.114, 0.760), (0.116, 0.766), (0.116, 0.772), (0.114, 0.778),       # Gussnaht-Wulst
        (0.114, 0.770 + 0.0), ]
prof = [(0.0, 0.0), (0.168, 0.0), (0.170, 0.004), (0.170, 0.026), (0.166, 0.030), (0.150, 0.031), (0.140, 0.040), (0.128, 0.070),
        (0.112, 0.105), (0.104, 0.150), (0.100, 0.300), (0.097, 0.770), (0.097, 0.776), (0.114, 0.780), (0.115, 0.784), (0.115, 0.800), (0.111, 0.804),
        (0.104, 0.806), (0.104, 0.824), (0.102, 0.840), (0.094, 0.860), (0.080, 0.876), (0.058, 0.887), (0.034, 0.891), (0.0, 0.892)]
h = L.lathe("koerper", prof, segs=64, z0=P0, cap_bot=False, cap_top=False); teile.append(h)
# Gussnaht senkrecht (2 Seiten) - typisch fuer Hydrantenguss
# 4 Klauen am Haubenrand (Original: Nasenpaare z 0,892-0,917)
for k in range(4):
    w = math.radians(45 + 90 * k + 20)
    kl = L.wuerfel("klaue", -0.009, 0.009, -0.006, 0.006, P0 + 0.800, P0 + 0.826, fase=0.002)
    kl.location = (0.108 * math.cos(w), 0.112 * math.sin(w), 0); kl.rotation_euler = (0, 0, w); L.anwenden(kl); teile.append(kl)
# Betaetigungsvierkant + Schutzring
vk_ring = L.zyl("vkring", 0.03, P0 + 0.884, P0 + 0.897, segs=24, fase=0.002)
vk = L.wuerfel("vierkant", -0.017, 0.017, -0.017, 0.017, P0 + 0.893, 0.998, fase=0.003)
# 8 Sechskantschrauben im Flansch
schrauben = []
for k in range(8):
    w = 2 * math.pi * k / 8 + math.pi / 8
    sh = L.zyl("schraube", 0.0145, P0 + 0.028, P0 + 0.050, segs=6, x=0.15 * math.cos(w), y=0.15 * math.sin(w), fase=0.0015)
    sh.rotation_euler = (0, 0, w + 0.3); sh.location = (0, 0, 0)
    L.anwenden(sh)
    sb = L.zyl("scheibe", 0.019, P0 + 0.026, P0 + 0.030, segs=20, x=0.15 * math.cos(w), y=0.15 * math.sin(w))
    st = L.zyl("bolzen", 0.0075, P0 + 0.050, P0 + 0.060, segs=12, x=0.15 * math.cos(w), y=0.15 * math.sin(w))
    schrauben += [sh, sb, st]
# Abgaenge (B-Stutzen) links/rechts, Mitte z 0,66 -> mit Kappe 0,08+0,58
ZA = 0.58 + P0 * 0 + 0.0
ZA = 0.66 - 0.0  # Original-Mitte (Weltz) 0,66
stutzen, kappen, ringe, ketten = [], [], [], []
def blindkappe(mw):
    """Storz-Blindkappe B: flache Scheibe, 2 Klauen + Dichtring innen, 2 Griffnocken aussen. Lokal: z = Aussenseite, z=0 Kupplungsflaeche."""
    t = []
    kp = L.lathe("kappe", [(0.0, 0.0), (0.058, 0.0), (0.058, 0.020), (0.053, 0.026), (0.034, 0.028), (0.0, 0.028)], segs=40, cap_bot=True); t.append(kp)
    for ky in (1, -1):
        kl = L.wuerfel("nocke_klaue", -0.013, 0.013, 0.043 * ky - 0.008, 0.043 * ky + 0.008, -0.016, 0.0, fase=0.002); t.append(kl)
        hk = L.wuerfel("nocke_haken", -0.013, 0.013, 0.036 * ky - 0.005, 0.036 * ky + 0.005, -0.016, -0.011, fase=0.0015); t.append(hk)
        gn = L.wuerfel("nocke", -0.012, 0.012, 0.047 * ky - 0.007, 0.047 * ky + 0.007, 0.020, 0.034, fase=0.002); t.append(gn)
    dr = L.lathe("dichtung", [(0.030, -0.004), (0.046, -0.004), (0.046, 0.0), (0.030, 0.0)], segs=32, cap_bot=False, cap_top=False); t.append(dr)
    for o in t: o.data.transform(mw)
    return t
def haenge_matrix(oben, n):
    """Kappe haengt mit Oberkante am Kettenende 'oben', Aussenseite Richtung n."""
    n = Vector(n).normalized(); yv = Vector((0, 0, 1)); yv = (yv - yv.dot(n) * n).normalized(); xv = yv.cross(n)
    R = Matrix(((xv.x, yv.x, n.x, 0), (xv.y, yv.y, n.y, 0), (xv.z, yv.z, n.z, 0), (0, 0, 0, 1)))
    return Matrix.Translation(oben) @ R @ Matrix.Translation((0, -0.056, -0.014))
fehlt = {"heil": (), "verwittert": (), "beschaedigt": (1,), "zerstoert": (1, -1)}[ZUST]
abgerissen = (-1,) if ZUST == "zerstoert" else ()
for sx in (1, -1):
    if sx in abgerissen:
        # Abgang links abgerissen: kurzer Stummel mit Bruchflaeche (dunkel, rostig), Teil liegt auf der Platte
        st = L.lathe("stutzen", [(0.0, 0.0), (0.062, 0.0), (0.060, 0.012), (0.055, 0.03), (0.055, 0.046), (0.051, 0.05), (0.047, 0.044)], segs=40, cap_bot=False)
        st.rotation_euler = (0, math.pi / 2 * sx, 0); st.location = (0.08 * sx, 0, ZA); L.anwenden(st); stutzen.append(st)
        dk = L.zyl("bruchflaeche", 0.047, 0, 0.003, segs=32, achse="X"); dk.location = (0.124 * sx, 0, ZA); L.anwenden(dk); kappen.append(dk)
        continue
    st = L.lathe("stutzen", [(0.0, 0.0), (0.062, 0.0), (0.060, 0.012), (0.055, 0.03), (0.055, 0.112), (0.058, 0.116), (0.058, 0.12), (0.050, 0.122)],
                 segs=40, cap_bot=False)
    st.rotation_euler = (0, math.pi / 2 * sx, 0); st.location = (0.08 * sx, 0, ZA); L.anwenden(st); stutzen.append(st)
    # Storz-Festkupplung (Zink) mit 2 Klauen
    rg = L.lathe("storz", [(0.04, 0.0), (0.06, 0.0), (0.062, 0.004), (0.062, 0.016), (0.058, 0.02), (0.04, 0.02)], segs=40, cap_bot=False, cap_top=False)
    rg.rotation_euler = (0, math.pi / 2 * sx, 0); rg.location = (0.198 * sx, 0, ZA); L.anwenden(rg); ringe.append(rg)
    for kz in (1, -1):
        kl = L.wuerfel("storzklaue", -0.009, 0.009, -0.008, 0.008, 0, 0.012, fase=0.002)
        kl.location = (0.208 * sx, 0, ZA + kz * 0.062); kl.rotation_euler = (0 if kz > 0 else math.pi, 0, 0); L.anwenden(kl); ringe.append(kl)
    if sx in fehlt:
        # offene Kupplung: dunkle Gewinde-/Dichtungsflaeche im Ring
        dk = L.zyl("dichtung", 0.04, 0, 0.004, segs=32, achse="X"); dk.location = (0.214 * sx, 0, ZA); L.anwenden(dk); kappen.append(dk)
    else:
        mw = Matrix.Translation((0.218 * sx, 0, ZA)) @ Euler((0, math.pi / 2 * sx, 0)).to_matrix().to_4x4() @ Euler((0, 0, math.pi / 2)).to_matrix().to_4x4()
        kappen += blindkappe(mw)

# Kette (Zink) von Oese unter dem Stutzen zur Kappe: Glieder als Tori entlang Durchhang
def kette(p0, p1, sag, n, name):
    gl = []
    for i in range(n):
        t = (i + 0.5) / n
        p = p0.lerp(p1, t); p.z -= sag * 4 * t * (1 - t)
        q = p0.lerp(p1, t + 0.01); q.z -= sag * 4 * (t + 0.01) * (1 - t - 0.01)
        d = (q - p).normalized()
        bpy.ops.mesh.primitive_torus_add(major_radius=0.0075, minor_radius=0.0018, major_segments=12, minor_segments=6)
        o = bpy.context.object; o.scale = (1.6, 1.0, 1.0)
        rot = d.to_track_quat("X", "Z").to_euler(); o.rotation_euler = rot
        if i % 2: o.rotation_euler.rotate(Euler((math.pi / 2, 0, 0)))
        o.rotation_euler = (d.to_track_quat("X", "Z") @ Euler((math.pi / 2 * (i % 2), 0, 0)).to_quaternion()).to_euler()
        o.location = p; L.anwenden(o); gl.append(o)
    return gl
for sx in (1, -1):
    oese = L.wuerfel("oese", -0.006, 0.006, -0.004, 0.004, -0.01, 0.01, fase=0.002); oese.location = (0.15 * sx, -0.0, ZA - 0.07); L.anwenden(oese); ketten.append(oese)
    if sx in abgerissen:   # Kette abgerissen: kurzer Rest
        ketten += kette(Vector((0.15 * sx, -0.004, ZA - 0.072)), Vector((0.152 * sx, -0.012, ZA - 0.16)), 0.004, 11, "k")
    elif sx in fehlt:   # Kappe abgeschlagen, haengt an der Kette vor dem Stutzen
        ende = Vector((0.168 * sx, -0.05, ZA - 0.24))
        ketten += kette(Vector((0.15 * sx, -0.004, ZA - 0.072)), ende, 0.01, 18, "k")
        kappen += blindkappe(haenge_matrix(ende + Vector((0, 0, -0.004)), (sx, -0.45, -0.1)))
    else:
        ketten += kette(Vector((0.15 * sx, -0.004, ZA - 0.072)), Vector((0.236 * sx, -0.02, ZA - 0.05)), 0.07, 14, "k")

# lose Kappe auf der Platte (Zustand)
lose = []
lose_zink, lose_dicht = [], []
if abgerissen:
    # Abgang (Rohrstueck + Storz + Kappe) liegt links vorn auf der Platte, Achse waagerecht
    lage = Matrix.Translation((-0.32, -0.16, P0 + 0.062)) @ Euler((0, 0, math.radians(-35))).to_matrix().to_4x4() @ Euler((0, math.radians(-90), 0)).to_matrix().to_4x4()
    st = L.lathe("stutzen_lose", [(0.047, 0.044), (0.055, 0.05), (0.055, 0.112), (0.058, 0.116), (0.058, 0.12), (0.050, 0.122)], segs=40, cap_bot=False, cap_top=False)
    st.data.transform(lage); lose.append(st)
    rg = L.lathe("storz_lose", [(0.04, 0.0), (0.06, 0.0), (0.062, 0.004), (0.062, 0.016), (0.058, 0.02), (0.04, 0.02)], segs=40, cap_bot=False, cap_top=False)
    rg.data.transform(lage @ Matrix.Translation((0, 0, 0.118))); lose_zink.append(rg)
    for o in blindkappe(lage @ Matrix.Translation((0, 0, 0.138)) @ Euler((0, 0, 0.4)).to_matrix().to_4x4()):
        (lose_dicht if o.name.startswith("dichtung") else lose).append(o)
    bz = L.zyl("bruch_innen", 0.05, 0, 0.003, segs=32); bz.data.transform(lage @ Matrix.Translation((0, 0, 0.044))); lose_dicht.append(bz)

# ---------------- Materialien ----------------
def lack():
    b = L.NB("lack")
    x, y, z = b.hoehe_z()
    wolke = b.stufe(b.rausch(4.5, 7, 0.62), 0.40, 0.66)
    rot = L.srgb((122, 18, 13)); dunkel = L.srgb((70, 12, 10))
    farbe = b.mix(b.mathe("MULTIPLY", wolke, 0.9), rot, dunkel)
    farbe = b.mix(b.mathe("MULTIPLY", b.stufe(b.rausch(16, 5, 0.6), 0.55, 0.75), 0.5), farbe, L.srgb((80, 22, 16)))
    # Ausbleichen (Sonne) nach Zustand, oben staerker
    bleich = b.mathe("MULTIPLY", b.stufe(z, 0.42, 0.95), min(0.75, S * 1.05))
    farbe = b.mix(b.mathe("MULTIPLY", bleich, b.stufe(b.rausch(5, 3), 0.3, 0.7)), farbe, L.srgb((160, 74, 64)))
    # feine braune Sprenkel wie Original
    spr = b.stufe(b.rausch(140, 2, 0.5), 0.70 - S * 0.06, 0.76 - S * 0.06)
    farbe = b.mix(b.mathe("MULTIPLY", spr, 0.7), farbe, L.srgb((62, 30, 20)))
    # Abplatzer an Kanten (Kante x Rauschen), Kern rostbraun, Rand Grundierung dunkelgrau
    kn = b.kante(0.006)
    ab = b.mathe("ADD", b.mathe("MULTIPLY", kn, 1.8), b.mathe("MULTIPLY", b.rausch(28, 5, 0.65), 0.55))
    chip = b.stufe(ab, 1.18 - S * 0.42, 1.24 - S * 0.42)
    rost_c, rost_r, _, rost_n = b.scan("rusty_metal_02", 3.0)
    rostkern = b.mix(0.62, rost_c, L.srgb((54, 33, 22)))
    grund = b.mix(b.stufe(ab, 1.26 - S * 0.42, 1.36 - S * 0.42), L.srgb((46, 42, 40)), rostkern)
    farbe = b.mix(chip, farbe, grund)
    # Rostlaeufer unter den Schrauben/Flansch und am Stutzen (gestreckt in z)
    laeufer = b.mathe("MULTIPLY", b.stufe(b.rausch(1.0, 4, 0.6, vek=b.vek((26, 26, 1.6))), 0.55 - S * 0.12, 0.75), b.stufe(z, 0.40, 0.12))
    laeufer = b.mathe("MULTIPLY", laeufer, min(1.0, 0.2 + 1.3 * S))
    farbe = b.mix(b.mathe("MULTIPLY", laeufer, 0.55), farbe, L.srgb((70, 34, 22)))
    # Spritzschmutz unten, Staub in Mulden oben
    schmutz = b.mathe("MULTIPLY", b.stufe(z, 0.30 + 0.06 * S, 0.09), b.stufe(b.rausch(9, 5), 0.30 - 0.15 * S, 0.62))
    farbe = b.mix(b.mathe("MULTIPLY", schmutz, min(0.95, 0.35 + 0.9 * S)), farbe, L.srgb((56, 46, 36)))
    # Rostfahnen von den Flanschschrauben (kurz, radial unter jeder Schraube)
    ang = b.mathe("ARCTAN2", y, x); fahne = b.stufe(b.mathe("ABSOLUTE", b.mathe("SINE", b.mathe("MULTIPLY", b.mathe("ADD", ang, -0.3927), 4.0))), 0.25, 0.0)
    fahne = b.mathe("MULTIPLY", fahne, b.mathe("MULTIPLY", b.stufe(z, P0 + 0.075, P0 + 0.01), b.stufe(b.rausch(2.0, 3, 0.6, vek=b.vek((30, 30, 2))), 0.4, 0.7)))
    farbe = b.mix(b.mathe("MULTIPLY", fahne, min(0.9, 0.1 + 1.4 * S)), farbe, L.srgb((74, 38, 22)))
    if ZUST in ("zerstoert", "beschaedigt"):   # Rost-/Wasserfahne unter dem offenen Abgang (zerstoert links, beschaedigt rechts)
        sx_ = -1 if ZUST == "zerstoert" else 1
        band = b.mathe("MULTIPLY", b.stufe(b.mathe("ABSOLUTE", b.mathe("ADD", y, b.mathe("MULTIPLY", b.rausch(3, 3), 0.03))), 0.045, 0.01), b.stufe(b.mathe("MULTIPLY", x, sx_), 0.06, 0.09))
        band = b.mathe("MULTIPLY", band, b.stufe(z, ZA + 0.02, ZA - 0.06))
        farbe = b.mix(b.mathe("MULTIPLY", band, 0.85 if sx_ < 0 else 0.55), farbe, L.srgb((60, 34, 22)))
        r_nass = band
    r = b.mathe("ADD", 0.52 + 0.2 * S, b.mathe("MULTIPLY", wolke, 0.12))
    if ZUST in ("zerstoert", "beschaedigt"): r = b.mixf(r_nass, r, 0.12)      # nasse Fahne glaenzt
    r = b.mixf(chip, r, 0.78); r = b.mixf(schmutz, r, 0.9)
    met = b.mathe("MULTIPLY", chip, b.mathe("SUBTRACT", 1.0, b.stufe(ab, 1.26 - S * 0.42, 1.36 - S * 0.42)))
    met = b.mathe("MULTIPLY", met, 0.0)
    _, _, _, pn = b.scan("blue_metal_plate", 4.0)
    hoeh = b.mathe("SUBTRACT", 0.0, chip)          # Abplatzer liegen tiefer
    nrm = b.normal(pn, 0.25, hoeh, 0.35, 0.0015)
    return b.out(farbe, r, met, nrm)

def zink():
    b = L.NB("zink")
    c, r, m, n = b.scan("metal_plate_02", 5.0)
    farbe = b.mix(0.7, c, L.srgb((185, 187, 190)))
    weiss = b.stufe(b.rausch(18, 4), 0.62 - S * 0.15, 0.72 - S * 0.15)    # Weissrost / Oxid
    farbe = b.mix(b.mathe("MULTIPLY", weiss, 0.6), farbe, L.srgb((168, 166, 158)))
    rost = b.stufe(b.rausch(35, 4), 0.78 - S * 0.2, 0.84 - S * 0.2)
    farbe = b.mix(b.mathe("MULTIPLY", rost, S), farbe, L.srgb((90, 52, 30)))
    rr = b.mathe("ADD", 0.5 + 0.2 * S, b.mathe("MULTIPLY", weiss, 0.2))
    return b.out(farbe, rr, b.mathe("SUBTRACT", 0.75, b.mathe("ADD", b.mathe("MULTIPLY", weiss, 0.5), rost)), b.normal(n, 0.4))

def stahl():
    b = L.NB("stahl")
    c, r, m, n = b.scan("rusty_metal_02", 6.0)
    farbe = b.mix(0.8 - S * 0.4, c, L.srgb((140, 140, 142)))
    return b.out(farbe, b.mathe("ADD", r, -0.15 + 0.1 * S), b.mathe("SUBTRACT", 0.85, b.mathe("MULTIPLY", S, 0.4)), b.normal(n, 0.6))

def dicht():
    b = L.NB("dichtung")
    return b.out(L.srgb((28, 26, 24)), 0.85, 0.0)

M_LACK, M_ZINK, M_STAHL, M_DICHT = lack(), zink(), stahl(), dicht()
for o in teile + schrauben + stutzen + [x for x in kappen if x.name.startswith(("kappe", "nocke"))] + lose: o.data.materials.append(M_LACK)
for o in ringe + ketten + [vk_ring] + lose_zink: o.data.materials.append(M_ZINK)
for o in lose_dicht: o.data.materials.append(M_STAHL if o.name.startswith("bruch") else M_DICHT)
vk.data.materials.append(M_STAHL)
for o in kappen:
    if o.name.startswith("dichtung"): o.data.materials.append(M_DICHT)
    elif o.name.startswith("bruch"): o.data.materials.append(M_STAHL)
hyd = L.verbinden(teile + schrauben + stutzen + kappen + ringe + ketten + [vk_ring, vk], "hydrant")

# ---------------- Gehwegplatten 4 x 0,49 m (Original), Fugen mit Erde, Schieberkappe vorn rechts ----------------
platten = []
neig = {"heil": {}, "verwittert": {}, "beschaedigt": {3: (1.2, -0.8)}, "zerstoert": {0: (4.5, 2.0), 1: (3.8, -2.6), 3: (-1.8, 2.5)}}[ZUST]
for i, (cx, cy) in enumerate(((-0.25, -0.25), (0.25, -0.25), (-0.25, 0.25), (0.25, 0.25))):
    pl = L.wuerfel("platte%d" % i, cx - 0.245, cx + 0.245, cy - 0.245, cy + 0.245, 0.0, P0, fase=0.005, segs=2)
    if i in neig:
        rx, ry = neig[i]
        # zerstoert: Platte am Hydrantenfuss angehoben, Drehpunkt an der Aussenkante (keine Senke ins Fugenbett)
        px, py = (cx + 0.245 * (1 if cx > 0 else -1), cy + 0.245 * (1 if cy > 0 else -1)) if ZUST == "zerstoert" else (cx, cy)
        if ZUST == "zerstoert": rx, ry = abs(rx) * (1 if cy < 0 else -1), abs(ry) * (-1 if cx < 0 else 1)
        mw = Matrix.Translation((px, py, 0)) @ Euler((math.radians(rx), math.radians(ry), 0)).to_matrix().to_4x4() @ Matrix.Translation((-px, -py, 0))
        if False: mw = Matrix.Translation((cx, cy, 0)) @ Euler((math.radians(rx), math.radians(ry), 0)).to_matrix().to_4x4() @ Matrix.Translation((-cx, -cy, 0))
        pl.data.transform(mw)
    platten.append(pl)
# Fugenbett (Erde) knapp unter Plattenoberkante
fuge = L.wuerfel("fuge", -0.49, 0.49, -0.49, 0.49, 0.0, P0 - 0.012)
# Schieberkappe (Guss, Zink-grau wie Original) vorn rechts, Mitte (0,3; -0,3)
sk = L.lathe("schieberkappe", [(0.0, 0.0), (0.09, 0.0), (0.09, P0 + 0.006), (0.084, P0 + 0.012), (0.0, P0 + 0.013)], segs=40)
sk.location = (0.3, -0.3, 0); L.anwenden(sk)
# Platte vorn rechts mit Ausschnitt fuer die Kappe
bool_ = L.zyl("aus", 0.094, -0.01, 0.2, segs=40, x=0.3, y=-0.3)
m = platten[1].modifiers.new("b", "BOOLEAN"); m.object = bool_; m.operation = "DIFFERENCE"
bpy.context.view_layer.objects.active = platten[1]; bpy.ops.object.modifier_apply(modifier="b"); bpy.data.objects.remove(bool_)

# Wasser (Lord 18.12. 11:44, Beispielfotos): beschaedigt Rieseln aus der offenen Kupplung rechts + feuchter Fleck,
# zerstoert kraeftiger Austritt am abgerissenen Abgang links -> grosser Nassfleck mit Pfuetze und Spur zur Vorderkante.
NASS = {"beschaedigt": [((0.17, -0.07), (0.13, 0.11), 0.0)], "zerstoert": [((-0.27, -0.1), (0.3, 0.24), 0.0), ((-0.14, -0.36), (0.16, 0.2), 0.0)]}.get(ZUST, [])
def nass(b, x, y):
    if not NASS: return None, None
    m_ = p_ = None
    for (cx, cy), (rx, ry), _ in NASS:
        dx = b.mathe("DIVIDE", b.mathe("SUBTRACT", x, cx), rx); dy = b.mathe("DIVIDE", b.mathe("SUBTRACT", y, cy), ry)
        d = b.mathe("SQRT", b.mathe("ADD", b.mathe("MULTIPLY", dx, dx), b.mathe("MULTIPLY", dy, dy)))
        d = b.mathe("ADD", d, b.mathe("MULTIPLY", b.mathe("SUBTRACT", b.rausch(6, 5, 0.6), 0.5), 0.6))
        mi = b.stufe(d, 1.0, 0.8); pi_ = b.stufe(d, 0.55, 0.42)
        m_ = mi if m_ is None else b.mathe("MAXIMUM", m_, mi); p_ = pi_ if p_ is None else b.mathe("MAXIMUM", p_, pi_)
    return m_, p_

def beton():
    b = L.NB("beton")
    x, y, z = b.hoehe_z()
    c, r, m, n = b.scan("concrete_wall_008", 0.7)
    c = b.mix(0.7, c, L.srgb((128, 128, 128)))
    c = b.mix(b.mathe("MULTIPLY", b.stufe(b.rausch(22, 6, 0.65), 0.3, 0.7), 0.35), c, L.srgb((110, 110, 108)))
    # Original-Ton 133/125/102 (concrete_wall_008, CC0, Welle-9-Lizenz) angleichen
    farbe = b.mix(0.55, c, L.srgb((205, 194, 160)), "MULTIPLY")
    farbe = b.mix(0.45, farbe, L.srgb((150, 141, 116)))
    # Rand-/Fugenschmutz je Platte: Abstand zur naechsten Fuge (Raster 0,5)
    def rand(v):
        f = b.mathe("FRACT", b.mathe("ADD", v, 0.5)); d = b.mathe("MINIMUM", f, b.mathe("SUBTRACT", 1.0, f))
        return b.mathe("MULTIPLY", d, 0.5)
    dx = b.mathe("MINIMUM", rand(b.mathe("MULTIPLY", x, 2.0)), rand(b.mathe("MULTIPLY", y, 2.0)))
    fug = b.mathe("MULTIPLY", b.stufe(dx, 0.025, 0.0), b.stufe(b.rausch(14, 4), 0.3, 0.6))
    farbe = b.mix(b.mathe("MULTIPLY", fug, 0.55 + 0.35 * S), farbe, L.srgb((62, 56, 44)))
    # dunkler Feuchte-/Rostrand um den Hydrantenfuss
    rr = b.n("ShaderNodeVectorMath", operation="LENGTH"); b.link(b.vek((1, 1, 0)), rr.inputs[0])
    ring = b.mathe("MULTIPLY", b.stufe(rr.outputs["Value"], 0.30, 0.17), b.stufe(b.rausch(7, 4), 0.25, 0.6))
    farbe = b.mix(b.mathe("MULTIPLY", ring, 0.45 + 0.3 * S), farbe, L.srgb((84, 58, 40)))
    # Flecken (Kaugummi/Oel) und Verwitterung
    fl = b.stufe(b.rausch(3.5, 3), 0.62 - 0.1 * S, 0.7 - 0.1 * S)
    farbe = b.mix(b.mathe("MULTIPLY", fl, 0.25 + 0.3 * S), farbe, L.srgb((96, 90, 76)))
    # Risse (ab beschaedigt): Voronoi-Kanten
    if S > 0.6:
        vk_ = b.voronoi(1.6, vek=b.vek((1, 1, 1), co=None), feature="DISTANCE_TO_EDGE")
        riss = b.mathe("MULTIPLY", b.stufe(vk_, 0.006, 0.0), b.stufe(b.rausch(3, 3), 0.55 - 0.15 * (S - 0.6) * 3, 0.6 - 0.15 * (S - 0.6) * 3))
        farbe = b.mix(riss, farbe, L.srgb((40, 36, 30)))
        hoeh = b.mathe("SUBTRACT", 0.0, riss)
    else:
        hoeh = b.mathe("SUBTRACT", 0.0, fug)
    rau = b.mathe("ADD", r, 0.05 + 0.08 * S)
    nm_, np_ = nass(b, x, y)
    if nm_ is not None:     # nasser Beton: dunkler, glaenzend; Pfuetze spiegelglatt, Oberflaeche flach
        farbe = b.mix(b.mathe("MULTIPLY", nm_, 0.9), farbe, b.mix(1.0, farbe, L.srgb((118, 118, 120)), "MULTIPLY"))
        farbe = b.mix(b.mathe("MULTIPLY", np_, 0.6), farbe, L.srgb((44, 45, 44)))
        rau = b.mixf(nm_, rau, 0.14); rau = b.mixf(np_, rau, 0.03)
        hoeh = b.mathe("MULTIPLY", hoeh, b.mathe("SUBTRACT", 1.0, np_))
        n_ = b.normal(n, 0.35, hoeh, 0.25, 0.002)
        return b.out(farbe, rau, 0.0, n_)
    return b.out(farbe, rau, 0.0, b.normal(n, 0.35, hoeh, 0.25, 0.002))

def erde():
    b = L.NB("erde")
    c, r, m, n = b.scan("dirt", 3.0)
    moos = b.stufe(b.rausch(12, 5), 0.55 - 0.25 * S, 0.62 - 0.25 * S)
    farbe = b.mix(b.mathe("MULTIPLY", moos, 0.85), b.mix(0.4, c, L.srgb((60, 52, 40)), "MULTIPLY"), L.srgb((52, 60, 26)))
    x, y, z = b.hoehe_z(); nm_, np_ = nass(b, x, y)
    if nm_ is not None:     # nasse Fugen: dunkler Schlamm, glaenzend
        farbe = b.mix(nm_, farbe, b.mix(1.0, farbe, L.srgb((120, 120, 120)), "MULTIPLY"))
        return b.out(farbe, b.mixf(nm_, 0.95, 0.2), 0.0, b.normal(n, 0.7))
    return b.out(farbe, 0.95, 0.0, b.normal(n, 0.7))

def guss():
    b = L.NB("guss")
    c, r, m, n = b.scan("metal_plate_02", 4.0)
    farbe = b.mix(0.72, c, L.srgb((92, 90, 86)))
    rost = b.stufe(b.rausch(10, 4), 0.52 - 0.2 * S, 0.66 - 0.2 * S)
    farbe = b.mix(b.mathe("MULTIPLY", rost, 0.7), farbe, L.srgb((92, 60, 40)))
    # Rippenmuster (Gussdeckel): konzentrische Rillen als Hoehe
    rr = b.n("ShaderNodeVectorMath", operation="LENGTH"); b.link(b.vek((1, 1, 0), versatz=(-0.3, 0.3, 0)), rr.inputs[0])
    rill = b.mathe("SINE", b.mathe("MULTIPLY", rr.outputs["Value"], 160.0))
    farbe = b.mix(b.mathe("MULTIPLY", b.mathe("ADD", rill, 1.0), 0.12), farbe, L.srgb((90, 90, 88)))
    return b.out(farbe, b.mathe("ADD", 0.55, b.mathe("MULTIPLY", rost, 0.3)), b.mathe("SUBTRACT", 0.45, rost), b.normal(n, 0.5, rill, 0.6, 0.0015))

M_BET, M_ERDE, M_GUSS = beton(), erde(), guss()
for p in platten: p.data.materials.append(M_BET)
fuge.data.materials.append(M_ERDE); sk.data.materials.append(M_GUSS)
if ZUST == "zerstoert":   # abgerissene, verbogene Ankerbolzen vorn (Flansch hat sich gehoben)
    for k in range(4, 8):
        w = 2 * math.pi * k / 8 + math.pi / 8
        bz = L.zyl("bolzen_stumpf", 0.0075, P0 - 0.01, P0 + 0.035 + 0.01 * (k % 2), segs=10, x=0.15 * math.cos(w), y=0.15 * math.sin(w))
        bz.rotation_euler = (math.radians(rnd.uniform(-14, 14)), math.radians(rnd.uniform(-14, 14)), 0); bz.data.materials.append(M_GUSS); platten.append(bz)
        ms = L.zyl("mutter_rest", 0.0145, P0, P0 + 0.012, segs=6, x=0.15 * math.cos(w), y=0.15 * math.sin(w)); ms.data.materials.append(M_GUSS); platten.append(ms)
boden_teile = platten + [fuge, sk]
boden = L.verbinden(boden_teile, "boden")

# ---------------- Zerstoert: Hydrant angefahren, schief (bleibt in der Zelle, Lord 16.12. 14:07), Flansch gebrochen ----------------
if ZUST == "zerstoert":
    pv = Vector((0, 0.17, P0))       # kippt nach hinten (glTF -Z) um die hintere Flanschkante
    hyd.data.transform(Matrix.Translation(pv) @ Euler((math.radians(-12.5), math.radians(6.0), 0)).to_matrix().to_4x4() @ Matrix.Translation(-pv))
elif ZUST == "beschaedigt":
    pv = Vector((0, 0.17, P0)); hyd.data.transform(Matrix.Translation(pv) @ Euler((math.radians(-1.6), 0, 0)).to_matrix().to_4x4() @ Matrix.Translation(-pv))

if lose: hyd = L.verbinden([hyd] + lose + lose_zink + lose_dicht, "hydrant")       # lose Kappen backen mit dem Lack des Hydranten
# ---------------- Backen + Export ----------------
TEX = os.path.join(os.path.dirname(OUT), "tex_" + ID)
for o, g in ((hyd, BG), (boden, BG)):
    L.uv_atlas(o)
    L.backen(o, g, TEX, "%s_%s" % (ID, o.name))
wurzel = bpy.data.objects.new(ID, None); sc.collection.objects.link(wurzel)
hyd.parent = wurzel; boden.parent = wurzel; hyd.name = ID + "_hydrant"; boden.name = ID + "_boden"
L.kollision_box(ID + "-colonly", -0.5, 0.5, -0.5, 0.5, 0.0, P0, wurzel)
c2 = L.kollision_box(ID + "_saeule-colonly", -0.13, 0.13, -0.13, 0.13, P0, 0.99, wurzel)
# Marker fuer den VFX-Thread (Partikel, kein Fluid): Position + Richtung (glTF: x, y oben, z vorn)
def marker(name, pos, richtung, staerke):
    e = bpy.data.objects.new(name, None); sc.collection.objects.link(e); e.location = pos; e.parent = wurzel
    rv = Vector(richtung).normalized()
    e["vfx"] = "wasser"; e["staerke"] = staerke; e["richtung_gltf"] = [round(rv.x, 3), round(rv.z, 3), round(-rv.y, 3)]; e["richtung"] = e["richtung_gltf"]
    e.rotation_mode = "QUATERNION"; e.rotation_quaternion = rv.to_track_quat("Y", "Z")    # Blender +Y = glTF -Z zeigt in Strahlrichtung
    return e
if ZUST == "zerstoert":
    km = Matrix.Translation(Vector((0, 0.17, P0))) @ Euler((math.radians(-12.5), math.radians(6.0), 0)).to_matrix().to_4x4() @ Matrix.Translation(-Vector((0, 0.17, P0)))
    marker("wasser_austritt", km @ Vector((-0.128, 0.0, ZA)), km.to_3x3() @ Vector((-1.0, -0.25, 0.25)), "stark")
elif ZUST == "beschaedigt":
    marker("wasser_tropfen", Vector((0.214, -0.003, ZA - 0.03)), (0.2, -0.05, -1.0), "leicht")
WASSER = {"zerstoert": {"knoten": "wasser_austritt", "staerke": "stark", "nass_decal": True},
          "beschaedigt": {"knoten": "wasser_tropfen", "staerke": "leicht", "nass_decal": True}}.get(ZUST)
L.export(OUT, wurzel, dict(**({"wasser": WASSER} if WASSER else {}), block_masse=[1, 1, 1], zustand=ZUST, funktion="statisch", textur_quelle="cc0:concrete_wall_008+rusty_metal_02+metal_plate_02+blue_metal_plate+dirt (Poly Haven), Lack eigen nach Original 110/14/10",
                           quelle="Remaster BB4 (alte ID Welle 9, Look behalten)", bb4="h01"))
print("FERTIG", OUT)
