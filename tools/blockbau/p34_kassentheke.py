"""P34 (Block-Bauer 3): Kassentheke Tankstelle (Fehlliste TKx-06: gerade/ecke/ende/klappe) als Eigenbau.
Fotoreferenz: Tankstellen-Kassentresen (Shopbau): Korpus Spanplatte HPL, Front mit Sockel-Edelstahlleiste 100 mm,
Arbeitsplatte 38 mm HPL mit ABS-Kante, ueberstehende Kundenablage (Hoehe 1,05 m) vorn, Arbeitshoehe innen 0,90 m,
Rueckseite offene Faecher. Masse: Tiefe 0,70 m (Block 1), Laenge je Block 1,0 m. Lord 15.12.: keine Aufsteller/Kleindetails.
Material je Flaeche: Platte = Poly Haven plywood-Scan als Holzdekor, Front = Lack (Farbe frei, Firmenfarbe), Sockel = Edelstahl gebuerstet.
Master v19 S23 (Tankstelle), Moebelraster ganze Bloecke. Funktion: statisch (Klappe: tuer_1 eigener Knoten, spaeter animierbar)."""
import bpy, bmesh, sys, os, json
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as W

W.RAL.update({"graphit": (0.26, 0.27, 0.28), "signalgelb": (0.86, 0.66, 0.10), "verkehrsrot": (0.70, 0.12, 0.10), "perlweiss": (0.88, 0.86, 0.80)})
T, H_IN, H_AUS = 0.70, 0.90, 1.05


def modul(B, x0, x1, Fr, Pl, Ed, K, mit_ablage=True, seite_l=False, seite_r=False, klappe=False):
    y0, y1 = -T / 2, T / 2   # vorn = Kunde (-y), hinten = Personal (+y)
    if klappe:   # Durchgang: Klappe auf Hoehe Arbeitsplatte + Pendeltuer unten
        B.box(Pl, x0 + 0.01, x1 - 0.01, y0, y1, H_IN - 0.038, H_IN, fase=0.003, uvm=0.8, name="tuer_1")
        B.box(Fr, x0 + 0.02, x1 - 0.02, y0, y0 + 0.02, 0.10, H_IN - 0.05, fase=0.003, name="tuer_2")
        B.box(Ed, x0 + 0.02, x1 - 0.02, y0, y0 + 0.02, 0.0, 0.10, fase=0.002, name="tuer_2")
        return
    # Korpus: Front, Sockel, Seiten, Boden, Zwischenboden hinten
    B.box(Ed, x0, x1, y0 + 0.03, y0 + 0.032, 0.0, 0.10, fase=0.001)                       # Edelstahl-Sockelleiste
    B.box(K, x0, x1, y0 + 0.05, y1 - 0.05, 0.0, 0.10, fase=0.002)                          # Sockel zurueckgesetzt
    B.box(Fr, x0, x1, y0 + 0.032, y0 + 0.05, 0.10, H_IN - 0.038, fase=0.003)               # Frontplatte
    for k in range(1, int(round((x1 - x0) / 0.5))):                                        # Fugen der Frontplatten (500 mm)
        xs = x0 + k * 0.5
        B.box(K, xs - 0.002, xs + 0.002, y0 + 0.030, y0 + 0.033, 0.10, H_IN - 0.04, fase=0.0)
    B.box(Pl, x0, x1, y0 + 0.02, y1, H_IN - 0.038, H_IN, fase=0.003, uvm=0.8)               # Arbeitsplatte innen
    B.box(Fr, x0, x1, y1 - 0.05, y1 - 0.03, 0.10, H_IN - 0.038, fase=0.002) if False else None
    B.box(Fr, x0, x1, y0 + 0.05, y1 - 0.03, 0.10, 0.118, fase=0.002)                       # Boden innen
    B.box(Fr, x0, x1, y0 + 0.05, y1 - 0.03, 0.46, 0.478, fase=0.002)                       # Fachboden hinten
    if mit_ablage:  # Kundenablage 1,05 m, steht 0,12 m vor, auf Stuetzen
        B.box(Pl, x0, x1, y0 - 0.12, y0 + 0.20, H_AUS - 0.038, H_AUS, fase=0.003, uvm=0.8)
        B.box(Fr, x0, x1, y0 + 0.18, y0 + 0.20, H_IN, H_AUS - 0.038, fase=0.002)           # Aufkantung zur Arbeitsplatte
        B.box(Fr, x0, x1, y0 + 0.032, y0 + 0.05, H_IN, H_AUS - 0.038, fase=0.002)          # Front bis unter Ablage
        for xs in (x0 + 0.08, x1 - 0.08):
            B.box(Ed, xs - 0.01, xs + 0.01, y0 - 0.10, y0 + 0.03, H_AUS - 0.06, H_AUS - 0.038, fase=0.002)  # Konsolen
    for flag, xs in ((seite_l, x0), (seite_r, x1 - 0.019)):
        if flag:
            B.box(Fr, xs, xs + 0.019, y0 + 0.02, y1, 0.0, H_IN - 0.038, fase=0.003)           # Seitenwange
            if mit_ablage:
                B.box(Fr, xs, xs + 0.019, y0 - 0.12, y0 + 0.20, H_IN, H_AUS - 0.038, fase=0.002)


def theke(name, art, farbe_front, laenge=1.0):
    W.reset(); B = W.Bau(name)
    Fr = W.mat_lack(farbe_front).copy(); Fr.name = "dekor_hpl_" + farbe_front; Pl = W.mat_holz(); Ed = W.mat_einfach("edelstahl_gebuerstet", (0.62, 0.62, 0.62), 0.32, 1.0)   # HPL-Front rostet nicht
    K = W.mat_einfach("sockel_schwarz", (0.03, 0.03, 0.03), 0.7, 0.0)
    L = laenge
    if art == "gerade":
        modul(B, -L / 2, L / 2, Fr, Pl, Ed, K)
    elif art == "ende":
        modul(B, -L / 2, L / 2, Fr, Pl, Ed, K, seite_r=True)
    elif art == "klappe":
        modul(B, -L / 2, L / 2, Fr, Pl, Ed, K, klappe=True)
    elif art == "ecke":   # Aussenecke 90 Grad: zwei Module in L-Form auf 1x1, Front aussen (-y und +x)
        modul(B, -0.5, 0.5, Fr, Pl, Ed, K, seite_l=False)
        # zweiter Schenkel: um 90 Grad gedreht (Front nach +x)
        n0 = len(B.obs)
        modul(B, -0.15, 0.5, Fr, Pl, Ed, K)
        import math
        for o in B.obs[n0:]:
            o.data.transform(__import__("mathutils").Matrix.Rotation(math.radians(90), 4, "Z"))
            o.data.transform(__import__("mathutils").Matrix.Translation(Vector((0.0, 0.0, 0.0))))
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    teile = W.BW.knoten_bilden(B.obs, name, root)
    W.BW.animieren(teile, name)
    hz = H_IN if art == "klappe" else H_AUS
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * L, v.co.y * T, (v.co.z + 0.5) * hz))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(W.AUS, name + ".glb")
    W.BW.export_gltf(p, export_image_format="AUTO")
    print("FERTIG", name, [L, hz, T])
    return p, [L, hz, round(T + 0.12, 3)]


VARIANTEN = [("gerade", 1.0, "graphit"), ("gerade", 2.0, "graphit"), ("ende", 1.0, "graphit"), ("ecke", 1.0, "graphit"), ("klappe", 1.0, "graphit"),
             ("gerade", 1.0, "verkehrsrot"), ("gerade", 1.0, "perlweiss")]

if __name__ == "__main__":
    erg = {}
    for art, L, f in VARIANTEN:
        n = f"ls_block_kassentheke_{art}_{f}_{int(L)}x1"
        p, m = theke(n, art, f, L); erg[n] = {"pfad": p, "masse_m": m, "zustand": "heil"}
    json.dump(erg, open(os.path.join(W.AUS, "kassentheke_ergebnis.json"), "w"), indent=1)
