"""P33 (Block-Bauer 3): Ladenregale (Tankstellen-Shop/Supermarkt) als Eigenbau.
Fotoreferenz: Ladenbausystem Bauart Tegometall/Wanzl: Lochstaender 30x60 mm (Lochraster 25 mm), Fachboeden 0,5 mm Stahl mit
Preisleiste 39 mm vorn, Rueckwand gelocht, Sockelblende, Feldbreite 1,0 m, Hoehe 1,6/2,0 m, Wandregal T 0,5 m, Gondel T 1,0 m,
Farbe RAL 9006 weissaluminium / 7016 anthrazit. Master v19 S23 (Tankstelle/Gewerbe), Moebelraster ganze Bloecke, Wandmoebel an die Wand.
Funktion: Container (Ware als Beute, Slots im Spiel). Ausgabe heil-GLB, Zustaende mit p30.
Aufruf: python p33_ladenregal.py <aus> <tex>"""
import bpy, bmesh, sys, os, json
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as W

W.RAL.update({"weissalu": (0.64, 0.65, 0.65), "verkehrsweiss": (0.92, 0.92, 0.90)})


def staender(B, G, x, y0, y1, h):
    B.box(G, x - 0.015, x + 0.015, y0, y1, 0.0, h, fase=0.002)
    # Lochung als echte Schlitze vorn (Raster 25 mm) -> sichtbar dunkle Schlitzleiste
    S = W.mat_einfach("schlitz_dunkel", (0.02, 0.02, 0.02), 0.8, 0.0)
    B.box(S, x - 0.004, x + 0.004, y0 - 0.0005, y0 + 0.001, 0.12, h - 0.03, fase=0.0)


def fachboden(B, G, P, x0, x1, y0, y1, z, neigung=False):
    B.box(G, x0, x1, y0, y1, z, z + 0.022, fase=0.002)                      # Boden mit Kantung
    B.box(P, x0, x1, y0 - 0.006, y0, z - 0.017, z + 0.022, fase=0.001)       # Preisleiste 39 mm, Kunststoff
    B.box(G, x0 + 0.002, x1 - 0.002, y1 - 0.004, y1, z + 0.022, z + 0.05, fase=0.0)  # Aufkantung hinten


def regal(name, breite=1.0, hoehe=2.0, tiefe=0.5, boeden=5, doppelt=False, farbe="weissalu", rueck="gelocht", kopf=False):
    W.reset(); B = W.Bau(name)
    G = W.mat_lack(farbe); P = W.mat_einfach("preisleiste", (0.86, 0.86, 0.84), 0.45, 0.0)
    R = W.mat_lochwand(farbe) if rueck == "gelocht" else G
    K = W.mat_lack("verkehrsweiss") if farbe == "weissalu" else G
    seiten = [(-tiefe + 0.04, 0.0)] if not doppelt else [(-tiefe / 2, -0.02), (0.02, tiefe / 2)]
    # Staender (zwei je Seite, mittig fuer Gondel gemeinsam)
    for x in (-breite / 2 + 0.015, breite / 2 - 0.015):
        if not doppelt:
            staender(B, G, x, -0.02, 0.04, hoehe)
        else:
            staender(B, G, x, -0.04, 0.04, hoehe)
    # Fuesse/Sockel
    for (ya, yb) in seiten:
        vorn = ya if ya < 0 else yb
        sg = -1 if ya < 0 else 1
        for x in (-breite / 2 + 0.015, breite / 2 - 0.015):
            B.box(G, x - 0.015, x + 0.015, min(vorn, 0), max(vorn, 0), 0.0, 0.10, fase=0.002)
        B.box(K, -breite / 2 + 0.03, breite / 2 - 0.03, vorn - sg * 0.0 - 0.006 if sg < 0 else vorn, vorn + 0.006 if sg < 0 else vorn + 0.006, 0.0, 0.12, fase=0.002)  # Sockelblende
        # Fachboeden
        abst = (hoehe - 0.30) / boeden
        for k in range(boeden + 1):
            z = 0.12 + k * abst if k > 0 else 0.12
            if z > hoehe - 0.15: break
            y0, y1 = (vorn, -0.02) if sg < 0 else (0.02, vorn)
            if sg < 0:
                fachboden(B, G, P, -breite / 2 + 0.03, breite / 2 - 0.03, y0, y1, z)
            else:  # Rueckseite der Gondel gespiegelt: Front bei +y
                B.box(G, -breite / 2 + 0.03, breite / 2 - 0.03, y0, y1, z, z + 0.022, fase=0.002)
                B.box(P, -breite / 2 + 0.03, breite / 2 - 0.03, y1, y1 + 0.006, z - 0.017, z + 0.022, fase=0.001)
    # Rueckwand
    B.box(R, -breite / 2 + 0.03, breite / 2 - 0.03, -0.003, 0.003, 0.12, hoehe - 0.02, fase=0.0, uvm=1 / 0.38)
    B.box(G, -breite / 2, breite / 2, -0.02, 0.02, hoehe - 0.03, hoehe, fase=0.002)      # Abdeckprofil oben
    if kopf:  # Stirnseite: Seitenwand geschlossen
        for x in (-breite / 2 - 0.004, breite / 2):
            B.box(G, x, x + 0.004, -tiefe / 2, tiefe / 2 if doppelt else 0.0, 0.10, hoehe * 0.6, fase=0.001)
    # Ausrichten: Wandregal steht mit Rueckseite an der Blockkante (Wand) -> verschieben, Front -y
    wurzel = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(wurzel)
    bpy.ops.object.select_all(action="DESELECT")
    for o in B.obs: o.select_set(True)
    bpy.context.view_layer.objects.active = B.obs[0]; bpy.ops.object.join(); ob = bpy.context.view_layer.objects.active
    ob.name = name + "_mesh"; ob.parent = wurzel
    W_b = W  # Kollision Quader
    tmin = -tiefe + 0.04 if not doppelt else -tiefe / 2; tmax = tiefe / 2 if doppelt else 0.04
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * breite, (tmin + tmax) / 2 + v.co.y * (tmax - tmin), (v.co.z + 0.5) * hoehe))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = wurzel
    # Mitte auf Stellflaeche legen
    dy = -(tmin + tmax) / 2
    for o in (ob, co): o.location.y += dy
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(W.AUS, name + ".glb")
    bpy.ops.export_scene.gltf(filepath=p, export_format="GLB", use_selection=True, export_image_format="AUTO", export_yup=True)
    print("FERTIG", name, [breite, hoehe, round(tmax - tmin, 3)])
    return p, [breite, hoehe, round(tmax - tmin, 3)]


VARIANTEN = [
    ("ls_block_ladenregal_wand_hoch_1x1", dict(hoehe=2.0, tiefe=0.5, boeden=5)),
    ("ls_block_ladenregal_wand_niedrig_1x1", dict(hoehe=1.4, tiefe=0.5, boeden=3)),
    ("ls_block_ladenregal_gondel_1x1", dict(hoehe=1.6, tiefe=0.9, boeden=4, doppelt=True)),
    ("ls_block_ladenregal_gondel_kopf_1x1", dict(hoehe=1.6, tiefe=0.9, boeden=4, doppelt=True, kopf=True)),
    ("ls_block_ladenregal_wand_anthrazit_1x1", dict(hoehe=2.0, tiefe=0.5, boeden=5, farbe="anthrazit", rueck="glatt")),
]

if __name__ == "__main__":
    erg = {}
    for n, kw in VARIANTEN:
        p, m = regal(n, **kw); erg[n] = {"pfad": p, "masse_m": m, "zustand": "heil"}
    json.dump(erg, open(os.path.join(W.AUS, "ladenregal_ergebnis.json"), "w"), indent=1)
