#!/usr/bin/env python3
"""P49 Geometrie aus dem Muster p48 in die vorhandenen Beton-/Stahlbeton-Wandsets (Master v19 Kap. 04d/13d).
Gleiche IDs, Dateien, Masse, Kollision und Materialnamen (die Welt-Shader haengen an den Namen). Ersetzt wird nur die Frontschicht:
Hoehenfeld mit Kantenabplatzern (Sockel unten), flachen Poren (verwittert) und Ausbruechen (beschaedigt).
Sockel (alle Zustaende) und jeder beschaedigte Block: wenige gezeichnete Flaechen statt Hoehenfeld (Ausbrueche als Vieleck entlang
derselben Maske wie im Hoehenfeld, zwei Stufen; Sockel heil/verwittert Ziel <= 200 Dreiecke ohne Risse, beschaedigt <= 1000).
An den Ausbruechen weiche Normalen (am Rand zur Wand hin abgerundet), die Wandflaechen bleiben hart und plan.
Die Ausbruchraender sind nicht an das Raster gebunden: Rasterpunkte werden auf die Randlinie gezogen (keine Treppenstufen, keine zusaetzlichen Punkte).
Ankertrichter fehlen absichtlich: die Anker zeichnet der Shader in Weltkoordinaten, Trichter im Block laegen daneben.
Bruchmaterial = vorhandener CC0-Scan concrete_wall_007 (Verweis, keine neue Datei).
Quelle ist immer der Stand vor P49 (git BASIS), ein zweiter Lauf ergibt dieselben Dateien.
Aufruf: python p49_beton_geometrie.py [--aus <ordner>]   (ohne --aus: game/assets/neue_bloecke wird ersetzt)"""
import json, math, os, struct, subprocess, sys, zlib
import numpy as np
import glbbau
import p48_beton_muster as M

WURZEL = M.WURZEL
BASIS = "b0a4575e2"
REL = "game/assets/neue_bloecke/"
N, X, Y = M.N, M.X, M.Y
PLAN = ([("beton", "voll", z, 1) for z in ("verwittert", "beschaedigt")] +
        [("beton", "sockel", z, 1) for z in ("heil", "verwittert", "beschaedigt")] +
        [("beton", "ende", z, 1) for z in ("verwittert", "beschaedigt")] +
        [("stahlbeton", "sockel", "heil", v) for v in (1, 2, 3, 4)])
R = 64                       # feinste Zelle 1/64 m
BRUCH_UV = 2.6               # Kacheln je Meter auf dem Bruchgrund (Splitter 1 bis 3 cm)
FLACH = 0.0007               # erlaubte Abweichung in m, bevor eine Zelle geteilt wird
KANTEN = [(-0.31, 0.0, 0.07, 0.030), (0.18, 0.0, 0.045, 0.022), (0.41, 0.005, 0.03, 0.018)]


def name_von(art, form, zust, var):
    return "ls_block_wandset_%s_%s%s_1x1%s" % (art, form, "" if var == 1 else "_v%d" % var, "" if zust == "heil" else "_" + zust)


# ------------------------------------------------------------------ GLB lesen/schreiben
TYP = {5126: "<f4", 5123: "<u2", 5125: "<u4"}
BREITE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def lies(daten):
    n = struct.unpack("<I", daten[12:16])[0]; j = json.loads(daten[20:20 + n]); blob = daten[28 + n:]

    def acc(i):
        a = j["accessors"][i]; v = j["bufferViews"][a["bufferView"]]; k = BREITE[a["type"]]; dt = np.dtype(TYP[a["componentType"]])
        assert v.get("byteStride") in (None, dt.itemsize * k)
        return np.frombuffer(blob, dt, a["count"] * k, v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, k).copy()

    assert not j.get("animations") and all("uri" in im for im in j.get("images", []))
    netze = []
    for m in j["meshes"]:
        prims = []
        for p in m["primitives"]:
            att = {k: acc(v) for k, v in p["attributes"].items()}
            idx = acc(p["indices"]).ravel().astype(np.int64) if "indices" in p else np.arange(len(att["POSITION"]))
            prims.append({"att": att, "idx": idx, "mat": p.get("material")})
        netze.append(prims)
    return j, netze


def schreibe(pfad, j, netze):
    blob = bytearray(); views, accs = [], []

    def neu(a, typ, ct, target, grenzen=False):
        while len(blob) % 4: blob.append(0)
        b = a.astype(TYP[ct]).tobytes(); views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(b), "target": target}); blob.extend(b)
        d = {"bufferView": len(views) - 1, "componentType": ct, "count": len(a), "type": typ}
        if grenzen: d["min"] = a.astype("<f4").min(0).tolist(); d["max"] = a.astype("<f4").max(0).tolist()
        accs.append(d); return len(accs) - 1

    for m, prims in zip(j["meshes"], netze):
        m["primitives"] = []
        for p in prims:
            if not len(p["idx"]): continue
            nutz, um = np.unique(p["idx"], return_inverse=True)
            e = {"attributes": {k: neu(v[nutz], "VEC%d" % v.shape[1], 5126, 34962, k == "POSITION") for k, v in p["att"].items()}}
            e["indices"] = neu(um.reshape(-1, 1), "SCALAR", 5125 if len(nutz) > 65535 else 5123, 34963)
            if p["mat"] is not None: e["material"] = p["mat"]
            m["primitives"].append(e)
    while len(blob) % 4: blob.append(0)
    j["accessors"], j["bufferViews"], j["buffers"] = accs, views, [{"byteLength": len(blob)}]
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
    with open(pfad, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(blob)) + struct.pack("<I4s", len(js), b"JSON") + js + struct.pack("<I4s", len(blob), b"BIN\0") + bytes(blob))


def material(j, name, faktor):
    """Neues Material mit den Karten von concrete_wall_007 (liegt schon im Spiel)."""
    for i, m in enumerate(j["materials"]):
        if m["name"] == name: return i
    ids = []
    for karte in ("diff", "nor_gl", "arm"):
        uri = "../materials/beton/concrete_wall_007_%s_2k.jpg" % karte
        if name == "ls_bruch_beton" and karte != "arm": uri = "../materials/beton/bruch_fragment_cc0_%s.jpg" % karte     # p50_bruchkarte.py: Splitter aus cc0-Scan
        q = next((i for i, im in enumerate(j["images"]) if im["uri"] == uri), None)
        if q is None: j["images"].append({"name": "concrete_wall_007_" + karte, "uri": uri}); q = len(j["images"]) - 1
        t = next((i for i, x in enumerate(j["textures"]) if x["source"] == q), None)
        if t is None: j["textures"].append({"source": q, "sampler": 0}); t = len(j["textures"]) - 1
        ids.append(t)
    j["materials"].append({"name": name, "doubleSided": False, "pbrMetallicRoughness": {"baseColorTexture": {"index": ids[0]}, "baseColorFactor": [*faktor, 1.0],
                           "metallicFactor": 1.0, "roughnessFactor": 1.0, "metallicRoughnessTexture": {"index": ids[2]}},
                           "normalTexture": {"index": ids[1]}, "occlusionTexture": {"index": ids[2]}})
    return len(j["materials"]) - 1


# ------------------------------------------------------------------ Tiefenfeld
def felder(art, form, zust, var):
    """(D = Tiefe hinter der Sichtebene in m, B = Bruchflaeche 0..1, Ausbruchliste, D0 = Tiefe ohne Ausbrueche)."""
    k = (art, form, zust, var)
    D = np.zeros((N, N), np.float32); B = np.zeros((N, N), np.float32); D0 = np.zeros((N, N), np.float32)
    spiegel = {"voll": 1, "sockel": -1, "ende": 1}[form]
    liste = [(cx * spiegel, cy - (0.07 if form == "ende" else 0.0), rx, ry, t) for cx, cy, rx, ry, t in M.schadensliste("beton", form, zust, var)] if art == "beton" else []
    rand = M.stufe(np.minimum(np.minimum(0.5 - np.abs(X), Y), (0.93 if form == "ende" else 1.0) - Y), 0.004, 0.035)
    for i, (cx, cy, rx, ry, tief) in enumerate(liste):
        d, m = M.abplatzer(cx, cy, rx, ry, tief, i, *k)
        d = (d + m * (M.rauschen(14, 14, "korn", i, *k) - 0.5) * min(0.014, tief * 0.4)) * rand
        D = np.maximum(D, d); B = np.maximum(B, m * (rand > 0.5))
    if form == "sockel":
        heil = zust == "heil"
        kanten = [(cx + (0.0 if var == 1 else float(M.rng_("kx", var, i).uniform(-0.09, 0.07))), cy, rx, ry) for i, (cx, cy, rx, ry) in enumerate(KANTEN)]
        for i, (cx, cy, rx, ry) in enumerate(kanten):
            d, m = M.abplatzer(cx, cy, rx * (1.0 + 0.5 * (not heil)), ry * (1.0 + 0.5 * (not heil)), 0.016 if heil else 0.026, "k%d" % i, *k)
            D = np.maximum(D, d); B = np.maximum(B, m)
        D = np.where((Y < 0.25) & (D <= 0.0005), -0.002, D)          # 2-mm-Vorsprung der Sockelzone wie bisher; oben buendig, keine Fase
        D0 = np.where(Y < 0.25, -0.002, D0)
    return D, B, liste, D0


def netz(D, B, D0):
    """Quadtree ueber das Hoehenfeld ohne T-Stoesse. Liefert (Dreiecke [(3 Punkte, bruch)], Randlinie gegen den Uhrzeigersinn).
    Am Ausbruchrand werden Rasterpunkte (hoechstens eine halbe Zelle) auf die Randlinie der Maske gezogen; dort liegt die Flaeche noch
    ungebrochen (D0), der Ausbruch faellt erst dahinter ab."""
    xs = np.linspace(-0.5, 0.5, R + 1); ys = np.linspace(0.0, 1.0, R + 1)
    for e in ((0.2496, 0.2504, 0.99) if D.min() < -0.001 else (0.99,) if D.max() > 0 else ()):
        frei = [i for i in range(1, R) if ys[i] not in (0.2496, 0.2504, 0.99)]
        ys[min(frei, key=lambda i: abs(ys[i] - e))] = e
    ys.sort()
    maske = M.weich(B, 3.0)                                        # Zacken unter Rasterweite gaeben nur Treppen
    v = np.array([[M.wert(maske, x, y) for x in xs] for y in ys]) - 0.5
    schieb = {}                                                    # (i, j) -> (dx, dy), kuerzeste Verschiebung auf die Randlinie

    def fest_y(j): return j in (0, R) or ys[j] in (0.2496, 0.2504, 0.99)

    for j in range(R + 1):
        for i in range(R + 1):
            for di, dj in ((1, 0), (0, 1)):
                a, c = i + di, j + dj
                if a > R or c > R or (v[j, i] >= 0) == (v[c, a] >= 0): continue
                t = v[j, i] / (v[j, i] - v[c, a])
                pi, pj, q = (i, j, t) if t <= 0.5 else (a, c, t - 1.0)
                if (di and pi in (0, R)) or (dj and fest_y(pj)): continue
                weg = (float(q * (xs[a] - xs[i])), float(q * (ys[c] - ys[j])))
                if (pi, pj) not in schieb or math.hypot(*weg) < math.hypot(*schieb[pi, pj]): schieb[pi, pj] = weg
    lage = np.where(v >= 0, 1, -1)
    px = np.tile(xs, (R + 1, 1)); py = np.tile(ys[:, None], (1, R + 1))
    for (i, j), (dx, dy) in schieb.items(): px[j, i] += dx; py[j, i] += dy; lage[j, i] = 0
    d = np.array([[M.wert(D if lage[j, i] > 0 else D0, px[j, i], py[j, i]) for i in range(R + 1)] for j in range(R + 1)])
    blaetter = []

    def teile(i, j, s):
        teil = lage[j:j + s + 1, i:i + s + 1]
        nz = teil[teil != 0]                                        # Randpunkte duerfen auf dem Zellenrand liegen, nie innen
        flach = s <= 16 and len(nz) > 0 and (nz == nz[0]).all() and (s == 1 or (teil[1:-1, 1:-1] != 0).all())
        if flach and s > 1:
            tx = (xs[i:i + s + 1] - xs[i]) / (xs[i + s] - xs[i]); ty = ((ys[j:j + s + 1] - ys[j]) / (ys[j + s] - ys[j]))[:, None]
            soll = (d[j, i] * (1 - tx) + d[j, i + s] * tx) * (1 - ty) + (d[j + s, i] * (1 - tx) + d[j + s, i + s] * tx) * ty
            flach = np.abs(soll - d[j:j + s + 1, i:i + s + 1]).max() < FLACH
        if flach or s == 1: blaetter.append((i, j, s)); return
        h = s // 2
        for dj in (0, h):
            for di in (0, h): teile(i + di, j + dj, h)

    teile(0, 0, R)
    ecken = {(a, c) for i, j, s in blaetter for a in (i, i + s) for c in (j, j + s)}
    P = lambda i, j: (float(px[j, i]), float(py[j, i]), float(0.5 - d[j, i]))
    tris = []

    def dazu(punkte, lagen):
        (ax, ay, _), (bx, by, _), (cx, cy, _) = punkte
        flaeche = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax)
        assert flaeche > -1e-9, ("umgeklapptes Dreieck", punkte)
        summe = sum(lagen)
        bruch = summe > 0 if summe else M.wert(maske, (ax + bx + cx) / 3, (ay + by + cy) / 3) > 0.5
        tris.append((punkte, bool(bruch)))

    for i, j, s in blaetter:
        um = ([(a, j) for a in range(i, i + s)] + [(i + s, c) for c in range(j, j + s)] + [(a, j + s) for a in range(i + s, i, -1)] + [(i, c) for c in range(j + s, j, -1)])
        um = [p for p in um if p in ecken]
        pts = [P(*p) for p in um]; lg = [int(lage[c, a]) for a, c in um]
        if len(pts) == 4:
            # Diagonale laengs der Randlinie: nie von innen nach aussen
            n = 1 if (lg[0] * lg[2] < 0 or (lg[1] == 0 and lg[3] == 0 and not (lg[0] == 0 and lg[2] == 0))) else 0

            def konvex(k):
                return all((pts[b][0] - pts[a][0]) * (pts[c][1] - pts[a][1]) - (pts[b][1] - pts[a][1]) * (pts[c][0] - pts[a][0]) > -1e-9
                           for a, b, c in ((k, k + 1, k + 2), (k, k + 2, (k + 3) % 4)))
            if not konvex(n): n = 1 - n
            for a, b, c in ((n, n + 1, n + 2), (n, n + 2, (n + 3) % 4)): dazu((pts[a], pts[b], pts[c]), (lg[a], lg[b], lg[c]))
        else:
            cx, cy = float((xs[i] + xs[i + s]) / 2), float((ys[j] + ys[j + s]) / 2)
            mitte = int(lage[j + s // 2, i + s // 2])
            c = (cx, cy, 0.5 - M.wert(D if mitte > 0 else D0, cx, cy))
            for k in range(len(pts)): dazu((c, pts[k], pts[(k + 1) % len(pts)]), (mitte, lg[k], lg[(k + 1) % len(pts)]))
    rand = ([(a, 0) for a in range(R)] + [(R, c) for c in range(R)] + [(a, R) for a in range(R, 0, -1)] + [(0, c) for c in range(R, 0, -1)])
    return tris, [P(*p) for p in rand if p in ecken]


# ------------------------------------------------------------------ Sockel ohne Ausbrueche: wenige, gezielte Flaechen statt Hoehenfeld
def flaeche2(a, b, c): return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])


def ohren(aussen, loecher=()):
    """Ohrenschnitt: Polygon gegen den Uhrzeigersinn, Loecher im Uhrzeigersinn; Loecher werden ueber eine Bruecke angehaengt."""
    ring = list(aussen)

    def kreuzt(a, b, c, d):
        return flaeche2(a, b, c) * flaeche2(a, b, d) < -1e-15 and flaeche2(c, d, a) * flaeche2(c, d, b) < -1e-15

    for loch in sorted(loecher, key=lambda h: -max(p[0] for p in h)):
        kanten = [(r[i - 1], r[i]) for r in (ring, loch) for i in range(len(r))]
        for _, i, k in sorted((math.dist(a[:2], b[:2]), i, k) for i, a in enumerate(ring) for k, b in enumerate(loch)):
            if not any(kreuzt(ring[i], loch[k], c, d) for c, d in kanten):
                ring[i + 1:i + 1] = loch[k:] + loch[:k + 1] + [ring[i]]; break
    tris = []
    while len(ring) > 3:
        beste = None
        for i in range(len(ring)):
            a, b, c = ring[i - 1], ring[i], ring[(i + 1) % len(ring)]
            f = flaeche2(a, b, c)
            if f <= 1e-12: continue
            if any(p not in (a, b, c) and min(flaeche2(a, b, p), flaeche2(b, c, p), flaeche2(c, a, p)) >= -1e-12 for p in ring): continue
            guete = f / (math.dist(a[:2], b[:2]) ** 2 + math.dist(b[:2], c[:2]) ** 2 + math.dist(c[:2], a[:2]) ** 2)   # keine Splitter
            if beste is None or guete > beste[0]: beste = (guete, i, (a, b, c))
        assert beste, ("kein Ohr", ring)
        tris.append(beste[2]); del ring[beste[1]]
    tris.append(tuple(ring)); return tris


# Bruchprofile: je Ausbruch per Saat (crc32 aus Block und Nummer) eines von vier; gleiche Eckenzahl, also gleiche Dreieckszahl
PROFILE = ("zackig", "schraeg", "doppelt", "kantig")
STUFEN = {"zackig": (0.88, 0.66), "schraeg": (0.84, 0.50), "doppelt": (0.87, 0.58), "kantig": (0.80, 0.44)}      # Schulter, Sohlenring


def profil_von(*k):
    return PROFILE[zlib.crc32("|".join(map(str, ("profil",) + k)).encode()) % len(PROFILE)]


def profil_form(name, winkel, r):
    """Faktor je Strahl auf den Masken-Radius (<= 1,12, damit der Rand in der Silhouette bleibt)."""
    n = len(winkel)
    if name == "zackig":                                          # wenige tiefe Kerben
        f = [1.08] * n
        for _ in range(3):
            j = int(r.integers(0, n)); f[j] = 0.52; f[(j + 1) % n] = 0.82
        return f
    if name == "schraeg":                                         # eine lange gerade Abrisskante, Gegenseite ausgezogen
        a = float(r.uniform(0, math.tau))
        return [min(1.1, 0.5 / max(math.cos(w - a), 0.45)) if math.cos(w - a) > 0.45 else 0.95 + 0.15 * max(0.0, -math.cos(w - a)) for w in winkel]
    if name == "doppelt":                                         # zwei Lappen mit Einschnuerung
        a = float(r.uniform(0, math.pi))
        return [0.58 + 0.52 * abs(math.cos(w - a)) ** 0.7 for w in winkel]
    fuss = sorted(int(v) for v in r.choice(n, 5, replace=False))  # kantig: fuenf lange Bruchgeraden
    wert = [float(r.uniform(0.7, 1.1)) for _ in fuss]
    pts = {j: (wert[m] * math.cos(winkel[j]), wert[m] * math.sin(winkel[j])) for m, j in enumerate(fuss)}
    f = []
    for j, w in enumerate(winkel):
        a = max([v for v in fuss if v <= j], default=fuss[-1]); b = min([v for v in fuss if v > j], default=fuss[0])
        (x0, y0), (x1, y1) = pts[a], pts[b]; dx, dy = x1 - x0, y1 - y0
        nenner = math.cos(w) * dy - math.sin(w) * dx
        t = (x0 * dy - y0 * dx) / nenner if abs(nenner) > 1e-6 else wert[0]
        f.append(min(1.1, max(0.55, t)))
    return f


def umriss(i, eintrag, k, ecken=20):
    """Umriss eines Ausbruchs als Vieleck: entlang von Strahlen bis zum Rand derselben Maske wie im Hoehenfeld (gleiche Silhouette)."""
    cx, cy, rx, ry, tief = eintrag
    _, m = M.abplatzer(cx, cy, rx, ry, tief, i, *k)
    winkel = [math.tau * (n + 0.37) / ecken for n in range(ecken)]; weit = []
    for w in winkel:
        f = 0.3
        while f < 1.6 and M.wert(m, cx + rx * math.cos(w) * (f + 0.02), cy + ry * math.sin(w) * (f + 0.02)) >= 0.5: f += 0.02
        weit.append(f)
    pts = []; zufall = M.rng_("p49rand", i, cx, cy, *k)
    name = profil_von(i, *k); faktor = profil_form(name, winkel, M.rng_("p49profil", i, cx, cy, *k))
    for n, w in enumerate(winkel):
        streu = (0.95, 1.05) if name == "kantig" else (0.86, 1.12)
        f = min(weit[n], 0.6 * (weit[n - 1] + weit[(n + 1) % ecken])) * float(zufall.uniform(*streu)) * faktor[n]   # Profil je Ausbruch
        pts.append((float(np.clip(cx + rx * math.cos(w) * f, -0.49, 0.49)), float(np.clip(cy + ry * math.sin(w) * f, 0.012, 0.985))))
    return pts                                                     # gegen den Uhrzeigersinn


def schluessel(p): return tuple(round(float(v), 5) for v in p[:3])


def weiche_normalen(tris, rand=()):
    """Je Eckpunkt das flaechengewichtete Mittel der Bruchdreiecke; Randpunkte (zur ebenen Wand) zur Haelfte auf die Wandnormale (Bevel-Normale)."""
    summe = {}
    for pts, _ in tris:
        a, b, c = (np.asarray(p[:3], float) for p in pts); n = np.cross(b - a, c - a)
        if n[2] < 0: n = -n
        for p in pts: summe[schluessel(p)] = summe.get(schluessel(p), 0.0) + n
    for p in rand:
        k = schluessel(p)
        if k in summe: summe[k] = summe[k] / max(np.linalg.norm(summe[k]), 1e-12) + (0.0, 0.0, 1.0)
    return {k: n / max(np.linalg.norm(n), 1e-12) for k, n in summe.items()}


def mulde(ring, mitte, D, profil="doppelt"):
    """Ausbruch: Rand (Vorderebene) -> Schulter (86 % Radius) -> Sohlenring (60 %) -> Mitte. Liefert (Dreiecke, Sohlenring, Sohlenmitte)."""
    cx, cy, tief = mitte; tris = []

    def stufe(anteil, lo, hi):
        aus = []
        for x, y, z in ring:
            xi, yi = cx + (x - cx) * anteil, cy + (y - cy) * anteil
            aus.append((xi, yi, z - float(np.clip(M.wert(D, xi, yi), tief * lo, tief * hi))))
        return aus

    s1, s2 = STUFEN[profil]
    schulter, innen = stufe(s1, 0.35, 0.7), stufe(s2, 0.75, 1.15)
    xm = cx + 0.18 * (innen[0][0] - cx); ym = cy + 0.18 * (innen[0][1] - cy)        # Sohlenmitte ausser der Mitte: kein Stern
    c = (xm, ym, 0.5 - float(np.clip(M.wert(D, cx, cy), tief * 0.8, tief * 1.2)))
    for i in range(len(ring)):
        j = (i + 1) % len(ring)
        for aussen, inner in ((ring, schulter), (schulter, innen)):
            if math.dist(aussen[i][:2], aussen[j][:2]) > 1e-6: tris += [((aussen[i], aussen[j], inner[j]), True), ((aussen[i], inner[j], inner[i]), True)]
            else: tris.append(((aussen[i], inner[j], inner[i]), True))
        tris.append(((innen[i], innen[j], c), True))
    return tris, innen, c


def netz_beschaedigt(form, zust, var, D, liste):
    """Vollblock/Ende beschaedigt: ebene Wandflaeche mit Loechern, darin die Ausbrueche. Liefert (Dreiecke, Randlinie, Sohlen, Normalen)."""
    eck = [(-0.5, 0.0, 0.5), (0.5, 0.0, 0.5), (0.5, 1.0, 0.5), (-0.5, 1.0, 0.5)]
    tris = []; loecher = []; sohlen = []; weich = {}
    for i, e in enumerate(liste):
        ring = [(x, y, 0.5) for x, y in umriss(i, e, ("beton", form, zust, var))]
        t, innen, c = mulde(ring, (e[0], e[1], e[4]), D, profil_von(i, "beton", form, zust, var))
        tris += t; loecher.append(ring[::-1]); sohlen.append((innen, c)); weich.update(weiche_normalen(t, ring))
    tris += [(t, False) for t in ohren(eck, loecher)]
    return tris, eck, sohlen, weich


SOCKEL_KANTE = (((-0.82, 0.55), (-0.40, 0.72), (-0.12, 1.05), (0.30, 0.78), (0.72, 0.66)),     # gebrochen
                ((-0.78, 0.95), (-0.45, 1.10), (0.05, 0.62), (0.45, 0.34), (0.80, 0.16)),      # schraeg auslaufend
                ((-0.70, 0.88), (-0.28, 0.30), (0.02, 0.24), (0.40, 1.08), (0.74, 0.60)),      # zwei Lappen
                ((-0.86, 0.80), (-0.60, 0.86), (0.20, 0.92), (0.52, 0.90), (0.84, 0.30)))      # flach abgeplatzt


def netz_sockel(art, zust, var, D=None, liste=()):
    """Wie netz(), aber Kantenabplatzer, Poren und Ausbrueche als gezeichnete Vielecke (wenige Dreiecke je Block).
    Liefert (Dreiecke, Randlinie, Ausbruchsohlen [(Ring, Mitte)], weiche Normalen der Ausbrueche)."""
    heil = zust == "heil"; vorn = 0.502; ya, yb = 0.2496, 0.2504
    r = M.rng_("p49flach", art, zust, var)
    tris = []; kette = [(-0.5, 0.0, vorn)]; rand = [(-0.5, 0.0, vorn)]; weich = {}
    for i, (cx, cy, rx, ry) in enumerate(KANTEN):
        if var != 1: cx += float(M.rng_("kx", var, i).uniform(-0.09, 0.07))
        g = 1.0 if heil else 1.5; rx *= g; ry *= g; hinten = 0.5 - (0.013 if heil else 0.022)
        cx = float(np.clip(cx, -0.495 + rx * 1.1, 0.495 - rx * 1.1))
        links, rechts = (cx - rx, 0.0, vorn), (cx + rx, 0.0, vorn)
        um = [links]                                               # Bruchkante: ungleich lange, gebrochene Stuecke
        for u, h in SOCKEL_KANTE[zlib.crc32(("kante|%s|%s|%d|%d" % (art, zust, var, i)).encode()) % len(SOCKEL_KANTE)]:
            um.append((cx + rx * (u + float(r.uniform(-0.08, 0.08))), ry * h * float(r.uniform(0.8, 1.2)), vorn))
        um.append(rechts); n0 = len(tris)
        innen = [links, (cx - rx * 0.48, ry * 0.34, hinten), (cx + rx * 0.34, ry * 0.46, hinten + 0.003), rechts]
        boden = [links, (cx - rx * 0.55, 0.0, hinten), (cx + rx * 0.42, 0.0, hinten + 0.002), rechts]
        a, b = 0, 0                                                # Streifen zwischen Bruchkante und Sohle
        while a < len(um) - 1 or b < len(innen) - 1:
            if b == len(innen) - 1 or (a < len(um) - 1 and um[a + 1][0] <= innen[b + 1][0]):
                t = (innen[b], um[a + 1], um[a]); a += 1
            else:
                t = (innen[b], innen[b + 1], um[a]); b += 1
            if abs(flaeche2(*t)) > 1e-9: tris.append((t, True))
        for t in ((links, boden[1], innen[1]), (boden[1], boden[2], innen[2]), (boden[1], innen[2], innen[1]), (boden[2], rechts, innen[2])):
            tris.append((t, True))
        if zust == "beschaedigt": weich.update(weiche_normalen(tris[n0:], um))
        kette += um; rand += boden
    kette += [(0.5, 0.0, vorn), (0.5, ya, vorn), (-0.5, ya, vorn)]
    rand += [(0.5, 0.0, vorn), (0.5, ya, vorn), (0.5, yb, 0.5), (0.5, 1.0, 0.5), (-0.5, 1.0, 0.5), (-0.5, yb, 0.5), (-0.5, ya, vorn)]
    unten, oben = [], []; sohlen = []
    oben_kante = [(0.5, ya, vorn), (-0.5, ya, vorn)]; unten_kante = [(-0.5, yb, 0.5), (0.5, yb, 0.5)]
    luecken = []                                                   # x-Bereiche, in denen ein Ausbruch den 2-mm-Absatz unterbricht
    if zust == "beschaedigt":
        for i, e in enumerate(liste):
            um = umriss(i, e, ("beton", "sockel", zust, var))
            tief_y = [p for p in um if p[1] <= ya]; hoch_y = [p for p in um if p[1] >= yb]
            drei = lambda p: (p[0], p[1], vorn if p[1] <= ya else 0.5)
            if tief_y and hoch_y:                                  # Ausbruch quer ueber den Absatz: Kerbe in beide Flaechen
                um = [p for p in um if p[1] <= ya or p[1] >= yb]; n = len(um)
                start = next(k for k in range(n) if um[k][1] <= ya and um[k - 1][1] >= yb)
                um = um[start:] + um[:start]; nu = sum(p[1] <= ya for p in um)
                u, o = um[:nu], um[nu:]
                assert all(p[1] <= ya for p in u) and all(p[1] >= yb for p in o), "Umriss kreuzt den Absatz mehrfach"
                schnitt = lambda a, b, y: (a[0] + (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]), y)
                la, lb, ra, rb = schnitt(o[-1], u[0], ya), schnitt(o[-1], u[0], yb), schnitt(u[-1], o[0], ya), schnitt(u[-1], o[0], yb)
                oben_kante[1:1] = [drei(p) for p in ([ra] + u[::-1] + [la])]
                unten_kante[1:1] = [drei(p) for p in ([lb] + o[::-1] + [rb])]
                luecken.append((la[0], lb[0], rb[0], ra[0]))
                ring = [drei(p) for p in (u + [ra, rb] + o + [lb, la])]
            else:
                ring = [drei(p) for p in um]
                (unten if tief_y else oben).append(ring[::-1])
            t, innen, c = mulde(ring, (e[0], e[1], e[4]), D, profil_von(i, "beton", "sockel", zust, var))
            tris += t; sohlen.append((innen, c)); weich.update(weiche_normalen(t, ring))
    kette = kette[:-2] + oben_kante
    for i, (cx, cy, rx, ry, tief) in enumerate(M.schadensliste("beton", "sockel", zust, var) if art == "beton" and zust == "verwittert" else []):
        z = vorn if cy < ya else 0.5
        lp = [(cx + rx * 0.75 * math.cos(w) * f, cy + ry * 0.75 * math.sin(w) * f, z)
              for w, f in ((k * math.tau / 6, float(r.uniform(0.7, 1.2))) for k in range(6))]
        grund = (cx + rx * 0.1, cy - ry * 0.1, z - tief * 0.8)
        for k in range(6): tris.append(((lp[k], lp[(k + 1) % 6], grund), True))
        (unten if cy < ya else oben).append(lp[::-1])
    tris += [(t, False) for t in ohren(kette, unten)]
    tris += [(t, False) for t in ohren(unten_kante + [(0.5, 1.0, 0.5), (-0.5, 1.0, 0.5)], oben)]
    links = (-0.5, ya, vorn), (-0.5, yb, 0.5)
    for xl, xlb, xrb, xr in sorted(luecken) + [(0.5, 0.5, None, None)]:        # Absatzstreifen zwischen den Kerben
        a, d = links; b, c = (xl, ya, vorn), (xlb, yb, 0.5)
        tris += [((a, b, c), False), ((a, c, d), False)]
        if xr is not None: links = (xr, ya, vorn), (xrb, yb, 0.5)
    return tris, rand, sohlen, weich


def kern_als_quader(kern, tief):
    """Stahlbeton-Kern: die 12 gestapelten Reihenkaesten (innen unsichtbar) durch die fuenf Aussenflaechen ersetzen, gleiche UV-Abbildung."""
    T = ecken_von(kern).astype(float)
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
    neu = Sammler(True); weg = np.zeros(len(T), bool)
    for achse, wert, vz, uv_achsen in ((0, -0.5, -1, (2, 1)), (0, 0.5, 1, (2, 1)), (2, -0.5, -1, (0, 1)), (1, 0.0, -1, (0, 2))):
        m = (np.abs(T[..., achse] - wert).max(1) < 1e-4) & (n[:, achse] * vz > 0.9) & ~weg
        if not m.any(): continue
        uv = uv_abbildung(kern, m, uv_achsen)
        ist = kern["att"]["TEXCOORD_0"][kern["idx"].reshape(-1, 3)[m]]
        soll = np.array([[uv(p) for p in t] for t in T[m]])
        if np.abs(ist - soll).max() > 0.002: continue                 # keine einheitliche Abbildung: Flaeche unveraendert lassen
        lo, hi = T[m].reshape(-1, 3).min(0), T[m].reshape(-1, 3).max(0)
        u, v = [i for i in range(3) if i != achse]
        e = []
        for du, dv in ((0, 0), (1, 0), (1, 1), (0, 1)):
            p = lo.copy(); p[u] = (hi if du else lo)[u]; p[v] = (hi if dv else lo)[v]; e.append(p)
        h = [0.0, 0.0, 0.0]; h[achse] = vz
        for a, b, c in ((0, 1, 2), (0, 2, 3)): neu.tri(kern["mat"], (e[a], e[b], e[c]), [uv(e[a]), uv(e[b]), uv(e[c])], h)
        weg |= m
    innen = (np.abs(T[..., 2] - tief).max(1) < 1e-4) | ((np.abs(n[:, 1]) > 0.9) & (T[..., 1].min(1) > 1e-4) & (T[..., 1].max(1) < 0.9999))
    behalten(kern, ~weg & ~innen)
    return neu


# ------------------------------------------------------------------ Umbau
class Sammler:
    """Neue Dreiecke je Material, Attribute passend zum Ziel (UV2 = (0, -2) wie die Kachelflaechen der Atlas-Wandsets)."""
    def __init__(s, uv2): s.d = {}; s.uv2 = uv2

    def tri(s, mat, pts, uvs, hint=None, normalen=None):
        a, b, c = (np.asarray(v, float) for v in pts); n = np.cross(b - a, c - a); l = np.linalg.norm(n)
        if l < 1e-10: return
        n /= l; pts, uvs = [a, b, c], list(uvs)
        if hint is not None and np.dot(n, hint) < 0:
            pts = [a, c, b]; uvs = [uvs[0], uvs[2], uvs[1]]; n = -n
            if normalen is not None: normalen = [normalen[0], normalen[2], normalen[1]]
        e = s.d.setdefault(mat, {"P": [], "N": [], "T": []})
        e["P"] += pts; e["N"] += [n] * 3 if normalen is None else list(normalen); e["T"] += uvs

    def anhaengen(s, prims):
        for mat, e in s.d.items():
            att = {"POSITION": np.array(e["P"], "<f4"), "NORMAL": np.array(e["N"], "<f4"), "TEXCOORD_0": np.array(e["T"], "<f4")}
            if s.uv2: att["TEXCOORD_1"] = np.tile(np.array((0.0, -2.0), "<f4"), (len(e["P"]), 1))
            alle = np.hstack(list(att.values()))
            _, erst, um = np.unique(alle.round(6), axis=0, return_index=True, return_inverse=True)
            att = {k: v[erst] for k, v in att.items()}; idx = um.ravel()
            ziel = next((p for p in prims if p["mat"] == mat and set(p["att"]) == set(att)), None)
            if ziel is None: prims.append({"att": att, "idx": idx, "mat": mat}); continue
            n0 = len(ziel["att"]["POSITION"])
            ziel["att"] = {k: np.vstack([ziel["att"][k], att[k]]) for k in att}; ziel["idx"] = np.concatenate([ziel["idx"], idx + n0])


def uv_abbildung(prim, auswahl, achsen):
    """Affine UV = f(Position) aus den vorhandenen Dreiecken (damit der Atlasausschnitt bleibt)."""
    v = np.unique(prim["idx"].reshape(-1, 3)[auswahl].ravel())
    P = prim["att"]["POSITION"][v]; A = np.c_[P[:, list(achsen)], np.ones(len(v))]
    koef = np.linalg.lstsq(A, prim["att"]["TEXCOORD_0"][v], rcond=None)[0]
    return lambda p: tuple(np.r_[np.asarray(p, float)[list(achsen)], 1.0] @ koef)


def ecken_von(prim): return prim["att"]["POSITION"][prim["idx"].reshape(-1, 3)]


def behalten(prim, maske): prim["idx"] = prim["idx"].reshape(-1, 3)[maske].ravel()


def korn(S, mat, mitte, g, r):
    """Zuschlagkorn: flaches, unregelmaessiges Oktaeder im Ausbruchgrund."""
    c = np.asarray(mitte, float)
    pts = [c + np.array(v, float) * g * r.uniform(0.6, 1.3) for v in ((1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0))]
    spitze = c + (r.uniform(-0.3, 0.3) * g, r.uniform(-0.3, 0.3) * g, g * 0.65)
    for i in range(4):
        a, b = pts[i], pts[(i + 1) % 4]; h = (a + b) / 2 - c + (0, 0, g * 0.6)
        S.tri(mat, (a, b, spitze), [(q[0], -q[1]) for q in (a, b, spitze)], h)


def baue(art, form, zust, var, aus):
    name = name_von(art, form, zust, var); rel = REL + name + ".glb"
    quelle = subprocess.run(["git", "-C", WURZEL, "show", BASIS + ":" + rel], capture_output=True, check=True).stdout
    j, netze = lies(quelle)
    vis = next(n for n in j["nodes"] if "mesh" in n and "-col" not in n["name"])["mesh"]
    prims = netze[vis]; mname = lambda p: j["materials"][p["mat"]]["name"]
    vorher = sum(len(p["idx"]) // 3 for p in prims)
    lo0 = np.min([p["att"]["POSITION"].min(0) for p in prims], 0); hi0 = np.max([p["att"]["POSITION"].max(0) for p in prims], 0)
    D, B, liste, D0 = felder(art, form, zust, var)
    flach = form == "sockel" or zust == "beschaedigt"            # gezeichnet statt Hoehenfeld
    weich = {}
    if form == "sockel": tris, rand, sohlen, weich = netz_sockel(art, zust, var, D, liste)
    elif flach: tris, rand, sohlen, weich = netz_beschaedigt(form, zust, var, D, liste)
    else: tris, rand = netz(D, B, D0); sohlen = []
    S = Sammler(art == "stahlbeton")

    if art == "beton":
        front = next(p for p in prims if mname(p).startswith("ls_beton_")); kern = next(p for p in prims if mname(p).startswith("ls_mauergrund"))
        vorn = front["mat"]; tief = 0.47
        uv_vorn = lambda p: (p[0] * 0.5, -p[1] * 0.5)
        behalten(front, np.zeros(len(front["idx"]) // 3, bool))
        behalten(kern, ecken_von(kern)[..., 2].min(1) < 0.4855)      # Kern-Vorderseite und Sockelauflage weg
        kp = kern["att"]["POSITION"]; kp[:, 2] = np.where(kp[:, 2] > tief, tief, kp[:, 2])
        kante = {s: (vorn, lambda p, s=s: (p[2] * 0.5 if s in "lr" else p[0] * 0.5, -p[2] * 0.5 if s in "ou" else -p[1] * 0.5)) for s in "lrou"}
    else:
        front = next(p for p in prims if mname(p).endswith(".seite_pz")); kern = next(p for p in prims if mname(p).endswith(".seite_bruch"))
        oben = next(p for p in prims if mname(p).endswith(".seite_py"))
        vorn = front["mat"]; tief = 0.33
        T = ecken_von(front); uv_vorn = uv_abbildung(front, np.abs(T[..., 2] - 0.5).max(1) < 1e-4, (0, 1))
        T = ecken_von(kern); uv_l = uv_abbildung(kern, (np.abs(T[..., 0] + 0.5).max(1) < 1e-4) & (T[..., 2].min(1) > 0.329), (2, 1))
        T = ecken_von(oben); uv_o = uv_abbildung(oben, np.abs(T[..., 1] - 1.0).max(1) < 1e-4, (0, 2))
        for p in prims: behalten(p, ecken_von(p)[..., 2].max(1) < 0.3305)       # komplette Frontschicht neu
        kante = {"l": (kern["mat"], uv_l), "r": (kern["mat"], uv_l), "u": (kern["mat"], lambda p: uv_l((p[0], p[0], p[2]))), "o": (oben["mat"], uv_o)}
        if form == "sockel": kern_als_quader(kern, tief).anhaengen(prims)

    bruch = material(j, "ls_bruch_beton", (0.76, 0.73, 0.69)) if B.max() > 0.3 else None
    for pts, ist_bruch in tris:
        if ist_bruch:
            nn = [weich.get(schluessel(p)) for p in pts]
            S.tri(bruch, pts, [(p[0] * BRUCH_UV, -p[1] * BRUCH_UV) for p in pts], (0, 0, 1), None if any(n is None for n in nn) else nn)
        else: S.tri(vorn, pts, [uv_vorn(p) for p in pts], (0, 0, 1))
    for a, b in zip(rand, rand[1:] + rand[:1]):                  # Raender nach hinten
        if abs(a[1]) < 1e-6 and abs(b[1]) < 1e-6: s, h = "u", (0, -1, 0)
        elif abs(a[1] - 1) < 1e-6 and abs(b[1] - 1) < 1e-6: s, h = "o", (0, 1, 0)
        elif a[0] < 0: s, h = "l", (-1, 0, 0)
        else: s, h = "r", (1, 0, 0)
        mat, uv = kante[s]; qa, qb = (a[0], a[1], tief), (b[0], b[1], tief)
        S.tri(mat, (a, b, qb), (uv(a), uv(b), uv(qb)), h); S.tri(mat, (a, qb, qa), (uv(a), uv(qb), uv(qa)), h)
    if flach: assert abs(sum(flaeche2(*t) for t, _ in tris) / 2 - 1.0) < 2e-3, (name, "Front nicht lueckenlos")

    # Zuschlagkoerner im Ausbruch
    r = M.rng_("p49", art, form, zust, var)
    if zust == "beschaedigt":
        kmat = material(j, "ls_bruch_korn", (1.0, 0.93, 0.82)); dmat = material(j, "ls_bruch_korn_dunkel", (0.45, 0.40, 0.35))
        for innen, c in sohlen:                                  # gezeichneter Ausbruch: Koerner auf der Sohle
            for i in range(4):
                q = innen[(i * len(innen)) // 4 + int(r.integers(0, 3))]; f = float(r.uniform(0.25, 0.75))
                p = [c[k] + (q[k] - c[k]) * f for k in range(3)]
                korn(S, kmat if r.uniform() < 0.55 else dmat, p, float(r.uniform(0.009, 0.014)), r)

    # Risse folgen der Flaeche und enden am Ausbruch
    for p in prims:
        if mname(p) == "ls_riss" and len(p["idx"]):
            T = ecken_von(p)
            behalten(p, np.array([all(M.wert(B, v[0], v[1]) < 0.05 for v in t) for t in T]))
            pos = p["att"]["POSITION"]
            for v in pos: v[2] = min(v[2] - M.wert(D, v[0], v[1]) + 0.0004, 0.5024)
    # Bewehrung: nur im groessten Ausbruch des beschaedigten Blocks
    for p in prims:
        if mname(p) == "ls_rost_bewehrung":
            behalten(p, np.zeros(len(p["idx"]) // 3, bool))
            assert zust == "beschaedigt" and liste
            cx, cy, rx, ry, t = max(liste, key=lambda e: e[2] * e[3])
            stab = glbbau.Mesh(); dummy = type("Rost", (), {"uv": 1.0})(); z = 0.5 - t * 0.55
            for fest, a, b, quer in ((cy - ry * 0.25, cx - rx * 1.15, cx + rx * 1.15, True), (cx + rx * 0.2, cy - ry * 1.15, cy + ry * 1.15, False)):
                pts = []
                for u in np.linspace(a, b, 5 if flach else 9):
                    x, y = (u, fest) if quer else (fest, u)
                    x = float(np.clip(x, -0.47, 0.47)); y = float(np.clip(y, 0.03, 0.9 if form == "ende" else 0.97))
                    d = M.wert(D, x, y)
                    pts.append((x, y, (z if d > t * 0.3 else 0.5 - d - 0.014) + (0.004 if quer else -0.004)))
                for q0, q1 in zip(pts, pts[1:]):
                    if np.linalg.norm(np.subtract(q1, q0)) > 1e-4: stab.tube(dummy, q0, q1, 0.0065, segs=4 if flach else 6, caps=not flach, col=False)
            e = stab.prims[dummy]; I = np.array(e["I"]).reshape(-1, 3)
            for tri_ in I: S.tri(p["mat"], [e["P"][v] for v in tri_], [e["T"][v] for v in tri_], None, [np.asarray(e["N"][v], float) for v in tri_])

    S.anhaengen(prims)
    netze[vis] = [p for p in prims if len(p["idx"])]
    lo = np.min([p["att"]["POSITION"].min(0) for p in netze[vis]], 0); hi = np.max([p["att"]["POSITION"].max(0) for p in netze[vis]], 0)
    assert np.abs(lo - lo0).max() < 0.0025 and np.abs(hi - hi0).max() < 0.0025, (name, lo0, hi0, lo, hi)
    nachher = sum(len(p["idx"]) // 3 for p in netze[vis]); assert nachher <= 8000, (name, nachher)
    for p in netze[vis] if form == "sockel" else []:        # keine nach oben geneigte Flaeche an der Oberkante: sie faengt das Himmelslicht (helle Linie ueber die Wand)
        T = ecken_von(p).astype(float); n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        assert not ((T[..., 1].min(1) > 0.98) & (n[:, 1] > 0.3) & (n[:, 2] > 0.3)).any(), (name, "Fase an der Oberkante")
    j.setdefault("extras", {})["ls_geo_muster"] = 1
    schreibe(os.path.join(aus, name + ".glb"), j, netze)
    print(name, vorher, "->", nachher, "Dreiecke", flush=True)
    return name, vorher, nachher


if __name__ == "__main__":
    aus = sys.argv[sys.argv.index("--aus") + 1] if "--aus" in sys.argv else os.path.join(WURZEL, REL)
    os.makedirs(aus, exist_ok=True)
    for spez in PLAN: baue(*spez, aus)
