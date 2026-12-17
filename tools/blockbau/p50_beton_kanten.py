"""P50 Beschaedigte Beton-Ecken und -Kronen leicht (Master v19 Kap. 04d/13d), wie p49 die Vollbloecke: gezeichnete Flaechen statt
zerschnittener Kantenkloetze. Gleiche IDs, Dateien, Masse, Kollision und Materialnamen; Ziel <= 800 Dreiecke je Block.
Sichtseiten (Ecke: +Z und +X, Krone: +Z und oben) mit Ausbruechen und gebrochener Kante; Bruchmaterial mit Splitter-Normalmap (p50_bruchkarte.py).
Quelle ist immer der Stand vor P50 (git BASIS), ein zweiter Lauf ergibt dieselben Dateien.
Aufruf: python p50_beton_kanten.py [--aus <ordner>]"""
import os, random, subprocess, sys, zlib
import numpy as np
import glbbau
import p48_beton_muster as M
import p49_beton_geometrie as P

BASIS = "9bc5ece30"
PLAN = [("ecke", v) for v in (1, 2, 3, 4)] + [("krone", 1)]
FASE = 0.011
# Ausbrueche (x, y, rx, ry, Tiefe) je Variante, damit nebeneinander nicht derselbe Schaden steht
VORN = {("ecke", 1): [(-0.20, 0.66, 0.15, 0.11, 0.045), (0.18, 0.22, 0.12, 0.14, 0.04)],
        ("ecke", 2): [(0.14, 0.62, 0.13, 0.12, 0.045), (-0.24, 0.24, 0.14, 0.11, 0.04)],
        ("ecke", 3): [(-0.06, 0.44, 0.17, 0.13, 0.05), (0.24, 0.14, 0.10, 0.08, 0.035)],
        ("ecke", 4): [(0.19, 0.76, 0.11, 0.10, 0.035), (-0.20, 0.36, 0.13, 0.10, 0.04)],
        ("krone", 1): [(-0.22, 0.64, 0.15, 0.11, 0.045), (0.27, 0.24, 0.12, 0.15, 0.04)]}
SEITE = {1: (0.06, 0.40, 0.11, 0.09, 0.035), 2: (-0.10, 0.72, 0.09, 0.10, 0.035), 3: (0.12, 0.62, 0.10, 0.08, 0.03), 4: (-0.04, 0.22, 0.12, 0.09, 0.035)}


# Kantenprofile (u -1..1 laengs, h 0..1 Tiefe): je Ausbruch per Saat eines; hoechstens 7 Punkte (Dreiecksbudget)
KANTEN = (((-1.0, 0.0), (-0.82, 0.78), (-0.38, 0.42), (-0.05, 1.0), (0.3, 0.5), (0.52, 0.72), (1.0, 0.0)),      # zackig
          ((-1.0, 0.0), (-0.86, 0.92), (-0.30, 0.66), (0.45, 0.30), (1.0, 0.0)),                                 # schraeg auslaufend
          ((-1.0, 0.0), (-0.66, 0.70), (-0.22, 0.14), (0.02, 0.10), (0.44, 1.0), (0.86, 0.55), (1.0, 0.0)),      # zwei Kerben
          ((-1.0, 0.0), (-0.74, 0.60), (0.40, 0.68), (0.62, 0.95), (1.0, 0.0)))                                  # flach mit Zacke


def kante(seed, zahl):
    """Gebrochene Kante: Stuetzpunkte (t 0..1, Schnittbreite). An den Blockgrenzen immer die glatte Fase."""
    r = random.Random(seed); pts = [(0.0, FASE)]; erst = r.randrange(len(KANTEN))
    for k in range(zahl):
        halb = r.uniform(0.05, 0.11); m = (k + r.uniform(0.3, 0.7)) / zahl
        m = min(max(m, halb + 0.02), 0.98 - halb); tief = r.uniform(0.030, 0.055)
        form = KANTEN[(erst + k) % len(KANTEN)]; spiegel = -1.0 if r.random() < 0.5 else 1.0      # zwei Ausbrueche: nie dasselbe Profil
        for u, h in sorted((u * spiegel, h) for u, h in form):
            t = m + u * halb
            if t > pts[-1][0] + 0.005: pts.append((t, FASE + tief * h * r.uniform(0.8, 1.15)))
    pts.append((1.0, FASE)); return pts


def uv_grund(p, n):
    """Abbildung wie im bisherigen Mauergrund (gemessen an den GLB)."""
    ax = int(np.argmax(np.abs(n)))
    return (0.25 * p[2], -0.5 * p[1]) if ax == 0 else (0.25 * p[0], -0.5 * p[2]) if ax == 1 else (0.25 * p[0], -0.5 * p[1])


def flaeche(S, mat, ecken, n, uv):
    for k in range(1, len(ecken) - 1): S.tri(mat, (ecken[0], ecken[k], ecken[k + 1]), [uv(p) for p in (ecken[0], ecken[k], ecken[k + 1])], n)


def fase(S, beton, bruch, pts, ort_a, ort_b, innen):
    """Kantenstreifen zwischen zwei Sichtflaechen. ort_a/ort_b(t, c) = Randpunkt der jeweiligen Flaeche, innen = Richtung ins Material."""
    aussen = -np.asarray(innen, float)
    for (t0, c0), (t1, c1) in zip(pts, pts[1:]):
        a0, a1 = np.array(ort_a(t0, c0)), np.array(ort_a(t1, c1)); b0, b1 = np.array(ort_b(t0, c0)), np.array(ort_b(t1, c1))
        if max(c0, c1) < FASE + 0.004:
            flaeche(S, beton, [a0, a1, b1, b0], aussen, lambda p: (p[0] * 0.5, -p[1] * 0.5)); continue
        m0 = (a0 + b0) / 2 + np.asarray(innen, float) * (c0 - FASE) * 0.22; m1 = (a1 + b1) / 2 + np.asarray(innen, float) * (c1 - FASE) * 0.22
        uv = lambda p: ((p[0] + p[2]) * P.BRUCH_UV, -p[1] * P.BRUCH_UV)
        flaeche(S, bruch, [a0, a1, m1, m0], aussen, uv); flaeche(S, bruch, [m0, m1, b1, b0], aussen, uv)


def ausbrueche(liste, key, umriss_ecken, grenze):
    """Ringe (gegen den Uhrzeigersinn, z = 0,5) und Mulden derselben Art wie p49. grenze(x, y) haelt den Rand von der Kante weg."""
    D = np.zeros((M.N, M.N), np.float32)
    for i, e in enumerate(liste): D = np.maximum(D, M.abplatzer(*e, i, *key)[0])
    aus = []
    for i, e in enumerate(liste):
        ring = [(*grenze(x, y), 0.5) for x, y in P.umriss(i, e, key, umriss_ecken)]
        t, sohle, c = P.mulde(ring, (e[0], e[1], e[4]), D)
        aus.append((ring, t, sohle, c))
    return D, aus


def mulden_dazu(S, bruch, aus, dreh):
    """dreh: Abbildung aus der Vorderansicht auf die Zielflaeche (Identitaet oder Vierteldrehung um Y)."""
    for ring, t, _, _ in aus:
        weich = P.weiche_normalen(t, ring)
        for pts, _ in t:
            nn = [dreh(weich[P.schluessel(p)]) for p in pts]
            S.tri(bruch, [dreh(p) for p in pts], [(p[0] * P.BRUCH_UV, -p[1] * P.BRUCH_UV) for p in pts], dreh((0, 0, 1)), nn)


def baue(form, var, aus_dir):
    name = P.name_von("beton", form, "beschaedigt", var); rel = P.REL + name + ".glb"
    quelle = subprocess.run(["git", "-C", P.WURZEL, "show", BASIS + ":" + rel], capture_output=True, check=True).stdout
    j, netze = P.lies(quelle)
    vis = next(n for n in j["nodes"] if "mesh" in n and "-col" not in n["name"])["mesh"]
    prims = netze[vis]; mname = lambda p: j["materials"][p["mat"]]["name"]
    vorher = sum(len(p["idx"]) // 3 for p in prims)
    lo0 = np.min([p["att"]["POSITION"].min(0) for p in prims], 0); hi0 = np.max([p["att"]["POSITION"].max(0) for p in prims], 0)
    beton = next(p for p in prims if mname(p).startswith("ls_beton_")); grund = next(p for p in prims if mname(p).startswith("ls_mauergrund"))
    bm, gm = beton["mat"], grund["mat"]
    for p in (beton, grund): P.behalten(p, np.zeros(len(p["idx"]) // 3, bool))
    bruch = P.material(j, "ls_bruch_beton", (0.76, 0.73, 0.69))
    S = P.Sammler(False)
    basis = zlib.crc32(name.encode())
    ecke = form == "ecke"
    k1 = kante(basis, 2); k2 = kante(basis + 1, 2)
    c_von = lambda pts, t: float(np.interp(t, [a for a, _ in pts], [c for _, c in pts]))
    uv_v = lambda p: (p[0] * 0.5, -p[1] * 0.5)
    g = lambda ecken, n: flaeche(S, gm, ecken, n, lambda p: uv_grund(p, n))

    # Vorderseite
    if ecke:
        grenze = lambda x, y: (min(x, 0.42), y)
        rand = [(-0.5, 0.0, 0.5)] + [(0.5 - c, t, 0.5) for t, c in k1] + [(-0.5, 1.0, 0.5)]
    else:
        grenze = lambda x, y: (x, min(y, 0.91))
        rand = [(-0.5, 0.0, 0.5), (0.5, 0.0, 0.5)] + [(t - 0.5, 1.0 - c, 0.5) for t, c in reversed(k1)]
    liste = VORN[form, var]
    D, vorn = ausbrueche(liste, ("beton", form, "beschaedigt", var), 16, grenze)
    for t in P.ohren(rand, [a[0][::-1] for a in vorn]): S.tri(bm, t, [uv_v(p) for p in t], (0, 0, 1))
    mulden_dazu(S, bruch, vorn, lambda p: np.asarray(p, float))

    if ecke:
        # rechte Sichtseite: in der Vorderansicht gezeichnet (x = -z) und um Y gedreht
        dreh = lambda p: np.array((p[2], p[1], -p[0]), float)
        seite_rand = [(-0.5 + k1[0][1], 0.0, 0.5), (0.5, 0.0, 0.5), (0.5, 1.0, 0.5)] + [(-0.5 + c, t, 0.5) for t, c in reversed(k1[1:])]
        _, seite = ausbrueche([SEITE[var]], ("beton", "seite", "beschaedigt", var), 12, lambda x, y: (max(x, -0.42), y))
        for t in P.ohren(seite_rand, [a[0][::-1] for a in seite]):
            S.tri(bm, [dreh(p) for p in t], [(dreh(p)[2] * 0.5, -p[1] * 0.5) for p in t], (1, 0, 0))
        mulden_dazu(S, bruch, seite, dreh)
        fase(S, bm, bruch, k1, lambda t, c: (0.5 - c, t, 0.5), lambda t, c: (0.5, t, 0.5 - c), (-0.71, 0, -0.71))
        g([(-0.5, 0, -0.5), (-0.5, 0, 0.5), (-0.5, 1, 0.5), (-0.5, 1, -0.5)], (-1, 0, 0))
        g([(-0.5, 0, -0.5), (0.5, 0, -0.5), (0.5, 1, -0.5), (-0.5, 1, -0.5)], (0, 0, -1))
        for y, h, c in ((0.0, -1, k1[0][1]), (1.0, 1, k1[-1][1])):
            g([(-0.5, y, -0.5), (0.5, y, -0.5), (0.5, y, 0.5 - c), (0.5 - c, y, 0.5), (-0.5, y, 0.5)], (0, h, 0))
    else:
        fase(S, bm, bruch, k1, lambda t, c: (t - 0.5, 1.0 - c, 0.5), lambda t, c: (t - 0.5, 1.0, 0.5 - c), (0, -0.71, -0.71))
        fase(S, bm, bruch, k2, lambda t, c: (t - 0.5, 1.0 - c, -0.5), lambda t, c: (t - 0.5, 1.0, -0.5 + c), (0, -0.71, 0.71))
        ts = sorted({t for t, _ in k1} | {t for t, _ in k2})
        for t0, t1 in zip(ts, ts[1:]):      # Kronenflaeche zwischen den beiden Bruchkanten
            g([(t0 - 0.5, 1, -0.5 + c_von(k2, t0)), (t1 - 0.5, 1, -0.5 + c_von(k2, t1)), (t1 - 0.5, 1, 0.5 - c_von(k1, t1)), (t0 - 0.5, 1, 0.5 - c_von(k1, t0))], (0, 1, 0))
        g([(-0.5, 0, -0.5), (0.5, 0, -0.5)] + [(t - 0.5, 1.0 - c, -0.5) for t, c in reversed(k2)], (0, 0, -1))
        for x, h, i in ((-0.5, -1, 0), (0.5, 1, -1)):
            g([(x, 0, -0.5), (x, 0, 0.5), (x, 1 - k1[i][1], 0.5), (x, 1, 0.5 - k1[i][1]), (x, 1, -0.5 + k2[i][1]), (x, 1 - k2[i][1], -0.5)], (h, 0, 0))
        g([(-0.5, 0, -0.5), (0.5, 0, -0.5), (0.5, 0, 0.5), (-0.5, 0, 0.5)], (0, -1, 0))

    # Zuschlagkoerner und Bewehrungskreuz wie p49
    r = M.rng_("p50", form, var)
    kmat = P.material(j, "ls_bruch_korn", (1.0, 0.93, 0.82)); dmat = P.material(j, "ls_bruch_korn_dunkel", (0.45, 0.40, 0.35))
    for _, _, sohle, c in vorn:
        for i in range(3):
            q = sohle[(i * len(sohle)) // 3 + int(r.integers(0, 3))]; f = float(r.uniform(0.25, 0.75))
            P.korn(S, kmat if r.uniform() < 0.55 else dmat, [c[k] + (q[k] - c[k]) * f for k in range(3)], float(r.uniform(0.010, 0.016)), r)
    cx, cy, rx, ry, tief = max(liste, key=lambda e: e[2] * e[3])
    for p in prims:
        if mname(p) == "ls_rost_bewehrung":
            P.behalten(p, np.zeros(len(p["idx"]) // 3, bool))
            stab = glbbau.Mesh(); dummy = type("Rost", (), {"uv": 1.0})(); z = 0.5 - tief * 0.55
            for fest, a, b, quer in ((cy - ry * 0.25, cx - rx * 1.1, cx + rx * 1.1, True), (cx + rx * 0.2, cy - ry * 1.1, cy + ry * 1.1, False)):
                pts = []
                for u in np.linspace(a, b, 5):
                    x, y = (u, fest) if quer else (fest, u)
                    x, y = grenze(float(np.clip(x, -0.47, 0.47)), float(np.clip(y, 0.03, 0.97)))
                    d = M.wert(D, x, y)
                    pts.append((x, y, (z if d > tief * 0.3 else 0.5 - d - 0.014) + (0.004 if quer else -0.004)))
                for q0, q1 in zip(pts, pts[1:]):
                    if np.linalg.norm(np.subtract(q1, q0)) > 1e-4: stab.tube(dummy, q0, q1, 0.0065, segs=4, caps=False, col=False)
            e = stab.prims[dummy]
            for t_ in np.array(e["I"]).reshape(-1, 3):
                S.tri(p["mat"], [e["P"][v] for v in t_], [e["T"][v] for v in t_], None, [np.asarray(e["N"][v], float) for v in t_])
        elif mname(p) == "ls_riss":
            # Risse nur auf heiler Vorderflaeche, nicht ueber Ausbruch und Kante
            T = P.ecken_von(p)
            frei = lambda v: M.wert(D, v[0], v[1]) < 0.002 and (v[0] < 0.44 if ecke else v[1] < 0.93) and v[2] > 0.4
            P.behalten(p, np.array([all(frei(v) for v in t) for t in T]))
    S.anhaengen(prims)
    netze[vis] = [p for p in prims if len(p["idx"])]
    lo = np.min([p["att"]["POSITION"].min(0) for p in netze[vis]], 0); hi = np.max([p["att"]["POSITION"].max(0) for p in netze[vis]], 0)
    assert np.abs(lo - lo0).max() < 0.0025 and np.abs(hi - hi0).max() < 0.0025, (name, lo0, hi0, lo, hi)
    je = {mname(p): len(p["idx"]) // 3 for p in netze[vis]}; nachher = sum(je.values())
    print(name, vorher, "->", nachher, je, flush=True)
    assert nachher <= 800, (name, nachher)
    j.setdefault("extras", {})["ls_geo_muster"] = 1
    P.schreibe(os.path.join(aus_dir, name + ".glb"), j, netze)


if __name__ == "__main__":
    aus = sys.argv[sys.argv.index("--aus") + 1] if "--aus" in sys.argv else os.path.join(P.WURZEL, P.REL)
    os.makedirs(aus, exist_ok=True)
    for spez in PLAN: baue(*spez, aus)
