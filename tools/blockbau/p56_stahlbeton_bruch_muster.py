#!/usr/bin/env python3
"""P56 MUSTER Stahlbeton verwittert / beschaedigt mit sichtbarer Bewehrung im Bruch (Master v19 Kap. 04d/13d). Noch KEIN Ausrollen.
Ausgang ist der Spielblock ls_block_wandset_stahlbeton_voll_1x1 (Masse, Kollision, Materialnamen bleiben, der Welt-Shader haengt an den Namen);
nur die Frontschicht wird wie in p49 neu gezeichnet. Bewehrung: Matte aus gerippten Staeben knapp 5 cm hinter der Flaeche, nur im Bereich der Ausbrueche
(dahinter verdeckt die heile Flaeche sie ohnehin). verwittert = Abplatzung laengs eines rostenden Stabs, beschaedigt = grosser Ausbruch mit Matte,
ein Stab gerissen. Aufruf: python p56_stahlbeton_bruch_muster.py <ausgabeordner>"""
import io, json, math, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw
import glbbau
import p48_beton_muster as M
import p49_beton_geometrie as P

NAME = "ls_block_wandset_stahlbeton_voll_1x1"
TIEF = 0.33
ZV = 0.452          # Ebene der stehenden Staebe, die liegenden 17 mm davor
# Ausbrueche (x, y, rx, ry, Tiefe)
SCHADEN = {"verwittert": [(0.17, 0.53, 0.062, 0.25, 0.070), (-0.25, 0.80, 0.085, 0.065, 0.055)],
           "beschaedigt": [(-0.08, 0.53, 0.29, 0.25, 0.125), (0.28, 0.17, 0.13, 0.11, 0.085)]}
MATTE_X = (-0.31, -0.13, 0.05, 0.17, 0.33)      # stehende Staebe
MATTE_Y = (0.14, 0.32, 0.50, 0.68, 0.84)        # liegende Staebe (davor)


def quelle(name):
    rel = P.REL + name + ".glb"
    return P.lies(subprocess.run(["git", "-C", P.WURZEL, "show", "HEAD:" + rel], capture_output=True, check=True).stdout)


def fremd_material(j, name, spender):
    """Material samt Bildern aus einem anderen Spielblock uebernehmen (Verweis, keine neue Datei)."""
    js, _ = quelle(spender); m = next(x for x in js["materials"] if x["name"] == name); m = json.loads(json.dumps(m))

    def tex(ref):
        uri = js["images"][js["textures"][ref["index"]]["source"]]["uri"]
        q = next((i for i, im in enumerate(j["images"]) if im["uri"] == uri), None)
        if q is None: j["images"].append({"uri": uri}); q = len(j["images"]) - 1
        j["textures"].append({"source": q, "sampler": 0}); ref["index"] = len(j["textures"]) - 1

    pbr = m.get("pbrMetallicRoughness", {})
    for d, k in ((pbr, "baseColorTexture"), (pbr, "metallicRoughnessTexture"), (m, "normalTexture"), (m, "occlusionTexture")):
        if k in d: tex(d[k])
    j["materials"].append(m); return len(j["materials"]) - 1


def stab(netz, mat, pts, r=0.0085):
    """Gerippter Stab entlang der Punktfolge: Kern plus Rippenringe alle 24 mm."""
    weg = 0.016
    for a, b in zip(pts, pts[1:]):
        a, b = np.array(a, float), np.array(b, float); L = float(np.linalg.norm(b - a))
        if L < 1e-4: continue
        d = (b - a) / L
        netz.tube(mat, a, b, r, segs=5, caps=False, col=False)
        while weg < L:
            netz.tube(mat, a + d * (weg - 0.003), a + d * (weg + 0.003), r * 1.3, segs=4, caps=False, col=False); weg += 0.038
        weg -= L


def bewehrung(zust, liste):
    """Stabstuecke nur dort, wo ein Ausbruch sie freilegen kann."""
    netz = glbbau.Mesh(); rost = type("Rost", (), {"uv": 2.0})(); r = M.rng_("p56stab", zust)
    nah = lambda x, y, f: any(((x - cx) / (rx * f)) ** 2 + ((y - cy) / (ry * f)) ** 2 < 1.0 for cx, cy, rx, ry, _ in liste)
    reissen = liste[0] if zust == "beschaedigt" else None
    for quer, lagen, z in ((False, MATTE_X, ZV), (True, MATTE_Y, ZV + 0.017)):
        for k, fest in enumerate(lagen):
            laufend = []
            for u in np.linspace(-0.47, 0.47, 39) if quer else np.linspace(0.03, 0.97, 39):
                x, y = (float(u), fest) if quer else (fest, float(u))
                if nah(x, y, 1.3):
                    wob = 0.003 * math.sin(u * 17 + k)
                    laufend.append((x + (0 if quer else wob), y + (wob if quer else 0), z))
                elif laufend:
                    stab(netz, rost, laufend); laufend = []
            if laufend: stab(netz, rost, laufend)
    if reissen:                                    # ein stehender Stab ist gerissen: zwei Enden, aus der Ebene gebogen
        cx, cy, rx, ry, _ = reissen; e = netz.prims.get(rost)
        x = min(MATTE_X, key=lambda v: abs(v - cx - 0.04))
        P_ = np.array(e["P"]); I = np.array(e["I"]).reshape(-1, 3); c = P_[I].mean(1)
        weg = (np.abs(c[:, 0] - x) < 0.015) & (np.abs(c[:, 2] - ZV) < 0.013) & (np.abs(c[:, 1] - cy) < 0.075)
        e["I"] = I[~weg].ravel().tolist()
        stab(netz, rost, [(x, cy - 0.076, ZV), (x + 0.008, cy - 0.045, ZV + 0.02), (x + 0.028, cy - 0.016, ZV + 0.036)])
        stab(netz, rost, [(x, cy + 0.076, ZV), (x - 0.006, cy + 0.052, ZV + 0.008), (x - 0.022, cy + 0.030, ZV + 0.015)])
    return netz.prims[rost]


def rostfahne(ordner):
    """Rostfahne als Maske (keine Blend-Auflage): mehrere Laeufer, Kern deckend und dunkelbraun, Raender koernig, hellbrauner Saum, unten Tropfennase."""
    w, h = 96, 512; r = M.rng_("p56fahne2")
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); t = yy / h
    welle = lambda zeilen: np.asarray(Image.fromarray((r.random((zeilen, 1)) * 255).astype(np.uint8)).resize((1, h), Image.BICUBIC), np.float32) / 255 - 0.5
    kern = np.zeros((h, w), np.float32); saum = np.zeros((h, w), np.float32)
    for mitte, breit, lang, stark in ((0.46, 0.15, 1.0, 1.0), (0.23, 0.07, 0.68, 0.9), (0.72, 0.09, 0.82, 0.95), (0.84, 0.045, 0.45, 0.8), (0.60, 0.05, 0.93, 0.85)):
        u = np.clip(t / lang, 0, 1)
        m = (mitte + 0.10 * welle(9) * u) * w
        b = breit * w * (1.0 - 0.55 * u) * (1.0 + 0.5 * welle(26)) + 1.0
        b = b * (1.0 + 0.35 * np.exp(-((u - 0.95) / 0.035) ** 2))                  # Tropfennase am Ende
        d = np.abs(xx - m) / b
        ende = np.clip((1.0 - t / lang) / 0.04, 0, 1)
        kern = np.maximum(kern, np.clip(1.5 - d * 1.5, 0, 1) * ende * stark)
        saum = np.maximum(saum, np.clip(1.9 - d, 0, 1) * ende * stark * 0.6)
    anlauf = np.clip(1 - t / 0.10, 0, 1)                                                              # Ansatz unter der Abbruchkante
    saum = np.maximum(saum, anlauf * np.clip(1.5 - np.abs(xx / w - 0.48) * 4.2, 0, 1))
    korn = np.asarray(Image.fromarray((r.random((128, 24)) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32) / 255
    a = np.clip(np.maximum(kern * 1.15, saum * (0.45 + 1.1 * korn)) * (1 - 0.25 * t ** 3), 0, 1)
    dunkel, hell = np.array((74, 45, 29), np.float32), np.array((116, 84, 60), np.float32)
    mi = np.clip(kern * 1.2 - 0.6 * (korn - 0.5), 0, 1)[..., None]
    farbe = (hell + (dunkel - hell) * mi) * (0.85 + 0.3 * korn)[..., None] * (1 + 0.35 * welle(17))[:, :, None]
    rgba = np.dstack([farbe, ((a > 0.30 + 0.45 * r.random((h, w))) | (a > 0.72)) * 255]).clip(0, 255).astype(np.uint8)
    os.makedirs(os.path.join(ordner, "tex"), exist_ok=True)
    Image.fromarray(rgba, "RGBA").save(os.path.join(ordner, "tex", "p56_rostfahne.png"), optimize=True)


def randhoehe(ring, x):
    """Unterkante eines Ausbruchs an der Stelle x (None, wenn x ihn nicht trifft)."""
    ys = [a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0]) for a, b in zip(ring, ring[1:] + ring[:1]) if (a[0] - x) * (b[0] - x) <= 0 and abs(b[0] - a[0]) > 1e-9]
    return min(ys) if ys else None


def umriss(cx, cy, rx, ry, saat, n=24):
    """Eigener gezackter Rand (gegen den Uhrzeigersinn): grosse Ausbrueche bleiben rund genug, dass die Matte darin lesbar ist."""
    r = M.rng_("p56rand", saat, cx, cy); pts = []; f = 1.0
    for k in range(n):
        w = math.tau * (k + 0.5 + float(r.uniform(-0.3, 0.3))) / n
        f = float(np.clip(0.5 * f + 0.5 * r.uniform(0.7, 1.22), 0.78, 1.14))
        pts.append((float(np.clip(cx + rx * math.cos(w) * f, -0.47, 0.47)), float(np.clip(cy + ry * math.sin(w) * f, 0.025, 0.975)), 0.5))
    return pts


def front_netz(liste, zust):
    """Wie p49.netz_beschaedigt: ebene Flaeche mit Loechern, je Loch Rand -> Schulter -> Sohle -> Mitte; steiler Rand, ebene Sohle."""
    eck = [(-0.5, 0.0, 0.5), (0.5, 0.0, 0.5), (0.5, 1.0, 0.5), (-0.5, 1.0, 0.5)]
    tris = []; loecher = []; sohlen = []; weich = {}
    for i, (cx, cy, rx, ry, tief) in enumerate(liste):
        ring = umriss(cx, cy, rx, ry, "%s%d" % (zust, i))
        t, innen, c = P.mulde(ring, (cx, cy, tief), np.full((M.N, M.N), tief, np.float32), "zackig")
        tris += t; loecher.append(ring[::-1]); sohlen.append((innen, c)); weich.update(P.weiche_normalen(t, ring))
    tris += [(t, False) for t in P.ohren(eck, loecher)]
    return tris, eck, sohlen, weich


def baue(zust, aus):
    name = NAME + "_" + zust
    j, netze = quelle(NAME)
    vis = next(n for n in j["nodes"] if "mesh" in n and "-col" not in n["name"])["mesh"]
    prims = netze[vis]; mname = lambda p: j["materials"][p["mat"]]["name"]
    vorher = sum(len(p["idx"]) // 3 for p in prims)
    front = next(p for p in prims if mname(p).endswith(".seite_pz")); kern = next(p for p in prims if mname(p).endswith(".seite_bruch"))
    oben = next(p for p in prims if mname(p).endswith(".seite_py"))
    T = P.ecken_von(front); uv_vorn = P.uv_abbildung(front, np.abs(T[..., 2] - 0.5).max(1) < 1e-4, (0, 1))
    T = P.ecken_von(kern); uv_l = P.uv_abbildung(kern, (np.abs(T[..., 0] + 0.5).max(1) < 1e-4) & (T[..., 2].min(1) > 0.329), (2, 1))
    T = P.ecken_von(oben); uv_o = P.uv_abbildung(oben, np.abs(T[..., 1] - 1.0).max(1) < 1e-4, (0, 2))
    for p in prims: P.behalten(p, P.ecken_von(p)[..., 2].max(1) < TIEF + 0.0005)
    kante = {"l": (kern["mat"], uv_l), "r": (kern["mat"], uv_l), "u": (kern["mat"], lambda p: uv_l((p[0], p[0], p[2]))), "o": (oben["mat"], uv_o)}

    liste = SCHADEN[zust]
    D = np.zeros((M.N, M.N), np.float32)
    X, Y = M.X, M.Y
    for cx, cy, rx, ry, t in liste: D = np.maximum(D, (np.hypot((X - cx) / (rx * 1.1), (Y - cy) / (ry * 1.1)) < 1) * t)
    tris, rand, sohlen, weich = front_netz(liste, zust)
    S = P.Sammler(True)
    bruch = P.material(j, "ls_bruch_beton", (0.76, 0.73, 0.69))
    for pts, ist_bruch in tris:
        if ist_bruch:
            nn = [weich.get(P.schluessel(p)) for p in pts]
            S.tri(bruch, pts, [((p[0] + 0.7 * p[2]) * P.BRUCH_UV, (-p[1] + 0.7 * p[2]) * P.BRUCH_UV) for p in pts], (0, 0, 1), None if any(n is None for n in nn) else nn)
        else: S.tri(front["mat"], pts, [uv_vorn(p) for p in pts], (0, 0, 1))
    for a, b in zip(rand, rand[1:] + rand[:1]):
        if abs(a[1]) < 1e-6 and abs(b[1]) < 1e-6: s, h = "u", (0, -1, 0)
        elif abs(a[1] - 1) < 1e-6 and abs(b[1] - 1) < 1e-6: s, h = "o", (0, 1, 0)
        elif a[0] < 0: s, h = "l", (-1, 0, 0)
        else: s, h = "r", (1, 0, 0)
        mat, uv = kante[s]; qa, qb = (a[0], a[1], TIEF), (b[0], b[1], TIEF)
        S.tri(mat, (a, b, qb), (uv(a), uv(b), uv(qb)), h); S.tri(mat, (a, qb, qa), (uv(a), uv(qb), uv(qa)), h)

    r = M.rng_("p56", zust)
    kmat = P.material(j, "ls_bruch_korn", (1.0, 0.93, 0.82)); dmat = P.material(j, "ls_bruch_korn_dunkel", (0.45, 0.40, 0.35))
    for k, (innen, c) in enumerate(sohlen):
        for i in range(9 if k == 0 else 4):
            q = innen[int(r.integers(0, len(innen)))]; f = float(r.uniform(0.15, 0.95))
            P.korn(S, kmat if r.uniform() < 0.55 else dmat, [c[m] + (q[m] - c[m]) * f for m in range(3)], float(r.uniform(0.008, 0.016)), r)

    rmat = fremd_material(j, "ls_rost_bewehrung", "ls_block_wandset_beton_voll_1x1_beschaedigt")
    e = bewehrung(zust, liste)
    for t in np.array(e["I"]).reshape(-1, 3):
        S.tri(rmat, [e["P"][v] for v in t], [e["T"][v] for v in t], None, [np.asarray(e["N"][v], float) for v in t])

    # Haarrisse vom Ausbruchrand weg, auf der heilen Flaeche
    riss = fremd_material(j, "ls_riss", "ls_block_wandset_beton_voll_1x1_beschaedigt")
    for i, (cx, cy, rx, ry, _) in enumerate(liste):
        for winkel in ((1.62, 4.75) if zust == "verwittert" and i == 0 else (0.7, 2.6, 4.1, 5.5) if i == 0 else (0.4, 3.6)):
            p = np.array((cx + rx * 0.9 * math.cos(winkel), cy + ry * 0.9 * math.sin(winkel))); w = winkel; breite = 0.0042
            for _s in range(int(r.integers(4, 8))):
                w += float(r.normal(0, 0.4)); q = p + 0.033 * np.array((math.cos(w), math.sin(w)))
                if abs(q[0]) > 0.48 or not 0.02 < q[1] < 0.98: break
                n = np.array((-math.sin(w), math.cos(w)))
                if M.wert(D, *p) < 0.001 and M.wert(D, *q) < 0.001:
                    a, b, c, d = (p - n * breite / 2, q - n * breite * 0.4, q + n * breite * 0.4, p + n * breite / 2)
                    ecken = [(float(v[0]), float(v[1]), 0.5006) for v in (a, b, c, d)]
                    S.tri(riss, ecken[:3], [(0, 0), (1, 0), (1, 1)], (0, 0, 1)); S.tri(riss, (ecken[0], ecken[2], ecken[3]), [(0, 0), (1, 1), (0, 1)], (0, 0, 1))
                p = q; breite *= 0.84

    # Rostfahnen unter den Ausbruechen
    j["images"].append({"uri": "@tex/p56_rostfahne.png"}); j["textures"].append({"source": len(j["images"]) - 1, "sampler": 0})
    f = json.loads(json.dumps(j["materials"][rmat])); f.update(name="ls_rost_fahne", alphaMode="MASK", alphaCutoff=0.5)      # Normal/ORM vom Stab
    f["pbrMetallicRoughness"].update(baseColorTexture={"index": len(j["textures"]) - 1}, metallicFactor=0.0)
    j["materials"].append(f)
    fm = len(j["materials"]) - 1
    # je Fahne: Ausbruch, x (unter einem stehenden Stab), Laenge 0,20..0,40 m, Breite; die Oberkante folgt spaltenweise dem gezackten Bruchrand
    for i, x, lang, br in ([(0, 0.17, 0.28, 0.11), (1, -0.25, 0.35, 0.10)] if zust == "verwittert" else [(0, -0.31, 0.25, 0.09), (0, -0.13, 0.31, 0.14), (0, 0.05, 0.22, 0.10)]):
        cx, cy, rx, ry, _ = liste[i]; ring = umriss(cx, cy, rx, ry, "%s%d" % (zust, i))
        xs = [x - br / 2 + br * k / 8 for k in range(9)]
        rand = [randhoehe(ring, v) for v in xs]
        tief_y = min(v for v in rand if v is not None)
        rand = [tief_y + 0.03 if v is None else min(v, tief_y + 0.05) for v in rand]      # am Seitenrand nicht hochziehen
        unten = [max(v - lang, 0.004) for v in rand]
        for k in range(8):
            ecken = [(xs[k], unten[k], 0.5008), (xs[k + 1], unten[k + 1], 0.5008), (xs[k + 1], rand[k + 1], 0.5008), (xs[k], rand[k], 0.5008)]
            uv = [(k / 8, (rand[k] - unten[k]) / lang), ((k + 1) / 8, (rand[k + 1] - unten[k + 1]) / lang), ((k + 1) / 8, 0), (k / 8, 0)]
            for a, b, c in ((0, 1, 2), (0, 2, 3)): S.tri(fm, (ecken[a], ecken[b], ecken[c]), [uv[a], uv[b], uv[c]], (0, 0, 1))
        print("  Rostfahne x %.2f: %.0f cm" % (x, max(a - b for a, b in zip(rand, unten)) * 100))

    S.anhaengen(prims)
    netze[vis] = [p for p in prims if len(p["idx"])]
    for im in j["images"]:                      # Verweise vom Muster-Ordner aus
        ziel = os.path.join(aus, im["uri"][1:]) if im["uri"].startswith("@") else os.path.join(P.WURZEL, P.REL, im["uri"])
        im["uri"] = os.path.relpath(ziel, aus).replace("\\", "/")
    j.setdefault("extras", {}).update(muster="p56", textur_quelle="Spielbestand (Wandset-Atlas, Bruchscan cc0, concrete_wall_007 cc0), Rostfahne eigene")
    for nd in j["nodes"]:
        if nd["name"].startswith(NAME): nd["name"] = nd["name"].replace(NAME, name)
    P.schreibe(os.path.join(aus, name + ".glb"), j, netze)
    nachher = sum(len(p["idx"]) // 3 for p in netze[vis])
    print(name, vorher, "->", nachher, "Dreiecke,", len(netze[vis]), "Flaechen")
    assert nachher <= 8000


if __name__ == "__main__":
    os.makedirs(sys.argv[1], exist_ok=True)
    rostfahne(sys.argv[1])
    for zust in ("verwittert", "beschaedigt"): baue(zust, sys.argv[1])
