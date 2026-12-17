"""P53 MUSTER Massivtreppe Beton (Master v19 Kap. 04d, MASSSTAB Treppe: 1 Block hoch auf 1 Block Laenge, 3-6 Stufen). Nicht im Spielindex.
5 Stufen 20/20 je Block. Block 1 x 1 x 1 m, Ursprung unten Mitte, unten an der Front +Z, oben an -Z. Formen:
  lauf  = schraege Untersicht wie die Formvorlage (cc_zero, nur Form angesehen): 20 cm flach, dann 45 Grad
  sockel = bis zum Boden massiv (unterster Block, keine offene Unterseite)
  kante = lauf mit Rutschkante (Metallprofil je Stufe)
Geometrie eigen, Texturen Poly Haven concrete_wall_006 (CC0) ueber p52, Abrieb und Alterung selbst gerechnet.
Aufruf: python p53_treppe_muster.py <ausgabeordner>"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw
ARG = sys.argv[1:]                      # vor dem Import merken: p52 kuerzt argv
import p52_sturz_muster as S
import glbbau
from glbbau import Mesh, write_glb


N, ST = 5, 0.2                          # Stufen je Block, Steigung = Auftritt
ZUST = ("heil", "verwittert", "beschaedigt")
FORMEN = ("lauf", "sockel", "kante")
TH = 205                                # Texel je Stufenflaeche (0,2 m)


def bild_stufen(zust):
    """Atlas 1024 x (5 x Auftritt + 5 x Setzstufe). Zeile 0 eines Auftritts = vordere Kante."""
    alb = S.scan("beton", 1024, 10 * TH, 120, 640) * 0.94
    hoehe = alb.mean(2) / 255.0 * 0.6
    r = S.rng_("treppe", zust)
    stark = {"heil": 0.45, "verwittert": 1.0, "beschaedigt": 0.85}[zust]
    yy, xx = np.mgrid[0:TH, 0:1024].astype(np.float32)
    for i in range(N):
        t = alb[i * TH:(i + 1) * TH]                                   # Auftritt
        lauf = np.exp(-((xx - 512 - 40 * math.sin(i * 1.7)) / 250.0) ** 2) * (1 - yy / TH * 0.6)
        t = S.mix(t, (176, 170, 160), lauf * (0.30 + 0.25 * S.rauschen(TH, 1024, 30, "ab", i, zust)))      # abgetretene, glattere Gehspur
        t = S.mix(t, (205, 198, 184), np.clip(1 - yy / 11, 0, 1) * (0.12 + 0.35 * lauf))                   # blanke Kante
        ecke = np.clip((yy - TH * 0.55) / (TH * 0.45), 0, 1) + np.clip(1 - np.minimum(xx, 1023 - xx) / 90, 0, 1)
        t = S.mix(t, S.SCHMUTZ, np.clip(ecke * (0.5 + S.rauschen(TH, 1024, 22, "sm", i, zust)) - 0.15, 0, 1) * (0.4 + 0.5 * stark) * (1 - 0.6 * lauf))
        for _ in range(int(26 * stark)):                               # Flecken
            x, y, s = r.uniform(0, 1024), r.uniform(10, TH - 10), r.uniform(3, 12)
            t = S.mix(t, (64, 58, 48), np.clip(1 - np.hypot(xx - x, yy - y) / s, 0, 1) * 0.5)
        if zust != "heil":
            moos = np.clip((S.rauschen(TH, 1024, 24, "mo", i, zust) - 0.55) * 4, 0, 1) * np.clip(ecke - 0.35, 0, 1)
            t = S.mix(t, S.MOOS, moos * (0.6 + 0.6 * S.rauschen(TH, 1024, 3, "mok", i)))
        alb[i * TH:(i + 1) * TH] = t
        v = alb[(N + i) * TH:(N + i + 1) * TH]                         # Setzstufe (Zeile 0 = oben)
        v = S.mix(v, (190, 184, 170), np.clip(1 - yy / 10, 0, 1) * 0.4)
        v = S.mix(v, S.SCHMUTZ, np.clip((yy - TH * 0.7) / (TH * 0.3), 0, 1) * 0.55 * stark + np.clip(S.rauschen(TH, 1024, 60, "sv", i, zust) - 0.5, 0, 1) * stark)
        for k in range(int(3 + 6 * stark)):                            # Stiefelspuren und Laeufer
            v = S.laeufer(v, r.uniform(0, 1024), r.uniform(0, 30), r.uniform(4, 14), r.uniform(50, 190), (60, 54, 44), 0.25 + 0.3 * stark, "l", i, k, zust)
        alb[(N + i) * TH:(N + i + 1) * TH] = v
    im = Image.new("L", (1024, 10 * TH), 0); d = ImageDraw.Draw(im)
    for i in (1, 2, 3, 4, 0)[:{"heil": 0, "verwittert": 2, "beschaedigt": 5}[zust]]:
        S.riss(d, r, r.uniform(150, 850), i * TH + 2, r.uniform(-14, 14), 22, 7, 2)
        S.riss(d, r, r.uniform(150, 850), (N + i) * TH + 4, r.uniform(-10, 10), 22, 6, 2)
    rm = np.asarray(im, np.float32) / 255.0
    alb = S.mix(alb, (36, 32, 28), rm * 0.85); hoehe -= rm * 2.0
    rauh = np.full(hoehe.shape, 0.9, np.float32)
    for i in range(N):
        rauh[i * TH:(i + 1) * TH] -= np.exp(-((xx - 512) / 260.0) ** 2) * 0.18
    return S.material("ls_treppe_beton_stufen_" + zust, alb, hoehe, rauh)


def bild_seite(zust):
    """Flanken, Ruecken und Untersicht: 1 x 1 m."""
    a = S.scan("beton", 1024, 1024, 1300, 200) * 0.9
    stark = {"heil": 0.4, "verwittert": 1.0, "beschaedigt": 0.8}[zust]
    yy = np.mgrid[0:1024, 0:1024][0].astype(np.float32)
    a = S.mix(a, S.SCHMUTZ, np.clip((yy - 800) / 224, 0, 1) * 0.6 + np.clip(S.rauschen(1024, 1024, 120, "se", zust) - 0.45, 0, 1) * 1.3 * stark)
    r = S.rng_("seite", zust)
    for i in range(int(8 * stark) + 3):
        a = S.laeufer(a, r.uniform(0, 1024), r.uniform(0, 500), r.uniform(6, 18), r.uniform(150, 450), S.SCHMUTZ, 0.3 + 0.3 * stark, "sl", i, zust)
    if zust != "heil":
        a = S.mix(a, S.SALZ, np.clip((S.rauschen(1024, 1024, 40, "sz", zust) - 0.66) * 4, 0, 1) * S.rauschen(1024, 1024, 3, "szk") * 0.9)
    for z in range(0, 1024, 205):                                      # Schalbrettabdruecke
        a[z:z + 3] *= 0.82
    return S.material("ls_treppe_beton_seite_" + zust, a, a.mean(2) / 255.0, 0.92)


def metall(zust):
    """Rutschkante: stumpfes Aluminium, verwittert mit Schmutz und wenig Rost."""
    a = np.ones((128, 512, 3), np.float32) * np.array((138, 138, 134), np.float32)
    k = S.rauschen(128, 512, 3, "al"); a *= (0.85 + 0.3 * k)[..., None]
    a = S.mix(a, S.SCHMUTZ, np.clip((S.rauschen(128, 512, 26, "als", zust) - 0.45) * 3, 0, 1) * (0.5 if zust == "heil" else 0.85))
    if zust != "heil":
        a = S.mix(a, S.ROST, np.clip((S.rauschen(128, 512, 14, "alr", zust) - 0.66) * 4, 0, 1) * 0.6)
    return S.material("ls_treppe_kante_alu_" + zust, a, k * 1.5, 0.55, 0.6)


def brueche(zust):
    """Ausgebrochene Stufenkanten: (Stufe, Mitte x, halbe Breite, Tiefe)."""
    return {"heil": [(1, -0.44, 0.035, 0.018)],
            "verwittert": [(1, -0.42, 0.07, 0.028), (3, 0.40, 0.05, 0.022), (0, 0.18, 0.035, 0.015)],
            "beschaedigt": [(1, 0.20, 0.24, 0.095), (3, -0.30, 0.13, 0.065), (0, -0.40, 0.08, 0.04), (4, 0.42, 0.07, 0.035)]}[zust]


def treppe(form, zust):
    m = Mesh(); ST_M = bild_stufen(zust); SE = bild_seite(zust); BR = S.beton_bruch()
    r = S.rng_("tr", form, zust)
    xs = list(np.linspace(-0.5, 0.5, 13))
    for _, cx, hb, _t in brueche(zust):
        xs += [cx + hb * f for f in (-1, -0.6, -0.2, 0.25, 0.65, 1)]
    xs = sorted(set(round(float(x), 4) for x in xs if -0.5 <= x <= 0.5))
    # je Stufe und Spalte: Fase der Vorderkante (Abrieb in der Mitte groesser) und Bruch
    kante = {}
    for i in range(N):
        for x in xs:
            c = 0.009 + 0.012 * math.exp(-(x / 0.24) ** 2) * (0.7 + 0.6 * r.random()) + r.uniform(0, 0.004)
            tief = 0.0
            for s, cx, hb, t in brueche(zust):
                d = 1 - abs(x - cx) / hb
                if s == i and d > 0:
                    tief = max(tief, t * min(1.0, d * 1.8) * r.uniform(0.65, 1.25))
            kante[(i, x)] = (c, tief)
    u = lambda x: x + 0.5
    q = lambda p: (p[0] * 2.4, (p[1] - p[2]) * 1.7)      # entlang der Schraege, nicht y+z (dort konstant: Streifen)
    for i in range(N):
        y0, y1, zv, zh = i * ST, (i + 1) * ST, 0.5 - i * ST, 0.5 - (i + 1) * ST
        vr = lambda y: ((N + i) * TH + (y1 - y) / ST * TH) / (10 * TH)
        vt = lambda z: (i * TH + (zv - z) / ST * TH) / (10 * TH)
        for a, b in zip(xs[:-1], xs[1:]):
            prof = []
            for x in (a, b):
                c, t = kante[(i, x)]
                d = max(c, t)
                # Punkte: Setzstufe oben, Kantenmitte, Auftritt vorn
                mitte = (x, y1 - d * (0.62 if t else 0.3), zv - d * (0.62 if t else 0.3))
                prof.append([(x, y0, zv), (x, y1 - d * (1.15 if t else 1.0), zv), mitte, (x, y1, zv - d * (1.25 if t else 1.0)), (x, y1, zh)])
            pa, pb = prof
            offen = kante[(i, a)][1] > 0 or kante[(i, b)][1] > 0
            S.platte(m, ST_M, [pa[0], pb[0], pb[1], pa[1]], [(u(a), vr(y0)), (u(b), vr(y0)), (u(b), vr(pb[1][1])), (u(a), vr(pa[1][1]))], (0, 0, 1))
            for k in (1, 2):
                v = [pa[k], pb[k], pb[k + 1], pa[k + 1]]
                if offen:
                    S.platte(m, BR, v, [q(p) for p in v], (0, 1, 1))
                else:
                    S.platte(m, ST_M, v, [(u(p[0]), vt(min(p[2] + 0.004, zv))) for p in v], (0, 1, 1))
            S.platte(m, ST_M, [pa[3], pb[3], pb[4], pa[4]], [(u(a), vt(pa[3][2])), (u(b), vt(pb[3][2])), (u(b), vt(zh)), (u(a), vt(zh))], (0, 1, 0))
        # Flanken: Stufenkoerper bis zur Untersicht
        ub = (lambda z: 0.0) if form == "sockel" else (lambda z: max(0.0, 0.5 - z - ST))
        for x, h_ in ((-0.5, -1), (0.5, 1)):
            c, t = kante[(i, x)]; d = max(c, t)
            pts = [(x, ub(zv), zv), (x, y1 - d, zv), (x, y1, zv - d), (x, y1, zh), (x, ub(zh), zh)]
            uvs = [((p[2] + 0.5), 1 - p[1]) for p in pts]
            for k in range(1, len(pts) - 1):
                m.tri(SE, pts[0], pts[k], pts[k + 1], hint=(h_, 0, 0), uvs=[uvs[0], uvs[k], uvs[k + 1]])
    # Ruecken und Untersicht
    hinten = 0.0 if form == "sockel" else 1.0 - ST
    S.platte(m, SE, [(-0.5, hinten, -0.5), (0.5, hinten, -0.5), (0.5, 1.0, -0.5), (-0.5, 1.0, -0.5)], [(0, 1 - hinten), (1, 1 - hinten), (1, 0), (0, 0)], (0, 0, -1))
    if form == "sockel":
        S.platte(m, SE, [(-0.5, 0, 0.5), (0.5, 0, 0.5), (0.5, 0, -0.5), (-0.5, 0, -0.5)], [(0, 0), (1, 0), (1, 1), (0, 1)], (0, -1, 0))
    else:
        S.platte(m, SE, [(-0.5, 0, 0.5), (0.5, 0, 0.5), (0.5, 0, 0.5 - ST), (-0.5, 0, 0.5 - ST)], [(0, 0), (1, 0), (1, ST), (0, ST)], (0, -1, 0))
        S.platte(m, SE, [(-0.5, 0, 0.5 - ST), (0.5, 0, 0.5 - ST), (0.5, 1 - ST, -0.5), (-0.5, 1 - ST, -0.5)], [(0, ST), (1, ST), (1, 1), (0, 1)], (0, -1, -1))
    # Bruchkoerner, Splitt auf den Auftritten, Bewehrung im grossen Ausbruch
    for s, cx, hb, t in brueche(zust):
        for _ in range(int(2 + hb * 50)):
            x = float(np.clip(cx + r.uniform(-0.7, 0.7) * hb, -0.48, 0.48)); f = float(r.uniform(0.3, 0.6))
            S.kieskorn(m, BR, (x, (s + 1) * ST - t * f, 0.5 - s * ST - t * f), float(r.uniform(0.004, 0.009)) * min(1.0, t * 20), r)
    if zust != "heil":
        for _ in range(40 if zust == "verwittert" else 70):
            i = int(r.integers(N)); g = float(r.uniform(0.004, 0.011))
            x = float(r.choice((-1, 1)) * (0.5 - g - abs(r.normal(0, 0.07)))); z = 0.5 - (i + 1) * ST + g + float(abs(r.normal(0, 0.03)))
            y = (i + 1) * ST
            pts = [(x + math.cos(w) * g * r.uniform(0.6, 1.3), y, z + math.sin(w) * g * r.uniform(0.6, 1.2)) for w in (0, 2.1, 4.2)]
            sp = (x, min(y + g * 0.8, 1.012), z)
            for k in range(3):
                a_, b_ = pts[k], pts[(k + 1) % 3]
                m.tri(BR if r.random() < 0.3 else SE, a_, b_, sp, hint=(0, 1, 0), uvs=[(x, z), (x + 0.02, z), (x, z + 0.02)])
    if zust == "beschaedigt":
        s, cx, hb, t = brueche(zust)[0]
        S.bewehrung(m, S.rostfrei(), cx - hb * 0.85, cx + hb * 0.9, (s + 1) * ST - t * 0.42, 0.5 - s * ST - t * 0.42, 0.0065, r)
    if form == "kante":                                                # Rutschkante: geriffeltes Metallprofil, beschaedigt teils abgerissen
        MET = metall(zust)
        for i in range(N):
            y, z = (i + 1) * ST, 0.5 - i * ST
            teile = [(-0.46, 0.46)]
            for s, cx, hb, t in brueche(zust):
                if s == i and t > 0.02:
                    teile = [(a, b) for p0, p1 in teile for a, b in ((p0, min(p1, cx - hb)), (max(p0, cx + hb), p1)) if b - a > 0.05]
            for a, b in teile:
                for z0, z1, hoch in ((z - 0.030, z - 0.024, 0.004), (z - 0.042, z - 0.034, 0.003), (z - 0.052, z - 0.046, 0.004)):
                    m.box(MET, a, b, y - 0.002, y + hoch, z0, z1, ch=0.0015, col=False)
                for x in (a + 0.04, b - 0.04):
                    m.tube(MET, (x, y, z - 0.040), (x, y + 0.006, z - 0.040), 0.007, segs=6, col=False)
    m.cols = [("box", (-0.5, 0.5, i * ST if form != "sockel" else 0.0, (i + 1) * ST, -0.5, 0.5 - i * ST)) for i in range(N)]
    return m


def name_von(form, zust):
    return "ls_block_treppe_massiv_beton%s_1x1%s" % ("" if form == "lauf" else "_" + form, "" if zust == "heil" else "_" + zust)


def main():
    aus = ARG[0]; os.makedirs(aus, exist_ok=True)
    glbbau.EXTERN_TEX["dir"] = os.path.join(aus, "tex")
    for form in FORMEN:
        for zust in ZUST:
            m = treppe(form, zust); name = name_von(form, zust)
            write_glb(os.path.join(aus, name + ".glb"), name, m, extras=dict(art="treppe", raster=[1, 1], stufen=N, textur_quelle="eigen + Poly Haven CC0"))
            print(name, sum(len(d["I"]) // 3 for d in m.prims.values()), "Dreiecke", len(m.prims), "Materialien")


if __name__ == "__main__":
    main()
