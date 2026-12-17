"""Fahrrad aus dem Fab-Gratis-Modell „Vintage Roadster Bicycle“ (EmberAssets, Fab Standard License) fürs Spiel umbauen.

Master v19 Kap. 11 / 11h (Lord 15.12.: Fahrrad animiert und voll funktionsfähig, Vorbild 7-Days-Fahrrad).
Das Modell bringt Lenkung, Räder, Kurbel, Pedale und Ständer schon als getrennte Teile mit. Dieses Skript
  1. nimmt die „.Display“-Teile (richtig platziert) aus bicycle.blend,
  2. dreht auf unsere Achsen (Blender: X rechts, Y vorn, Z oben → Godot: −Z vorn), Ursprung = Boden Mitte zwischen den Achsen,
  3. baut die Knoten wie beim eigenen Fahrrad (Vorderrad, Hinterrad, Lenkung [lokale Z = Lenkachse], Kurbel, Pedal_L/R,
     Staender [Ruhelage = ausgeklappt], Griff_L/R),
  4. verkleinert die 4K-Texturen auf 2K (Metall/Rauheit als ORM).
Gibt den Klappwinkel des Ständers aus (→ VehicleDef.Fahrrad.StaenderKlapp).

Aufruf:  python3 tools/fahrzeuge/fahrrad_fab_bau.py <bicycle.blend> <textures-Ordner> <Ziel.glb>
"""
import sys, os, math, tempfile
import bpy
from mathutils import Vector, Matrix
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

BLEND, TEXDIR, OUT = sys.argv[-3], sys.argv[-2], sys.argv[-1]
TEX = 2048

bpy.ops.wm.open_mainfile(filepath=BLEND)
P = 'Bicycle_Roadster'
keep = {n: bpy.data.objects[f'{P}{s}.Display'] for n, s in (
    ('rahmen', ''), ('kette', '_Chain'), ('kurbel', '_Crank'), ('hebel_l', '_LeverLeft'), ('hebel_r', '_LeverRight'),
    ('pedal_l', '_PedalLeft'), ('pedal_r', '_PedalRight'), ('staender', '_Stand'), ('lenkung', '_Steering'),
    ('rad_v', '_WheelFront'), ('rad_h', '_WheelRear'))}
R = Matrix.Rotation(math.pi / 2, 4, 'Z')          # Modell-Front +X → +Y
frame = {k: (R @ o.matrix_world).copy() for k, o in keep.items()}   # Lage vor dem Einbacken
for o in list(bpy.data.objects):
    if o not in keep.values(): bpy.data.objects.remove(o, do_unlink=True)
for o in keep.values():
    o.animation_data_clear()
for k, o in keep.items():
    o.data = o.data.copy()
    o.data.transform(frame[k])
for o in keep.values():
    o.parent = None; o.matrix_world = Matrix()

def org(k): return frame[k].to_translation()
FA, RA, BB = org('rad_v'), org('rad_h'), org('kurbel')
A = org('lenkung'); axis = (frame['lenkung'].to_3x3() @ Vector((0, 0, 1))).normalized()
print('Radstand', round((FA - RA).length, 3), 'Radradius', round(FA.z, 3), 'Lenkachse', round(math.degrees(math.atan2(-axis.y, axis.z)), 1), 'Grad')

# Ständer: Drehpunkt = Objektursprung; Spitze = weitester Punkt. Ruhelage = Spitze am Boden (um die Querachse X geklappt)
st = keep['staender']; SP = org('staender')
tip = max((v.co for v in st.data.vertices), key=lambda c: (c - SP).length)
d = tip - SP; L = math.hypot(d.y, d.z)
a_now = math.atan2(d.z, d.y)                       # Winkel in der Y-Z-Ebene
a_want = -math.pi + math.asin(min(1.0, (SP.z - 0.012) / L))   # nach hinten unten, Spitze 1 cm über dem Boden
klapp = math.atan2(math.sin(a_want - a_now), math.cos(a_want - a_now))
st.data.transform(Matrix.Translation(SP) @ Matrix.Rotation(klapp, 4, 'X') @ Matrix.Translation(-SP))
print('STAENDER_KLAPP_GRAD', round(-math.degrees(klapp), 1), '(Fahrstellung relativ zur Ruhelage, um lokale X)')

# Griffe: äußere Lenkerenden je Seite
lv = [v.co for v in keep['lenkung'].data.vertices]
zt = max(c.z for c in lv)
def grip(s):
    pts = [c for c in lv if c.x * s > 0.18 and c.z > zt - 0.10]
    return sum(pts, Vector()) / len(pts)
GL, GR = grip(-1), grip(1)
print('Griffe', [round(x, 3) for x in GL], [round(x, 3) for x in GR])

def empty(name, loc, rot=None):
    e = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(e)
    e.matrix_world = Matrix.Translation(loc) @ (rot.to_4x4() if rot else Matrix())
    return e
def parent(c, p):
    w = c.matrix_world.copy(); c.parent = p; c.matrix_parent_inverse = Matrix(); c.matrix_world = w
def attach(o, p):
    o.data.transform(p.matrix_world.inverted()); o.parent = p; o.matrix_parent_inverse = Matrix(); o.matrix_basis = Matrix()

root = empty('Fahrrad', Vector())
lenk = empty('Lenkung', A, axis.to_track_quat('Z', 'Y').to_matrix()); parent(lenk, root)
vr = empty('Vorderrad', FA); parent(vr, lenk)
hr = empty('Hinterrad', RA); parent(hr, root)
ku = empty('Kurbel', BB); parent(ku, root)
pl = empty('Pedal_L', org('pedal_l')); parent(pl, ku)
pr = empty('Pedal_R', org('pedal_r')); parent(pr, ku)
sd = empty('Staender', SP); parent(sd, root)
gl = empty('Griff_L', GL); parent(gl, lenk); gr = empty('Griff_R', GR); parent(gr, lenk)
for k, p in (('rahmen', root), ('kette', root), ('lenkung', lenk), ('hebel_l', lenk), ('hebel_r', lenk), ('rad_v', vr), ('rad_h', hr),
             ('kurbel', ku), ('pedal_l', pl), ('pedal_r', pr), ('staender', sd)):
    o = keep[k]; o.name = {'rahmen': 'Rahmen', 'kette': 'Kette', 'lenkung': 'Gabel_Lenker', 'hebel_l': 'Hebel_L', 'hebel_r': 'Hebel_R',
                           'rad_v': 'Vorderrad_Teil', 'rad_h': 'Hinterrad_Teil', 'kurbel': 'Kurbel_Teil', 'pedal_l': 'Pedal_L_Teil',
                           'pedal_r': 'Pedal_R_Teil', 'staender': 'Staender_Teil'}[k]
    attach(o, p)

# Texturen 2K, Metall (B) + Rauheit (G) gepackt
tmp = tempfile.mkdtemp(prefix='rad_')
T = lambda n: Image.open(os.path.join(TEXDIR, f'Bicycle_Roadster_{n}.png'))
rs = lambda im, m: im.convert(m).resize((TEX, TEX), Image.LANCZOS)
from fahrrad_schrift_weg import fill as schrift_weg   # Markenschrift/Wappen vom Rahmen (Logo-Regel, Lord)
rs(schrift_weg(T('BaseColor'))[0], 'RGB').save(f'{tmp}/fahrrad_basecolor.png')
rs(T('Normal'), 'RGB').save(f'{tmp}/fahrrad_normal.png')
Image.merge('RGB', (Image.new('L', (TEX, TEX), 255), rs(T('Roughness'), 'L'), rs(T('Metallic'), 'L'))).save(f'{tmp}/fahrrad_orm.png')
m = bpy.data.materials.new('fahrrad_roadster'); m.use_nodes = True
nt = m.node_tree; bsdf = nt.nodes['Principled BSDF']
def img(kind, color):
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{tmp}/fahrrad_{kind}.png'); t.image.name = f'fahrrad_{kind}'
    if not color: t.image.colorspace_settings.name = 'Non-Color'
    return t
nt.links.new(img('basecolor', True).outputs[0], bsdf.inputs['Base Color'])
sep = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(img('orm', False).outputs[0], sep.inputs[0])
nt.links.new(sep.outputs[1], bsdf.inputs['Roughness']); nt.links.new(sep.outputs[2], bsdf.inputs['Metallic'])
nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(img('normal', False).outputs[0], nm.inputs['Color']); nt.links.new(nm.outputs[0], bsdf.inputs['Normal'])
for o in keep.values():
    o.data.materials.clear(); o.data.materials.append(m)
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in keep.values())
print('DREIECKE', tris)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', export_yup=True, export_apply=True, export_animations=False, export_morph=False,
                          export_image_format='JPEG', export_jpeg_quality=90)
from glb_jpeg_strip import fix as jpeg_strip
jpeg_strip(OUT)   # Blender schreibt ICC-Profile in JPEGs (Asset-Test: keine Fremd-Metadaten)
print('OK', OUT)
