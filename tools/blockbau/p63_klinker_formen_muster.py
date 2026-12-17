"""MUSTER Klinker Halb-, Viertel- und Kronenformen nach Lords Regel oben/unten/links/rechts (Master v19 Kap. 04d/13d).
Vorderseite, Steine und Materialien aus p21. Neu: die Schnittflaechen sind gemauert (Stirn im Verband aus Koepfen und Laeufern, Lager oben/unten
als Steinreihen passend zur Vorderseite), die Mauerabdeckung sitzt nur ueber gefuelltem Teil:
auf halb_unten (Bruestung, halbe Hoehe, volle Breite) und auf den krone_-Formen ueber der eigenen Haelfte; alle anderen Zuschnitte ohne Abdeckung.
NICHT ausgerollt, nicht im Index. Aufruf: python p63_klinker_formen_muster.py <ausgabe>"""
import os, sys, math, zlib
import numpy as np
import glbbau
import p21_wandsets_v2 as W
import p2_ausstattung as p2
from glbbau import Mesh, EXTERN_TEX

C, P = W.C, W.P
HALB = ["halb_unten", "halb_oben", "halb_links", "halb_rechts"]
VIERTEL = ["viertel_ul", "viertel_ur", "viertel_ol", "viertel_or"]
FORMEN = HALB + VIERTEL + ["krone_" + f for f in HALB + VIERTEL]
ZUST = ["heil", "verwittert"]


def material(rng, zust):
    """Wie p21.block() fuer Klinker (gleiche Reihenfolge der Zufallszahlen -> gleiche Frontsteine wie bisher)."""
    D = P.defs("klinker", zust); v = "verwittert" if zust != "heil" else "heil"
    D["SCHNITT"] = C.mat("Bricks097", 1.333, v, (150, 84, 62), name="ls_ziegelwand_" + v, strength=0.6)
    D["KRONE"] = C.mat("Concrete034", 1.0, v, (150, 146, 138), name="ls_mauerabdeckung_" + v, strength=0.6)
    D["INNEN"] = C.mat("Plaster001", 2.0, v, (214, 210, 200), name="ls_innenputz_" + v, strength=0.5); D["HINTER"] = D["SCHNITT"]
    pool = W._steinpool(); boxes = [e[1] for e in pool][:6]
    sel = [pool[k] for k in rng.permutation(len(pool))[:24]]
    D["M"] = [C.crop_mat("Bricks097", bx, "ls_klinker2_%s_%s" % (n, v), 0.24, tint=tn, zust=v) for n, bx, tn, gr in sel]; D["MG"] = [gr for _, _, _, gr in sel]
    nd = [e for e in pool if e[3] != "dunkel" and (e[2] is None or sum(e[2]) >= 285)]
    D["GR"] = [C.crop_mat("Bricks097", nd[(k * 7 + 3) % len(nd)][1], "ls_klinker2_%s_%s" % (nd[(k * 7 + 3) % len(nd)][0], v), 0.24, tint=nd[(k * 7 + 3) % len(nd)][2], zust=v) for k in range(12)]
    D["KERN"] = C.mat("Concrete034", 0.5, v, (116, 108, 96) if v == "heil" else (130, 122, 106), name="ls_moertel_pbr_" + v, rough_add=0.2, strength=0.7)
    D["MD"] = [C.crop_mat("Bricks097", boxes[k % len(boxes)], "ls_klinker_dreck_%d_%s" % (k, v), 0.24, tint=t, zust="verwittert") for k, t in enumerate([(104, 66, 52), (82, 60, 52), (96, 72, 60), (70, 56, 50)])]
    for m_, g in zip(D["M"], D["MG"]): m_.grp = g
    for m_ in D["MD"] + D["GR"]: m_.grp = "dunkel" if m_ in D["MD"] else "normal"
    D["SCHMUTZ"] = 0.25 if v == "heil" else 0.75
    return D


def spiegeln(m, mk):
    """Alles seit der Marke an x = 0 spiegeln (Dreiecke umdrehen, damit die Aussenseite aussen bleibt)."""
    for mt, d in m.prims.items():
        n0 = mk[0].get(mt, 0)
        for i in range(n0, len(d["P"])):
            d["P"][i] = np.array(d["P"][i], float) * (-1, 1, 1); d["N"][i] = np.array(d["N"][i], float) * (-1, 1, 1)
        for t in range(0, len(d["I"]), 3):
            if d["I"][t] >= n0: d["I"][t + 1], d["I"][t + 2] = d["I"][t + 2], d["I"][t + 1]


def stirn(m, D, rng, x_schnitt, seite, y0, y1):
    """Gemauerte Stirnflaeche an der senkrechten Schnittkante x = x_schnitt, Blick nach seite (+1 rechts, -1 links)."""
    mk = m.mark()
    W.REG[0] = (-0.5, 0.5, y0, y1); W.ECK[0] = True
    W.klinker_relief(m, D, rng, lambda x, y: False, lambda x, y: False, y0, y1)
    W.ECK[0] = False
    m.xform(mk, p2.rot_y(math.pi / 2), (0.0, 0.0, 0.0))                      # Front +Z -> +X, Eckverband vorn bei z = +0,5
    if seite < 0: spiegeln(m, mk)
    m.xform(mk, None, (x_schnitt - seite * 0.5, 0.0, 0.0))


def lager(m, D, rng, x0, x1, y, richtung, reihe):
    """Steinlage in der waagrechten Schnittflaeche (Hoehe y; richtung +1 = Oberseite, -1 = Unterseite). Vorderste Reihe = Koepfe der Frontlage."""
    aussen = y - richtung * W.FUGE / 2; innen = aussen - richtung * 0.008
    for k in range(8):
        z1 = 0.4985 - k * 0.125; z0 = max(z1 - 0.115, -0.4985)
        if k == 0: z1 = W.ZC - 0.014                                          # davor liegt schon der Frontstein
        off = 0.125 if (reihe + k) % 2 else 0.0; x = -0.75 + off
        while x < 0.5:
            a, b = max(x, x0), min(x + W.BRICK_L, x1); x += W.BRICK_L + W.FUGE
            if b - a < 0.015: continue
            hell = [i for i, g in enumerate(D["MG"]) if g != "dunkel"]           # nur vereinzelt ein dunkler Stein wie in der Front
            mt = D["M"][int(rng.integers(len(D["M"]))) if rng.random() < 0.08 else hell[int(rng.integers(len(hell)))]]
            m.box(mt, a, b, min(aussen, innen), max(aussen, innen), z0, z1, ch=0.002, col=False)


def bau(form, zust):
    name = "ls_block_wandset_klinker_%s_1x1" % form + ("" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(name.encode()) & 0xFFFFFFF)
    krone = form.startswith("krone_") or form == "halb_unten"; grund = form[6:] if form.startswith("krone_") else form
    x0, x1, y0, y1 = W.REGIONEN[grund]
    lk, rk, uk, ok = x0 > -0.5, x1 < 0.5, y0 > 0.0, y1 < 1.0               # welche Kante ist ein Schnitt in der Zelle
    W.ENDK[0] = W.ZS2[0] = W.ECK[0] = W.WIN_ON[0] = W.GIE[0] = False; W.NOSCH[0] = True; W.SHAPE[0] = None; W.FORM[0] = form
    D = material(rng, zust); m = Mesh()
    remF = remT = lambda x, y: W.outside(x, y)
    # Kern (Moertel/Hintermauerwerk), an den Schnitten hinter die Steine zurueckgesetzt
    ky1 = y1 - (0.03 if krone else 0.008 if ok else 0.0)
    W.REG[0] = (x0 + 0.01 * lk, x1 - 0.01 * rk, y0 + 0.008 * uk, ky1)
    DK = dict(D, KRONE=D["KERN"]) if ok or krone else D
    W.kern(m, DK, "klinker", ky1, remF, remT, True, form)
    m.cols = [("box", (x0, x1, y0, y1, -0.5, W.ZC))]
    W.REG[0] = (x0, x1, y0, y1)
    W.klinker_relief(m, D, rng, remF, remT, y0, y1)
    if rk: stirn(m, D, np.random.default_rng(zlib.crc32((name + "r").encode())), x1, 1, y0, y1)
    if lk: stirn(m, D, np.random.default_rng(zlib.crc32((name + "l").encode())), x0, -1, y0, y1)
    r2 = np.random.default_rng(zlib.crc32((name + "h").encode()))
    if ok and not krone: lager(m, D, r2, x0, x1, y1, 1, int(round(y1 * 12)) - 1)
    if uk: lager(m, D, r2, x0, x1, y0, -1, int(round(y0 * 12)))
    if krone:                                                               # Abdeckung nur ueber der eigenen Haelfte, Ueberstand am freien Ende
        a, b = x0 - 0.014 * lk, x1 + 0.014 * rk
        m.box(D["KRONE"], a, b, y1 - 0.03, y1, -0.5, 0.514, ch=0.007, col=False)
        m.box(D["KERN"], a + 0.01 * lk, b - 0.01 * rk, y1 - 0.034, y1 - 0.03, -0.5, 0.49, ch=0.0, col=False)
    W.REG[0] = (-0.5, 0.5, 0.0, 1.0)
    P.fertig(name, m)


def lauf():
    for f in FORMEN:
        for z in ZUST: bau(f, z)


if __name__ == "__main__":
    out = os.path.abspath(sys.argv[1]); os.makedirs(out, exist_ok=True); P.OUT = out
    EXTERN_TEX["dir"] = os.path.join(out, "tex"); os.makedirs(EXTERN_TEX["dir"], exist_ok=True)
    glbbau.ATLAS["var"] = False
    glbbau.ATLAS["modus"] = "sammeln"; lauf(); P.LOG.clear(); W._RECENT.clear()
    glbbau.ATLAS["modus"] = "nutzen"; lauf()
    print(len(P.LOG), "Bloecke")
