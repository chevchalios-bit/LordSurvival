"""P48 Schmiedeeiserne Hoftore im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill
ls-block-remaster; BB1-Reihenfolge Punkt 2 "Eisen-Hoftor"; Master v19 Kap. 04c/04d). Vorlagen alt_referenz/:
- ls_block_hoftor_doppel_3x2: schwarzes Schmiedeeisen, Vierkantpfosten mit Kappe, zwei Fluegel mit Bogen-Oberholm, Rundstaebe mit
  Speerspitzen ueber dem Holm, Mittelriegel, Falle in der Mitte.
- ls_block_hoftor_eisen_1x1 (alt 2,95 x 2,93, Name historisch): weisses Ziertor mit hohem Bogen, Schnoerkeln oben, Ringband,
  hohen und kurzen Staeben mit Spitzen, Pfosten mit Spitzknauf.
Gleiche IDs, CC0 (Poly Haven), Lagen _mitte/_vorn/_hinten, Zustaende heil/verwittert/beschaedigt/zerstoert (auch heil benutzt, Lord 18:35).
Fluegel "blatt"/"blatt2" drehen um die Bandachse am Pfosten nach aussen (+z), Clips open/close; zerstoert statisch in der Zelle."""
import os, sys, math, json, zlib
import numpy as np
import phmat as PH
from glbbau import Mesh, write_glb
from p46_stahltuer_alt import merge

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p48"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
LAGEN = {"mitte": 0.0, "vorn": 0.42, "hinten": -0.42}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
TYPEN = {   # id, Breite (Zellen), Hoehe (Zellen), Pfosten, Farbe
    "doppel_3x2": dict(id="ls_block_hoftor_doppel_3x2", w=3, h=2, pf=0.12, weiss=False),
    "eisen_1x1": dict(id="ls_block_hoftor_eisen_1x1", vid="ls_block_hoftor_eisen_3x3", w=3, h=3, pf=0.09, weiss=True),   # alte ID heisst 1x1, Varianten nach Raster 3x3
}


def mats(weiss, zust):
    verw = zust != "heil"; r = {"heil": 0.3, "verwittert": 0.5, "beschaedigt": 0.55, "zerstoert": 0.7}[zust]
    if weiss:     # weisser Lack, an Kanten abgeplatzt, Rostlaeufer (Charakter auch heil)
        lack = PH.mat("blue_metal_plate", 2.5, name="ls_hte_weiss_%s" % zust, tint=(222, 222, 216), grau=0.7, dunkel=0.95, n=1024, metal=0.0,
                      rough_add=0.2, flach=0.4, rost_von="rusty_metal_02", rost=r * 0.8, rost_fein=5, rost_ton=0.7)
    else:         # schwarzer Eisenlack, matt, Rost an Staeben
        lack = PH.mat("metal_plate_02", 2.0, name="ls_hte_schwarz_%s" % zust, grau=0.85, dunkel=0.28, n=1024, metal=0.3, rough_add=0.25,
                      rost_von="rusty_metal_02", rost=r, rost_fein=5, rost_ton=0.55)
    return dict(lack=lack, beschlag=PH.mat("metal_plate_02", 2.0, name="ls_hte_beschlag", n=256, grau=0.8, dunkel=0.7, metal=1.0),
                beton=PH.mat("concrete", 4.0, name="ls_hte_fundament", n=512, metal=0.0, dunkel=0.95))


def spitze(M, mat, x, y, z, r, h):
    """Speerspitze (vierseitige Pyramide mit Kragen)."""
    M.box(mat, x - r * 1.3, x + r * 1.3, y, y + 0.012, z - r * 1.3, z + r * 1.3, ch=0.002, col=False)
    t = (x, y + 0.012 + h, z); b = [(x - r * 1.6, y + 0.012 + h * 0.3, z - r * 1.6), (x + r * 1.6, y + 0.012 + h * 0.3, z - r * 1.6),
                                     (x + r * 1.6, y + 0.012 + h * 0.3, z + r * 1.6), (x - r * 1.6, y + 0.012 + h * 0.3, z + r * 1.6)]
    u = [(x - r, y + 0.012, z - r), (x + r, y + 0.012, z - r), (x + r, y + 0.012, z + r), (x - r, y + 0.012, z + r)]
    for i in range(4):
        j = (i + 1) % 4; c = np.array((b[i][0] + b[j][0] - 2 * x, 0, b[i][2] + b[j][2] - 2 * z))
        M.tri(mat, b[i], b[j], t, hint=c + np.array((0, 0.3, 0))); M.quad(mat, u[i], u[j], b[j], b[i], hint=c - np.array((0, 0.2, 0)))


def bogen(M, mat, x0, x1, f, r, n=10):
    """Rundstab entlang der Kurve y = f(x)."""
    xs = np.linspace(x0, x1, n + 1)
    for a, b in zip(xs[:-1], xs[1:]): M.tube(mat, (a, f(a), 0.0), (b, f(b), 0.0), r, segs=8, col=False)


def ring(M, mat, cx, cy, R, r, n=14):
    for k in range(n):
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        M.tube(mat, (cx + R * math.cos(a0), cy + R * math.sin(a0), 0), (cx + R * math.cos(a1), cy + R * math.sin(a1), 0), r, segs=6, col=False)


def schnoerkel(M, mat, cx, cy, R, sg, r):
    """C-Schnoerkel (Spirale 1,3 Umdrehungen)."""
    pts = [(cx + sg * R * (1 - t * 0.7) * math.cos(t * 2.6 * math.pi), cy + R * (1 - t * 0.7) * math.sin(t * 2.6 * math.pi)) for t in np.linspace(0, 1, 22)]
    for (a, b) in zip(pts[:-1], pts[1:]): M.tube(mat, (a[0], a[1], 0), (b[0], b[1], 0), r, segs=6, col=False)


def fluegel(m, typ, L, sg, zust, rng):
    """Fluegel lokal: Bandachse x=0, Fluegel bis sg*L, z=0 Torebene."""
    F = Mesh(); T = TYPEN[typ]; mat = m["lack"]; H = T["h"]
    x_in, x_out = 0.03, L - 0.01        # Holm-Enden (innen am Band, aussen an der Mitte)
    X = lambda u: sg * u
    if not T["weiss"]:
        y_lo, y_mid = 0.12, 0.95
        top = lambda u: 1.62 + 0.18 * math.sin(math.pi / 2 * (u / L))           # steigt zur Tormitte (Bogen ueber beide Fluegel)
        for u0, u1 in ((x_in, x_out),):
            F.box(mat, min(X(u0), X(u1)), max(X(u0), X(u1)), y_lo - 0.02, y_lo + 0.02, -0.012, 0.012, ch=0.003)
            F.box(mat, min(X(u0), X(u1)), max(X(u0), X(u1)), y_mid - 0.015, y_mid + 0.015, -0.01, 0.01, ch=0.003, col=False)
        bogen(F, mat, X(x_in), X(x_out), lambda x: top(abs(x)), 0.016)
        for u in (x_in, x_out): F.box(mat, X(u) - 0.02, X(u) + 0.02, y_lo - 0.02, top(u) + 0.02, -0.02, 0.02, ch=0.004)   # Rahmenstaebe
        n = int((L - 0.08) / 0.11)
        for i in range(1, n + 1):
            u = x_in + i * (x_out - x_in) / (n + 1); yt = top(u) + 0.1
            if zust in ("beschaedigt", "zerstoert") and rng.random() < (0.08 if zust == "beschaedigt" else 0.18): continue      # Stab fehlt
            bend = rng.uniform(0.02, 0.06) if zust in ("beschaedigt", "zerstoert") and rng.random() < 0.15 else 0.0
            F.tube(mat, (X(u), y_lo, 0), (X(u), y_mid, bend), 0.009, segs=8, col=False); F.tube(mat, (X(u), y_mid, bend), (X(u), yt, 0), 0.009, segs=8, col=False)
            spitze(F, mat, X(u), yt, 0.0, 0.01, 0.06)
        if sg > 0:     # Falle/Riegel in der Mitte am zweiten Fluegel
            F.box(m["beschlag"], X(x_out) - 0.08, X(x_out) + 0.02, 0.98, 1.1, 0.012, 0.03, ch=0.003, col=False)
            F.tube(m["beschlag"], (X(x_out) - 0.05, 0.3, 0.03), (X(x_out) - 0.05, 0.0, 0.03), 0.009, segs=8, col=False)   # Bodenriegel
        F.cols.append(("box", (min(X(0), X(L)), max(X(0), X(L)), 0.08, top(L) + 0.1, -0.03, 0.03)))
    else:
        y_lo = 0.08; ys = 0.95; yr = 1.85
        top = lambda u: 2.25 + 0.55 * math.sin(math.pi / 2 * (u / L))
        F.box(mat, min(X(x_in), X(x_out)), max(X(x_in), X(x_out)), y_lo - 0.02, y_lo + 0.02, -0.012, 0.012, ch=0.003)
        for yy in (ys, 1.0, yr - 0.12, yr + 0.12):
            F.box(mat, min(X(x_in), X(x_out)), max(X(x_in), X(x_out)), yy - 0.012, yy + 0.012, -0.01, 0.01, ch=0.002, col=False)
        bogen(F, mat, X(x_in), X(x_out), lambda x: top(abs(x)), 0.015, n=14)
        bogen(F, mat, X(x_in), X(x_out), lambda x: top(abs(x)) - 0.22, 0.011, n=14)
        for u in (x_in, x_out): F.box(mat, X(u) - 0.018, X(u) + 0.018, y_lo - 0.02, top(u) + 0.01, -0.018, 0.018, ch=0.004)
        n = int((L - 0.06) / 0.12)
        for i in range(1, n + 1):
            u = x_in + i * (x_out - x_in) / (n + 1)
            if zust in ("beschaedigt", "zerstoert") and rng.random() < (0.06 if zust == "beschaedigt" else 0.15): continue
            F.tube(mat, (X(u), y_lo, 0), (X(u), top(u), 0), 0.008, segs=8, col=False)
            spitze(F, mat, X(u), top(u), 0.0, 0.009, 0.06)
            um = u + (x_out - x_in) / (n + 1) / 2                                         # kurze Zwischenstaebe unten mit Spitze
            if um < x_out - 0.03:
                F.tube(mat, (X(um), y_lo, 0), (X(um), ys + 0.08, 0), 0.007, segs=6, col=False); spitze(F, mat, X(um), ys + 0.08, 0.0, 0.008, 0.05)
        k = int((x_out - x_in) / 0.24)                                                    # Ringband
        for i in range(k): ring(F, mat, X(x_in + 0.12 + i * (x_out - x_in - 0.12) / k), yr, 0.1, 0.007)
        for i in range(3):                                                                # Schnoerkel unter dem Bogen
            u = x_in + (i + 0.5) * (x_out - x_in) / 3; schnoerkel(F, mat, X(u), top(u) - 0.13, 0.07, sg * (1 if i % 2 else -1), 0.006)
        if sg > 0:
            F.box(m["beschlag"], X(x_out) - 0.07, X(x_out) + 0.02, 1.1, 1.22, 0.01, 0.028, ch=0.003, col=False)
        F.cols.append(("box", (min(X(0), X(L)), max(X(0), X(L)), 0.06, top(L), -0.02, 0.02)))
    for yb in ((0.3, H * 0.75) if H > 2 else (0.25, 1.45)):                              # Baender am Pfosten
        F.tube(m["beschlag"], (X(-0.012), yb, 0), (X(-0.012), yb + 0.1, 0), 0.02, segs=10, col=False)
    return F


def pfosten(M, m, typ, x, zf):
    T = TYPEN[typ]; p = T["pf"] / 2; mat = m["lack"]
    if not T["weiss"]:
        M.box(m["beton"], x - p - 0.03, x + p + 0.03, -0.02, 0.03, zf - p - 0.03, zf + p + 0.03, ch=0.01)
        M.box(mat, x - p, x + p, 0.0, 1.98, zf - p, zf + p, ch=0.008)
        M.box(mat, x - p - 0.012, x + p + 0.012, 1.98, 2.0, zf - p - 0.012, zf + p + 0.012, ch=0.004)     # Kappe
        for y in (0.35, 1.0, 1.6): M.tube(m["beschlag"], (x - 0.025, y, zf + p), (x + 0.025, y, zf + p), 0.006, segs=6, col=False)
    else:
        M.box(mat, x - p, x + p, 0.0, 2.7, zf - p, zf + p, ch=0.006)
        M.box(mat, x - p - 0.01, x + p + 0.01, 2.7, 2.72, zf - p - 0.01, zf + p + 0.01, ch=0.003, col=False)
        spitze(M, mat, x, 2.72, zf, 0.02, 0.15)


def baue(typ, lage, zust, out, grund=False):
    T = TYPEN[typ]; w = T["w"]; rand = T["pf"] / 2 + (0.03 if not T["weiss"] else 0.012)     # halbe Tiefe Pfosten/Fundament
    zf = {"mitte": 0.0, "vorn": 0.5 - rand - 0.005, "hinten": -(0.5 - rand - 0.005)}[lage]
    nm = T["id"] if grund else "%s_%s%s" % (T.get("vid", T["id"]), lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((typ, lage, zust)).encode()))
    m = mats(T["weiss"], zust); M = Mesh()
    xp = w / 2 - rand - 0.005
    for sg in (-1, 1): pfosten(M, m, typ, sg * xp, zf)
    xh = xp - T["pf"] / 2 - 0.015; L = xh - 0.01                                           # Bandachse innen am Pfosten, Fluegel bis Mitte
    auf = 1 if lage != "vorn" else -1
    A, B = fluegel(m, typ, L, 1, zust, rng), fluegel(m, typ, L, -1, zust, rng)               # A: links (Band links, nach +x), B: rechts
    pt = {"blatt": [-xh, 0.0, zf], "blatt2": [xh, 0.0, zf]}
    extras = dict(block_masse=[w, T["h"], 1], lage=lage, zustand=zust, variante="weiss" if T["weiss"] else "schwarz", bauart="hoftor_eisen_doppel",
                  remaster_von_alt=True, oeffnung_licht=[round(2 * L - 0.04, 3), round(T["h"] - 0.2, 3)], aufschlag="aussen" if auf > 0 else "innen",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, quellen=["Poly Haven CC0: metal_plate_02, blue_metal_plate, rusty_metal_02, concrete"],
                  textur_quelle=("cc0:blue_metal_plate weiss lackiert (Original Poly Haven large_iron_gate CC0, dessen Atlas ist nicht kachelbar; altes Spielbild zeigt weiss)" if T["weiss"]
                                 else "fab-angeglichen:metal_plate_02 (Original mat_rahmen_*/mat_torblatt_* nur lokal, Lizenz offen), Rost cc0:rusty_metal_02"))
    if zust == "zerstoert":       # linker Fluegel: oberes Band gebrochen, abgesackt und schief nach innen; rechter klemmt halb offen
        a = math.radians(rng.uniform(6, 10)); Rz = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1.0]])
        mk = ({}, 0); A.xform(mk, Rz, (-xh, 0.0, zf))
        o = -auf * math.radians(rng.uniform(25, 35)); Ry = np.array([[math.cos(o), 0, -math.sin(o)], [0, 1, 0], [math.sin(o), 0, math.cos(o)]])
        mk = ({}, 0); B.xform(mk, Ry, (xh, 0.0, zf))
        merge(M, A); merge(M, B); M.einpassen((-w / 2, -0.02, -0.5), (w / 2, T["h"], 0.5))
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[], zustand_info="linker Fluegel aus dem oberen Band gebrochen und abgesackt, rechter klemmt halb offen, Staebe fehlen/verbogen"))
    os.environ["LS_COLNAME"] = "-col"
    Td = 1.8; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    def kan(n, sg, rev):
        ang = [-sg * auf * math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
        q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
        return dict(node=n, path="rotation", values=q[::-1] if rev else q)
    anims = [dict(name="open", times=[k * Td for k in ks], kanaele=[kan("blatt", 1, False), kan("blatt2", -1, False)]),
             dict(name="close", times=[k * Td for k in ks], kanaele=[kan("blatt", 1, True), kan("blatt2", -1, True)])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": A, "blatt2": B}, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=Td, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    for t in _arg(2, list(TYPEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(t, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        log.append(baue(t, "mitte", "heil", OUT, grund=True))
    json.dump(log, open(os.path.join(OUT, "p48_log.json"), "w"), indent=1)
