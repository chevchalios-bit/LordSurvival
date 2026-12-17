"""Platzhalter-Aussehen je Zombie-Art (Lord 17.12.), Schritt 2 von 2: Teile-Maske je Körper.

Liest <Arbeitsordner>/<körper>_netz.bin (aus aussehen_export.gd), teilt das Netz in zusammenhängende Teile
(Ruhehaltung, gleiche Lage = verbunden) und ordnet jedes Teil einer Klasse zu: Haut, Haare, Kleidung, Schuhe, Augen, Kleinteil.
Die Klasse wird in UV-Raum gerastert (512², 3 Pixel Rand) und als <körper>_teile.png (Graustufe, Wert = Klasse × 30) geschrieben.
Der Shader (zombie_vat.gdshader) färbt damit Kleidung je Art um, ohne neue Kleidungstexturen (Platzhalter, kein AAA).
Aufruf: python3 -I tools/zombies/aussehen_masken.py <Arbeitsordner> game/assets/zombies [--bild <ordner>]
"""
import struct, sys, os
import numpy as np
from PIL import Image, ImageDraw

HAUT, HAAR, KLEID, SCHUH, AUGE, KLEIN, UNTEN = 1, 2, 3, 4, 5, 6, 7   # KLEID = Oberteil, UNTEN = Hose/Rock
STUFE = 30          # PNG-Wert = Klasse × 30 (zombie_vat.gdshader teilt durch 30)
HUEFTE = 0.55       # Grenze Ober-/Unterteil in Körperhöhen (gebeugte Ruhehaltung; Hosenbund 0,57–0,59 H, Jacke ab 0,49 H)
FARBE = {0: (0, 0, 0), HAUT: (120, 200, 120), HAAR: (140, 90, 40), KLEID: (60, 90, 200), SCHUH: (90, 90, 90), AUGE: (255, 255, 255), KLEIN: (220, 60, 200), UNTEN: (200, 160, 60)}
N = 512

# Ausnahmen nach Augenschein (Spielbild + Atlas): Teil-Kennung = (ymin, ymax) auf 2 Stellen gerundet
AUSNAHMEN = {
    "zw_frau_alt": {(0.79, 1.12): HAUT},      # bauchfreies Oberteil: Bauch ist Haut
    "zw_frau_mittel": {(0.17, 0.74): HAUT},   # kurze Hose: Beine sind Haut
}


def lies(p):
    b = open(p, "rb").read()
    nv, ni = struct.unpack_from("<II", b, 0)
    v = np.frombuffer(b, "<f4", nv * 5, 8).reshape(nv, 5).astype(np.float64)
    idx = np.frombuffer(b, "<u4", ni, 8 + nv * 20).reshape(-1, 3).astype(np.int64)
    return v[:, :3], v[:, 3:5], idx


def teile(pos, idx):
    n = len(pos)
    par = np.arange(n)

    def f(i):
        r = i
        while par[r] != r:
            r = par[r]
        while par[i] != r:
            par[i], i = r, par[i]
        return r

    def u(a, b):
        a, b = f(a), f(b)
        if a != b:
            par[a] = b
    key = {}
    q = np.round(pos * 2000).astype(np.int64)
    for i in range(n):
        k = (q[i, 0], q[i, 1], q[i, 2])
        if k in key:
            u(i, key[k])
        else:
            key[k] = i
    for a, b, c in idx:
        u(a, b); u(a, c)
    return np.array([f(i) for i in range(n)])


def ordne(name, pos, uv, alb, comp):
    H = pos[:, 1].max()
    klasse = {}
    ids = np.unique(comp)
    info = {}
    for c in ids:
        m = comp == c
        p = pos[m]
        px = alb[np.clip((uv[m, 1] * alb.shape[0]).astype(int), 0, alb.shape[0] - 1), np.clip((uv[m, 0] * alb.shape[1]).astype(int), 0, alb.shape[1] - 1)]
        info[c] = dict(n=int(m.sum()), ymin=p[:, 1].min(), ymax=p[:, 1].max(), ymean=p[:, 1].mean(), xmin=p[:, 0].min(), xmax=p[:, 0].max(),
                       axmin=np.abs(p[:, 0]).min(), zmin=p[:, 2].min(), zmax=p[:, 2].max(), L=px.mean() / 255.0)
    # Kopf: Teil bis zum Scheitel (über 0,9 H) mit tiefster Unterkante (Gesicht + Hals); Kragen und Zopf reichen nicht bis oben
    kopf = [c for c in ids if info[c]["ymean"] > 0.75 * H and info[c]["ymax"] > 0.9 * H and info[c]["n"] > 800]
    kopf_haut = min(kopf, key=lambda c: (round(info[c]["ymin"], 2), -info[c]["n"])) if kopf else None
    for c in ids:
        i = info[c]
        if c == kopf_haut:
            k = HAUT
        elif i["ymax"] < 0.075 * H + 0.005:
            k = SCHUH
        elif i["ymax"] < 0.14 * H and i["n"] < 200:
            k = KLEIN if i["L"] > 0.5 else HAUT   # Knöchel; helle Socken bleiben wie gemalt
        elif i["ymean"] > 0.8 * H and i["n"] <= 60:
            k = AUGE if (i["L"] > 0.45 and i["zmax"] > 0.08) else (HAAR if i["zmax"] < 0.05 or i["ymean"] > 0.955 * H else KLEIN)
        elif i["ymean"] > 0.8 * H and i["ymax"] > 0.9 * H:
            k = HAAR
        elif i["axmin"] > 0.11 and (i["xmax"] > 0.4 or i["xmin"] < -0.4):
            k = HAUT                       # Arme/Hände
        else:
            k = KLEID
        aus = AUSNAHMEN.get(name, {}).get((round(i["ymin"], 2), round(i["ymax"], 2)))
        klasse[c] = aus or k
    return klasse, info, H


def raster(uv, idx, kv):
    img = Image.new("L", (N, N), 0)
    d = ImageDraw.Draw(img)
    for a, b, c in idx:
        k = kv[a]
        d.polygon([(uv[a, 0] * N, uv[a, 1] * N), (uv[b, 0] * N, uv[b, 1] * N), (uv[c, 0] * N, uv[c, 1] * N)], fill=int(k * STUFE))
    m = np.asarray(img).copy()
    # 3 Pixel Rand nach außen (Mip/Filter-Sicherheit)
    for _ in range(3):
        z = m == 0
        s = m.copy()
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            sh = np.roll(np.roll(m, dy, 0), dx, 1)
            s = np.where(z & (s == 0) & (sh > 0), sh, s)
        m = s
    return m


def vorschau(pos, idx, kv, path):
    W, Hh = 400, 800
    img = Image.new("RGB", (W * 2, Hh), (40, 40, 48))
    d = ImageDraw.Draw(img)
    for side, sgn in ((0, 1), (1, -1)):
        z = pos[idx, 2].mean(1) * sgn
        for t in np.argsort(z):
            a, b, c = idx[t]
            pts = [(side * W + W / 2 + sgn * pos[j, 0] * 380, Hh - 20 - pos[j, 1] * 420) for j in (a, b, c)]
            d.polygon(pts, fill=FARBE[int(kv[a])])
    img.save(path)


def main():
    src, dst = sys.argv[1], sys.argv[2]
    bild = sys.argv[sys.argv.index("--bild") + 1] if "--bild" in sys.argv else None
    for f in sorted(os.listdir(src)):
        if not f.endswith("_netz.bin"):
            continue
        name = f[:-9]
        pos, uv, idx = lies(os.path.join(src, f))
        alb = np.asarray(Image.open(os.path.join(src, name + "_albedo.png")).convert("L")).astype(np.float64)
        comp = teile(pos, idx)
        klasse, info, H = ordne(name, pos, uv, alb, comp)
        kv = np.array([klasse[c] for c in comp])
        # Kleidung in Ober- und Unterteil: ganze Teile nach ihrer Mitte, durchgehende (Latzhose, Overall) je Ecke nach Höhe
        for c in np.unique(comp):
            if klasse[c] != KLEID:
                continue
            m = comp == c
            i = info[c]
            if i["ymax"] - i["ymin"] > 0.6 * H:
                kv[m] = np.where(pos[m, 1] < HUEFTE * H, UNTEN, KLEID)
            elif i["ymean"] < HUEFTE * H:
                kv[m] = UNTEN
        m = raster(uv, idx, kv)
        Image.fromarray(m.astype(np.uint8), "L").save(os.path.join(dst, name + "_teile.png"))
        zahl = {k: int((kv == k).sum()) for k in range(1, 8)}
        print(name, "H=%.2f" % H, "Teile", len(info), "Ecken je Klasse", zahl)
        if bild:
            os.makedirs(bild, exist_ok=True)
            vorschau(pos, idx, kv, os.path.join(bild, name + "_klassen.png"))


if __name__ == "__main__":
    main()
