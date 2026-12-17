"""P45 Bunker-Panzerschott 2x2 im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10";
Remaster-Skill ls-block-remaster; Master v19 Kap. 04d). Vorlage: alt_referenz/ls_block_bunker_panzerschott_2x2.jpg (B 2,0 x H 2,0 x T 0,6):
schwerer dunkler Sturzkasten mit Laufschiene und Laufwagen oben, zwei helle (grau-weisse, rostige) Schiebefluegel mit Fuellungen,
Nietrand und Griffstangen, links/rechts oliv lackierte, genietete Panzerplatten (Taschen, in die die Fluegel beim Oeffnen fahren),
dunkle Schwelle. Gleiche ID wie alt, CC0 (Poly Haven), alle Lagen und Zustaende.
Oeffnen: blatt / blatt2 VERSCHIEBEN nach aussen hinter die Panzerplatten (bleibt in der Zelle, kein Schwenkraum).
IDs: ls_block_bunker_panzerschott_2x2 (= mitte, heil) und ls_block_bunker_panzerschott_2x2_<mitte|vorn|hinten>[_zustand]."""
import os, sys, math, json, zlib
import numpy as np
import p44_bunker_alt as A          # setzt die Haken in p43, liefert mats/niet/nietreihe/schild
import phmat as PH
from glbbau import Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p45"
ID = "ls_block_bunker_panzerschott_2x2"
B_, H_, T_ = 2.0, 2.0, 0.6
LAGEN = {"mitte": 0.0, "vorn": 0.19, "hinten": -0.19}        # Tiefe 0,6 -> +-0,19 bleibt in der Zelle
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
XO = 0.48           # halbe lichte Oeffnung (alt: schmale Mitteltuer zwischen breiten Panzerplatten)
YS = 1.82           # Unterkante Sturzkasten (Pruefstelle 23:41: dunkles Band ~1/3 niedriger)
YP = 1.69           # Oberkante Panzerplatten (darueber nur schmale Blende bis zum Kasten)
FL_B = 0.52         # Fluegelbreite (4 cm Ueberdeckung in Mitte/Pfosten)
WEG = 0.445         # Fahrweg: offen bleibt der Fluegel in der Zelle (bis x 0,965, Stirn ab 0,975)
# Toene am alten Spielbild gemessen (Lord-Regel 19:44), Render-Faktor ~0,7 (3x3: tint 70 -> Bild 48):
# Fluegel 95/99/101 kuehl hellgrau, Platten 58/58/51 oliv-grau, Sturz 47/48/55 anthrazit-blau
TON_HELL = (166, 172, 176); TON_PLATTE = (76, 76, 65); TON_STURZ = (50, 52, 61)


_PSL = {}
def ps_lack(art, zust):
    """Eigene Lacktextur nach altem Spielbild (Pruefstelle 23:26): Grund = CC0-Originalset lack_gruen auf gemessenen Ton,
    darueber kraeftige weiche Wischwolken (Fluegel blaugrau, Platten dunkler Schmutz) und dichte feine braune Rostsprenkel.
    Kachel 2 m nahtlos (2x2 Originalkachel, Rauschen periodisch)."""
    k = (art, zust)
    if k in _PSL: return _PSL[k]
    from PIL import Image
    from glbbau import Mat
    rng = np.random.default_rng(zlib.crc32(("psl" + art + zust).encode())); N = 2048
    al, nm, arm = PH.lade("lack_gruen")
    def k2(im):
        im = im.resize((1024, 1024), Image.LANCZOS); t = Image.new("RGB", (N, N))
        for i in range(2):
            for j in range(2): t.paste(im, (i * 1024, j * 1024))
        return t
    al, nm, arm = k2(al), k2(nm), k2(arm)
    L = np.asarray(al.convert("L"), np.float32); L = 1 + (L / max(L.mean(), 1) - 1) * 0.6
    ton = np.array(TON_HELL if art == "hell" else TON_PLATTE, np.float32)
    a = ton[None, None] * L[..., None]
    st = {"heil": 0.7, "verwittert": 1.0, "beschaedigt": 1.15, "zerstoert": 1.4}[zust]
    w = A._kachelrauschen(rng, N, 4) * 0.5 + A._kachelrauschen(rng, N, 9) * 0.35 + A._kachelrauschen(rng, N, 31) * 0.15
    wolke = np.clip((w - 0.35) / 0.4, 0, 1) ** 1.3
    if art == "hell":                                                            # blaugraue Wischwolken (alt: kraeftig)
        a = a * (1 - 0.6 * wolke[..., None]) + np.array((50, 58, 70), np.float32) * 0.6 * wolke[..., None]
    else:                                                                        # dunkle Schmutzwolken auf den Platten
        a = a * (1 - 0.42 * wolke[..., None])
    pk = A._kachelrauschen(rng, N, 640) * 0.75 + A._kachelrauschen(rng, N, 160) * 0.25
    sprenkel = np.clip((pk - ((0.76 if art == 'hell' else 0.71) - 0.05 * st)) / 0.07, 0, 1)                  # dichte feine Rostsprenkel
    grob = A._kachelrauschen(rng, N, 12)
    sprenkel *= np.clip((grob - 0.25) / 0.3, 0, 1)                              # nesterweise gehaeuft
    rbild = np.asarray(Image.open(os.path.join(PH.ROOT, "rusty_metal_02_diff_2k.jpg")).convert("RGB").resize((N, N)), np.float32)
    rf = np.array((92, 54, 36) if art == 'hell' else (118, 64, 38), np.float32) * (rbild.mean(2, keepdims=True) / max(float(rbild.mean()), 1))
    a = a * (1 - 0.7 * sprenkel[..., None]) + rf * 0.7 * sprenkel[..., None]
    o = np.asarray(arm, np.float32).copy(); o[..., 1] = np.clip(o[..., 1] * 0.7 + 90 + 50 * sprenkel + 20 * wolke, 0, 255); o[..., 2] = 0
    jp = lambda x, q=88: PH._jpg(Image.fromarray(np.clip(x, 0, 255).astype(np.uint8)), N, q)
    mt = Mat("ls_ps_%s_%s" % (art, zust), "x", custom=(jp(a), PH._jpg(nm, N, 88), jp(o)), metal=1.0, rough=1.0, uv=1.0 / 2.0)
    mt.noatlas = True; _PSL[k] = mt
    return mt


def mats(zust):
    m = A.mats("oliv", zust); verw = zust != "heil"
    r = {"heil": 0.12, "verwittert": 0.3, "beschaedigt": 0.36, "zerstoert": 0.5}[zust]
    # Fluegel: kuehl hellgrauer Lack mit dunklen Wischspuren und feinen braunen Rostpunkten (alt mat_fluegel_aussen = Fab -> CC0 blue_metal_plate angeglichen)
    m["hell"] = ps_lack("hell", zust)
    # Panzerplatten: oliv-grau mit braunen Flecken (alt mat_rahmen_panzer_oliv = Fab -> CC0-Originalset lack_gruen angeglichen)
    m["lack"] = ps_lack("platte", zust)
    m["dunkel"] = PH.mat("metal_plate_02", 1.0, name="ls_ps_sturz_%s" % zust, n=1024, metal=0.35, rough_add=0.1, tint=TON_STURZ, ausschnitt=(0.2, 0.2, 0.8, 0.8),
                         ruhig=0.3, rost_von="rusty_metal_02", rost=0.04 + r * 0.4, rost_flecken=0.1 * verw, saat=47, rost_farbe=(0.6, 0.45, 0.36), rost_fein=3, rost_ton=0.5)
    m["kante"] = PH.mat("metal_plate_02", 1.0, name="ls_ps_kante", n=256, grau=1.0, dunkel=1.25, metal=0.7, flach=0.5)   # abgegriffene helle Kante
    m["stahl"] = m["dunkel"]
    m["niet"] = PH.mat("metal_plate_02", 1.0, name="ls_bt33_niet", n=128, tint=(34, 37, 40), dunkel=1.0, metal=0.55, flach=0.3, rough_add=0.0)
    m["blank"] = PH.mat("metal_plate_02", 1.0, name="ls_ps_blank_%s" % ("alt" if verw else "neu"), n=256, grau=1.0, dunkel=1.5, metal=0.85, rough_add=-0.1, flach=0.5,
                        rost_von="rusty_metal_02" if verw else None, rost=0.2, rost_flecken=0.15, saat=49, rost_farbe=(0.5, 0.38, 0.3))
    return m


def nt(M, m, x, y, z, r=0.02):
    """Grosser dunkler Nietkopf (rund, Kalotte angedeutet) wie alt."""
    # BB1 17.12.: flache Zylinder wirkten wie schwarze Scheiben/Loecher -> echte Kalotte (glatte Normalen, Glanzlicht) auf kurzem Schaft
    M.tube(m["niet"], (x, y, z - 0.004), (x, y, z + 0.003), r, segs=14, col=False)
    h = r * 0.55; nu = 14; P = []; UV = []
    for j in range(6):                                   # Zeilen vom Rand zur Kuppe (Normalen nach aussen)
        t = j / 5.0; ph = t * math.pi / 2; rr = r * math.cos(ph) + 1e-5; zz = z + 0.003 + h * math.sin(ph)
        P.append([(x + rr * math.cos(2 * math.pi * i / nu), y + rr * math.sin(2 * math.pi * i / nu), zz) for i in range(nu + 1)])
        UV.append([(i / nu, t) for i in range(nu + 1)])
    M.gitter(m["niet"], P, UV, hint=None)


_ABP = {}
def abplatzer_mat(art):
    """Lackabplatzer an Beulen (Pruefstelle 23:52): zackiger blanker Kern (Stahl, angelaufen), Rostkranz, Lackrand hell.
    Alphamaske, eigene Textur; Blech-Koernung aus CC0 rusty_metal_02."""
    if art in _ABP: return _ABP[art]
    import io
    from PIL import Image
    from glbbau import Mat
    N = 512; rng = np.random.default_rng(zlib.crc32(("abp" + art).encode()))
    yy, xx = (np.mgrid[0:N, 0:N].astype(np.float32) / N - 0.5) * 2
    rr = np.hypot(xx, yy); ang = np.arctan2(yy, xx)
    zack = sum(rng.uniform(0.04, 0.12) * np.sin(k * ang + rng.uniform(0, 6.3)) for k in (3, 5, 7, 11, 17))
    fein = A._kachelrauschen(rng, N, 48) - 0.5
    d = rr / (0.62 + zack + 0.18 * fein)
    kern = d < 0.72; kranz = (d >= 0.72) & (d < 1.0); rand = (d >= 1.0) & (d < 1.08)
    rb = np.asarray(Image.open(os.path.join(PH.ROOT, "rusty_metal_02_diff_2k.jpg")).convert("RGB").resize((N, N)), np.float32)
    lum = rb.mean(2, keepdims=True) / max(float(rb.mean()), 1)
    a = np.zeros((N, N, 3), np.float32)
    a[kern] = (np.array((118, 116, 110)) * lum)[kern]
    a[kranz] = (np.array((104, 58, 34)) * lum)[kranz]
    a[rand] = np.array((150, 150, 140) if art == "hell" else (96, 92, 78))
    alpha = (kern | kranz | rand).astype(np.uint8) * 255
    b = io.BytesIO(); Image.fromarray(np.concatenate([np.clip(a, 0, 255).astype(np.uint8), alpha[..., None]], 2), "RGBA").save(b, "PNG")
    o = np.zeros((N, N, 3), np.uint8); o[..., 0] = 255; o[..., 1] = np.where(kern, 120, 220); o[..., 2] = np.where(kern, 200, 0)
    nm = Image.new("RGB", (8, 8), (128, 128, 255))
    mt = Mat("ls_ps_abplatzer_%s" % art, "x", custom=(b.getvalue(), PH._jpg(nm, 8), PH._jpg(Image.fromarray(o), 256)), metal=1.0, rough=1.0, alpha="mask", uv=1.0)
    mt.noatlas = True; _ABP[art] = mt
    return mt


def abplatzer(M, mat, dellen, z, s, rng, anteil=0.75):
    """Decal auf dem Beulengrund, folgt der Beule (Profil wie P.platte: -t (1 - d/r)^2)."""
    for (a, b, r, t) in dellen:
        R = r * anteil * rng.uniform(0.8, 1.1); n = 12; rot = rng.uniform(0, 2 * math.pi); c, s_ = math.cos(rot), math.sin(rot)
        P, UV = [], []
        for j in range(n + 1):
            row, ru = [], []
            for i in range(n + 1):
                u, v = i / n, j / n; x = a + (u - 0.5) * 2 * R; y = b + (0.5 - v) * 2 * R
                dz = sum(-t_ * max(0.0, 1 - math.hypot(x - a_, y - b_) / r_) ** 2 for (a_, b_, r_, t_) in dellen)
                row.append((x, y, z + s * (dz + 0.0014)))
                uu, vv = (u - 0.5) * c - (v - 0.5) * s_ + 0.5, (u - 0.5) * s_ + (v - 0.5) * c + 0.5
                ru.append((uu, vv))
            P.append(row); UV.append(ru)
        M.gitter(mat, P, UV, hint=np.array([0, 0, s * 1.0]))


DELL = {}
def rahmen(M, m, zf, zust):
    """Feste Teile: Sturzkasten, dunkles Band ueber den Platten, Laufschiene, Schwelle, Panzerplatten links/rechts (Taschen)."""
    zv, zh = zf + T_ / 2, zf - T_ / 2
    rg = np.random.default_rng(77 + len(zust)); DELL.clear()                                           # Beulen/Einschlaege in den Platten
    if zust in ("beschaedigt", "zerstoert"):
        for sg in (-1, 1):
            DELL[sg] = []
            for _ in range(2 if zust == "beschaedigt" else 5):
                r_ = rg.uniform(0.08, 0.13)
                DELL[sg].append((sg * rg.uniform(XO + 0.06 + r_, B_ / 2 - 0.03 - r_), rg.uniform(0.1 + r_, YP - 0.03 - r_), r_, (rg.uniform(0.04, 0.056) if zust == "zerstoert" else rg.uniform(0.026, 0.038))))
    M.box(m["dunkel"], -B_ / 2, B_ / 2, YS, H_, zh, zv - 0.06, ch=0.02)                                # Sturzkasten, 6 cm hinter der Plattenflucht
    M.box(m["dunkel"], -B_ / 2 + 0.01, B_ / 2 - 0.01, YS - 0.02, YS + 0.01, zv - 0.08, zv - 0.06, ch=0.005, col=False)   # Tropfkante vorn
    M.box(m["dunkel"], -B_ / 2, B_ / 2, YP, YS, zh, zf - 0.02, ch=0.006)                                # dunkles Band (zurueckgesetzt)
    for sg in (-1, 1):                                                                                 # Blende ueber den Platten bis unter den Sturz (geschlossen)
        xa, xb = sorted((sg * (XO + 0.03), sg * B_ / 2))
        M.box(m["dunkel"], xa, xb, YP - 0.01, YS + 0.005, zv - 0.08, zv - 0.035, ch=0.006, col=False)   # schmale Blende
        for x in np.linspace(xa + 0.06, xb - 0.06, 4): nt(M, m, x, (YP + YS) / 2, zv - 0.035, 0.016)
    if zust != "zerstoert":
        M.box(m["blank"], -B_ / 2 + 0.03, B_ / 2 - 0.03, YS - 0.045, YS - 0.01, zf + 0.02, zf + 0.055, ch=0.006, col=False)   # Laufschiene blank
    else:                                                                                              # Laufschiene in der Mitte durchgebogen
        pts = [(-0.97, 0.0), (-0.45, 0.0), (-0.1, -0.05), (0.2, -0.07), (0.5, -0.02), (0.97, 0.0)]
        for (x0, d0), (x1, d1) in zip(pts[:-1], pts[1:]):
            mk = M.mark(); L_ = math.hypot(x1 - x0, d1 - d0); a_ = math.atan2(d1 - d0, x1 - x0)
            M.box(m["blank"], 0.0, L_, -0.0175, 0.0175, zf + 0.02, zf + 0.055, ch=0.0, col=False)
            M.xform(mk, np.array([[math.cos(a_), -math.sin(a_), 0], [math.sin(a_), math.cos(a_), 0], [0, 0, 1.0]]), (x0, YS - 0.0275 + d0, 0.0))
    for sg in (-1, 1):                                                                                 # Rollengehaeuse (alt: grosse dunkle Kaesten oben ueber den Fluegeln)
        xa, xb = sorted((sg * 0.12, sg * (XO - 0.035)))
        Ht = YS + 0.1
        M.box(m["dunkel"], xa, xb, 1.64, Ht, zf + 0.175, zv + 0.012, ch=0.012, col=False)             # steht 7 cm vor Sturz/Blende vor
        M.box(m["kante"], xa + 0.01, xb - 0.01, Ht - 0.014, Ht + 0.002, zv - 0.004, zv + 0.014, ch=0.004, col=False)   # helle abgegriffene Oberkante
        for x in (xa + 0.04, xb - 0.04):
            for y in (1.69, Ht - 0.05): nt(M, m, x, y, zv + 0.012, 0.016)
        M.tube(m["blank"], (xa + 0.06, Ht + 0.03, zv - 0.03), (xb - 0.06, Ht + 0.03, zv - 0.03), 0.012, segs=10, col=False)   # blanker Buegel oben (alt)
        for x in (xa + 0.06, xb - 0.06): M.box(m["blank"], x - 0.01, x + 0.01, Ht, Ht + 0.035, zv - 0.04, zv - 0.02, ch=0.003, col=False)
    M.box(m["dunkel"], -B_ / 2, B_ / 2, 0.0, 0.08, zh, zv, ch=0.01)                                     # Schwelle
    for sg in (-1, 1):
        xa, xb = sorted((sg * (XO + 0.03), sg * B_ / 2))
        M.box(m["lack"], xa, xb, 0.08, YP, zv - 0.07, zv - 0.06, ch=0.0)                               # Vorderplatte (Tasche): Traeger
        A.P.platte(M, m["lack"], xa, xb, 0.08, YP, zv, 1, DELL.get(sg, []))                             # Sichtblech mit Beulen
        if DELL.get(sg): abplatzer(M, abplatzer_mat("platte"), DELL[sg], zv, 1, np.random.default_rng(91 + sg), 0.75 if zust == "zerstoert" else 0.5)
        for (a_, b_, c_, d_) in ((xa, xb, 0.08, 0.09), (xa, xb, YP - 0.01, YP), (xa, xa + 0.01, 0.08, YP), (xb - 0.01, xb, 0.08, YP)):
            M.box(m["lack"], a_, b_, c_, d_, zv - 0.065, zv, ch=0.002, col=False)
        M.box(m["dunkel"], xa, xb, 0.08, YS, zh, zh + 0.06, ch=0.008)                                   # Rueckplatte
        M.box(m["dunkel"], sg * B_ / 2 - (0.025 if sg > 0 else 0), sg * B_ / 2 + (0.025 if sg < 0 else 0), 0.08, YS, zh, zv - 0.05, ch=0.008)   # Stirn aussen
        for x in (xa + 0.05, xb - 0.05):                                                                # Nietreihen an den Plattenkanten (alt: 2 Spalten)
            for y in np.linspace(0.16, YP - 0.08, 8): nt(M, m, x, y, zv)
        for x in np.linspace(xa + 0.05, xb - 0.05, 4)[1:-1]:
            for y in (0.16, YP - 0.08): nt(M, m, x, y, zv)
        M.box(m["dunkel"], sg * XO - 0.03, sg * XO + 0.03, 0.08, YS, zf + 0.145, zv - 0.01, ch=0.006)  # dunkler Pfosten vor der Fluegelebene
    M.box(m["dunkel"], -XO - 0.03, XO + 0.03, YS - 0.05, YS, zh + 0.06, zf, ch=0.004, col=False)       # Laibung hinten (Licht dicht)


def fluegel(m, sg, zust, rng):
    """Schiebefluegel nach altem Spielbild, lokal (x = 0 an der Mittelfuge). sg = -1 links, +1 rechts."""
    F = Mesh(); xa, xb = (-FL_B, 0.0) if sg < 0 else (0.0, FL_B); ft = 0.07; zo = ft / 2; xm = (xa + xb) / 2
    y0, y1 = 0.09, YS - 0.04
    dl = []
    if zust in ("beschaedigt", "zerstoert"):
        dl = [(rng.uniform(xa + 0.1, xb - 0.1), rng.uniform(0.3, 1.4), rng.uniform(0.06, 0.12), rng.uniform(0.016, 0.028)) for _ in range(2 if zust == "beschaedigt" else 4)]
    xa2, xb2 = xa + (0.002 if sg > 0 else 0), xb - (0.002 if sg < 0 else 0)
    F.box(m["hell"], xa2, xb2, y0, y1, -zo, zo - 0.03, ch=0.004)
    A.P.platte(F, m["hell"], xa2, xb2, y0, y1, zo, 1, dl)
    if dl: abplatzer(F, abplatzer_mat("hell"), dl, zo, 1, rng, 0.8 if zust == "zerstoert" else 0.55)
    for (a_, b_, c_, d_) in ((xa2, xb2, y0, y0 + 0.008), (xa2, xb2, y1 - 0.008, y1), (xa2, xa2 + 0.008, y0, y1), (xb2 - 0.008, xb2, y0, y1)):
        F.box(m["hell"], a_, b_, c_, d_, zo - 0.035, zo, ch=0.002, col=False)
    # unteres Fuellungsfeld (alt: von Grifftiefe bis unten, Rahmenleisten hell + flache Platte)
    fx0, fx1 = xa + 0.06, xb - 0.06
    for (fy0, fy1) in ((0.2, 0.9), (1.08, 1.34)):                                                   # alt: unteres und oberes Fuellungsfeld
      for (a, b, c, d) in ((fx0, fx1, fy0, fy0 + 0.03), (fx0, fx1, fy1 - 0.03, fy1), (fx0, fx0 + 0.03, fy0 + 0.03, fy1 - 0.03), (fx1 - 0.03, fx1, fy0 + 0.03, fy1 - 0.03)):
        F.box(m["hell"], a, b, c, d, zo - 0.002, zo + 0.012, ch=0.0, col=False)
    # Niete (gross, dunkel, rund) wie alt: Paare oben, Reihen in Feldhoehe, Viererreihe unten
    xi, xo_ = (xa + 0.1, xb - 0.1)
    for y in (1.5, 1.21, 0.62):
        for x in (xi, xo_): nt(F, m, x, y, zo)
    for x in np.linspace(xa + 0.07, xb - 0.07, 4): nt(F, m, x, 0.14, zo)
    for (x, y) in ((xm - 0.13, 1.02), (xm + 0.13, 1.02), (xm - 0.13, 0.94), (xm + 0.13, 0.94)): nt(F, m, x, y, zo, 0.019)
    # Griffstange waagerecht mit Stuetzen (dunkel)
    F.tube(m["dunkel"], (xm - 0.12, 0.985, zo + 0.045), (xm + 0.12, 0.985, zo + 0.045), 0.013, segs=12, col=False)
    for x in (xm - 0.1, xm + 0.1): F.box(m["dunkel"], x - 0.012, x + 0.012, 0.97, 1.0, zo, zo + 0.05, ch=0.003, col=False)
    # Sichtklappe/Schlosskasten oben an der Fuge (je Fluegel eine Haelfte, dunkel)
    xs0, xs1 = sorted((0.0, sg * 0.15))
    F.box(m["dunkel"], xs0 + (0.003 if sg > 0 else 0), xs1 - (0.003 if sg < 0 else 0), 1.52, 1.7, zo - 0.002, zo + 0.032, ch=0.006, col=False)
    # Haenger: dunkle Laschen an der Aussenkante oben bis zur Schiene, Laufrolle
    xh = xb - 0.06 if sg > 0 else xa + 0.06
    F.box(m["dunkel"], xh - 0.045, xh + 0.045, 1.55, YS - 0.012, zo - 0.002, zo + 0.03, ch=0.005, col=False)    # Haengelasche (alt: kraeftig)
    for y in (1.6,): nt(F, m, xh, y, zo + 0.03, 0.015)
    F.tube(m["dunkel"], (xh, YS - 0.028, zo + 0.012), (xh, YS - 0.028, zo + 0.06), 0.022, segs=16, col=False)
    if sg < 0:                                                                                      # Stossleiste (dunkle Fuge)
        F.box(m["dunkel"], -0.012, 0.0, y0, y1, zo - 0.002, zo + 0.006, ch=0.0, col=False)
    F.cols.append(("box", (xa, xb, y0, y1, -zo, zo)))
    return F


def baue(lage, zust, out, grund=False):
    zf = LAGEN[lage]; nm = ID if grund else "%s_%s%s" % (ID, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((lage, zust)).encode()))
    m = mats(zust); M = Mesh(); rahmen(M, m, zf, zust)
    zfl = zf + 0.10                                    # Fluegelebene hinter den Panzerplatten (Vorderplatte zv-0,05 .. zv)
    L, R = fluegel(m, -1, zust, rng), fluegel(m, 1, zust, rng)
    pt = {"blatt": [0.0, 0.0, zfl], "blatt2": [0.0, 0.0, zfl]}
    extras = dict(block_masse=[2, 2, 1], lage=lage, zustand=zust, variante="oliv_hell", bauart="panzerschott_2x2", remaster_von_alt=True,
                  alt_masse_m=[2.0, 2.0, 0.6], oeffnung_licht=[round(2 * (XO - 0.03), 3), round(YS - 0.05 - 0.086, 3)], aufschlag="schiebend",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, schwenkraum_m=0.0,
                  quellen=["Poly Haven CC0: blue_metal_plate, metal_plate_02, rusty_metal_02; CC0-Originalset lack_gruen (green_metal_rust)"],
                  textur_quelle="fab-angeglichen:lack_gruen+blue_metal_plate+metal_plate_02 (Original mat_rahmen_*/mat_fluegel_* nur lokal, Lizenz offen; Ton am alten Spielbild 95/99/101, 58/58/51, 47/48/55), Rost cc0:rusty_metal_02")
    if zust == "zerstoert":          # linker Fluegel aus der Schiene gesprungen: unten nach innen gerutscht, oben verkantet; rechter halb offen
        mk = ({}, 0); a = math.radians(rng.uniform(4, 7))
        L.xform(mk, np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1.0]]), (-0.15, -0.02, 0.0))
        mk = ({}, 0); R.xform(mk, None, (0.06, 0.0, 0.0))           # nur einen Spalt aufgedrueckt (BB1 17.12.: "wirkt nur geoeffnet")
        cx, cy = rng.uniform(-0.25, 0.1), rng.uniform(0.75, 1.05)       # Einschlag: grosse eingedrueckte Mulde ueber beide Fluegel + Nebenbeulen
        beul = [(cx, cy, 0.42, 0.085)] + [(cx + rng.uniform(-0.5, 0.5), rng.uniform(0.3, 1.5), rng.uniform(0.1, 0.18), rng.uniform(0.02, 0.035)) for _ in range(3)]
        for B, t in ((L, pt["blatt"]), (R, pt["blatt2"])):
            mk = ({}, 0); B.xform(mk, None, t)
            for d in B.prims.values():                                   # Verformung in Weltlage, Normalen grob zur Mulde gekippt
                P_ = np.array(d["P"], np.float64)
                if not len(P_): continue
                dz = np.zeros(len(P_)); gx = np.zeros(len(P_)); gy = np.zeros(len(P_))
                for (bx, by, br, bt) in beul:
                    e = np.exp(-((P_[:, 0] - bx) ** 2 + (P_[:, 1] - by) ** 2) / (2 * br * br)) * bt
                    dz -= e; gx += e * (P_[:, 0] - bx) / (br * br); gy += e * (P_[:, 1] - by) / (br * br)
                P_[:, 2] += dz; d["P"] = [tuple(q) for q in P_]
                N_ = np.array(d["N"], np.float64); fz = np.abs(N_[:, 2]) > 0.7
                N_[fz, 0] -= gx[fz] * np.sign(N_[fz, 2]); N_[fz, 1] -= gy[fz] * np.sign(N_[fz, 2])
                N_ /= np.linalg.norm(N_, axis=1, keepdims=True) + 1e-9; d["N"] = [tuple(q) for q in N_]
            for k_, d in B.prims.items():
                if k_ in M.prims:
                    o = len(M.prims[k_]["P"])
                    for key in ("P", "N", "T", "C", "S"): M.prims[k_].setdefault(key, []).extend(d.get(key, []))
                    M.prims[k_]["I"].extend([i + o for i in d["I"]])
                else: M.prims[k_] = d
            M.cols.extend(B.cols)
        M.einpassen((-1.0, 0.0, -0.5), (1.0, 2.0, 0.5))
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="Einschlag: beide Fluegel tief eingedrueckt, linker aus der Laufschiene gesprungen und verkantet, rechter einen Spalt aufgedrueckt"))
    os.environ["LS_COLNAME"] = "-col"
    T = 2.4; ks = [0.0, 0.25, 0.5, 0.75, 1.0]; weg = WEG
    def kan(n, sg, rev):
        v = [(sg * weg * (1 - math.cos(math.pi * k)) / 2 + 0.0, 0.0, zfl) for k in ks]
        return dict(node=n, path="translation", values=v[::-1] if rev else v)
    anims = [dict(name="open", times=[k * T for k in ks], kanaele=[kan("blatt", -1, False), kan("blatt2", 1, False)]),
             dict(name="close", times=[k * T for k in ks], kanaele=[kan("blatt", -1, True), kan("blatt2", 1, True)])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": L, "blatt2": R}, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="schieben", fahrweg_x=round(weg, 3)))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    ls = A._arg(2, list(LAGEN)); zs = A._arg(3, ZUSTAENDE)
    for l in ls:
        for z in zs:
            r = baue(l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    r = baue("mitte", "heil", OUT, grund=True); log.append(r); print(r["name"])
    json.dump(log, open(os.path.join(OUT, "p45_log.json"), "w"), indent=1)
