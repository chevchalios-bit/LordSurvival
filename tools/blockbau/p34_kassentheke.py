"""P34 (Block-Bauer 3): Kassentheke Tankstelle (Fehlliste TKx-06: gerade/ecke/ende/klappe) als Eigenbau.
Fotoreferenz: Tankstellen-Kassentresen (Shopbau): Korpus Spanplatte HPL, Front mit Sockel-Edelstahlleiste 100 mm,
Arbeitsplatte 38 mm HPL mit ABS-Kante, ueberstehende Kundenablage (Hoehe 1,05 m) vorn, Arbeitshoehe innen 0,90 m,
Rueckseite offene Faecher. Masse: Tiefe 0,70 m (Block 1), Laenge je Block 1,0 m. Lord 15.12.: keine Aufsteller/Kleindetails.
Material je Flaeche: Platte = Poly Haven plywood-Scan als Holzdekor, Front = Lack (Farbe frei, Firmenfarbe), Sockel = Edelstahl gebuerstet.
Master v19 S23 (Tankstelle), Moebelraster ganze Bloecke. Funktion: Container (Kassenschublade schublade_n, Klappe/Pendeltuer tuer_n mit Clips open/close)."""
import bpy, bmesh, sys, os, json
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as W

W.RAL.update({"graphit": (0.26, 0.27, 0.28), "signalgelb": (0.86, 0.66, 0.10), "verkehrsrot": (0.70, 0.12, 0.10), "perlweiss": (0.88, 0.86, 0.80)})
T, H_IN, H_AUS = 0.70, 0.90, 1.05


def kante(B, mat, x0, x1, y0, y1, z0, z1):
    """ABS-Kante 2 mm dunkel um eine Platte (sichtbare Stirnseiten vorn/hinten)."""
    B.box(mat, x0, x1, y0 - 0.002, y0, z0, z1, fase=0.0005)
    B.box(mat, x0, x1, y1, y1 + 0.002, z0, z1, fase=0.0005)


def modul(B, x0, x1, Fr, Pl, Ed, K, mit_ablage=True, seite_l=False, seite_r=False, klappe=False, lade=True, nr=1):
    """Ein Thekenstueck von x0 bis x1, vorn = Kunde (-y), hinten = Personal (+y).
    Foto-Referenz Shopbau-Kassentresen: HPL-Front in Firmenfarbe, Edelstahl-Stossleiste (Einkaufskorb/Wagen) und Sockelblende,
    Arbeitsplatte 38 mm mit dunkler ABS-Kante, Kundenablage 1,05 m auf Edelstahlkonsolen, Personalseite offene Faecher mit
    Mittelwand und Kassenschublade unter der Platte (Container, Clip open/close)."""
    y0, y1 = -T / 2, T / 2
    if klappe:   # Durchgang: Klappe auf Hoehe Arbeitsplatte + Pendeltuer unten
        B.box(Pl, x0 + 0.01, x1 - 0.01, y0, y1, H_IN - 0.038, H_IN, fase=0.003, uvm=0.8, name="tuer_1")
        kante(B, K, x0 + 0.01, x1 - 0.01, y0, y1, H_IN - 0.038, H_IN); B.obs[-1].name = "tuer_1"; B.obs[-2].name = "tuer_1"
        B.box(Fr, x0 + 0.02, x1 - 0.02, y0, y0 + 0.02, 0.10, H_IN - 0.05, fase=0.003, name="tuer_2")
        B.box(Ed, x0 + 0.02, x1 - 0.02, y0 - 0.003, y0, 0.32, 0.38, fase=0.002, name="tuer_2")
        B.box(Ed, x0 + 0.02, x1 - 0.02, y0, y0 + 0.02, 0.0, 0.10, fase=0.002, name="tuer_2")
        return
    # Sockel, Front, Stossleiste
    B.box(Ed, x0, x1, y0 + 0.03, y0 + 0.032, 0.0, 0.10, fase=0.001)                       # Edelstahl-Sockelblende
    B.box(K, x0, x1, y0 + 0.05, y1 - 0.05, 0.0, 0.10, fase=0.002)                          # Sockel zurueckgesetzt
    B.box(Fr, x0, x1, y0 + 0.032, y0 + 0.05, 0.10, H_IN - 0.038, fase=0.003)               # Frontplatte HPL
    B.box(Ed, x0, x1, y0 + 0.026, y0 + 0.032, 0.32, 0.38, fase=0.002)                      # Stossleiste 60 mm
    for k in range(1, int(round((x1 - x0) / 0.5))):                                        # Plattenfugen 500 mm
        xs = x0 + k * 0.5
        B.box(K, xs - 0.0015, xs + 0.0015, y0 + 0.030, y0 + 0.033, 0.10, 0.32, fase=0.0)
        B.box(K, xs - 0.0015, xs + 0.0015, y0 + 0.030, y0 + 0.033, 0.38, H_IN - 0.04, fase=0.0)
    # Arbeitsplatte mit Kante, Korpus innen (Boden, Fachboden, Mittelwand, Rueckwand der Front innen dunkel)
    B.box(Pl, x0, x1, y0 + 0.02, y1, H_IN - 0.038, H_IN, fase=0.003, uvm=0.8)
    kante(B, K, x0, x1, y0 + 0.02, y1, H_IN - 0.038, H_IN)
    B.box(Fr, x0, x1, y0 + 0.05, y1 - 0.03, 0.10, 0.118, fase=0.002)                       # Boden
    B.box(Fr, x0, x1, y0 + 0.05, y1 - 0.03, 0.46, 0.478, fase=0.002)                       # Fachboden
    for xs in [x0 + 0.5 * k for k in range(1, int(round((x1 - x0) / 0.5)))]:
        B.box(Fr, xs - 0.009, xs + 0.009, y0 + 0.05, y1 - 0.03, 0.118, H_IN - 0.038, fase=0.002)   # Mittelwand je 500 mm
    if lade:   # Kassenschublade 0,40 breit unter der Platte, Personalseite
        xa, xb = (x0 + x1) / 2 - 0.22, (x0 + x1) / 2 + 0.22; za, zb = H_IN - 0.17, H_IN - 0.045
        B.box(K, xa - 0.012, xb + 0.012, y0 + 0.30, y1 - 0.005, za - 0.012, za, fase=0.001)   # Traverse unter der Lade
        n = f"schublade_{nr}"
        B.box(Fr, xa, xb, y1 - 0.02, y1, za, zb, fase=0.003, name=n)                          # Front
        B.box(Ed, (xa + xb) / 2 - 0.08, (xa + xb) / 2 + 0.08, y1, y1 + 0.022, zb - 0.03, zb - 0.018, fase=0.004, name=n)   # Griff
        B.box(K, (xa + xb) / 2 + 0.13, (xa + xb) / 2 + 0.16, y1, y1 + 0.004, za + 0.05, za + 0.08, fase=0.001, name=n)   # Schloss
        for (a, b2, c, d) in ((xa + 0.01, xb - 0.01, za + 0.005, za + 0.01), ):
            B.box(Ed, a, b2, y0 + 0.32, y1 - 0.02, c, d, fase=0.0, name=n)                        # Ladenboden
        for xx in (xa + 0.01, xb - 0.014):
            B.box(Ed, xx, xx + 0.004, y0 + 0.32, y1 - 0.02, za + 0.005, zb - 0.02, fase=0.0, name=n)
        B.box(Ed, xa + 0.01, xb - 0.01, y0 + 0.32, y0 + 0.324, za + 0.005, zb - 0.02, fase=0.0, name=n)
        for k in range(1, 5):   # Geldeinsatz-Faecher
            xx = xa + 0.01 + k * (xb - xa - 0.02) / 5
            B.box(K, xx - 0.002, xx + 0.002, y0 + 0.42, y1 - 0.03, za + 0.01, za + 0.05, fase=0.0, name=n)
    if mit_ablage:  # Kundenablage 1,05 m, 0,12 vor der Front, Edelstahlkonsolen
        B.box(Pl, x0, x1, y0 - 0.12, y0 + 0.20, H_AUS - 0.038, H_AUS, fase=0.003, uvm=0.8)
        kante(B, K, x0, x1, y0 - 0.12, y0 + 0.20, H_AUS - 0.038, H_AUS)
        B.box(Fr, x0, x1, y0 + 0.18, y0 + 0.20, H_IN, H_AUS - 0.038, fase=0.002)           # Aufkantung zur Arbeitsplatte
        B.box(Fr, x0, x1, y0 + 0.032, y0 + 0.05, H_IN, H_AUS - 0.038, fase=0.002)          # Front bis unter Ablage
        for xs in (x0 + 0.08, x1 - 0.08):
            B.box(Ed, xs - 0.008, xs + 0.008, y0 - 0.10, y0 + 0.03, H_AUS - 0.065, H_AUS - 0.038, fase=0.002)  # Konsole
            B.box(Ed, xs - 0.008, xs + 0.008, y0 + 0.026, y0 + 0.03, H_AUS - 0.20, H_AUS - 0.038, fase=0.002)  # Konsolenfuss
    for flag, xs in ((seite_l, x0), (seite_r, x1 - 0.019)):
        if flag:
            B.box(Fr, xs, xs + 0.019, y0 + 0.02, y1, 0.0, H_IN - 0.038, fase=0.003)           # Seitenwange
            if mit_ablage:
                B.box(Fr, xs, xs + 0.019, y0 - 0.12, y0 + 0.20, H_IN, H_AUS - 0.038, fase=0.002)


def ecke(B, Fr, Pl, Ed, K):
    """Aussenecke im 1x1-Raster: Front nach -y (Anschluss links an gerade Theke) und nach +x (Anschluss nach +y, gedrehte Theke).
    Grundriss L: [-0.5, 0.35] x [-0.35, 0.35] und [-0.35, 0.35] x [-0.35, 0.5]; Platten und Ablage auf Gehrung (keine Ueberschneidung)."""
    y0, xr = -T / 2, T / 2
    B.box(Ed, -0.5, xr - 0.03, y0 + 0.03, y0 + 0.032, 0.0, 0.10, fase=0.001)
    B.box(Ed, xr - 0.032, xr - 0.03, y0 + 0.03, 0.5, 0.0, 0.10, fase=0.001)
    B.box(K, -0.5, xr - 0.05, y0 + 0.05, xr - 0.05, 0.0, 0.10, fase=0.002)
    B.box(K, -xr + 0.05, xr - 0.05, y0 + 0.05, 0.5, 0.0, 0.10, fase=0.002)
    B.box(Fr, -0.5, xr - 0.032, y0 + 0.032, y0 + 0.05, 0.10, H_AUS - 0.038, fase=0.003)          # Front -y
    B.box(Fr, xr - 0.05, xr - 0.032, y0 + 0.032, 0.5, 0.10, H_AUS - 0.038, fase=0.003)           # Front +x
    B.box(Ed, -0.5, xr - 0.026, y0 + 0.026, y0 + 0.032, 0.32, 0.38, fase=0.002)
    B.box(Ed, xr - 0.032, xr - 0.026, y0 + 0.026, 0.5, 0.32, 0.38, fase=0.002)
    B.box(Pl, -0.5, xr - 0.05, y0 + 0.02, xr, H_IN - 0.038, H_IN, fase=0.003, uvm=0.8)            # Platte L (zwei Teile)
    B.box(Pl, -xr, xr - 0.05, xr, 0.5, H_IN - 0.038, H_IN, fase=0.003, uvm=0.8)
    B.box(Fr, -0.5, xr - 0.05, y0 + 0.05, xr, 0.10, 0.118, fase=0.002)
    B.box(Fr, -0.5, xr - 0.05, y0 + 0.05, xr, 0.46, 0.478, fase=0.002)
    # Ablage L (Gehrung als Quadrat in der Ecke)
    B.box(Pl, -0.5, xr - 0.15, y0 - 0.12, y0 + 0.20, H_AUS - 0.038, H_AUS, fase=0.003, uvm=0.8)
    B.box(Pl, xr - 0.15, xr + 0.12, y0 - 0.12, y0 + 0.20, H_AUS - 0.038, H_AUS, fase=0.003, uvm=0.8)
    B.box(Pl, xr - 0.15, xr + 0.12, y0 + 0.20, 0.5, H_AUS - 0.038, H_AUS, fase=0.003, uvm=0.8)
    B.box(Fr, -0.5, xr - 0.15, y0 + 0.18, y0 + 0.20, H_IN, H_AUS - 0.038, fase=0.002)
    B.box(Fr, xr - 0.17, xr - 0.15, y0 + 0.18, 0.5, H_IN, H_AUS - 0.038, fase=0.002)
    for (a, b, c, d) in ((-0.42, -0.40, y0 - 0.10, y0 + 0.03), (xr - 0.05, xr + 0.10, 0.40, 0.42), (xr - 0.05, xr + 0.10, y0 - 0.10, y0 - 0.08)):
        B.box(Ed, a, b, c, d, H_AUS - 0.065, H_AUS - 0.038, fase=0.002)


def theke(name, art, farbe_front, laenge=1.0):
    W.reset(); B = W.Bau(name)
    Fr = W.mat_lack(farbe_front).copy(); Fr.name = "dekor_hpl_" + farbe_front; Pl = W.mat_holz(); Ed = W.mat_einfach("edelstahl_gebuerstet", (0.62, 0.62, 0.62), 0.32, 1.0)   # HPL-Front rostet nicht
    K = W.mat_einfach("sockel_schwarz", (0.03, 0.03, 0.03), 0.7, 0.0)
    L = laenge
    if art == "gerade":
        if L > 1.5:   # 2x1: zwei Kassenplaetze
            modul(B, -L / 2, 0, Fr, Pl, Ed, K, nr=1); modul(B, 0, L / 2, Fr, Pl, Ed, K, nr=2)
        else:
            modul(B, -L / 2, L / 2, Fr, Pl, Ed, K)
    elif art == "ende":
        modul(B, -L / 2, L / 2, Fr, Pl, Ed, K, seite_r=True)
    elif art == "klappe":
        modul(B, -L / 2, L / 2, Fr, Pl, Ed, K, klappe=True)
    elif art == "ecke":
        ecke(B, Fr, Pl, Ed, K)
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    teile = W.BW.knoten_bilden(B.obs, name, root)
    W.BW.animieren(teile, name)
    hz = H_IN if art == "klappe" else H_AUS
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    tk = 1.0 if art == "ecke" else T
    for v in bm.verts: v.co = Vector((v.co.x * L, v.co.y * tk, (v.co.z + 0.5) * hz))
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
