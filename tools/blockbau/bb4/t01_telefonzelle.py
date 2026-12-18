"""BB4 t01: Telefonzelle 1x2 (alte ID ls_block_telefonzelle_rabenpost_1x2, Welle 9) im alten Look auf AAA (Skill ls-block-remaster).
Master v19 Kap. 04d, S19 (Raster 1x2x1: alt war 1,04 tief -> in die Zelle), S21 (Zustaende). Tuer = Teil "blatt" mit Clips open/close,
zerstoert statisch. Lack Original 135/96/12 (Fab-Normal + eigene Farbe) -> eigener Lack auf CC0; Beton concrete_wall_008 (CC0, Original);
Schild/Tasten = eigene Grafik aus dem Original-Atlas (Welle 9, eigene Erstellung).
Aufruf: python t01_telefonzelle.py -- <zustand> <ausgabe.glb> [bake=2048]"""
import bpy, sys, math, os, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bb4lib as L
from mathutils import Vector, Matrix, Euler

a = sys.argv[sys.argv.index("--") + 1:]
ZUST, OUT = a[0], a[1]; BG = int(a[2]) if len(a) > 2 else 2048
S = {"heil": 0.15, "verwittert": 0.42, "beschaedigt": 0.66, "zerstoert": 0.9}[ZUST]
ID = "ls_block_telefonzelle_rabenpost_1x2" + ("" if ZUST == "heil" else "_" + ZUST)
sc = L.neu(); rnd = random.Random(11)
TEX = os.path.join(os.path.dirname(os.path.abspath(OUT)), "tex_" + ID); os.makedirs(TEX, exist_ok=True)
QD = "/home/user/bb4/q/"

# Masse (Blender: x rechts, y hinten, z oben; Front = -y). Zelle +-0,5.
H0, HS = 0.07, 1.80          # Sockel-Oberkante, Oberkante Rahmen
PO = 0.055                   # Pfostenquerschnitt
XI = 0.5 - 0.012             # Aussenkante Pfosten (1,2 cm Luft zur Zellgrenze)

M_LACK = L.lack("lack_gelb", S, basis=(156, 112, 16), dunkel=(124, 86, 12), bleich=(176, 146, 78), spr=(84, 50, 20), wolke_skala=3.0, spr_dichte=0.05,
                rauh0=0.45, laeufer_z=(0.55, 0.12), schmutz_z=(0.45, 0.08))
M_ANTH = L.lack("lack_anthrazit", S * 0.8, basis=(38, 40, 40), dunkel=(26, 27, 27), bleich=(70, 72, 72), spr=(60, 42, 30), wolke_skala=3.0, rauh0=0.5)
M_BETON = L.einfach("beton", (150, 141, 116), 0.85, 0.0, "concrete_wall_008", 0.9, 0.55, 0.4)
M_EDEL = L.einfach("edelstahl", (196, 196, 198), 0.38, 0.7, "metal_plate_02", 3.0, 0.75, 0.3)
M_KUNST = L.einfach("kunststoff", (30, 33, 33), 0.55, 0.0)
M_GUMMI = L.einfach("gummi", (20, 20, 20), 0.85, 0.0)
M_BILD = L.einfach("bildschirm", (12, 14, 15), 0.18, 0.0)

def riffel():
    b = L.NB("riffelblech")
    c, r, m, n = b.scan("metal_plate_02", 3.0)
    # Traenenblech: gedrehtes Rautengitter -> Hoehe
    v = b.vek((22, 22, 22))
    sep = b.n("ShaderNodeSeparateXYZ"); b.link(v, sep.inputs[0])
    u_ = b.mathe("ADD", sep.outputs["X"], sep.outputs["Y"]); w_ = b.mathe("SUBTRACT", sep.outputs["X"], sep.outputs["Y"])
    fu = b.mathe("SUBTRACT", b.mathe("FRACT", u_), 0.5); fw = b.mathe("SUBTRACT", b.mathe("FRACT", w_), 0.5)
    tr = b.stufe(b.mathe("ADD", b.mathe("MULTIPLY", b.mathe("ABSOLUTE", fu), 3.0), b.mathe("ABSOLUTE", fw)), 0.45, 0.25)
    farbe = b.mix(0.55, c, L.srgb((84, 88, 90)))
    dreck = b.stufe(b.rausch(6, 5), 0.42 - 0.2 * S, 0.62 - 0.2 * S)
    farbe = b.mix(b.mathe("MULTIPLY", dreck, 0.75), farbe, L.srgb((58, 50, 40)))
    farbe = b.mix(b.mathe("MULTIPLY", tr, 0.25), farbe, L.srgb((120, 124, 126)))
    return b.out(farbe, b.mathe("ADD", 0.45, b.mathe("MULTIPLY", dreck, 0.4)), b.mathe("SUBTRACT", 0.8, dreck), b.normal(n, 0.3, tr, 0.6, 0.002))
M_RIFFEL = riffel()

rahmen, blatt_teile, glas, sonst = [], [], [], []
def box(n, x0, x1, y0, y1, z0, z1, m, liste, fase=0.004):
    o = L.wuerfel(n, x0, x1, y0, y1, z0, z1, fase=fase); o.data.materials.append(m); liste.append(o); return o

# Sockel (Beton) + Riffelboden
box("sockel", -0.5 + 0.004, 0.5 - 0.004, -0.5 + 0.004, 0.5 - 0.004, 0.0, H0, M_BETON, rahmen, 0.012)
box("boden", -XI + PO, XI - PO, -XI + PO, XI - PO, H0, H0 + 0.006, M_RIFFEL, rahmen, 0.0)
# 4 Eckpfosten + Tuerpfosten-Anschlag
for sx in (-1, 1):
    for sy in (-1, 1):
        box("pfosten", sx * XI - (PO if sx > 0 else 0), sx * XI + (0 if sx > 0 else PO), sy * XI - (PO if sy > 0 else 0), sy * XI + (0 if sy > 0 else PO), H0, HS, M_LACK, rahmen)
# Seiten (x = +-) und Rueckwand (y = +): Brustblech unten, Riegel bei 1,0 m, Kopfriegel, Glas dazwischen; Rueckwand geschlossen (Apparat)
for sx in (-1, 1):
    x0, x1 = (sx * XI - 0.03, sx * XI) if sx > 0 else (sx * XI, sx * XI + 0.03)
    box("brust", x0, x1, -XI + PO, XI - PO, H0, 0.10, M_LACK, rahmen, 0.003)
    box("riegel", x0 - 0.005 * sx, x1 - 0.005 * sx, -XI + PO, XI - PO, 0.98, 1.03, M_LACK, rahmen, 0.004)
    box("kopf", x0, x1, -XI + PO, XI - PO, 1.70, HS, M_LACK, rahmen, 0.004)
box("rueckwand", -XI + PO, XI - PO, XI - 0.03, XI, H0, HS, M_LACK, rahmen, 0.003)
# kopf_vorn entfaellt: Tuer reicht bis unter die Blende (wie Original)
# box("kopf_vorn", -XI + PO, XI - PO, -XI, -XI + 0.03, 1.70, HS, M_LACK, rahmen, 0.004)
# Dachkranz: Schildband anthrazit rundum mit Schild TELEFON vorn/hinten/seitlich, Dachdeckel mit Ueberstand bis 0,5
box("blende", -XI, XI, -XI, XI, HS, 1.955, M_LACK, rahmen, 0.004)
box("dach", -0.5 + 0.002, 0.5 - 0.002, -0.5 + 0.002, 0.5 - 0.002, 1.955, 1.975, M_ANTH, rahmen, 0.006)
box("dachwulst", -0.42, 0.42, -0.42, 0.42, 1.975, 1.99, M_ANTH, rahmen, 0.01)
M_SCHILD = L.bild_mat("schild_telefon", QD + "schild_telefon.png", 0.5)
for (p0, eu, d) in (((-0.43, -XI - 0.008, HS + 0.02), (0.86, 0, 0), (0, 1, 0)), ((XI + 0.008, -0.43, HS + 0.02), (0, 0.86, 0), (-1, 0, 0))):
    pl = box("schildplatte", min(p0[0], p0[0] + eu[0]) - 0.006, max(p0[0], p0[0] + eu[0]) + 0.006, min(p0[1], p0[1] + eu[1]) - 0.006, max(p0[1], p0[1] + eu[1]) + 0.006,
             HS + 0.014, HS + 0.141, M_ANTH, rahmen, 0.003)
    if d[0] == 0: pl.data.transform(Matrix.Translation((0, 0.004, 0)))
    else: pl.data.transform(Matrix.Translation((-0.004, 0, 0)))
    s = L.flaeche("schild", (p0[0], -XI - 0.0106, p0[2]) if d[0] == 0 else (XI + 0.0106, p0[1], p0[2]), eu, (0, 0, 0.115), M_SCHILD); sonst.append(s)
s = L.flaeche("schild_innen", (-0.11, XI - 0.0305, 1.69), (0.22, 0, 0), (0, 0, 0.055), M_SCHILD); sonst.append(s)

# Glas Seiten (je 2 Felder: unten 0,32-0,98, oben 1,03-1,70)
gi = 0
def scheibe(p0, eu, ev, br):
    global gi
    gi += 1
    pf = L.glas_bild(os.path.join(TEX, "%s_glas%d.png" % (ID, gi)), S, 100 + gi, bruch=br, w=512, h=768)
    m = L.bild_mat("glas%d" % gi, pf, 0.12, 0.0, alpha=True)
    o = L.flaeche("glas", p0, eu, ev, m); glas.append(o); return o
br_s = {"heil": [0, 0, 0, 0], "verwittert": [0, 0, 0, 0], "beschaedigt": [1, 0, 0, 0], "zerstoert": [2, 2, 1, 2]}[ZUST]
k = 0
for sx in (-1, 1):
    xg = sx * (XI - 0.015)
    for (z0, z1) in ((0.10, 0.98), (1.03, 1.70)):
        eu = (0, 2 * (XI - PO), 0) if sx < 0 else (0, -2 * (XI - PO), 0)
        y0 = -(XI - PO) if sx < 0 else (XI - PO)
        scheibe((xg, y0, z0), eu, (0, 0, z1 - z0), br_s[k]); k += 1

# Apparat an der Rueckwand (Kunststoffgehaeuse, Bildschirm, Tastenfeld, Hoerer mit Spiralkabel, Ablage Edelstahl, Kleinschild)
YA = XI - 0.03
box("app_gehaeuse", -0.17, 0.17, YA - 0.13, YA, 1.18, 1.66, M_KUNST, sonst, 0.012)
box("app_bildschirm_rahmen", -0.12, 0.12, YA - 0.134, YA - 0.128, 1.48, 1.62, M_KUNST, sonst, 0.003)
box("app_bildschirm", -0.105, 0.105, YA - 0.136, YA - 0.133, 1.495, 1.605, M_BILD, sonst, 0.0)
M_TAST = L.bild_mat("tasten", QD + "schild_tasten.png", 0.45)
t = L.flaeche("tasten", (-0.06, YA - 0.1335, 1.30), (0.12, 0, 0), (0, 0, 0.12), M_TAST); sonst.append(t)
box("muenzschlitz", 0.08, 0.13, YA - 0.136, YA - 0.13, 1.36, 1.42, M_EDEL, sonst, 0.002)
box("ablage", -0.30, 0.30, YA - 0.26, YA, 1.04, 1.06, M_EDEL, sonst, 0.004)
for sx in (-1, 1): box("ablage_konsole", sx * 0.27 - 0.01, sx * 0.27 + 0.01, YA - 0.24, YA, 0.98, 1.04, M_EDEL, sonst, 0.003)
hoerer_weg = ZUST in ("beschaedigt", "zerstoert")
if not hoerer_weg:
    box("hoerer", -0.215, -0.175, YA - 0.18, YA - 0.13, 1.30, 1.56, M_KUNST, sonst, 0.012)
    box("hoerer_kopf", -0.222, -0.168, YA - 0.2, YA - 0.13, 1.52, 1.585, M_KUNST, sonst, 0.012)
    box("hoerer_fuss", -0.222, -0.168, YA - 0.2, YA - 0.13, 1.28, 1.34, M_KUNST, sonst, 0.012)
# Spiralkabel (Zylinderspirale), bei beschaedigt/zerstoert abgerissen und herabhaengend
def spirale(p0, p1, r=0.009, windungen=28):
    pts = []; d = (Vector(p1) - Vector(p0)); n = d.normalized(); u = n.orthogonal().normalized(); v = n.cross(u)
    for i in range(windungen * 10 + 1):
        t_ = i / (windungen * 10); w_ = t_ * windungen * 2 * math.pi
        pts.append(Vector(p0) + d * t_ + (u * math.cos(w_) + v * math.sin(w_)) * r)
    cu = bpy.data.curves.new("kabel", "CURVE"); cu.dimensions = "3D"; sp = cu.splines.new("POLY"); sp.points.add(len(pts) - 1)
    for p, q in zip(sp.points, pts): p.co = (q.x, q.y, q.z, 1)
    cu.bevel_depth = 0.0022; cu.bevel_resolution = 2
    o = bpy.data.objects.new("kabel", cu); sc.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.ops.object.convert(target="MESH")
    o = bpy.context.object; o.data.materials.append(M_KUNST); sonst.append(o); return o
if hoerer_weg: spirale((-0.15, YA - 0.1, 1.22), (-0.12, YA - 0.16, 0.86), windungen=18)
else: spirale((-0.15, YA - 0.1, 1.22), (-0.195, YA - 0.165, 1.29), windungen=9)

# ---------------- Tuer (blatt): Drehachse vorn links, aussen aufschlagend ----------------
HX, HY = -XI + PO * 0.5, -XI + 0.015        # Bandachse
TB = 2 * XI - PO * 1.0 - 0.01               # Blattbreite
def tuer():
    tt = []
    def tb(n, x0, x1, z0, z1, m=M_LACK, d0=-0.015, d1=0.015, f=0.004):
        return box(n, HX + x0, HX + x1, HY + d0, HY + d1, z0, z1, m, tt, f)
    tb("t_links", 0.0, 0.05, H0 + 0.01, HS - 0.01); tb("t_rechts", TB - 0.05, TB, H0 + 0.01, HS - 0.01)
    tb("t_unten", 0.05, TB - 0.05, H0 + 0.01, 0.12, f=0.003); tb("t_mitte", 0.05, TB - 0.05, 0.98, 1.03); tb("t_oben", 0.05, TB - 0.05, 1.745, HS - 0.01)
    for z in (0.5, 1.5): tb("band", -0.012, 0.012, z - 0.05, z + 0.05, M_EDEL, -0.022, 0.022, 0.003)
    # Griffstange senkrecht aussen (Edelstahl) + Halter
    gx = TB - 0.10
    st = L.zyl("griff", 0.0125, 0.75, 1.45, segs=16, x=HX + gx, y=HY - 0.065); st.data.materials.append(M_EDEL); tt.append(st)
    for z in (0.80, 1.40):
        h_ = L.zyl("griffhalter", 0.009, 0, 0.055, segs=12, achse="Y"); h_.location = (HX + gx, HY - 0.06, z); L.anwenden(h_); h_.data.materials.append(M_EDEL); tt.append(h_)
    box("dichtung", HX + TB - 0.004, HX + TB + 0.004, HY - 0.012, HY + 0.012, H0 + 0.02, HS - 0.02, M_GUMMI, tt, 0.0)
    br = {"heil": (0, 0), "verwittert": (0, 0), "beschaedigt": (0, 1), "zerstoert": (2, 1)}[ZUST]
    for i, (z0, z1) in enumerate(((0.12, 0.98), (1.03, 1.745))):
        o = scheibe((HX + 0.05, HY, z0), (TB - 0.10, 0, 0), (0, 0, z1 - z0), br[i]); glas.remove(o); tt.append(o)
    return tt
blatt_teile = tuer()

# ---------------- Zustaende Geometrie ----------------
if ZUST == "zerstoert":
    # Tuer aus dem oberen Band gerissen, haengt schief offen im unteren Band (statisch, in der Zelle), Pfosten vorn rechts eingedrueckt
    for o in blatt_teile:
        o.data.transform(Matrix.Translation((HX, HY, H0)) @ (Euler((math.radians(4), math.radians(-5), math.radians(-28))).to_matrix().to_4x4()) @ Matrix.Translation((-HX, -HY, -H0)))
    # Scherben am Boden (in der Zelle)
    for i in range(14):
        p = Vector((rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.35), H0 + 0.007))
        r_ = rnd.uniform(0.02, 0.06)
        sh = L.flaeche("scherbe", p, (r_, rnd.uniform(-0.02, 0.02), 0), (rnd.uniform(-0.02, 0.02), r_ * rnd.uniform(0.5, 1.2), 0))
        sh.rotation_euler = (0, 0, rnd.uniform(0, 6.28)); L.anwenden(sh); sh.data.materials.append(L.einfach("scherbe", (170, 180, 176), 0.1, 0.0)); sonst.append(sh)

# ---------------- Backen + Export ----------------
bild_objs = [o for o in sonst if o.name.startswith(("schild", "tasten", "scherbe"))]
stat = L.verbinden(rahmen + [o for o in sonst if o not in bild_objs], "zelle")
L.uv_atlas(stat); L.backen(stat, BG, TEX, "%s_zelle" % ID)
blatt_lack = [o for o in blatt_teile if o.data.materials[0].name.split(".")[0] != "" and not o.data.materials[0].name.startswith("glas")]
blatt_glas = [o for o in blatt_teile if o.data.materials[0].name.startswith("glas")]
bl = L.verbinden(blatt_lack, "blatt_rahmen"); L.uv_atlas(bl); L.backen(bl, BG, TEX, "%s_blatt" % ID)
wurzel = bpy.data.objects.new(ID, None); sc.collection.objects.link(wurzel)
for o in [stat] + glas + bild_objs: o.parent = wurzel
anim = ZUST != "zerstoert"
if anim:
    piv = bpy.data.objects.new("blatt", None); sc.collection.objects.link(piv); piv.location = (HX, HY, 0); piv.parent = wurzel
    for o in [bl] + blatt_glas:
        o.data.transform(Matrix.Translation((-HX, -HY, 0))); o.parent = piv
    bl.name = "blatt_mesh"
    c = L.kollision_box("blatt-col", 0.0, TB, -0.02, 0.02, H0 + 0.01, HS - 0.01, piv)
    ac_o = bpy.data.actions.new("open"); ac_c = bpy.data.actions.new("close")
    piv.animation_data_create()
    for ac, (w0, w1) in ((ac_o, (0, 100)), (ac_c, (100, 0))):
        piv.animation_data.action = ac
        piv.rotation_euler = (0, 0, math.radians(w0)); piv.keyframe_insert("rotation_euler", frame=1)
        piv.rotation_euler = (0, 0, math.radians(w1)); piv.keyframe_insert("rotation_euler", frame=22)
        tr = piv.animation_data.nla_tracks.new(); tr.strips.new(ac.name, 1, ac); tr.name = ac.name
    piv.animation_data.action = None; piv.rotation_euler = (0, 0, 0)
    COL = "-col"
else:
    for o in [bl] + blatt_glas: o.parent = wurzel
    COL = "-colonly"
# Kollision: Waende (Boden, Rueckwand, Seiten, Dach), Innenraum frei begehbar
for n_, b_ in (("boden", (-0.5, 0.5, -0.5, 0.5, 0.0, H0)), ("rueck", (-0.5, 0.5, XI - 0.04, 0.5, H0, 2.0)), ("links", (-0.5, -XI + 0.04, -0.5, 0.5, H0, 2.0)),
               ("rechts", (XI - 0.04, 0.5, -0.5, 0.5, H0, 2.0)), ("dach", (-0.5, 0.5, -0.5, 0.5, HS, 2.0))):
    L.kollision_box("%s_%s%s" % (ID, n_, COL), *b_, wurzel)
ex = dict(block_masse=[1, 2, 1], zustand=ZUST, funktion="tuer" if anim else "statisch",
          textur_quelle="cc0:concrete_wall_008+rusty_metal_02+metal_plate_02+blue_metal_plate (Poly Haven); Lack eigen nach Original 135/96/12; Schild/Tasten eigene Grafik (Welle 9)",
          quelle="Remaster BB4 (alte ID Welle 9, Look behalten, Raster 1,04 -> 1,0 m)", bb4="t01")
if anim: ex.update(clips=["open", "close"], schwenkraum_m=round(TB, 3), aufschlag="aussen")
bpy.ops.object.select_all(action="DESELECT")
wurzel.select_set(True)
for c_ in wurzel.children_recursive: c_.select_set(True)
for k_, v_ in ex.items(): wurzel[k_] = v_
os.makedirs(os.path.dirname(os.path.abspath(OUT)), exist_ok=True)
bpy.ops.export_scene.gltf(filepath=OUT, export_format="GLB", use_selection=True, export_extras=True, export_yup=True, export_image_format="AUTO",
                          export_apply=True, export_animations=anim, export_animation_mode="NLA_TRACKS" if anim else "ACTIONS", export_force_sampling=True)
print("FERTIG", OUT)
