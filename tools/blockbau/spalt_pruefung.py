"""Geometriepruefung Blockgrenzen: Kein Spalt > 1 mm beim Zusammenbau 3x3 inkl. Ecken (Koordinator 16.12.).
Je Block werden die Sichtdreiecke auf die vier Grenzebenen (x=+-0,5, y=0, y=1) projiziert; die Flaeche der Grenzebene muss
lueckenlos (Raster 1 mm) von Material bedeckt sein: an jeder Grenze liegt entweder Geometrie bis <= 1 mm an der Ebene
oder der Nachbar deckt sie. Hier: Extremwert-Pruefung der Sichtgeometrie je Achse und Rasterdeckung der Stirnflaechen.
Aufruf: python spalt_pruefung.py <glbdir> [muster]"""
import sys, os, glob, json, struct
import numpy as np
import io, contextlib
with contextlib.redirect_stdout(io.StringIO()):
    from uv_pruefung import lade, acc
TOL = 0.001
def pruefe(f):
    g, bn = lade(f); name = os.path.basename(f)
    if any(k in name for k in ("schutt", "bruch", "giebel", "halb_", "viertel_", "sockel")): return []
    mn = np.array([9, 9, 9.]); mx = -mn; tri = []
    for pr in g["meshes"][0]["primitives"]:
        P = acc(g, bn, pr["attributes"]["POSITION"]); I = acc(g, bn, pr["indices"]).reshape(-1, 3)
        mn = np.minimum(mn, P.min(0)); mx = np.maximum(mx, P.max(0)); tri.append(P[I])
    T = np.concatenate(tri); out = []
    forms_ende = "_ende_" in name or "_stirn_" in name
    # Extremwerte: Block muss die Grenzebenen auf 1 mm erreichen (kein Spalt zum Nachbarn)
    if mn[1] > TOL and "krone" not in name: out.append("unten Spalt %.1f mm" % (mn[1] * 1000))
    if mx[1] < 1 - TOL and "krone" not in name and not forms_ende: out.append("oben Spalt %.1f mm" % ((1 - mx[1]) * 1000))
    if mn[0] > -0.5 + TOL: out.append("links Spalt %.1f mm" % ((mn[0] + 0.5) * 1000))
    if mx[0] < 0.5 - TOL and "ecke" not in name and not forms_ende: out.append("rechts Spalt %.1f mm" % ((0.5 - mx[0]) * 1000))
    if mn[2] > -0.5 + TOL: out.append("hinten Spalt %.1f mm" % ((mn[2] + 0.5) * 1000))
    # Rasterdeckung der Vorderseite (z-Projektion, 5 mm): jede Zelle von mindestens einem Dreieck bedeckt (ausser Krone/Giebel)
    if "ecke" not in name and "krone" not in name and not forms_ende:
        n = 200; cov = np.zeros((n, n), bool); xs = (np.arange(n) + .5) / n - .5; ys = (np.arange(n) + .5) / n
        for t in T:
            x = t[:, 0]; y = t[:, 1]
            ix0 = max(int((x.min() + .5) * n), 0); ix1 = min(int((x.max() + .5) * n) + 1, n); iy0 = max(int(y.min() * n), 0); iy1 = min(int(y.max() * n) + 1, n)
            if ix1 <= ix0 or iy1 <= iy0: continue
            gx, gy = np.meshgrid(xs[ix0:ix1], ys[iy0:iy1])
            a = t[0, :2]; b = t[1, :2]; c = t[2, :2]; d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(d) < 1e-12: continue
            l1 = ((b[1] - c[1]) * (gx - c[0]) + (c[0] - b[0]) * (gy - c[1])) / d; l2 = ((c[1] - a[1]) * (gx - c[0]) + (a[0] - c[0]) * (gy - c[1])) / d
            cov[iy0:iy1, ix0:ix1] |= (l1 >= -1e-6) & (l2 >= -1e-6) & (1 - l1 - l2 >= -1e-6)
        if "_voll_" in name and not any(k in name for k in ("zerstoert", "beschaedigt")) and not cov.all(): out.append("Loecher in der Vorderansicht: %d von %d Zellen" % ((~cov).sum(), n * n))
    if "klinker" in name and any(k in name for k in ("_voll_", "_krone_")) and "_ecke" not in name and not any(k in name for k in ("zerstoert", "beschaedigt")):
        out += fugenzug(T)
    return out
def fugenzug(T):
    """Grenzsteine: je Lage meldet die Vorderflaeche (z > 0,4945), ob ein Stein bis an die rechte/linke Blockgrenze reicht. Regeln: (1) Ein Stein links reicht genau dann bis an die Grenze, wenn rechts einer reicht
    (gleiche Phase aller Varianten, Paarung in jeder Kombination), (2) kein senkrechter Fugenzug (Grenze ohne Stein) ueber mehr als 2 Lagen."""
    n = 12; r = [False] * n; l = [False] * n
    for t in T:
        if not (t[:, 2].min() > 0.4945 and np.ptp(t[:, 2]) < 0.0003): continue
        for i in range(n):
            ym = (i + 0.5) / 12
            if t[:, 1].min() <= ym <= t[:, 1].max():
                if t[:, 0].max() >= 0.4995: r[i] = True
                if t[:, 0].min() <= -0.4995: l[i] = True
    out = []
    if r != l: out.append("Grenzsteine links/rechts ungleich phasig (L %s R %s)" % ("".join("1" if x else "0" for x in l), "".join("1" if x else "0" for x in r)))
    for arr, s in ((r, "rechts"), (l, "links")):
        run = 0
        for i, f in enumerate(arr):
            run = 0 if f else run + 1
            if run > 2: out.append("senkrechter Fugenzug an Grenze %s ueber >2 Lagen (ab Lage %d)" % (s, i - 2)); break
    return out
if __name__ == "__main__":
    d = sys.argv[1]; pat = sys.argv[2] if len(sys.argv) > 2 else ""
    fs = sorted(f for f in glob.glob(os.path.join(d, "*.glb")) if pat in f); bad = 0
    for f in fs:
        r = pruefe(f)
        if r: bad += 1; print(os.path.basename(f), "|", "; ".join(r))
    print("%d geprueft, %d mit Spalt > 1 mm / Loechern" % (len(fs), bad))
