"""P51 Rolltore im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster;
BB1-Reihenfolge Punkt 5 "rostige Rolltore"; Master v19 Kap. 04d). Vorlage alt_referenz/ls_block_rolltor_<3x3|4x3|5x4|7x4>_mitte.jpg:
dunkler, fast schwarz-blauer Lamellenpanzer mit grossen Rostflecken, dunkle Fuehrungsschienen. Bauweise/Animation/Kurbel aus p30
(Haken NAME_FN), Panzer-Material hier: worn_shutter (Poly Haven CC0) navy getoent + grossflaechiger Rost auch im heilen Zustand (Lord 18:35).
IDs: ls_block_rolltor_<w>x<h> (= mitte heil, alte Grund-ID) und ls_block_rolltor_<w>x<h>_<mitte|vorn|hinten>[_zustand]; alte Sonderformen
_ausgerissen = zerstoert (gleiche Geometrie), _halboffen bleibt vorerst alt."""
import os, sys, json, shutil
import p30_rolltor as R
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p51"
GROESSEN = [(3, 3), (4, 3), (5, 4), (7, 4)]
R.VARIANTEN["altnavy"] = dict(scan="worn_shutter", kachel=1.37, n=29, tint=(34, 40, 56), alt="worn_shutter", alt_kachel=1.37, alt_n=29, bauch=0.007, dicke=0.0012, fenster=0)
_mats0 = R.mats


def mats(v, zust):
    m = _mats0(v, zust)
    if v != "altnavy": return m
    r = {"heil": 0.42, "verwittert": 0.55, "beschaedigt": 0.6, "zerstoert": 0.75}[zust]   # alt: dunkles Anthrazit-Navy, Rost nur als braune Schleier
    m["panzer"] = PH.mat("worn_shutter", 1.37, name="ls_rolltor_alt_panzer_%s" % zust, tint=(30, 33, 44), dunkel=0.55, rough_add=0.3,
                         rost_von="rusty_metal_02", rost=r, rost_fein=1, rost_ton=0.6)
    m["unten"] = [PH.mat("worn_shutter", 1.37, name="ls_rolltor_alt_panzer_%s_u%d" % (zust, k), tint=(30, 33, 44), dunkel=d_ * 0.7, rough_add=0.3,
                         rost_von="rusty_metal_02", rost=min(1.0, r + r_), rost_fein=1, rost_ton=0.45, n=512) for k, (d_, r_) in enumerate(((0.62, 0.3), (0.72, 0.2), (0.8, 0.1)))]
    m["blende"] = PH.mat("blue_metal_plate", 2.5, name="ls_rolltor_alt_blende_%s" % zust, n=512, tint=(28, 31, 40), dunkel=0.6, rost_von="rusty_metal_02", rost=r * 0.7, rost_fein=2, rost_ton=0.65)
    m["schiene"] = PH.mat("metal_plate_02", 2.0, name="ls_rolltor_alt_schiene_%s" % zust, n=256, tint=(44, 46, 50), dunkel=0.7, rough_add=0.2, rost_von="rusty_metal_02", rost=r * 0.6, rost_fein=2, rost_ton=0.5)
    m["alu"] = PH.farbe("ls_rolltor_alt_endleiste", (58, 60, 62), rough=0.6, metal=1.0)   # alt: dunkle verzinkte Endleiste, nicht blank
    return m


R.mats = mats
R.NAME_FN = lambda v, w, h, lage, zust: "ls_block_rolltor_%dx%d_%s%s" % (w, h, lage, "" if zust == "heil" else "_" + zust)

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    gs = [tuple(map(int, g.split("x"))) for g in R._arg(2, ["%dx%d" % g for g in GROESSEN])] if len(sys.argv) > 2 else GROESSEN
    for (w, h) in gs:
        for l in R.LAGEN:
            for z in R.ZUSTAENDE:
                r = R.baue("altnavy", w, h, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        R.NAME_FN, alt = (lambda v, w, h, lage, zust: "ls_block_rolltor_%dx%d" % (w, h)), R.NAME_FN
        log.append(R.baue("altnavy", w, h, "mitte", "heil", OUT)); R.NAME_FN = alt
        if (w, h) == (4, 3):          # alte Sonderform _ausgerissen = zerstoert
            for l in ("", "_mitte", "_vorn", "_hinten"):
                src = os.path.join(OUT, "ls_block_rolltor_4x3_%s_zerstoert.glb" % (l[1:] or "mitte"))
                R.NAME_FN, alt = (lambda v, w, h, lage, zust, l=l: "ls_block_rolltor_4x3%s_ausgerissen" % l), R.NAME_FN
                log.append(R.baue("altnavy", 4, 3, l[1:] or "mitte", "zerstoert", OUT)); R.NAME_FN = alt
    json.dump(log, open(os.path.join(OUT, "p51_log.json"), "w"), indent=1)
