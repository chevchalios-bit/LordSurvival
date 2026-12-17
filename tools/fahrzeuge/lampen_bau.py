"""Fahrzeuglampen bauen (Lord 17.12. „Und Licht“): Fahrrad-Scheinwerfer + Rücklicht, Motorrad-Rücklicht.

Master v19 Kap. 11 (Fahrzeuge: Einsteigen, Sitzen, Steuerung …), 11h. Vorbild 7 Days: Fahrrad und Motorrad haben einen Scheinwerfer
(Spot 35 m, Kegel 52°, weiß) – die Lichtwerte setzt das Spiel (VehicleDef), hier nur die Lampenkörper. Das Fab-Fahrrad hat keine
Lampe, das Motorrad nur vorn. Eigene Geometrie, ohne Fremdquelle.

Gläser sind eigene Materialien „Linse_Vorn“ (Klarglas) und „Linse_Hinten“ (Rotglas): das Spiel lässt sie bei Licht an leuchten.
Lage im Godot-Modellraum (x rechts, y oben, −z vorn) am Modell gemessen (Vorderkante Steuerrohr, Schutzblech-Ende, Sitzbank-Ende).

Aufruf:  python3 tools/fahrzeuge/lampen_bau.py <game/assets/fahrzeuge>
"""
import sys, os, math
import bpy, bmesh
from mathutils import Vector, Matrix

ZIEL = sys.argv[-1]


def neu():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, farbe, metall, rau, alpha=1.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*farbe, 1); b.inputs['Metallic'].default_value = metall; b.inputs['Roughness'].default_value = rau
    return m


def G(x, y, z):
    """Godot-Modellraum → Blender."""
    return Vector((x, -z, y))


def zyl(bm, c, r, l, achse, seg=24, r2=None):
    rot = {'x': Matrix.Rotation(math.pi / 2, 4, 'Y'), 'y': Matrix.Rotation(math.pi / 2, 4, 'X'), 'z': Matrix.Identity(4)}[achse]
    return bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=l, matrix=Matrix.Translation(c) @ rot)


def box(bm, c, s):
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r['verts']: v.co = Vector((c[0] + v.co.x * s[0], c[1] + v.co.y * s[1], c[2] + v.co.z * s[2]))


def objekt(name, bm, m):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    me.materials.append(m)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    return ob


def export(pfad):
    bpy.ops.export_scene.gltf(filepath=pfad, export_format='GLB', export_yup=True, export_apply=True)
    print('LAMPEN', pfad)


def scheinwerfer_fahrrad(chrom, glas_v, schwarz):
    c = G(0, 0.86, -0.365)                       # Lampenmitte vor dem Steuerrohr
    bm = bmesh.new()
    zyl(bm, c + Vector((0, -0.005, 0)), 0.036, 0.07, 'y', r2=0.03)   # Gehäuse, hinten schmaler (Blender −y = hinten)
    zyl(bm, c + Vector((0, 0.033, 0)), 0.04, 0.008, 'y')              # Zierring vorn
    objekt('Lampe_Vorn_Gehaeuse', bm, chrom)
    bm = bmesh.new(); zyl(bm, c + Vector((0, 0.038, 0)), 0.033, 0.004, 'y'); objekt('Linse_Vorn', bm, glas_v)
    bm = bmesh.new()                              # Halter zum Steuerrohr
    box(bm, c + Vector((0, -0.05, -0.012)), (0.012, 0.05, 0.006))
    zyl(bm, G(0, 0.848, -0.30), 0.02, 0.022, 'z', seg=16)             # Schelle ums Steuerrohr
    objekt('Lampe_Vorn_Halter', bm, schwarz)


def ruecklicht(c, glas_h, schwarz, breite=0.05, name='Hinten'):
    bm = bmesh.new()
    box(bm, c + Vector((0, 0.006, 0)), (breite + 0.008, 0.018, 0.032))                  # Gehäuse (vorn = am Fahrzeug)
    box(bm, c + Vector((0, 0.03, -0.006)), (0.012, 0.03, 0.006))                         # Halter
    objekt(f'Licht_{name}_Gehaeuse', bm, schwarz)
    bm = bmesh.new(); box(bm, c + Vector((0, -0.006, 0)), (breite, 0.008, 0.026)); objekt('Linse_Hinten', bm, glas_h)


def main():
    os.makedirs(os.path.join(ZIEL, 'fahrrad'), exist_ok=True)
    # Fahrrad: Scheinwerfer + Rücklicht am Schutzblech
    neu()
    chrom = mat('Lampe_Chrom', (0.75, 0.75, 0.73), 1.0, 0.22)
    schwarz = mat('Lampe_Schwarz', (0.03, 0.03, 0.03), 0.3, 0.5)
    glas_v = mat('Linse_Vorn', (0.92, 0.9, 0.82), 0.0, 0.05)
    glas_h = mat('Linse_Hinten', (0.45, 0.02, 0.02), 0.0, 0.1)
    scheinwerfer_fahrrad(chrom, glas_v, schwarz)
    ruecklicht(G(0, 0.60, 0.885), glas_h, schwarz, 0.045)
    export(os.path.join(ZIEL, 'fahrrad', 'fahrrad_lampen.glb'))
    # Motorrad: Rücklicht am Sitzbank-Ende (Scheinwerfer hat das Modell)
    neu()
    schwarz = mat('Lampe_Schwarz', (0.03, 0.03, 0.03), 0.3, 0.5)
    glas_h = mat('Linse_Hinten', (0.45, 0.02, 0.02), 0.0, 0.1)
    ruecklicht(G(0, 0.965, 0.60), glas_h, schwarz, 0.07)
    export(os.path.join(ZIEL, 'motorrad', 'motorrad_ruecklicht.glb'))


main()
