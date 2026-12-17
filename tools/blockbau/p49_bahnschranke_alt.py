"""P49 Bahnuebergangs-Schranke mit Lichtzeichen im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10";
Skill ls-block-remaster; BB1-Reihenfolge Punkt 3; Master v19 Kap. 04d). Vorlage alt_referenz/ls_block_bahnuebergang_schranke_<2|3|4>m_1x1_mitte.jpg:
weisser Antriebssaeule (Beton/Stahl, rotes Warnband) auf Betonplatte, schwarzer Antriebskasten seitlich, rot-weisser Baum, Mast mit
schwarzem Lichtzeichen (zwei rote Leuchten).
Alt lag der Baum quer zur Zelle (0,68 x 2,49 x 3,3 m auf "1x1"); neu im Blockraster: Saeule in der ersten Zelle, Baum laeuft in +x
ueber L Zellen -> block_masse [1+L, 3, 1] (alt_masse_m in extras). Gleiche IDs, Lagen _mitte/_vorn/_hinten, 4 Zustaende.
Baum "blatt" dreht um z nach oben (open/close), Leuchten als Knoten lampe_1/lampe_2 (an = blinken, Spiel schaltet), Strom 250 W, ohne
Strom von Hand."""
import os, sys, math, json, zlib
import numpy as np
import phmat as PH
from glbbau import Mesh, write_glb
from p46_stahltuer_alt import merge

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p49"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
LAENGEN = [2, 3, 4]
LAGEN = {"mitte": 0.0, "vorn": 0.19, "hinten": -0.19}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
SB, SH = 0.36, 1.1          # Saeule
YA = 0.95                    # Baumachse


def mats(zust):
    verw = zust != "heil"; r = {"heil": 0.3, "verwittert": 0.5, "beschaedigt": 0.55, "zerstoert": 0.7}[zust]
    return dict(weiss=PH.mat("blue_metal_plate", 2.5, name="ls_bue_weiss_%s" % zust, tint=(214, 212, 204), grau=0.7, dunkel=0.92, n=1024, metal=0.0,
                             rough_add=0.3, flach=0.35, rost_von="rusty_metal_02", rost=r * 0.9, rost_fein=5, rost_ton=0.6),
                rot=PH.mat("blue_metal_plate", 2.5, name="ls_bue_rot_%s" % zust, tint=(168, 30, 26), grau=0.0, dunkel=0.9, n=512, metal=0.0, rough_add=0.25,
                           flach=0.3, rost_von="rusty_metal_02", rost=r * 0.6, rost_fein=4, rost_ton=0.6),
                schwarz=PH.mat("metal_plate_02", 2.0, name="ls_bue_schwarz%s" % ("_alt" if verw else ""), n=512, grau=0.9, dunkel=0.22, metal=0.3,
                               rough_add=0.2, rost_von="rusty_metal_02", rost=r * 0.6, rost_fein=4, rost_ton=0.55),
                mast=PH.mat("metal_plate_02", 2.0, name="ls_bue_mast", n=256, grau=0.9, dunkel=0.75, metal=1.0, rost_von="rusty_metal_02", rost=r * 0.4, rost_fein=4, rost_ton=0.6),
                beton=PH.mat("concrete", 4.0, name="ls_bue_platte", n=512, metal=0.0, dunkel=0.75),
                glas=PH.farbe("ls_bue_signal_rot", (120, 14, 10), rough=0.15, metal=0.0))


def saeule(M, m, x0, zf, zust, rng):
    xc = x0 + 0.5
    M.box(m["beton"], xc - 0.32, xc + 0.32, 0.0, 0.08, zf - 0.3, zf + 0.3, ch=0.012)
    M.box(m["weiss"], xc - SB / 2, xc + SB / 2, 0.08, SH, zf - SB / 2, zf + SB / 2, ch=0.01)
    M.box(m["rot"], xc - SB / 2 - 0.003, xc + SB / 2 + 0.003, 0.34, 0.44, zf - SB / 2 - 0.003, zf + SB / 2 + 0.003, ch=0.004, col=False)
    M.box(m["weiss"], xc - SB / 2 - 0.01, xc + SB / 2 + 0.01, SH, SH + 0.02, zf - SB / 2 - 0.01, zf + SB / 2 + 0.01, ch=0.004, col=False)
    xa = xc + SB / 2                                                                            # Antriebskasten seitlich (+x)
    M.box(m["schwarz"], xa, xa + 0.11, YA - 0.27, YA + 0.1, zf - 0.15, zf + 0.15, ch=0.01, col=False)
    M.box(m["schwarz"], xa + 0.11, xa + 0.13, YA - 0.24, YA + 0.07, zf - 0.13, zf + 0.13, ch=0.004, col=False)
    # Mast mit Lichtzeichen (zwei rote Leuchten mit Schute, Blick nach +z und -z)
    M.tube(m["mast"], (xc, SH + 0.02, zf), (xc, 2.06, zf), 0.035, segs=12, col=False)
    kipp = math.radians(rng.uniform(8, 14)) if zust == "zerstoert" else 0.0
    mk = M.mark()
    M.box(m["schwarz"], xc - 0.11, xc + 0.11, 2.04, 2.48, zf - 0.07, zf + 0.07, ch=0.012, col=False)
    lampen = []
    for sz in (1, -1):
        for (y, nr) in ((2.36, 1), (2.16, 2)):
            M.tube(m["glas"], (xc, y, zf + sz * 0.07), (xc, y, zf + sz * 0.085), 0.055, segs=16, col=False)
            za, zb = sorted((zf + sz * 0.07, zf + sz * 0.15))                     # Schute ueber der Leuchte
            M.box(m["schwarz"], xc - 0.07, xc + 0.07, y + 0.055, y + 0.065, za, zb, ch=0.0, col=False)
            if sz > 0: lampen.append(dict(name="lampe_%d" % nr, t=(xc, y, zf), extras={"licht": "rot", "modus": "wechselblinken", "zustand": "aus"}))
    if kipp:
        M.xform(mk, None, (-xc, -2.04, -zf)); M.xform(mk, np.array([[math.cos(kipp), -math.sin(kipp), 0], [math.sin(kipp), math.cos(kipp), 0], [0, 0, 1]]), (xc, 2.04, zf))
    M.cols.append(("box", (xc - 0.32, xc + 0.32, 0.0, SH, zf - 0.3, zf + 0.3)))
    return xa + 0.13, lampen


def baum(m, L, zust, rng):
    B = Mesh(); seg = 0.5; x = 0.0; i = 0; ende = L
    if zust == "zerstoert": ende = rng.uniform(0.35, 0.55) * L
    while x < ende - 1e-6:
        x1 = min(ende, x + seg)
        B.box(m["rot"] if i % 2 == 0 else m["weiss"], x, x1, -0.03, 0.03, -0.025, 0.025, ch=0.004 if x1 < ende else 0.0, col=False); x = x1; i += 1
    B.box(m["schwarz"], -0.04, 0.12, -0.06, 0.06, -0.04, 0.04, ch=0.006, col=False)                 # Baumschuh
    if zust == "beschaedigt":
        k = rng.uniform(0.5, 0.75) * L; a = math.radians(rng.uniform(5, 9))
        for d in B.prims.values():
            P = np.asarray(d["P"], float); sel = P[:, 0] > k; P[sel, 1] -= (P[sel, 0] - k) * math.sin(a); d["P"] = [tuple(p) for p in P]
    B.cols.append(("box", (0.0, ende, -0.03, 0.03, -0.025, 0.025)))
    return B, ende


def baue(L, lage, zust, out, grund=False):
    zf = LAGEN[lage]; idb = "ls_block_bahnuebergang_schranke_%dm_1x1" % L
    # alte IDs (Grund + Lagen heil) bleiben; neue Zustands-IDs nach Raster-Regel (B x H, BB1 16.12.)
    nm = idb if grund else ("%s_%s" % (idb, lage) if zust == "heil" else "ls_block_bahnuebergang_schranke_%dm_%dx3_%s_%s" % (L, 1 + L, lage, zust))
    rng = np.random.default_rng(zlib.crc32(repr((L, lage, zust)).encode()))
    w = 1 + L; m = mats(zust); M = Mesh()
    xa, lampen = saeule(M, m, -w / 2, zf, zust, rng)
    Lb = w / 2 - 0.05 - xa
    B, ende = baum(m, Lb, zust, rng)
    extras = dict(block_masse=[w, 3, 1], alt_masse_m=[0.68, 2.49, L + 0.3], lage=lage, zustand=zust, variante="bahn", bauart="bahnuebergang_schranke",
                  remaster_von_alt=True, durchfahrt_m=round(Lb, 2), braucht_strom=zust != "zerstoert", strom_fallback="von_hand",
                  verbrauch_w=250 if zust != "zerstoert" else 0, quellen=["Poly Haven CC0: blue_metal_plate, metal_plate_02, rusty_metal_02, concrete"],
                  textur_quelle="fab-angeglichen:blue_metal_plate+metal_plate_02+concrete (Original mat_beton_platte/mat_warnung_*/mat_lack_schwarz nur lokal, Lizenz offen), Rost cc0:rusty_metal_02")
    if zust == "zerstoert":
        a = math.radians(rng.uniform(5, 10)); mk = ({}, 0)
        B.xform(mk, np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1]]), (xa, YA, zf)); merge(M, B)
        M.einpassen((-w / 2, 0.0, -0.5), (w / 2, 3.0, 0.5))
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, empties=[dict(lampen[0], parent=nm), dict(lampen[1], parent=nm)],
                         extras=dict(extras, funktion="statisch", clips=[], zustand_info="Baum abgebrochen, Lichtzeichen verbogen"))
    os.environ["LS_COLNAME"] = "-col"
    T = 4.0; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [math.radians(85) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(0.0, 0.0, math.sin(a / 2), math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xa, YA, zf]}, anims=anims,
                     empties=[dict(lampen[0], parent=nm), dict(lampen[1], parent=nm)],
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen_hoch"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    for L in [int(x) for x in _arg(2, [str(l) for l in LAENGEN])]:
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(L, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        log.append(baue(L, "mitte", "heil", OUT, grund=True))
    json.dump(log, open(os.path.join(OUT, "p49_log.json"), "w"), indent=1)
