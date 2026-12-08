"""Blender (bpy): Waffen-FBX (z. B. Lords Revolver357_Kit) -> Kit-Format fuer kit_zu_glb.py
(OBJ je Objekt+Material im Unity-Handle-Raum mit OBJ-x = -Unity-x, parts.json).
Aufruf: python3 -I fbx_zu_kit.py <fbx> <zielordner> [skala=1.0] [versatz_x,y,z=0,0,0]
Raum: Blender (x rechts, y vorn, z oben) -> Unity U = (bx, bz, by); Handle H = skala*U + versatz; OBJ = (-Hx, Hy, Hz).
Dreiecke werden so geschrieben, dass sie zur Normalen passen (Vorderseite gegen den Uhrzeigersinn)."""
import sys, os, json, bpy, bmesh, numpy as np

fbx, ziel = sys.argv[1], sys.argv[2]
skala = float(sys.argv[3]) if len(sys.argv) > 3 else 1.0
vers = np.array([float(v) for v in sys.argv[4].split(',')]) if len(sys.argv) > 4 else np.zeros(3)
os.makedirs(os.path.join(ziel, 'parts'), exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get()

def zu_obj(p):  # Blender-Weltpunkt(e) -> OBJ
    p = np.asarray(p, float); U = p[..., [0, 2, 1]]; H = U * skala + vers
    return H * np.array([-1, 1, 1])
def n_zu_obj(n):
    n = np.asarray(n, float); U = n[..., [0, 2, 1]]; o = U * np.array([-1, 1, 1])
    return o / np.maximum(np.linalg.norm(o, axis=-1, keepdims=True), 1e-12)

teile = []
for o in bpy.context.scene.objects:
    if o.type != 'MESH': continue
    oe = o.evaluated_get(dg); me = oe.to_mesh()
    me.calc_loop_triangles()
    try: me.calc_normals_split()
    except Exception: pass
    M = np.array(o.matrix_world); R = np.array(o.matrix_world.to_3x3().inverted().transposed())
    uvl = me.uv_layers.active.data if me.uv_layers.active else None
    nach_mat = {}
    for t in me.loop_triangles:
        nach_mat.setdefault(t.material_index, []).append(t)
    for mi, tris in nach_mat.items():
        mname = o.material_slots[mi].material.name if mi < len(o.material_slots) and o.material_slots[mi].material else 'Standard'
        P = []; N = []; T = []
        for t in tris:
            ps = [M @ np.array([*me.vertices[v].co, 1.0]) for v in t.vertices]
            ns = [R @ np.array(me.loops[l].normal) for l in t.loops]
            us = [tuple(uvl[l].uv) if uvl else (0.0, 0.0) for l in t.loops]
            po = zu_obj(np.array([p[:3] for p in ps])); no = n_zu_obj(np.array(ns))
            if np.dot(np.cross(po[1] - po[0], po[2] - po[0]), no.sum(0)) < 0:
                po = po[[0, 2, 1]]; no = no[[0, 2, 1]]; us = [us[0], us[2], us[1]]
            P.append(po); N.append(no); T.append(us)
        P = np.concatenate(P); N = np.concatenate(N); T = np.array(T).reshape(-1, 2)
        datei = f"{o.name.replace('.', '_')}__{mname}.obj"
        with open(os.path.join(ziel, 'parts', datei), 'w') as f:
            for p in P: f.write(f"v {p[0]:.6f} {p[1]:.6f} {p[2]:.6f}\n")
            for u in T: f.write(f"vt {u[0]:.6f} {u[1]:.6f}\n")
            for n in N: f.write(f"vn {n[0]:.6f} {n[1]:.6f} {n[2]:.6f}\n")
            for i in range(0, len(P), 3):
                f.write(f"f {i+1}/{i+1}/{i+1} {i+2}/{i+2}/{i+2} {i+3}/{i+3}/{i+3}\n")
        U = P * np.array([-1, 1, 1])
        teile.append({'file': datei, 'node': o.name, 'material': mname, 'eltern_fbx': o.parent.name if o.parent else None,
                      'min': U.min(0).round(5).tolist(), 'max': U.max(0).round(5).tolist(), 'dreiecke': len(P) // 3})
    oe.to_mesh_clear()
json.dump({'quelle': os.path.basename(fbx), 'skala': skala, 'versatz': vers.tolist(),
           'raum': 'Unity-Handle (x rechts, y oben, z vorn); OBJ-x = -Unity-x', 'parts': teile},
          open(os.path.join(ziel, 'parts.json'), 'w'), indent=1)
print('TEILE', len(teile))
