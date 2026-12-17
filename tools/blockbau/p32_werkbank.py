"""P32 (Block-Bauer 3): Werkstatt-Werkbaenke als Eigenbau (keine passende CC0-Vorlage, Quellenpruefung siehe QS_CHECK).
Fotoreferenz: Industrie-Werkbank Bauart Bedrunka+Hirth / Lista (Stahlgestell RAL 7035, Schubladencontainer RAL 5012,
Buche-Multiplexplatte 40 mm, 2000 x 750 x 840 mm). Master v19 S21/S23, Moebelraster 7DtD (Stellflaeche ganze Bloecke).
Material je Flaeche aus Poly-Haven-Scans (CC0): Platte = plywood, Lack = Farbton + Rauheit aus Scan rusty_metal_02,
Lochwand = exaktes Lochbild 10 mm / Raster 38 mm (Alpha-Maske), Griffleisten Alu.
Ausgabe: heil-GLB je Variante; Zustaende danach mit p30_zustaende.py.
Aufruf: python p32_werkbank.py <ausordner> <texordner>"""
import bpy, bmesh, sys, os, math, json
import numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p36_beweglich as BW

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
AUS, TEX = argv[0], argv[1]
os.makedirs(AUS, exist_ok=True)

RAL = {"lichtgrau": (0.84, 0.84, 0.82), "lichtblau": (0.23, 0.45, 0.66), "anthrazit": (0.22, 0.24, 0.26),   # sRGB nach RAL-Farbkarte (7035, 5012, 7016, 3000, 6011, 5010)
       "feuerrot": (0.65, 0.13, 0.12), "resedagruen": (0.35, 0.48, 0.36), "enzianblau": (0.05, 0.25, 0.45)}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def bild(p, nonc=False):
    im = bpy.data.images.load(p, check_existing=True)
    if nonc: im.colorspace_settings.name = "Non-Color"
    return im


def mat_holz():
    m = bpy.data.materials.get("multiplex_buche")
    if m: return m
    m = bpy.data.materials.new("multiplex_buche"); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = bild(f"{TEX}/plywood/diff.jpg"); L.new(t.outputs[0], b.inputs["Base Color"])
    a = N.new("ShaderNodeTexImage"); a.image = bild(f"{TEX}/plywood/arm.jpg", True); s = N.new("ShaderNodeSeparateColor"); L.new(a.outputs[0], s.inputs[0])
    L.new(s.outputs[1], b.inputs["Roughness"]); L.new(s.outputs[2], b.inputs["Metallic"])
    n = N.new("ShaderNodeTexImage"); n.image = bild(f"{TEX}/plywood/nor.jpg", True); nm = N.new("ShaderNodeNormalMap"); L.new(n.outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], b.inputs["Normal"])
    return m


def lack_bilder(farbe, name):
    """Albedo = RAL-Farbton x leichte Helligkeitsschwankung aus Scan (+-6 %), ARM aus Scan-Rauheit (0,32..0,55)."""
    from PIL import Image
    pa = f"/tmp/lack_{name}_" + "".join("%02x" % int(c * 255) for c in farbe) + "_alb.png"; pr = f"/tmp/lack_arm.png"   # Farbe im Namen: kein veralteter Cache
    if not os.path.exists(pa):
        g = np.asarray(Image.open(f"{TEX}/rusty_metal_02/rough.jpg").convert("L").resize((1024, 1024)), np.float32) / 255
        g = (g - g.mean()) / (g.std() + 1e-6)
        srgb = np.array(farbe, np.float32)   # RAL-Werte als sRGB (Farbkarte)
        alb = np.clip(srgb[None, None] * (1 + 0.012 * g[..., None]), 0, 1)
        Image.fromarray((alb * 255).astype(np.uint8)).save(pa)
        if not os.path.exists(pr):
            r = np.clip(0.42 + 0.04 * g, 0.34, 0.52)
            Image.fromarray((np.dstack([np.ones_like(r), r, np.zeros_like(r)]) * 255).astype(np.uint8)).save(pr)
    return pa, pr


def mat_lack(farbname):
    nm = "lack_" + farbname
    m = bpy.data.materials.get(nm)
    if m: return m
    pa, pr = lack_bilder(RAL[farbname], farbname)
    m = bpy.data.materials.new(nm); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = bild(pa); L.new(t.outputs[0], b.inputs["Base Color"])
    a = N.new("ShaderNodeTexImage"); a.image = bild(pr, True); s = N.new("ShaderNodeSeparateColor"); L.new(a.outputs[0], s.inputs[0])
    L.new(s.outputs[1], b.inputs["Roughness"]); L.new(s.outputs[2], b.inputs["Metallic"])
    return m


def mat_einfach(nm, farbe, rau, metall):
    m = bpy.data.materials.get(nm)
    if m: return m
    m = bpy.data.materials.new(nm); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*farbe, 1); b.inputs["Roughness"].default_value = rau; b.inputs["Metallic"].default_value = metall
    return m


def mat_lochwand(farbname):
    """Lochwand: exaktes Lochbild 10 mm Durchmesser, Raster 38 mm (Euro-Lochwand), als Alpha-Maske 1 Kachel = 0,38 m."""
    nm = "lochwand_" + farbname
    m = bpy.data.materials.get(nm)
    if m: return m
    from PIL import Image
    gr = 1024; n = 10; zell = gr / n; r = zell * (10 / 38) / 2
    y, x = np.mgrid[0:gr, 0:gr].astype(np.float32)
    dx = (x % zell) - zell / 2; dy = (y % zell) - zell / 2
    loch = np.sqrt(dx * dx + dy * dy) < r
    pa, pr = lack_bilder(RAL[farbname], farbname)
    alb = np.asarray(Image.open(pa).convert("RGB").resize((gr, gr)), np.uint8)
    a = np.where(loch, 0, 255).astype(np.uint8)
    p = f"/tmp/lochwand_{farbname}.png"; Image.fromarray(np.dstack([alb, a])).save(p)
    m = bpy.data.materials.new(nm); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = bild(p); L.new(t.outputs[0], b.inputs["Base Color"]); L.new(t.outputs[1], b.inputs["Alpha"])
    b.inputs["Roughness"].default_value = 0.45
    m.surface_render_method = "DITHERED"; m.use_backface_culling = False
    m["alpha_clip"] = True
    return m


class Bau:
    def __init__(self, name):
        self.name = name; self.obs = []

    def box(self, mat, x0, x1, y0, y1, z0, z1, fase=0.002, uvm=1.0, name=None):
        """Quader in Metern; Blender-Achsen: x Breite, y Tiefe (Front = -y), z Hoehe. Fase per Bevel."""
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co = Vector(((x0 + x1) / 2 + v.co.x * (x1 - x0), (y0 + y1) / 2 + v.co.y * (y1 - y0), (z0 + z1) / 2 + v.co.z * (z1 - z0)))
        if fase > 0:
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(fase, (x1 - x0) / 3, (y1 - y0) / 3, (z1 - z0) / 3), segments=2, affect="EDGES", profile=0.7)
        uv = bm.loops.layers.uv.new("UVMap")
        for f in bm.faces:
            ax = max(range(3), key=lambda i: abs(f.normal[i]))
            for l in f.loops:
                c = l.vert.co
                u, v = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][ax]
                l[uv].uv = (u * uvm, v * uvm)
        me = bpy.data.meshes.new(name or "teil"); bm.to_mesh(me); bm.free()
        me.materials.append(mat)
        ob = bpy.data.objects.new(name or "teil", me); bpy.context.scene.collection.objects.link(ob)
        self.obs.append(ob); return ob

    def rohr(self, mat, a, b, s=0.04, wand=True):
        """Vierkantrohr s x s von a nach b (achsparallel)."""
        lo = [min(a[i], b[i]) for i in range(3)]; hi = [max(a[i], b[i]) for i in range(3)]
        for i in range(3):
            if hi[i] - lo[i] < s: c = (lo[i] + hi[i]) / 2; lo[i], hi[i] = c - s / 2, c + s / 2
        return self.box(mat, lo[0], hi[0], lo[1], hi[1], lo[2], hi[2], fase=0.004)


def container(B, x0, breite, tiefe, hoehe, fronten, korpus, front, griff, y_front=-0.375):
    """Schubladencontainer (Lord 16.12. 11:36: Behaelter = Container): hohler Korpus (Front offen), Schubladen mit Kasten
    (Boden, Seiten, Rueckwand) und Front, Griffleiste, Etikettrahmen je Knoten schublade_n; Schranktuer mit Griff = tuer_n."""
    y0 = y_front + 0.02; z0 = 0.06; w = 0.015; y1 = y0 + tiefe; x1 = x0 + breite
    for (a, b, c, d, e, f) in ((x0, x0 + w, y0, y1, z0, z0 + hoehe), (x1 - w, x1, y0, y1, z0, z0 + hoehe),     # Seiten
                               (x0, x1, y0, y1, z0, z0 + w), (x0, x1, y0, y1, z0 + hoehe - w, z0 + hoehe),        # Boden, Deckel
                               (x0, x1, y1 - w, y1, z0, z0 + hoehe)):                                             # Rueckwand
        B.box(korpus, a, b, c, d, e, f, fase=0.002)
    B.box(B.dunkel, x0 + w, x1 - w, y1 - w - 0.002, y1 - w, z0 + w, z0 + hoehe - w, fase=0.0)                     # Innenraum dunkel
    z = z0 + hoehe - 0.01; k = 0
    for h in fronten:
        k += 1; z1 = z; zz = z - h + 0.004
        if h > 0.3:  # Schranktuer mit Fachboden dahinter
            n = f"tuer_{k}"
            B.box(front, x0 + 0.006, x1 - 0.006, y0 - 0.02, y0, zz, z1, fase=0.003, name=n)
            B.box(griff, x1 - 0.06, x1 - 0.045, y0 - 0.045, y0 - 0.02, z1 - 0.18, z1 - 0.04, fase=0.004, name=n)
            B.box(korpus, x0 + w, x1 - w, y0 + 0.03, y1 - w, (zz + z1) / 2 - 0.008, (zz + z1) / 2, fase=0.001)     # Fachboden
        else:
            n = f"schublade_{k}"
            B.box(front, x0 + 0.006, x1 - 0.006, y0 - 0.02, y0, zz, z1, fase=0.003, name=n)
            B.box(griff, x0 + 0.03, x1 - 0.03, y0 - 0.034, y0 - 0.02, z1 - 0.022, z1 - 0.006, fase=0.003, name=n)   # Alu-Griffleiste
            B.box(griff, x0 + 0.04, x1 - 0.04, y0 - 0.026, y0 - 0.02, z1 - 0.030, z1 - 0.022, fase=0.0, name=n)
            B.box(griff, x0 + breite / 2 - 0.045, x0 + breite / 2 + 0.045, y0 - 0.024, y0 - 0.02, zz + 0.02, zz + 0.05, fase=0.001, name=n)  # Etikettrahmen
            # Schubladenkasten 1 mm Stahlblech (lackiert), innen Antirutschmatte
            xa, xb, yb = x0 + w + 0.012, x1 - w - 0.012, y1 - w - 0.01; za, zb = zz + 0.01, z1 - 0.025
            for (a, b, c, d, e, f) in ((xa, xb, y0, yb, za, za + 0.004), (xa, xa + 0.004, y0, yb, za, zb), (xb - 0.004, xb, y0, yb, za, zb),
                                       (xa, xb, yb - 0.004, yb, za, zb)):
                B.box(korpus, a, b, c, d, e, f, fase=0.0, name=n)
            B.box(B.matte, xa + 0.004, xb - 0.004, y0 + 0.002, yb - 0.004, za + 0.004, za + 0.007, fase=0.0, name=n)
        z -= h
    # Sockel
    B.box(korpus, x0 + 0.02, x1 - 0.02, y0 + 0.03, y1 - 0.03, 0.0, z0, fase=0.003)


def werkbank(name, L, farbe_gestell, farbe_front, cont, lochwand=False, unterboden=True, tiefe=0.75, hoehe=0.84, platte="holz",
             lw_hoehe=0.95, extra=None):
    """extra(B, mats): Zusatzteile (Werkzeug, Schraubstock ...) vor dem Zusammenfuehren; lw_hoehe = Lochwand ueber der Platte."""
    reset(); B = Bau(name)
    G = mat_lack(farbe_gestell); F = mat_lack(farbe_front); A = mat_einfach("alu_eloxiert", (0.62, 0.63, 0.64), 0.32, 1.0)
    K = mat_einfach("kunststoff_schwarz", (0.03, 0.03, 0.03), 0.6, 0.0)
    B.dunkel = mat_einfach("innen_dunkel", (0.05, 0.05, 0.055), 0.8, 0.0); B.matte = mat_einfach("gummimatte", (0.035, 0.035, 0.035), 0.9, 0.0)
    H = mat_holz() if platte == "holz" else mat_lack("anthrazit")
    yf, yb = -tiefe / 2, tiefe / 2; d = 0.04; zp = hoehe - 0.04
    # Platte 40 mm, Multiplex-Kante sichtbar (Fase 3 mm)
    B.box(H, -L / 2, L / 2, yf, yb, zp, hoehe, fase=0.003, uvm=0.8)
    # Gestell: Beine an den Enden, Zarge unter der Platte, Laengstraverse hinten, Fussplatten + Stellfuesse
    for sx in (-1, 1):
        x = sx * (L / 2 - 0.05)
        for y in (yf + 0.06, yb - 0.06):
            B.rohr(G, (x, y, 0.035), (x, y, zp - 0.04), d)
            B.box(K, x - 0.03, x + 0.03, y - 0.03, y + 0.03, 0.0, 0.012, fase=0.004)       # Stellfuss Kunststoff
            B.box(A, x - 0.006, x + 0.006, y - 0.006, y + 0.006, 0.012, 0.035, fase=0.0)    # Gewindestange
        B.rohr(G, (x, yf + 0.06, 0.16), (x, yb - 0.06, 0.16), d)
        B.rohr(G, (x, yf + 0.06, zp - 0.06), (x, yb - 0.06, zp - 0.06), d)
    B.rohr(G, (-L / 2 + 0.05, yb - 0.06, zp - 0.06), (L / 2 - 0.05, yb - 0.06, zp - 0.06), d)
    B.rohr(G, (-L / 2 + 0.05, yf + 0.06, zp - 0.06), (L / 2 - 0.05, yf + 0.06, zp - 0.06), d)
    B.rohr(G, (-L / 2 + 0.05, yb - 0.06, 0.16), (L / 2 - 0.05, yb - 0.06, 0.16), d)
    if unterboden:
        B.box(G, -L / 2 + 0.07, L / 2 - 0.07, yf + 0.08, yb - 0.04, 0.18, 0.195, fase=0.002)   # Stahlboden
        B.box(G, -L / 2 + 0.07, L / 2 - 0.07, yb - 0.05, yb - 0.04, 0.195, 0.24, fase=0.0)    # Aufkantung hinten
    for (x0, br, fronten) in cont:
        container(B, x0, br, tiefe - 0.08, zp - 0.07, fronten, G, F, A, y_front=yf + 0.005)
    if lochwand:
        LW = mat_lochwand(farbe_gestell)
        for sx in (-1, 1):
            x = sx * (L / 2 - 0.05)
            B.rohr(G, (x, yb - 0.03, hoehe), (x, yb - 0.03, hoehe + lw_hoehe), d)
        B.box(LW, -L / 2 + 0.07, L / 2 - 0.07, yb - 0.035, yb - 0.033, hoehe + 0.08, hoehe + lw_hoehe - 0.05, fase=0.0, uvm=1 / 0.38)
        B.rohr(G, (-L / 2 + 0.05, yb - 0.03, hoehe + lw_hoehe - 0.02), (L / 2 - 0.05, yb - 0.03, hoehe + lw_hoehe - 0.02), d)
    if extra: extra(B, {"gestell": G, "front": F, "alu": A, "kunststoff": K, "holz": H})
    # Zusammenfuehren: Gestell/Platte ein Netz, Schubladen/Tueren eigene Knoten (spaeter animierbar)
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    teile = BW.knoten_bilden(B.obs, name, root, fest_name=name + "_korpus")
    BW.animieren(teile, name)
    # Kollision: Quader ueber Stellflaeche bis Plattenoberkante (+ Lochwand)
    hz = hoehe + (lw_hoehe if lochwand else 0)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * L, v.co.y * tiefe, (v.co.z + 0.5) * hz))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(AUS, name + ".glb")
    BW.export_gltf(p, export_image_format="AUTO")
    print("FERTIG", name, [L, round(hz, 3), tiefe])
    return p, [L, round(hz, 3), tiefe]


VARIANTEN = [
    # name, Laenge, Gestell, Front, Container [(x0, breite, fronten)], Lochwand
    ("ls_block_werkbank_container_2x1", 2.0, "lichtgrau", "lichtblau", [(-0.92, 0.58, [0.10, 0.12, 0.15, 0.30])], False),
    ("ls_block_werkbank_doppelcontainer_2x1", 2.0, "lichtgrau", "lichtblau", [(-0.92, 0.58, [0.10, 0.12, 0.15, 0.30]), (0.36, 0.58, [0.10, 0.10, 0.12, 0.35])], False),
    ("ls_block_werkbank_lochwand_2x1", 2.0, "anthrazit", "feuerrot", [(0.36, 0.58, [0.10, 0.12, 0.15, 0.30])], True),
    ("ls_block_werkbank_kurz_1x1", 1.0, "resedagruen", "resedagruen", [(-0.42, 0.45, [0.12, 0.12, 0.45])], False),
    ("ls_block_werkbank_lang_3x1", 3.0, "lichtgrau", "enzianblau", [(-1.42, 0.58, [0.10, 0.12, 0.15, 0.30]), (0.86, 0.58, [0.66])], True),
]

if __name__ == "__main__":
    erg = {}
    for (n, L, g, f, c, lw) in VARIANTEN:
        p, masse = werkbank(n, L, g, f, c, lochwand=lw)
        erg[n] = {"pfad": p, "masse_m": masse, "zustand": "heil"}
    json.dump(erg, open(os.path.join(AUS, "werkbank_ergebnis.json"), "w"), indent=1)
