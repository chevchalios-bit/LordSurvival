"""P54 Strassensperren aus Beton und Bruchstein (Block-Bauer 2, 17.12.; Master v19 Kap. 04d, S23 Strasse/Gewerbe, S19 Lore Sperrzonen).
Vorlagen (nur Anregung fuer Masse/Look, Eigenbau): BlenderKit Nr 21 "Concrete Blocks" (Betonsperre 4,55 x 1,55 x 0,39) und
Nr 15 "Broken stone roadblock" (2,81 x 2,47 x 0,97), Zuteilung blenderkit_zuteilung_17-12.md. Fotoreferenz: Betonleitwand nach
New-Jersey-Profil (61 cm Fuss, 15 cm Krone, 81 cm hoch), Legostein-Sperrblock 1,6 x 0,8 x 0,8, Hoeckersperre (Drachenzahn).
Familie "sperre" (Linienobjekte, Einbaulagen _mitte/_vorn/_hinten, Name B x H):
  jersey_grau        Leitwand 2 m, Sichtbeton, Transportanker, Wasserschlitze unten
  jersey_grau_4m     Leitwand 4 m (zwei Schalungsabschnitte, Stossfuge)
  jersey_rotweiss    Leitwand 2 m mit rot-weissem Warnanstrich (Schraegstreifen), Reflektor
  betonblock         Legostein 1,6 x 0,8 x 0,8 mit Noppen oben (stapelbar), Name 2x1
  hoecker            Hoeckersperre 0,9 (Pyramidenstumpf), Name 1x1
Familie "sperre_bruchstein" (Haufen aus Bruchstein-/Betonbrocken, fuellt die Zellentiefe, keine Lagen):
  klein_a, klein_b (2x1), gross_a, gross_b, gross_c (3x1)
Zustaende heil / verwittert / beschaedigt / zerstoert (Lord 16.12. 14:07: nichts kippt aus der Zelle; zerstoert = gebrochen,
Bewehrung sichtbar, Teile verschoben, aber in der Zelle). Charakter (Lord 16.12. 20:08): Reifenabrieb, Schmutzsaum, Moos, Abplatzer.
Aufruf: python p54_sperren.py <ausgabe> [sperre|bruchstein] [varianten] [lagen] [zustaende]"""
import os, sys, math, json, zlib
import numpy as np
from PIL import Image, ImageFilter
os.environ.setdefault("LS_COLNAME", "-colonly")
from glbbau import Mesh, Mat, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p54"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
LAGEN = ["mitte", "vorn", "hinten"]
SPERRE = {"jersey_grau": 2.0, "jersey_grau_4m": 4.0, "jersey_rotweiss": 2.0, "betonblock": 1.6, "hoecker": 0.9}
BRUCH = {"klein_a": 2, "klein_b": 2, "gross_a": 3, "gross_b": 3, "gross_c": 3}
ROT, WEISS = (158, 34, 28), (218, 216, 206)
QUELLE = "cc0:concrete_wall_006 + concrete_wall_007 (Poly Haven), Anstrich/Spuren selbst gezeichnet"
_TX = {}


def _scan(pid, w, h):
    al, nm, arm = PH.lade(pid)
    a = np.asarray(al.convert("RGB"), np.float32); n = np.asarray(nm.convert("RGB"), np.float32); o = np.asarray(arm.convert("RGB"), np.float32)
    H0 = a.shape[0]; c = slice(0, H0 // 2)                                       # obere Haelfte der 2-m-Kachel = 2 m x 1 m, waagrecht nahtlos
    f = lambda x: np.asarray(Image.fromarray(x[c].astype(np.uint8)).resize((w, h), Image.LANCZOS), np.float32)
    return f(a), f(n), f(o)


def _mat_aus(name, alb, nrm, orm, uv=0.5):
    m = Mat(name, "x", custom=(PH._jpg(Image.fromarray(np.clip(alb, 0, 255).astype(np.uint8)), alb.shape[1], 88),
                               PH._jpg(Image.fromarray(np.clip(nrm, 0, 255).astype(np.uint8)), nrm.shape[1], 88),
                               PH._jpg(Image.fromarray(np.clip(orm, 0, 255).astype(np.uint8)), max(256, orm.shape[1] // 2), 88)),
            metal=1.0, rough=1.0, uv=uv)
    m.noatlas = True
    return m


def _rausch(rng, cells, w, h):
    r = rng.random(cells).astype(np.float32); r = np.concatenate([r, r[:, :1]], 1)
    return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((w + w // cells[1], h), Image.BICUBIC), np.float32)[:, :w] / 255


def beton_textur(var, zust, saat, pid="concrete_wall_006"):
    """Textur 2 m (u) x 1 m (v, Hoehe 0 unten..1 oben; Bildzeile 0 = oben). Waagrecht nahtlos.
    Sichtbeton-Scan + Schmutzsaum unten + Reifenabrieb + (rotweiss) Schraegstreifen mit Abplatzern + Moos (verwittert+)."""
    key = (var, zust, saat, pid)
    if key in _TX: return _TX[key]
    W, H = 1024, 512
    a, n, o = _scan(pid, W, H); o = o.copy()
    rng = np.random.default_rng(zlib.crc32(repr(key).encode()))
    st = {"heil": 0.0, "verwittert": 1.0, "beschaedigt": 1.2, "zerstoert": 1.5}[zust]
    ys = (1 - np.arange(H)[:, None] / H)                                          # Hoehe 0..1
    xs = np.arange(W)[None, :] / W
    hell = {"betonblock": 1.0, "hoecker": 0.92}.get(var, 1.08)
    a = a * hell
    if var == "jersey_rotweiss":                                                  # Warnanstrich auf den Schraegflaechen (0,08..0,80 m), Streifen 45 Grad, 0,5 m
        band = (ys > 0.09) & (ys < 0.80)
        rot = (((xs * 2.0 + ys * 1.0) * 2.0) % 1.0) < 0.5
        ab = _rausch(rng, (24, 48), W, H)
        chip = (ab < (0.04 + 0.07 * st)) | ((_rausch(rng, (64, 128), W, H) < 0.02 + 0.04 * st) & (ab < 0.4))                                            # Abplatzer bis auf den Beton
        farbe = np.where(rot[..., None], np.array(ROT, np.float32), np.array(WEISS, np.float32))
        farbe = farbe * (0.86 + 0.14 * a.mean(2, keepdims=True) / max(a.mean(), 1)) * (1 - 0.12 * st)
        m_ = (band & ~chip)[..., None]
        a = np.where(m_, farbe, a); o[..., 1] = np.where(m_[..., 0], o[..., 1] * 0.75, o[..., 1])
    # Schmutzsaum unten (Spritzwasser), wolkig nach oben auslaufend
    wol = _rausch(rng, (6, 16), W, H)
    saum = np.clip((0.16 + 0.1 * wol - ys) / 0.16, 0, 1) ** 1.3 * (0.55 + 0.25 * st)
    a = a * (1 - saum[..., None]) + np.array((58, 50, 40), np.float32) * saum[..., None]
    # Reifenabrieb: dunkle, waagrecht gezogene Streifen in 0,15-0,45 m
    abr = np.zeros((H, W), np.float32)
    for _ in range(int(rng.integers(2, 5))):
        xc, yc, L = rng.uniform(0, 1), rng.uniform(0.15, 0.42), rng.uniform(0.15, 0.5)
        dx = np.minimum(np.abs(xs - xc), 1 - np.abs(xs - xc))
        abr += np.exp(-(dy := (ys - yc)) ** 2 / (2 * 0.018 ** 2)) * np.clip(1 - dx / (L / 2), 0, 1) * rng.uniform(0.25, 0.55)
    abr = np.clip(abr, 0, 0.7) * (0.7 + 0.3 * _rausch(rng, (16, 64), W, H))
    a = a * (1 - abr[..., None]) + np.array((26, 25, 24), np.float32) * abr[..., None]
    # Laeufer von der Krone (Regen), verwittert+
    if st > 0:
        lauf = np.zeros((H, W), np.float32)
        for _ in range(int(10 * st)):
            xc, L = rng.uniform(0, 1), rng.uniform(0.2, 0.7); bw = rng.uniform(0.004, 0.012)
            dx = np.minimum(np.abs(xs - xc), 1 - np.abs(xs - xc))
            lauf += np.exp(-dx ** 2 / (2 * bw ** 2)) * np.clip(1 - (1 - ys) / L, 0, 1) * rng.uniform(0.2, 0.45)
        lauf = np.clip(lauf, 0, 0.6)
        a = a * (1 - lauf[..., None]) + np.array((70, 66, 58), np.float32) * lauf[..., None]
        moos = np.clip((0.12 - ys) / 0.12, 0, 1) * np.clip((_rausch(rng, (8, 24), W, H) - 0.55) * 4, 0, 1) * min(1.0, 0.5 * st)
        a = a * (1 - moos[..., None]) + np.array((62, 74, 38), np.float32) * moos[..., None]
        o[..., 1] = np.clip(o[..., 1] + 40 * moos + 25 * lauf, 0, 255)
    o[..., 2] = 0                                                                  # kein Metall
    m = _mat_aus("ls_sperre_%s_%s_%d" % (var, zust, saat), a, n, o)
    _TX[key] = m
    return m


def stahl():
    return PH.mat("rusty_metal_02", 1.0, name="ls_sperre_anker", n=256, metal=0.8, dunkel=0.8)


def innen():
    return PH.farbe("ls_sperre_schlitz", (18, 18, 17), rough=0.95)


def bruchmat(zust):
    return PH.mat("concrete_wall_007", 1.0, name="ls_sperre_bruch_%s" % ("alt" if zust != "heil" else "neu"), n=512, metal=0.0, dunkel=0.95, rough_add=0.15)


# ---------------------------------------------------------------- Profil-Koerper
def profil(var):
    """Halbes Querprofil (z >= 0) von unten nach oben: (z, y)."""
    if var.startswith("jersey"):
        return [(0.305, 0.0), (0.305, 0.075), (0.23, 0.33), (0.075, 0.81)]
    if var == "betonblock":
        return [(0.4, 0.0), (0.4, 0.785), (0.385, 0.8)]
    if var == "hoecker":
        return [(0.45, 0.0), (0.45, 0.06), (0.22, 0.86), (0.19, 0.9)]
    raise ValueError(var)


def koerper(M, mat, var, x0, x1, zc, nx, delle=None, hoecker=False):
    """Extrudiertes Profil von x0 bis x1, je Flaeche ein eigenes Gitter (scharfe Kanten), Krone als Gitter, Stirnseiten als Polygone.
    delle(x, y, z) -> Verschiebung nach innen (Abplatzer). Hoecker: Profil auch in x (Pyramidenstumpf) per Skalierung."""
    pr = profil(var); half = []
    full = [(z, y) for (z, y) in pr] + [(-z, y) for (z, y) in reversed(pr)]   # vorn hoch, ueber die Krone, hinten runter
    xs = np.linspace(x0, x1, nx + 1); xm = (x0 + x1) / 2; L = x1 - x0
    def punkt(x, z, y):
        if hoecker:                                                           # Pyramidenstumpf: x-Ausdehnung schrumpft wie z
            zmax = pr[0][0]; f = float(np.interp(y, [q[1] for q in pr], [q[0] for q in pr])) / zmax
            x = xm + (x - xm) * f
        p = np.array((x, y, zc + z))
        if delle: p = p + delle(x, y, z)
        return p
    for k in range(len(full) - 1):
        (za, ya), (zb, yb) = full[k], full[k + 1]
        seg = math.hypot(zb - za, yb - ya)
        if seg < 1e-6: continue
        nv = max(1, int(seg / 0.12)) if delle else 1
        P = []; UV = []
        for j in range(nv + 1):
            t = j / nv; z = za + (zb - za) * t; y = ya + (yb - ya) * t
            P.append([punkt(x, z, y) for x in xs]); UV.append([((x - x0) / 2.0 * (1 if z >= 0 else -1), 1 - y) for x in xs])
        nz = np.array((0.0, yb - ya, -(zb - za))); nz = nz / (np.linalg.norm(nz) + 1e-9)   # Aussennormale der Flaeche (vorn +z, hinten -z)
        if abs(za) < 1e-6 and abs(zb) < 1e-6: continue
        M.gitter(mat, P, UV, hint=None)
    # Stirnseiten
    for x, sg in ((x0, -1), (x1, 1)):
        pts = [punkt(x, z, y) for (z, y) in full]
        if sg > 0: pts = pts[::-1]
        M.poly(mat, pts, hint=np.array((float(sg), 0, 0)))


def anker(M, m, x, yt, zc):
    """Transportanker (Seilschlaufe) in der Krone."""
    pts = [(x - 0.05, yt - 0.01, zc), (x - 0.045, yt + 0.035, zc), (x, yt + 0.055, zc), (x + 0.045, yt + 0.035, zc), (x + 0.05, yt - 0.01, zc)]
    for a, b in zip(pts[:-1], pts[1:]): M.tube(m, a, b, 0.006, segs=6, caps=False, col=False)


# ---------------------------------------------------------------- Sperren (Linienobjekte)
def baue_sperre(var, lage, zust, out):
    L = SPERRE[var]; w = max(1, int(math.ceil(L - 0.05)))
    nm = "ls_block_sperre_%s_%dx1_%s%s" % (var, w, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(nm.encode()))
    D = 2 * profil(var)[0][0]; zc = {"mitte": 0.0, "vorn": 0.5 - D / 2 - 0.005, "hinten": -0.5 + D / 2 + 0.005}[lage]
    if var == "hoecker": zc = 0.0 if lage == "mitte" else zc
    mat = beton_textur(var, zust, int(rng.integers(0, 4)), pid="concrete_layers_02" if var == "hoecker" else "concrete_wall_006"); bm = bruchmat(zust); st_ = stahl()
    M = Mesh()
    x0, x1 = -L / 2, L / 2
    # Abplatzer (beschaedigt/zerstoert): Mulden an Kanten der Krone und Fusskanten
    spots = []
    if zust in ("beschaedigt", "zerstoert"):
        for _ in range(int(rng.integers(3, 6)) * (2 if zust == "zerstoert" else 1)):
            spots.append((rng.uniform(x0 + 0.1, x1 - 0.1), rng.choice([0.08, 0.5, 0.78]) if var.startswith("jersey") else rng.uniform(0.1, 0.75),
                          rng.choice([-1, 1]), rng.uniform(0.06, 0.14), rng.uniform(0.02, 0.045)))
    def delle(x, y, z):
        d = np.zeros(3)
        for (sx, sy, sz, r, t) in spots:
            if z * sz <= 0: continue
            e = math.exp(-((x - sx) ** 2 + (y - sy) ** 2) / (2 * r * r)) * t
            d[2] -= sz * e; d[1] -= 0.3 * e * (y > 0.7)
        return d
    nx = max(4, int(L / 0.12)) if spots else 1
    teile = [(x0, x1)]
    if zust == "zerstoert" and var != "hoecker":                                   # gebrochen: Stueck B verschoben/verdreht, Bruchflaechen + Bewehrung
        xs_ = x0 + L * rng.uniform(0.35, 0.6); teile = [(x0, xs_ - 0.02), (xs_ + 0.02, x1)]
    for i, (a, b) in enumerate(teile):
        mk = M.mark()
        koerper(M, mat, var, a, b, zc, max(2, int(nx * (b - a) / L)), delle=delle if spots else None, hoecker=(var == "hoecker"))
        if var.startswith("jersey"):
            for xa in np.arange(a + 0.35, b - 0.2, 1.0):                          # Wasserschlitze im Fuss (beidseitig)
                for sz in (-1, 1):
                    zz = zc + sz * 0.3065
                    M.box(innen(), xa, xa + 0.3, 0.0, 0.06, min(zz, zz + sz * 0.002), max(zz, zz + sz * 0.002), ch=0.0, col=False)
            for xa in ([a + 0.3, b - 0.3] if b - a > 1.0 else [(a + b) / 2]):
                anker(M, st_, xa, 0.81, zc)
        if var == "betonblock":                                                    # Noppen oben (Legostein)
            for xa in ((a + b) / 2 - 0.4, (a + b) / 2 + 0.4):
                if a + 0.15 < xa < b - 0.15:
                    M.tube(mat, (xa, 0.8, zc), (xa, 0.86, zc), 0.16, segs=16, col=False)
            anker(M, st_, (a + b) / 2, 0.8, zc)
        if len(teile) > 1:                                                         # Bruchflaeche: gezackt, Kies-Scan, Bewehrungsstaebe
            xb = b if i == 0 else a; sg = 1 if i == 0 else -1
            pr = profil(var); full = [(z, y) for (z, y) in pr] + [(-z, y) for (z, y) in reversed(pr)]
            ctr = np.array((xb + sg * 0.02, 0.4, zc))
            ring = [np.array((xb + sg * rng.uniform(-0.03, 0.06), y, zc + z)) for (z, y) in full]
            for k in range(len(ring) - 1):
                M.tri(bm, ctr, ring[k], ring[k + 1], hint=np.array((float(sg), 0, 0)))
            for (zz, yy) in ((0.18, 0.12), (-0.18, 0.12), (0.12, 0.45), (-0.12, 0.45), (0.0, 0.72)):
                if var == "betonblock": zz *= 1.6
                ln = rng.uniform(0.06, 0.18); kn = rng.uniform(-0.06, 0.06)
                p0 = (xb - sg * 0.05, yy, zc + zz); p1 = (xb + sg * ln, yy + kn, zc + zz + rng.uniform(-0.03, 0.03))
                M.tube(st_, p0, p1, 0.007, segs=6, col=False)
        if i == 1:                                                                 # Stueck B: um die ferne Fusskante verdreht und abgesackt
            yaw = math.radians(rng.uniform(4, 8)) * rng.choice([-1, 1]); roll = math.radians(rng.uniform(2, 4))
            Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
            Rz = np.array([[math.cos(-roll), -math.sin(-roll), 0], [math.sin(-roll), math.cos(-roll), 0], [0, 0, 1]])
            R = Ry @ Rz; piv = np.array((x1, 0.0, zc)); M.xform(mk, R, piv - R @ piv)
        M.cols.append(("box", (a, b, 0.0, profil(var)[-1][1], zc - D / 2, zc + D / 2)))
    if var == "hoecker" and zust in ("beschaedigt", "zerstoert"):                # Hoecker: Spitze abgeschlagen -> Bewehrungsstummel + Brocken am Fuss (in der Zelle)
        for (dx, dz) in ((-0.07, -0.06), (0.07, 0.05), (0.0, 0.0), (0.06, -0.07))[: (2 if zust == "beschaedigt" else 4)]:
            M.tube(st_, (dx, 0.86, zc + dz), (dx + rng.uniform(-0.04, 0.04), 0.9 + rng.uniform(0.0, 0.08), zc + dz + rng.uniform(-0.03, 0.03)), 0.008, segs=6, col=False)
        for k in range(1 if zust == "beschaedigt" else 3):
            ang = rng.uniform(0, 2 * math.pi); r_ = 0.43
            c = np.array((math.cos(ang) * r_, 0.07, zc + math.sin(ang) * r_ * 0.9)); s_ = np.array((0.09, 0.06, 0.08)) * rng.uniform(0.8, 1.3)
            yaw = rng.uniform(0, 3); R = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
            brocken(M, mat, c, s_, rng, R)
    M.einpassen((-w / 2, 0.0, -0.5), (w / 2, 1.0, 0.5), rand=0.004)
    extras = dict(funktion="statisch", block_masse=[w, 1, 1], lage=lage, zustand=zust, variante=var, familie="sperre",
                  textur_quelle=QUELLE, quellen=["Poly Haven CC0: concrete_wall_006, concrete_wall_007, rusty_metal_02"],
                  vorlage="BlenderKit Nr 21 Concrete Blocks (nur Masse/Anregung, Eigenbau)", braucht_strom=False, strom_fallback="keiner", verbrauch_w=0)
    os.environ["LS_COLNAME"] = "-colonly"
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


# ---------------------------------------------------------------- Bruchstein-Haufen
def brocken(M, mat, c, s, rng, rot, bruch=None):
    """Bruchstein: Kugelgitter (6 Wuerfelseiten), an 7-10 zufaelligen Ebenen abgeschnitten (gebrochene Flaechen, scharfe Grate),
    Unterseite flach (liegt auf), leichtes Rauschen. Mittelpunkt c, Halbmasse s, Drehung rot."""
    R = rot; faces = [((1, 0, 0), (0, 1, 0), (0, 0, 1)), ((-1, 0, 0), (0, 0, 1), (0, 1, 0)), ((0, 1, 0), (0, 0, 1), (1, 0, 0)),
                      ((0, -1, 0), (1, 0, 0), (0, 0, 1)), ((0, 0, 1), (1, 0, 0), (0, 1, 0)), ((0, 0, -1), (0, 1, 0), (1, 0, 0))]
    ebenen = []
    for _ in range(int(rng.integers(9, 13))):
        n = rng.normal(size=3); n[1] = abs(n[1]) * 0.6 if rng.random() < 0.5 else n[1]; n /= np.linalg.norm(n)
        ebenen.append((n, rng.uniform(0.42, 0.7)))
    ebenen.append((np.array((0.0, -1.0, 0.0)), 0.55))                            # Auflage
    sd = int(rng.integers(0, 1 << 30))
    def form(q):
        p = q / np.linalg.norm(q)
        for (n, d) in ebenen:
            t = float(np.dot(p, n)) - d
            if t > 0: p = p - t * n
        h = (math.sin(p[0] * 11.3 + sd % 97) * math.sin(p[1] * 9.1 + sd % 53) * math.sin(p[2] * 12.7 + sd % 31))
        return p * (1 + 0.025 * h)
    k = 10
    for (n_, u_, v_) in faces:
        n_, u_, v_ = map(np.array, (n_, u_, v_))
        if np.dot(np.cross(u_, v_), n_) < 0: u_, v_ = v_, u_
        P = []; UV = []
        for j in range(k + 1):
            row = []; ru = []
            for i in range(k + 1):
                q = n_ + u_ * (-1 + 2 * i / k) + v_ * (-1 + 2 * j / k)
                lp = form(q) * s * 1.35
                row.append(c + R @ lp)
                nn = np.abs(lp / s); ax = int(np.argmax(nn))                      # Projektion nach Hauptachse (Scan in Echtmass)
                uu, vv = [(1, 2), (0, 2), (0, 1)][ax]
                ru.append((float(lp[uu]) + c[0] * 0.37, float(lp[vv]) + c[2] * 0.41))
            P.append(row); UV.append(ru)
        M.gitter(mat, P, UV, hint=None)


def baue_bruch(var, zust, out):
    w = BRUCH[var]; nm = "ls_block_sperre_bruchstein_%s_%dx1%s" % (var, w, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(nm.replace("_" + zust, "").encode()) if zust != "heil" else zlib.crc32(nm.encode()))
    rng_z = np.random.default_rng(zlib.crc32(nm.encode()))
    mats = [PH.mat("concrete_wall_007", 1.0, name="ls_bruchstein_a_%s" % zust, n=1024, metal=0.0, tint=(150, 146, 138), dunkel=0.95 - 0.08 * (zust != "heil"), rough_add=0.1),
            PH.mat("concrete_wall_006", 1.0, name="ls_bruchstein_b_%s" % zust, n=1024, metal=0.0, tint=(160, 150, 132), dunkel=0.9 - 0.08 * (zust != "heil"), rough_add=0.1),
            PH.mat("concrete_layers_02", 1.0, name="ls_bruchstein_c_%s" % zust, n=1024, metal=0.0, dunkel=0.92, rough_add=0.1)]
    if zust != "heil":
        mats = [PH.mat(p, 1.0, name="ls_bruchstein_%s_%s" % ("abc"[i], zust), n=1024, metal=0.0, tint=t, dunkel=0.82, rough_add=0.15,
                       rost_von="rusty_metal_02", rost=0.0) for i, (p, t) in enumerate((("concrete_wall_007", (140, 140, 126)), ("concrete_wall_006", (150, 144, 122)), ("concrete_layers_02", None)))]
    st_ = stahl(); M = Mesh()
    n_un = 3 if w == 2 else 5; teile = []
    for k in range(n_un):                                                          # untere Reihe: grosse Brocken
        cx = -w / 2 + (k + 0.5) * w / n_un + rng.uniform(-0.08, 0.08)
        s = np.array((w / n_un * 0.55 * rng.uniform(0.85, 1.05), rng.uniform(0.26, 0.36), rng.uniform(0.3, 0.42)))
        teile.append((np.array((cx, s[1] * 0.85, rng.uniform(-0.06, 0.06))), s))
    for k in range(n_un - 1):                                                      # obere Reihe in den Luecken
        cx = -w / 2 + (k + 1) * w / n_un + rng.uniform(-0.1, 0.1)
        s = np.array((rng.uniform(0.25, 0.38), rng.uniform(0.2, 0.3), rng.uniform(0.22, 0.32)))
        teile.append((np.array((cx, 0.55 + s[1] * 0.6, rng.uniform(-0.1, 0.1))), s))
    if zust in ("beschaedigt", "zerstoert"):                                       # Brocken herausgebrochen/abgerutscht: obere fallen vor die Reihe (in der Zelle)
        nweg = 1 if zust == "beschaedigt" else 2
        for k in range(nweg):
            c, s = teile.pop(len(teile) - 1 - k)
            teile.append((np.array((c[0], s[1] * 0.75, rng.choice([-1, 1]) * (0.5 - s[2] - 0.02))), s * np.array((1, 0.85, 0.9))))
    for i, (c, s) in enumerate(teile):
        yaw = rng.uniform(-0.25, 0.25); tilt = rng.uniform(-0.08, 0.08)
        R = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]]) @ \
            np.array([[1, 0, 0], [0, math.cos(tilt), -math.sin(tilt)], [0, math.sin(tilt), math.cos(tilt)]])
        brocken(M, mats[i % 3], c, s, rng, R)
        if i % 3 == 0 and zust in ("beschaedigt", "zerstoert"):                                          # Bewehrung aus Betonbrocken
            for _ in range(2):
                p0 = c + np.array((rng.uniform(-s[0], s[0]) * 0.6, s[1] * 0.6, rng.uniform(-0.1, 0.1)))
                p1 = p0 + np.array((rng.uniform(-0.15, 0.15), rng.uniform(0.08, 0.2), rng.uniform(-0.1, 0.1)))
                M.tube(st_, tuple(p0), tuple(p1), 0.007, segs=6, col=False)
        M.cols.append(("box", (c[0] - s[0], c[0] + s[0], max(0.0, c[1] - s[1]), c[1] + s[1], max(-0.5, c[2] - s[2]), min(0.5, c[2] + s[2]))))
    M.einpassen((-w / 2, 0.0, -0.5), (w / 2, 1.0, 0.5), rand=0.01)
    extras = dict(funktion="statisch", block_masse=[w, 1, 1], lage="mitte", zustand=zust, variante=var, familie="sperre_bruchstein",
                  textur_quelle="cc0:concrete_wall_007 + concrete_wall_006 + concrete_layers_02 (Poly Haven)", quellen=["Poly Haven CC0"],
                  vorlage="BlenderKit Nr 15 Broken stone roadblock (cc_zero, nur Anregung, Eigenbau <8k)", braucht_strom=False, strom_fallback="keiner", verbrauch_w=0)
    os.environ["LS_COLNAME"] = "-colonly"
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); fam = _arg(2, ["sperre", "bruchstein"]); log = []
    if "sperre" in fam:
        for v in _arg(3, list(SPERRE)):
            for l in _arg(4, LAGEN):
                for z in _arg(5, ZUSTAENDE):
                    r = baue_sperre(v, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    if "bruchstein" in fam:
        for v in _arg(3, list(BRUCH)) if fam == ["bruchstein"] else list(BRUCH):
            for z in _arg(5, ZUSTAENDE):
                r = baue_bruch(v, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    json.dump(log, open(os.path.join(OUT, "p54_log.json"), "w"), indent=1)
