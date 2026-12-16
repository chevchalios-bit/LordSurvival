"""P53 Poller und Prellboecke Zapfinsel (Block-Bauer 2, 17.12.; Planer TK-06; Master v19 Kap. 04d, S23 Tankstelle/Gewerbe).
Poller 1x1: ls_block_poller_<variante>_1x1[_zustand], steht mittig in der Zelle (Punktobjekt, keine Einbaulagen).
  stahl_rotweiss  Stahlrohr 168 mm, rot lackiert, zwei weisse Reflexfolien, Kuppel, Fussplatte mit 4 Ankern
  stahl_gelb      Anfahrschutzrohr 219 mm x 1,0 m, gelb, mit Beton gefuellt (Betonkuppe oben), schwarzer Warnring, im Boden eingelassen
  beton           Betonpoller 300 mm, leicht konisch, Fase, ein Reflexband
  guss            Guss-Stadtpoller (anthrazit, Wulstring, Knauf)
  sperrpfosten    herausnehmbarer Vierkantpfosten 70 mm rot/weiss mit Kettenoese und Bodenhuelse
Prellbock 2x1 (liegend, Name B x T): ls_block_prellbock_zapfinsel_<variante>_2x1[_zustand]
  Betonnase der Zapfinsel (0,18 m hoch, 0,9 m breit), Warnanstrich, Rammschutzbuegel.
  rund_gelb, rund_rotweiss, eckig_gelb (zwei Poller statt Buegel), flach (ohne Buegel), doppelbuegel
Zustaende heil / verwittert / beschaedigt / zerstoert (Lord 16.12. 14:07: nichts kippt aus der Zelle -> verbogen, angefahren, in der Zelle).
Charakter (Lord 16.12. 20:08): Reifenabrieb in Stosshoehe, Lackabplatzer bis aufs Blech, Rost am Fuss, Schmutzsaum, verblasste Folie.
Texturen: eigene Lackbilder auf CC0-Scan-Koernung (Poly Haven blue_metal_plate, concrete, rusty_metal_02).
Aufruf: python p53_poller.py <ausgabe> [familie poller|prellbock] [varianten] [zustaende]"""
import os, sys, math, json, zlib
import numpy as np
from PIL import Image, ImageFilter
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, Mat, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p53"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
POLLER = ["stahl_rotweiss", "stahl_gelb", "beton", "guss", "sperrpfosten"]
PRELL = ["rund_gelb", "rund_rotweiss", "eckig_gelb", "flach", "doppelbuegel"]
ROT, WEISS, GELB, SCHWARZ, ANTHR = (150, 30, 26), (222, 222, 214), (214, 160, 22), (24, 24, 24), (48, 50, 52)
N = 1024
_TX = {}


def _scan(pid):
    al, nm, arm = PH.lade(pid)
    a = np.asarray(al.resize((N, N)), np.float32); lum = a.mean(2); lum = lum / lum.mean()
    return lum, np.asarray(nm.resize((N, N)), np.float32), np.asarray(arm.resize((N, N)), np.float32)


def _rausch(rng, cells, n=N):
    """Nahtlos kachelndes Rauschen (Wrap in u)."""
    r = rng.random(cells).astype(np.float32)
    r = np.concatenate([r, r[:, :1]], 1)
    im = Image.fromarray((r * 255).astype(np.uint8)).resize((n + n // cells[1], n), Image.BICUBIC)
    return np.asarray(im, np.float32)[:, :n] / 255


def _mat_aus(name, alb, nrm, orm, uv=1.0, alpha=None):
    if alpha is not None:
        import io
        b = io.BytesIO(); Image.fromarray(np.concatenate([np.clip(alb, 0, 255).astype(np.uint8), (alpha[..., None] * 255).astype(np.uint8)], 2), "RGBA").save(b, "PNG"); a_ = b.getvalue()
    else:
        a_ = PH._jpg(Image.fromarray(np.clip(alb, 0, 255).astype(np.uint8)), alb.shape[1], 88)
    m = Mat(name, "x", custom=(a_, PH._jpg(Image.fromarray(np.clip(nrm, 0, 255).astype(np.uint8)), nrm.shape[1], 88),
                               PH._jpg(Image.fromarray(np.clip(orm, 0, 255).astype(np.uint8)), max(256, orm.shape[1] // 2), 88)),
            metal=1.0, rough=1.0, uv=uv, alpha="mask" if alpha is not None else None)
    m.noatlas = True
    return m


def lack_textur(var, zust, H, saat):
    """Anstrich eines Pollers: Bild u = Umfang (0..1), v = Hoehe (Bildzeile 0 = y H, unten = y 0).
    Farbfelder nach Variante, darunter Scan-Koernung; Alterung je Zustand (verblassen, Abplatzer, Rost am Fuss, Reifenabrieb, Kratzer)."""
    k = (var, zust, round(H, 3))
    if k in _TX: return _TX[k]
    rng = np.random.default_rng(zlib.crc32(repr(k).encode()) + saat)
    lum, nrm, arm = _scan("blue_metal_plate" if var != "beton" else "concrete")
    yy = (1 - (np.arange(N, dtype=np.float32)[:, None] + 0.5) / N) * H * np.ones((1, N), np.float32)   # Hoehe je Pixel
    uu = np.ones((N, 1), np.float32) * (np.arange(N, dtype=np.float32)[None, :] + 0.5) / N
    farbe = np.zeros((N, N, 3), np.float32); rau = np.full((N, N), 0.42, np.float32); met = np.zeros((N, N), np.float32)
    folie = np.zeros((N, N), bool)
    if var == "stahl_rotweiss" or var == "sperrpfosten":
        farbe[:] = ROT
        for (a, b) in ((H - 0.30, H - 0.22), (H - 0.16, H - 0.08)): folie |= (yy > a) & (yy < b)
    elif var == "stahl_gelb":
        farbe[:] = GELB
        ring = (yy > H - 0.24) & (yy < H - 0.12); farbe[ring] = SCHWARZ
        farbe[yy > H - 0.012] = (150, 148, 140)                              # Betonkuppe
    elif var == "beton":
        farbe[:] = (156, 152, 142); rau[:] = 0.85
        folie |= (yy > H - 0.20) & (yy < H - 0.12)
    elif var == "guss":
        farbe[:] = ANTHR; rau[:] = 0.5
    farbe[folie] = WEISS; rau[folie] = 0.28
    if var == "beton" and zust == "zerstoert":                                # Bruchflaeche: dunkler, grobe Koernung (Zuschlag)
        br = yy > H - 0.205
        farbe[br] = (118, 114, 106); folie &= ~br; rau[br] = 0.95
    verw = zust != "heil"
    a = farbe * (0.86 + 0.14 * np.clip(lum, 0.4, 1.8))[..., None]
    if var == "beton" and zust == "zerstoert":
        kz = _rausch(np.random.default_rng(3), (220, 220)); a[br] = a[br] * (0.55 + 0.75 * kz[br] ** 1.5)[..., None]
    if verw:                                                                  # verblassen/kreiden (Rot wird rosa-braun, Gelb blass)
        g = a.mean(2, keepdims=True); a = a * 0.78 + g * 0.22; a = a * 0.9 + 22
        a[folie] = a[folie] * 0.82 + np.array((40, 36, 20)) * 0.18              # Folie vergilbt
    rost = np.zeros((N, N), np.float32); blank = np.zeros((N, N), np.float32); reifen = np.zeros((N, N), np.float32)
    metall = var in ("stahl_rotweiss", "stahl_gelb", "sperrpfosten", "guss")
    if verw and metall:
        fuss = np.clip((0.05 + 0.06 * _rausch(rng, (4, 12)) - yy) / 0.04, 0, 1)          # Rostsaum am Fuss
        laeufer = (_rausch(rng, (2, 48)) > 0.72) * np.clip((0.22 - yy) / 0.18, 0, 1) * (_rausch(rng, (64, 8)) > 0.4)
        rost = np.maximum(rost, np.maximum(fuss, laeufer * 0.8))
        n_ab = {"verwittert": 7, "beschaedigt": 11, "zerstoert": 16}[zust]
        kr = _rausch(rng, (160, 160)); kr2 = _rausch(rng, (40, 40))
        for _ in range(n_ab):                                                 # Abplatzer: zackig, verschieden gross, eher unten und auf der Anfahrseite
            cu = (0.75 + rng.normal(0, 0.15)) % 1.0 if rng.random() < 0.6 else rng.random()
            cy = H * rng.beta(1.3, 2.4); r = rng.choice([rng.uniform(0.003, 0.008), rng.uniform(0.01, 0.03)], p=[0.6, 0.4])
            du = np.minimum(np.abs(uu - cu), 1 - np.abs(uu - cu)) * 0.6       # Umfang ~0,6 m
            d = np.hypot(du / (r * rng.uniform(0.7, 1.8)), (yy - cy) / r) + 0.7 * (kr - 0.5) + 0.5 * (kr2 - 0.5)
            innen = d < 0.85
            rost = np.maximum(rost, innen.astype(np.float32) * rng.uniform(0.55, 0.95))
            blank = np.maximum(blank, ((d >= 0.85) & (d < 1.0)).astype(np.float32) * 0.7)
    if zust in ("beschaedigt", "zerstoert") and var != "guss":
        c = 0.75 + rng.uniform(-0.05, 0.05); breite = 0.18 if zust == "beschaedigt" else 0.3    # Anfahrseite (um u=c)
        du = np.minimum(np.abs(uu - c), 1 - np.abs(uu - c))
        zone = np.clip(1 - du / breite, 0, 1) * np.clip(1 - np.abs(yy - 0.48) / 0.2, 0, 1)
        str_ = _rausch(rng, (400, 6))                                         # waagerechte Kratzspuren
        if var != "beton": blank = np.maximum(blank, (zone * (str_ > 0.55) > 0.25).astype(np.float32))
        reifen = np.clip(zone * 1.3 * (0.3 + _rausch(rng, (40, 12))), 0, 1) * (_rausch(rng, (140, 22)) > 0.42) * (0.55 if var == "beton" else 0.8)
    sch = np.clip((0.12 + 0.1 * _rausch(rng, (5, 20)) - yy) / 0.1, 0, 1) * (0.25 if zust == "heil" else 0.6)   # Spritzwasser
    ro = np.array((92, 50, 30), np.float32) * (0.6 + 0.6 * np.clip(lum, 0.4, 1.6))[..., None]
    a = a * (1 - blank[..., None]) + np.array((132, 132, 128)) * (0.8 + 0.2 * lum[..., None]) * blank[..., None]
    a = a * (1 - rost[..., None]) + ro * rost[..., None]
    a = a * (1 - 0.85 * reifen[..., None]) + np.array((22, 21, 20)) * 0.85 * reifen[..., None]
    a = a * (1 - sch[..., None]) + np.array((84, 76, 62)) * sch[..., None]
    rau = rau * (1 - rost) + 0.9 * rost; rau = rau * (1 - blank) + 0.35 * blank; rau = np.maximum(rau, sch * 0.9)
    met = np.maximum(met, blank * (1.0 if metall else 0.0))
    if var == "beton": met[:] = 0
    nr = nrm.copy(); nr[..., :2] = 128 + (nr[..., :2] - 128) * (0.35 if var != "beton" else 0.8)
    orm = np.stack([arm[..., 0], rau * 255, met * 255], 2)
    _TX[k] = _mat_aus("ls_poller_%s_%s" % (var, zust), a, nr, orm)
    return _TX[k]


def lathe(B, mat, prof, H, segs=24, deform=None):
    """Drehkoerper aus Profil [(y, r)], UV u = Umfang, v = 1 - y/H (passt zu lack_textur). deform(p) -> p."""
    P, UV = [], []
    for (y, r) in prof:
        row, uvr = [], []
        for k in range(segs + 1):
            a = 2 * math.pi * k / segs
            p = np.array([r * math.cos(a), y, -r * math.sin(a)])
            row.append(deform(p) if deform else p); uvr.append((k / segs, 1 - y / H))
        P.append(row); UV.append(uvr)
    B.gitter(mat, P, UV)


def biege(theta, w, yb=0.06, Lb=0.3):
    """Biegung ab yb ueber Lb um den Winkel theta in Richtung w (xz-Einheitsvektor); Teil darueber gerade."""
    w = np.array([w[0], 0.0, w[1]]); w /= np.linalg.norm(w)
    R = Lb / max(theta, 1e-6)
    def f(p):
        s = p[1] - yb
        if s <= 0 or theta <= 0: return p
        xq = float(np.dot(p, w)); perp = p - xq * w; perp[1] = 0
        if s <= Lb:
            ph = theta * s / Lb; c = (R * (1 - math.cos(ph)), yb + R * math.sin(ph))
        else:
            ph = theta; c0 = (R * (1 - math.cos(ph)), yb + R * math.sin(ph)); c = (c0[0] + (s - Lb) * math.sin(ph), c0[1] + (s - Lb) * math.cos(ph))
        q = perp + w * (c[0] + xq * math.cos(ph)); q[1] = c[1] - xq * math.sin(ph)
        return q
    return f


def delle(w, yc, tief, breit=0.12):
    w = np.array([w[0], 0.0, w[1]]); w /= np.linalg.norm(w)
    def f(p):
        rr = math.hypot(p[0], p[2])
        if rr < 1e-6: return p
        n = np.array([p[0], 0, p[2]]) / rr; k = max(0.0, float(np.dot(n, w))) ** 2
        return p - n * tief * k * math.exp(-((p[1] - yc) / breit) ** 2)
    return f


def mats_allg(zust):
    verw = zust != "heil"
    return dict(zink=PH.mat("metal_plate_02", 1.0, name="ls_poller_platte%s" % ("_alt" if verw else ""), tint=(118, 120, 118), n=512, metal=1.0,
                            rost_von="rusty_metal_02" if verw else None, rost=0.35, rost_fein=3, rost_ton=0.6),
                schraube=PH.farbe("ls_poller_anker", (96, 96, 92) if not verw else (92, 64, 44), rough=0.5, metal=0.8 if not verw else 0.2),
                beton=PH.mat("concrete", 4.0, name="ls_poller_beton%s" % ("_alt" if verw else ""), n=1024, metal=0.0, dunkel=1.0 if not verw else 0.86),
                kette=PH.farbe("ls_poller_kette", (70, 66, 60), rough=0.55, metal=0.9))


def baue_poller(var, zust, out):
    nm = "ls_block_poller_%s_1x1%s" % (var, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(nm.encode()))
    m = mats_allg(zust); M = Mesh()
    ang = math.pi / 2 + rng.uniform(-0.3, 0.3); w = (math.cos(ang), math.sin(ang)); wb = (-w[0], -w[1])   # Anfahrseite +z (u 0,75), Biegung weg davon
    deform = None
    if zust == "beschaedigt":
        d1 = delle(w, 0.48, 0.025 if var != "beton" else 0.0); lean = biege(math.radians(rng.uniform(3, 6)), wb)
        deform = lambda p: lean(d1(p))
    elif zust == "zerstoert":
        d1 = delle(w, 0.5, 0.05 if var != "beton" else 0.0)
        th = math.radians(rng.uniform(14, 20) if var != "beton" else rng.uniform(6, 9))
        lean = biege(th, wb, yb=0.04 if var != "beton" else 0.02, Lb=0.3 if var != "beton" else 0.06)
        deform = lambda p: lean(d1(p))
    if var == "stahl_rotweiss":
        H, r = 1.0, 0.084
        lack = lack_textur(var, zust, H, 0)
        prof = [(0.012, r), (0.03, r)] + [(y, r) for y in np.linspace(0.05, H - 0.04, 24)] + [(H - 0.04 + 0.04 * math.sin(t), r * math.cos(t) + 0.002) for t in np.linspace(0, math.pi / 2, 8)]
        lathe(M, lack, prof, H, 28, deform)
        M.box(m["zink"], -0.125, 0.125, 0.0, 0.012, -0.125, 0.125, ch=0.003)
        for sx in (-1, 1):
            for sz in (-1, 1):
                M.tube(m["schraube"], (sx * 0.09, 0.012, sz * 0.09), (sx * 0.09, 0.03, sz * 0.09), 0.011, segs=6, col=False)
                M.tube(m["schraube"], (sx * 0.09, 0.012, sz * 0.09), (sx * 0.09, 0.016, sz * 0.09), 0.018, segs=6, col=False)
    elif var == "stahl_gelb":
        H, r = 1.0, 0.1095
        lack = lack_textur(var, zust, H, 0)
        prof = [(0.0, r + 0.04), (0.012, r + 0.035), (0.016, r)] + [(y, r) for y in np.linspace(0.03, H - 0.014, 26)] + [(H - 0.012, r - 0.004), (H - 0.004, r * 0.75), (H, r * 0.3), (H + 0.002, 0.002)]
        lathe(M, lack, prof, H, 30, deform)
    elif var == "beton":
        H = 0.75
        lack = lack_textur(var, zust, H, 0)
        prof = [(0.0, 0.16)] + [(y, 0.16 - 0.03 * y / H) for y in np.linspace(0.03, H - 0.03, 14)] + [(H - 0.015, 0.125), (H - 0.002, 0.105), (H, 0.06), (H + 0.001, 0.002)]
        if zust == "zerstoert":                          # Kopf abgeschlagen: Bruchkante schraeg, Beton im Bruch
            prof = [p for p in prof if p[0] < H - 0.2] + [(H - 0.2 + 0.01 * k, 0.16 - 0.03 * (H - 0.2) / H - 0.0015 * k) for k in range(1, 5)] + [(H - 0.15, 0.1), (H - 0.145, 0.05), (H - 0.14, 0.002)]
            br = np.random.default_rng(7).random(9); br[8] = br[0]; dl = deform
            def deform(p, dl=dl):                         # Bruchkante zackig: Hoehe ueber den Umfang verrauscht, Kegelspitze tiefer
                if p[1] > H - 0.21:
                    a = (math.atan2(-p[2], p[0]) / (2 * math.pi)) % 1.0; t = a * 8; i = min(int(t), 7); f = t - i
                    nz = br[i] * (1 - f) + br[i + 1] * f
                    p = np.array([p[0], p[1] - 0.06 * nz * min(1.0, (p[1] - (H - 0.21)) / 0.07), p[2]])
                return dl(p) if dl else p
            bew = PH.farbe("ls_poller_bewehrung", (88, 52, 32), rough=0.85, metal=0.3)
            for (bx, bz, hb) in ((0.05, 0.02, 0.1), (-0.04, -0.05, 0.07)):
                q0 = deform(np.array([bx, H - 0.22, bz])); q1 = deform(np.array([bx + 0.01, H - 0.22 + hb, bz - 0.01]))
                M.tube(bew, q0, q1, 0.006, segs=6, col=False)
        lathe(M, lack, prof, H, 32, deform)
    elif var == "guss":
        H = 0.95
        lack = lack_textur(var, zust, H, 0)
        R_ = lambda y: 0.065 if y < 0.62 else 0.058
        prof = [(0.0, 0.11), (0.03, 0.105), (0.05, 0.08)] + [(y, 0.065 + 0.012 * math.exp(-((y - 0.08) / 0.03) ** 2)) for y in np.linspace(0.07, 0.6, 14)]
        prof += [(0.62, 0.065), (0.64, 0.085), (0.67, 0.088), (0.7, 0.07), (0.72, 0.058)] + [(y, 0.058) for y in np.linspace(0.75, 0.84, 3)]
        prof += [(0.85, 0.07), (0.87, 0.072), (0.885, 0.05)] + [(0.885 + 0.065 * math.sin(t), 0.058 * math.cos(t) + 0.002) for t in np.linspace(0, math.pi / 2, 8)]
        lathe(M, lack, prof, H, 28, deform)
    elif var == "sperrpfosten":
        H, s = 0.9, 0.035
        lack = lack_textur(var, zust, H, 0)
        # Vierkant als Drehkoerper mit 4 Segmenten (45 Grad versetzt -> Kanten zu den Achsen), Fase oben
        prof = [(y, s * math.sqrt(2)) for y in np.linspace(0.06, H - 0.01, 16)] + [(H - 0.002, s * math.sqrt(2) * 0.8), (H, 0.002)]
        P, UV = [], []
        for (y, r) in prof:                           # echtes Quadrat: Ecken bei 45 Grad + Zwischenpunkte auf den Kanten (gerade Seiten)
            row, uvr = [], []
            for k in range(17):
                t = k / 16; seite = int(t * 4) % 4; f = t * 4 - int(t * 4)
                ecken = [(r / math.sqrt(2), -r / math.sqrt(2)), (r / math.sqrt(2), r / math.sqrt(2)), (-r / math.sqrt(2), r / math.sqrt(2)), (-r / math.sqrt(2), -r / math.sqrt(2)), (r / math.sqrt(2), -r / math.sqrt(2))]
                if k == 16: seite, f = 3, 1.0
                x = ecken[seite][0] + (ecken[seite + 1][0] - ecken[seite][0]) * f; z = ecken[seite][1] + (ecken[seite + 1][1] - ecken[seite][1]) * f
                p = np.array([x, y, -z]); row.append(deform(p) if deform else p); uvr.append((t, 1 - y / H))
            P.append(row); UV.append(uvr)
        M.gitter(lack, P, UV)
        # Bodenhuelse mit Klappdeckel (aufgeklappt), Oese + Kettenstueck
        M.box(m["zink"], -0.07, 0.07, 0.0, 0.06, -0.07, 0.07, ch=0.006)
        M.box(m["zink"], -0.075, 0.075, 0.0, 0.008, 0.07, 0.15, ch=0.003, col=False)
        oy = 0.78
        op = np.array([0.0, oy, -s - 0.012])
        q0 = deform(op) if deform else op
        M.tube(m["kette"], q0 + (-0.012, 0, 0), q0 + (0.012, 0, 0), 0.005, segs=8, col=False)
        for j in range(3):
            M.tube(m["kette"], q0 + (0, -0.03 * j - 0.01, -0.004), q0 + (0, -0.03 * j - 0.035, -0.004), 0.004, segs=6, col=False)
    # Kollision: Quader um den (verformten) Poller
    pts = np.array([pp for d_ in M.prims.values() for pp in d_["P"]])
    lo, hi = pts.min(0), pts.max(0)
    M.cols = [("box", (lo[0], hi[0], 0.0, hi[1], lo[2], hi[2]))]
    M.einpassen((-0.5, 0.0, -0.5), (0.5, 1.0, 0.5), rand=0.0)
    ex = dict(block_masse=[1, 1, 1], zustand=zust, variante=var, funktion="statisch", familie="poller",
              textur_quelle="cc0:blue_metal_plate+concrete+metal_plate_02+rusty_metal_02 (eigener Anstrich)",
              quellen=["Poly Haven CC0: blue_metal_plate, concrete, metal_plate_02, rusty_metal_02"], lagen="keine (Punktobjekt, Zellmitte)")
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=ex)


HS = 0.18                                                                    # Hoehe der Inselkante


def streifen_textur(var, zust):
    """Warnanstrich der Inselkante: Bild = 1,0 m (u) x 0,25 m (v, Zeile 0 = Oberkante). Diagonale Streifen 100 mm,
    Beton-Scan darunter, Alterung: Anstrich an der Kante abgefahren, Reifenabrieb, Schmutzsaum."""
    k = ("streifen", var, zust)
    if k in _TX: return _TX[k]
    rng = np.random.default_rng(zlib.crc32(repr(k).encode()))
    W, Hh = 1024, 256
    al, nm, arm = PH.lade("concrete")
    a0 = np.asarray(al.resize((W, W)), np.float32)[:Hh]; nr = np.asarray(nm.resize((W, W)), np.float32)[:Hh]; o0 = np.asarray(arm.resize((W, W)), np.float32)[:Hh]
    lum = a0.mean(2); lum = lum / lum.mean()
    X = (np.arange(W, dtype=np.float32)[None, :] + 0.5) / W * 1.0 * np.ones((Hh, 1), np.float32)
    Y = (np.arange(Hh, dtype=np.float32)[:, None] + 0.5) / Hh * 0.25 * np.ones((1, W), np.float32)     # Abstand von der Oberkante
    c1, c2 = (GELB, SCHWARZ) if "gelb" in var or var in ("flach", "doppelbuegel") else (ROT, WEISS)
    st = (np.floor((X + Y) / 0.1).astype(int) % 2) == 0
    farbe = np.where(st[..., None], np.array(c1, np.float32), np.array(c2, np.float32))
    beton = np.array((150, 146, 138), np.float32) * lum[..., None]
    lackant = np.ones((Hh, W), np.float32)
    rr = lambda c: np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((W + W // c[1], Hh), Image.BICUBIC), np.float32)[:, :W] / 255
    if zust != "heil":
        abn = {"verwittert": 0.35, "beschaedigt": 0.5, "zerstoert": 0.65}[zust]
        kante = np.clip(1 - Y / 0.035, 0, 1)                                    # Oberkante/Fase abgefahren
        lackant = 1 - np.clip(kante * (0.6 + abn) + abn * (rr((24, 64)) > 0.72) * (rr((120, 200)) > 0.45), 0, 1)
    lack = farbe * (0.82 + 0.18 * np.clip(lum, 0.5, 1.6))[..., None]
    if zust != "heil":
        g = lack.mean(2, keepdims=True); lack = lack * 0.8 + g * 0.2 + 14
    a = lack * lackant[..., None] + beton * (1 - lackant[..., None])
    sch = np.clip((Y - (0.12 + 0.05 * rr((6, 30)))) / 0.05, 0, 1) * (0.3 if zust == "heil" else 0.65)          # Schmutz unten
    a = a * (1 - sch[..., None]) + np.array((82, 74, 60)) * sch[..., None]
    if zust != "heil":
        rf = (rr((8, 6)) > 0.55) * np.clip(1 - np.abs(Y - 0.09) / 0.07, 0, 1) * (rr((160, 30)) > 0.5)               # Reifenabrieb
        a = a * (1 - 0.8 * rf[..., None]) + np.array((24, 23, 22)) * 0.8 * rf[..., None]
    rau = np.where(lackant > 0.5, 0.55, 0.9); rau = np.maximum(rau, sch)
    orm = np.stack([o0[..., 0], rau * 255, np.zeros_like(rau)], 2)
    nr[..., :2] = 128 + (nr[..., :2] - 128) * 0.7
    def sq(x): return np.asarray(Image.fromarray(np.clip(x, 0, 255).astype(np.uint8)).resize((W, W)), np.float32)   # quadratisch ablegen, UV v dazu gestreckt
    _TX[k] = _mat_aus("ls_prellbock_kante_%s_%s" % (var, zust), sq(a), sq(nr), sq(orm))
    return _TX[k]


def umriss(var):
    """Inselumriss (xz) gegen den Uhrzeigersinn von oben gesehen so, dass Normalen nach aussen zeigen: Start (-1, +0,45)."""
    pts = [(-1.0, 0.45)]
    if var.startswith("eckig"):
        pts += [(0.86, 0.45), (1.0, 0.31), (1.0, -0.31), (0.86, -0.45)]
    else:
        cx = 0.55
        pts += [(cx, 0.45)] + [(cx + 0.45 * math.sin(t), 0.45 * math.cos(t)) for t in np.linspace(0, math.pi, 25)[1:-1]] + [(cx, -0.45)]
    pts += [(-1.0, -0.45)]
    # gerade Seiten unterteilen (Dellen/Bruch brauchen Stuetzpunkte)
    out = []
    for a, b in zip(pts[:-1], pts[1:]):
        L = math.hypot(b[0] - a[0], b[1] - a[1]); n = max(1, int(L / 0.08))
        out += [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for t in np.linspace(0, 1, n + 1)[:-1]]
    return out + [pts[-1]]


def baue_prell(var, zust, out):
    nm = "ls_block_prellbock_zapfinsel_%s_2x1%s" % (var, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(nm.encode()))
    m = mats_allg(zust); M = Mesh(); verw = zust != "heil"
    kante = streifen_textur(var, zust)
    U = umriss(var); n = len(U)
    s_ = [0.0]
    for a, b in zip(U[:-1], U[1:]): s_.append(s_[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    nrm2 = []
    for i in range(n):
        a = U[max(0, i - 1)]; b = U[min(n - 1, i + 1)]; t = np.array([b[0] - a[0], b[1] - a[1]]); t /= np.linalg.norm(t)
        nrm2.append(np.array([t[1], -t[0]]))                                          # nach aussen (Umlauf im Uhrzeigersinn in xz)
    # Bruch an der Nase (beschaedigt kleiner Ausbruch, zerstoert grosser): Einzug + Absenkung der Oberkante
    tip = int(np.argmax([p[0] for p in U])); bruch = {"beschaedigt": (0.035, 0.03, 4), "zerstoert": (0.11, 0.08, 7)}.get(zust)
    def kerbe(i):
        if not bruch: return 0.0, 0.0
        di = abs(i - (tip + 2)); f = max(0.0, 1 - di / bruch[2]); f = f * (0.7 + 0.3 * math.sin(i * 2.3))
        return bruch[0] * f, bruch[1] * f
    prof = [(0.0, 0.0, 0.0), (HS - 0.02, 0.0, 0.0), (HS, 0.018, 0.0)]                 # (y, Einzug, Anteil Bruch)
    P, UV = [], []
    for (y, ein, _) in prof:
        row, uvr = [], []
        for i, (x, z) in enumerate(U):
            ke, ks = kerbe(i); yy = y; e = ein
            if y > 0.01: yy = y - ks * (y / HS); e = ein + ke * (y / HS) ** 1.5
            q = np.array([x, 0, z]) - np.array([nrm2[i][0], 0, nrm2[i][1]]) * e; q[1] = yy
            row.append(q); uvr.append((s_[i] / 1.0, (HS - y) / 0.25 + 0.0))
        P.append(row[::1]); UV.append(uvr)
    M.gitter(kante, P[::-1], UV[::-1])                                                # Zeilen von oben nach unten -> Normalen nach aussen
    top = [P[-1][i] for i in range(n)]
    for i in range(1, n - 1):
        M.tri(m["beton"], top[0], top[i], top[i + 1], hint=np.array([0, 1.0, 0]))
    M.quad(m["beton"], (-1.0, 0, -0.45), (-1.0, 0, 0.45), (-1.0, HS, 0.45), (-1.0, HS, -0.45), hint=np.array([-1.0, 0, 0]))
    M.cols.append(("box", (-1.0, 1.0, 0.0, HS, -0.45, 0.45)))
    # Rammschutz
    if var != "flach":
        tint = GELB if var != "rund_rotweiss" else ROT
        lackb = PH.mat("blue_metal_plate", 2.0, name="ls_prellbock_buegel_%s%s" % ("gelb" if tint == GELB else "rot", "_alt" if verw else ""), tint=tint, ruhig=0.5,
                       n=512, metal=0.0, rough_add=0.15, rost_von="rusty_metal_02" if verw else None, rost=0.18 if zust == "verwittert" else 0.3, rost_fein=4, rost_ton=0.6)
        weiss = PH.mat("blue_metal_plate", 2.0, name="ls_prellbock_buegel_weiss%s" % ("_alt" if verw else ""), tint=WEISS, ruhig=0.6, n=256, metal=0.0, rough_add=0.1)
        th = {"heil": 0.0, "verwittert": 0.0, "beschaedigt": math.radians(7), "zerstoert": math.radians(24)}[zust]
        def bueg(x0, hz, ht, r):
            # U-Buegel quer zur Insel: Beine bei z = +-hz, oben gebogen; Verformung: um die Fusslinie nach -x gekippt (angefahren)
            pts = [(x0, HS, -hz), (x0, ht - 0.15, -hz)] + [(x0, ht - 0.15 + 0.15 * math.sin(t), -hz + 0.15 - 0.15 * math.cos(t)) for t in np.linspace(0.2, math.pi / 2, 5)]
            pts += [(x0, ht, hz - 0.15 + 0.15 * math.sin(t)) for t in []]
            pts += [(x0, ht - 0.15 + 0.15 * math.cos(t), hz - 0.15 + 0.15 * math.sin(t)) for t in np.linspace(0, math.pi / 2 - 0.2, 5)] + [(x0, ht - 0.15, hz), (x0, HS, hz)]
            Q = []
            for (x, y, z) in pts:
                hh = y - HS; ang = th * min(1.0, hh / 0.35) * (1.0 if zust != "zerstoert" else (0.6 + 0.4 * (z + hz) / (2 * hz)))
                Q.append(np.array([x - math.sin(ang) * hh, HS + math.cos(ang) * hh, z]))
            if zust == "zerstoert": Q[-1] = Q[-1] + np.array([0.0, 0.03, 0.0])           # ein Fuss aus der Verankerung gerissen
            L = 0.0
            for a, b in zip(Q[:-1], Q[1:]):
                l = np.linalg.norm(b - a); k = max(1, int(math.ceil(l / 0.1)))
                for j in range(k):                                      # Stuecke <= 0,1 m: Ringe 0,2 m rot/weiss laufen ueber die Beine
                    p0 = a + (b - a) * j / k; p1 = a + (b - a) * (j + 1) / k; mid = L + l * (j + 0.5) / k
                    mat = weiss if (var == "rund_rotweiss" and int(mid / 0.2) % 2 == 1) else lackb
                    M.tube(mat, p0, p1, r, segs=14, col=False)
                L += l
            for zz in (-hz, hz):
                ox = 0.0
                M.box(m["zink"], x0 - 0.08 + ox, x0 + 0.08 + ox, HS - (0.0 if zz < 0 or zust != "zerstoert" else -0.03), HS + 0.01 + (0.0 if zz < 0 or zust != "zerstoert" else 0.03), zz - 0.08, zz + 0.08, ch=0.002, col=False)
                for sx in (-1, 1):
                    for sz in (-1, 1):
                        M.tube(m["schraube"], (x0 + sx * 0.055, HS + 0.01, zz + sz * 0.055), (x0 + sx * 0.055, HS + 0.026, zz + sz * 0.055), 0.008, segs=6, col=False)
            lo = np.min(Q, 0); hi = np.max(Q, 0)
            M.cols.append(("box", (lo[0] - r, hi[0] + r, HS, hi[1] + r, lo[2] - r, hi[2] + r)))
        if var in ("rund_gelb", "rund_rotweiss"):
            bueg(0.55, 0.3, 0.95, 0.045)
        elif var == "doppelbuegel":
            bueg(0.45, 0.32, 0.95, 0.045); bueg(0.78, 0.22, 0.7, 0.04)
        elif var == "eckig_gelb":
            for zz in (-0.25, 0.25):
                Mp = Mesh(); lk = lack_textur("stahl_gelb", zust, 0.8, 1)
                prof_ = [(0.0, 0.07), (0.01, 0.066), (0.014, 0.06)] + [(y, 0.06) for y in np.linspace(0.03, 0.79, 12)] + [(0.795, 0.045), (0.8, 0.002)]
                dfm = None
                if zust in ("beschaedigt", "zerstoert"):
                    bg = biege(math.radians(5 if zust == "beschaedigt" else 18), (-1.0, 0.3 if zz > 0 else -0.3), yb=0.03, Lb=0.2); dfm = bg
                lathe(M, lk, [(y + HS, r_) for (y, r_) in prof_], 0.8 + HS, 20, (lambda p, zz=zz, dfm=dfm: (dfm(p - np.array([0, HS, 0])) + np.array([0, HS, 0]) if dfm else p) + np.array([0.78, 0, zz])))
                M.cols.append(("box", (0.72, 0.84, HS, HS + 0.8, zz - 0.06, zz + 0.06)))
    M.einpassen((-1.0, 0.0, -0.5), (1.0, 1.0, 0.5), rand=0.0)
    ex = dict(block_masse=[2, 1, 1], zustand=zust, variante=var, funktion="statisch", familie="prellbock_zapfinsel",
              textur_quelle="cc0:concrete+blue_metal_plate+metal_plate_02+rusty_metal_02 (eigener Warnanstrich)",
              quellen=["Poly Haven CC0: concrete, blue_metal_plate, metal_plate_02, rusty_metal_02"], anschluss="-x: Inselkante (offenes Ende)")
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=ex)


if __name__ == "__main__":
    fam = _arg(2, ["poller"])[0]; vs = _arg(3, POLLER if fam == "poller" else PRELL); zs = _arg(4, ZUSTAENDE); log = []
    os.makedirs(OUT, exist_ok=True)
    for v in vs:
        for z in zs:
            r = baue_poller(v, z, OUT) if fam == "poller" else baue_prell(v, z, OUT); log.append(r)
            print(r["name"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    json.dump(log, open(os.path.join(OUT, "p53_%s_log.json" % fam), "w"), indent=1)
