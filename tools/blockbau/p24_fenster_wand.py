"""P24 Fenster-in-Wand-Bloecke (Block-Bauer 16.12.2026, Koordinator-Vorgabe): ein Fensterblock ERSETZT einen Wandblock.
Laibung, Sturz, Bruestung, Fensterbank aussen = Wandmaterial (Klinker bzw. Stahlbeton, gleicher Atlas/Shader wie die Nachbarn), nur Blendrahmen (6,5 cm) und Fluegel
sind Holz oder PVC und sitzen ca. 1/3 der Wanddicke hinter der Aussenflaeche (z = 0,17). Innen Fensterbank. 4 Bauarten x 2 Rahmen x 6 Glaszustaende je Wandart.
Aufruf: python p24_fenster_wand.py <ausgabeordner> klinker|stahlbeton      (erzeugt den kompletten Wandsatz neu, damit der Atlas gleich bleibt)
ID: ls_block_wandset_<art>_fenster_<holz|pvc>_<einfluegel|sprossen|oberlicht|fest>_1x1[_<zustand>]"""
import os, sys
import p21_wandsets_v2 as W
import p18_wandsets as P18
import p22_fenster as F
import glbbau
from glbbau import write_glb

GEO = (-0.355, 0.355, 0.165, 0.835); ZOFF = 0.17
STILE = ("einfluegel", "sprossen", "oberlicht", "fest")
GLASZ = F.ZUSTAENDE
WANDZ = {"heil": "heil", "verschmutzt": "heil", "gesprungen": "heil", "zerbrochen": "heil", "zugenagelt": "heil", "ausgerissen": "zerstoert"}      # Wandzustand unabhaengig vom Glaszustand
EXTRA = {}


def merge(m, wm):
    for mat, d in wm.prims.items():
        dd = m._p(mat); o = len(dd["P"])
        for k in ("P", "N", "T"): dd[k].extend(d[k])
        n = len(d["P"]); dd["C"].extend(list(d.get("C") or [])[:n] + [0] * max(0, n - len(d.get("C") or [])))
        dd["S"].extend(list(d.get("S") or [])[:n] + [None] * max(0, n - len(d.get("S") or [])))
        dd["I"].extend([o + i for i in d["I"]])
    m.cols.extend(wm.cols)


SHOP = {"unten": ((-0.455, 0.455, 0.385, 0.995), (-0.47, 0.47, 0.38, 1.0)), "oben": ((-0.455, 0.455, 0.005, 0.615), (-0.47, 0.47, 0.0, 0.62))}


def hook(m, D, art, zust, name, rng):
    mat, stil, gz = W.FENSTER_MODE[0]
    if mat.startswith("alu"):
        geo = SHOP[stil][0]
        nm, wm, blatts, part_t, anims, extras = F.bauen(mat, "glas", 1, gz, geo=geo, zoff=ZOFF, tag=name, fw=0.05)
    else:
        geo = GEO
        nm, wm, blatts, part_t, anims, extras = F.bauen(mat, stil, 1, gz, geo=GEO, zoff=ZOFF, tag=name)
    merge(m, wm)
    M = F.mats(mat, gz, seed=7)
    if geo[2] > 0.1: m.box(M["SILL"], geo[0] - 0.05, geo[1] + 0.05, geo[2] - 0.005, geo[2] + 0.025, -0.60, 0.08, ch=0.004, col=False)      # Fensterbank innen
    extras = dict(extras, art="fenster_in_wand", wandart=art, rahmen=mat, bauart=stil, glaszustand=gz, ersetzt="wandblock")
    EXTRA[name] = (blatts, part_t, anims, extras)


_orig = P18.fertig
def fertig(name, m):
    if name in EXTRA:
        blatts, part_t, anims, extras = EXTRA[name]
        os.environ["LS_COLNAME"] = "-col" if blatts else "-colonly"
        r = write_glb(os.path.join(P18.OUT, name + ".glb"), name, m, parts=blatts or None, part_t=part_t or None, anims=anims or None, extras=extras)
        os.environ["LS_COLNAME"] = "-colonly"
        P18.LOG.append(r); print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    else: _orig(name, m)
P18.fertig = fertig


def lauf_shop(art):
    for mat in ("alu_silber", "alu_anthrazit"):
        for stil in ("unten", "oben"):
            for gz in GLASZ:
                W.FENSTER_MODE[0] = (mat, stil, gz); W.FEN = SHOP[stil][1]
                W.block(art, "fenster", WANDZ[gz])
    W.FENSTER_MODE[0] = None; W.FEN = P18.FENSTER


def lauf(art):
    for mat in ("holz", "pvc"):
        for stil in STILE:
            for gz in GLASZ:
                W.FENSTER_MODE[0] = (mat, stil, gz)
                W.block(art, "fenster", WANDZ[gz])
    W.FENSTER_MODE[0] = None


if __name__ == "__main__":
    W.FENSTER_HOOK[0] = hook
    W.EXTRA_RUN.append(lauf); W.EXTRA_RUN.append(lauf_shop)
    W.main()
