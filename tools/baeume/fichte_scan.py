"""Fichten (Picea abies) aus Megascans-Zweigscans „Norway Spruce“ (Fab, Standardlizenz, kostenlos), Master v19 Kap. 04a/13d,
Endgrafik Stufe 5b.

Quelle: drei Megascans-Atlanten (qgpu22 große Zweige mit Seitentrieben, qgpvu2 einzelne Triebe, qgpuO2 große Zweige),
je 4096² mit BaseColor, Opacity, Normal (OpenGL), Roughness. Es gibt kein Baummodell; der Baum wird hier gebaut:

Modus „atlas“: Laubatlas 4096² aus vier Zellen (je 2048² = 1 m × 1 m):
  0 Zweigfächer unten/mitte (Draufsicht, Achse senkrecht, Basis unten), aus vielen Scan-Trieben in echter Größe gelegt,
  1 Hängetriebe („Kammfichte“, Seitenansicht: Ast oben, Triebe hängen nach unten),
  2 Zweigfächer oben (kürzer, dichter, Seitentriebe steiler),
  3 die sechs großen Scan-Zweige qgpu22 einzeln (Wipfel und Astspitzen).
  Obere Lagen werfen weiche Schatten auf untere (Tiefe). Normalen werden mit dem Trieb mitgedreht.
  Ausgabe fichte_laub_albedo.webp (RGBA), _normal.webp, _smra.webp (R Spec 0,5, G Metall 0, B Rauheit, A AO) + Zellen-json.

Modus „bauen“: je Baum Stamm (Kegelstumpf mit Wurzelanlauf, Rinde fichte_rinde_*) + Hauptäste in Quirlen mit
Holzachse, Fächerkarten entlang des Asts und Hängetrieb-Karten darunter; glb wie nadel_umwandeln.py (Fläche 0 rinde,
Fläche 1 laub, COLOR_0.rgb = gebackene Kronen-Verschattung, COLOR_0.a = Reichweite für den Wind).

Aufruf: python3 -I fichte_scan.py atlas <megascans-ordner> <ausgabeordner>
        python3 -I fichte_scan.py bauen <ausgabeordner> <name> <hoehe_m> <saat> [form]
"""
import glob, json, math, os, struct, sys
import numpy as np
from PIL import Image, ImageFilter

PX_M = 10240.0      # Scan: 4096 px auf 0,4 m
ZELLE = 2048        # Zelle im Atlas = 1 m × 1 m
SKALA = PX_M / ZELLE


# ---------------------------------------------------------------- Atlas ----------------------------------------------
class Trieb:
    """Ein freigestellter Scan-Trieb: Farbe, Deckung, Normale (xy, Bild-y oben), Rauheit; Basis unten Mitte."""
    def __init__(self, rgb, a, n, r):
        self.rgb, self.a, self.n, self.r = rgb, a, n, r

    @property
    def laenge_m(self):
        return self.a.shape[0] / ZELLE


def triebe_laden(ordner):
    from scipy import ndimage
    alle = {}
    for k in ("qgpu22", "qgpvu2", "qgpuO2"):
        f = lambda art: Image.open(glob.glob(os.path.join(ordner, "**", f"*{k}_4K_{art}.jpg"), recursive=True)[0])
        w = int(4096 / SKALA)
        rgb = np.asarray(f("BaseColor").convert("RGB").resize((w, w), Image.LANCZOS), np.float32) / 255
        a = np.asarray(f("Opacity").convert("L").resize((w, w), Image.LANCZOS), np.float32) / 255
        n = np.asarray(f("Normal").convert("RGB").resize((w, w), Image.LANCZOS), np.float32) / 255 * 2 - 1
        r = np.asarray(f("Roughness").convert("L").resize((w, w), Image.LANCZOS), np.float32) / 255
        lab, cnt = ndimage.label(ndimage.binary_closing(a > 0.15, iterations=2))
        liste = []
        for i, s in enumerate(ndimage.find_objects(lab)):
            h, b = s[0].stop - s[0].start, s[1].stop - s[1].start
            if h * b < 400 or b > h * 1.2: continue          # Krümel und quer liegende Triebe weg
            ys = slice(max(0, s[0].start - 2), min(w, s[0].stop + 2)); xs = slice(max(0, s[1].start - 2), min(w, s[1].stop + 2))
            m = (lab[ys, xs] == i + 1) | (lab[ys, xs] == 0)
            liste.append(Trieb(rgb[ys, xs], a[ys, xs] * m, n[ys, xs, :2] * np.array([1, 1], np.float32), r[ys, xs]))
        alle[k] = liste
    return alle


class Leinwand:
    def __init__(self, g=ZELLE):
        self.g = g
        self.rgb = np.zeros((g, g, 3), np.float32); self.a = np.zeros((g, g), np.float32)
        self.n = np.zeros((g, g, 2), np.float32); self.r = np.ones((g, g), np.float32) * 0.8
        self.ao = np.ones((g, g), np.float32)

    def legen(self, t, basis, winkel, mass=1.0, spiegeln=False, schatten=0.35, ton=1.0):
        """Trieb t mit Basis (unten Mitte) an basis=(x, y) Pixel legen, winkel rad gegen den Uhrzeigersinn (0 = Spitze oben)."""
        rgb, a, n, r = t.rgb, t.a, t.n.copy(), t.r
        if spiegeln:
            rgb, a, n, r = rgb[:, ::-1], a[:, ::-1], n[:, ::-1], r[:, ::-1]; n[..., 0] *= -1
        h, w = a.shape
        if mass != 1.0:
            h2, w2 = max(4, int(h * mass)), max(4, int(w * mass))
            z = lambda x: np.asarray(Image.fromarray(x.astype(np.float32)).resize((w2, h2), Image.BILINEAR))
            rgb = np.stack([z(rgb[..., c]) for c in range(3)], -1); a = z(a); n = np.stack([z(n[..., 0]), z(n[..., 1])], -1); r = z(r)
            h, w = h2, w2
        # Drehen um die Basis: auf Quadrat mit Basis in der Mitte legen, drehen, einsetzen
        d = int(math.ceil(math.hypot(h, w / 2))) + 2
        def pad(x):
            out = np.zeros((2 * d, 2 * d) + x.shape[2:], np.float32)
            out[d - h:d, d - w // 2:d - w // 2 + w] = x
            return out
        grad = math.degrees(winkel)
        rot = lambda x: np.asarray(Image.fromarray(x).rotate(grad, Image.BILINEAR))
        A = rot(pad(a))
        if A.max() <= 0.01: return
        RGB = np.stack([rot(pad(rgb[..., c] * a)) for c in range(3)], -1)           # vormultipliziert drehen
        NX, NY = rot(pad(n[..., 0] * a)), rot(pad(n[..., 1] * a))
        c, s = math.cos(winkel), math.sin(winkel)
        N = np.stack([NX * c - NY * s, NX * s + NY * c], -1) / np.maximum(A[..., None], 1e-3)
        R = rot(pad(r * a)) / np.maximum(A, 1e-3)
        x0, y0 = int(basis[0]) - d, int(basis[1]) - d
        # Ausschnitt auf die Leinwand begrenzen
        sx0, sy0 = max(0, -x0), max(0, -y0); sx1, sy1 = min(2 * d, self.g - x0), min(2 * d, self.g - y0)
        if sx1 <= sx0 or sy1 <= sy0: return
        A, RGB, N, R = A[sy0:sy1, sx0:sx1], RGB[sy0:sy1, sx0:sx1], N[sy0:sy1, sx0:sx1], R[sy0:sy1, sx0:sx1]
        ys, xs = slice(y0 + sy0, y0 + sy1), slice(x0 + sx0, x0 + sx1)
        # Weicher Schatten der neuen Lage auf das, was schon liegt (leicht versetzt, unscharf)
        if schatten > 0:
            sch = np.asarray(Image.fromarray((A * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6)), np.float32) / 255
            sch = np.roll(np.roll(sch, 5, 0), 3, 1)
            self.ao[ys, xs] *= 1 - schatten * sch
        RGB = RGB / np.maximum(A[..., None], 1e-3)
        RGB = np.clip(RGB, 0, 1) * ton
        al = A[..., None]
        self.rgb[ys, xs] = RGB * al + self.rgb[ys, xs] * (1 - al)
        self.n[ys, xs] = N * al + self.n[ys, xs] * (1 - al)
        self.r[ys, xs] = R * A + self.r[ys, xs] * (1 - A)
        self.ao[ys, xs] = 1.0 * A + self.ao[ys, xs] * (1 - A)
        self.a[ys, xs] = A + self.a[ys, xs] * (1 - A)


def faecher(triebe, rng, laenge_m, breite, steil, seed_dichte, oben=False):
    """Draufsicht eines Fichtenzweigs: Achse von unten Mitte nach oben, Seitentriebe abwechselnd, nach außen kürzer."""
    lw = Leinwand()
    mitte = ZELLE / 2
    gross = triebe["qgpu22"] + triebe["qgpuO2"]
    duenn = [t for t in triebe["qgpvu2"] if t.a.shape[0] > t.a.shape[1] * 2.5]
    L = laenge_m * ZELLE
    # Seitentriebe von der Basis zur Spitze, untere Lagen zuerst (werden überdeckt)
    pos = np.sort(np.r_[np.linspace(0.03, 0.9, seed_dichte), rng.uniform(0.05, 0.85, seed_dichte // 2)])
    for k, p in enumerate(pos):
        y = ZELLE - 6 - p * L
        for seite in (-1, 1):
            if rng.random() < 0.12: continue
            t = gross[rng.integers(len(gross))] if rng.random() < 0.8 else duenn[rng.integers(len(duenn))]
            ziel = (1 - p) ** 0.7 * breite * ZELLE * rng.uniform(0.75, 1.1)       # Seitenlänge nach außen kürzer
            mass = np.clip(ziel / t.a.shape[0], 0.6, 1.6)
            w = seite * (steil + rng.uniform(-0.15, 0.15)) * (1 - 0.35 * p)
            x = mitte + rng.uniform(-6, 6)
            lw.legen(t, (x, y), -w, mass, spiegeln=rng.random() < 0.5, schatten=0.25, ton=rng.uniform(0.9, 1.05))
    # Hauptachse aus schlanken Trieben, Stück an Stück, oben drauf
    y = ZELLE - 4.0; x = mitte
    while ZELLE - y < L * 0.98:
        t = duenn[rng.integers(len(duenn))] if not oben or rng.random() < 0.5 else gross[rng.integers(len(gross))]
        mass = rng.uniform(0.95, 1.2)
        w = rng.uniform(-0.06, 0.06)
        lw.legen(t, (x, y), w, mass, spiegeln=rng.random() < 0.5, schatten=0.4, ton=rng.uniform(0.95, 1.08))
        lt = t.a.shape[0] * mass * 0.82
        x -= math.sin(w) * lt; y -= math.cos(w) * lt
    # Spitze: ein großer Scan-Zweig als frischer Endtrieb
    t = gross[rng.integers(len(gross))]
    lw.legen(t, (x, y + 30), 0.0, np.clip(0.28 * ZELLE / t.a.shape[0], 0.7, 1.4), schatten=0.4, ton=1.08)
    return lw


def vorhang(triebe, rng):
    """Seitenansicht hängender Triebe unter einem Ast (Kammfichte): Ast an der Oberkante, Triebe hängen bis 0,9 m."""
    lw = Leinwand()
    duenn = [t for t in triebe["qgpvu2"] if t.a.shape[0] > t.a.shape[1] * 2.5]
    gross = triebe["qgpu22"] + triebe["qgpuO2"]
    for lage in range(3):
        for x in np.linspace(40, ZELLE - 40, 26 - lage * 5):
            x += rng.uniform(-30, 30)
            laenge = rng.uniform(0.35, 0.95) * ZELLE * (1 - 0.15 * lage)
            y = 8 + rng.uniform(0, 40); w = math.pi + rng.uniform(-0.18, 0.18)   # Spitze nach unten
            gelegt = 0.0
            while gelegt < laenge:
                t = duenn[rng.integers(len(duenn))] if rng.random() < 0.75 else gross[rng.integers(len(gross))]
                mass = rng.uniform(0.95, 1.25)
                lw.legen(t, (x, y), w, mass, spiegeln=rng.random() < 0.5, schatten=0.3, ton=rng.uniform(0.85, 1.05) * (0.9 + 0.05 * lage))
                lt = t.a.shape[0] * mass * 0.8
                x -= math.sin(w) * lt; y -= math.cos(w) * lt; gelegt += lt
                w += rng.uniform(-0.1, 0.1)
    return lw


def einzeln(triebe):
    """Die sechs großen Scan-Zweige qgpu22 in natürlicher Größe, 3 × 2 Raster."""
    lw = Leinwand()
    gross = triebe["qgpu22"]
    for i, t in enumerate(gross[:6]):
        cx = (i % 3 + 0.5) * ZELLE / 3; by = (i // 3 + 1) * ZELLE / 2 - 8
        mass = min((ZELLE / 2 - 20) / t.a.shape[0], (ZELLE / 3 - 20) / t.a.shape[1])
        lw.legen(t, (cx, by), 0.0, mass, schatten=0.0)
    return lw


def ausdehnen(rgb, mask, schritte=40):
    """Farbe in leere Pixel ziehen (keine dunklen Säume in Mips); halbe Auflösung für Tempo, dann zurück."""
    from scipy import ndimage
    idx = ndimage.distance_transform_edt(~mask, return_distances=False, return_indices=True)
    return rgb[idx[0], idx[1]]


def atlas(quelle, aus):
    os.makedirs(aus, exist_ok=True)
    rng = np.random.default_rng(7)
    tr = triebe_laden(quelle)
    print("Triebe:", {k: len(v) for k, v in tr.items()})
    zellen = [faecher(tr, rng, 0.98, 0.4, 0.95, 26), vorhang(tr, rng), faecher(tr, rng, 0.9, 0.3, 0.7, 22, oben=True), einzeln(tr)]
    G = 2 * ZELLE
    rgb = np.zeros((G, G, 3), np.float32); a = np.zeros((G, G), np.float32); n = np.zeros((G, G, 2), np.float32)
    r = np.zeros((G, G), np.float32); ao = np.zeros((G, G), np.float32)
    for i, z in enumerate(zellen):
        ys, xs = slice((i // 2) * ZELLE, (i // 2 + 1) * ZELLE), slice((i % 2) * ZELLE, (i % 2 + 1) * ZELLE)
        rgb[ys, xs], a[ys, xs], n[ys, xs], r[ys, xs], ao[ys, xs] = z.rgb, z.a, z.n, z.r, z.ao
    maske = a > 0.5
    rgb = ausdehnen(rgb * ao[..., None] ** 0.3, maske)          # Lagenschatten etwas in die Farbe, Rest in AO
    nz = np.sqrt(np.clip(1 - (n ** 2).sum(-1), 0, 1))
    nmap = np.concatenate([n, nz[..., None]], -1)
    nmap = ausdehnen(nmap, maske)
    Image.fromarray(np.concatenate([np.clip(rgb * 255, 0, 255), np.clip(a * 255, 0, 255)[..., None]], -1).astype(np.uint8), "RGBA") \
        .resize((G // 2, G // 2), Image.LANCZOS).save(os.path.join(aus, "fichte_laub_albedo.webp"), "WEBP", quality=94, alpha_quality=100)
    # VRAM (Leistungsprüfer 17.12., +178 MB): Albedo 2k (1024 px/m), Normale und smra 1k wie bei den Birken
    halb = lambda im: im.resize((G // 4, G // 4), Image.LANCZOS)
    halb(Image.fromarray(np.clip((nmap * 0.5 + 0.5) * 255, 0, 255).astype(np.uint8), "RGB")).save(os.path.join(aus, "fichte_laub_normal.webp"), "WEBP", quality=94)
    smra = np.stack([np.full(r.shape, 128.0), np.zeros(r.shape), ausdehnen(r, maske) * 255, ausdehnen(ao ** 0.5, maske) * 255], -1)
    halb(Image.fromarray(np.clip(smra, 0, 255).astype(np.uint8), "RGBA")).save(os.path.join(aus, "fichte_laub_smra.webp"), "WEBP", lossless=True)
    Image.fromarray(np.clip(rgb * 255 * maske[..., None] + 255 * (1 - maske[..., None]) * np.array([1, 0, 1]), 0, 255).astype(np.uint8)) \
        .resize((1024, 1024)).save("/tmp/ff/atlas_vorschau.jpg", quality=88)
    print("Atlas fertig:", aus)


# ---------------------------------------------------------------- Baum -----------------------------------------------
# Zellen im Atlas (u0, v0, u1, v1); Bild-v 0 = oben. Fächer: Basis unten Mitte, Spitze oben. Vorhang: Ast oben.
Z_FAECHER, Z_VORHANG, Z_OBEN, Z_EINZELN = (0, 0, .5, .5), (.5, 0, 1, .5), (0, .5, .5, 1), (.5, .5, 1, 1)


MASS_FAECHER = 1.4   # längste Fächerkarte in m (Zelle = 1 m), R8
UNTEN = 0.72   # Tönung der Kartenrückseite (von unten gesehen), R7


class Netz:
    def __init__(self):
        self.P, self.N, self.T, self.U, self.C, self.I = [], [], [], [], [], []
        self.n = 0

    def quad_streifen(self, punkte, quer, uvs, nor, farbe, reach, beidseitig=True):
        """Streifen aus Punktpaaren (links/rechts je Stufe). punkte: (k,2,3), uvs (k,2,2), nor (k,3), farbe (k,), reach (k,)."""
        k = len(punkte)
        for front in ((1, -1) if beidseitig else (1,)):
            o = self.n
            for i in range(k):
                for e in range(2):
                    nf = nor[i] * front
                    t = quer[i] - nf * np.dot(quer[i], nf); t /= np.linalg.norm(t) + 1e-9
                    along = punkte[min(i + 1, k - 1)][0] - punkte[max(i - 1, 0)][0]
                    w = 1.0 if np.dot(np.cross(nf, t), along) > 0 else -1.0
                    self.P.append(punkte[i][e]); self.N.append(nf); self.T.append(np.r_[t, w]); self.U.append(uvs[i][e])
                    fb = farbe[i] * (1.0 if front > 0 else UNTEN)          # Unterseite der Zweige im Eigenschatten
                    self.C.append([fb, fb, fb, reach[i]])
            for i in range(k - 1):
                a, b, c, d = o + 2 * i, o + 2 * i + 1, o + 2 * i + 3, o + 2 * i + 2
                p0, p1, p2 = np.array(self.P[a]), np.array(self.P[b]), np.array(self.P[c])
                tri = [[a, b, c], [a, c, d]]
                if np.dot(np.cross(p1 - p0, p2 - p0), nor[i] * front) < 0: tri = [[x[0], x[2], x[1]] for x in tri]
                self.I += tri
            self.n += 2 * k

    def arrays(self):
        P, N, U, I = np.array(self.P, np.float64), np.array(self.N, np.float64), np.array(self.U, np.float64), np.array(self.I, np.int64)
        return dict(pos=P.astype(np.float32), nor=N.astype(np.float32), tan=tangenten(P, N, U, I),
                    uv=U.astype(np.float32), col=np.array(self.C, np.float32), idx=I.astype(np.uint32))


def tangenten(P, N, U, I):
    """Tangenten aus den uv-Ableitungen je Dreieck (glTF: Bitangente = cross(N, T) · w zeigt nach +v)."""
    t = np.zeros_like(P); b = np.zeros_like(P)
    p0, p1, p2 = P[I[:, 0]], P[I[:, 1]], P[I[:, 2]]
    u0, u1, u2 = U[I[:, 0]], U[I[:, 1]], U[I[:, 2]]
    e1, e2 = p1 - p0, p2 - p0; d1, d2 = u1 - u0, u2 - u0
    r = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]
    r = np.where(np.abs(r) < 1e-12, 1e-12, r)
    sd = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) / r[:, None]
    td = (e2 * d1[:, 0:1] - e1 * d2[:, 0:1]) / r[:, None]
    for k in range(3):
        np.add.at(t, I[:, k], sd); np.add.at(b, I[:, k], td)
    t = t - N * (t * N).sum(1, keepdims=True)
    t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9)
    w = np.where((np.cross(N, t) * b).sum(1) < 0, -1.0, 1.0)
    return np.c_[t, w].astype(np.float32)


def norm(v):
    return v / (np.linalg.norm(v) + 1e-9)


def zelle_uv(z, s, t):
    """s quer 0..1 (links→rechts), t entlang 0..1 (Basis→Spitze) → Atlas-uv; Basis liegt unten in der Zelle."""
    return [z[0] + (z[2] - z[0]) * s, z[3] - (z[3] - z[1]) * t]


def stamm(H, r0, rng):
    """Kegelstumpf mit Wurzelanlauf und leichter Krümmung, 16 Seiten; Rinde u = 1 Kachel rundum, v = 1 Kachel je 2 m.
    Mit Tangenten (ohne sie rechnet Godot die Normalkarte falsch, Rinde wirkt fahl)."""
    P, N, U, I, T = [], [], [], [], []
    seiten, stufen = 16, 28
    kx, kz = rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15)
    # Wurzelanlauf (Bild-QS 17.12.): dichte Ringe in den unteren 1,2 m, Fuß 1,9 × Stammradius, 5–6 Wurzelrippen, Fuß 0,25 m im Boden
    unten = [-0.25, -0.1, 0.0, 0.08, 0.18, 0.3, 0.45, 0.65, 0.9, 1.2]
    hoehen = unten + [1.2 + (H - 1.2) * (j / stufen) ** 1.3 for j in range(1, stufen + 1)]
    lappen = 5 + int(abs(kx) * 1000) % 2; ph = kz * 40   # aus kx/kz, damit die Zufallsfolge (Astbild) gleich bleibt
    for j, h in enumerate(hoehen):
        f = max(h, 0) / H
        r = r0 * (1 - f) ** 0.9 * (1 + 1.1 * math.exp(-max(h, 0) / 0.5)) + 0.01
        mx, mz = kx * math.sin(f * math.pi), kz * math.sin(f * math.pi)
        for i in range(seiten + 1):
            a = 2 * math.pi * i / seiten
            rippe = max(0.0, math.cos(lappen * a + ph)) ** 3 - 0.25   # schmale Rippen, flache Mulden dazwischen
            wr = r * (1 + 0.9 * math.exp(-max(h, 0) / 0.55) * rippe)
            P.append([mx + math.cos(a) * wr, h, mz + math.sin(a) * wr]); N.append(list(norm(np.array([math.cos(a), 0.15, math.sin(a)]))))
            T.append([-math.sin(a), 0.0, math.cos(a), 1.0])
            U.append([3 * i / seiten, -h / 0.55])   # Foto-Rinde: 3 Kacheln rundum, 0,55 m hoch (Foto zeigt ~0,5 m Stamm)
    for j in range(len(hoehen) - 1):
        for i in range(seiten):
            a = j * (seiten + 1) + i; b = a + seiten + 1
            I += [[a, b, a + 1], [a + 1, b, b + 1]]
    # Normalen aus der Fläche (Rippen und Anlauf sonst falsch beleuchtet), Naht rundum gemittelt
    pa, ia = np.array(P), np.array(I)
    fn = np.cross(pa[ia[:, 1]] - pa[ia[:, 0]], pa[ia[:, 2]] - pa[ia[:, 0]])
    vn = np.zeros_like(pa)
    for k in range(3): np.add.at(vn, ia[:, k], fn)
    vn = vn.reshape(len(hoehen), seiten + 1, 3)
    vn[:, 0] = vn[:, -1] = vn[:, 0] + vn[:, -1]
    vn = vn.reshape(-1, 3)
    vn /= np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-9)
    if np.mean(np.sum(vn * (pa - pa.mean(0) * [1, 0, 1] - [0, 0, 0]) * [1, 0, 1], 1)) < 0: vn = -vn   # nach außen
    N = [list(v) for v in vn]
    return P, N, U, I, T


def ast_holz(P, N, U, I, T, punkte, r0, spitz=0.5):
    """Dünner Ast als 3-seitiges Rohr entlang punkte (Rinde). spitz = Verjüngung bis zum Ende (R7: 0,85 sah aus wie Stacheln)."""
    o = len(P)
    k = len(punkte)
    for j, p in enumerate(punkte):
        d = norm(punkte[min(j + 1, k - 1)] - punkte[max(j - 1, 0)])
        a = norm(np.cross(d, [0, 1, 0])) if abs(d[1]) < 0.95 else np.array([1.0, 0, 0])
        b = np.cross(a, d)
        r = r0 * (1 - spitz * j / (k - 1))
        for i in range(4):
            w = 2 * math.pi * i / 3
            n = a * math.cos(w) + b * math.sin(w)
            t = np.cross(d, n)
            P.append(list(p + n * r)); N.append(list(n)); U.append([i / 3 * 0.25, -j * 0.3])
            T.append(list(t) + [1.0 if np.dot(np.cross(n, t), -d) > 0 else -1.0])
    for j in range(k - 1):
        for i in range(3):
            a = o + j * 4 + i; b = a + 4
            I += [[a, a + 1, b], [a + 1, b + 1, b]]


def bauen(aus, name, H, saat, form="mittel"):
    rng = np.random.default_rng(saat)
    lp = Netz()
    rinde = list(stamm(H, 0.012 * H + 0.06, rng))
    n_stamm = len(rinde[0])
    tote = []
    # Kronenform: Ansatz (frei astloser Stamm im Bestand), Breite
    ansatz = {"schmal": 0.42, "mittel": 0.3, "breit": 0.16}[form] * H
    breite = {"schmal": 0.15, "mittel": 0.19, "breit": 0.23}[form] * H
    rmax = breite
    y = H - 0.25
    quirl = 0
    while y > ansatz * 0.75:
        f = (H - y) / (H - ansatz)                       # 0 Wipfel .. 1 Kronenbasis
        tot = y < ansatz                                 # unter dem Kronenansatz nur dürre Stummel
        L = breite * min(1.0, f) ** 0.8 * rng.uniform(0.85, 1.1) + 0.15
        n_ast = rng.integers(5, 8)
        a0 = rng.uniform(0, 2 * math.pi)
        for k in range(n_ast):
            az = a0 + 2 * math.pi * k / n_ast + rng.uniform(-0.3, 0.3)
            rad = np.array([math.cos(az), 0, math.sin(az)])
            # Neigung: oben aufwärts, unten waagrecht bis hängend mit aufgebogener Spitze
            neig0 = 0.75 - 1.15 * f + rng.uniform(-0.12, 0.12)
            pts = [np.array([0.0, y, 0.0]) + rad * (0.012 * H * (1 - y / H) + 0.04)]
            stufen = 7
            for s in range(1, stufen + 1):
                t = s / stufen
                bog = neig0 - 0.55 * f * math.sin(t * math.pi * 0.85) + 0.5 * f * t ** 3     # Durchhang, Spitze hoch
                d = norm(rad * math.cos(bog) + np.array([0, 1, 0]) * math.sin(bog))
                pts.append(pts[-1] + d * L / stufen)
            pts = np.array(pts)
            if tot:
                if rng.random() < 0.5:
                    kurz = pts[: rng.integers(2, 4)].copy()
                    kurz[1:, 1] -= np.linspace(0.02, 0.06, len(kurz) - 1)      # dürrer Ast hängt leicht, stumpf abgebrochen
                    tot_von = len(rinde[0])
                    ast_holz(*rinde, kurz, 0.022, spitz=0.3)
                    tote.append((tot_von, len(rinde[0])))
                continue
            ast_holz(*rinde, pts[:3], 0.02 + 0.03 * f * (L / breite))   # äußeres Holz verdeckt das Laub
            karten_ast(lp, pts, f, L, rmax, rng, H)
        quirl += 1
        abstand = 0.25 + 0.5 * f + rng.uniform(-0.05, 0.08)    # Jahrestriebe oben kurz
        # Zwischenquirlige Äste (kürzer), füllen die Krone zwischen den Etagen
        if not tot and f > 0.15:
            for k in range(rng.integers(1, 4)):
                yz = y - abstand * rng.uniform(0.3, 0.75)
                az = rng.uniform(0, 2 * math.pi); rad = np.array([math.cos(az), 0, math.sin(az)])
                Lz = L * rng.uniform(0.45, 0.7)
                neig = 0.75 - 1.15 * f + rng.uniform(-0.1, 0.1)
                pts = [np.array([0.0, yz, 0.0]) + rad * 0.05]
                for st in range(1, 6):
                    t = st / 5
                    bog = neig - 0.4 * f * math.sin(t * math.pi * 0.85) + 0.4 * f * t ** 3
                    pts.append(pts[-1] + norm(rad * math.cos(bog) + np.array([0, 1, 0]) * math.sin(bog)) * Lz / 5)
                pts = np.array(pts)
                karten_ast(lp, pts, f, Lz, rmax, rng, H)
        y -= abstand
    # Wipfel: einzelne Scan-Zweige als Kreuz
    for w in range(3):
        az = w * math.pi / 3
        q = np.array([math.cos(az), 0, math.sin(az)])
        hoch = 0.9 + 0.2 * rng.random()
        u_off = (w % 3) / 3
        z = (0.5 + u_off * 0.5, 0.5, 0.5 + (u_off + 1 / 3) * 0.5, 0.75)
        pts = np.array([[[0, H - hoch, 0] - q * 0.18, [0, H - hoch, 0] + q * 0.18],
                        [[0, H + 0.05, 0] - q * 0.18, [0, H + 0.05, 0] + q * 0.18]], np.float32)
        nor = np.tile(norm(np.cross(q, [0, 1, 0])), (2, 1))
        lp.quad_streifen(pts, np.tile(q, (2, 1)), [[zelle_uv(z, 0, 0), zelle_uv(z, 1, 0)], [zelle_uv(z, 0, 1), zelle_uv(z, 1, 1)]],
                         nor, [1.0, 1.05], [0.05, 0.1])
    sP, sN, sU, sI, sT = rinde
    sT = tangenten(np.array(sP, np.float64), np.array(sN, np.float64), np.array(sU, np.float64), np.array(sI, np.int64))
    rp = np.array(sP, np.float32); rc = np.ones((len(rp), 4), np.float32); rc[:, 3] = 0
    # Rinde innen im Kronenraum dunkler (kein Licht)
    rc[:, :3] = np.clip(0.45 + 0.55 * np.clip((ansatz - rp[:, 1]) / 3 + 0.2, 0, 1), 0.4, 1)[:, None]
    rc[n_stamm:, :3] = 0.5      # Astholz und dürre Stummel dunkler als der Stamm (dünn, grau-braun, im Schatten)
    for a, b in tote: rc[a:b, :3] = 0.38
    L = lp.arrays()
    schreibe_glb(os.path.join(aus, name + ".glb"),
                 [dict(pos=rp, nor=np.array(sN, np.float32), tan=np.array(sT, np.float32), uv=np.array(sU, np.float32), idx=np.array(sI, np.uint32), col=rc, material=0),
                  dict(pos=L["pos"], nor=L["nor"], tan=L["tan"], uv=L["uv"], idx=L["idx"], col=L["col"], material=1)],
                 [{"name": "rinde"}, {"name": "laub", "alphaMode": "MASK", "doubleSided": False}])
    print(f"{name}: Höhe {H:.1f} m, Form {form}, Rinde {len(sI)} + Laub {len(L['idx'])} Dreiecke")


def karten_ast(lp, pts, f, L, rmax, rng, H):
    """Fächerkarten längs des Asts (zwei überlappende Abschnitte, je eigene Kippung) + Hängetriebe unter der äußeren
    Asthälfte (Kammfichte, mittlere/untere Krone, nicht an jedem Ast)."""
    rng = np.random.default_rng(int(rng.integers(1 << 30)))     # eigener Zufall je Ast (Anzahl Karten hängt von L ab)
    up = np.array([0.0, 1.0, 0.0])
    zf = Z_OBEN if f < 0.35 else Z_FAECHER
    def ao(p):          # innen (stammnah) und unten in der Krone dunkler, aber nicht schwarz
        r = math.hypot(p[0], p[2]) / max(rmax, 0.5)
        return float(np.clip(0.7 + 0.3 * r, 0.7, 1.0) * (0.9 + 0.1 * (p[1] / H)))
    def reach(p):
        return float(min(1.0, math.hypot(p[0], p[2]) / max(rmax, 0.5)))
    # Astlinie fein abtasten (Spitze leicht verlängert)
    ext = pts[-1] + norm(pts[-1] - pts[-2]) * 0.1 * L
    roh = np.vstack([pts, ext])
    lr = np.r_[0, np.cumsum(np.linalg.norm(np.diff(roh, axis=0), axis=1))]; lr /= lr[-1]
    def punkt(t):
        return np.array([np.interp(t, lr, roh[:, k]) for k in range(3)])
    # R8: Nadelmaßstab. Die Fächerzelle zeigt 1 m Zweig; eine Karte über 0,6 L zog sie bei langen Unterästen (L ~4,5 m)
    # auf das Dreifache (Nadeln 3× zu groß, Schmierstreifen). Jetzt höchstens ~1,4 m je Karte, lange Äste bekommen mehr Karten.
    ab = [(0.04, 0.62, 0.36, 0.0), (0.38, 1.0, 0.42, 0.05)]
    if L * 0.6 > MASS_FAECHER:
        lt_k = MASS_FAECHER / L
        n = int(math.ceil((0.96 - lt_k) / (lt_k * 0.8))) + 1
        ab = [(t0, t0 + lt_k, 0.0, 0.03 * (i % 2)) for i, t0 in enumerate(np.linspace(0.04, 1.0 - lt_k, n))]
    for (t0, t1, hbf, hoch) in ab:
        roll = rng.uniform(0.12, 0.38) * (1 if rng.random() < 0.5 else -1)
        hb = (L * hbf if hbf > 0 else MASS_FAECHER * 0.6 * (1.15 - 0.4 * t0)) * rng.uniform(0.85, 1.1)
        ts = np.linspace(t0, t1, 4 if hbf > 0 else 3)      # kurze Karten: 2 Stufen reichen
        # Karte längs der Achse geknickt (Dachform, Ränder tiefer): bricht die flache Scheibe, Licht oben/Schatten an den Flanken
        knick = rng.uniform(0.18, 0.32)
        for seite in (-1, 1):
            punkte, quer, uvs, nor, fa, re = [], [], [], [], [], []
            for i, tt in enumerate(ts):
                p = punkt(tt); d = norm(punkt(min(tt + 0.03, 1)) - punkt(max(tt - 0.03, 0)))
                q = norm(np.cross(up, d))
                q = norm(q * math.cos(roll) + np.cross(d, q) * math.sin(roll))
                lt = (tt - t0) / (t1 - t0)
                hang = -0.07 * L * (1 - abs(lt - 0.5) * 2)                  # Ränder hängen leicht
                breite = hb * (0.45 + 0.55 * math.sin(min(1, lt * 1.15) * math.pi * 0.92))
                pp = p + up * (0.02 + hoch)
                n0 = np.cross(d, q); n0 = norm(n0 if n0[1] > 0 else -n0)
                rand = pp + q * seite * breite * math.cos(knick) - n0 * breite * math.sin(knick) + up * hang
                pr = [pp, rand] if seite > 0 else [rand, pp]
                punkte.append(pr); quer.append(q)
                uvs.append([zelle_uv(zf, 0.5, lt * 0.97), zelle_uv(zf, 1, lt * 0.97)] if seite > 0
                           else [zelle_uv(zf, 0, lt * 0.97), zelle_uv(zf, 0.5, lt * 0.97)])
                nk = norm(n0 * math.cos(knick) + q * seite * math.sin(knick))
                n = norm(nk * 0.6 + norm(np.array([p[0], 0.35, p[2]])) * 0.4)
                nor.append(n); fa.append(ao(p)); re.append(reach(p))
            lp.quad_streifen(np.array(punkte), np.array(quer), uvs, np.array(nor), fa, re)
    # R8: Seitenfächer an langen Ästen: ganze Fächerzelle in echter Größe schräg vom Ast nach außen (je 1 Viereck),
    # ersetzen die Breite, die die früher dreifach vergrößerte Fächerkarte hatte.
    for k in range(int(max(0.0, L - 2.2) * 3.0)):
        tt = rng.uniform(0.12, 0.88)
        p = punkt(tt); d = norm(punkt(min(tt + 0.03, 1)) - punkt(max(tt - 0.03, 0)))
        seite = 1 if k % 2 == 0 else -1
        q0 = norm(np.cross(up, d)) * seite
        w = rng.uniform(0.55, 1.0)
        richt = norm(d * math.cos(w) + q0 * math.sin(w) - up * rng.uniform(0.05, 0.25))
        laenge = rng.uniform(0.8, 1.2); breite = laenge * 0.42
        quer = norm(np.cross(up, richt)); roll = rng.uniform(-0.35, 0.35)
        quer = norm(quer * math.cos(roll) + np.cross(richt, quer) * math.sin(roll))
        n0 = np.cross(richt, quer); n0 = norm(n0 if n0[1] > 0 else -n0)
        basis = p + up * rng.uniform(-0.04, 0.03)
        punkte = [[basis - quer * breite, basis + quer * breite], [basis + richt * laenge - quer * breite, basis + richt * laenge + quer * breite]]
        uvs = [[zelle_uv(zf, 0, 0), zelle_uv(zf, 1, 0)], [zelle_uv(zf, 0, 0.95), zelle_uv(zf, 1, 0.95)]]
        n = norm(n0 * 0.6 + norm(np.array([p[0], 0.35, p[2]])) * 0.4)
        lp.quad_streifen(np.array(punkte), np.array([quer, quer]), uvs, np.array([n, n]), [ao(p), ao(p + richt * laenge)], [reach(p), reach(p + richt * laenge)])
    # Seitentriebe: einzelne Scan-Zweige (Zelle 3) schräg aus dem Ast, in verschiedene Richtungen gekippt.
    # Brechen die flache Fächerscheibe auf: von unten und von der Seite sieht man einzelne Triebe mit Luft dazwischen.
    for k in range((rng.integers(2, 5) + int(max(0.0, L - 2.0) * 0.8)) if f > 0.12 else 1):     # lange Äste: mehr Seitentriebe füllen die Breite
        tt = rng.uniform(0.3, 0.95)
        p = punkt(tt); d = norm(punkt(min(tt + 0.03, 1)) - punkt(max(tt - 0.03, 0)))
        seite = 1 if k % 2 == 0 else -1
        q0 = norm(np.cross(up, d)) * seite
        winkel = rng.uniform(0.6, 1.1)                                    # vom Ast weg
        richt = norm(d * math.cos(winkel) + q0 * math.sin(winkel) - up * rng.uniform(0.0, 0.45) * min(1, f + 0.3))
        laenge = min(L * rng.uniform(0.28, 0.42) * (1.1 - 0.4 * tt), 1.0 * rng.uniform(0.8, 1.1))   # Zelle zeigt ~0,5 m Trieb: höchstens 2×
        breite = laenge * 0.33
        quer = norm(np.cross(up, richt)); roll = rng.uniform(-0.7, 0.7)
        quer = norm(quer * math.cos(roll) + np.cross(richt, quer) * math.sin(roll))
        n0 = np.cross(richt, quer); n0 = norm(n0 if n0[1] > 0 else -n0)
        i = int(rng.integers(6)); zu0 = Z_EINZELN[0] + (i % 3) / 3 * 0.5; zv1 = Z_EINZELN[1] + (i // 3 + 1) / 2 * 0.5
        zelle = (zu0, zv1 - 0.25, zu0 + 0.5 / 3, zv1)
        basis = p - up * 0.02
        punkte = [[basis - quer * breite, basis + quer * breite], [basis + richt * laenge - quer * breite, basis + richt * laenge + quer * breite]]
        uvs = [[zelle_uv(zelle, 0, 0), zelle_uv(zelle, 1, 0)], [zelle_uv(zelle, 0, 1), zelle_uv(zelle, 1, 1)]]
        n = norm(n0 * 0.6 + norm(np.array([p[0], 0.35, p[2]])) * 0.4)
        lp.quad_streifen(np.array(punkte), np.array([quer, quer]), uvs, np.array([n, n]), [ao(p), ao(p + richt * laenge)], [reach(p), reach(p + richt * laenge)])
    # Hängetriebe: eine senkrechte Karte unter der äußeren Asthälfte
    if f > 0.3 and rng.random() < 0.65:
        ts = np.linspace(0.4, 0.97, 4)
        tief = L * rng.uniform(0.22, 0.42) * min(1.0, f)
        seite = 1 if rng.random() < 0.5 else -1
        d0 = norm(punkt(0.97) - punkt(0.4))
        q = norm(np.cross(up, d0)) * seite * 0.05 * L
        punkte, quer, uvs, nor, fa, re = [], [], [], [], [], []
        u0 = rng.uniform(0.0, 0.45)
        for i, tt in enumerate(ts):
            lt = (tt - 0.4) / 0.57
            oben = punkt(tt) + q - up * 0.03
            punkte.append([oben, oben - up * tief * (0.55 + 0.45 * math.sin(lt * math.pi))])
            quer.append(-up)
            su = u0 + lt * 0.5
            uvs.append([[Z_VORHANG[0] + 0.5 * su, Z_VORHANG[1]], [Z_VORHANG[0] + 0.5 * su, Z_VORHANG[1] + 0.5 * 0.95]])
            p = punkt(tt)
            n = norm(norm(np.cross(d0, up)) * seite * 0.5 + norm(np.array([p[0], 0.0, p[2]])) * 0.5)
            nor.append(n); fa.append(ao(p) * 0.92); re.append(reach(p))
        lp.quad_streifen(np.array(punkte), np.array(quer), uvs, np.array(nor), fa, re)


def schreibe_glb(pfad, teile, materialien):
    blob = bytearray(); views = []; accs = []; prims = []

    def add(arr, target, typ, comp, minmax=False):
        nonlocal blob
        while len(blob) % 4: blob += b"\0"
        b = np.ascontiguousarray(arr).tobytes(); views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(b), "target": target}); blob += b
        a = {"bufferView": len(views) - 1, "componentType": comp, "count": int(arr.shape[0]), "type": typ}
        if minmax: a["min"] = arr.min(0).tolist(); a["max"] = arr.max(0).tolist()
        accs.append(a); return len(accs) - 1

    for t in teile:
        at = {"POSITION": add(t["pos"].astype(np.float32), 34962, "VEC3", 5126, True), "NORMAL": add(t["nor"].astype(np.float32), 34962, "VEC3", 5126),
              "TEXCOORD_0": add(t["uv"].astype(np.float32), 34962, "VEC2", 5126)}
        if "tan" in t: at["TANGENT"] = add(t["tan"].astype(np.float32), 34962, "VEC4", 5126)
        if "col" in t: at["COLOR_0"] = add(t["col"].astype(np.float32), 34962, "VEC4", 5126)
        prims.append({"attributes": at, "indices": add(t["idx"].astype(np.uint32).ravel(), 34963, "SCALAR", 5125), "material": t["material"]})
    g = {"asset": {"version": "2.0", "generator": "LordSurvival fichte_scan.py"}, "scene": 0, "scenes": [{"nodes": [0]}],
         "nodes": [{"name": os.path.basename(pfad)[:-4], "mesh": 0}], "meshes": [{"name": os.path.basename(pfad)[:-4], "primitives": prims}],
         "materials": materialien, "accessors": accs, "bufferViews": views, "buffers": [{"byteLength": len(blob)}]}
    js = json.dumps(g, separators=(",", ":")).encode()
    while len(js) % 4: js += b" "
    while len(blob) % 4: blob += b"\0"
    with open(pfad, "wb") as o:
        o.write(struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(blob)))
        o.write(struct.pack("<II", len(js), 0x4E4F534A)); o.write(js)
        o.write(struct.pack("<II", len(blob), 0x004E4942)); o.write(blob)


def rinde(quelle, aus):
    """Fichtenrinde aus Poly Haven „pine_bark“ (CC0, schuppige Platten mit tiefen Rissen), an ein Fichtenfoto angeglichen
    (Commons „Norway Spruce bark detail“, gemeinfrei: grau, Median sRGB 156/153/152, kleine Schuppen, Flechtenweiß).
    Farbe fast grau, Plattenoberseiten heller als Risse (Höhenkarte), Hauch Flechtenweiß auf den höchsten Platten, danach auf den
    Foto-Median skaliert. Im Spiel 3 Kacheln rundum / 0,7 m hoch (Platten 3× kleiner als im Scan).
    smra = (Spec 0,5, Metall, Rauheit, AO). quelle = Ordner mit pb_diff/_nor_gl/_arm/_disp.jpg (2k)."""
    d = np.asarray(Image.open(os.path.join(quelle, "pb_diff.jpg")).convert("RGB"), np.float32) / 255
    h = np.asarray(Image.open(os.path.join(quelle, "pb_disp.jpg")).convert("L"), np.float32) / 255
    lin = d ** 2.2
    l = (lin @ np.array([0.2126, 0.7152, 0.0722]))[..., None]
    lin = (l + (lin - l) * 0.12) * np.array([1.0, 1.0, 1.01])
    lin = lin * (0.5 + 1.0 * h[..., None])                        # Platten hell, Risse dunkel
    # Flechtenweiß: weiche Flecken (Rauschen) nur auf hohen Platten, ~12 % der Fläche
    fl = np.clip((h - 0.6) * 2.5, 0, 0.45)                      # Flechtenweiß nur als Hauch auf den höchsten Platten
    lin = lin * (1 - fl[..., None]) + l * 1.6 * fl[..., None]
    ziel = (np.array([156, 153, 152]) / 255.0) ** 2.2
    lin = lin * (ziel / np.median(lin.reshape(-1, 3), 0))
    Image.fromarray(np.clip(lin ** (1 / 2.2) * 255, 0, 255).astype(np.uint8)).save(os.path.join(aus, "fichte_rinde_albedo.webp"), "WEBP", quality=92)
    Image.open(os.path.join(quelle, "pb_nor_gl.jpg")).convert("RGB").resize((1024, 1024), Image.LANCZOS).save(os.path.join(aus, "fichte_rinde_normal.webp"), "WEBP", quality=92)
    a = np.asarray(Image.open(os.path.join(quelle, "pb_arm.jpg")).convert("RGB"), np.float32)
    ao = a[..., 0] * np.clip(0.45 + 0.75 * h, 0, 1)
    smra = np.stack([np.full(a.shape[:2], 128.0), a[..., 2], a[..., 1], ao], -1)
    Image.fromarray(np.clip(smra, 0, 255).astype(np.uint8), "RGBA").resize((1024, 1024), Image.LANCZOS).save(os.path.join(aus, "fichte_rinde_smra.webp"), "WEBP", lossless=True)


def rinde_foto(foto, aus, n=2048):
    """Fichtenrinde aus einem echten Foto (Wikimedia Commons „Norway Spruce bark detail“, MONGO, gemeinfrei; Bild-QS 17.12.:
    Poly-Haven-Kiefernrinde zu grob). Quadrat aus der Bildmitte, Licht entfernt (durch weichgezeichnete Helligkeit teilen),
    kachelbar gemacht (Überblendung mit halb verschobener Kopie an den Rändern), Höhe aus der Helligkeit (Risse dunkel = tief),
    daraus Normale (OpenGL) und AO. smra = (Spec 0,3, Metall 0, Rauheit 0,9, AO)."""
    from scipy.ndimage import gaussian_filter
    im = Image.open(foto).convert("RGB")
    w, h = im.size; k = min(w, h)
    im = im.crop(((w - k) // 2, (h - k) // 2, (w - k) // 2 + k, (h - k) // 2 + k)).resize((n, n), Image.LANCZOS)
    lin = (np.asarray(im, np.float32) / 255) ** 2.2
    l = lin @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    weich = gaussian_filter(l, n / 8, mode="reflect")
    lin = lin * (np.median(l) / np.maximum(weich, 1e-4))[..., None]          # Licht raus, Mittel bleibt
    # kachelbar: gewichtete Mischung mit der um n/2 verschobenen Kopie, Gewicht 0 in der Mitte, 1 an den Rändern
    t = np.abs(np.linspace(-1, 1, n, dtype=np.float32))
    wx = np.clip((t - 0.55) / 0.45, 0, 1) ** 1.5
    wgt = np.maximum(wx[None, :], wx[:, None])[..., None]
    lin = lin * (1 - wgt) + np.roll(lin, (n // 2, n // 2), (0, 1)) * wgt
    # Foto-Median 156/153/152 (Bild-QS-Sollwert), leicht wärmer (+3/−4 sRGB): das Foto ist auf bedeckten Himmel
    # abgeglichen, im Spiel kommt Himmelsblau dazu (R6-Nahbild Mittag sonst B−R = +17)
    ziel = (np.array([159, 153, 148]) / 255.0) ** 2.2
    lin = lin * (ziel / np.median(lin.reshape(-1, 3), 0))
    Image.fromarray(np.clip(lin ** (1 / 2.2) * 255, 0, 255).astype(np.uint8)).save(os.path.join(aus, "fichte_rinde_albedo.webp"), "WEBP", quality=92)
    # Höhe: Helligkeit, mittlere Frequenzen (Risse tief, Schuppen hoch)
    l = lin @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    hoehe = gaussian_filter(l ** 0.5, 1.5, mode="wrap")
    hoehe = hoehe - gaussian_filter(hoehe, n / 32, mode="wrap")
    hoehe = hoehe / (np.abs(hoehe).max() + 1e-6)
    gx = (np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1)) * 0.5
    gy = (np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)) * 0.5
    st = 6.0
    nm = np.stack([-gx * st, gy * st, np.ones_like(gx)], -1)                 # OpenGL: grün = oben
    nm /= np.linalg.norm(nm, axis=-1, keepdims=True)
    Image.fromarray(((nm * 0.5 + 0.5) * 255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS).save(os.path.join(aus, "fichte_rinde_normal.webp"), "WEBP", quality=92)
    ao = np.clip(0.55 + 0.6 * (hoehe + 0.5), 0.35, 1.0) * 255
    smra = np.stack([np.full(ao.shape, 77.0), np.zeros(ao.shape), np.full(ao.shape, 230.0), ao], -1)   # Spec 0,3: weniger Himmelsspiegel
    Image.fromarray(smra.astype(np.uint8), "RGBA").resize((1024, 1024), Image.LANCZOS).save(os.path.join(aus, "fichte_rinde_smra.webp"), "WEBP", lossless=True)


if __name__ == "__main__":
    if sys.argv[1] == "atlas":
        atlas(sys.argv[2], sys.argv[3])
    elif sys.argv[1] == "rinde_foto":
        rinde_foto(sys.argv[2], sys.argv[3])
    elif sys.argv[1] == "rinde":
        rinde(sys.argv[2], sys.argv[3])
    elif sys.argv[1] == "bauen":
        bauen(sys.argv[2], sys.argv[3], float(sys.argv[4]), int(sys.argv[5]), sys.argv[6] if len(sys.argv) > 6 else "mittel")
