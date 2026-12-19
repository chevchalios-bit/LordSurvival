"""Eigenes Fahrradmodell für LordSurvival (Master v19 Kap. 11h, Lord 15.12.): Stadtrad 28 Zoll aus Einzelteilen,
damit sich Räder, Lenkung, Kurbel, Pedale und Ständer im Spiel bewegen (Knotennamen siehe Vehicles/Vehicle.cs).
Aufruf: python3 fahrrad_bau.py <ausgabe.glb>   (bpy 5.x)
Blender: X rechts, Y vorn, Z oben → Godot: -Z vorn. Ursprung = Boden in der Mitte zwischen den Achsen.
Abnutzung: Rost/Schmutz als eigene Materialien, flächenweise aus Rauschen (Häufung unten und an Kanten), keine Textur nötig.
"""
import bpy, bmesh, math, sys, random
from mathutils import Vector, Matrix, noise

out = sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(15)
col = bpy.context.scene.collection

# ---------------------------------------------------------------- Materialien
def mat(name, rgb, rough, metal=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*rgb, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    return m
M = {
    'lack': mat('lack_gruen', (0.085, 0.16, 0.12), 0.55, 0.0),     # alter Lack, matt grün
    'lack_ab': mat('lack_abgenutzt', (0.11, 0.14, 0.12), 0.75, 0.0),
    'rost': mat('rost', (0.22, 0.085, 0.03), 0.9, 0.15),
    'rost_d': mat('rost_dunkel', (0.10, 0.05, 0.025), 0.95, 0.1),
    'chrom': mat('chrom_matt', (0.55, 0.55, 0.53), 0.38, 1.0),
    'stahl': mat('stahl_dunkel', (0.12, 0.12, 0.12), 0.55, 0.9),
    'gummi': mat('gummi', (0.025, 0.025, 0.024), 0.85, 0.0),
    'gummi_s': mat('gummi_schmutz', (0.07, 0.06, 0.045), 0.95, 0.0),
    'leder': mat('leder', (0.13, 0.065, 0.03), 0.6, 0.0),
    'griff': mat('griff_kork', (0.20, 0.13, 0.07), 0.8, 0.0),
    'rueck': mat('rueckstrahler', (0.6, 0.03, 0.02), 0.25, 0.0),
    'glas': mat('lampenglas', (0.75, 0.72, 0.6), 0.15, 0.0),
}

objs = {}
VC = {}
def new_obj(name, bm, material, parent=None):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); col.objects.link(o)
    o.data.materials.append(material)
    if parent: o.parent = parent
    return o

def empty(name, loc, parent=None, rot=None):
    e = bpy.data.objects.new(name, None); col.objects.link(e)
    e.empty_display_size = 0.05
    if parent: e.parent = parent
    e.matrix_world = Matrix.Translation(loc) @ (rot.to_4x4() if rot else Matrix())
    return e

def tube(bm, a, b, r0, r1=None, seg=14, step=0.03):
    """Rohr von a nach b (Welt), Radius r0→r1, Ringe alle `step` m (für flächenweise Abnutzung)."""
    r1 = r0 if r1 is None else r1
    a, b = Vector(a), Vector(b); d = b - a; L = d.length
    n = max(1, int(L / step))
    z = d.normalized(); x = z.orthogonal().normalized(); y = z.cross(x)
    rings = []
    for i in range(n + 1):
        t = i / n; c = a + d * t; r = r0 + (r1 - r0) * t
        rings.append([bm.verts.new(c + (x * math.cos(2*math.pi*k/seg) + y * math.sin(2*math.pi*k/seg)) * r) for k in range(seg)])
    for i in range(n):
        for k in range(seg):
            bm.faces.new((rings[i][k], rings[i][(k+1) % seg], rings[i+1][(k+1) % seg], rings[i+1][k]))
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])

def sphere(bm, c, r, seg=12):
    m = Matrix.Translation(Vector(c))
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg//2+1, radius=r, matrix=m)

def cyl(bm, c, r, depth, axis='X', seg=16):
    rot = {'X': Matrix.Rotation(math.pi/2, 4, 'Y'), 'Y': Matrix.Rotation(math.pi/2, 4, 'X'), 'Z': Matrix()}[axis]
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=depth, matrix=Matrix.Translation(Vector(c)) @ rot)

def box(bm, c, s, rot=None):
    m = Matrix.Translation(Vector(c)) @ (rot.to_4x4() if rot else Matrix()) @ Matrix.Diagonal((*s, 1))
    bmesh.ops.create_cube(bm, size=1.0, matrix=m)

def to_local(o, parent_world):
    """Objekt-Geometrie liegt in Weltkoordinaten → in den Raum des Elternknotens setzen."""
    inv = parent_world.inverted()
    o.data.transform(inv); o.matrix_parent_inverse = Matrix(); o.matrix_basis = Matrix()

def _sm(e0, e1, x):
    t = min(1.0, max(0.0, (x - e0) / (e1 - e0))); return t * t * (3 - 2 * t)

def wear(o, base, worn, rust, rust_d, scale=7.0, seed=0.0, low_z=0.45):
    """Abnutzung als Eckfarbe (weiche Übergänge statt Flächenstempel, Bild-QS 9.12.): Lack → abgenutzt → Rost → dunkler Rost.
    Rauschen in zwei Größen, mehr Rost unten (Spritzwasser). Das Material bleibt eins, die Farbe kommt aus COLOR_0."""
    cols = [Vector(m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value[:3]) for m in (base, worn, rust, rust_d)]
    vcm = VC.get(base.name)
    if vcm is None:
        vcm = base.copy(); vcm.name = base.name + '_abnutzung'; VC[base.name] = vcm
        vcm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (1, 1, 1, 1)
    me = o.data
    for i, m in enumerate(me.materials):
        if m == base: me.materials[i] = vcm
    base = vcm
    ca = me.color_attributes.new('Abnutzung', 'BYTE_COLOR', 'CORNER')
    mw = o.matrix_world
    for poly in me.polygons:
        for li in poly.loop_indices:
            c = mw @ me.vertices[me.loops[li].vertex_index].co
            nz = noise.noise(c * scale + Vector((seed, seed*0.7, 0))) * 0.6 + noise.noise(c * scale * 3.1 + Vector((3.3, seed, 1.1))) * 0.4
            low = max(0.0, (low_z - c.z) / low_z) if low_z > 0 else 0.0
            v = nz + low * 0.55
            col_ = cols[0].lerp(cols[1], _sm(0.02, 0.2, v))
            col_ = col_.lerp(cols[2], _sm(0.25, 0.42, v))
            col_ = col_.lerp(cols[3], _sm(0.5, 0.7, v))
            ca.data[li].color = (*col_, 1.0)   # .color nimmt lineare Werte (Blender speichert intern sRGB)
    me.color_attributes.active_color = ca
    # Material liest die Eckfarbe (damit der Export COLOR_0 mitnimmt)
    nt = base.node_tree
    if not any(n.type == 'VERTEX_COLOR' for n in nt.nodes):
        vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Abnutzung'
        nt.links.new(vc.outputs[0], nt.nodes['Principled BSDF'].inputs['Base Color'])

def wear_alt(o, base, worn, rust, rust_d, scale=7.0, seed=0.0, low_z=0.45):
    """Flächenweise Abnutzung: Rauschen + mehr Rost unten (Spritzwasser) und an Schweißstellen."""
    me = o.data
    for m in (worn, rust, rust_d):
        if m.name not in [x.name for x in me.materials]: me.materials.append(m)
    idx = {m.name: i for i, m in enumerate(me.materials)}
    mw = o.matrix_world
    for f in me.polygons:
        c = mw @ f.center
        nz = noise.noise(c * scale + Vector((seed, seed*0.7, 0)))
        nz2 = noise.noise(c * scale * 3.1 + Vector((3.3, seed, 1.1)))
        low = max(0.0, (low_z - c.z) / low_z) if low_z > 0 else 0.0
        v = nz * 0.6 + nz2 * 0.4 + low * 0.55
        if v > 0.55: f.material_index = idx[rust_d.name]
        elif v > 0.32: f.material_index = idx[rust.name]
        elif v > 0.12: f.material_index = idx[worn.name]
        else: f.material_index = idx[base.name]

# ---------------------------------------------------------------- Maße (m)
RA = Vector((0, -0.55, 0.35)); FA = Vector((0, 0.55, 0.35)); BB = Vector((0, -0.12, 0.29))
up_axis = Vector((0, -0.326, 0.946)).normalized()                       # Lenkachse (71°)
perp = Vector((0, 0.946, 0.326))
A = FA - perp * 0.045                                                   # Lenkachse auf Achshöhe
HB = A + up_axis * 0.42; HT = A + up_axis * 0.58
st_dir = Vector((0, -0.292, 0.956)).normalized()
ST = BB + st_dir * 0.52
SADDLE = BB + st_dir * 0.70
R_RIM, R_TIRE = 0.312, 0.033

root = empty('Fahrrad', Vector((0, 0, 0)))

# ---------------------------------------------------------------- Rahmen
bm = bmesh.new()
tube(bm, ST + Vector((0,0,0.02)), Vector((0, 0.335, 0.86)), 0.0145)          # Oberrohr
tube(bm, BB, HB + up_axis*0.02, 0.019, 0.017)                              # Unterrohr
tube(bm, BB - st_dir*0.02, ST + st_dir*0.04, 0.0145)                       # Sitzrohr
tube(bm, HB - up_axis*0.02, HT + up_axis*0.015, 0.019)                     # Steuerrohr
for s in (-1, 1):
    tube(bm, BB + Vector((s*0.03, 0, 0)), RA + Vector((s*0.065, 0, 0)), 0.011, 0.008)     # Kettenstreben
    tube(bm, ST + Vector((s*0.015, 0, -0.01)), RA + Vector((s*0.065, 0, 0.01)), 0.009, 0.0075)  # Sitzstreben
    sphere(bm, RA + Vector((s*0.066, 0, 0)), 0.012)                        # Ausfallenden
cyl(bm, BB, 0.024, 0.075, 'X')                                             # Tretlager
for p in (ST, HT, HB, BB): sphere(bm, p, 0.02, 10)                          # Muffen
frame = new_obj('Rahmen', bm, M['lack'], root)
wear(frame, M['lack'], M['lack_ab'], M['rost'], M['rost_d'], 6.0, 1.0)

# Sattelstütze, Sattel, Gepäckträger, Schutzblech hinten, Kette, Ritzel (am Rahmen, starr)
bm = bmesh.new(); tube(bm, ST, SADDLE, 0.0125, seg=12); post = new_obj('Sattelstuetze', bm, M['chrom'], root)
wear(post, M['chrom'], M['stahl'], M['rost'], M['rost_d'], 9.0, 4.0, 0.0)

bm = bmesh.new()
# Sattel: abgeflachte, nach vorn verjüngte Form
bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=12, radius=1.0)
for v in bm.verts:
    x, y, z = v.co
    w = 0.105 if y < 0 else 0.105 - 0.075 * y          # hinten breit, vorn Nase
    v.co = Vector((x * w, y * 0.14, z * (0.035 if z > 0 else 0.022)))
bmesh.ops.translate(bm, verts=bm.verts, vec=SADDLE + Vector((0, 0.02, 0.045)))
saddle = new_obj('Sattel', bm, M['leder'], root)
bm = bmesh.new()
for s in (-1, 1):   # Sattelfedern
    c = SADDLE + Vector((s*0.05, -0.07, 0.01))
    for k in range(5):
        cyl(bm, c + Vector((0, 0, k*0.008)), 0.012, 0.004, 'Z', 12)
tube(bm, SADDLE + Vector((-0.05, -0.07, 0.0)), SADDLE + Vector((0.05, -0.07, 0.0)), 0.004, seg=8)
tube(bm, SADDLE + Vector((0, -0.07, 0.0)), SADDLE + Vector((0, 0.10, 0.03)), 0.005, seg=8)
springs = new_obj('Sattelfedern', bm, M['stahl'], root)

bm = bmesh.new()   # Gepäckträger
rk = RA + Vector((0, 0.02, 0.36))
for s in (-1, 1):
    tube(bm, rk + Vector((s*0.055, 0.17, 0)), rk + Vector((s*0.055, -0.20, 0)), 0.005, seg=8)
    tube(bm, rk + Vector((s*0.055, -0.18, 0)), RA + Vector((s*0.075, 0, 0.0)), 0.005, seg=8)
    tube(bm, rk + Vector((s*0.055, 0.0, 0)), RA + Vector((s*0.075, 0.03, 0.02)), 0.005, seg=8)
    tube(bm, rk + Vector((s*0.055, 0.16, 0)), ST + Vector((s*0.02, -0.02, -0.03)), 0.0045, seg=8)
for yy in (-0.2, -0.1, 0.0, 0.1):
    tube(bm, rk + Vector((-0.055, yy, 0)), rk + Vector((0.055, yy, 0)), 0.004, seg=8)
rack = new_obj('Gepaecktraeger', bm, M['stahl'], root)
wear(rack, M['stahl'], M['stahl'], M['rost'], M['rost_d'], 10.0, 7.0, 0.0)

def fender(name, center, a0, a1, r, parent_obj):
    bm = bmesh.new(); n = 56; w = 0.032; prof = []
    for i in range(n + 1):
        a = a0 + (a1 - a0) * i / n
        c = center + Vector((0, math.cos(a) * r, math.sin(a) * r))
        nrm = Vector((0, math.cos(a), math.sin(a)))
        ring = [bm.verts.new(c + Vector((x, 0, 0)) + nrm * (0.012 * (1 - (x / w) ** 2))) for x in (-w, -w*0.5, 0, w*0.5, w)]
        prof.append(ring)
    for i in range(n):
        for k in range(4):
            bm.faces.new((prof[i][k], prof[i][k+1], prof[i+1][k+1], prof[i+1][k]))
    o = new_obj(name, bm, M['lack'], parent_obj)
    sol = o.modifiers.new('d', 'SOLIDIFY'); sol.thickness = 0.0015
    wear(o, M['lack'], M['lack_ab'], M['rost'], M['rost_d'], 7.0, len(name) * 1.3, 0.5)
    return o
fr = fender('Schutzblech_hinten', RA, math.radians(-200), math.radians(-5) + math.pi, 0.385, root)
# Rückstrahler
bm = bmesh.new(); cyl(bm, rk + Vector((0, -0.215, -0.02)), 0.022, 0.012, 'Y', 16); refl = new_obj('Rueckstrahler', bm, M['rueck'], root)

# Ritzel + Kette (rechts, starr: Kette läuft optisch über die Zähne, Bewegung zeigt die Kurbel)
bm = bmesh.new()
cyl(bm, RA + Vector((0.075, 0, 0)), 0.04, 0.006, 'X', 18)
rc, rr = 0.095, 0.04
top_a = BB + Vector((0.075, 0, rc)); top_b = RA + Vector((0.075, 0, rr))
bot_a = BB + Vector((0.075, 0, -rc)); bot_b = RA + Vector((0.075, 0, -rr))
tube(bm, top_a, top_b, 0.0035, seg=6, step=0.02)
tube(bm, bot_a, bot_b, 0.0035, seg=6, step=0.02)
for k in range(10):
    a0 = math.pi/2 + math.pi * k / 10; a1 = math.pi/2 + math.pi * (k+1) / 10
    tube(bm, RA + Vector((0.075, -math.cos(a0)*rr*-1, math.sin(a0)*rr)), RA + Vector((0.075, -math.cos(a1)*rr*-1, math.sin(a1)*rr)), 0.0035, seg=6)
chain = new_obj('Kette', bm, M['stahl'], root)
wear(chain, M['stahl'], M['stahl'], M['rost'], M['rost_d'], 25.0, 2.0, 0.0)

# ---------------------------------------------------------------- Räder
def wheel(name, center, parent, hub_w=0.05):
    e = empty(name, center, parent)
    bm = bmesh.new()
    # Felge (Hohlkammer-Profil als flacher Ring)
    bmesh.ops.create_cone(bm, cap_ends=False, segments=72, radius1=R_RIM, radius2=R_RIM, depth=0.022, matrix=Matrix.Translation(center) @ Matrix.Rotation(math.pi/2, 4, 'Y'))
    bmesh.ops.create_cone(bm, cap_ends=False, segments=72, radius1=R_RIM-0.012, radius2=R_RIM-0.012, depth=0.016, matrix=Matrix.Translation(center) @ Matrix.Rotation(math.pi/2, 4, 'Y'))
    rim = new_obj(name + '_Felge', bm, M['chrom'], e)
    wear(rim, M['chrom'], M['stahl'], M['rost'], M['rost_d'], 14.0, len(name), 0.25)
    bm = bmesh.new()
    cyl(bm, center, 0.02, hub_w + 0.02, 'X', 16)               # Nabe
    for s in (-1, 1): cyl(bm, center + Vector((s*hub_w/2, 0, 0)), 0.032, 0.004, 'X', 20)  # Flansche
    n = 36
    for k in range(n):
        side = 1 if k % 2 else -1
        a_h = 2*math.pi*k/n; a_r = a_h + (0.55 if k % 4 < 2 else -0.55)    # gekreuzte Speichen
        h = center + Vector((side*hub_w/2, math.cos(a_h)*0.03, math.sin(a_h)*0.03))
        r = center + Vector((0, math.cos(a_r)*(R_RIM-0.01), math.sin(a_r)*(R_RIM-0.01)))
        tube(bm, h, r, 0.0011, seg=4, step=1.0)
    hub = new_obj(name + '_Speichen', bm, M['chrom'], e)
    # Reifen mit Profilstollen
    bm = bmesh.new()
    seg_u, seg_v = 96, 14
    verts = []
    for i in range(seg_u):
        a = 2*math.pi*i/seg_u; ring = []
        for j in range(seg_v):
            b = 2*math.pi*j/seg_v
            tread = 0.0025 if (abs(math.cos(b)) < 0.55 and (i % 4 < 2) and math.sin(b) * 0 == 0 and math.cos(b) > -2) and math.cos(b) > 0.2 else 0.0
            rr = R_TIRE + tread
            p = Vector((math.sin(b)*rr*0.85, 0, 0)) + Vector((0, math.cos(a), math.sin(a))) * (R_RIM + 0.018 + math.cos(b)*rr)
            ring.append(bm.verts.new(center + p))
        verts.append(ring)
    for i in range(seg_u):
        for j in range(seg_v):
            bm.faces.new((verts[i][j], verts[(i+1)%seg_u][j], verts[(i+1)%seg_u][(j+1)%seg_v], verts[i][(j+1)%seg_v]))
    tire = new_obj(name + '_Reifen', bm, M['gummi'], e)
    wear(tire, M['gummi'], M['gummi'], M['gummi_s'], M['gummi_s'], 9.0, len(name) * 2.0, 0.12)
    for o in (rim, hub, tire): to_local(o, e.matrix_world)
    return e

wR = wheel('Hinterrad', RA, root)
# Lenkung: Drehpunkt auf der Lenkachse, lokale Z-Achse (Blender) = Lenkachse
steer_rot = Matrix.Rotation(math.radians(19.0), 3, 'X')
lenk = empty('Lenkung', A, root, steer_rot)
wF = wheel('Vorderrad', FA, lenk)
wF.matrix_world = Matrix.Translation(FA)   # Rad aufrecht, nicht mit der Lenkachse gekippt

bm = bmesh.new()   # Gabel, Vorbau, Lenker
crown = HB - up_axis * 0.01
tube(bm, HT + up_axis*0.015, A + up_axis*0.70, 0.0115, seg=12)                  # Schaft/Vorbau
STEM = A + up_axis*0.70
CLAMP = STEM + Vector((0, 0.065, 0.005))
tube(bm, STEM, CLAMP, 0.0125, seg=12)
# Lenker: Mitte am Vorbau, nach hinten geschwungen (Stadtrad)
for s in (-1, 1):
    pts = [CLAMP, CLAMP + Vector((s*0.10, -0.01, 0.005)), CLAMP + Vector((s*0.20, -0.07, 0.015)), CLAMP + Vector((s*0.27, -0.13, 0.02)), CLAMP + Vector((s*0.31, -0.16, 0.02))]
    for a, b in zip(pts, pts[1:]): tube(bm, a, b, 0.011, seg=12, step=0.02)
    for p in pts[1:-1]: sphere(bm, p, 0.011, 10)
GRIP_L = CLAMP + Vector((-0.27, -0.13, 0.02)); GRIP_R = CLAMP + Vector((0.27, -0.13, 0.02))
bars = new_obj('Lenker', bm, M['chrom'], lenk)
wear(bars, M['chrom'], M['stahl'], M['rost'], M['rost_d'], 11.0, 9.0, 0.0)
bm = bmesh.new()
for g, s in ((GRIP_L, -1), (GRIP_R, 1)):
    d = (Vector((s*0.31, -0.16, 0.02)) - Vector((s*0.20, -0.07, 0.015))).normalized()
    tube(bm, g - d*0.055, g + d*0.065, 0.016, seg=14, step=0.01)
grips = new_obj('Griffe', bm, M['griff'], lenk)
bm = bmesh.new()   # Bremshebel + Klingel + Lampe
for g, s in ((GRIP_L, -1), (GRIP_R, 1)):
    tube(bm, g + Vector((-s*0.06, 0.02, 0.0)), g + Vector((s*0.03, 0.07, -0.02)), 0.005, seg=8)
cyl(bm, CLAMP + Vector((-0.12, -0.02, 0.03)), 0.022, 0.012, 'Z', 18)
cyl(bm, crown + Vector((0, 0.06, 0.02)), 0.035, 0.07, 'Y', 18)
levers = new_obj('Lenkerteile', bm, M['chrom'], lenk)
bm = bmesh.new(); cyl(bm, crown + Vector((0, 0.096, 0.02)), 0.03, 0.004, 'Y', 18); lamp = new_obj('Lampenglas', bm, M['glas'], lenk)
ff = fender('Schutzblech_vorn', FA, math.radians(-15), math.radians(120), 0.385, lenk)
# Gabel aus dem Lenker-Objekt bekommt Lack
fork_bm = bmesh.new()
for s in (-1, 1):
    mid = crown.lerp(FA, 0.6) + Vector((s*0.05, 0.018, 0))
    tube(fork_bm, crown + Vector((s*0.05, 0, 0)), mid, 0.0125, 0.011, seg=12)
    tube(fork_bm, mid, FA + Vector((s*0.052, 0, 0)), 0.011, 0.0085, seg=12)
cyl(fork_bm, crown, 0.024, 0.11, 'X', 14)
fork = new_obj('Gabel', fork_bm, M['lack'], lenk)
wear(fork, M['lack'], M['lack_ab'], M['rost'], M['rost_d'], 6.0, 3.0)
gl = empty('Griff_L', GRIP_L, lenk); gr = empty('Griff_R', GRIP_R, lenk)

# ---------------------------------------------------------------- Kurbel + Pedale
kurbel = empty('Kurbel', BB, root)
bm = bmesh.new()
cyl(bm, BB + Vector((0.075, 0, 0)), 0.095, 0.004, 'X', 48)                      # Kettenblatt
for k in range(40):   # Zähne
    a = 2*math.pi*k/40
    box(bm, BB + Vector((0.075, math.cos(a)*0.099, math.sin(a)*0.099)), (0.004, 0.006, 0.008), Matrix.Rotation(a, 3, 'X'))
cyl(bm, BB, 0.012, 0.17, 'X', 12)                                               # Welle
PED_L = BB + Vector((-0.105, 0, -0.17)); PED_R = BB + Vector((0.105, 0, 0.17))
tube(bm, BB + Vector((0.085, 0, 0)), PED_R + Vector((-0.01, 0, 0)), 0.011, 0.008, seg=10)
tube(bm, BB + Vector((-0.085, 0, 0)), PED_L + Vector((0.01, 0, 0)), 0.011, 0.008, seg=10)
crank = new_obj('Kurbel_Teile', bm, M['stahl'], kurbel)
wear(crank, M['stahl'], M['chrom'], M['rost'], M['rost_d'], 15.0, 5.0, 0.0)
def pedal(name, c, s):
    e = empty(name, c, kurbel)
    bm = bmesh.new()
    cyl(bm, c + Vector((s*0.045, 0, 0)), 0.006, 0.09, 'X', 8)
    box(bm, c + Vector((s*0.055, 0, 0)), (0.08, 0.06, 0.018))
    o = new_obj(name + '_Koerper', bm, M['gummi'], e)
    bm = bmesh.new()
    for yy in (-0.03, 0.03): box(bm, c + Vector((s*0.055, yy, 0)), (0.085, 0.006, 0.022))
    o2 = new_obj(name + '_Rahmen', bm, M['stahl'], e)
    for x in (o, o2): to_local(x, e.matrix_world)
    return e
pL = pedal('Pedal_L', PED_L, -1); pR = pedal('Pedal_R', PED_R, 1)

# ---------------------------------------------------------------- Seitenständer (links, ausgeklappt = Ruhelage)
STP = Vector((-0.05, -0.27, 0.30))
stand = empty('Staender', STP, root)
foot = Vector((-0.13, -0.33, 0.0))
bm = bmesh.new(); tube(bm, STP, foot + Vector((0, 0, 0.012)), 0.009, 0.0075, seg=10); box(bm, foot + Vector((0, 0, 0.008)), (0.03, 0.05, 0.012))
so = new_obj('Staender_Teil', bm, M['stahl'], stand)
wear(so, M['stahl'], M['stahl'], M['rost'], M['rost_d'], 12.0, 6.0, 0.4)

# ---------------------------------------------------------------- Weltkoordinaten → lokale Räume
for o in list(col.objects):
    if o.type != 'MESH' or o.parent is None: continue
    p = o.parent
    if any(o.name.startswith(n) for n in ('Hinterrad_', 'Vorderrad_', 'Pedal_')): continue   # schon lokal
    o.data.transform(p.matrix_world.inverted()); o.matrix_parent_inverse = Matrix(); o.matrix_basis = Matrix()
# Griffmarker: Lage wie das Rad (X rechts, Z oben), nicht mit der Lenkachse gekippt
for g in (gl, gr):
    w = g.matrix_world.copy(); g.matrix_world = Matrix.Translation(w.to_translation())
# Solidify anwenden, glatt schattieren
for o in col.objects:
    if o.type == 'MESH':
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers): 
            o.select_set(True); bpy.ops.object.modifier_apply(modifier=m.name)
        for f in o.data.polygons: f.use_smooth = True
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in col.objects if o.type == 'MESH')
print("DREIECKE", tris)
bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', export_yup=True, export_apply=True, export_vertex_color='ACTIVE')
print("OK", out)
