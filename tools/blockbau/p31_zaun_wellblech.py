"""P31 Wellblech-/Schrottzaun als eigene Bloecke (Block-Bauer 2, 16.12.; Planer WS-05 Rudis Werkstatt; Master v19 Kap. 04d, S23).
Stahlpfosten (Vierkantrohr auf Betonfuss), zwei Riegel (Winkelstahl) auf der Innenseite, darauf verschraubte Wellbleche
unterschiedlicher Herkunft (Poly-Haven-CC0-Scans), Sicken als echte Geometrie im Raster des Scans. Ecken geschlossen (Eckpfosten,
Bleche laufen bis an den Pfosten, Spalt <= 2 cm, Lord-Regel S-Anschluss).
Formen: gerade_2x2 (2 m), gerade_1x2, ende_1x2 (Abschlusspfosten), ecke_1x2 (L: Arm -x bis Ecke, Arm -z ab Ecke).
Lagen: Zaunebene mitte z=0, vorn z=+0.44, hinten z=-0.44; die Ecke liegt bei (x=z_lage, z=z_lage), damit gedrehte Nachbarn passen.
IDs: ls_block_zaun_wellblech_<variante>_<form>_<lage>[_zustand]; Zustaende heil, _verwittert, _beschaedigt (Luecke, verbogen), _zerstoert (umgekippt).
Aufruf: python p31_zaun_wellblech.py <ausgabe> [varianten] [formen] [lagen] [zustaende]"""
import zlib
import os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-colonly")
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p31"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

# Scan, Kachel m, Sicken je Kachel (aus der Hoehenkarte), Amplitude
BLECHE = {
    "verzinkt": ("corrugated_iron_02", 2.7, 28, 0.011),
    "rost": ("rusty_corrugated_iron", 2.0, 61, 0.004),
    "alt": ("worn_corrugated_iron", 1.8, 16, 0.014),
    "rot": ("rusty_painted_metal", 2.2, 24, 0.010),
    "gruen": ("green_metal_rust", 1.0, 11, 0.010),
}
VARIANTEN = {                # Blechmischung je Variante (Gewichte)
    "verzinkt": {"verzinkt": 1.0},
    "flicken": {"verzinkt": 0.35, "rost": 0.3, "alt": 0.25, "rot": 0.1},
    "rost": {"rost": 0.7, "alt": 0.3},
    "rot": {"rot": 0.75, "rost": 0.25},
    "gruen": {"gruen": 0.7, "verzinkt": 0.3},
}
FORMEN = {"gerade_2x2": 2, "gerade_1x2": 1, "ende_1x2": 1, "ecke_1x2": 1,
          "gerade_2x3": 2, "gerade_1x3": 1, "ende_1x3": 1, "ecke_1x3": 1}     # x3 = Schrottplatz hoch (KR-04, 3 m)
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
H = 2.0


def mats(zust):
    verw = zust != "heil"; d = 1.0 if not verw else 0.86
    M = {}
    for k, (scan, kachel, n, amp) in BLECHE.items():
        M[k] = PH.mat(scan, kachel, name="ls_zaun_blech_%s%s" % (k, "_alt" if verw else ""), dunkel=d, n=1024,       # 1024 je Kachel (~380-1000 px/m): auch aus 1 m scharf
                      rost_von="rusty_metal_02" if verw and k in ("verzinkt", "gruen") else None, rost=0.3 if zust == "verwittert" else 0.45, rost_fein=3, rost_ton=0.65)
    M["pfosten"] = PH.mat("rust_coarse_01", 2.2, name="ls_zaun_pfosten_rost", n=256, dunkel=0.9)
    M["riegel"] = PH.mat("metal_plate_02", 2.0, name="ls_zaun_riegel", n=256, dunkel=0.85)
    M["beton"] = PH.mat("../polyhaven_beton_16-12/concrete", 1.5, name="ls_zaun_fuss_beton", n=256)
    M["schraube"] = PH.farbe("ls_schraube_zink", (140, 140, 136), rough=0.4, metal=1.0)
    return M


def blech(M, mat, kachel, n, amp, x0, x1, y0, y1l, y1r, z, rng, delle=None, loch=None):
    """Senkrecht gesicktes Blech von x0..x1, unten y0, oben schraeg y1l..y1r, Ebene z (Sicken nach +z), Vorder- und Rueckseite."""
    P = kachel / n
    nx = max(4, int((x1 - x0) / P * 6)); xs = np.linspace(x0, x1, nx + 1)
    ny = 6 if delle else 2
    du = rng.uniform(0, 1)                       # Ausschnitt im Scan (jedes Blech anders)
    dv = rng.uniform(0, 1)
    def p(x, t, off):
        y = y0 + t * ((y1l + (y1r - y1l) * (x - x0) / (x1 - x0)) - y0)
        zz = z + amp * math.sin(2 * math.pi * x / P) + off
        if delle: zz += delle(x, y)
        return np.array([x, y, zz]), y
    for off, sgn in ((0.0, 1.0), (-0.0009, -1.0)):
        P_ = []; UV_ = []; skip = False
        for j in range(ny + 1):
            rowp = []; rowu = []
            for i in range(nx + 1):
                pp, yy = p(xs[i], j / ny, off); rowp.append(pp); rowu.append((pp[0] / kachel + du, -(yy / kachel + dv)))
            P_.append(rowp); UV_.append(rowu)
        M.gitter(mat, P_, UV_, hint=np.array([0, 0, sgn]))
    M.cols.append(("box", (x0, x1, y0, max(y1l, y1r), z - 0.02, z + 0.02)))


def pfosten(M, m, x, z, h=None):
    h = H + 0.08 if h is None else h
    M.box(m["beton"], x - 0.12, x + 0.12, -0.02, 0.06, z - 0.12, z + 0.12, ch=0.03)
    M.box(m["pfosten"], x - 0.03, x + 0.03, 0.0, h, z - 0.03, z + 0.03, ch=0.004)
    M.box(m["pfosten"], x - 0.035, x + 0.035, h, h + 0.006, z - 0.035, z + 0.035, ch=0.002, col=False)      # Kappe


def feld(M, m, x0, x1, zf, rng, zust, variante, bleche):
    """Ein Zaunfeld zwischen x0 und x1 (Zaunebene zf, Bleche aussen +z, Riegel innen)."""
    if x1 - x0 < 0.02: return
    RG = (0.32, 1.62) if H < 2.5 else (0.32, 1.47, 2.62)
    for yr in RG:
        M.box(m["riegel"], x0, x1, yr, yr + 0.05, zf - 0.05, zf - 0.012, ch=0.003)
        M.box(m["riegel"], x0, x1, yr, yr + 0.005, zf - 0.05, zf - 0.005, ch=0.0, col=False)
    names = list(VARIANTEN[variante]); wts = np.array([VARIANTEN[variante][k] for k in names]); wts /= wts.sum()
    x = x0 - 0.0; k = 0
    luecke = None
    if zust == "beschaedigt" and x1 - x0 > 1.2:
        lx = rng.uniform(x0 + 0.3, x1 - 0.9); luecke = (lx, lx + rng.uniform(0.45, 0.7))
    while x < x1 - 0.01:
        bw = min(x1 - x, rng.uniform(0.62, 1.05))
        if x1 - (x + bw) < 0.25: bw = x1 - x
        b = names[rng.choice(len(names), p=wts)]
        scan, kachel, n, amp = BLECHE[b]
        top = H - rng.uniform(0.0, 0.18); slope = rng.uniform(-0.06, 0.06)
        y0 = rng.uniform(0.03, 0.08)
        zo = zf + 0.004 + (k % 2) * 0.013
        delle = None; loch = None
        if zust == "beschaedigt":
            cx, cy, a = x + rng.uniform(min(0.1, bw / 2), max(bw - 0.1, bw / 2)), rng.uniform(0.5, H - 0.6), rng.uniform(0.04, 0.09)
            delle = lambda xx, yy, cx=cx, cy=cy, a=a: -a * max(0.0, 1 - math.hypot((xx - cx) / 0.35, (yy - cy) / 0.45)) ** 1.3
            if luecke and x < luecke[1] and x + bw > luecke[0]:
                luecke = None; x += bw; k += 1; continue          # Luecke: ein Blech fehlt ganz, Riegel und Schraubenloecher bleiben sichtbar
            if rng.random() < 0.5:                                  # untere Ecke aufgebogen
                ex_, ey_ = (x, 0.0) if rng.random() < 0.5 else (x + bw, 0.0)
                d0 = delle
                delle = lambda xx, yy, d0=d0, ex_=ex_: d0(xx, yy) + 0.16 * max(0.0, 1 - math.hypot((xx - ex_) / 0.45, yy / 0.6)) ** 2
        x_a = x - (0.03 if k > 0 else 0.0)           # Ueberlappung eine Sicke
        mk = M.mark()
        bx0 = x0 - 0.012 if k == 0 else max(x0, x_a)          # Randbleche laufen 12 mm ueber die Blockkante: Stoss zum Nachbarn geschlossen (Spalt 0)
        bx1 = x1 + 0.012 if x + bw >= x1 - 0.01 else x + bw
        blech(M, m[b], kachel, n, amp, bx0, bx1, y0, top + slope, top - slope, zo, rng, delle, loch)
        # jedes Blech leicht schief: in der Ebene (+-1,2 Grad) und oben nach aussen/innen gekippt (+-1,5 Grad), um die Unterkante
        rand_l, rand_r = (x <= x0 + 0.01), (x + bw >= x1 - 0.01)
        az = 0.0 if (rand_l or rand_r) else math.radians(rng.uniform(-1.2, 1.2)); ax = math.radians(rng.uniform(-1.5, 1.5) * (1.6 if zust != "heil" else 1.0))
        cxm = (max(x0, x_a) + x + bw) / 2
        Rz = np.array([[math.cos(az), -math.sin(az), 0], [math.sin(az), math.cos(az), 0], [0, 0, 1]])
        Rx = np.array([[1, 0, 0], [0, math.cos(ax), -math.sin(ax)], [0, math.sin(ax), math.cos(ax)]])
        Rr = Rx @ Rz; piv = np.array([cxm, y0, zo])
        M.xform(mk, Rr, piv - Rr @ piv)
        if rng.random() < (0.25 if variante != "verzinkt" else 0.08) and bw > 0.5:     # Flickblech ueber Stoss oder Loch
            pb = names[rng.choice(len(names), p=wts)]; ps, pk, pn, pa = BLECHE[pb]
            px = x + rng.uniform(-0.15, bw - 0.35); py = rng.uniform(0.3, 1.1); ph = rng.uniform(0.4, 0.7)
            blech(M, m[pb], pk, pn, pa * 0.8, max(x0, px), min(x1, px + rng.uniform(0.35, 0.55)), py, py + ph, py + ph + rng.uniform(-0.05, 0.05), zo + 0.036, rng)
            for xx in (max(x0, px) + 0.04, min(x1, px + 0.3)):
                for yy in (py + 0.05, py + ph - 0.05):
                    c = np.array([xx, yy, zo + 0.048]); M.tube(m["schraube"], c, c + np.array([0, 0, 0.006]), 0.006, segs=6, col=False)
        for yr in [r + 0.025 for r in RG]:                     # Schrauben je Riegel und Blechrand
            for xx in np.linspace(max(x0, x_a) + 0.06, x + bw - 0.06, max(2, int(bw / 0.3))):
                c = np.array([xx, yr, zo + 0.012]); M.tube(m["schraube"], c, c + np.array([0, 0, 0.006]), 0.0075, segs=6, col=False)
        x += bw; k += 1


def baue(variante, form, lage, zust, out):
    global H
    zf = LAGEN[lage]; w = FORMEN[form]; H = 3.0 if form.endswith("x3") else 2.0
    nm = "ls_block_zaun_wellblech_%s_%s_%s%s" % (variante, form, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((variante, form, zust)).encode()))
    m = mats(zust); M = Mesh()
    if form.startswith("gerade") or form.startswith("ende"):
        x0, x1 = -w / 2, w / 2
        pfosten(M, m, x0 + 0.035, zf)
        if w == 2: pfosten(M, m, 0.0, zf)
        if form.startswith("ende"): pfosten(M, m, x1 - 0.035, zf); x1e = x1 - 0.035
        else: x1e = x1
        feld(M, m, x0 + 0.005, x1e, zf, rng, "beschaedigt" if zust == "zerstoert" else zust, variante, None)
    else:   # Ecke: Arm entlang x von -0.5 bis zur Ecke (x=zf), Arm entlang -z von der Ecke bis -0.5
        xc = zf
        pfosten(M, m, xc, zf)
        feld(M, m, -0.5, xc - 0.03, zf, rng, "beschaedigt" if zust == "zerstoert" else zust, variante, None)
        mk = M.mark()
        L = zf + 0.5      # Laenge des zweiten Arms (Ecke bis Blockrand -z)
        feld(M, m, -L / 2 + 0.03, L / 2, 0.0, rng, "beschaedigt" if zust == "zerstoert" else zust, variante, None)
        # Arm 2 liegt in seiner eigenen Ebene z=0 (Bleche +z = aussen); drehen: lokales x -> Welt -z, lokales z -> Welt +x
        R = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)
        M.xform(mk, R, (xc, 0.0, zf - L / 2))
    extras = dict(funktion="statisch", form=form, lage=lage, zustand=zust, variante=variante, block_masse=[w, int(H), 1],
                  quellen=["Poly Haven CC0: corrugated_iron_02, rusty_corrugated_iron, worn_corrugated_iron, rusty_painted_metal, green_metal_rust, rust_coarse_01, metal_plate_02, rusty_metal_02"])
    if zust == "zerstoert":       # angefahren/eingedrueckt: Feld steht schief (nicht umgekippt, bleibt in der Zelle; Lord 16.12. 14:07), Bleche fehlen/verbeult
        s_ = -1.0 if zf > 0.01 else (1.0 if zf < -0.01 else (1.0 if rng.random() < 0.5 else -1.0))   # immer zur Zellmitte hin
        raum = 0.47 + abs(zf); a = 0.0 if form.startswith("ecke") else s_ * min(math.radians(rng.uniform(8, 13)), math.asin(min(0.95, raum / (H + 0.1))))
        R = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]], float)
        mk = ({k: 0 for k in M.prims}, 0)
        M.xform(mk, None, (0, 0, -zf)); M.xform(mk, R, (0, 0, zf))
        M.cols[:] = [("box", (-w / 2, w / 2, 0.0, H * 0.95, -0.5, 0.5))]
        extras["zustand_info"] = "eingedrueckt, steht schief, Bleche fehlen"
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); fs = _arg(3, list(FORMEN)); ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE)
    log = []
    for v in vs:
        for f in fs:
            for l in ls:
                for z in zs:
                    r = baue(v, f, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p31_log.json"), "w"), indent=1)
