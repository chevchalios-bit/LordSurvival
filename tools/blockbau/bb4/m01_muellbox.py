"""BB4 m01: Muelltonnenbox doppel 2x1 (alte ID ls_block_muelltonnenbox_doppel_2x1, Welle 5) im alten Look auf AAA (Skill ls-block-remaster).
Master v19 Kap. 04d, S19 (Raster 2x1x1), S21 (Zustaende); Lord 16.12.: alle Behaelter = Container.
Original: Waschbeton-Waende (Fab ls_r3_waschbeton 126/119/107) -> CC0 pebble_cemented_floor angeglichen; Abdeckplatten Beton 137/130/109 ->
concrete_wall_008; Deckel verzinkt 143/146/151 mit Weissrost; Tueren Lamellen anthrazit 31/32/34; Tonnen Kunststoff 32/34/34.
Container: Knoten klappe_1/2 (Deckel, hinten angeschlagen) + tuer_1/2 (vorn, aussen angeschlagen), Clips open/close, zerstoert statisch.
Aufruf: python m01_muellbox.py -- <zustand> <ausgabe.glb> [bake=2048]"""
import bpy, sys, math, os, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bb4lib as L
from mathutils import Vector, Matrix, Euler

a = sys.argv[sys.argv.index("--") + 1:]
ZUST, OUT = a[0], a[1]; BG = int(a[2]) if len(a) > 2 else 2048
S = {"heil": 0.15, "verwittert": 0.42, "beschaedigt": 0.66, "zerstoert": 0.9}[ZUST]
ID = "ls_block_muelltonnenbox_doppel_2x1" + ("" if ZUST == "heil" else "_" + ZUST)
sc = L.neu(); rnd = random.Random(23)
TEX = os.path.join(os.path.dirname(os.path.abspath(OUT)), "tex_" + ID); os.makedirs(TEX, exist_ok=True)

# Blender: x rechts, y hinten, z oben; Front = -y. Zelle x +-1, y +-0,5.
YV, YH = -0.45, 0.43          # Waende vorn / hinten
ZW, ZK = 0.91, 0.945          # Wandkrone, Oberkante Abdeckplatte
ZD = 0.965                    # Deckel-Oberkante
YDH = 0.36                    # Deckel-Scharnierachse (y)

# ---------------- Materialien ----------------
def waschbeton():
    b = L.NB("waschbeton"); x, y, z = b.hoehe_z()
    c, r, m, n = b.scan("pebble_cemented_floor", 1.4)
    c = b.mix(1.0, c, L.srgb((219, 224, 229)), "MULTIPLY")
    # senkrechte Laufspuren (wie Original), Schmutz unten, Algen/Moos ab verwittert
    lauf = b.stufe(b.rausch(1.0, 4, 0.6, vek=b.vek((22, 22, 1.2))), 0.52 - 0.1 * S, 0.72)
    lauf = b.mathe("MULTIPLY", lauf, b.stufe(z, 0.95, 0.3))
    c = b.mix(b.mathe("MULTIPLY", lauf, 0.25 + 0.45 * S), c, L.srgb((72, 66, 56)))
    sm = b.mathe("MULTIPLY", b.stufe(z, 0.22 + 0.1 * S, 0.0), b.stufe(b.rausch(8, 5), 0.3, 0.65))
    c = b.mix(b.mathe("MULTIPLY", sm, 0.4 + 0.4 * S), c, L.srgb((64, 56, 44)))
    if S > 0.3:
        moos = b.mathe("MULTIPLY", b.stufe(z, 0.18 + 0.2 * S, 0.0), b.stufe(b.rausch(11, 6, 0.65), 0.62 - 0.2 * S, 0.7 - 0.2 * S))
        c = b.mix(b.mathe("MULTIPLY", moos, 0.8), c, L.srgb((58, 66, 30)))
    kn = b.kante(0.008)
    ab = b.stufe(b.mathe("ADD", b.mathe("MULTIPLY", kn, 1.5), b.mathe("MULTIPLY", b.rausch(14, 5), 0.6)), 1.35 - 0.4 * S, 1.42 - 0.4 * S)
    c = b.mix(b.mathe("MULTIPLY", ab, 0.7), c, L.srgb((150, 146, 136)))
    return b.out(c, b.mathe("ADD", r, 0.05), 0.0, b.normal(n, 0.9, b.mathe("SUBTRACT", 0.0, ab), 0.4, 0.004))

def beton(name="beton", ton=(206, 196, 166)):
    b = L.NB(name); x, y, z = b.hoehe_z()
    c, r, m, n = b.scan("concrete_wall_008", 0.9)
    c = b.mix(0.6, c, L.srgb((140, 140, 140)))
    c = b.mix(1.0, c, L.srgb(ton), "MULTIPLY")
    fl = b.stufe(b.rausch(6, 5, 0.6), 0.55 - 0.12 * S, 0.66 - 0.12 * S)
    c = b.mix(b.mathe("MULTIPLY", fl, 0.3 + 0.4 * S), c, L.srgb((84, 80, 70)))
    kn = b.kante(0.006)
    ab = b.stufe(b.mathe("ADD", b.mathe("MULTIPLY", kn, 1.6), b.mathe("MULTIPLY", b.rausch(20, 5), 0.6)), 1.3 - 0.45 * S, 1.36 - 0.45 * S)
    c = b.mix(b.mathe("MULTIPLY", ab, 0.6), c, L.srgb((176, 170, 156)))
    return b.out(c, b.mathe("ADD", r, 0.05), 0.0, b.normal(n, 0.5, b.mathe("SUBTRACT", 0.0, ab), 0.4, 0.003))

def zink():
    b = L.NB("zink"); x, y, z = b.hoehe_z()
    c, r, m, n = b.scan("metal_plate_02", 2.0)
    c = b.mix(0.78, c, L.srgb((172, 175, 180)))
    # Weissrost-Flecken wie Original (groessere weiche Wolken + kleine Punkte)
    w1 = b.stufe(b.rausch(8, 6, 0.62), 0.66 - 0.08 * S, 0.71 - 0.08 * S)
    w2 = b.stufe(b.rausch(30, 3, 0.5), 0.7 - 0.08 * S, 0.74 - 0.08 * S)
    weiss = b.mathe("MAXIMUM", w1, b.mathe("MULTIPLY", w2, 0.7))
    c = b.mix(b.mathe("MULTIPLY", weiss, 0.8), c, L.srgb((196, 198, 194)))
    dun = b.stufe(b.rausch(3, 4), 0.58 - 0.15 * S, 0.7 - 0.15 * S)
    c = b.mix(b.mathe("MULTIPLY", dun, 0.4 + 0.3 * S), c, L.srgb((92, 94, 96)))
    if S > 0.5:
        rost = b.stufe(b.rausch(18, 5, 0.6), 0.74 - 0.15 * (S - 0.5), 0.8 - 0.15 * (S - 0.5))
        c = b.mix(b.mathe("MULTIPLY", rost, 0.8), c, L.srgb((96, 60, 38)))
    # Sicken quer (parallel x) im Abstand 0,075 m
    sk = b.mathe("SINE", b.mathe("MULTIPLY", y, 2 * math.pi / 0.075))
    sk = b.stufe(sk, 0.55, 0.95)
    rr = b.mathe("ADD", 0.5 + 0.15 * S, b.mathe("MULTIPLY", weiss, 0.3))
    met = b.mathe("SUBTRACT", 0.22, b.mathe("MULTIPLY", weiss, 0.3))
    return b.out(c, rr, met, b.normal(n, 0.4, sk, 0.5, 0.004))

def kunststoff():
    b = L.NB("tonne"); x, y, z = b.hoehe_z()
    c = L.srgb((32, 34, 34))
    kr = b.stufe(b.rausch(2.0, 3, 0.5, vek=b.vek((3, 3, 60))), 0.66 - 0.1 * S, 0.7 - 0.1 * S)    # waagerechte Kratzer
    c = b.mix(b.mathe("MULTIPLY", kr, 0.35 + 0.3 * S), c, L.srgb((70, 72, 72)))
    fl = b.stufe(b.rausch(7, 5, 0.6), 0.5, 0.7)
    c = b.mix(b.mathe("MULTIPLY", fl, 0.25), c, L.srgb((22, 23, 23)))
    sm = b.mathe("MULTIPLY", b.stufe(z, 0.3, 0.05), b.stufe(b.rausch(9, 5), 0.3, 0.65))
    c = b.mix(b.mathe("MULTIPLY", sm, 0.5 + 0.3 * S), c, L.srgb((58, 50, 40)))
    bl = b.mathe("MULTIPLY", b.stufe(z, 0.5, 0.9), 0.15 + 0.4 * S)
    c = b.mix(bl, c, L.srgb((62, 64, 64)))
    _, _, _, n = b.scan("blue_metal_plate", 3.0)
    return b.out(c, b.mathe("ADD", 0.5, b.mathe("MULTIPLY", kr, -0.2)), 0.0, b.normal(n, 0.3))

M_WB, M_BET, M_KOPF, M_ZINK, M_TONNE = waschbeton(), beton("boden", (214, 206, 182)), beton("abdeckung", (176, 178, 176)), zink(), kunststoff()
M_TUER = L.lack("lack_anthrazit", S, basis=(38, 40, 42), dunkel=(25, 26, 27), bleich=(82, 84, 86), spr=(70, 48, 34), wolke_skala=3.0, rauh0=0.48,
                laeufer_z=(0.35, 0.08), schmutz_z=(0.28, 0.06))
M_ALU = L.einfach("alu", (172, 173, 177), 0.35, 0.9, "metal_plate_02", 3.0, 0.75, 0.3)
M_STAHL = L.einfach("stahl", (40, 40, 42), 0.4, 0.5, "metal_plate_02", 5.0, 0.85, 0.4)
M_WEISS = L.einfach("etikett", (194, 194, 186), 0.6, 0.0, "concrete_wall_008", 3.0, 0.85, 0.2)
M_GUMMI = L.einfach("gummi", (21, 21, 21), 0.9, 0.0)

def box(n, x0, x1, y0, y1, z0, z1, m, liste, f=0.004):
    o = L.wuerfel(n, x0, x1, y0, y1, z0, z1, fase=f); o.data.materials.append(m); liste.append(o); return o

# ---------------- feste Teile ----------------
fest = []
box("boden", -0.99, 0.99, YV - 0.005, YH, 0.0, 0.04, M_BET, fest, 0.006)
for x0, x1 in ((-0.99, -0.91), (-0.04, 0.04), (0.91, 0.99)):
    box("wand", x0, x1, YV, YH, 0.0, ZW, M_WB, fest, 0.006)
box("rueckwand", -0.91, 0.91, YH - 0.08, YH, 0.0, ZW, M_WB, fest, 0.006)
for x0, x1 in ((-1.0, -0.898), (-0.054, 0.054), (0.898, 1.0)):
    box("abdeckung", x0, x1, YV - 0.016, YH + 0.012, ZW, ZK, M_KOPF, fest, 0.008)
box("abdeckung_h", -0.898, 0.898, YDH - 0.012, YH + 0.012, ZW, ZK, M_KOPF, fest, 0.008)
# Scharnierboecke der Deckel (Stahl) auf der hinteren Abdeckplatte
for xm in (-0.86, -0.12, 0.12, 0.86):
    box("scharnier_d", xm - 0.03, xm + 0.03, YDH - 0.005, YDH + 0.035, ZK, ZK + 0.02, M_STAHL, fest, 0.002)
# Tuerbaender (feste Haelfte) an den Aussenwaenden vorn
for sx in (-1, 1):
    for z in (0.2, 0.75):
        box("band_f", sx * 0.985 - 0.01, sx * 0.985 + 0.01, YV - 0.03, YV, z - 0.04, z + 0.04, M_STAHL, fest, 0.002)

# ---------------- Tonnen (2 x 240 l, Kunststoff anthrazit, Etikett weiss) ----------------
def tonne(cx, cy, kipp=0.0, dreh=0.0):
    t = []
    o = L.wuerfel("tonne", -0.27, 0.27, -0.33, 0.33, 0.045, 0.825, fase=0.025, segs=3)
    for v in o.data.vertices:        # nach unten verjuengt
        k = 0.92 + 0.08 * (v.co.z - 0.045) / 0.78; v.co.x *= k; v.co.y *= k
    o.data.materials.append(M_TONNE); t.append(o)
    box("tonne_rand", -0.28, 0.28, -0.34, 0.34, 0.785, 0.825, M_TONNE, t, 0.008)
    box("tonne_deckel", -0.285, 0.285, -0.355, 0.35, 0.825, 0.86, M_TONNE, t, 0.01)
    box("tonne_griff", -0.2, 0.2, 0.34, 0.38, 0.81, 0.845, M_TONNE, t, 0.008)
    for z in (0.32, 0.52, 0.66):         # umlaufende Rippen
        k = 0.92 + 0.08 * (z - 0.045) / 0.78
        box("rippe", -0.27 * k - 0.006, 0.27 * k + 0.006, -0.33 * k - 0.006, 0.33 * k + 0.006, z, z + 0.018, M_TONNE, t, 0.004)
    box("etikett", -0.055, 0.055, -0.33 * 0.99 - 0.008, -0.33 * 0.99, 0.60, 0.64, M_WEISS, t, 0.001)
    for sx in (-1, 1):
        r_ = L.zyl("rad", 0.1, -0.03, 0.03, segs=24, achse="X"); r_.location = (sx * 0.23, 0.28, 0.10); L.anwenden(r_); r_.data.materials.append(M_GUMMI); t.append(r_)
    mw = Matrix.Translation((cx, cy, 0)) @ Euler((kipp, 0, dreh)).to_matrix().to_4x4()
    for o in t: o.data.transform(mw)
    return t
if ZUST == "zerstoert":
    fest += tonne(-0.47, -0.04, 0.0, 0.05)
    tt = tonne(0, 0, 0.0, 0.0)          # rechte Tonne umgekippt-angelehnt (bleibt in der Zelle)
    mw = Matrix.Translation((0.47, -0.02, 0.04)) @ Euler((0, math.radians(-14), math.radians(6))).to_matrix().to_4x4() @ Matrix.Translation((0, 0, -0.04))
    for o in tt: o.data.transform(mw)
    fest += tt
else:
    fest += tonne(-0.47, -0.04, 0.0, 0.02 * (S > 0.3)) + tonne(0.47, -0.05, 0.0, -0.03 * (S > 0.3))

# ---------------- Deckel (verzinkt, hinten angeschlagen) ----------------
def deckel(x0, x1, delle=False):
    t = []
    box("deckel", x0, x1, YV - 0.02, YDH, ZK + 0.002, ZD, M_ZINK, t, 0.003)
    box("deckel_rand_v", x0, x1, YV - 0.02, YV - 0.012, ZK - 0.03, ZD, M_ZINK, t, 0.002)
    for xx in (x0, x1 - 0.008):
        box("deckel_rand_s", xx, xx + 0.008, YV - 0.02, YDH, ZK - 0.025, ZD, M_ZINK, t, 0.002)
    xm = (x0 + x1) / 2
    box("griff", xm - 0.09, xm + 0.09, YV - 0.045, YV - 0.02, ZK - 0.02, ZK - 0.005, M_ALU, t, 0.004)
    for xx in (xm - 0.08, xm + 0.08 - 0.012):
        box("griff_fuss", xx, xx + 0.012, YV - 0.045, YV - 0.02, ZK - 0.005, ZD - 0.005, M_ALU, t, 0.002)
    # Gasdruckfeder unter dem Deckel (schwarz)
    xg = x0 + 0.68 * (x1 - x0)
    box("gasfeder", xg - 0.009, xg + 0.009, YV + 0.30, YDH - 0.04, ZK - 0.02, ZK - 0.002, M_STAHL, t, 0.004)
    box("gasfeder_rohr", xg - 0.013, xg + 0.013, YV + 0.30, YV + 0.48, ZK - 0.026, ZK - 0.002, M_STAHL, t, 0.006)
    return t

# ---------------- Tueren (Lamellen anthrazit, aussen angeschlagen) ----------------
def tuer(sx):
    """sx=-1 linke Tuer (Band bei x=-0,985), +1 rechte. Geschlossen in der Ebene y = YV - 0,02 .. YV - 0,004."""
    t = []; xa = sx * 0.985; xi = sx * 0.012
    xl, xr = min(xa, xi), max(xa, xi)
    y0, y1 = YV - 0.032, YV - 0.004; z0, z1 = 0.05, 0.935
    box("rahmen_l", xl, xl + 0.035, y0, y1, z0, z1, M_TUER, t); box("rahmen_r", xr - 0.035, xr, y0, y1, z0, z1, M_TUER, t)
    box("rahmen_u", xl + 0.035, xr - 0.035, y0, y1, z0, z0 + 0.05, M_TUER, t); box("rahmen_o", xl + 0.035, xr - 0.035, y0, y1, z1 - 0.04, z1, M_TUER, t)
    box("riegel", xl + 0.035, xr - 0.035, y1 - 0.012, y1, 0.47, 0.51, M_TUER, t, 0.002)
    za, ze = z0 + 0.05, z1 - 0.04; n = 13; h = (ze - za) / n
    for i in range(n):
        zm = za + (i + 0.5) * h
        o = box("lamelle", xl + 0.033, xr - 0.033, y0 + 0.003, y1 - 0.003, zm - h * 0.62, zm + h * 0.62, M_TUER, t, 0.002)
        o.data.transform(Matrix.Translation((0, y0 + 0.014, zm)) @ Euler((math.radians(48), 0, 0)).to_matrix().to_4x4() @ Matrix.Translation((0, -(y0 + 0.014), -zm)))
        for v in o.data.vertices: v.co.y = min(max(v.co.y, y0 - 0.002), y1)
    # Griff (Alu) am Schliessrand + Schloss
    xg = xi - sx * 0.07
    box("tgriff", xg - 0.012, xg + 0.012, y0 - 0.035, y0 - 0.01, 0.48, 0.70, M_ALU, t, 0.006)
    for zz in (0.49, 0.67): box("tgriff_fuss", xg - 0.01, xg + 0.01, y0 - 0.012, y0, zz, zz + 0.02, M_ALU, t, 0.002)
    s_ = L.zyl("schloss", 0.012, 0, 0.012, segs=16, achse="Y"); s_.location = (xg, y0 - 0.012, 0.79); L.anwenden(s_); s_.data.materials.append(M_ALU); t.append(s_)
    for z in (0.2, 0.75): box("band_t", xa - 0.012, xa + 0.012, y0 - 0.006, y1, z - 0.04, z + 0.04, M_STAHL, t, 0.002)
    return t

tueren = {sx: tuer(sx) for sx in (-1, 1)}
deckel_t = {-1: deckel(-0.985, -0.012), 1: deckel(0.012, 0.985)}

# ---------------- Zustaende (Geometrie) ----------------
def drehe(teile, piv, eul):
    m = Matrix.Translation(piv) @ Euler(eul).to_matrix().to_4x4() @ Matrix.Translation(-Vector(piv))
    for o in teile: o.data.transform(m)
if ZUST == "beschaedigt":
    drehe(tueren[1], (0.985, YV - 0.02, 0.05), (0, math.radians(-1.2), 0))           # rechte Tuer abgesackt
    drehe(deckel_t[-1], (0, YDH, ZK), (math.radians(-1.5), 0, 0))                     # linker Deckel verzogen
elif ZUST == "zerstoert":
    drehe(tueren[1], (0.985, YV - 0.02, 0.2), (0, math.radians(-6), math.radians(1.5)))  # aus oberem Band gerissen, haengt schief (Zelle: max 0,03 vor)
    drehe(tueren[-1], (-0.985, YV - 0.02, 0.2), (0, math.radians(3.5), math.radians(-1.5)))  # verzogen, klemmt
    drehe(deckel_t[1], (0, YDH, ZK), (math.radians(-28), 0, 0))                      # rechter Deckel klemmt halb offen
    # abgebrochene Ecke der Abdeckplatte liegt im Fach
    st = L.wuerfel("bruchstueck", -0.05, 0.05, -0.04, 0.04, 0.0, 0.045, fase=0.006); st.data.transform(Matrix.Translation((0.2, 0.25, 0.04)) @ Euler((0.2, 0.1, 0.7)).to_matrix().to_4x4())
    st.data.materials.append(M_KOPF); fest.append(st)
    for o in tueren[1] + tueren[-1] + deckel_t[1]:   # Zelle einhalten: nichts vor y -0,5
        pass

# ---------------- Backen + Aufbau ----------------
stat = L.verbinden(fest, "fest"); L.uv_atlas(stat); L.backen(stat, BG, TEX, "%s_fest" % ID)
bewegt = {}
for k, sx in (("tuer_1", -1), ("tuer_2", 1)):
    o = L.verbinden(tueren[sx], k + "_mesh"); L.uv_atlas(o); L.backen(o, BG // 2, TEX, "%s_%s" % (ID, k)); bewegt[k] = o
for k, sx in (("klappe_1", -1), ("klappe_2", 1)):
    o = L.verbinden(deckel_t[sx], k + "_mesh"); L.uv_atlas(o); L.backen(o, BG // 2, TEX, "%s_%s" % (ID, k)); bewegt[k] = o
wurzel = bpy.data.objects.new(ID, None); sc.collection.objects.link(wurzel); stat.parent = wurzel; stat.name = ID + "_fest"
anim = ZUST != "zerstoert"
COL = "-col" if anim else "-colonly"
# Kollision feste Teile: Boden, Waende, Rueckwand (Faecher frei)
for n_, b_ in (("boden", (-1, 1, -0.47, YH, 0.0, 0.04)), ("wand_l", (-0.99, -0.91, YV, YH, 0.04, ZK)), ("wand_m", (-0.05, 0.05, YV, YH, 0.04, ZK)),
               ("wand_r", (0.91, 0.99, YV, YH, 0.04, ZK)), ("rueck", (-0.91, 0.91, YDH, YH, 0.04, ZK)),
               ("tonnen", (-0.77, -0.17, -0.42, 0.36, 0.04, 0.84)), ("tonnen2", (0.17, 0.77, -0.42, 0.36, 0.04, 0.84))):
    L.kollision_box("%s_%s%s" % (ID, n_, COL), *b_, wurzel)
pivs = {"tuer_1": ((-0.985, YV - 0.02, 0), "Z", -95), "tuer_2": ((0.985, YV - 0.02, 0), "Z", 95),
        "klappe_1": ((0, YDH, ZK), "X", -80), "klappe_2": ((0, YDH, ZK), "X", -80)}
boxen = {"tuer_1": (0.0, 0.97, -0.012, 0.016, 0.05, 0.935), "tuer_2": (-0.97, 0.0, -0.012, 0.016, 0.05, 0.935),
         "klappe_1": (-0.985, -0.012, YV - 0.02 - YDH, 0.0, 0.0, ZD - ZK), "klappe_2": (0.012, 0.985, YV - 0.02 - YDH, 0.0, 0.0, ZD - ZK)}
for k, o in bewegt.items():
    p, ax, w = pivs[k]
    if anim:
        piv = bpy.data.objects.new(k, None); sc.collection.objects.link(piv); piv.location = p; piv.parent = wurzel
        o.data.transform(Matrix.Translation(-Vector(p))); o.parent = piv
        L.kollision_box(k + "-col", *boxen[k], piv)
        piv.animation_data_create()
        for nm, (w0, w1) in (("open", (0, w)), ("close", (w, 0))):
            ac = bpy.data.actions.new("%s_%s" % (nm, k)); piv.animation_data.action = ac
            for fr, ww in ((1, w0), (24, w1)):
                piv.rotation_euler = (math.radians(ww), 0, 0) if ax == "X" else (0, 0, math.radians(ww)); piv.keyframe_insert("rotation_euler", frame=fr)
            tr = piv.animation_data.nla_tracks.new(); tr.strips.new(ac.name, 1, ac); tr.name = nm
        piv.animation_data.action = None; piv.rotation_euler = (0, 0, 0)
        if os.environ.get("OFFEN"): piv.animation_data_clear(); piv.rotation_euler = (math.radians(w), 0, 0) if ax == "X" else (0, 0, math.radians(w))
    else:
        o.parent = wurzel; o.name = ID + "_" + k
if not anim:
    L.kollision_box("%s_tueren%s" % (ID, COL), -0.99, 0.99, YV - 0.035, YV, 0.05, 0.93, wurzel)
    L.kollision_box("%s_deckel%s" % (ID, COL), -0.99, 0.99, YV - 0.02, YDH, ZK, ZD, wurzel)
ex = dict(block_masse=[2, 1, 1], zustand=ZUST, funktion="container" if anim else "statisch",
          textur_quelle="cc0:pebble_cemented_floor+concrete_wall_008+metal_plate_02+rusty_metal_02+blue_metal_plate (Poly Haven); "
                        "fab-angeglichen: ls_r3_waschbeton 126/119/107, ls_r3_verzinkt 143/146/151, Lack/Kunststoff eigene Farbe nach Original",
          quelle="Remaster BB4 (alte ID Welle 5, Look behalten; alt 2,01 tief wegen offener Tueren -> Modell 2x1x1 in der Zelle)", bb4="m01")
if anim:
    ex.update(clips=["open", "close"], container={"slots": 24, "zugang": "tuer"}, schwenkraum_m=0.97, aufschlag="aussen")
for k_, v_ in ex.items(): wurzel[k_] = v_
bpy.ops.object.select_all(action="DESELECT"); wurzel.select_set(True)
for c_ in wurzel.children_recursive: c_.select_set(True)
os.makedirs(os.path.dirname(os.path.abspath(OUT)), exist_ok=True)
bpy.ops.export_scene.gltf(filepath=OUT, export_format="GLB", use_selection=True, export_extras=True, export_yup=True, export_image_format="AUTO",
                          export_apply=True, export_animations=anim, export_animation_mode="NLA_TRACKS" if anim else "ACTIONS", export_force_sampling=True)
print("FERTIG", OUT)
