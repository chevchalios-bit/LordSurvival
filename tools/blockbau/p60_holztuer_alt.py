"""P60 alte Holztueren im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster;
Master v19 Kap. 04d). Vorlagen: block_katalog/tore_bb2/alt_referenz/holztueren/ (BB1 17.12., HERKUNFT.md).
Texturquelle zuerst: Originalsets laut HERKUNFT.md sind Poly-Haven-CC0 -> dieselben Scans in 2K, auf die Messwerte der alten Bilder
angeglichen (Mittelwert-Farbe per tint). Fab-Teile (Lack anthrazit, Beschlag) -> CC0 rusty_metal_02, dunkel matt angeglichen.

kellertuer (alt 1,00 x 2,00 x 0,22): breite rotbraune Kantholz-Zarge (Original weathered_planks rotbraun), Blatt aus 7 senkrechten
  grau-braunen Altholz-Brettern (Original old_planks_02) mit Nut, Nagelkoepfe oben/mitte/unten, schwarzer Schubriegel (Kasten,
  Riegelstange, Knebel nach unten) mit Schliesskloben auf der Zarge, Ringgriff an Rosette darunter, helle Betonschwelle, Schrauben in
  der Zarge. Alte Fehler NICHT uebernommen: offene Zargenenden oben (jetzt Sturz mit Stirnholz), Lage vorn ragte 3 cm aus der Zelle.

Gleiche IDs (ls_block_<tuer>_1x2, _mitte/_vorn/_hinten), Zustaende als neue IDs ..._<lage>_<zustand> (heil = gebraucht).
Knotenvertrag: Wurzel + -col, Blatt "blatt" dreht um die Bandachse (y), Clips open/close, Ruhelage zu. Zerstoert statisch in der Zelle."""
import os, sys, math, json, zlib
import numpy as np
sys.path.insert(0, os.path.dirname(__file__))
import phmat as PH
from glbbau import Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p60"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ARTEN = ["kellertuer"]
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
H = 2.0

# Bauart je Tuer: Zargenbreite ZB (Ansicht), Tiefe ZT, Blattdicke FT, Lagen-Mittelpunkt (in der Zelle)
BAU = {"kellertuer": dict(ZB=0.085, ZT=0.20, FT=0.042, schwelle=0.035, lagen={"mitte": 0.0, "vorn": 0.395, "hinten": -0.395})}
BLATT_K = 0.85        # Kachel Blatt (old_planks_02: 7 Bretter je Kachel -> Brett 0,121 m wie alt)
FUGE_U = 32 / 2048    # erste Brettfuge im Scan (u), aus der Hoehenkarte


def mats(art, zust):
    st = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}[zust]
    # Messwerte alt (HERKUNFT.md / Albedo-Mittel): holz_alt (83,67,53), holz_scheune (89,54,41), beton (133,125,102)
    blatt_t = [(83, 67, 53), (108, 102, 93), (112, 106, 98)][st]             # verwittert: Altholz vergraut silbrig
    zarge_t = [(89, 54, 41), (112, 80, 66), (116, 88, 74)][st]               # Rotbraun bleicht aus
    sfx = ["", "_alt", "_kaputt"][st]
    return dict(
        blatt=PH.mat("old_planks_02", BLATT_K, name="ls_kt_blatt" + sfx, n=1024, metal=0.0, tint=blatt_t, rough_add=0.05 * st),
        blatt_innen=PH.mat("old_planks_02", BLATT_K, name="ls_kt_blatt_innen" + sfx, n=512, metal=0.0, tint=tuple(int(c * 0.9) for c in blatt_t)),
        zarge=PH.mat("weathered_planks", 2.0, name="ls_kt_zarge" + sfx, n=1024, metal=0.0, tint=zarge_t, rough_add=0.05 * st),
        beton=PH.mat("concrete_wall_008", 2.0, name="ls_kt_schwelle", n=512, metal=0.0, tint=(133, 125, 102)),
        eisen=PH.mat("rusty_metal_02", 0.6, name="ls_kt_eisen" + sfx, n=256, metal=0.6, tint=(34, 33, 32), flach=0.55 - 0.2 * min(st, 1), rough_add=0.15,
                     rost_von="rust_coarse_01" if st else None, rost=0.2 * st, rost_fein=3, rost_ton=0.6),
    )


def ring(B, mat, c, R, r, n=14, ebene="xy"):
    pts = []
    for k in range(n + 1):
        a = 2 * math.pi * k / n; d = np.array([math.sin(a) * R, -math.cos(a) * R, 0.0]) if ebene == "xy" else np.array([math.sin(a) * R, 0.0, -math.cos(a) * R])
        pts.append(np.asarray(c) + d)
    for k in range(n): B.tube(mat, pts[k], pts[k + 1], r, segs=6, col=False)


def nagel(B, mat, x, y, z, s=1):
    B.tube(mat, (x, y, z), (x, y, z + s * 0.004), 0.0065, segs=7, col=False)


def zarge(M, m, b, zc, rng):
    ZB, ZT = b["ZB"], b["ZT"]; z0, z1 = zc - ZT / 2, zc + ZT / 2
    for x0 in (-0.5, 0.5 - ZB):
        M.box(m["zarge"], x0, x0 + ZB, b["schwelle"], H - ZB, z0, z1, ch=0.006)
    # Sturz ueber die volle Breite (alte offene Enden geschlossen), Maserung laengs: senkrecht bauen, um 90 Grad drehen
    u0 = 0.7; mk = M.mark(); M.box(m["zarge"], u0 - ZB / 2, u0 + ZB / 2, 0.2, 1.2, z0, z1, ch=0.006)
    M.xform(mk, None, (-u0, -0.7, 0.0)); M.xform(mk, np.array([[0.0, -1, 0], [1, 0, 0], [0, 0, 1]]), (0.0, H - ZB / 2, 0.0))
    # Anschlagleiste (Falz) innen um die Oeffnung, auf der Innenseite des Blatts
    za0, za1 = zc - 0.012 - 0.03, zc - 0.012
    M.box(m["zarge"], -0.5 + ZB, -0.5 + ZB + 0.022, b["schwelle"], H - ZB, za0, za1, ch=0.002, col=False)
    M.box(m["zarge"], 0.5 - ZB - 0.022, 0.5 - ZB, b["schwelle"], H - ZB, za0, za1, ch=0.002, col=False)
    M.box(m["zarge"], -0.5 + ZB, 0.5 - ZB, H - ZB - 0.022, H - ZB, za0, za1, ch=0.002, col=False)
    M.box(m["beton"], -0.5, 0.5, 0.0, b["schwelle"], z0 - 0.0, z1, ch=0.004)    # Betonschwelle
    for x in (-0.5 + ZB / 2, 0.5 - ZB / 2):                                     # Schrauben in der Zarge (vorn)
        for y in (0.35, 0.95, 1.55):
            yy = y + rng.uniform(-0.05, 0.05)
            M.tube(m["eisen"], (x, yy, z1), (x, yy, z1 + 0.003), 0.007, segs=7, col=False)


def blatt(m, b, zust, rng):
    """Blatt lokal: Bandachse x = 0 (links), Blatt nach +x, Aussenseite +z."""
    FT = b["FT"]; bw = 1.0 - 2 * b["ZB"] - 0.006; y0, y1 = b["schwelle"] + 0.008, H - b["ZB"] - 0.004
    B = Mesh(); nb = 7; w_ = bw / nb
    fehlt = {}
    if zust == "beschaedigt": k = int(rng.integers(1, nb - 1)); fehlt[k] = (0.05, rng.uniform(0.35, 0.6))
    if zust == "zerstoert":
        for k in rng.choice(np.arange(1, nb - 1), 2, replace=False): lo = rng.uniform(0.0, 0.5); fehlt[int(k)] = (lo, lo + rng.uniform(0.5, 0.9))
    for k in range(nb):
        slot = int(rng.integers(0, 7)); u0 = (FUGE_U + slot / 7.0) * BLATT_K + 0.006       # Brett zeigt genau ein Scan-Brett
        xa, xb = k * w_, (k + 1) * w_; dx = u0 - xa; dz = rng.uniform(-0.0012, 0.0012)
        teile = [(y0, y1)]
        if k in fehlt:
            a, c = fehlt[k]; teile = [(y0, y0 + a), (y0 + c, y1)]
        for (ya, yb) in teile:
            if yb - ya < 0.04: continue
            mk = B.mark(); B.box(m["blatt"], xa + dx, xb + dx, ya, yb, -FT / 2 + dz, FT / 2 + dz, ch=0.0025, col=False); B.xform(mk, None, (-dx, 0, 0))
        if k in fehlt:                                                         # Zacken an der Bruchkante
            for yb_, s in ((y0 + fehlt[k][0], 1), (y0 + fehlt[k][1], -1)):
                if yb_ - y0 < 0.03: continue
                for j in range(3):
                    hh = rng.uniform(0.02, 0.08); xx0 = xa + j * w_ / 3
                    B.box(m["blatt"], xx0, xx0 + w_ / 3, yb_ if s > 0 else yb_ - hh, yb_ + hh if s > 0 else yb_, -FT / 2, FT / 2 * 0.9, ch=0.001, col=False)
        for y in (y1 - 0.06, y0 + 0.08):                                      # Nagelkoepfe (je Brett 2, auf Hoehe der Riegel innen)
            for xx in (xa + w_ * 0.3, xa + w_ * 0.7):
                if k in fehlt and y0 + fehlt[k][0] < y < y0 + fehlt[k][1]: continue
                nagel(B, m["eisen"], xx + rng.uniform(-0.006, 0.006), y + rng.uniform(-0.01, 0.01), FT / 2)
    # Innenseite: Riegel (alt: mat_fluegel_innen, Brettrueckseite) - nur flache Querleisten, aussen unsichtbar
    for y in (y0 + 0.08, 1.0, y1 - 0.06):
        B.box(m["blatt_innen"], 0.05, bw - 0.05, y - 0.06, y + 0.06, -FT / 2 - 0.022, -FT / 2, ch=0.003, col=False)
    # Schubriegel (aussen, Hoehe 1,12): Kasten + Stange zum Kloben auf der Zarge + Knebel nach unten
    ze = FT / 2; yr = 1.12; xk0, xk1 = bw - 0.30, bw - 0.08
    B.box(m["eisen"], xk0 - 0.10, xk0, yr - 0.022, yr + 0.022, ze, ze + 0.006, ch=0.001, col=False)            # Lasche
    B.box(m["eisen"], xk0, xk1, yr - 0.03, yr + 0.03, ze, ze + 0.028, ch=0.003, col=False)                     # Kasten
    B.tube(m["eisen"], (xk0 + 0.02, yr, ze + 0.034), (bw + 0.035, yr, ze + 0.034), 0.0125, segs=10, col=False)  # Riegelstange
    xkn = xk0 + 0.06; B.tube(m["eisen"], (xkn, yr, ze + 0.034), (xkn, yr - 0.085, ze + 0.04), 0.0075, segs=8, col=False)   # Knebel
    for xx in (xk0 - 0.07, xk0 + 0.02, xk1 - 0.02): nagel(B, m["eisen"], xx, yr, ze + 0.006)
    # Ringgriff an Rosette (0,88)
    xr, yg = bw - 0.16, 0.88
    B.tube(m["eisen"], (xr, yg, ze), (xr, yg, ze + 0.012), 0.032, segs=14, col=False)
    B.tube(m["eisen"], (xr, yg + 0.005, ze + 0.012), (xr, yg + 0.005, ze + 0.026), 0.009, segs=8, col=False)
    ring(B, m["eisen"], (xr, yg - 0.04, ze + 0.03), 0.045, 0.0065, ebene="xy")
    B.cols.append(("box", (0.0, bw, y0, y1, -FT / 2, FT / 2)))
    return B, bw


def name(art, lage, zust, grund=False):
    base = "ls_block_%s_holz_1x2" % art
    if grund: return base
    return "%s_%s%s" % (base, lage, "" if zust == "heil" else "_" + zust)


def merge(M, B):
    for k_, d in B.prims.items():
        if k_ in M.prims:
            o = len(M.prims[k_]["P"])
            for key in ("P", "N", "T", "C", "S"): M.prims[k_].setdefault(key, []).extend(d.get(key, []))
            M.prims[k_]["I"].extend([i + o for i in d["I"]])
        else: M.prims[k_] = d
    M.cols.extend(B.cols)


def baue(art, lage, zust, out, grund=False):
    b = BAU[art]; zc = b["lagen"][lage]; nm = name(art, lage, zust, grund)
    rng = np.random.default_rng(zlib.crc32(repr((art, lage, zust)).encode()))
    m = mats(art, zust); M = Mesh(); zarge(M, m, b, zc, rng)
    B, bw = blatt(m, b, zust, rng)
    zfl = zc + 0.0                                    # Blatt vor dem Falz
    xb = -0.5 + b["ZB"] + 0.003
    # Schliesskloben auf der Zarge rechts, nimmt die Riegelstange auf
    ze = zfl + b["FT"] / 2
    xk = 0.5 - b["ZB"]                                  # Kloben-Winkel: Platte auf der Zargen-Vorderseite, Lasche bis vor die Riegelstange
    M.box(m["eisen"], xk - 0.012, xk + 0.05, 1.12 - 0.05, 1.12 + 0.05, zc + b["ZT"] / 2, zc + b["ZT"] / 2 + 0.006, ch=0.002, col=False)
    M.box(m["eisen"], xk - 0.012, xk - 0.004, 1.12 - 0.045, 1.12 + 0.045, ze + 0.014, zc + b["ZT"] / 2, ch=0.001, col=False)
    M.tube(m["eisen"], (xk + 0.03, 1.035, zc + b["ZT"] / 2), (xk + 0.03, 1.035, zc + b["ZT"] / 2 + 0.006), 0.009, segs=7, col=False)
    auf = 1 if lage != "vorn" else -1
    extras = dict(block_masse=[1, 2, 1], lage=lage, zustand=zust, variante=art, bauart="%s_holz_1x2" % art, remaster_von_alt=True,
                  oeffnung_licht=[round(bw - 0.01, 3), round(H - b["ZB"] - b["schwelle"], 3)], aufschlag="aussen" if auf > 0 else "innen",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, alt_masse_m=[1.0, 2.0, 0.22],
                  quellen=["Poly Haven CC0: old_planks_02, weathered_planks, concrete_wall_008, rusty_metal_02, rust_coarse_01"],
                  textur_quelle="cc0:old_planks_02+weathered_planks+concrete_wall_008 (Originalsets holz_alt/holz_scheune/beton, auf Messwerte angeglichen); "
                                "Beschlag fab-angeglichen:rusty_metal_02 (Original lack_anthrazit Fab)")
    if zust == "zerstoert":       # oberes Band ausgerissen: Blatt kippt um das untere Band, haengt verkantet einen Spalt offen in der Zarge
        mk = ({}, 0)
        a = math.radians(rng.uniform(1.8, 3.0)); R = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1.0]])
        yaw = auf * math.radians(rng.uniform(12, 18)); Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
        B.xform(mk, Ry @ R, (xb, -0.006, zfl))
        merge(M, B); M.einpassen((-0.5, 0.0, -0.5), (0.5, 2.0, 0.5), rand=0.01)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="oberes Band ausgerissen, Blatt abgesackt und verkantet, Bretter herausgebrochen"))
    os.environ["LS_COLNAME"] = "-col"
    T = 1.2; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [auf * math.radians(100) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xb, 0.0, zfl]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for a in _arg(2, ARTEN):
        for l in _arg(3, list(BAU[a]["lagen"])):
            for z in _arg(4, ZUSTAENDE):
                r = baue(a, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        r = baue(a, "mitte", "heil", OUT, grund=True); print(r["name"])
