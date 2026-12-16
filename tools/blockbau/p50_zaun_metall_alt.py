"""P50 Metall-Ziergitterzaun mit Speerspitzen und Ringen + Metall-Zauntore im ALTEN Look, aufgewertet (Lord 16.12. 17:36
"alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; BB1-Reihenfolge Punkt 4; Master v19 Kap. 04c/04d).
Vorlagen alt_referenz/ls_block_zaun_metall_{gerade,ende,ecke}_1x1.jpg, ls_block_zauntor_metall_{1x1,2x1}_mitte.jpg: anthrazit lackiert,
Vierkantpfosten mit Pyramidenkappe, Unter- und Oberholm (Flachstahl), Rundstaebe mit Speerspitzen ueber dem Oberholm, Ringband.
Gleiche IDs (Grund-ID = mitte heil), dazu _<mitte|vorn|hinten>[_zustand]; Tore animiert ("blatt"/"blatt2", nach aussen), zerstoert
verkantet in der Zelle (Lord 14:07)."""
import os, sys, math, json, zlib
import numpy as np
import phmat as PH
from glbbau import Mesh, write_glb
from p46_stahltuer_alt import merge
from p48_hoftor_eisen_alt import spitze, ring

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p50"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
LAGEN = {"mitte": 0.0, "vorn": 0.455, "hinten": -0.455}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
FORMEN = {"gerade_1x1": ("ls_block_zaun_metall_gerade_1x1", 1), "ende_1x1": ("ls_block_zaun_metall_ende_1x1", 1),
          "ecke_1x1": ("ls_block_zaun_metall_ecke_1x1", 1), "tor_1x1": ("ls_block_zauntor_metall_1x1", 1), "tor_2x1": ("ls_block_zauntor_metall_2x1", 2)}
PF = 0.06; YU, YO, YR, YS = 0.07, 0.84, 0.58, 0.93        # Pfosten, Unterholm, Oberholm, Ringband, Stabspitze


def mats(zust):
    verw = zust != "heil"; r = {"heil": 0.3, "verwittert": 0.5, "beschaedigt": 0.55, "zerstoert": 0.7}[zust]
    return dict(lack=PH.mat("metal_plate_02", 2.0, name="ls_zm_anthrazit_%s" % zust, grau=0.9, dunkel=0.32, n=1024, metal=0.35, rough_add=0.2,
                            rost_von="rusty_metal_02", rost=r, rost_fein=5, rost_ton=0.55),
                beschlag=PH.mat("metal_plate_02", 2.0, name="ls_zm_beschlag", n=256, grau=0.8, dunkel=0.7, metal=1.0))


def feld(M, m, x0, x1, zust, rng, ringe=True):
    """Zaunfeld lokal in der Ebene z=0 von x0 bis x1 (ohne Pfosten)."""
    mat = m["lack"]
    for y in (YU, YO):
        M.box(mat, x0, x1, y - 0.02, y + 0.02, -0.006, 0.006, ch=0.002, col=False)
    n = max(2, int(round((x1 - x0) / 0.115)))
    xs = [x0 + (i + 0.5) * (x1 - x0) / n for i in range(n)]
    for i, x in enumerate(xs):
        if zust in ("beschaedigt", "zerstoert") and rng.random() < (0.07 if zust == "beschaedigt" else 0.15): continue
        dz = rng.uniform(0.02, 0.05) * (1 if rng.random() < 0.5 else -1) if zust in ("beschaedigt", "zerstoert") and rng.random() < 0.2 else 0.0
        M.tube(mat, (x, YU - 0.06, 0), (x, YR, dz), 0.008, segs=8, col=False); M.tube(mat, (x, YR, dz), (x, YS, 0), 0.008, segs=8, col=False)
        spitze(M, mat, x, YS, 0.0, 0.009, 0.055)
        if ringe and i < len(xs) - 1: ring(M, mat, (x + xs[i + 1]) / 2, YR, 0.04, 0.005, n=12)
    M.cols.append(("box", (x0, x1, 0.0, YS, -0.03, 0.03)))


def pfosten(M, m, x, z, h=1.0):
    mat = m["lack"]
    M.box(mat, x - PF / 2, x + PF / 2, -0.02, h - 0.08, z - PF / 2, z + PF / 2, ch=0.004)
    M.box(m["beschlag"], x - 0.05, x + 0.05, -0.02, 0.0, z - 0.05, z + 0.05, ch=0.002, col=False)            # Fussplatte
    spitze(M, mat, x, h - 0.08, z, PF / 2 * 0.8, 0.05)


def baue(form, lage, zust, out, grund=False):
    idb, w = FORMEN[form]; zf = LAGEN[lage]
    nm = idb if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((form, lage, zust)).encode()))
    m = mats(zust); M = Mesh()
    extras = dict(block_masse=[w, 1, 1], lage=lage, zustand=zust, variante="anthrazit", form=form, remaster_von_alt=True, funktion="statisch",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, quellen=["Poly Haven CC0: metal_plate_02, rusty_metal_02"],
                  textur_quelle="fab-angeglichen:metal_plate_02 (Original mat_lack_anthrazit/mat_verzinkt bzw. ls_r3_lack_anthrazit nur lokal, Lizenz offen), Rost cc0:rusty_metal_02")
    if form.startswith("tor"):
        xp = w / 2 - PF / 2 - 0.005
        for sg in (-1, 1): pfosten(M, m, sg * xp, zf, 1.0)
        xh = xp - PF / 2 - 0.012
        fl = [("blatt", -xh, 1)] if w == 1 else [("blatt", -xh, 1), ("blatt2", xh, -1)]
        L = (2 * xh - 0.01) if w == 1 else (xh - 0.006)
        auf = 1 if lage != "vorn" else -1; parts = {}; pt = {}
        for (n_, x0, sg) in fl:
            B = Mesh(); a, b = sorted((0.0, sg * L))
            feld(B, m, a, b, zust, rng)
            for xr in (a + 0.012, b - 0.012): B.box(m["lack"], xr - 0.012, xr + 0.012, YU - 0.03, YO + 0.03, -0.008, 0.008, ch=0.002, col=False)
            for yb in (0.2, 0.75): B.tube(m["beschlag"], (sg * -0.008, yb, 0), (sg * -0.008, yb + 0.08, 0), 0.013, segs=8, col=False)
            if sg < 0 or w == 1: B.box(m["beschlag"], (b - 0.06) if sg > 0 else (a + 0.0), (b) if sg > 0 else (a + 0.06), 0.5, 0.58, 0.006, 0.02, ch=0.002, col=False)
            parts[n_] = B; pt[n_] = [x0, 0.0, zf]
        extras.update(oeffnung_licht=[round(2 * xh - 0.02, 3), round(YO, 3)], aufschlag="aussen" if auf > 0 else "innen")
        if zust == "zerstoert":
            for n_, B in parts.items():
                sgn = 1 if n_ == "blatt" else -1
                a = math.radians(rng.uniform(6, 10)); Rz = np.array([[math.cos(-sgn * a), -math.sin(-sgn * a), 0], [math.sin(-sgn * a), math.cos(-sgn * a), 0], [0, 0, 1.0]])
                o = -sgn * auf * math.radians(rng.uniform(15, 30)); Ry = np.array([[math.cos(o), 0, math.sin(o)], [0, 1, 0], [-math.sin(o), 0, math.cos(o)]])
                mk = ({}, 0); B.xform(mk, Ry @ Rz, pt[n_]); merge(M, B)
            M.einpassen((-w / 2, -0.02, -0.5), (w / 2, 1.0, 0.5))
            os.environ["LS_COLNAME"] = "-colonly"
            return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, clips=[], zustand_info="Fluegel aus dem oberen Band, abgesackt und verkantet"))
        os.environ["LS_COLNAME"] = "-col"
        T = 1.2; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
        def kan(n_, sg, rev):
            ang = [-sg * auf * math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
            q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
            return dict(node=n_, path="rotation", values=q[::-1] if rev else q)
        anims = [dict(name="open", times=[k * T for k in ks], kanaele=[kan(n_, sg, False) for (n_, _, sg) in fl]),
                 dict(name="close", times=[k * T for k in ks], kanaele=[kan(n_, sg, True) for (n_, _, sg) in fl])]
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=parts, part_t=pt, anims=anims,
                         extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))
    # Zaunfelder: gerade = Pfosten in der Zellmitte (wie alt), Felder bis an die Zellkanten; ende = Pfosten am +x-Ende; ecke = Eckpfosten
    if form == "gerade_1x1":
        pfosten(M, m, 0.0, zf); P = Mesh(); feld(P, m, -0.5, -PF / 2, zust, rng); feld(P, m, PF / 2, 0.5, zust, rng)
    elif form == "ende_1x1":
        pfosten(M, m, 0.5 - PF / 2 - 0.005, zf); P = Mesh(); feld(P, m, -0.5, 0.5 - PF - 0.005, zust, rng)
    else:
        pfosten(M, m, zf, zf); P = Mesh(); feld(P, m, -0.5, zf - PF / 2, zust, rng)
        Q = Mesh(); feld(Q, m, -0.5, zf - PF / 2, zust, rng)
        mk = ({}, 0); Q.xform(mk, np.array([[0, 0, -1.0], [0, 1, 0], [1.0, 0, 0]]), (0, 0, 0))      # Arm 2 laeuft nach -z, Ebene x = 0
        mk = ({}, 0); Q.xform(mk, None, (zf, 0, zf - zf))
    mk = ({}, 0); P.xform(mk, None, (0, 0, zf)); merge(M, P)
    if form == "ecke_1x1": merge(M, Q)
    if zust == "zerstoert":       # umgedrueckt: Feld schief zur Zellmitte, Pfosten am Fuss geknickt
        a = (1 if zf <= 0 else -1) * math.radians(rng.uniform(10, 16)); mk = ({k: 0 for k in M.prims}, 0)
        Rx = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
        M.xform(mk, None, (0, 0, -zf)); M.xform(mk, Rx, (0, 0, zf))
        M.cols[:] = [("box", (-0.5, 0.5, 0.0, 0.85, -0.5, 0.5))] if form != "ecke_1x1" else M.cols
        extras["zustand_info"] = "umgedrueckt, Staebe fehlen/verbogen"
    M.einpassen((-0.5, -0.02, -0.5), (0.5, 1.0, 0.5), rand=0.0 if zust != "zerstoert" else 0.01) if zust in ("beschaedigt", "zerstoert") else None
    os.environ["LS_COLNAME"] = "-colonly"
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    for f in _arg(2, list(FORMEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        log.append(baue(f, "mitte", "heil", OUT, grund=True))
    json.dump(log, open(os.path.join(OUT, "p50_log.json"), "w"), indent=1)
