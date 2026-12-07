"""Posen-glb je Nahkampfgriff (mit 3-cm-Stiel) für die Spiel-Vorschau-Szene des TA, plus Kameras (Godot-Koordinaten).
Nur für die Vorschau wird der Arm per IK vor die Augen gehoben (Schulter/Ellbogen); Hand und Finger bleiben wie im Clip.
python vorschau_nahkampf.py -- <griffe.blend> <ausgabeordner>"""
import bpy, sys, os, json, math
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0]); OUT = a[1]; os.makedirs(OUT, exist_ok=True)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from naht_zu import naht_zu; naht_zu()
ber = json.load(open(os.path.join(os.path.dirname(a[0]), 'griffe_bericht.json')))['griffe']
tgt = bpy.data.objects['spieler']
for o in bpy.data.objects:
    if o.name in ('spieler_LOD1',): o.hide_set(True); o.hide_render = True
kopf = bpy.data.objects.get('spieler_Kopf')
holz = bpy.data.materials.new('stiel_holz'); holz.use_nodes = True
bs = holz.node_tree.nodes['Principled BSDF']; bs.inputs['Base Color'].default_value = (0.36, 0.23, 0.12, 1); bs.inputs['Roughness'].default_value = 0.65
auge = bpy.data.objects['Augen'].matrix_world.translation.copy()
def g(v): return [round(v.x, 4), round(v.z, 4), round(-v.y, 4)]
ANS = {}
for name, info in ber.items():
    if name[-2] != '_': continue
    t = name[-1]; sgn = -1 if tgt.data.bones['hand_r'].head_local.x < 0 else 1
    side = sgn if t == 'r' else -sgn
    for pb in tgt.pose.bones: pb.matrix_basis = Matrix(); pb.constraints.clear() if False else None
    tgt.animation_data.action = bpy.data.actions['ego_nahkampf_' + name]
    # Arm per IK vor die Augen (nur Vorschau): Ziel 33 cm vor, 30 cm unter den Augen, 17 cm zur Seite
    ziel = bpy.data.objects.new('ik_ziel', None); bpy.context.scene.collection.objects.link(ziel)
    ziel.location = auge + Vector((side * 0.17, -0.33, -0.30))
    pol = bpy.data.objects.new('ik_pol', None); bpy.context.scene.collection.objects.link(pol)
    pol.location = auge + Vector((side * 0.6, 0.1, -0.6))
    ik = tgt.pose.bones[f'lowerarm_{t}'].constraints.new('IK'); ik.target = ziel; ik.chain_count = 2
    ik.pole_target = pol; ik.pole_angle = math.radians(-90 if t == 'r' else -90)
    bpy.context.scene.frame_set(0); bpy.context.view_layer.update()
    # Hand: Unterarm-Rahmen beibehalten (Handgelenk gerade wie im Clip)
    H = tgt.matrix_world @ tgt.pose.bones[f'hand_{t}'].matrix
    stiel = None
    if '_c' in info:
        # Stiel aus dem Clip-Rahmen (relativ zu hand_*) an die gehobene Hand hängen
        c = H @ Vector(info['mitte']); ax = (H.to_3x3() @ Vector(info['achse'])).normalized(); nrm = (H.to_3x3() @ Vector(info['normale'])).normalized()
        bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=info['stiel_radius'], depth=float(os.environ.get('STIEL_VORSCHAU_LAENGE', '0.28')), location=c)
        stiel = bpy.context.active_object; stiel.rotation_euler = Vector((0, 0, 1)).rotation_difference(ax).to_euler()
        stiel.data.materials.append(holz); stiel.name = 'stiel'; bpy.ops.object.shade_smooth()
        for _p in stiel.data.polygons: _p.use_smooth = len(_p.vertices) == 4   # Deckel flach, sonst wirkt das Ende wie ein offenes Rohr
    else:
        P = lambda n: tgt.matrix_world @ tgt.pose.bones[n].head
        Tt = lambda n: tgt.matrix_world @ tgt.pose.bones[n].tail
        ax = (P(f'index_01_{t}') - P(f'pinky_01_{t}')).normalized()
        c = (P(f'index_01_{t}') + P(f'pinky_01_{t}') + P(f'hand_{t}')) / 3
        sp = sum((Tt(f'{f}_03_{t}') for f in ('index', 'middle', 'ring', 'pinky')), Vector()) / 4
        nrm = sp - c; nrm = (nrm - ax * nrm.dot(ax)).normalized()
    hc = c
    fdir = (H.to_3x3() @ Vector((0, 1, 0))).normalized()
    # Korrekturform faust_<t> (Blendshape in v2) mit dem Faustgriff auf FORMWERT (Standard 1)
    for o in bpy.data.objects:
        if o.type == 'MESH' and o.data.shape_keys:
            for kb in o.data.shape_keys.key_blocks:
                if kb.name.startswith('faust_'): kb.value = float(os.environ.get('FORMWERT', '1')) if (kb.name == f'faust_{t}' and '_c' not in info) else 0.0
    # Netz mit angewandter Pose exportieren (ohne Skin)
    bpy.ops.object.select_all(action='DESELECT')
    vis = [o for o in bpy.data.objects if o.type == 'MESH' and not o.hide_get() and o.name != 'Icosphere']
    for o in vis: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, f'griff_{name}.glb'), use_selection=True, export_apply=True,
                              export_skins=False, export_animations=False, export_morph=False)
    def cam(p): return [g(p), g(hc)]
    D = 0.20
    q = nrm.cross(ax).normalized() * (1 if t == 'r' else -1)   # quer zu Stiel und Handflächennormale (links gespiegelt)
    kams = [('ego', [g(auge + Vector((0, -0.02, 0))), g(hc)]), ('ego_nah', [g(auge + (hc - auge) * 0.6), g(hc)])]
    kams += [(k, cam(hc + v.normalized() * D)) for k, v in (
        ('handflaeche', nrm + ax * 0.35), ('handruecken', -nrm + ax * 0.2), ('quer_fingerseite', q + ax * 0.3),
        ('quer_gelenkseite', -q + ax * 0.3), ('unten_kleinfinger', -ax * 0.8 - nrm * 0.5 + q * 0.4),
        ('oben_daumen', ax * 0.8 - nrm * 0.5 + q * 0.3))]
    if '_c' not in info:
        # Faust: Kameras um die Faust im Handrahmen, alle vor dem Handgelenk (Arm nicht im Bild), 22 cm Abstand
        P = lambda n: tgt.matrix_world @ tgt.pose.bones[n].head
        mcp = sum((P(f'{f}_01_{t}') for f in ('index', 'middle', 'ring', 'pinky')), Vector()) / 4
        hcf = mcp + fdir * 0.02
        quer = (P(f'index_01_{t}') - P(f'pinky_01_{t}')); quer = (quer - fdir * quer.dot(fdir)).normalized()   # zur Daumenseite
        palm = nrm - fdir * nrm.dot(fdir); palm = (palm - quer * palm.dot(quer)).normalized()
        def cf(v): return [g(hcf + v.normalized() * 0.22), g(hcf)]
        kams = [('ego', [g(auge + Vector((0, -0.02, 0))), g(hcf)]), ('ego_nah', [g(auge + (hcf - auge) * 0.6), g(hcf)])]
        kams += [(k, cf(v)) for k, v in (('knoechel', fdir), ('handflaeche', fdir * 0.6 + palm), ('unten', palm - fdir * 0.15 + quer * 0.2),
                                          ('daumenseite', quer + fdir * 0.4), ('kleinfingerseite', -quer + fdir * 0.4),
                                          ('handruecken', -palm + fdir * 0.5))]
        # Gegenlicht: waagerechter Kranz, je 60°, das dunkelste Bild zeigt die Faust gegen den Himmel
        for k in range(6):
            w_ = math.radians(60 * k); v = Vector((math.cos(w_), math.sin(w_), 0.35))
            kams.append((f'kranz{k * 60}', cf(v)))
    ANS[f'griff_{name}'] = dict(kameras=[(n, p, z) for n, (p, z) in kams])
    if stiel: bpy.data.objects.remove(stiel)
    tgt.pose.bones[f'lowerarm_{t}'].constraints.remove(ik); bpy.data.objects.remove(ziel); bpy.data.objects.remove(pol)
json.dump(ANS, open(os.path.join(OUT, 'ansichten.json'), 'w'), indent=1)
print('OK')
