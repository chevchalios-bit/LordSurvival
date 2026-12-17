"""P53 MUSTER Massivtreppe Beton (Master v19 Kap. 04d, MASSSTAB Treppe: 1 Block hoch auf 1 Block Laenge, 3-6 Stufen). Nicht im Spielindex.
5 Stufen 20/20 je Block. Block 1 x 1 x 1 m, Ursprung unten Mitte, unten an der Front +Z, oben an -Z. Formen:
  lauf  = schraege Untersicht wie die Formvorlage (cc_zero, nur Form angesehen): 20 cm flach, dann 45 Grad
  sockel = bis zum Boden massiv (unterster Block, keine offene Unterseite)
  kante = lauf mit Rutschkante (Metallprofil je Stufe)
  massiv = Vollkoerper bis Boden, Wangenseiten und Ruecken mit Schalungsbild
Hoechstens 1200 Dreiecke je Block: Splitt, Bruchkorn, kleine Abplatzer, Riffel und Schrauben stecken in Albedo/Normalmap; keine Bodenflaeche bei sockel/massiv.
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
GEO_AB = 0.03                           # Ausbrueche ab dieser Tiefe als Geometrie, kleinere nur gebacken
ZUST = ("heil", "verwittert", "beschaedigt")
FORMEN = ("lauf", "sockel", "kante", "massiv")
GRENZE = 1200                           # Dreiecke je Block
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
    if zust != "heil":                                                 # Splitt: Koerner mit Schatten, Relief ueber die Normalmap
        km, sm = Image.new("L", (1024, 10 * TH), 0), Image.new("L", (1024, 10 * TH), 0); dk, ds = ImageDraw.Draw(km), ImageDraw.Draw(sm)
        for _ in range(55 if zust == "verwittert" else 95):
            i = int(r.integers(N)); g = float(r.uniform(4, 11))
            x = float(np.clip(512 + r.choice((-1, 1)) * (500 - abs(r.normal(0, 75))), g, 1023 - g)); y = float(np.clip(i * TH + TH - g - abs(r.normal(0, 34)), i * TH + g, (i + 1) * TH - g))
            pts = [(x + math.cos(w) * g * r.uniform(0.6, 1.3), y + math.sin(w) * g * r.uniform(0.6, 1.1)) for w in np.linspace(0, 6.28, 7)[:-1]]
            ds.polygon([(a + 3, b + 3) for a, b in pts], fill=255); dk.polygon(pts, fill=int(r.uniform(150, 255)))
        k = np.asarray(km, np.float32) / 255.0; sch = np.clip(np.asarray(sm, np.float32) / 255.0 - (k > 0), 0, 1)
        alb = S.mix(alb, (40, 35, 28), sch * 0.6)
        alb = S.mix(alb, (158, 148, 130), (k > 0) * 0.85) * (1 - 0.35 * (k > 0) * (1 - k))[..., None]; hoehe += k * 3.0
    for s_, cx, hb, t in brueche(zust):                                # kleine Abplatzer: nur gebacken (heller Grund, Randschatten, Vertiefung)
        if t >= GEO_AB:
            continue
        mx, hw, tp = (cx + 0.5) * 1024, hb * 1024 * 1.15, max(t / ST * TH * 1.5, 14.0)
        rz = (S.rauschen(TH, 1024, 9, "ch", s_, zust) - 0.5) * 0.55
        for zeile, v_ in ((s_ * TH, yy), ((N + s_) * TH, yy)):
            d = np.hypot((xx - mx) / hw, v_ / tp) + rz
            m_ = np.clip((1 - d) * 7, 0, 1); rand = np.clip(1 - np.abs(d - 1.0) * 6, 0, 1)
            a_ = alb[zeile:zeile + TH]
            a_ = S.mix(a_, (166, 156, 138), m_ * (0.8 + 0.4 * (S.rauschen(TH, 1024, 4, "chk", s_) - 0.5)))
            alb[zeile:zeile + TH] = S.mix(a_, (58, 50, 40), rand * 0.45)
            hoehe[zeile:zeile + TH] -= m_ * 2.2 - S.rauschen(TH, 1024, 6, "chh", s_) * m_ * 1.6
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
    """Rutschkante: stumpfes Aluminium 0,92 x 0,03 m, drei Riffel und Schrauben in Albedo/Normalmap."""
    a = np.ones((64, 1024, 3), np.float32) * np.array((138, 138, 134), np.float32)
    k = S.rauschen(64, 1024, 3, "al"); a *= (0.85 + 0.3 * k)[..., None]
    yy, xx = np.mgrid[0:64, 0:1024].astype(np.float32)
    rippe = sum(np.clip(1 - np.abs(yy - z) / 7.0, 0, 1) for z in (11, 32, 53))
    a *= (0.78 + 0.34 * np.clip(rippe, 0, 1))[..., None]
    a = S.mix(a, S.SCHMUTZ, np.clip((S.rauschen(64, 1024, 26, "als", zust) - 0.45) * 3 + 0.5 * (1 - np.clip(rippe, 0, 1)), 0, 1) * (0.5 if zust == "heil" else 0.85))
    if zust != "heil":
        a = S.mix(a, S.ROST, np.clip((S.rauschen(64, 1024, 14, "alr", zust) - 0.66) * 4, 0, 1) * 0.6)
    hoehe = rippe * 2.2 + k * 1.2
    for x in (26, 997):
        d = np.hypot(xx - x, yy - 32)
        a = S.mix(a, (70, 68, 62), np.clip((13 - d) / 2, 0, 1)); a = S.mix(a, (30, 28, 24), np.clip(1 - np.abs(yy - 32) / 2.5, 0, 1) * (d < 10))
        hoehe += np.clip((13 - d) / 4, 0, 1) * 2.5
    return S.material("ls_treppe_kante_alu_" + zust, a, hoehe, 0.55, 0.6)


def stab():
    """Freiliegender Stab: Flugrost, Rippen in der Normalmap."""
    a = np.ones((64, 512, 3), np.float32) * np.array((136, 74, 36), np.float32)
    a = S.mix(a, S.ROST_D, np.clip((S.rauschen(64, 512, 16, "st1") - 0.45) * 3, 0, 1))
    xx = np.mgrid[0:64, 0:512][1].astype(np.float32)
    rippe = np.clip(np.sin(xx / 512 * 2 * math.pi * 14) * 3, 0, 1)
    a *= (0.8 + 0.35 * rippe)[..., None]
    return S.material("ls_treppe_stab", a, rippe * 3 + S.rauschen(64, 512, 3, "st2"), 0.8, 0.15)


def schalung(zust):
    """Wangenseite der Massivform, 1 x 1 m: Brettschalung (5 Bretter zu 20 cm, mit den Stufen), Grate, Ankerloecher mit Rostfahne, Kiesnester, Spritzsockel."""
    stark = {"heil": 0.4, "verwittert": 1.0, "beschaedigt": 0.8}[zust]
    a = S.scan("beton", 1024, 1024, 500, 900) * 0.93
    yy, xx = np.mgrid[0:1024, 0:1024].astype(np.float32)
    hoehe = a.mean(2) / 255.0 * 0.6
    r = S.rng_("schalung")
    for i in range(5):                                                 # je Brett eigener Ton und Maserungsabdruck
        z0, z1 = i * 205, min((i + 1) * 205, 1024); h = z1 - z0
        faser = S.rauschen(h, 1024, 3, "fa", i)
        faser = np.asarray(Image.fromarray((S.rauschen(h, 64, 3, "fb", i) * 255).astype(np.uint8)).resize((1024, h), Image.BICUBIC), np.float32) / 255.0
        ton = (1.09, 0.90, 1.02, 0.95, 1.06)[i]
        a[z0:z1] *= ton * (0.965 + 0.07 * faser)[..., None]
        hoehe[z0:z1] += faser * 0.45 + (i % 2) * 0.5
    for z in (205, 410, 615, 820):                                     # Grat: Zementleim in der Brettfuge, darunter Schatten
        w = yy - z - (S.rauschen(1024, 1024, 45, "gr", z) - 0.5) * 7
        a = S.mix(a, (182, 174, 160), np.clip(1 - np.abs(w) / 4, 0, 1) * 0.8); a = S.mix(a, (54, 48, 40), np.clip(1 - np.abs(w - 7) / 4, 0, 1) * 0.65)
        hoehe += np.clip(1 - np.abs(w) / 5, 0, 1) * 3.0
    stoss = np.clip(1 - np.abs(xx - 604) / 4, 0, 1)                    # Tafelstoss
    a = S.mix(a, (60, 54, 46), stoss * 0.6); hoehe -= stoss * 2.0
    for j, (cx, cy) in enumerate(((220, 308), (806, 308), (220, 718), (806, 718))):
        d = np.hypot(xx - cx, yy - cy)
        a = S.mix(a, (44, 38, 32), np.clip((19 - d) / 3, 0, 1)); hoehe -= np.clip((21 - d) / 7, 0, 1) * 4.0
        a = S.mix(a, (170, 162, 148), np.clip(1 - np.abs(d - 27) / 6, 0, 1) * 0.6)
        if j % 3 == 0 or zust != "heil":
            a = S.laeufer(a, cx, cy + 16, 11, 120 + 160 * stark, S.ROST, 0.4 + 0.35 * stark, "anker", j, zust)
    nest = np.clip((S.rauschen(1024, 1024, 34, "kn") - 0.66) * 5, 0, 1) * np.clip((yy - 560) / 300, 0, 1)
    korn = S.rauschen(1024, 1024, 7, "knk")
    a = S.mix(a, (86, 78, 66), nest * np.clip((korn - 0.45) * 4, 0, 1) * 0.8); hoehe -= nest * np.clip((korn - 0.45) * 3, 0, 1) * 3.0
    sockel = np.clip((yy - 850 + 130 * (S.rauschen(1024, 1024, 60, "so") - 0.5)) / 110, 0, 1)
    a = S.mix(a, S.SCHMUTZ, sockel * (0.35 + 0.4 * stark) + np.clip(S.rauschen(1024, 1024, 130, "sf", zust) - 0.5, 0, 1) * stark)
    for i in range(int(7 * stark) + 3):
        a = S.laeufer(a, r.uniform(0, 1024), r.uniform(0, 300), r.uniform(6, 18), r.uniform(150, 480), S.SCHMUTZ, 0.25 + 0.3 * stark, "wl", i, zust)
    if zust != "heil":
        a = S.mix(a, S.MOOS, np.clip((S.rauschen(1024, 1024, 30, "wm", zust) - 0.6) * 4, 0, 1) * sockel * 0.8)
        a = S.mix(a, S.SALZ, np.clip((S.rauschen(1024, 1024, 40, "wz", zust) - 0.68) * 4, 0, 1) * S.rauschen(1024, 1024, 3, "wzk") * 0.8)
    return S.material("ls_treppe_beton_schalung_" + zust, a, hoehe, 0.92)


def brueche(zust):
    """Ausgebrochene Stufenkanten: (Stufe, Mitte x, halbe Breite, Tiefe)."""
    return {"heil": [(1, -0.44, 0.035, 0.018)],
            "verwittert": [(1, -0.42, 0.07, 0.028), (3, 0.40, 0.05, 0.022), (0, 0.18, 0.035, 0.015)],
            "beschaedigt": [(1, 0.20, 0.24, 0.095), (3, -0.30, 0.13, 0.065), (0, -0.40, 0.08, 0.04), (4, 0.42, 0.07, 0.035)]}[zust]


S_UNTEN, S_OBEN = 1.15, 1.25          # Bruchflaeche reicht je Spalte von -1,15 d (Setzstufe) bis +1,25 d (Auftritt), Kante = 0


def bake_bruch(zust, geo, spalten, kante):
    """Eigener Bruchgrund je grossem Ausbruch: Mulde und Kieskoerner als Hoehe -> Normalmap, Schlagschatten unter der oberen Bruchkante
    in der Albedo (Tiefe ohne zusaetzliche Dreiecke). Kacheln untereinander in einem Bild 1024 px breit, Texel in beiden Richtungen gleich gross.
    Rueckgabe: Material und je Ausbruch (x-Anfang, S-Oben, Meter je Pixel, Zeile, Hoehe)."""
    kacheln, lagen, zeile = [], [], 0
    for nr, (s_, cx, hb, t) in enumerate(geo):
        xs = spalten[s_]; ds = [max(kante[(s_, x)]) for x in xs]
        x0 = max(-0.5, cx - hb - 0.03); x1 = min(0.5, cx + hb + 0.03)
        dmax = max(d for x, d in zip(xs, ds) if x0 - 0.2 < x < x1 + 0.2)
        s0, s1 = S_OBEN * dmax + 0.006, -S_UNTEN * dmax - 0.006
        px = max((x1 - x0) / 1024.0, 0.00045); w, h = int((x1 - x0) / px), int((s0 - s1) / px)
        X = (x0 + np.arange(w) * px)[None, :].repeat(h, 0).astype(np.float32)
        Sm = (s0 - np.arange(h) * px)[:, None].repeat(w, 1).astype(np.float32)
        d = np.interp(X[0], xs, ds)[None, :]
        oben, unten = S_OBEN * d - Sm, Sm + S_UNTEN * d                    # Abstand zur oberen / unteren Bruchkante (m, > 0 innen)
        innen = np.minimum(oben, unten)
        r = S.rng_("bruchgrund", zust, nr)
        a = np.ones((h, w, 3), np.float32) * np.array((197, 186, 165), np.float32)                    # heller Zementstein
        a *= (0.84 + 0.30 * S.rauschen(h, w, 0.003 / px, "bg", nr))[..., None] * (0.90 + 0.20 * S.rauschen(h, w, 0.03 / px, "bg2", nr))[..., None]
        tief = -np.clip(innen / 0.035, 0, 1) ** 0.6 * t * 0.55             # Mulde
        tief += (S.rauschen(h, w, 0.022 / px, "bg3", nr) - 0.5) * 0.014 + (S.rauschen(h, w, 0.006 / px, "bg4", nr) - 0.5) * 0.004
        farben = ((158, 149, 134), (212, 202, 180), (142, 135, 124), (180, 148, 114), (228, 220, 202), (126, 120, 110), (170, 157, 134))
        n_stein = int((x1 - x0) * (s0 - s1) * 3200)
        for i in range(n_stein):                                           # Kies: wenige grosse, viele kleine Koerner
            g = float(r.uniform(0.010, 0.019) if i < n_stein // 12 else r.uniform(0.0028, 0.0085)) / px
            mx, my = float(r.uniform(0, w)), float(r.uniform(0, h)); eck = int(r.integers(5, 9))
            R = int(g * 1.6) + 12; bx, by = int(mx) - R, int(my) - R
            im = Image.new("L", (2 * R, 2 * R), 0)
            ImageDraw.Draw(im).polygon([(mx - bx + math.cos(q) * g * r.uniform(0.7, 1.25), my - by + math.sin(q) * g * r.uniform(0.55, 1.05)) for q in np.sort(r.uniform(0, 2 * math.pi, eck))], fill=255)
            ya, yb, xa, xb = max(by, 0), min(by + 2 * R, h), max(bx, 0), min(bx + 2 * R, w)
            if yb <= ya or xb <= xa: continue
            m_ = np.asarray(im, np.float32)[ya - by:yb - by, xa - bx:xb - bx] / 255.0
            v = max(2, int(g * 0.55))
            sch = np.clip(np.asarray(im, np.float32) / 255.0, 0, 1); sch = np.clip(np.roll(sch, (v, v // 2), (0, 1)) - sch, 0, 1)[ya - by:yb - by, xa - bx:xb - bx]
            teil = S.mix(a[ya:yb, xa:xb], (104, 94, 76), sch * 0.7)
            yy, xx = np.mgrid[ya:yb, xa:xb].astype(np.float32)
            woelb = np.clip(1 - np.hypot(xx - mx, yy - my) / (g * 1.1), 0, 1)
            licht = 1.0 + 0.10 * np.clip((my - yy) / g, -1, 1)              # Korn oben hell, unten dunkel
            farbe = np.array(farben[int(r.integers(len(farben)))], np.float32) * r.uniform(0.9, 1.08)
            a[ya:yb, xa:xb] = teil * (1 - m_[..., None]) + (farbe * licht[..., None]) * m_[..., None]
            tief[ya:yb, xa:xb] += m_ * np.sqrt(woelb) * g * px * 0.7
        schatten = np.clip(1 - (oben + 0.012 * (S.rauschen(h, w, 0.012 / px, "bs", nr) - 0.5)) / (0.008 + 0.38 * t), 0, 1) ** 1.2
        a = S.mix(a, (44, 37, 28), schatten * 0.82)                        # Schlagschatten der oberen Kante
        a = S.mix(a, (84, 74, 58), np.clip(1 - innen / 0.004, 0, 1) * 0.5)                          # Bruchkante
        a = S.mix(a, (222, 214, 196), np.clip(1 - np.abs(unten - 0.008) / 0.005, 0, 1) * 0.55)       # untere Kante faengt Licht
        if nr == 0:                                                        # Schatten des freiliegenden Stabs
            band = np.exp(-((Sm + 0.36 * t) / 0.007) ** 2) * ((X > cx - hb * 0.85) & (X < cx + hb * 0.9))
            a = S.mix(a, (40, 30, 20), band * 0.65)
        kacheln.append((a, tief / px)); lagen.append((x0, s0, px, zeile, h)); zeile += h + 8
    alb = np.ones((zeile, 1024, 3), np.float32) * np.array((150, 140, 122), np.float32); ho = np.zeros((zeile, 1024), np.float32)
    for (a, hh), (_x0, _s0, _px, z0, h) in zip(kacheln, lagen):
        w = a.shape[1]; alb[z0:z0 + h, :w] = a; ho[z0:z0 + h, :w] = hh
    return S.material("ls_treppe_bruch_" + zust, alb, ho, 0.95, kraft=0.55), lagen


def BR_H(lagen):
    return lagen[-1][3] + lagen[-1][4] + 8


def treppe(form, zust):
    voll = form in ("sockel", "massiv")
    m = Mesh(); ST_M = bild_stufen(zust); SE = schalung(zust) if form == "massiv" else bild_seite(zust)
    r = S.rng_("tr", form, zust)
    # Spalten je Stufe: Grundraster, dazu nur die Punkte der geometrischen Ausbrueche dieser Stufe
    geo = [b_ for b_ in brueche(zust) if b_[3] >= GEO_AB]
    spalten = []
    for i in range(N):
        xs = [-0.5, -0.34, -0.17, 0.0, 0.17, 0.34, 0.5]
        for s_, cx, hb, _t in geo:
            if s_ == i:
                xs = [x for x in xs if abs(x - cx) > hb or abs(x) == 0.5] + [cx + hb * f for f in (-1, -0.6, -0.2, 0.25, 0.65, 1)]
        spalten.append(sorted(set(round(float(x), 4) for x in xs if -0.5 <= x <= 0.5)))
    # je Stufe und Spalte: Fase der Vorderkante (Abrieb in der Mitte groesser) und Bruch
    kante = {}
    for i in range(N):
        for x in spalten[i]:
            c = 0.009 + 0.012 * math.exp(-(x / 0.24) ** 2) * (0.7 + 0.6 * r.random()) + r.uniform(0, 0.004)
            tief = 0.0
            for s_, cx, hb, t in geo:
                d = 1 - abs(x - cx) / hb
                if s_ == i and d > 0:
                    tief = max(tief, t * min(1.0, d * 1.8) * r.uniform(0.65, 1.25))
            kante[(i, x)] = (c, tief)
    u = lambda x: x + 0.5
    BR, lagen = bake_bruch(zust, geo, spalten, kante) if geo else (None, [])
    for i in range(N):
        y0, y1, zv, zh = i * ST, (i + 1) * ST, 0.5 - i * ST, 0.5 - (i + 1) * ST
        vr = lambda y: ((N + i) * TH + (y1 - y) / ST * TH) / (10 * TH)
        vt = lambda z: (i * TH + (zv - z) / ST * TH) / (10 * TH)
        for a, b in zip(spalten[i][:-1], spalten[i][1:]):
            prof = []
            for x in (a, b):
                c, t = kante[(i, x)]
                d = max(c, t)
                # Punkte: Setzstufe oben, Kantenmitte, Auftritt vorn
                mitte = (x, y1 - d * (0.85 if t else 0.3), zv - d * (0.85 if t else 0.3))
                prof.append([(x, y0, zv), (x, y1 - d * (1.15 if t else 1.0), zv), mitte, (x, y1, zv - d * (1.25 if t else 1.0)), (x, y1, zh)])
            pa, pb = prof
            offen = kante[(i, a)][1] > 0 or kante[(i, b)][1] > 0
            S.platte(m, ST_M, [pa[0], pb[0], pb[1], pa[1]], [(u(a), vr(y0)), (u(b), vr(y0)), (u(b), vr(pb[1][1])), (u(a), vr(pa[1][1]))], (0, 0, 1))
            for k in (1, 2):
                v = [pa[k], pb[k], pb[k + 1], pa[k + 1]]
                if offen:
                    j = min((n_ for n_, g_ in enumerate(geo) if g_[0] == i), key=lambda n_: abs(geo[n_][1] - (a + b) / 2))
                    x0, s0, px, z0, h = lagen[j]; H = BR_H(lagen)
                    sw = lambda x, k_: (-S_UNTEN, 0.0, S_OBEN)[k_ - 1] * max(kante[(i, x)])
                    uvs = [((min(max(x, x0), 0.5) - x0) / px / 1024.0, (z0 + min(max((s0 - sw(x, k_)) / px, 0), h - 1)) / H) for x, k_ in ((a, k), (b, k), (b, k + 1), (a, k + 1))]
                    S.platte(m, BR, v, uvs, (0, 1, 1))
                else:
                    S.platte(m, ST_M, v, [(u(p[0]), vt(min(p[2] + 0.004, zv))) for p in v], (0, 1, 1))
            S.platte(m, ST_M, [pa[3], pb[3], pb[4], pa[4]], [(u(a), vt(pa[3][2])), (u(b), vt(pb[3][2])), (u(b), vt(zh)), (u(a), vt(zh))], (0, 1, 0))
        # Flanken: Stufenkoerper bis zur Untersicht
        ub = (lambda z: 0.0) if voll else (lambda z: max(0.0, 0.5 - z - ST))
        for x, h_ in ((-0.5, -1), (0.5, 1)):
            c, t = kante[(i, x)]; d = max(c, t)
            pts = [(x, ub(zv), zv), (x, y1 - d, zv), (x, y1, zv - d), (x, y1, zh), (x, ub(zh), zh)]
            uvs = [((p[2] + 0.5), 1 - p[1]) for p in pts]
            for k in range(1, len(pts) - 1):
                m.tri(SE, pts[0], pts[k], pts[k + 1], hint=(h_, 0, 0), uvs=[uvs[0], uvs[k], uvs[k + 1]])
    # Ruecken und Untersicht
    hinten = 0.0 if voll else 1.0 - ST
    S.platte(m, SE, [(-0.5, hinten, -0.5), (0.5, hinten, -0.5), (0.5, 1.0, -0.5), (-0.5, 1.0, -0.5)], [(0, 1 - hinten), (1, 1 - hinten), (1, 0), (0, 0)], (0, 0, -1))
    if not voll:                                                       # sockel/massiv: Bodenflaeche liegt auf und ist nie zu sehen
        S.platte(m, SE, [(-0.5, 0, 0.5), (0.5, 0, 0.5), (0.5, 0, 0.5 - ST), (-0.5, 0, 0.5 - ST)], [(0, 0), (1, 0), (1, ST), (0, ST)], (0, -1, 0))
        S.platte(m, SE, [(-0.5, 0, 0.5 - ST), (0.5, 0, 0.5 - ST), (0.5, 1 - ST, -0.5), (-0.5, 1 - ST, -0.5)], [(0, ST), (1, ST), (1, 1), (0, 1)], (0, -1, -1))
    if zust == "beschaedigt":                                          # Bewehrung im grossen Ausbruch: ein Stab, 5-kantig
        s_, cx, hb, t = geo[0]
        y, z = (s_ + 1) * ST - t * 0.42, 0.5 - s_ * ST - t * 0.42
        pts = [(cx - hb * 0.85, y, z), (cx - hb * 0.2, y - 0.005, z), (cx + hb * 0.35, y - 0.004, z), (cx + hb * 0.9, y, z)]
        ST_B = stab()
        for p0, p1 in zip(pts, pts[1:]):
            m.tube(ST_B, p0, p1, 0.0075, segs=5, caps=False, col=False)
    if form == "kante":                                                # Rutschkante: geriffeltes Metallprofil, beschaedigt teils abgerissen
        MET = metall(zust)
        for i in range(N):
            y, z = (i + 1) * ST, 0.5 - i * ST
            teile = [(-0.46, 0.46)]
            for s, cx, hb, t in brueche(zust):
                if s == i and t > 0.02:
                    teile = [(a, b) for p0, p1 in teile for a, b in ((p0, min(p1, cx - hb)), (max(p0, cx + hb), p1)) if b - a > 0.05]
            for a, b in teile:
                za, zb_, h_ = z - 0.054, z - 0.024, y + 0.004
                uv = lambda x, v: ((x + 0.46) / 0.92, v)
                S.platte(m, MET, [(a, h_, zb_), (b, h_, zb_), (b, h_, za), (a, h_, za)], [uv(a, 0), uv(b, 0), uv(b, 1), uv(a, 1)], (0, 1, 0))
                for zz, n_ in ((zb_, 1), (za, -1)):
                    S.platte(m, MET, [(a, y, zz), (b, y, zz), (b, h_, zz), (a, h_, zz)], [uv(a, 0.1), uv(b, 0.1), uv(b, 0.0), uv(a, 0.0)], (0, 0, n_))
    m.cols = [("box", (-0.5, 0.5, 0.0 if voll else i * ST, (i + 1) * ST, -0.5, 0.5 - i * ST)) for i in range(N)]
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
            tris = sum(len(d["I"]) // 3 for d in m.prims.values())
            assert tris <= GRENZE, (name, tris)
            print(name, tris, "Dreiecke", len(m.prims), "Materialien")


if __name__ == "__main__":
    main()
