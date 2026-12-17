# -*- coding: utf-8 -*-
"""P57 MUSTER Dachrinnen-System, Ergaenzungen zu den Fallrohren aus p41 (Master v19 Kap. 04d/13d). Noch KEIN Ausrollen.
Gleiche Zinkfarbe, Rohrmasse (DN 90, x = 0,35, Vollwand z = -0,44) und Anschlusslagen wie p41:
- fallrohr_bogen_versatz_vollwand: Etagenbogen, unten x = 0,35, oben Muffe bei x = -0,05 (zwei 45-Grad-Boegen)
- fallrohr_bogen_seitlich_vollwand: 90-Grad-Bogen von der Senkrechten zur rechten Zellenseite
- fallrohr_schelle_vollwand: gerades Rohr mit zweiteiliger Rohrschelle (Laschen, Stockschraube, Wandrosette)
- fallrohr_standrohr_vollwand: Guss-Standrohr 62 cm mit Reinigungsoeffnung, Uebergangskappe zum Zinkrohr, Betonkragen mit Kies am Boden
Aufruf: python p57_fallrohr_system_muster.py <ausgabe> [--varianten ...] [--zustaende heil]"""
import math
import numpy as np
import p41_dachrinne as D
from familie import Familie, Teil
from glbbau import Mesh
import cc0mat as C

X, WAND = 0.35, -0.44
# Muster halten das Budget von 8000 Dreiecken: Rohr mit 24 statt 32 Segmenten, Dellenbereich groeber unterteilt
_rohr, _fein = D.rohr, D.verfeinern
D.rohr = lambda *a, **kw: _rohr(*a, **{"segs": 24, **kw})
D.verfeinern = lambda pfad, orte, reich=0.05, schritt=0.012: _fein(pfad, orte, reich, schritt)


def pt(y, x=X, z=WAND): return (x, y, z)


def schelle2(m, k, st, x, y, z=WAND, r=0.047):
    """Zweiteilige Rohrschelle: zwei Halbschalen, seitliche Laschen mit Schrauben, Stockschraube zur Wand mit Rosette."""
    hm = D.halterblech(st); zm = D.zink(st); w = z - 0.06; offen = st == 3
    for anfang, ende in ((0.10, math.pi - 0.10), (math.pi + 0.10, 2 * math.pi - 0.10)):
        if offen and anfang < 1: anfang, ende = 0.9, math.pi - 0.10
        ang = np.linspace(anfang, ende, 13)
        for r0, r1, y0, y1 in ((r, r + 0.004, -0.013, -0.009), (r + 0.004, r + 0.0025, -0.009, 0.009), (r + 0.0025, r, 0.009, 0.013)):
            P = np.array([[(x + rr * math.cos(a), y + yy, z + rr * math.sin(a)) for a in ang] for rr, yy in ((r0, y0), (r1, y1))])
            D.netz(m, hm, P, [[(a * r, yy) for a in ang] for yy in (y0, y1)], np.array([[(math.cos(a), 0, math.sin(a)) for a in ang]] * 2, float))
    for s in (-1, 1):                                            # Laschenpaare mit Spalt und Schraube
        if offen and s > 0: continue
        a, b = sorted((x + s * (r - 0.001), x + s * (r + 0.022)))
        for z0, z1 in ((z - 0.0085, z - 0.0035), (z + 0.0035, z + 0.0085)): D.kiste(m, hm, a, b, y - 0.012, y + 0.012, z0, z1, ch=0.0015)
        D.schraube(m, st, (x + s * (r + 0.012), y, z + 0.0085), (x + s * (r + 0.012), y, z + 0.0135))
    m.tube(zm, (x, y, w + 0.006), (x, y, z - r), 0.0058, segs=10, col=False)                      # Stockschraube
    m.tube(hm, (x, y, z - r - 0.016), (x, y, z - r - 0.001), 0.0105, segs=6, col=False)          # Gewindemuffe
    m.tube(hm, (x, y, w + 0.001), (x, y, w + 0.007), 0.028, segs=20, col=False)                  # Rosette
    D.deckblatt(m, st, [[(x + dx, y + dy, w + 0.0072) for dx in (-0.012, 0.012)] for dy in (-0.11, -0.02)], (0, 0, 1))      # Rostfahne


def versatz(m, k, st):
    pfad = D.kurve(pt(0), pt(0.20), ("b", pt(0.29), pt(0.355, X - 0.064)), pt(0.625, X - 0.336), ("b", pt(0.69, -0.05), pt(0.78, -0.05)), pt(0.962, -0.05))
    form = D.rohrform(k, st, [(pt(0.49, 0.15, WAND + 0.045), (0, 0, -1)), (pt(0.12, X + 0.045), (-1, 0, 0))])
    D.fallrohr(m, k, pfad, form)
    D.muffe(m, st, -0.05, WAND, 0.962)
    D.wulstring(m, st, X, WAND, 0.035)
    for q in (pt(0.215), pt(0.75, -0.05)): D.loetwulst(m, pfad, q, form)
    schelle2(m, k, st, X, 0.11); schelle2(m, k, st, -0.05, 0.87)


def seitlich(m, k, st):
    # von oben nach rechts: beginnt senkrecht (rohr braucht am Anfang eine Richtung quer zu x)
    pfad = D.kurve(pt(1, 0.05), pt(0.62, 0.05), ("b", pt(0.35, 0.05), pt(0.35, 0.32)), pt(0.35, 0.5))
    form = D.rohrform(k, st, [(pt(0.72, 0.05, WAND + 0.045), (0, 0, -1)), (pt(0.305, 0.36), (0, 1, 0))])
    orte = getattr(form, "orte", [])
    if orte: pfad = D.verfeinern(pfad, orte)
    D.rohr(m, D.zink(st), pfad, 0.045, 0.004, form=form, loch=D.rissloch(k, st, 0.35), abw=(D.flaeche("rohr", st), lambda p, b: b + 0.1))
    D.rohr(D.KOL, D.kmat(), D.kduenn(pfad), 0.045, 0.004, form=form, segs=8, naht=False, kappen=False)
    D._rohrbox(m, pfad)
    m.tube(D.zink(st), pt(0.35, 0.438), pt(0.35, 0.5), 0.0478, segs=32, caps=False, col=False)     # Steckmuffe am Austritt
    schelle2(m, k, st, 0.05, 0.80)


def schelle_gerade(m, k, st):
    form = D.rohrform(k, st, [(pt(0.82, X, WAND + 0.045), (0, 0, -1)), (pt(0.18, X + 0.045), (-1, 0, 0))])
    pfad = D.kurve(pt(0), pt(1))
    D.fallrohr(m, k, pfad, form, ref=0.588)
    schelle2(m, k, st, X, 0.60)
    D.drehkoerper(m, D.zink(st), X, WAND, [(0.004, 0.045), (0.006, 0.0478), (0.062, 0.0478), (0.070, 0.045)])
    D.wulstring(m, st, X, WAND, 0.011, r=0.0468); D.wulstring(m, st, X, WAND, 0.058, r=0.0468)
    D.wulstring(m, st, X, WAND, 0.588 - 0.022)                  # Wulst ueber der Schelle: traegt das Rohr


def standrohr(m, k, st):
    guss = C.flach(((62, 65, 68), (66, 62, 58), (74, 58, 46), (86, 56, 38))[st], "ls_standrohr_guss%d" % st, 0.55 + 0.1 * st, 0.6 - 0.12 * st)
    beton = C.mat("Concrete034", 1.0, "verwittert", tint=(150, 146, 138), name="ls_standrohr_kragen", strength=0.8)
    Z = WAND
    profil = [(0.0, 0.066), (0.055, 0.066), (0.06, 0.057), (0.555, 0.057), (0.56, 0.066), (0.625, 0.067), (0.632, 0.063)]
    form = D.rohrform(k, st, [(pt(0.45, X, Z + 0.057), (0, 0, -1)), (pt(0.84, X + 0.045), (-1, 0, 0))])
    D.drehkoerper(m, guss, X, Z, profil, segs=28)
    D.drehkoerper(D.KOL, D.kmat(), X, Z, [(0.0, 0.066), (0.56, 0.058), (0.63, 0.066)], segs=8)
    # Uebergangskappe (Zink): Kegel vom Standrohr auf das Fallrohr
    D.drehkoerper(m, D.zink(st), X, Z, [(0.622, 0.0715), (0.634, 0.0715), (0.668, 0.049), (0.69, 0.0478), (0.694, 0.045)])
    D.fallrohr(m, k, D.kurve(pt(0.63), pt(1)), form, ref=0.90)
    schelle2(m, k, st, X, 0.90)
    schelle2(m, k, st, X, 0.50, r=0.0585)
    # Reinigungsoeffnung
    D.kiste(m, guss, X - 0.034, X + 0.034, 0.17, 0.33, Z + 0.04, Z + 0.064, ch=0.004)
    if st == 3:
        D.kiste(m, D.gummi(), X - 0.024, X + 0.024, 0.182, 0.318, Z + 0.063, Z + 0.065); D.laubrest(m, k, X, Z + 0.062, 0.20, 4)
    else:
        D.kiste(m, guss, X - 0.028, X + 0.028, 0.178, 0.322, Z + 0.063, Z + 0.069, ch=0.002)
        for y in (0.193, 0.307): D.schraube(m, st, (X, y, Z + 0.069), (X, y, Z + 0.074))
    # Kragen am Boden (bleibt in der Zelle: Wand bei z = -0,5) und Kies
    ang = np.linspace(0, 2 * math.pi, 25)
    ring = lambda r, y: [(min(X + r * math.cos(a), 0.499), y, max(Z + r * math.sin(a), -0.499)) for a in ang]
    for (r0, y0), (r1, y1) in (((0.135, 0.0), (0.122, 0.024)), ((0.122, 0.024), (0.068, 0.034))):
        a0, a1 = ring(r0, y0), ring(r1, y1)
        for i in range(24):
            m.quad(beton, a0[i], a0[i + 1], a1[i + 1], a1[i], hint=(math.cos(ang[i]), 2.0, math.sin(ang[i])))
    kies = [C.flach(f, "ls_kies%d" % i, 0.95, 0.0, n=8) for i, f in enumerate(((112, 106, 96), (84, 78, 70), (136, 128, 114)))]
    for i in range(70):
        a = k.rng.uniform(0, 2 * math.pi); r = k.rng.uniform(0.13, 0.22); g = k.rng.uniform(0.006, 0.016)
        x, z = min(X + r * math.cos(a), 0.485), max(Z + r * math.sin(a), -0.485)
        D.kiste(m, kies[i % 3], x - g, x + g, 0.0, g * 0.9, z - g * 0.8, z + g * 0.8, ch=g * 0.35)
    if st: D.laubrest(m, k, X - 0.07, Z + 0.08, 0.04, 2 * st)
    m.cols.append(("box", (0.283, 0.417, 0.0, 1.0, -0.499, Z + 0.068)))


BAU = {"fallrohr_bogen_versatz_vollwand": versatz, "fallrohr_bogen_seitlich_vollwand": seitlich,
       "fallrohr_schelle_vollwand": schelle_gerade, "fallrohr_standrohr_vollwand": standrohr}
FAM = Familie("ls_block", varianten=list(BAU), groessen=["1x1"], lagen=(), tiefe=1.0, id_muster="{praefix}_{variante}_{groesse}{_zust}",
              funktion="statisch", quellen=["ambientCG CC0 (Metal027, Concrete034)", "eigene Texturen"])
_KOLL = {}


@FAM.bauen
def baue(k):
    D.KOL = _KOLL[k.id] = Mesh(); D.LEICHT = False
    m = Mesh(); BAU[k.variante](m, k, D.STUFE[k.zust])
    return Teil(m, extras=dict(textur_quelle=D.QUELLE, muster="p57"))


_block = FAM.block


def _block_mit_netz(variante, groesse, lage, zust, out):
    D.glbbau.EXTERN_TEX["dir"] = D.os.path.join(out, "tex")
    res = _block(variante, groesse, lage, zust, out)
    datei = D.os.path.join(out, res["name"] + ".glb")
    D.schreibe_kollision(datei, _KOLL.pop(res["name"])); res["bytes"] = D.os.path.getsize(datei)
    return res


FAM.block = _block_mit_netz

if __name__ == "__main__":
    raise SystemExit(FAM.main())
