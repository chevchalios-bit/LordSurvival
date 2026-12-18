"""MUSTER Markise (gerade 2x1, Ecke 1x1, Ende 1x1) im alten Look (Master v19 Kap. 04d/13d): grauer Kasten, dunkle Wandschiene, Streifen 0,25 m
in den alten Farben. Neu: Stoff mit eigenen UVs ueber die ganze Bahn (Gewebe aus ambientCG CC0 Carpet016), Ausbleichen, Wasserraender,
Naehte und Saum, Falten im Netz, Gelenkarme mit Schulter, Ellbogen und Federzug; Risse und Fransen als Maske. Gleiche IDs und Masse.
NICHT ausgerollt, nicht im Index. Aufruf: python p61_markise_muster.py <ausgabe>"""
import io, math, os, sys
import numpy as np
from PIL import Image
import p44_vordach as W
from familie import Familie, Teil
from glbbau import Mat, Mesh, EXTERN_TEX

P = W.P
PPM = 512                       # Stoff: Pixel je Meter
LB = 0.66                       # Laenge der Bahn in UV (m)
FARBEN = np.array([(62, 57, 50), (43, 27, 24), (69, 63, 53), (58, 43, 29)], np.float32)


def stufe(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def rausch(seed, h, w, zelle_m):
    """Wertrauschen mit Zellgroesse in Metern."""
    return P._noise(seed, h, w, max(1, int(round(w / PPM / zelle_m))), max(1, int(round(h / PPM / zelle_m))))


def scan(mid, kind):
    """Carpet016 auf 0,45 m je Kachel (feines, grobes Segeltuch-Korn)."""
    n = int(0.45 * PPM)
    return np.asarray(Image.open(P.C.ROOT + mid + "/" + mid + "_1K-JPG_" + kind + ".jpg").convert("RGB").resize((n, n), Image.LANCZOS), np.float32)


def stoffmaterial(name, x0, breite, st, saat, risse=(), fransen=None):
    """Albedo/Normal/Rauheit ueber die ganze Bahn: u = (x - x0) / breite, v = t (0 Walze .. 1 Fallstab). risse: [(x, t, rx, rt)] in m / Anteil."""
    w, h = int(breite * PPM), int(LB * PPM)
    xm = x0 + (np.arange(w) + 0.5) / PPM; t = (np.arange(h) + 0.5) / h
    X, T = np.meshgrid(xm, t)
    bahn = np.floor((X + 2.0) / 0.25).astype(int)
    a = FARBEN[bahn % 4] * 1.06
    web = scan("Carpet016", "Color").mean(2); web = (web - web.mean()) / web.std()
    kn = scan("Carpet016", "NormalGL")
    kachel = lambda q: np.tile(q, (h // q.shape[0] + 1, w // q.shape[1] + 1) + (1,) * (q.ndim - 2))[:h, :w]
    web = kachel(web); kn = kachel(kn)
    fein = rausch(saat + 1, h, w, 0.006) - 0.5; mittel = rausch(saat + 2, h, w, 0.05) - 0.5; grob = rausch(saat + 3, h, w, 0.22) - 0.5
    schuss = P._noise(saat + 4, h, w, 4, h // 3) - 0.5; kette = P._noise(saat + 5, h, w, w // 3, 4) - 0.5       # ungleiche Faeden
    a = a * (1 + np.clip(web, -2.2, 2.2) * 0.075 + schuss * 0.10 + kette * 0.08 + mittel * 0.07 + fein * 0.10)[..., None]
    # Ausbleichen: aussen (Sonne) staerker, fleckig
    bleich = np.clip(stufe(0.10, 0.95, T + grob * 0.55 + mittel * 0.2) * (0.30 + 0.17 * st), 0, 0.8)
    grau = a.mean(2)[..., None]
    a = P._misch(a, (0, 0, 0), np.zeros_like(bleich)) * (1 - bleich[..., None]) + (grau * 0.55 + a * 0.45) * 1.85 * bleich[..., None]
    # geschuetzter Streifen unter dem Kasten bleibt satt
    a *= (1 - 0.18 * (1 - stufe(0.03, 0.14, T + mittel * 0.04)))[..., None]
    # Wasserraender: dunkle Saumlinie um unregelmaessige Pfuetzen, innen leicht heller
    for k, (zelle, schwelle, kraft) in enumerate(((0.19, 0.61, 0.46), (0.09, 0.68, 0.32))):
        f = rausch(saat + 10 + k, h, w, zelle) * 0.72 + rausch(saat + 20 + k, h, w, zelle / 3.3) * 0.28 + (T - 0.6) * 0.16 + (rausch(saat + 25 + k, h, w, 0.012) - 0.5) * 0.06
        d = f - (schwelle - 0.02 * st)
        rand = np.exp(-((d - 0.008) / (0.008 + 0.022 * np.clip(mittel + 0.3, 0, 1))) ** 2) * np.clip(0.55 + grob * 1.6, 0, 1); innen = stufe(0.0, 0.02, d)
        a = a * (1 - kraft * (0.55 + 0.15 * st) * rand)[..., None]
        a = P._misch(a, (128, 114, 90), innen * (0.07 + 0.03 * st) * (k == 0))
        a = P._misch(a, (150, 134, 104), rand * kraft * 0.22)
    # Schmutz vorn und Laufspuren
    lauf = np.clip((P._noise(saat + 30, h, w, int(breite * 26), 3) - 0.62) * 3, 0, 1) * stufe(0.25, 0.9, T)
    dreck = stufe(0.78, 1.0, T + mittel * 0.18)
    a = P._misch(a, (38, 33, 24), np.clip(lauf * (0.18 + 0.08 * st) + dreck * (0.30 + 0.08 * st), 0, 0.8))
    if st:
        moos = np.clip((rausch(saat + 40, h, w, 0.07) + 0.6 * rausch(saat + 41, h, w, 0.012) - (1.16 - 0.06 * st)) * 5, 0, 1) * stufe(0.35, 0.8, T)
        a = P._misch(a, (38, 44, 24), moos * 0.75)
        stock = np.clip((rausch(saat + 42, h, w, 0.011) - (0.87 - 0.022 * st)) * 14, 0, 1) * stufe(0.45, 0.62, rausch(saat + 43, h, w, 0.16))
        a = P._misch(a, (20, 20, 16), stock * 0.6)
    # Naehte (je Bahn) und Saum mit Stichen
    dx = np.abs(((X + 2.0 + 0.125) % 0.25) - 0.125)                       # Abstand zur Bahngrenze in m
    naht = 1 - stufe(0.006, 0.009, dx)
    vm = T * LB
    stich = ((np.abs(dx - 0.005) < 0.0016) & ((vm / 0.011) % 1 < 0.62)).astype(np.float32)
    saum = np.maximum(1 - stufe(0.024, 0.028, (1 - T) * LB), 1 - stufe(0.014, 0.018, vm))
    xs = X - x0; seite = 1 - stufe(0.014, 0.018, np.minimum(xs, breite - xs))
    saum = np.maximum(saum, seite)
    saumstich = (((np.abs((1 - T) * LB - 0.02) < 0.0016) | (np.abs(np.minimum(xs, breite - xs) - 0.011) < 0.0016)) & (((X + T * LB) / 0.011) % 1 < 0.62)).astype(np.float32)
    a *= (1 - 0.20 * naht - 0.14 * saum)[..., None]
    a = P._misch(a, (132, 122, 102), np.clip(stich + saumstich, 0, 1) * 0.55)
    # Maske: Risse (gezackt, mit Fransen) und ausgefranste Kante
    alpha = np.ones((h, w), np.float32)
    zack = (rausch(saat + 50, h, w, 0.045) - 0.5) * 1.1 + (rausch(saat + 51, h, w, 0.014) - 0.5) * 0.55 + (rausch(saat + 54, h, w, 0.006) - 0.5) * 0.3
    faden_h = P._noise(saat + 52, h, w, 6, h // 3); faden_v = P._noise(saat + 53, h, w, w // 3, 6)   # einzelne Faeden bleiben stehen
    for x_, t_, rx, rt in risse:
        d = np.hypot((X - x_) / rx, (T - t_) / rt) + zack
        loch = d < 1.0
        faden = loch & (d > 0.68) & (((faden_h > 0.84) | (faden_v > 0.86)))
        alpha[loch & ~faden] = 0
        kante = np.exp(-((d - 1.06) / 0.09) ** 2)
        a = P._misch(a, (146, 134, 112), kante * 0.45)
        a = P._misch(a, (140, 128, 106), faden.astype(np.float32) * 0.6)
    if fransen is not None:                                              # ab Anteil 'fransen' nach unten aufgeloest (Fetzen)
        k = T + (rausch(saat + 60, h, w, 0.035) - 0.5) * 0.34
        weg = (k > fransen) & ~((faden_v > 0.66) & (k < fransen + 0.16))
        alpha[weg] = 0
        a = P._misch(a, (140, 128, 106), np.exp(-((k - fransen) / 0.04) ** 2) * 0.4)
    hoehe = np.clip(web, -2, 2) * 0.35 + naht * 1.6 + saum * 1.1 - stich * 0.8 + mittel * 2.2 + grob * 1.5
    nrm = P._normal(hoehe, 0.45) + (kn - np.array([127.5, 127.5, 255])) * np.array([0.6, 0.6, 0])
    ro = np.clip(236 + 14 * fein - 25 * (st == 0) * stufe(0.3, 0.9, T), 0, 255)
    orm = np.dstack([np.full((h, w), 255), ro, np.zeros((h, w))])
    b = io.BytesIO()
    Image.fromarray(np.dstack([np.clip(a, 0, 255), alpha * 255]).astype(np.uint8), "RGBA").save(b, "PNG", optimize=True)
    masked = alpha.min() < 0.5
    alb = b.getvalue() if masked else P._jpg(a, 86)
    m = Mat(name, name, custom=(alb, P._jpg(nrm, 76, (w, h)), P._jpg(orm, 70, (w // 2, h // 2))), metal=1.0, rough=1.0, double=True,
            alpha="mask" if masked else None)
    return m


_L = {}


def lack(zust):
    """Grauer Kasten wie alt (68,70,71), glatt pulverbeschichtet statt gekoernt; Laeufer, Abplatzer mit Rost ab verwittert."""
    if zust in _L: return _L[zust]
    st = W.ZNR[zust]; n = 512
    r = lambda s, fx, fy: P._noise(6100 + s, n, n, fx, fy)
    a = np.array([68, 70, 71], np.float32) * (1 + (r(1, 256, 256) - 0.5) * 0.05 + (r(2, 6, 6) - 0.5) * 0.12)[..., None]
    lauf = np.clip((r(3, 80, 3) - 0.60) * 3, 0, 1)
    a = P._misch(a, (108, 100, 84), lauf * (0.14 + 0.07 * st))
    chip = np.clip((r(4, 40, 40) + 0.5 * r(5, 150, 150) - (1.27 - 0.09 * st)) * 9, 0, 1)
    a = P._misch(a, (112, 66, 36) if st else (140, 142, 144), chip * 0.85)
    ro = 118 + 40 * lauf + 90 * chip + 18 * st
    nrm = P._normal(r(1, 256, 256) * 0.25 - chip, 0.7)
    orm = np.dstack([np.full((n, n), 255.0), np.clip(ro, 0, 250), np.zeros((n, n))])
    _L[zust] = Mat("ls_markise_lack_%s" % zust, "ls_markise_lack", custom=(P._jpg(a, 84), P._jpg(nrm, 72), P._jpg(orm, 72, (256, 256))), metal=1.0, rough=1.0)
    return _L[zust]


def balken(R, m, a, b, breit, hoch):
    """Flachprofil mit Fasen zwischen zwei Punkten."""
    a, b = np.array(a, float), np.array(b, float); d = (b - a) / np.linalg.norm(b - a)
    s = np.cross(d, (0, 1, 0)); s /= np.linalg.norm(s); u = np.cross(s, d); c = min(breit, hoch) * 0.28
    q = [(-breit / 2 + c, -hoch / 2), (breit / 2 - c, -hoch / 2), (breit / 2, -hoch / 2 + c), (breit / 2, hoch / 2 - c),
         (breit / 2 - c, hoch / 2), (-breit / 2 + c, hoch / 2), (-breit / 2, hoch / 2 - c), (-breit / 2, -hoch / 2 + c)]
    L = float(np.linalg.norm(b - a)); um = 0.0
    for i in range(8):
        p, p2 = q[i], q[(i + 1) % 8]; l = math.dist(p, p2)
        v = [a + s * p[0] + u * p[1], b + s * p[0] + u * p[1], b + s * p2[0] + u * p2[1], a + s * p2[0] + u * p2[1]]
        uv = [(0, um), (L, um), (L, um + l), (0, um + l)]; hint = s * (p[0] + p2[0]) + u * (p[1] + p2[1])
        for t in ((0, 1, 2), (0, 2, 3)): R.tri(m, *[v[k] for k in t], hint=hint, uvs=[uv[k] for k in t])
        um += l
    for p, sg in ((a, -1), (b, 1)):
        for i in range(1, 7):
            R.tri(m, *[p + s * q[k][0] + u * q[k][1] for k in (0, i, i + 1)], hint=d * sg)


def gelenk(R, alu, stahl, p, r=0.030):
    """Gelenkscheiben mit Sechskantbolzen, Achse senkrecht."""
    p = np.array(p, float)
    for y in (-0.021, 0.021): W.rohr(R, alu, p + (0, y - 0.007, 0), p + (0, y + 0.007, 0), r, 12)
    W.rohr(R, stahl, p - (0, 0.036, 0), p + (0, 0.036, 0), 0.008, 6)
    for y in (-0.036, 0.030): W.rohr(R, stahl, p + (0, y, 0), p + (0, y + 0.007, 0), 0.013, 6)


def arm(R, alu, stahl, dicht, s, e, b, bruch=False):
    """Gelenkarm: Schulter s (am Kasten), Ellbogen e (seitlich ausgestellt), Fallstab b. bruch: Unterarm haengt lose."""
    s, e, b = (np.array(v, float) for v in (s, e, b))
    W.quader(R, stahl, s[0] - 0.032, s[0] + 0.032, s[1] - 0.030, s[1] + 0.030, s[2] - 0.055, s[2] - 0.012, 0.008)    # Schulterlager
    for y in (-0.024, 0.016): W.quader(R, stahl, s[0] - 0.022, s[0] + 0.022, s[1] + y, s[1] + y + 0.009, s[2] - 0.02, s[2] + 0.018, 0.002)
    gelenk(R, alu, stahl, s, 0.022)
    balken(R, alu, s, e, 0.030, 0.040); gelenk(R, alu, stahl, e)
    d = (e - s) / np.linalg.norm(e - s); q = np.cross(d, (0, 1, 0)); q /= np.linalg.norm(q)                        # Federzug innen neben dem Oberarm
    W.rohr(R, dicht, s + d * 0.035 + q * 0.026, e - d * 0.045 + q * 0.026, 0.0045, 6)
    for k in (0.035, -0.045):
        p = (s if k > 0 else e) + d * k
        W.rohr(R, stahl, p, p + q * 0.03, 0.006, 6)
    if bruch:
        b = e + np.array([0.03, -0.20, 0.07])
        balken(R, alu, e, b, 0.026, 0.034); return
    balken(R, alu, e, b, 0.026, 0.034); gelenk(R, alu, stahl, b, 0.020)


def flaeche(R, m, punkt, nu, nv, uv):
    """Netz aus punkt(u, v) mit uv(u, v) in Texturanteilen; u, v in 0..1."""
    for i in range(nu):
        for j in range(nv):
            q = [(i / nu, j / nv), ((i + 1) / nu, j / nv), ((i + 1) / nu, (j + 1) / nv), (i / nu, (j + 1) / nv)]
            for t in ((0, 1, 2), (0, 2, 3)):
                R.tri(m, *[punkt(*q[k]) for k in t], hint=(0, 1, 0.5), uvs=[uv(*q[k]) for k in t])


def tuch(R, m, x0, x1, st, sack, saat):
    """Stoffbahn Walze -> Fallstab: Durchhang je Bahn, Zugfalten zu den Armen, Wellen nahe der Walze und am Saum."""
    br = x1 - x0; arme = (-0.8, 0.8) if br > 1.5 else (0.0,)
    amp = 1.0 + 0.45 * st
    def pkt(u, t):
        x = x0 + br * u
        y = 0.888 - (0.888 - 0.496) * t - sack * u * t
        s = math.sin(math.pi * t)
        y -= 0.020 * s * (1 + 0.25 * st)                                            # Durchhang laengs
        y -= 0.011 * amp * math.sin(math.pi * (((x + 2.0) % 0.25) / 0.25)) * s      # je Bahn zwischen den Naehten
        for ax in arme:                                                             # zwei schraege Zugfalten je Halter
            for richtung in (-1, 1):
                d = (x - (ax + richtung * 0.30 * (1 - t))) / 0.035
                y += 0.008 * amp * math.exp(-d * d) * s
        y += 0.006 * amp * math.sin(x * 41 + saat) * math.sin(x * 17 + 1.3) * math.exp(-((t - 0.13) / 0.09) ** 2)    # Wellen an der Walze
        y += 0.0045 * amp * math.sin(x * 33 + 2.0 * saat) * stufe(0.72, 1.0, t) * (1 - stufe(0.97, 1.0, t))         # schlaffer Saum
        y += float(P._rausch3((x, t * 0.6, 0.3 + saat), 0.13)[1]) * 0.006 * amp * s
        return np.array([x, y, 0.09 + 0.53 * t])
    flaeche(R, m, pkt, int(br * 40), 18, lambda u, v: (u, v))
    return pkt


def haengend(R, m, x0, br, xa, xb, oben, z, laenge, saat, nu=6, nv=8, spitz=0.18):
    """Loser Stofflappen: haengt ab oben(x) um 'laenge' herab, wellig und verdreht; UV aus seiner Bahnstelle."""
    def pkt(u, v):
        x = xa + (xb - xa) * u * (1 - spitz * v) + 0.03 * v * math.sin(saat)
        y = max(0.03, oben(x) - laenge * v * (1 - 0.35 * spitz * u))
        zz = z + 0.055 * math.sin(v * 3.4 + saat) * v + 0.028 * math.sin(u * 7 + saat * 2) * v + 0.03 * v
        return np.array([x, y, max(0.02, zz)])
    flaeche(R, m, pkt, nu, nv, lambda u, v: ((xa + (xb - xa) * u - x0) / br, v))


def baue(k, form):
    st = W.ZNR[k.zust]; R = Mesh(); rng = np.random.default_rng(6100 + st + {"gerade": 0, "ecke": 10, "ende": 20}[form])
    alu, stahl, plast, dicht = (W.mat(a, k.zust) for a in ("alu", "stahl", "kunststoff", "dichtung"))
    kast = lack(k.zust)
    hw = k.w / 2.0
    sx0, sx1 = (-hw, hw) if form != "gerade" else (-1.0, 1.0); br = sx1 - sx0
    saat = 7100 + 100 * ("gerade", "ecke", "ende").index(form)
    halter = (-0.8, 0.8) if form == "gerade" else (0.0,)
    for x in halter:                                                                # Wandteile wie p44
        if form != "ende":
            W.quader(R, stahl, x - 0.05, x + 0.05, 0.72, 0.94, -0.02, 0.03, 0.006)
            for y in (0.735, 0.925 if form == "ecke" else 0.73): W.schraube(R, x, y, 0.03, st)
        if form != "ecke":
            W.quader(R, stahl, x - 0.06, x + 0.06, 0.80, 0.92, -0.02, 0.162, 0.008)
            for y in (0.828, 0.892): W.schraube(R, x, y, 0.162 if form == "gerade" else 0.16, st, 0.009)
    if form == "gerade": W.quader(R, alu, -1.02, 1.02, 0.94, 0.98, -0.03, 0.02, 0.004)
    if form == "ecke":
        W.quader(R, alu, -0.5, 0.5, 0.94, 0.98, -0.02, 0.06, 0.005)
        W.quader(R, stahl, -0.02, 0.02, 0.83, 0.90, 0.02, 0.09, 0.006)

    def kasten():
        prof = [(-0.02, 0.755), (0.0, 0.74), (0.12, 0.74), (0.140, 0.746), (0.152, 0.757), (0.16, 0.775), (0.16, 0.905), (0.152, 0.919),
                (0.140, 0.930), (0.12, 0.94), (-0.02, 0.94)]
        W.strang(R, kast, -1.0, 1.0, prof)
        for a, b in ((-1.02, -1.0), (1.0, 1.02)): W.strang(R, plast, a, b, prof)
        for x in (-1.0, 1.0): W.quader(R, alu, x - 0.003, x + 0.003, 0.745, 0.935, -0.02, 0.163, 0.002)
        W.quader(R, alu, -1.0, 1.0, 0.902, 0.910, 0.156, 0.164, 0.002)
        W.quader(R, dicht, -0.99, 0.99, 0.752, 0.760, 0.150, 0.158, 0.001)            # Austrittsschlitz
        for x in (-0.8, 0.8):
            W.quader(R, alu, x - 0.05, x + 0.05, 0.800, 0.888, 0.155, 0.166, 0.003)
            for dx in (-0.03, 0.03): W.schraube(R, x + dx, 0.844, 0.166, st, 0.007)

    if form == "gerade": kasten()
    else: W.walze(R, alu, plast, -0.5, 0.5)

    if st < 3:
        sack = 0.0 if st < 2 else (0.09 if form == "gerade" else 0.06)
        risse = []
        if st == 2:
            risse = [(0.33, 0.55, 0.13, 0.20), (0.47, 0.72, 0.05, 0.22), (-0.62, 1.0, 0.09, 0.26)] if form == "gerade" else \
                    [(0.12, 0.55, 0.11, 0.20), (0.22, 0.74, 0.04, 0.20), (-0.28, 1.0, 0.08, 0.25)]
        sm = stoffmaterial("ls_markise_stoff_%s_%s" % (form, k.zust), sx0, br, st, saat, risse)
        pkt = tuch(R, sm, sx0, sx1, st, sack, saat % 7)
        if st == 2:                                                                 # Lappen haengt aus dem Riss
            a, b = risse[0][0] - 0.08, risse[0][0] + 0.07
            u = (risse[0][0] - sx0) / br
            oben = pkt(u, 0.66)[1]
            haengend(R, sm, sx0, br, a, b, lambda x: oben, pkt(u, 0.66)[2], 0.22, 2.2, 5, 6, spitz=0.85)
        fy = lambda x: 0.474 - sack * (x - sx0) / br
        W.rohr(R, alu, (sx0 + 0.012, fy(sx0), 0.622), (sx1 - 0.012, fy(sx1), 0.622), 0.024, 14)
        for x, d in ((sx0, 1), (sx1, -1)): W.rohr(R, plast, (x, fy(x), 0.622), (x + 0.018 * d, fy(x), 0.622), 0.0245, 14)
        if form == "gerade":
            for x in (-0.8, 0.8):
                arm(R, alu, stahl, dicht, (x, 0.748, 0.10), (x - math.copysign(0.24, x), (0.748 + fy(x)) / 2 - 0.02, 0.33), (x, fy(x) - 0.012, 0.595))
        elif form == "ecke":
            arm(R, alu, stahl, dicht, (0.0, 0.745, 0.07), (-0.34, 0.60 - sack / 3, 0.27), (-0.455, fy(-0.455) - 0.012, 0.595))
        else:
            W.quader(R, plast, -0.52, 0.52, 0.42 - sack, 0.52, 0.600, 0.660, 0.014) if not sack else None
            if not sack:
                W.quader(R, alu, -0.50, 0.50, 0.466, 0.474, 0.657, 0.662, 0.002)
                for x in (-0.46, 0.46): W.schraube(R, x, 0.47, 0.66, st, 0.008)
            arm(R, alu, stahl, dicht, (0.0, 0.785, 0.12), (0.22, 0.60 - sack / 4, 0.31), (0.0, fy(0.0) - 0.012, 0.595))
        if st:
            W.laub(R, rng, sx0 + 0.1, sx1 - 0.1, 3 * st, 0.56, 0.60, 0.508 - sack / 2)
        cols = [("box", (-1.02, 1.02, 0.74, 0.98, -0.02, 0.17) if form == "gerade" else (-hw, hw, 0.74, 0.98, -0.02, 0.17)),
                ("box", (sx0, sx1, 0.44, 0.74, 0.17, 0.64))]
    else:
        sm = stoffmaterial("ls_markise_fetzen_%s" % form, sx0, br, 3, saat, fransen=0.80)
        oben = lambda x: 0.852
        x = sx0 + 0.02; n = 0
        while x < sx1 - 0.08:                                                       # Fetzen von der Walze, verschieden lang und breit
            b = min(sx1 - 0.02, x + rng.uniform(0.10, 0.26))
            lang = rng.uniform(0.14, 0.62) if rng.random() > 0.2 else rng.uniform(0.05, 0.12)
            haengend(R, sm, sx0, br, x, b, oben, 0.11 + 0.02 * (n % 3), lang, rng.uniform(0, 6.3))
            x = b + rng.uniform(0.0, 0.10); n += 1
        # Fallstab haengt an einem Arm schraeg, ein grosses Stoffstueck noch daran
        halt = {"gerade": -0.8, "ecke": -0.40, "ende": -0.30}[form]
        p0 = np.array([sx0 + 0.02, 0.42, 0.52]); p1 = np.array([0.30 if form == "gerade" else 0.40, 0.20, 0.58])      # v2: rechtes Ende haengt an einem Stoffband (nichts schwebt)
        W.rohr(R, alu, p0, p1, 0.024, 12)
        for p in (p0, p1): W.rohr(R, plast, p, p + (p1 - p0) / np.linalg.norm(p1 - p0) * 0.018, 0.027, 12)
        lx0, lx1 = sx0 + 0.04, sx0 + br * 0.36
        def lappen(u, v):
            oben_p = np.array([lx0 + (lx1 - lx0) * u, 0.858 - 0.16 * u * u, 0.11])
            unten = p0 + (p1 - p0) * (0.02 + 0.52 * u)
            q = oben_p + (unten - oben_p) * v
            q[1] -= 0.06 * math.sin(math.pi * v) * (0.5 + u); q[2] += 0.03 * math.sin(math.pi * v) + 0.015 * math.sin(u * 14 + v * 5) * v
            q[1] = max(q[1], 0.03); return q
        flaeche(R, sm, lappen, 16, 10, lambda u, v: ((lx0 - sx0 + (lx1 - lx0) * u) / br, v * 0.86))
        bx = p1[0] - 0.03; bb = 0.085                                              # Stoffband von der Walze zum rechten Ende des Fallstabs
        def band(u, v):
            top = np.array([bx - bb / 2 + bb * u, 0.858, 0.11]); bot = np.array([bx - bb / 2 + bb * u + 0.02 * math.sin(v * 3), p1[1] + 0.03, p1[2] - 0.01])
            q = top + (bot - top) * v; q[2] += 0.05 * math.sin(math.pi * v) + 0.012 * math.sin(u * 9 + v * 6); q[1] -= 0.03 * math.sin(math.pi * v); return q
        flaeche(R, sm, band, 4, 12, lambda u, v: ((bx - sx0 - bb / 2 + bb * u) / br, v * 0.86))
        if form == "gerade":
            arm(R, alu, stahl, dicht, (-0.8, 0.748, 0.10), (-0.56, 0.54, 0.30), tuple(p0 + (p1 - p0) * ((-0.8 - p0[0]) / (p1[0] - p0[0]))))
            arm(R, alu, stahl, dicht, (0.8, 0.748, 0.10), (0.60, 0.52, 0.28), (0.8, 0.3, 0.5), bruch=True)
        else:
            s = {"ecke": (0.0, 0.745, 0.07), "ende": (0.0, 0.785, 0.12)}[form]
            arm(R, alu, stahl, dicht, s, (halt - 0.05, 0.52, 0.30), tuple(p0 + (p1 - p0) * 0.18))
        pass                                                                       # v2: kein Laub am Zellenboden (schwebte in der Luft)
        cols = [("box", (-hw, hw, 0.70, 0.98, -0.02, 0.17))]
    for d in R.prims.values():                                                      # in der Zelle: nichts unter y 0, nichts breiter als das Original
        d["P"] = [np.array([min(max(p[0], -max(hw, 1.02 if form == "gerade" else 0.52)), max(hw, 1.02 if form == "gerade" else 0.52)), max(p[1], 0.002), p[2]]) for p in d["P"]]
    R.cols = cols
    return Teil(R)


LISTE = {"ls_block_markise_gerade_2x1": ("2x1", "gerade"), "ls_block_markise_ecke_1x1": ("1x1", "ecke"), "ls_block_markise_ende_1x1": ("1x1", "ende")}


class Teile(Familie):
    def id(self, variante, groesse, lage, zust):
        return variante + ("" if zust == "heil" else "_" + zust)

    def auftraege(self, *a, **k):
        return [(v, g, None, z) for v, (g, _) in LISTE.items() for z in self.zustaende]


F = Teile("ls_block_markise", varianten=list(LISTE), lagen=(), tiefe=0.70, quellen=["ambientCG CC0: Carpet016, Metal063"])


@F.bauen
def bauen(k):
    return baue(k, LISTE[k.variante][1])


if __name__ == "__main__":
    EXTERN_TEX["dir"] = os.path.join(os.path.abspath(sys.argv[1]), "tex")
    os.makedirs(EXTERN_TEX["dir"], exist_ok=True)
    sys.exit(F.main())
