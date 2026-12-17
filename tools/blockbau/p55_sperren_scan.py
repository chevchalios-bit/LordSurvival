"""BB2 p55 Stufe 2: Betonsperren aus CC0-Scans (Poly Haven concrete_road_barrier / _02) -> Block-GLBs.

Stufe 1 (p55_scan_bake.py, bpy) legt je Scan in <roh>/<a|b>/ ab: ganz/abplatzer/bruch.npz, nor.png, orm.png, <farbe>_<zustand>_alb.png.
Aufruf: python3 tools/blockbau/p55_sperren_scan.py <roh> <ausgabeordner>
IDs: ls_block_sperre_beton_<trapez|klotz>_<farbe>_2x1_<mitte|vorn|hinten>[_zustand]  (Master v19 Kap. 04d)."""
import os, sys, io, json, math, zlib
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from glbbau import Mesh, Mat, write_glb
import phmat as PH

ROH, OUT = sys.argv[1], sys.argv[2]
os.makedirs(OUT, exist_ok=True)
SCANS = {"trapez": ("a", "concrete_road_barrier", ["schwarzweiss", "rotweiss"]), "klotz": ("b", "concrete_road_barrier_02", ["grau", "gelbschwarz"])}
GEO = {"heil": "ganz", "verwittert": "ganz", "beschaedigt": "abplatzer", "zerstoert": "bruch"}
_C = {}


def jpg(pfad, n, q=88):
    key = (pfad, n)
    if key not in _C:
        im = Image.open(pfad).convert("RGB")
        if im.size[0] != n: im = im.resize((n, n), Image.LANCZOS)
        b = io.BytesIO(); im.save(b, "JPEG", quality=q); _C[key] = b.getvalue()
    return _C[key]


def scan_mat(d, farbe, zust):
    m = Mat("ls_sperre_%s_%s_%s" % (os.path.basename(d), farbe, zust), "x",
            custom=(jpg(os.path.join(d, "%s_%s_alb.png" % (farbe, zust)), 2048), jpg(os.path.join(d, "nor.png"), 2048, 92), jpg(os.path.join(d, "orm.png"), 1024)),
            metal=1.0, rough=1.0, uv=1.0)
    m.noatlas = True
    return m


def bruch_mat(zust):
    m = PH.mat("concrete_wall_007", 1.0, name="ls_sperre_bruchflaeche_%s" % ("frisch" if zust == "beschaedigt" else "alt"), n=1024, metal=0.0,
               tint=(128, 126, 120), dunkel=0.78 if zust == "beschaedigt" else 0.7, rough_add=0.1)
    m.noatlas = True
    return m


def stahl():
    return PH.mat("rusty_metal_02", 1.0, name="ls_sperre_bewehrung", n=256, metal=0.8, dunkel=0.8)


def roh_dreiecke(M, mat, P, N, UV):
    d = M._p(mat); i0 = len(d["P"]); M._bid += 1
    d.setdefault("C", []).extend([M._bid] * len(P)); d.setdefault("S", []).extend([None] * len(P))
    d["P"].extend(map(tuple, P.astype(float))); d["N"].extend(map(tuple, N.astype(float))); d["T"].extend(map(tuple, UV.astype(float)))
    d["I"].extend((np.arange(len(P)) + i0).tolist())


def box_uv(P, N):
    ax = np.argmax(np.abs(N), 1); uv = np.zeros((len(P), 2), np.float32)
    for a, (u, v) in enumerate(((2, 1), (0, 2), (0, 1))):
        k = ax == a; uv[k, 0] = P[k, u]; uv[k, 1] = -P[k, v]
    return uv


FELS = {"findlinge_a": ("fa", 2), "findlinge_b": ("fb", 2), "findlinge": ("fc", 3), "findling": ("fe", 1)}
HOECKER = {"hoecker_a": "ha", "hoecker_b": "hb", "hoecker_c": "hc"}            # Hochnetz aus p57_hoecker_hoch.py (concrete_layers_02)


def baue(form, farbe, zust, lage):
    fels = form in FELS; hoe = form in HOECKER
    if fels: kurz, w = FELS[form]; quelle = "rock_moss_set_02"
    elif hoe: kurz, w = HOECKER[form], 1; quelle = "concrete_layers_02"
    else: (kurz, quelle, _), w = SCANS[form], 2
    d = os.path.join(ROH, kurz)
    z = np.load(os.path.join(d, GEO[zust] + ".npz")); meta = json.loads(str(z["meta"]))
    P = z["P"].copy(); N = z["N"]; UV = z["UV"]; MT = z["MT"]
    tief = float(meta["hi"][1] - meta["lo"][1])                                    # Blender-y = Tiefe
    if fels: tief = min(tief, 1.0)
    zc = {"mitte": 0.0, "vorn": 0.5 - tief / 2 - 0.006, "hinten": -0.5 + tief / 2 + 0.006}[lage]
    P[:, 2] += zc
    if fels: P[:, 1] = np.maximum(P[:, 1], -0.05)                                   # eingesunkener Teil wird unter dem Boden flach (unsichtbar), keine Stauchung
    nm = ("ls_block_sperre_%s_%dx1%s" % (form, w, "" if zust == "heil" else "_" + zust)) if (fels or hoe) else \
        "ls_block_sperre_beton_%s_%s_2x1_%s%s" % (form, farbe, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(nm.encode()))
    M = Mesh(); ms = scan_mat(d, farbe, zust)
    tri_scan = np.where(MT == 0)[0]; tri_br = np.where(MT == 1)[0]
    for (tris, mat, bruch) in ((tri_scan, ms, False), (tri_br, None, True)):
        if len(tris) == 0: continue
        idx = (tris[:, None] * 3 + np.arange(3)[None, :]).ravel()
        uv = box_uv(P[idx], N[idx]) if bruch else UV[idx]
        roh_dreiecke(M, mat or bruch_mat(zust), P[idx], N[idx], uv)
    if zust == "zerstoert" and hoe:                                                 # Kopf ab: Bewehrungsstummel aus der Bruchflaeche
        st = stahl(); yb = float(meta["kopf_y"])
        for (dx, dz) in ((-0.1, -0.1), (0.1, -0.1), (-0.1, 0.1), (0.1, 0.1), (0.0, 0.0)):
            M.tube(st, (dx, yb - 0.08, dz), (dx + rng.uniform(-0.05, 0.05), yb + rng.uniform(0.04, 0.14), dz + rng.uniform(-0.04, 0.04)), 0.008, segs=6, col=False)
    if zust == "zerstoert" and not fels and not hoe:                                # Bewehrung ragt aus der Bruchflaeche von Stueck A
        bx = float(meta["bruch_x"]); st = stahl(); h = float(meta["hi"][2])
        for (yy, zz) in ((0.12, 0.6), (0.12, -0.6), (0.5, 0.4), (0.5, -0.4), (0.8, 0.0)):
            y = yy * h; zz_ = zc + zz * tief * 0.5 * 0.7
            if y > h * 0.92: continue
            ln = rng.uniform(0.05, 0.16); kn = rng.uniform(-0.05, 0.03)
            M.tube(st, (bx - 0.06, y, zz_), (bx + ln, y + kn, zz_ + rng.uniform(-0.03, 0.03)), 0.0075, segs=6, col=False)
    # Kollision: ein Quader je Stueck (Bruch: links/rechts der Bruchkante)
    lo, hi = P.min(0), P.max(0)
    if hoe:
        M.cols.append(("box", (lo[0] * 0.8, hi[0] * 0.8, 0.0, hi[1], lo[2] * 0.8, hi[2] * 0.8)))
    elif fels:
        M.cols.append(("box", (lo[0], hi[0], 0.0, hi[1] * 0.92, max(-0.5, lo[2]), min(0.5, hi[2]))))
    elif zust == "zerstoert":
        bx = float(meta["bruch_x"])
        M.cols.append(("box", (lo[0], bx, 0.0, hi[1] * 0.95, zc - tief / 2, zc + tief / 2)))
        M.cols.append(("box", (bx + 0.03, hi[0], 0.0, hi[1] * 0.9, zc - tief / 2, zc + tief / 2)))
    else:
        M.cols.append(("box", (lo[0], hi[0], 0.0, hi[1], zc - tief / 2, zc + tief / 2)))
    M.einpassen((-w / 2, -0.06 if fels else -0.02, -0.5), (w / 2, 1.0, 0.5), rand=0.003)
    extras = dict(funktion="statisch", block_masse=[w, 1, 1], lage=lage, zustand=zust, variante=form if (fels or hoe) else "%s_%s" % (form, farbe), familie="sperre",
                  textur_quelle="cc0:%s (Poly Haven Scan, reduziert, Zustaende gebacken)" % quelle,
                  quellen=["Poly Haven CC0: %s, concrete_wall_007, rusty_metal_02" % quelle],
                  vorlage="Poly Haven %s (Scan, CC0)" % quelle, braucht_strom=False, strom_fallback="keiner", verbrauch_w=0)
    os.environ["LS_COLNAME"] = "-colonly"
    return write_glb(os.path.join(OUT, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    nur = sys.argv[3:]
    for form, (_, _, farben) in SCANS.items():
        if not os.path.isdir(os.path.join(ROH, SCANS[form][0])): continue
        for farbe in farben:
            for zust in ("heil", "verwittert", "beschaedigt", "zerstoert"):
                for lage in ("mitte", "vorn", "hinten"):
                    if nur and not any(n in "%s_%s_%s_%s" % (form, farbe, zust, lage) for n in nur): continue
                    r = baue(form, farbe, zust, lage); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    for form, kurz in HOECKER.items():
        if not os.path.isdir(os.path.join(ROH, kurz)): continue
        for zust in ("heil", "verwittert", "beschaedigt", "zerstoert"):
            if nur and not any(n in "%s_%s" % (form, zust) for n in nur): continue
            r = baue(form, "grau", zust, "mitte"); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    for form, (kurz, w) in FELS.items():
        if not os.path.isdir(os.path.join(ROH, kurz)): continue
        for zust in ("heil", "verwittert", "beschaedigt", "zerstoert"):
            if nur and not any(n in "%s_%s" % (form, zust) for n in nur): continue
            r = baue(form, "natur", zust, "mitte"); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
