"""MUSTER Vordach Wellblech gerade 3x1 im alten Look (Master v19 Kap. 04d/13d): Geometrie, Masse und Farben aus p44 (Original: welle14 /
remaster_w14_vordach_gefaelle), neu das Blech mit einer eigenen Bahn ueber das ganze Dach aus dem Poly-Haven-CC0-Scan corrugated_iron_02
(Wellenteilung auf 13 je m und Phase der Geometrie gebracht), Rost an Kanten, Stoessen und Schrauben aus rusty_corrugated_iron.
NICHT ausgerollt, nicht im Index. Aufruf: python p62_vordach_wellblech_muster.py <ausgabe>"""
import io, math, os, sys
import numpy as np
from PIL import Image
import p44_vordach as W
from familie import Familie, Teil
from glbbau import Mat, EXTERN_TEX

P = W.P
SCAN = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "quellen_cloud", "polyhaven_tore_16-12") + "/"
PPM = 512
BW, BL = 3.0, W.ZE - W.ZA
WELLEN = 13.0
FARBE = np.array([132, 137, 134], np.float32)          # alt: matt verzinkt, hellgrau
_orig_mat, _orig_rinne = W.mat, W.rinne
_C = {}


def lade(name, k):
    if (name, k) not in _C:
        _C[name, k] = np.asarray(Image.open(SCAN + name + "_" + k + "_2k.jpg").convert("RGB"), np.float32)
    return _C[name, k]


def probe(tex, breite_m, x, z):
    """Kachelnde bilineare Probe; breite_m = Kantenlaenge der (quadratischen) Kachel in m."""
    n = tex.shape[0]; u = (x / breite_m % 1.0) * n; v = (z / breite_m % 1.0) * n
    i = u.astype(int) % n; j = v.astype(int) % n; fu = (u % 1)[..., None]; fv = (v % 1)[..., None]
    i1, j1 = (i + 1) % n, (j + 1) % n
    return (tex[j, i] * (1 - fu) + tex[j, i1] * fu) * (1 - fv) + (tex[j1, i] * (1 - fu) + tex[j1, i1] * fu) * fv


def flach(tex):
    """Spaltenmittel abziehen: die Welle selbst kommt aus der Geometrie, nur das Feine bleibt."""
    return tex - tex.mean(0, keepdims=True)


def stufe(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def rau(seed, h, w, zelle):
    return P._noise(seed, h, w, max(1, int(round(w / PPM / zelle))), max(1, int(round(h / PPM / zelle))))


def schraubstellen():
    out = []
    for a, b in ((-1.5, -0.5), (-0.5, 0.5), (0.5, 1.5)):
        for x in np.arange(a + 1.0 / 13, b - 0.02, 3.0 / 13):
            for z in (0.10, 0.52): out.append((round(x * 13) / 13, z))
    return out


def blech(zust):
    key = ("blech", zust)
    if key in _C: return _C[key]
    st = W.ZNR[zust]; w, h = int(BW * PPM), int(math.ceil(BL * PPM / 4) * 4)
    X, Z = np.meshgrid(-1.5 + (np.arange(w) + 0.5) / PPM, W.ZA + (np.arange(h) + 0.5) / h * BL)
    r = lambda s, c: rau(6200 + s, h, w, c)
    fein = r(1, 0.008) - 0.5; mittel = r(2, 0.045) - 0.5; grob = r(3, 0.25) - 0.5
    # Grundblech: Scan so skaliert, dass 28 Wellen = 28/13 m; Phase so, dass die Scanwelle auf der Geometriewelle liegt
    ck = 28 / WELLEN; xs = X - (math.pi / 2 + 0.03) / (2 * math.pi * WELLEN)
    d = probe(lade("corrugated_iron_02", "diff"), ck, xs, Z)
    a = d / lade("corrugated_iron_02", "diff").reshape(-1, 3).mean(0) * FARBE
    a = FARBE + (a - FARBE) * 1.15
    a *= (1 + mittel * 0.07 + grob * 0.12 + fein * 0.06)[..., None]
    nrm = probe(flach(lade("corrugated_iron_02", "nor_gl")), ck, xs, Z)
    ro = probe(lade("corrugated_iron_02", "arm"), ck, xs, Z)[..., 1] * 0.55 + 70; me = np.full((h, w), 165.0)
    if st:                                                                   # abgeplatzter, stumpfer Zink aus dem zweiten Scan
        wk = 16 / WELLEN
        alt = probe(lade("worn_corrugated_iron", "diff"), wk, X, Z)
        alt = alt / lade("worn_corrugated_iron", "diff").reshape(-1, 3).mean(0) * FARBE * 0.93
        m = stufe(0.50 - 0.05 * st, 0.72 - 0.05 * st, r(4, 0.3) * 0.8 + r(5, 0.06) * 0.2)
        a = a * (1 - m[..., None]) + alt * m[..., None]
        nrm = nrm + probe(flach(lade("worn_corrugated_iron", "nor_gl")), wk, X, Z) * m[..., None] * 0.8
    # Rost: Traufkante, Wandkante, Enden, Stoesse, Schrauben mit Ablaeufern
    zack = (r(6, 0.03) - 0.5) * 1.3 + (r(7, 0.009) - 0.5) * 0.7
    fr = (0.022 + 0.016 * st)
    feld = np.maximum(1 - (W.ZE - Z) / (fr * (1 + grob * 1.6)), 0)                             # Traufe
    feld = np.maximum(feld, np.maximum(1 - (Z - W.ZA) / (fr * 0.6), 0) * 0.8)
    for x0 in (-1.5, 1.5):
        feld = np.maximum(feld, np.maximum(1 - np.abs(X - x0) / (fr * 0.8), 0))
    stoss = np.zeros((h, w))
    for x0 in (-0.5 + 1 / 26, 0.5 + 1 / 26):                                                  # Ueberlappung zweier Tafeln
        dx = X - x0
        stoss = np.maximum(stoss, np.exp(-(dx / 0.0022) ** 2))
        feld = np.maximum(feld, np.maximum(1 - np.abs(dx) / (0.008 + 0.012 * st), 0) * (0.55 + 0.45 * stufe(0.2, 0.6, Z)))
        a *= (1 + 0.07 * np.exp(-((dx + 0.02) / 0.018) ** 2))[..., None]
    spur = np.zeros((h, w))
    rng = np.random.default_rng(6200 + st)
    for sx, sz in schraubstellen():
        dist = np.hypot(X - sx, Z - sz)
        gr = rng.uniform(0.4, 1.0) * (0.016 + 0.009 * st)
        feld = np.maximum(feld, np.clip(1.35 - dist / gr, 0, 1))
        L = rng.uniform(0.03, 0.09 + 0.07 * st)
        t = (Z - sz) / L
        spur = np.maximum(spur, np.where((t > 0) & (t < 1), np.exp(-((X - sx + mittel * 0.008) / (0.0045 + 0.002 * st)) ** 2) * (1 - t), 0) * rng.uniform(0.35, 1.0))
    rost = stufe(0.30, 0.52, feld + zack * 0.55 * (feld > 0.02))
    if st:
        fl = r(8, 0.22) * 0.65 + r(9, 0.05) * 0.25 + r(10, 0.012) * 0.10 + (Z - 0.32) * 0.14
        rost = np.maximum(rost, stufe(0.70 - 0.07 * st, 0.76 - 0.07 * st, fl))
    rtex = probe(lade("rusty_corrugated_iron", "diff"), 0.9, X + 0.37, Z + 0.11)
    rtex = rtex * 0.9 + np.array([14, 8, 4], np.float32)
    rk = rtex * (1 + mittel * 0.35 + fein * 0.3)[..., None]
    hof = np.clip(stufe(0.05, 0.45, feld + zack * 0.4 * (feld > 0.02)) - rost, 0, 1)
    a = P._misch(a, (128, 92, 58), hof * 0.45)
    a = P._misch(a, (118, 74, 42), spur * (0.35 + 0.15 * st))
    a = a * (1 - rost[..., None]) + rk * rost[..., None]
    a *= (1 - 0.35 * stoss)[..., None]
    # Staub und Laufschmutz in den Taelern (Geometriewelle cos(2 pi 13 x): Tal = -1)
    tal = np.clip(-np.cos(2 * math.pi * WELLEN * X), 0, 1)
    a = P._misch(a, (84, 76, 58), tal * stufe(0.25, 0.62, Z) * np.clip(0.55 + grob * 1.4, 0, 1) * (0.22 + 0.12 * st))
    if st:
        moos = np.clip((r(11, 0.05) + 0.6 * r(12, 0.011) - (1.22 - 0.07 * st)) * 5, 0, 1) * np.clip(tal + stufe(0.5, 0.62, Z), 0, 1)
        a = P._misch(a, (52, 60, 30), moos * 0.7)
    ro = np.clip(ro * (1 - rost) + (222 + fein * 50) * rost, 0, 252); me = me * (1 - rost) + 15 * rost
    alpha = np.ones((h, w))
    if st >= 2:                                                              # durchgerostete Loecher, ausgefranste Traufe
        for x0, z0, rx, rz in ((-1.05, 0.50, 0.07, 0.06), (0.22, 0.30, 0.035, 0.045), (1.22, 0.56, 0.10, 0.07), (-0.2, 0.62, 0.09, 0.035)):
            q = np.hypot((X - x0) / rx, (Z - z0) / rz) + zack * 0.8
            alpha[q < 1] = 0
            kr = np.exp(-((q - 1.15) / 0.3) ** 2)
            a = a * (1 - kr[..., None] * 0.9) + rk * 0.75 * kr[..., None] * 0.9; me *= (1 - kr); ro = np.maximum(ro, kr * 230)
    hoehe = fein * 0.5 + rost * (1.2 + fein * 2.0) + stoss * -1.5
    eig = P._normal(hoehe, 0.5) - np.array([127.5, 127.5, 255])
    n = nrm * np.array([0.7, -0.0, 0]) + nrm * np.array([0, 0.7, 0]) + eig + np.array([127.5, 127.5, 255])
    b = io.BytesIO()
    Image.fromarray(np.dstack([np.clip(a, 0, 255), alpha * 255]).astype(np.uint8), "RGBA").save(b, "PNG", optimize=True)
    masked = alpha.min() < 0.5
    alb = b.getvalue() if masked else P._jpg(a, 85)
    orm = np.dstack([np.full((h, w), 255.0), ro, me])
    m = Mat("ls_vordach_wellblech_%s" % zust, "ls_vordach_wellblech", custom=(alb, P._jpg(n, 78), P._jpg(orm, 74, (w // 2, h // 2))),
            metal=1.0, rough=1.0, double=masked, alpha="mask" if masked else None)
    _C[key] = m; return m


def rinnenblech(zust):
    """Rinne: derselbe Zinkton ohne Welle, Rost entlang der Unterkante und an Naehten."""
    key = ("rinne", zust)
    if key in _C: return _C[key]
    st = W.ZNR[zust]; w, h = 1024, 512
    u, v = np.meshgrid((np.arange(w) + 0.5) / w, (np.arange(h) + 0.5) / h)
    r = lambda s, fx, fy: P._noise(6300 + s, h, w, fx, fy)
    d = probe(flach(lade("corrugated_iron_02", "diff")), 1.0, v, u)          # quer gelegt, Welle abgezogen
    a = (FARBE + d * 0.8) * (1 + (r(1, 12, 8) - 0.5) * 0.14 + (r(2, 200, 100) - 0.5) * 0.09 + (r(3, 40, 24) - 0.5) * 0.07)[..., None]
    a = P._misch(a, (86, 80, 66), np.clip((r(4, 60, 3) - 0.55) * 3, 0, 1) * (0.25 + 0.1 * st))
    rost = np.clip((r(5, 14, 12) * 0.6 + r(6, 90, 60) * 0.4 - (0.70 - 0.065 * st)) * 7, 0, 1)
    rk = probe(lade("rusty_corrugated_iron", "diff"), 1.0, v, u)
    a = a * (1 - rost[..., None]) + rk * rost[..., None]
    orm = np.dstack([np.full((h, w), 255.0), 112 + 120 * rost, 210 * (1 - rost)])
    m = Mat("ls_vordach_rinne_%s" % zust, "ls_vordach_rinne", custom=(P._jpg(a, 82), P._jpg(P._normal(rost * 1.5 + r(2, 200, 100) * 0.4, 0.6), 72), P._jpg(orm, 72, (512, 256))),
            metal=1.0, rough=1.0)
    _C[key] = m; return m


def mat(art, zust):
    return blech(zust) if art == "zink" else _orig_mat(art, zust)


def rinne(R, m, x0, x1, fn=None, n=1):
    zust = next(z for (k, z), v in _C.items() if k == "blech" and v is m)
    _orig_rinne(R, rinnenblech(zust), x0, x1, fn=fn, n=n)


def baue(k):
    st = W.ZNR[k.zust]
    W.mat, W.rinne = mat, rinne
    try:
        t = W.baue_vordach(k, "wellblech", False)
    finally:
        W.mat, W.rinne = _orig_mat, _orig_rinne
    R = t.rahmen; bm = blech(k.zust)
    if st == 3:                                                              # eine abgerissene, geknickte Tafel haengt an den Sparren
        nu, nv = 40, 10
        def pkt(u, v):
            x = -0.30 + 0.92 * u
            y = 0.95 - 0.56 * v - 0.12 * u * v + 0.011 * math.cos(2 * math.pi * 13 * x) * 0.4
            z = 0.07 + 0.15 * math.sin(v * 2.4) + 0.011 * math.cos(2 * math.pi * 13 * x) + 0.10 * u * v * v
            if v > 0.68: z += (v - 0.68) * 0.55; y += (v - 0.68) * 0.18
            return np.array([x, y, z])
        for i in range(nu):
            for j in range(nv):
                q = [(i / nu, j / nv), ((i + 1) / nu, j / nv), ((i + 1) / nu, (j + 1) / nv), (i / nu, (j + 1) / nv)]
                for tri in ((0, 1, 2), (0, 2, 3)):
                    pts = [pkt(*q[c]) for c in tri]; uv = [(-0.30 + 0.92 * q[c][0], W.ZA + BL * q[c][1]) for c in tri]
                    R.tri(bm, *pts, hint=(0, 0.3, 1), uvs=uv)
                    R.tri(bm, *[p - (0, 0, 0.004) for p in pts], hint=(0, -0.3, -1), uvs=uv)
    d = R.prims.get(bm)                                                      # UV in Metern (x, z) -> Anteil der ganzen Dachbahn
    if d: d["T"] = [np.array([min(max((t_[0] + 1.5) / BW, 0.001), 0.999), min(max((t_[1] - W.ZA) / BL, 0.002), 0.998)]) for t_ in d["T"]]
    return t


ID = "ls_block_vordach_wellblech_gerade_3x1"


class Teile(Familie):
    def id(self, variante, groesse, lage, zust):
        return variante + ("" if zust == "heil" else "_" + zust)


F = Teile("ls_block_vordach_wellblech", varianten=[ID], groessen=("3x1",), lagen=(), tiefe=0.82,
          quellen=["Poly Haven CC0: corrugated_iron_02, worn_corrugated_iron, rusty_corrugated_iron", "ambientCG CC0: Metal063"])


@F.bauen
def bauen(k):
    return baue(k)


if __name__ == "__main__":
    EXTERN_TEX["dir"] = os.path.join(os.path.abspath(sys.argv[1]), "tex")
    os.makedirs(EXTERN_TEX["dir"], exist_ok=True)
    sys.exit(F.main())
