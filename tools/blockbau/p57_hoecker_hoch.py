"""BB2 p57 Stufe 0 (bpy): Hochdetail-Panzerhoecker als .blend fuer die Scan-Pipeline p55 (Panzersperre/Hoeckerlinie, Master v19 Kap. 04d).
Kein CC0-Scan eines Hoeckers vorhanden -> Hochnetz (~60k) mit echter Verformung: Brettschalungs-Fugen alle 0,15 m, Kiesnester,
abgeschlagene Kanten, leichte Schiefe; Material = Poly-Haven-Scan concrete_layers_02 (Brettschalung) in Echtmass per Box-Projektion.
Aufruf: /tmp/bpyenv/bin/python tools/blockbau/p57_hoecker_hoch.py -- <form a|b|c> <ausgabe.blend>"""
import bpy, bmesh, sys, os, math
from mathutils import Vector, noise

args = sys.argv[sys.argv.index("--") + 1:]
FORM, OUT = args[0], args[1]
SCAN = os.path.join(os.path.dirname(__file__), "..", "..", "quellen_cloud", "polyhaven_beton_16-12")
bpy.ops.wm.read_factory_settings(use_empty=True)

# Querschnitt (halbe Breite x, halbe Tiefe y) ueber Hoehe t 0..1, Gesamthoehe H
if FORM == "a":   H = 0.92; prof = lambda t: (0.46 - 0.31 * t, 0.46 - 0.31 * t); first = 0.0
elif FORM == "b": H = 0.98; prof = lambda t: ((0.47, 0.47) if t < 0.09 else (0.40 - 0.28 * (t - 0.09) / 0.91, 0.40 - 0.28 * (t - 0.09) / 0.91)); first = 0.09
else:             H = 0.90; prof = lambda t: (0.46 - 0.06 * t, 0.46 - 0.40 * t); first = 0.0           # Keil (Zahn) mit Grat oben
SEED = {"a": 3, "b": 7, "c": 11}[FORM]


def oberflaeche(u, t, seite):
    """Punkt auf dem Koerper: seite 0..3 (+x, +y, -x, -y), u -1..1 entlang der Seite, t 0..1 Hoehe."""
    hx, hy = prof(t)
    if seite == 0: p = Vector((hx, u * hy, t * H))
    elif seite == 1: p = Vector((-u * hx, hy, t * H))
    elif seite == 2: p = Vector((-hx, -u * hy, t * H))
    else: p = Vector((u * hx, -hy, t * H))
    return p


import random as _rnd
_R = _rnd.Random(SEED); BRETTER = []; _z = 0.0
while _z < 1.2:                                                                   # Schalbretter unregelmaessig: 0,11-0,19 m, je Brett eigene Tiefe
    hb = _R.uniform(0.11, 0.19); BRETTER.append((_z, _z + hb, _R.uniform(-0.0035, 0.0035))); _z += hb


def verformen(p, oben=False):
    """Deterministisch aus der Position (keine Risse an Kanten): Schalbretter mit Versatz, Wellen, Kiesnester, starke Kantenabbrueche.
    Nahe der Krone gilt fuer Seiten und Krone dieselbe Richtung und derselbe Wert (keine angesetzte Kappe)."""
    r = Vector((p.x, p.y, 0.0)); rl = r.length
    rand = max(0.0, 1 - (H - p.z) / 0.06)                                         # 1 an der Krone, 0 ab 6 cm darunter
    if oben or rand > 0:
        d_seite = r.normalized() if rl > 1e-6 else Vector((0, 0, 1))
        d = (d_seite * (1 - rand) + (p - Vector((0, 0, H * 0.4))).normalized() * rand).normalized() if not oben else (p - Vector((0, 0, H * 0.4))).normalized()
    else:
        d = r.normalized() if rl > 1e-6 else Vector((0, 0, 1))
    s = Vector((p.x + SEED, p.y - SEED, p.z))
    v = 0.006 * noise.fractal(s * 3.0, 0.5, 2.0, 4) + 0.0025 * noise.noise(s * 18.0)
    w = 0.0 if oben else (1 - rand)
    if w > 0:
        for (z0, z1, tiefe) in BRETTER:
            if z0 <= p.z < z1:
                v += tiefe * w
                f = min(p.z - z0, z1 - p.z); v -= 0.003 * math.exp(-(f * f) / 0.00004) * w * (0.6 + 0.8 * abs(noise.noise(s * 4)))   # Stoss unregelmaessig
                break
        v -= 0.005 * max(0.0, noise.noise(s * 7.0 + Vector((5, 1, 2))) - 0.3) * 4 * w                    # Kiesnester (Mulden)
    # Kantenabbrueche: senkrechte Kanten, Krone, Fuss - deutlich, gezackt
    hx, hy = prof(min(max(p.z / H, 0), 1))
    kx = 1 - abs(abs(p.x) - hx) / 0.05; ky = 1 - abs(abs(p.y) - hy) / 0.05; kz = 1 - abs(p.z - H) / 0.05
    kante = max(0.0, min(kx, ky)) + max(0.0, kz) * max(0.0, max(kx, ky)) * 1.3
    if kante > 0:
        ab = noise.fractal(s * 11.0 + Vector((0, 3, 0)), 0.6, 2.1, 4)
        v -= 0.022 * kante * max(0.0, ab + 0.1)
    if p.z < 0.12: v += 0.004 * noise.noise(s * 25)
    return p + d * v


bm = bmesh.new(); NU, NT = 80, 96
for seite in range(4):
    rows = []
    for j in range(NT + 1):
        t = j / NT; row = []
        for i in range(NU + 1):
            u = -1 + 2 * i / NU
            row.append(bm.verts.new(verformen(oberflaeche(u, t, seite))))
        rows.append(row)
    for j in range(NT):
        for i in range(NU):
            bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]))
# Krone: Raster ueber die obere Flaeche (Keil: schmaler Grat)
hx, hy = prof(1.0); NK = 40; rows = []
for j in range(NK + 1):
    row = []
    for i in range(NK + 1):
        x = -hx + 2 * hx * i / NK; y = -hy + 2 * hy * j / NK
        row.append(bm.verts.new(verformen(Vector((x, y, H)), oben=True)))
    rows.append(row)
for j in range(NK):
    for i in range(NK):
        bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]))
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.004)
rand = [e for e in bm.edges if e.is_boundary]                                   # Unterseite schliessen (geschlossenes Netz fuer Boolesche Schnitte)
bmesh.ops.holes_fill(bm, edges=rand, sides=0)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new("hoecker"); bm.to_mesh(me); bm.free()
ob = bpy.data.objects.new("hoecker", me); bpy.context.collection.objects.link(ob)
for p in me.polygons: p.use_smooth = True
# leichte Schiefe (Setzung)
import mathutils
me.transform(mathutils.Matrix.Rotation(math.radians(0.8 * (SEED % 3 - 1)), 4, "X") @ mathutils.Matrix.Rotation(math.radians(SEED * 7 % 9 - 4), 4, "Z"))

# UV fuer das Niedrignetz (Bake-Ziel): Smart Project
bpy.context.view_layer.objects.active = ob; ob.select_set(True)
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(50), island_margin=0.01); bpy.ops.object.mode_set(mode="OBJECT")

# Material: Scan per Box-Projektion in Echtmass (Kachel 2 m), Hoehe als Bump
m = bpy.data.materials.new("hoecker_beton"); m.use_nodes = True; nt = m.node_tree; N = nt.nodes; L = nt.links
bsdf = N["Principled BSDF"]; tc = N.new("ShaderNodeTexCoord"); mp = N.new("ShaderNodeMapping"); L.new(tc.outputs["Object"], mp.inputs[0])
mp.inputs["Scale"].default_value = (0.5, 0.5, 0.5); mp.inputs["Location"].default_value = (0.13 * SEED, 0.37 * SEED, 0.0)


def bildknoten(datei, nonc):
    t = N.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(SCAN, datei)); t.projection = "BOX"; t.projection_blend = 0.25
    if nonc: t.image.colorspace_settings.name = "Non-Color"
    L.new(mp.outputs[0], t.inputs[0]); return t


dif = bildknoten("concrete_layers_02_diff_2k.jpg", False); dif.image.name = "hoecker_diff"
arm = bildknoten("concrete_layers_02_arm_2k.jpg", True); arm.image.name = "hoecker_rough"
dsp = bildknoten("concrete_layers_02_disp_2k.jpg", True)
L.new(dif.outputs["Color"], bsdf.inputs["Base Color"])
sp = N.new("ShaderNodeSeparateColor"); L.new(arm.outputs["Color"], sp.inputs[0]); L.new(sp.outputs[1], bsdf.inputs["Roughness"])
bump = N.new("ShaderNodeBump"); bump.inputs["Distance"].default_value = 0.004; L.new(dsp.outputs["Color"], bump.inputs["Height"]); L.new(bump.outputs[0], bsdf.inputs["Normal"])
me.materials.append(m)
print("Hoecker", FORM, len(me.polygons), "Flaechen", flush=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT))
