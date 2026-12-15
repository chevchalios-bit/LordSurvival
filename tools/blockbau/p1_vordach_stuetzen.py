"""Paket P1 (Block-Bauer 15.12.2026): Vordaecher (Wellblech, Stahl-Blende), Stahlstuetzen, Abschlussprofile. Fehlliste WS-01/02/07, TK-02/09.
Aufruf: python p1_vordach_stuetzen.py [ausgabeordner]. Vordach: Wand bei z=0, Dach ragt nach +Z (Front), 1 m tief, Gefaelle 4 % zur Rinne."""
import math, sys, os, json
import numpy as np
from glbbau import Mat, Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else r"I:\LordSurvival\_neue_bloecke\welle15_p1_vordach_stuetzen\glb"
WB = Mat("ls_wellblech_verzinkt", "industrie_wellblech_verzinkt", double=True)
WB_GRUEN = Mat("ls_wellblech_gruen", "industrie_wellblech_verzinkt", tint=(0.30, 0.44, 0.34), tag="farbe", double=True)
WB_ROST = Mat("ls_wellblech_rost", "industrie_wellblech_verzinkt", tint=(0.78, 0.52, 0.36), tag="farbe", double=True)
WB_BLAU = Mat("ls_wellblech_blaugrau", "industrie_wellblech_verzinkt", tint=(0.42, 0.50, 0.58), tag="farbe", double=True)
ST = Mat("ls_stahl_verzinkt", "stahl_verzinkt_rostadern", uv=1.0)
ST_ROST = Mat("ls_stahl_rost", "stahl_verzinkt_rostadern", tint=(0.80, 0.50, 0.32), tag="farbe")
ST_GRAU = Mat("ls_stahl_anthrazit", "alu_profil_anthrazit_pulverlack")
DICHT = Mat("ls_dichtung", "kunststoff_grau_verwittert")
FARBEN = {"": WB, "_gruen": WB_GRUEN, "_rost": WB_ROST, "_blaugrau": WB_BLAU}
D = 1.0
def ysh(z): return 0.92 - 0.04 * z   # Blechoberkante in Abhaengigkeit der Tiefe (4 % Gefaelle)
log = []
def fertig(name, m):
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m); log.append(r); print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)

def schrauben(m, x0, x1, zs, mat=ST, schritt=0.19, fehl=()):
    n = max(2, int(round((x1 - x0) / schritt)))
    for z in zs:
        for i in range(n):
            x = x0 + 0.05 + (x1 - x0 - 0.1) * i / (n - 1)
            if (round(z, 2), i) in fehl: continue
            y = ysh(z) + 0.0095
            m.tube(mat, (x, y, z), (x, y + 0.012, z), 0.008, segs=6, col=False)

def rinne_x(m, x0, x1, z, mat=ST, schief=0.0):
    """Hinterschnittene Rinne entlang X an der Vorderkante (z = Vorderkante)."""
    yf = ysh(z) - 0.012
    m.box(mat, x0, x1, yf - 0.075, yf - 0.06, z - 0.07, z, ch=0.004)      # Boden
    m.box(mat, x0, x1, yf - 0.075, yf + 0.02, z - 0.07, z - 0.058, ch=0.003)  # Rueckwand
    m.box(mat, x0, x1, yf - 0.075, yf - 0.005, z - 0.012, z, ch=0.003)       # Vorderlippe
def rinne_z(m, x, z0, z1, mat=ST):
    """Rinne an einer freien Seitenkante (entlang Z) bei x (Aussenkante)."""
    sg = 1 if x > 0 else -1
    for zz in np.linspace(z0, z1, 2): pass
    ya = ysh((z0 + z1) / 2) - 0.012
    xa, xb = (x - 0.07, x) if sg > 0 else (x, x + 0.07)
    m.box(mat, xa, xb, ya - 0.075, ya - 0.06, z0, z1, ch=0.004)
    xi = (xa, xa + 0.012) if sg > 0 else (xb - 0.012, xb)
    m.box(mat, xi[0], xi[1], ya - 0.075, ya + 0.02, z0, z1, ch=0.003)
    xo = (xb - 0.012, xb) if sg > 0 else (xa, xa + 0.012)
    m.box(mat, xo[0], xo[1], ya - 0.075, ya - 0.005, z0, z1, ch=0.003)

def unterbau(m, x0, x1, mat=ST):
    w = x1 - x0
    for z in (0.06, 0.52, 0.94):
        m.box(mat, x0, x1, ysh(z) - 0.085, ysh(z) - 0.012, z - 0.025, z + 0.025, ch=0.004)    # Pfetten C-Profil als Kasten
    for x in np.linspace(x0 + 0.04, x1 - 0.04, max(2, int(round(w)) + 1)):
        m.box(mat, x - 0.02, x + 0.02, ysh(1.0) - 0.125, ysh(0.0) - 0.085, 0.0, 1.0, ch=0.004, col=False)   # Sparren
    # Wandwinkel mit Dichtung
    m.box(mat, x0, x1, 0.89, 0.985, 0.0, 0.035, ch=0.005)
    m.box(DICHT, x0, x1, 0.90, 0.93, 0.035, 0.05, ch=0.003, col=False)
    for x in np.linspace(x0 + 0.1, x1 - 0.1, max(2, int(round(w * 2)))):
        m.tube(mat, (x, 0.94, 0.035), (x, 0.94, 0.05), 0.011, segs=8, col=False)

def tafeln(m, mat, x0, x1, dmg=None):
    xs = np.arange(x0, x1 - 1e-6, 1.0)
    for i, xa in enumerate(xs):
        xb = min(xa + 1.0, x1)
        m.sheet(mat, xa, xb, (ysh(0.0), 0.0), (ysh(1.0), 1.0), dmg=dmg)

def vordach(name, w, farbe="", zustand="intakt", form="gerade", seite="rechts"):
    m = Mesh(); mat = FARBEN[farbe]; x0, x1 = -w / 2, w / 2
    if zustand == "truemmer": return truemmer(name, w, mat)
    dmg = None; fehl = ()
    if zustand == "beschaedigt":
        mat = {"": WB_ROST, "_gruen": WB_GRUEN, "_rost": WB_ROST, "_blaugrau": WB_BLAU}[farbe] if farbe else WB
        def dmg(x, t):
            u = max(0.0, (x - (x1 - 0.9)) / 0.9) if seite == "rechts" else max(0.0, ((x0 + 0.9) - x) / 0.9)
            f = (u ** 1.5) * (t ** 1.2)
            return (-0.16 * f, 0.07 * f)
        fehl = ((0.94, 3), (0.94, 4), (0.94, 5))
    unterbau(m, x0, x1)
    tafeln(m, mat, x0, x1, dmg)
    schrauben(m, x0, x1, (0.06, 0.52, 0.94), fehl=fehl)
    # freie Kanten
    seiten = {"gerade": (), "ecke_innen": ("vorn", "frei_" + seite), "ecke_aussen": ("vorn", "frei_" + seite), "ende": ("vorn", "frei_" + seite)}[form]
    if form == "gerade":
        rinne_x(m, x0 - 0.0, x1, 1.0)
        if zustand == "beschaedigt":
            mk = m.mark(); rinne_x(m, 0, 0, 1.0)   # Platzhalter: Rinnenende haengt unten
    else:
        rinne_x(m, x0, x1, 1.0)
    sg = 1 if seite == "rechts" else -1
    if form in ("ecke_innen", "ecke_aussen", "ende"):
        ax = x1 if sg > 0 else x0
        rinne_z(m, ax, 0.0, 0.93)
        ox = -sg
    if form == "ecke_innen":
        wx = x0 if sg > 0 else x1   # Seitenwand gegenueber der freien Kante
        a, b = (wx, wx + 0.035) if sg > 0 else (wx - 0.035, wx)
        m.box(ST, a, b, 0.86, 0.99, 0.0, 1.0, ch=0.004)
        m.box(DICHT, *( (wx + 0.035, wx + 0.05) if sg > 0 else (wx - 0.05, wx - 0.035) ), 0.88, 0.92, 0.0, 1.0, ch=0.003, col=False)
    if form == "ecke_aussen":
        ax = x1 if sg > 0 else x0
        # Gehrungsverbinder + Eckstuetz am freien Eck + Fallrohr
        px = ax - 0.05 * sg
        m.box(ST, px - 0.03, px + 0.03, ysh(1.0) - 0.40, ysh(1.0) - 0.06, 0.93, 0.99, ch=0.004)
        m.tube(ST, (ax - 0.07 * sg, 0.10, 0.93), (ax - 0.07 * sg, ysh(1.0) - 0.075, 0.93), 0.035, segs=14)
        for yy in (0.25, 0.55):
            m.box(ST_GRAU, ax - 0.095 * sg - 0.02, ax - 0.045 * sg + 0.02, yy, yy + 0.04, 0.89, 0.965, ch=0.003, col=False)
    if form == "ende":
        ax = x1 if sg > 0 else x0
        xa, xb = (ax - 0.012, ax) if sg > 0 else (ax, ax + 0.012)
        # Stirnblech (Dreieck/Trapez) schliesst Unterbau seitlich
        m.prism_y  # (nur zur Dokumentation)
        pts = [(0.0, 0.88), (1.0, 0.88 - 0.04 - 0.0)]
        m.quad(ST, (xb, ysh(0.0) - 0.125, 0.0), (xb, ysh(1.0) - 0.125, 1.0), (xb, ysh(1.0) - 0.0, 1.0), (xb, ysh(0.0) - 0.0, 0.0), hint=np.array([sg, 0, 0.]))
        m.quad(ST, (xa, ysh(0.0) - 0.125, 0.0), (xa, ysh(0.0), 0.0), (xa, ysh(1.0), 1.0), (xa, ysh(1.0) - 0.125, 1.0), hint=np.array([-sg, 0, 0.]))
        m.cols.append(("box", (min(xa, xb), max(xa, xb), ysh(1.0) - 0.125, ysh(0.0), 0.0, 1.0)))
    if zustand == "beschaedigt" and form == "gerade":
        # Rinnenende haengt abgebrochen nach unten
        mk = m.mark(); xe = x1 if seite == "rechts" else x0
        m.box(ST_ROST, xe - 0.5 * (1 if seite == "rechts" else -1) - 0.25, xe - 0.5 * (1 if seite == "rechts" else -1) + 0.25, -0.0, 0.0 + 0.02, 0.93, 1.0, ch=0.003, col=False)
        m.xform(mk, None, (0, ysh(1.0) - 0.07 - 0.0, 0))
    fertig(name, m)

def truemmer(name, w, mat):
    m = Mesh(); rng = np.random.default_rng(abs(hash(name)) % 2**31)
    # zwei verbogene Blechtafeln am Boden (schraeg), eine auf der anderen, dazu Pfette, Rinnenstueck, Schrauben
    for k, (xa, ang, dz) in enumerate(((-w / 2 + 0.2, 9, 0.0), (w / 2 - 1.15, -14, 0.2))):
        mk = m.mark(); m.sheet(mat, 0, 1.0, (0.0, 0.0), (0.0, 0.92), dmg=lambda x, t, k=k: (0.05 * math.sin(3 * x + k) * t, 0.0))
        a = math.radians(ang); b = math.radians(18 + 8 * k)
        Rz = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]]); Rx = np.array([[1, 0, 0], [0, math.cos(b), -math.sin(b)], [0, math.sin(b), math.cos(b)]])
        m.xform(mk, Rx @ Rz, (xa, 0.10 + 0.12 * k, 0.05 + dz))
    mk = m.mark(); m.box(ST, -0.5, 0.5, 0.0, 0.07, -0.0, 0.05, ch=0.004)
    R = np.array([[math.cos(0.5), 0, math.sin(0.5)], [0, 1, 0], [-math.sin(0.5), 0, math.cos(0.5)]]); m.xform(mk, R, (-w / 2 + 0.9, 0.05, 0.55))
    mk = m.mark(); rinne_x(m, -0.45, 0.45, 0.0); m.xform(mk, None, (w / 2 - 0.9, -0.79, 0.45 + 0.3 + 0.0))
    m.auf_boden()
    fertig(name, m)

# ---------- Blende (Stahl) ----------
def blende(name, w, zustand="intakt", ecke=None):
    m = Mesh(); x0, x1 = -w / 2, w / 2
    zf = 0.905
    m.box(ST_GRAU, x0, x1, 0.60, 0.99, zf, zf + 0.022, ch=0.004)
    m.box(ST_GRAU, x0, x1, 0.60, 0.63, zf - 0.02, zf + 0.022, ch=0.003, col=False)   # Abkantung unten
    m.box(ST_GRAU, x0, x1, 0.96, 0.99, zf - 0.01, zf + 0.022, ch=0.003, col=False)   # obere Abkantung
    for x in np.linspace(x0 + 0.12, x1 - 0.12, max(2, int(round(w * 2.0)))):
        m.tube(ST, (x, 0.80, zf + 0.022), (x, 0.80, zf + 0.032), 0.011, segs=8, col=False)
        m.box(ST, x - 0.025, x + 0.025, 0.74, 0.86, zf - 0.03, zf, ch=0.003, col=False)
    if ecke:
        sg = 1 if ecke == "rechts" else -1; ax = x1 if sg > 0 else x0
        a, b = (ax - 0.022, ax) if sg > 0 else (ax, ax + 0.022)
        m.box(ST_GRAU, a, b, 0.60, 0.99, 0.0 if False else 0.02, zf + 0.022, ch=0.004)
    if zustand == "beschaedigt":
        mk = m.mark(); m.box(ST_GRAU, x1 - 0.8, x1, 0.60, 0.99, zf, zf + 0.022, ch=0.004)
        R = np.array([[1, 0, 0], [0, math.cos(0.45), -math.sin(0.45)], [0, math.sin(0.45), math.cos(0.45)]])
        m.xform(mk, R, (0, 0.99 - 0.99 * math.cos(0.45), 0.99 * math.sin(0.45)))
    fertig(name, m)

# ---------- Stahlstuetzen ----------
def stuetze(name, profil="rohr", zustand="intakt", kopf="platte", rost=False, hoehe=3.0):
    m = Mesh(); mat = ST_ROST if rost else ST
    m.box(ST_GRAU if not rost else ST_ROST, -0.14, 0.14, 0.0, 0.016, -0.14, 0.14, ch=0.004)   # Fussplatte
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.tube(mat, (sx * 0.1, 0.016, sz * 0.1), (sx * 0.1, 0.07, sz * 0.1), 0.011, segs=8, col=False)
            m.box(mat, sx * 0.1 - 0.02, sx * 0.1 + 0.02, 0.04, 0.056, sz * 0.1 - 0.02, sz * 0.1 + 0.02, ch=0.002, col=False)
    y0, y1 = 0.016, hoehe - 0.012
    def schaft(y0, y1):
        if profil == "rohr": m.box(mat, -0.06, 0.06, y0, y1, -0.06, 0.06, ch=0.012)
        elif profil == "rund": m.tube(mat, (0, y0, 0), (0, y1, 0), 0.057, segs=20)
        else:
            m.box(mat, -0.05, 0.05, y0, y1, -0.0035, 0.0035, ch=0.001)                # Steg
            m.box(mat, -0.05, 0.05, y0, y1, -0.05, -0.04, ch=0.002); m.box(mat, -0.05, 0.05, y0, y1, 0.04, 0.05, ch=0.002)  # Flansche (vereinfacht)
    def kopf_bau(yt):
        m.box(mat, -0.1, 0.1, yt, yt + 0.012, -0.1, 0.1, ch=0.003)
        if kopf == "gabel":
            m.box(mat, -0.1, -0.088, yt + 0.012, yt + 0.14, -0.1, 0.1, ch=0.003); m.box(mat, 0.088, 0.1, yt + 0.012, yt + 0.14, -0.1, 0.1, ch=0.003)
            m.tube(ST_GRAU, (-0.11, yt + 0.08, 0), (0.11, yt + 0.08, 0), 0.012, segs=10, col=False)
        if kopf == "konsole":
            m.box(mat, -0.05, 0.05, yt + 0.012, yt + 0.06, 0.0, 0.62, ch=0.004)
            m.tube(mat, (0, yt - 0.30, 0.06), (0, yt + 0.012, 0.58), 0.02, segs=10)
    if zustand == "intakt":
        for sx in (-1, 1):   # Rippen
            for sz in (0,):
                m.quad(mat, (sx * 0.06, 0.016, 0.0), (sx * 0.12, 0.016, 0.0), (sx * 0.06, 0.28, 0.0), (sx * 0.06, 0.28, 0.0), hint=np.array([0, 0, 1.]))
        schaft(y0, y1); kopf_bau(y1)
    elif zustand == "schief":
        mk = m.mark(); schaft(y0, y1); kopf_bau(y1)
        a = math.radians(7); R = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
        m.xform(mk, R, (0, 0.03, 0))
    else:   # abgeknickt: unten 1,55 m, oben liegt schraeg abgerissen
        schaft(y0, 1.55)
        m.box(mat, -0.055, 0.055, 1.55, 1.585, -0.055, 0.055, ch=0.006, col=False)   # Fliess-Wulst an der Bruchstelle
        mk = m.mark(); schaft(0.0, hoehe - 1.55 - 0.012); kopf_bau(hoehe - 1.55 - 0.012)
        a = math.radians(-125); R = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
        m.xform(mk, R, (0.0, 1.57, 0.02))
    fertig(name, m)

def kopf_einzel(name, kopf):
    m = Mesh()
    m.box(ST, -0.1, 0.1, 0.0, 0.012, -0.1, 0.1, ch=0.003)
    for sx in (-1, 1): m.tube(ST, (sx * 0.075, 0.0, sx * 0.075), (sx * 0.075, -0.02, sx * 0.075), 0.008, segs=6, col=False)
    if kopf == "gabel":
        m.box(ST, -0.1, -0.088, 0.012, 0.16, -0.1, 0.1, ch=0.003); m.box(ST, 0.088, 0.1, 0.012, 0.16, -0.1, 0.1, ch=0.003)
        m.tube(ST_GRAU, (-0.11, 0.1, 0), (0.11, 0.1, 0), 0.012, segs=10)
    elif kopf == "konsole":
        m.box(ST, -0.05, 0.05, 0.012, 0.06, 0.0, 0.62, ch=0.004); m.tube(ST, (0, 0.0, 0.06), (0, 0.04, 0.58), 0.02, segs=10)
    else:
        m.box(ST, -0.06, 0.06, 0.012, 0.05, -0.06, 0.06, ch=0.008)
    fertig(name, m)

# ---------- Abschlussprofile ----------
def eckprofil(name, zustand="intakt"):
    m = Mesh(); H = 3.0
    m.box(ST_GRAU, -0.5, -0.38, 0.0, H, 0.0, 0.004, ch=0.001)       # Schenkel auf der Fassadenflaeche
    m.box(ST_GRAU, -0.5, -0.496, 0.0, H, 0.0, 0.12, ch=0.001)       # Schenkel an der Stirnseite
    for y in np.arange(0.75, H, 0.75):                                 # Befestigungsloecher/-schrauben
        m.tube(ST, (-0.44, y, 0.004), (-0.44, y, 0.012), 0.008, segs=8, col=False)
    mk = m.mark()
    if zustand == "abgeloest":
        m.box(ST_GRAU, -0.5, -0.38, 2.0, H, 0.0, 0.004, ch=0.001, col=False)
        a = math.radians(-18); R = np.array([[1, 0, 0], [0, 1, 0], [0, 0, 1]])
        Rz = np.array([[math.cos(0.25), -math.sin(0.25), 0], [math.sin(0.25), math.cos(0.25), 0], [0, 0, 1]])
        m.xform(mk, np.array([[1, 0, 0], [0, math.cos(0.3), -math.sin(0.3)], [0, math.sin(0.3), math.cos(0.3)]]) @ Rz, (-0.5 + 0.2, 0.0 - 0.45, 0.02))
    fertig(name, m)

def attika(name, zustand="intakt"):
    m = Mesh(); x0, x1 = -1.5, 1.5
    m.box(ST, x0, x1, 0.30, 0.304, 0.0, 0.20, ch=0.0015)
    m.box(ST, x0, x1, 0.22, 0.304, 0.196, 0.20, ch=0.0015)          # Tropfkante vorn
    m.box(ST, x0, x1, 0.304, 0.40, 0.0, 0.004, ch=0.001)            # Wandanschluss
    for x in (-0.5, 0.5):
        m.box(ST_GRAU, x - 0.012, x + 0.012, 0.304, 0.316, 0.0, 0.20, ch=0.002)    # Falz
        for z in (0.06, 0.14): m.tube(ST, (x, 0.316, z), (x, 0.322, z), 0.007, segs=6, col=False)
    if zustand == "abgerissen":
        mk = m.mark(); m.box(ST, x1 - 0.9, x1, 0.30, 0.304, 0.0, 0.20, ch=0.0015, col=False)
        R = np.array([[1, 0, 0], [0, math.cos(-0.5), -math.sin(-0.5)], [0, math.sin(-0.5), math.cos(-0.5)]]); m.xform(mk, R, (0, 0.30 + 0.0, 0.0))
    fertig(name, m)

def main():
    for farbe in ("", "_gruen", "_rost", "_blaugrau"):
        if farbe: vordach(f"ls_block_vordach_wellblech{farbe}_gerade_3x1", 3.0, farbe)
    for w in (1, 2, 4): vordach(f"ls_block_vordach_wellblech_gerade_{w}x1", float(w))
    vordach("ls_block_vordach_wellblech_gerade_3x1_beschaedigt", 3.0, "", "beschaedigt")
    vordach("ls_block_vordach_wellblech_gerade_1x1_beschaedigt", 1.0, "", "beschaedigt")
    vordach("ls_block_vordach_wellblech_gerade_3x1_truemmer", 3.0, "", "truemmer")
    vordach("ls_block_vordach_wellblech_gerade_1x1_truemmer", 1.0, "", "truemmer")
    for s in ("links", "rechts"):
        vordach(f"ls_block_vordach_wellblech_ecke_innen_1x1_{s}", 1.0, form="ecke_innen", seite=s)
        vordach(f"ls_block_vordach_wellblech_ecke_aussen_1x1_{s}", 1.0, form="ecke_aussen", seite=s)
        vordach(f"ls_block_vordach_wellblech_ende_1x1_{s}", 1.0, form="ende", seite=s)
        vordach(f"ls_block_vordach_wellblech_ecke_aussen_1x1_{s}_beschaedigt", 1.0, "", "beschaedigt", form="ecke_aussen", seite=s) if False else None
    vordach("ls_block_vordach_wellblech_ende_1x1_rechts_beschaedigt", 1.0, "", "beschaedigt", form="ende", seite="rechts")
    vordach("ls_block_vordach_wellblech_ende_1x1_links_beschaedigt", 1.0, "", "beschaedigt", form="ende", seite="links")
    for w in (1, 2, 3): blende(f"ls_block_vordach_stahl_blende_{w}x1", float(w))
    blende("ls_block_vordach_stahl_blende_ecke_1x1_links", 1.0, ecke="links"); blende("ls_block_vordach_stahl_blende_ecke_1x1_rechts", 1.0, ecke="rechts")
    blende("ls_block_vordach_stahl_blende_3x1_beschaedigt", 3.0, "beschaedigt")
    for p in ("rohr", "rund", "ipe"):
        stuetze(f"ls_block_stahlstuetze_{p}_1x3", p)
        stuetze(f"ls_block_stahlstuetze_{p}_1x3_schief", p, "schief")
        stuetze(f"ls_block_stahlstuetze_{p}_1x3_abgeknickt", p, "abgeknickt")
    stuetze("ls_block_stahlstuetze_rohr_1x3_rost", "rohr", rost=True)
    stuetze("ls_block_stahlstuetze_rohr_gabel_1x3", "rohr", kopf="gabel")
    stuetze("ls_block_stahlstuetze_rohr_konsole_1x3", "rohr", kopf="konsole")
    for k in ("platte", "gabel", "konsole"): kopf_einzel(f"ls_block_stahlstuetze_kopf_{k}_1x1", k)
    eckprofil("ls_block_fassade_abschlussprofil_blech_1x3"); eckprofil("ls_block_fassade_abschlussprofil_blech_1x3_abgeloest", "abgeloest")
    attika("ls_block_fassade_abschlussprofil_blech_3x1"); attika("ls_block_fassade_abschlussprofil_blech_3x1_abgerissen", "abgerissen")
    json.dump(log, open(os.path.join(os.path.dirname(OUT), "bauprotokoll.json"), "w", encoding="utf-8"), indent=1)
    print(len(log), "Bloecke,", round(sum(r["bytes"] for r in log) / 1e6, 1), "MB")
if __name__ == "__main__": main()
