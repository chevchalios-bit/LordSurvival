"""P35 (Block-Bauer 3): Kuehlmoebel Tankstelle/Laden (Fehlliste TKx-07/08) als Eigenbau.
Fotoreferenz: Getraenke-Glastuerkuehlschrank (Bauart Liebherr FKDv / Mehrtuer-Kuehlregal Shop): Korpus Stahlblech weiss,
Alu-Tuerrahmen 50 mm mit Isolierglas, Griffleiste senkrecht, Kopfblende 0,25 m (Werbeflaeche, Textur austauschbar),
Drahtroste innen, LED-Leiste, Lueftungsgitter unten. Masse 1-tuerig 0,6 x 2,0 x 0,6 m (Block 1x1), 2-tuerig 1,2 m (2x1),
3-tuerig 1,8 m (2x1). Eistruhe mit Glasschiebedeckel 1,0 x 0,85 x 0,65 m (1x1). Offenes Wandkuehlregal 2,0 x 2,0 x 0,8 m (2x1).
Glas nach Lampenregel (durchsichtig, leicht verschmutzt, Alpha-Blend aus Scan). Tueren = eigene Knoten tuer_n (Drehpunkt Rahmen).
Funktion: Container. Master v19 S23."""
import bpy, bmesh, sys, os, json
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as W

W.RAL.update({"reinweiss": (0.93, 0.93, 0.91), "verkehrsrot": (0.70, 0.12, 0.10)})
SCAN = os.path.join(W.TEX, "rusty_metal_02", "rough.jpg")


def mat_glas():
    m = bpy.data.materials.get("glas_kuehl")
    if m: return m
    import numpy as np
    from PIL import Image
    g = np.asarray(Image.open(SCAN).convert("L").resize((1024, 1024)), np.float32) / 255
    g = np.clip((g - g.mean()) * 1.6 + 0.5, 0, 1) ** 2.2 * 0.35
    rgb = np.array([0.90, 0.93, 0.94])[None, None] * (1 - g[..., None]) + np.array([0.5, 0.45, 0.38])[None, None] * g[..., None]
    a = 0.06 + 0.45 * g
    p = "/tmp/glas_kuehl.png"; Image.fromarray((np.dstack([rgb, a]) * 255).astype(np.uint8)).save(p)
    m = bpy.data.materials.new("glas_kuehl"); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = W.bild(p); L.new(t.outputs[0], b.inputs["Base Color"]); L.new(t.outputs[1], b.inputs["Alpha"])
    b.inputs["Roughness"].default_value = 0.08
    m.surface_render_method = "BLENDED"; m.use_backface_culling = False
    return m


def kuehlschrank(B, x0, x1, H=2.0, T=0.6, tueren=1, korpus=None, kopf=None):
    G = korpus; Al = W.mat_einfach("alu_eloxiert", (0.62, 0.63, 0.64), 0.32, 1.0); S = W.mat_einfach("gummi_schwarz", (0.02, 0.02, 0.02), 0.8, 0.0)
    Gl = mat_glas(); Dr = W.mat_einfach("draht_verzinkt", (0.70, 0.70, 0.68), 0.35, 1.0); Inn = W.mat_lack("reinweiss")
    y0, y1 = -T / 2, T / 2
    B.box(G, x0, x0 + 0.03, y0, y1, 0.0, H, fase=0.004); B.box(G, x1 - 0.03, x1, y0, y1, 0.0, H, fase=0.004)   # Seitenwaende
    B.box(G, x0, x1, y1 - 0.03, y1, 0.0, H, fase=0.004)                                                      # Rueckwand
    B.box(kopf, x0, x1, y0, y1, H - 0.25, H, fase=0.006)                                                     # Kopfblende (Werbeflaeche)
    B.box(G, x0, x1, y0 + 0.02, y1, 0.0, 0.14, fase=0.004)                                                   # Sockel
    for k in range(int((x1 - x0) / 0.02) // 2):                                                              # Lueftungsgitter Lamellen
        xs = x0 + 0.04 + k * 0.04
        if xs > x1 - 0.04: break
        B.box(S, xs, xs + 0.012, y0 + 0.01, y0 + 0.022, 0.03, 0.11, fase=0.0)
    B.box(Inn, x0 + 0.03, x1 - 0.03, y0 + 0.06, y1 - 0.03, 0.14, 0.16, fase=0.002)                            # Innenboden
    for z in (0.55, 0.9, 1.25, 1.55):                                                                        # Drahtroste
        for k in range(int((x1 - x0 - 0.08) / 0.025)):
            xs = x0 + 0.05 + k * 0.025
            B.box(Dr, xs - 0.002, xs + 0.002, y0 + 0.08, y1 - 0.05, z, z + 0.004, fase=0.0)
        B.box(Dr, x0 + 0.04, x1 - 0.04, y0 + 0.08, y0 + 0.088, z - 0.004, z + 0.02, fase=0.0)
    B.box(W.mat_einfach("led_leiste", (0.95, 0.95, 0.92), 0.2, 0.0), x0 + 0.04, x1 - 0.04, y0 + 0.07, y0 + 0.09, H - 0.28, H - 0.265, fase=0.0)
    bt = (x1 - x0) / tueren
    for t in range(tueren):
        a = x0 + t * bt; b = a + bt; n = len(B.obs)
        B.box(Al, a + 0.005, b - 0.005, y0 - 0.005, y0 + 0.055, 0.15, H - 0.26, fase=0.004, name=f"tuer_{t+1}")
        # Rahmen als vier Profile + Glas (Rahmen-Box ist innen ausgeschnitten: Glasflaeche vorn drueber)
        B.obs.pop()  # ersetzt durch Profile
        bpy.data.objects.remove(bpy.data.objects[f"tuer_{t+1}"])
        prof = [(a + 0.005, a + 0.055, 0.15, H - 0.26), (b - 0.055, b - 0.005, 0.15, H - 0.26), (a + 0.055, b - 0.055, 0.15, 0.22), (a + 0.055, b - 0.055, H - 0.33, H - 0.26)]
        for (u0, u1, z0, z1) in prof:
            B.box(Al, u0, u1, y0 - 0.005, y0 + 0.055, z0, z1, fase=0.004, name=f"tuer_{t+1}")
        B.box(Gl, a + 0.05, b - 0.05, y0 + 0.02, y0 + 0.028, 0.21, H - 0.32, fase=0.0, name=f"tuer_{t+1}")
        gx = b - 0.035 if t % 2 == 0 else a + 0.035
        B.box(Al, gx - 0.012, gx + 0.012, y0 - 0.04, y0 - 0.005, 0.9, 1.45, fase=0.006, name=f"tuer_{t+1}")   # Griffleiste
        B.box(S, a + 0.003, b - 0.003, y0 + 0.05, y0 + 0.06, 0.15, H - 0.26, fase=0.0, name=f"tuer_{t+1}") if False else None


def eistruhe(B, korpus):
    Gl = mat_glas(); Al = W.mat_einfach("alu_eloxiert", (0.62, 0.63, 0.64), 0.32, 1.0); Inn = W.mat_lack("reinweiss")
    L, T, H = 1.0, 0.65, 0.85
    B.box(korpus, -L / 2, L / 2, -T / 2, T / 2, 0.08, H - 0.05, fase=0.02)
    B.box(W.mat_einfach("sockel_schwarz", (0.03, 0.03, 0.03), 0.7, 0.0), -L / 2 + 0.03, L / 2 - 0.03, -T / 2 + 0.03, T / 2 - 0.03, 0.0, 0.08, fase=0.005)
    B.box(Inn, -L / 2 + 0.05, L / 2 - 0.05, -T / 2 + 0.05, T / 2 - 0.05, 0.3, H - 0.049, fase=0.0)   # Innenraum (sichtbar durch Glas)
    B.box(Al, -L / 2, L / 2, -T / 2, T / 2, H - 0.05, H - 0.03, fase=0.004)
    for k, (a, b) in enumerate(((-L / 2 + 0.02, 0.02), (-0.02, L / 2 - 0.02))):   # zwei Glasschiebedeckel
        z = H - 0.03 + 0.012 * k
        B.box(Gl, a, b, -T / 2 + 0.03, T / 2 - 0.03, z, z + 0.006, fase=0.0, name=f"tuer_{k+1}")
        B.box(Al, a, a + 0.02, -T / 2 + 0.03, T / 2 - 0.03, z, z + 0.012, fase=0.002, name=f"tuer_{k+1}")
        B.box(Al, b - 0.02, b, -T / 2 + 0.03, T / 2 - 0.03, z, z + 0.012, fase=0.002, name=f"tuer_{k+1}")


def bauen(name, art, **kw):
    W.reset(); B = W.Bau(name)
    G = W.mat_lack("reinweiss"); kopf = W.mat_lack(kw.get("kopf", "verkehrsrot"))
    if art == "truhe":
        eistruhe(B, G); masse = [1.0, 0.874, 0.65]
    else:
        n = kw["tueren"]; L = 0.6 * n
        kuehlschrank(B, -L / 2, L / 2, tueren=n, korpus=G, kopf=kopf); masse = [L, 2.0, 0.66]
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    teile = W.BW.knoten_bilden(B.obs, name, root)   # je Tuer/Deckel ein Knoten mit Clips open/close (Lord 16.12.: Behaelter = Container)
    W.BW.animieren(teile, name)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * masse[0], v.co.y * masse[2], (v.co.z + 0.5) * masse[1]))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(W.AUS, name + ".glb")
    W.BW.export_gltf(p, export_image_format="AUTO")
    print("FERTIG", name, masse); return p, masse


VARIANTEN = [("ls_block_kuehlschrank_glastuer_1x1", "schrank", dict(tueren=1)),
             ("ls_block_kuehlschrank_glastuer_2tuer_2x1", "schrank", dict(tueren=2)),
             ("ls_block_kuehlschrank_glastuer_3tuer_2x1", "schrank", dict(tueren=3, kopf="enzianblau")),
             ("ls_block_kuehlschrank_glastuer_gelb_1x1", "schrank", dict(tueren=1, kopf="signalgelb")),
             ("ls_block_eistruhe_glasdeckel_1x1", "truhe", {})]
W.RAL.update({"signalgelb": (0.86, 0.66, 0.10)})

if __name__ == "__main__":
    erg = {}
    for n, art, kw in VARIANTEN:
        p, m = bauen(n, art, **kw); erg[n] = {"pfad": p, "masse_m": m, "zustand": "heil"}
    json.dump(erg, open(os.path.join(W.AUS, "kuehl_ergebnis.json"), "w"), indent=1)
