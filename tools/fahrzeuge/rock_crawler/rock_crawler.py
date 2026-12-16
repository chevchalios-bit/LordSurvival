"""LordSurvival – Rock-Crawler (Rohrrahmen-Buggy), parametrischer Nachbau in Blender (bpy, Blender 4.2 bis 5.x).

Eigenes Design nach Lords Fotos (Rohrrahmen-Buggy mit Alu-Haut, 42-Zoll-Reifen, Beadlock-Felgen).
Keine Marken, keine Logos, keine Schrift.

Aufruf (Blender):  blender -b -P rock_crawler.py -- [Optionen]
Aufruf (bpy-Modul): python rock_crawler.py [Optionen]
  --aus <ordner>            Zielordner (Standard: ./rock_crawler_aus)
  --varianten heil,verwittert,beschaedigt,wrack   (Standard: alle vier)
  --set name=wert           Parameter überschreiben, mehrfach möglich (z. B. --set reifen_d=1.12 --set federweg=0.40)
  --render                  Vorschaubilder (Cycles) je Variante
  --proben 48               Render-Samples
  --nur_blend               nur .blend speichern, kein GLB
  --textur 1024             Kantenlänge der erzeugten Texturen

Ergebnis je Variante: rock_crawler_<variante>.glb (LOD0 + Kollision), _lod1.glb, _lod2.glb, .blend,
dazu rock_crawler_daten.json (Drehpunkte, Anlenkpunkte, Federwege, Massen – Grundlage für die Fahrphysik).

Koordinaten (Blender): +Y vorn, +Z oben, +X rechts, Boden z=0, Ursprung Mitte zwischen den Achsen.
In Godot (glTF): vorn = −Z, oben = +Y.

Knoten (Namen fest, für den Fahrzeug-Code):
  RockCrawler (Wurzel) ─ Fahrgestell ─ Rahmen, Karosserie, Motor, Innenraum, Lichter …, Lenkrad (lokal Z = Säulenachse),
                                       Tuer_L/R (Ursprung Scharnier, lokal Z = Scharnierachse),
                                       Lenker_<achse>_<pos> (Ursprung Rahmenauge; zielt auf Achsauge),
                                       Feder_<rad>_Koerper (Ursprung oberes Auge, lokal Z zeigt zum unteren Auge),
                                       Antriebswelle_V/H (Ursprung Verteilergetriebe, lokal Z zum Achsflansch)
                     ─ Achse_V / Achse_H (Ursprung Achsmitte; Verschränkung um lokal Y, Hub entlang Z)
                         ─ Lenkung_VL/VR (Ursprung Achsschenkelbolzen, lokal Z = Lenkachse) ─ Rad_VL/VR
                         ─ Rad_HL/HR (bei Hinterachslenkung über Lenkung_HL/HR)
                         ─ Feder_<rad>_Kolben (Ursprung unteres Auge, lokal Z zum oberen Auge)
                         ─ Feder_<rad>_Spirale (Ursprung unterer Federteller, lokal Z Federachse → in Z skalieren)
  Rad_* : Ursprung = Radmitte, lokal X = Drehachse.
  Marker: Sitz_Fahrer, Sitz_Beifahrer (Sitzfläche, Blick +Y), Licht_* (Scheinwerferpunkte), Hand_Lenkrad_L/R.
"""
import bpy, bmesh, math, os, sys, json, time, random
import numpy as np
from mathutils import Vector as V, Matrix, Quaternion

# ───────────────────────────── Parameter ─────────────────────────────
P = dict(
    radstand=2.80,          # m
    spur=2.06,              # Radmitte zu Radmitte (Reifen stehen ganz außerhalb der Wanne)
    reifen_d=1.17,          # 46 Zoll
    reifen_b=0.43,          # 17 Zoll
    felge_zoll=17.0,
    felge_breite=0.229,     # 9 Zoll
    profil_teilung=20,      # Profilblöcke je Umlauf
    profil_tiefe=0.032,        # echte Profiltiefe ~1,25 Zoll
    federweg=0.34,          # Gesamtfederweg am Rad
    ausfeder_anteil=0.55,   # Anteil Ausfederweg in Ruhelage
    vorn_ueberhang=0.40,     # Karosserie-Nase vor der Vorderachse (Reifen steht vor)
    hinten_ueberhang=0.26,
    rahmen_unten=0.64,      # Unterkante Kabinenrahmen (Bodenfreiheit Rahmen)
    guertellinie=1.31,
    dachhoehe=1.86,
    tuerlinie=1.08,         # Oberkante Tür (Wanne an der Tür abgesenkt)
    kabine_halb=0.66,       # halbe Kabinenbreite (Rohrmitte)
    rohr_haupt=0.0445,      # 1,75 Zoll DOM
    rohr_neben=0.0381,      # 1,5 Zoll
    rohr_klein=0.0254,      # 1 Zoll
    biegeradius=0.13,
    portalachse=0,          # 1 = Portalachsen (Radmitte tiefer als Achsrohr)
    portal_versatz=0.11,
    hinterachslenkung=1,    # hydraulische Hinterachslenkung wie bei Rock-Buggys üblich
    lenkeinschlag=38.0,     # Grad
    karosserie='weiss',     # weiss (lackiert wie auf den Fotos) | alu
    rahmen_farbe='schwarz', # schwarz (pulverbeschichtet) | roh
    sitzbezug='braun',      # braun | gruen | schwarz
    sitze=2,
    lichtleiste=0,          # 1 = LED-Leiste am Dach (Zubehör)
    antenne=0,              # 1 = Peitschenantenne mit Fahne
    textur=1024,
    seed=7,
    masse_leer=1950.0,      # kg
)

# ───────────────────────────── Hilfen ─────────────────────────────
def sstep(a, b, x):
    t = min(max((x - a) / (b - a), 0.0), 1.0)
    return t * t * (3 - 2 * t)

def lerp(a, b, t):
    return a + (b - a) * t

def perp(d):
    d = d.normalized()
    a = V((0, 0, 1)) if abs(d.z) < 0.9 else V((1, 0, 0))
    u = d.cross(a).normalized()
    return u, d.cross(u).normalized()

def frame_z(origin, z, xhint=None):
    """Matrix mit Ursprung origin und lokaler Z-Achse z."""
    z = z.normalized()
    if xhint is None or abs(xhint.normalized().dot(z)) > 0.95:
        x, y = perp(z)
    else:
        x = (xhint - z * xhint.dot(z)).normalized(); y = z.cross(x)
    m = Matrix.Identity(4)
    for i in range(3):
        m[i][0], m[i][1], m[i][2], m[i][3] = x[i], y[i], z[i], origin[i]
    return m

def frame_x(origin, x, zhint=V((0, 0, 1))):
    x = x.normalized()
    if abs(x.dot(zhint.normalized())) > 0.95: zhint = V((0, 1, 0))
    y = zhint.cross(x).normalized(); z = x.cross(y)
    m = Matrix.Identity(4)
    for i in range(3):
        m[i][0], m[i][1], m[i][2], m[i][3] = x[i], y[i], z[i], origin[i]
    return m

def catmull(pts, n_per=6, closed=False):
    out = []
    k = len(pts)
    rng = range(k) if closed else range(k - 1)
    for i in rng:
        p0 = pts[(i - 1) % k] if (closed or i > 0) else pts[0]
        p1 = pts[i]; p2 = pts[(i + 1) % k]
        p3 = pts[(i + 2) % k] if (closed or i + 2 < k) else pts[-1]
        for j in range(n_per):
            t = j / n_per; t2, t3 = t * t, t * t * t
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3))
    if not closed: out.append(pts[-1])
    return out

def fillet(pts, rad, seg=5):
    """Polylinie mit Biegeradien wie gebogenes Rohr."""
    if len(pts) < 3: return [p.copy() for p in pts]
    out = [pts[0].copy()]
    for i in range(1, len(pts) - 1):
        a, b, c = pts[i - 1], pts[i], pts[i + 1]
        d1 = (b - a); l1 = d1.length; d1.normalize()
        d2 = (c - b); l2 = d2.length; d2.normalize()
        th = math.acos(max(-1, min(1, d1.dot(d2))))
        if th < 0.03:
            out.append(b.copy()); continue
        r = rad
        t = r * math.tan(th / 2)
        tmax = 0.45 * min(l1, l2)
        if t > tmax: t = tmax; r = t / math.tan(th / 2)
        A = b - d1 * t
        nrm = (d2 - d1 * d1.dot(d2)).normalized()
        C = A + nrm * r
        n = max(2, int(seg * th / (math.pi / 2)) + 1)
        for k in range(n + 1):
            ph = th * k / n
            out.append(C + r * (-nrm * math.cos(ph) + d1 * math.sin(ph)))
    out.append(pts[-1].copy())
    return out

# ───────────────────────────── Texturen (numpy, kachelbar) ─────────────────────────────
class Tex:
    def __init__(self, n, seed):
        self.n = n; self.rng = np.random.default_rng(seed)
        f = np.fft.fftfreq(n) * n
        self.kx, self.ky = np.meshgrid(f, f)

    def noise(self, freq, aniso=1.0, ang=0.0):
        w = self.rng.standard_normal((self.n, self.n)).astype(np.float32)
        ca, sa = math.cos(ang), math.sin(ang)
        kx = self.kx * ca + self.ky * sa; ky = -self.kx * sa + self.ky * ca
        k2 = (kx * aniso) ** 2 + ky ** 2
        F = np.fft.fft2(w) * np.exp(-k2 / (freq * freq))
        r = np.real(np.fft.ifft2(F)).astype(np.float32)
        return (r - r.mean()) / (r.std() + 1e-8)

    def fbm(self, f0, oct=5, gain=0.55, aniso=1.0, ang=0.0):
        s = np.zeros((self.n, self.n), np.float32); a = 1.0; tot = 0
        for i in range(oct):
            s += a * self.noise(f0 * 2 ** i, aniso, ang); tot += a; a *= gain
        return s / tot

    def blur(self, img, sigma_px):
        k2 = self.kx ** 2 + self.ky ** 2
        g = np.exp(-k2 * (2 * math.pi ** 2) * (sigma_px / self.n) ** 2 * self.n ** 2 / self.n ** 2)
        return np.real(np.fft.ifft2(np.fft.fft2(img) * g)).astype(np.float32)

    def arcs(self, count, rmin, rmax):
        n = self.n; acc = np.zeros((n, n), np.float32); rng = self.rng
        cx = rng.uniform(0, n, count); cy = rng.uniform(0, n, count)
        rr = rng.uniform(rmin, rmax, count); a0 = rng.uniform(0, 2 * math.pi, count); sw = rng.uniform(1.2, 3.4, count)
        for i in range(count):
            m = int(rr[i] * sw[i] / 0.8) + 2
            t = a0[i] + np.linspace(0, sw[i], m)
            xs = (cx[i] + rr[i] * np.cos(t)).astype(np.int32) % n
            ys = (cy[i] + rr[i] * np.sin(t)).astype(np.int32) % n
            np.add.at(acc, (ys, xs), rng.uniform(0.4, 1.0))
        return acc

    def voronoi_crease(self, cells):
        n = self.n; rng = self.rng
        pts = rng.uniform(0, 1, (cells, cells, 2)).astype(np.float32)
        y, x = np.mgrid[0:n, 0:n].astype(np.float32) * (cells / n)
        ix, iy = np.floor(x).astype(np.int32), np.floor(y).astype(np.int32)
        d1 = np.full((n, n), 9.0, np.float32); d2 = np.full((n, n), 9.0, np.float32)
        for oy in (-1, 0, 1):
            for ox in (-1, 0, 1):
                cx_ = (ix + ox) % cells; cy_ = (iy + oy) % cells
                p = pts[cy_, cx_]
                dx = (ix + ox + p[..., 0]) - x; dy = (iy + oy + p[..., 1]) - y
                d = np.sqrt(dx * dx + dy * dy)
                nd2 = np.where(d < d1, d1, np.minimum(d2, d)); d1 = np.minimum(d1, d); d2 = nd2
        return d2 - d1

def normal_from_h(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * strength
    nz = np.ones_like(h)
    l = np.sqrt(dx * dx + dy * dy + 1)
    return np.stack([(-dx / l) * 0.5 + 0.5, (-dy / l) * 0.5 + 0.5, (nz / l) * 0.5 + 0.5], -1)

def ao_from_h(T, h, k):
    cav = T.blur(h, 6) - h
    return np.clip(1 - np.maximum(cav, 0) * k, 0.55, 1)

def srgb(c):
    return np.array(c, np.float32) / 255.0

def mixc(a, b, m):
    return a * (1 - m[..., None]) + b * m[..., None]

def gen_material_tex(name, n, wear, seed):
    """liefert (albedo HxWx3 sRGB, normal HxWx3, orm HxWx3), Kachelgröße in m."""
    T = Tex(n, seed)
    one = np.ones((n, n), np.float32)
    rust_m = np.clip((T.fbm(4, 6) * 0.9 + T.noise(40) * 0.25 - (1.6 - 1.9 * wear)) * 1.6, 0, 1) if wear > 0 else 0 * one
    dust = np.clip(T.fbm(3, 4) * 0.5 + 0.5, 0, 1) * wear
    scratch = np.clip(T.arcs(int(250 * wear) + 1, n * 0.2, n * 0.9) * 0.0 + T.noise(300, aniso=0.02, ang=0.4) - 2.6 + wear, 0, 1)
    rust_c = mixc(np.broadcast_to(srgb((112, 52, 24)), (n, n, 3)), np.broadcast_to(srgb((150, 82, 40)), (n, n, 3)), np.clip(T.fbm(12, 4) * 0.5 + 0.5, 0, 1))
    if name == 'stahl_roh':      # blankes Rohr, Walzhaut, leicht fleckig
        tile = 0.6
        mill = T.fbm(3, 5) * 0.5 + 0.5
        base = mixc(np.broadcast_to(srgb((92, 94, 98)), (n, n, 3)), np.broadcast_to(srgb((62, 64, 70)), (n, n, 3)), np.clip(mill, 0, 1))
        base = base * (1 + 0.04 * T.noise(200, aniso=0.15))[..., None]
        rough = 0.42 + 0.12 * mill + 0.05 * T.noise(120)
        metal = one * 0.95; h = T.noise(250) * 0.15
        rm = rust_m * (0.8 if wear < 0.9 else 1.0)
        base = mixc(base, rust_c, rm); rough = lerp(rough, 0.88, rm); metal = lerp(metal, 0.15, rm); h += rm * T.fbm(60, 3) * 0.8
    elif name == 'alu_blech':    # geschliffenes Alu mit Wirbelschliff
        tile = 0.9
        sw = T.blur(T.arcs(int(9000 * n / 1024), n * 0.05, n * 0.13), 0.7)
        sw = np.clip(sw / (np.percentile(sw, 99.5) + 1e-6), 0, 1)
        blot = T.fbm(2, 4) * 0.5 + 0.5
        g = 196 + 8 * (sw - 0.5) - 10 * blot
        base = np.stack([g, g + 1.5, g + 3.5], -1) / 255.0
        rough = 0.30 + 0.10 * sw + 0.06 * blot
        metal = one; h = sw * 0.10 + T.noise(300) * 0.04
        ox = np.clip((T.fbm(14, 5) * 0.7 + T.noise(90) * 0.3) * 0.8 - 0.9 + 1.3 * wear, 0, 1) * 0.75   # Oxidation: weißlich-grau, matt, feinfleckig
        base = mixc(base, np.broadcast_to(srgb((172, 172, 165)), (n, n, 3)), ox * 0.6)
        grime = np.clip(T.fbm(8, 5) * 0.5 + 0.5, 0, 1) * wear
        base = base * (1 - 0.18 * grime)[..., None]
        rough = lerp(rough, 0.75, np.maximum(ox, grime)); metal = lerp(metal, 0.6, ox)
    elif name == 'lack_weiss':   # Pulverlack weiß, Orangenhaut
        tile = 0.8
        base = np.broadcast_to(srgb((226, 226, 220)), (n, n, 3)).copy() * (1 - 0.015 * T.fbm(4, 4))[..., None]
        rough = 0.38 + 0.03 * T.noise(80); metal = 0 * one; h = T.noise(180) * 0.12
        chip = np.clip((T.fbm(10, 5) * 1.2 + T.noise(90) * 0.4 - (2.1 - 2.0 * wear)) * 3, 0, 1) if wear > 0 else 0 * one
        under = mixc(np.broadcast_to(srgb((170, 172, 175)), (n, n, 3)), rust_c, np.clip(rust_m * 1.5, 0, 1))
        base = mixc(base, under, chip); rough = lerp(rough, 0.6, chip); metal = lerp(metal, 0.7 * (1 - rust_m), chip); h -= chip * 0.6
        base = base * (1 - 0.35 * dust * np.clip(T.fbm(8, 4) + 0.3, 0, 1))[..., None]
    elif name == 'pulver_schwarz':
        tile = 0.5
        base = np.broadcast_to(srgb((24, 24, 25)), (n, n, 3)).copy() * (1 + 0.05 * T.fbm(6, 4))[..., None]
        rough = 0.55 + 0.05 * T.noise(100); metal = 0 * one; h = T.noise(220) * 0.2
        chip = np.clip((T.fbm(9, 5) + T.noise(80) * 0.3 - (2.2 - 2.2 * wear)) * 3, 0, 1) if wear > 0 else 0 * one
        base = mixc(base, mixc(np.broadcast_to(srgb((110, 110, 112)), (n, n, 3)), rust_c, np.clip(rust_m * 2, 0, 1)), chip)
        rough = lerp(rough, 0.8, chip); metal = lerp(metal, 0.5, chip); h -= chip * 0.5
    elif name in ('gummi', 'gummi_tief'):     # gummi_tief = Karkasse in den Profillücken (dunkler)
        tile = 0.35
        base = np.broadcast_to(srgb((10, 10, 11) if name == 'gummi_tief' else (17, 17, 18)), (n, n, 3)).copy() * (1 + 0.06 * T.fbm(10, 4))[..., None]
        rough = 0.80 + 0.04 * T.noise(60); metal = 0 * one; h = T.noise(400) * 0.03 + T.fbm(30, 3) * 0.03
        fade = wear * 0.9
        base = base * (1 + 1.6 * fade * np.clip(T.fbm(4, 4) * 0.5 + 0.7, 0, 1))[..., None]
        if wear > 0.5:
            cr = np.clip(1 - np.abs(T.fbm(14, 4, aniso=0.3)) * 18, 0, 1) * (wear - 0.5) * 2
            h -= cr * 0.8; base = base * (1 - 0.4 * cr)[..., None]
    elif name == 'alu_guss':     # gegossen/gedreht (Felgenhorn, Deckel)
        tile = 0.35
        lathe = T.noise(500, aniso=0.01)
        base = np.broadcast_to(srgb((205, 207, 210)), (n, n, 3)).copy() * (1 + 0.03 * lathe)[..., None]
        rough = 0.24 + 0.05 * lathe + 0.04 * T.fbm(6, 3); metal = one; h = lathe * 0.08
        ox = np.clip(T.fbm(6, 5) - 1.0 + 1.6 * wear, 0, 1)
        base = mixc(base, np.broadcast_to(srgb((150, 150, 142)), (n, n, 3)), ox * 0.8); rough = lerp(rough, 0.7, ox)
    elif name == 'guss_dunkel':  # Gunmetal Felgenstern, Motorblock
        tile = 0.35
        g = T.fbm(20, 4)
        base = np.broadcast_to(srgb((58, 60, 62)), (n, n, 3)).copy() * (1 + 0.06 * g)[..., None]
        rough = 0.45 + 0.08 * g; metal = one * 0.85; h = T.noise(350) * 0.25
        base = mixc(base, rust_c * 0.8, rust_m * 0.6); rough = lerp(rough, 0.85, rust_m)
    elif name == 'chrom':
        tile = 0.3
        base = np.broadcast_to(srgb((235, 236, 238)), (n, n, 3)).copy()
        rough = 0.07 + 0.02 * T.noise(80) + 0.25 * np.clip(T.fbm(6, 4) - 1.4 + 2 * wear, 0, 1); metal = one; h = T.noise(400) * 0.02
        pit = np.clip(T.noise(220) - 2.8 + 1.5 * wear, 0, 1) if wear > 0.4 else 0 * one
        base = mixc(base, rust_c, pit); rough = lerp(rough, 0.8, pit)
    elif name == 'eloxal_rot':
        tile = 0.3
        base = np.broadcast_to(srgb((168, 22, 20)), (n, n, 3)).copy() * (1 + 0.03 * T.fbm(8, 3))[..., None]
        rough = 0.32 + 0.04 * T.noise(80); metal = one; h = T.noise(400) * 0.03
        fade = np.clip(T.fbm(5, 4) * 0.5 + 0.5, 0, 1) * wear
        base = mixc(base, np.broadcast_to(srgb((150, 105, 100)), (n, n, 3)), fade * 0.6)
    elif name == 'eloxal_blau':
        tile = 0.3
        base = np.broadcast_to(srgb((28, 70, 160)), (n, n, 3)).copy()
        rough = 0.32 + 0 * one; metal = one; h = T.noise(400) * 0.03
    elif name in ('leder_braun', 'leder_gruen', 'leder_schwarz'):
        tile = 0.25
        cr = T.voronoi_crease(70)
        cr = np.clip(cr / 0.12, 0, 1)
        col = {'leder_braun': (118, 66, 36), 'leder_gruen': (40, 120, 46), 'leder_schwarz': (30, 30, 31)}[name]
        base = np.broadcast_to(srgb(col), (n, n, 3)).copy() * (0.82 + 0.18 * cr)[..., None] * (1 + 0.05 * T.fbm(4, 4))[..., None]
        rough = 0.62 - 0.12 * cr; metal = 0 * one; h = cr * 0.6
        worn = np.clip(T.fbm(3, 5) * 0.8 - 0.9 + 1.4 * wear, 0, 1)
        base = mixc(base, base * 1.35 + 0.05, worn * 0.7); rough = lerp(rough, 0.85, worn)
        base = base * (1 - 0.4 * dust * 0.6)[..., None]
    elif name in ('stoff_schwarz', 'gurt'):
        tile = 0.12 if name == 'gurt' else 0.2
        y, x = np.mgrid[0:n, 0:n].astype(np.float32)
        per = n / 48
        fx = (x % per) / per; fy = (y % per) / per
        cell = ((x // per + y // per) % 2).astype(np.float32)
        h = np.where(cell > 0, np.sin(math.pi * fx), np.sin(math.pi * fy)) * 0.7 + T.noise(300) * 0.1
        col = (30, 30, 32) if name == 'stoff_schwarz' else (150, 18, 16)
        base = np.broadcast_to(srgb(col), (n, n, 3)).copy() * (0.8 + 0.25 * h)[..., None]
        rough = 0.8 + 0.05 * h; metal = 0 * one
        base = base * (1 + 0.5 * dust)[..., None]
    elif name == 'kunststoff_schwarz':
        tile = 0.3
        base = np.broadcast_to(srgb((20, 20, 21)), (n, n, 3)).copy() * (1 + 0.05 * T.fbm(8, 3))[..., None]
        rough = 0.58 + 0.04 * T.noise(150); metal = 0 * one; h = T.noise(300) * 0.15
        base = base * (1 + 2.0 * dust * 0.5)[..., None]
    elif name == 'kuehlernetz':
        tile = 0.25
        y, x = np.mgrid[0:n, 0:n].astype(np.float32)
        fin = np.abs(np.sin(math.pi * x / 4.0))
        tube = (np.sin(2 * math.pi * y / (n / 20)) > 0.75).astype(np.float32)
        h = fin * (1 - tube) * 0.5 + tube * 0.9
        base = np.broadcast_to(srgb((150, 152, 155)), (n, n, 3)).copy() * (0.45 + 0.55 * h)[..., None]
        rough = 0.45 + 0.2 * (1 - h); metal = one * 0.9
        base = base * (1 - 0.6 * dust)[..., None]
    else:
        raise KeyError(name)
    if name not in ('lack_weiss',):
        base = base * (1 - 0.25 * dust * np.clip(T.fbm(7, 4) + 0.2, 0, 1))[..., None]
        rough = rough + 0.15 * dust
    base = np.clip(base, 0, 1); rough = np.clip(rough, 0.03, 1); metal = np.clip(metal, 0, 1)
    nrm = normal_from_h(h.astype(np.float32), 2.0)
    ao = ao_from_h(T, h, 0.6)
    orm = np.stack([ao, rough, metal], -1)
    return base.astype(np.float32), nrm.astype(np.float32), orm.astype(np.float32), tile

TEX_MATS = ['stahl_roh', 'alu_blech', 'lack_weiss', 'pulver_schwarz', 'gummi', 'gummi_tief', 'alu_guss', 'guss_dunkel', 'chrom',
            'eloxal_rot', 'eloxal_blau', 'leder_braun', 'leder_gruen', 'leder_schwarz', 'stoff_schwarz', 'gurt', 'kunststoff_schwarz', 'kuehlernetz']
TILE = {}
WEAR = {'heil': 0.0, 'verwittert': 0.35, 'beschaedigt': 0.6, 'wrack': 1.0}

def make_image(name, arr, colorspace, path):
    n = arr.shape[0]
    img = bpy.data.images.new(name, n, n, alpha=False)
    rgba = np.concatenate([arr, np.ones((n, n, 1), np.float32)], -1)
    img.colorspace_settings.name = colorspace      # vor den Pixeln setzen, sonst wird der Puffer verworfen
    img.pixels.foreach_set(rgba.ravel()); img.update()
    img.filepath_raw = path; img.file_format = 'PNG'
    img.save()
    return img

def get_gltf_group():
    g = bpy.data.node_groups.get('glTF Material Output')
    if g: return g
    g = bpy.data.node_groups.new('glTF Material Output', 'ShaderNodeTree')
    g.interface.new_socket('Occlusion', in_out='INPUT', socket_type='NodeSocketFloat')
    g.nodes.new('NodeGroupInput')
    return g

MATS = {}

def build_materials(variant, texdir):
    """alle Materialien für eine Variante; Texturen werden einmal je Abnutzungsstufe erzeugt (Cache auf Platte)."""
    MATS.clear()
    wear = WEAR[variant]; n = P['textur']
    tag = {0.0: 'w0', 0.35: 'w1', 0.6: 'w2', 1.0: 'w3'}[wear]
    os.makedirs(texdir, exist_ok=True)
    seed = P['seed'] * 100
    for i, m in enumerate(TEX_MATS):
        base = os.path.join(texdir, f'{m}_{tag}')
        if os.path.exists(base + '_albedo.png'):
            imgs = [bpy.data.images.load(base + s, check_existing=True) for s in ('_albedo.png', '_normal.png', '_orm.png')]
            imgs[0].colorspace_settings.name = 'sRGB'; imgs[1].colorspace_settings.name = 'Non-Color'; imgs[2].colorspace_settings.name = 'Non-Color'
            TILE[m] = json.load(open(base + '.json'))['tile']
        else:
            a, nr, o, tile = gen_material_tex(m, n, wear, seed + i)
            TILE[m] = tile
            imgs = [make_image(f'{m}_{tag}_albedo', a, 'sRGB', base + '_albedo.png'),
                    make_image(f'{m}_{tag}_normal', nr, 'Non-Color', base + '_normal.png'),
                    make_image(f'{m}_{tag}_orm', o, 'Non-Color', base + '_orm.png')]
            json.dump({'tile': tile}, open(base + '.json', 'w'))
        MATS[m] = pbr_material(m, *imgs, vcol=(variant != 'heil'))
    # untexturierte Sondermaterialien
    MATS['glas'] = simple_material('glas', (0.85, 0.88, 0.9, 1), 0.04, 0.0, alpha=0.28)
    MATS['glas_rot'] = simple_material('glas_rot', (0.75, 0.04, 0.03, 1), 0.08, 0.0, alpha=0.75)
    MATS['glas_orange'] = simple_material('glas_orange', (0.95, 0.45, 0.02, 1), 0.08, 0.0, alpha=0.75)
    MATS['led_weiss'] = simple_material('led_weiss', (1, 1, 1, 1), 0.3, 0.0, emit=(1.0, 0.97, 0.9), strength=6.0)
    MATS['led_rot'] = simple_material('led_rot', (0.9, 0.05, 0.03, 1), 0.3, 0.0, emit=(1.0, 0.05, 0.02), strength=4.0)
    MATS['reflektor'] = simple_material('reflektor', (0.92, 0.92, 0.93, 1), 0.05, 1.0)
    MATS['messing'] = simple_material('messing', (0.80, 0.62, 0.30, 1), 0.3, 1.0)
    MATS['karosserie'] = MATS['alu_blech'] if P['karosserie'] == 'alu' else MATS['lack_weiss']
    MATS['rahmen'] = MATS['stahl_roh'] if P['rahmen_farbe'] == 'roh' else MATS['pulver_schwarz']
    MATS['sitz'] = MATS['leder_' + P['sitzbezug']]

def pbr_material(name, a, nrm, orm, vcol=False):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links
    bs = N.get('Principled BSDF')
    ta = N.new('ShaderNodeTexImage'); ta.image = a; ta.location = (-700, 300)
    tn = N.new('ShaderNodeTexImage'); tn.image = nrm; tn.location = (-700, -300)
    to = N.new('ShaderNodeTexImage'); to.image = orm; to.location = (-700, 0)
    sp = N.new('ShaderNodeSeparateColor'); sp.location = (-400, 0)
    nm = N.new('ShaderNodeNormalMap'); nm.location = (-400, -300)
    L.new(to.outputs['Color'], sp.inputs['Color'])
    L.new(sp.outputs['Green'], bs.inputs['Roughness'])
    L.new(sp.outputs['Blue'], bs.inputs['Metallic'])
    L.new(tn.outputs['Color'], nm.inputs['Color'])
    L.new(nm.outputs['Normal'], bs.inputs['Normal'])
    if vcol:
        ca = N.new('ShaderNodeVertexColor'); ca.layer_name = 'Col'; ca.location = (-700, 600)
        mx = N.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.location = (-300, 400)
        mx.inputs['Factor'].default_value = 1.0
        L.new(ta.outputs['Color'], mx.inputs[6]); L.new(ca.outputs['Color'], mx.inputs[7])
        L.new(mx.outputs[2], bs.inputs['Base Color'])
    else:
        L.new(ta.outputs['Color'], bs.inputs['Base Color'])
    g = N.new('ShaderNodeGroup'); g.node_tree = get_gltf_group(); g.location = (0, -400)
    L.new(sp.outputs['Red'], g.inputs['Occlusion'])
    return m

def simple_material(name, col, rough, metal, alpha=1.0, emit=None, strength=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    bs = m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value = col
    bs.inputs['Roughness'].default_value = rough
    bs.inputs['Metallic'].default_value = metal
    if alpha < 1:
        bs.inputs['Alpha'].default_value = alpha
        try: m.surface_render_method = 'BLENDED'
        except Exception: pass
        try: m.blend_method = 'BLEND'
        except Exception: pass
    if emit:
        bs.inputs['Emission Color'].default_value = (*emit, 1)
        bs.inputs['Emission Strength'].default_value = strength
    return m

# ───────────────────────────── Geometrie-Bauer ─────────────────────────────
class Teil:
    """sammelt Geometrie in Weltkoordinaten; erzeugt am Ende ein Objekt mit Ursprung origin_m."""
    alle = {}

    def __init__(self, name, origin_m=None, parent=None, gruppe='haupt'):
        self.name = name; self.bm = bmesh.new(); self.uv = self.bm.loops.layers.uv.new('UVMap')
        self.mats = []; self.M = origin_m or Matrix.Identity(4); self.parent = parent; self.gruppe = gruppe
        Teil.alle[name] = self

    def mi(self, mat):
        if mat not in self.mats: self.mats.append(mat)
        return self.mats.index(mat)

    def add(self, src, mat, uv='box', smooth=True, tile=None, fix_normals=True):
        """src = temporäres bmesh in Weltkoordinaten (wird freigegeben)."""
        src.verts.index_update()
        if fix_normals:
            try: bmesh.ops.recalc_face_normals(src, faces=list(src.faces))
            except Exception: pass
        idx = self.mi(mat); t = tile or TILE.get(mat, 0.5)
        vm = [self.bm.verts.new(v.co) for v in src.verts]
        suv = src.loops.layers.uv.get('uv') if uv == 'keep' else None
        for f in src.faces:
            try:
                nf = self.bm.faces.new([vm[v.index] for v in f.verts])
            except ValueError:
                continue
            nf.material_index = idx; nf.smooth = smooth
            if suv is not None:
                for l0, l1 in zip(f.loops, nf.loops): l1[self.uv].uv = l0[suv].uv / t
            else:
                nrm = f.normal; ax = max(range(3), key=lambda i: abs(nrm[i]))
                a, b = [(1, 2), (0, 2), (0, 1)][ax]
                for l1 in nf.loops:
                    c = l1.vert.co; l1[self.uv].uv = (c[a] / t, c[b] / t)
        src.free()

    def build(self, coll):
        me = bpy.data.meshes.new(self.name)
        self.bm.normal_update()
        self.bm.to_mesh(me); self.bm.free()
        me.transform(self.M.inverted())
        for m in self.mats: me.materials.append(MATS[m])
        o = bpy.data.objects.new(self.name, me); coll.objects.link(o)
        o.matrix_world = self.M
        try: me.set_sharp_from_angle(angle=math.radians(32))
        except Exception: pass
        o['gruppe'] = self.gruppe
        return o

def T(name):
    return Teil.alle[name]

# primitive → temporäres bmesh (Weltkoordinaten)
def bm_new(uv=False):
    b = bmesh.new()
    if uv: b.loops.layers.uv.new('uv')
    return b

SEG = [1.0]   # Segment-Faktor für verdeckte/kleine Baugruppen (Motor, Innenraum, Lichter) – spart Dreiecke ohne Silhouettenverlust

def sg(n, lo=6):
    return n if SEG[0] >= 1.0 else max(lo, int(round(n * SEG[0])))

def p_sweep(path, radius, segs=14, closed=False, caps=True, profile=None, twist_ref=None, uvlen=True):
    """Rohr/Profil entlang path. radius: Zahl oder Liste. profile: Liste (x,y) normiert statt Kreis."""
    segs = sg(segs, 4) if profile is None else segs
    b = bm_new(uv=True); uvl = b.loops.layers.uv['uv']
    n = len(path)
    rads = radius if isinstance(radius, (list, tuple)) else [radius] * n
    tans = []
    for i in range(n):
        if closed: d = path[(i + 1) % n] - path[i - 1]
        elif i == 0: d = path[1] - path[0]
        elif i == n - 1: d = path[-1] - path[-2]
        else: d = path[i + 1] - path[i - 1]
        tans.append(d.normalized() if d.length > 1e-9 else V((0, 0, 1)))
    u0, _ = perp(tans[0])
    if twist_ref is not None:
        u0 = (twist_ref - tans[0] * twist_ref.dot(tans[0])).normalized()
    us = [u0]
    for i in range(1, n):
        q = tans[i - 1].rotation_difference(tans[i])
        u = q @ us[-1]; u = (u - tans[i] * u.dot(tans[i])).normalized(); us.append(u)
    prof = profile or [(math.cos(2 * math.pi * k / segs), math.sin(2 * math.pi * k / segs)) for k in range(segs)]
    m = len(prof)
    rings = []; L = [0.0]
    for i in range(1, n): L.append(L[-1] + (path[i] - path[i - 1]).length)
    for i in range(n):
        t = tans[i]; u = us[i]; w = t.cross(u)
        r = rads[i]
        rings.append([b.verts.new(path[i] + r * (px * u + py * w)) for (px, py) in prof])
    circ = 2 * math.pi * (sum(rads) / len(rads))
    rng = range(n) if closed else range(n - 1)
    for i in rng:
        j = (i + 1) % n
        for k in range(m):
            k2 = (k + 1) % m
            f = b.faces.new([rings[i][k], rings[i][k2], rings[j][k2], rings[j][k]])
            v0, v1 = L[i], (L[j] if j > i else L[-1] + (path[0] - path[-1]).length)
            uu = [k / m * circ, (k + 1) / m * circ, (k + 1) / m * circ, k / m * circ]
            vv = [v0, v0, v1, v1]
            for l, a_, c_ in zip(f.loops, uu, vv): l[uvl].uv = (a_, c_)
    if caps and not closed:
        for ring, flip in ((rings[0], True), (rings[-1], False)):
            vs = list(reversed(ring)) if flip else ring
            f = b.faces.new(vs)
            for l in f.loops:
                c = l.vert.co; l[uvl].uv = (c.x + c.z, c.y)
    return b

def p_tube(p0, p1, r, segs=14, caps=True):
    return p_sweep([p0, p1], r, segs, caps=caps)

def p_cone(p0, p1, r0, r1, segs=10):
    return p_sweep([p0, p1], [r0, r1], segs)

def p_lathe(profile, center, axis, segs=48, closed_prof=False, twist=None):
    """profile: Liste (r, a) – r Radius, a Lage entlang axis. Rotationskörper, UV: u=Umfang, v=Profil-Bogenlänge."""
    segs = sg(segs)
    b = bm_new(uv=True); uvl = b.loops.layers.uv['uv']
    ax = axis.normalized(); u, w = perp(ax)
    if twist is not None: u = (twist - ax * twist.dot(ax)).normalized(); w = ax.cross(u)
    rings = []
    for k in range(segs):
        ang = 2 * math.pi * k / segs; d = u * math.cos(ang) + w * math.sin(ang)
        rings.append([b.verts.new(center + ax * a + d * r) for (r, a) in profile])
    s = [0.0]
    for i in range(1, len(profile)):
        s.append(s[-1] + math.hypot(profile[i][0] - profile[i - 1][0], profile[i][1] - profile[i - 1][1]))
    np_ = len(profile)
    rng = range(np_) if closed_prof else range(np_ - 1)
    rmean = sum(p[0] for p in profile) / np_
    for k in range(segs):
        k2 = (k + 1) % segs
        for i in rng:
            i2 = (i + 1) % np_
            try:
                f = b.faces.new([rings[k][i], rings[k2][i], rings[k2][i2], rings[k][i2]])
            except ValueError:
                continue
            uu = [k / segs, (k + 1) / segs, (k + 1) / segs, k / segs]
            vv = [s[i], s[i], s[i2] if i2 > i else s[-1], s[i2] if i2 > i else s[-1]]
            for l, a_, c_ in zip(f.loops, uu, vv): l[uvl].uv = (a_ * 2 * math.pi * rmean, c_)
    bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-6)
    return b

def p_box(center, size, rot=None, bevel=0.0, bseg=1):
    b = bm_new()
    bmesh.ops.create_cube(b, size=1.0)
    for v in b.verts: v.co = V((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    if bevel > 0:
        bmesh.ops.bevel(b, geom=list(b.edges), offset=bevel, segments=bseg, affect='EDGES', profile=0.5)
    M = (rot.to_4x4() if rot is not None else Matrix.Identity(4))
    for v in b.verts: v.co = center + (M @ v.co)
    return b

def p_box_m(M, size, bevel=0.0, bseg=1):
    b = bm_new(); bmesh.ops.create_cube(b, size=1.0)
    for v in b.verts: v.co = V((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    if bevel > 0: bmesh.ops.bevel(b, geom=list(b.edges), offset=bevel, segments=bseg, affect='EDGES', profile=0.5)
    for v in b.verts: v.co = M @ v.co
    return b

def p_sphere(c, r, seg=12, ring=8, scale=(1, 1, 1)):
    seg, ring = sg(seg), sg(ring, 4)
    b = bm_new()
    bmesh.ops.create_uvsphere(b, u_segments=seg, v_segments=ring, radius=r)
    for v in b.verts: v.co = c + V((v.co.x * scale[0], v.co.y * scale[1], v.co.z * scale[2]))
    return b

def p_hex(p, axis, r, h):
    return p_sweep([p, p + axis.normalized() * h], r, segs=6)

def p_torus(c, axis, R, r, seg=32, segr=8):
    ax = axis.normalized(); u, w = perp(ax)
    path = [c + R * (u * math.cos(2 * math.pi * k / seg) + w * math.sin(2 * math.pi * k / seg)) for k in range(seg)]
    return p_sweep(path, r, segr, closed=True)

def p_plate(M, outline, thick, holes=()):
    """ebenes Blech: outline/holes 2D (u,v) in Matrix M (u=X, v=Y, Dicke entlang Z). Über Kurvenfüllung (Löcher möglich)."""
    cu = bpy.data.curves.new('tmp_plate', 'CURVE'); cu.dimensions = '2D'; cu.fill_mode = 'BOTH'
    cu.extrude = thick / 2; cu.resolution_u = 1
    for poly in [outline] + list(holes):
        sp = cu.splines.new('POLY'); sp.points.add(len(poly) - 1)
        for i, (x, y) in enumerate(poly): sp.points[i].co = (x, y, 0, 1)
        sp.use_cyclic_u = True
    ob = bpy.data.objects.new('tmp_plate', cu); bpy.context.scene.collection.objects.link(ob)
    dg = bpy.context.evaluated_depsgraph_get()
    me = ob.evaluated_get(dg).to_mesh()
    b = bm_new(); b.from_mesh(me)
    ob.evaluated_get(dg).to_mesh_clear(); bpy.data.objects.remove(ob); bpy.data.curves.remove(cu)
    for v in b.verts: v.co = M @ v.co
    return b

def grid_split(b, step, axes=(0, 1, 2)):
    """Blech in Raster schneiden (für Beulen und Eckfarben)."""
    for ax in axes:
        cs = [v.co[ax] for v in b.verts]
        lo, hi = min(cs), max(cs)
        k = math.floor(lo / step) + 1
        while k * step < hi:
            no = V((0, 0, 0)); no[ax] = 1
            co = V((0, 0, 0)); co[ax] = k * step
            bmesh.ops.bisect_plane(b, geom=list(b.verts) + list(b.edges) + list(b.faces), plane_co=co, plane_no=no, dist=1e-5)
            k += 1
    return b

def p_surface(fn, nu, nv, thick, closed_u=False):
    """Fläche fn(u,v)->Vector, u,v in [0,1], als Blech mit Dicke (Normale numerisch)."""
    b = bm_new(uv=True); uvl = b.loops.layers.uv['uv']
    P0 = [[fn(i / nu, j / nv) for j in range(nv + 1)] for i in range(nu + 1)]
    def nrm(i, j):
        i0, i1 = max(i - 1, 0), min(i + 1, nu); j0, j1 = max(j - 1, 0), min(j + 1, nv)
        return (P0[i1][j] - P0[i0][j]).cross(P0[i][j1] - P0[i][j0]).normalized()
    top = [[b.verts.new(P0[i][j]) for j in range(nv + 1)] for i in range(nu + 1)]
    bot = [[b.verts.new(P0[i][j] - nrm(i, j) * thick) for j in range(nv + 1)] for i in range(nu + 1)]
    def q(vs, flip=False):
        f = b.faces.new(list(reversed(vs)) if flip else vs)
        for l in f.loops:
            c = l.vert.co; l[uvl].uv = (c.x + c.y * 0.3, c.z + c.y)
        return f
    for i in range(nu):
        for j in range(nv):
            q([top[i][j], top[i + 1][j], top[i + 1][j + 1], top[i][j + 1]])
            q([bot[i][j], bot[i + 1][j], bot[i + 1][j + 1], bot[i][j + 1]], True)
    for i in range(nu):
        q([top[i][0], bot[i][0], bot[i + 1][0], top[i + 1][0]])
        q([top[i][nv], bot[i][nv], bot[i + 1][nv], top[i + 1][nv]], True)
    for j in range(nv):
        q([top[0][j], top[0][j + 1], bot[0][j + 1], bot[0][j]])
        q([top[nu][j], top[nu][j + 1], bot[nu][j + 1], bot[nu][j]], True)
    bmesh.ops.recalc_face_normals(b, faces=b.faces)
    return b, P0

def p_weld(points_closed, r=0.0032, ripples=8):
    n = len(points_closed)
    rads = [r * (1 + 0.28 * abs(math.sin(math.pi * ripples * k / n))) for k in range(n)]
    return p_sweep(points_closed, rads, segs=3, closed=True)

def p_rivet(p, nrm, r=0.0045):
    b = bm_new(); u, w = perp(nrm)
    prof = [(r, 0.0), (r * 0.92, r * 0.35), (r * 0.6, r * 0.7), (0.0001, r * 0.8)]
    return p_lathe(prof[1:], p, nrm, segs=6)

def mirror_x(v):
    return V((-v.x, v.y, v.z))

# ───────────────────────────── Maße ─────────────────────────────
G = {}

def masse():
    R = P['reifen_d'] / 2; G['R'] = R
    G['yF'] = P['radstand'] / 2; G['yR'] = -P['radstand'] / 2
    G['xw'] = P['spur'] / 2
    G['y_front'] = G['yF'] + P['vorn_ueberhang']; G['y_rear'] = G['yR'] - P['hinten_ueberhang']
    G['Rr'] = R + 0.035; G['RR'] = 0.07; G['yse'] = G['yF'] + 0.15; G['a_front'] = 0.0;  G['zf'] = P['rahmen_unten']; G['zb'] = P['guertellinie']; G['zd'] = P['dachhoehe']; G['hk'] = P['kabine_halb']
    G['yc_f'] = G['yF'] - 0.75;   # Kabine weiter vorn (Fotos: Windlauf ~0,75 m hinter der Vorderachse)
    G['yh'] = G['yc_f'] - 1.05; G['yc_r'] = G['yh'] - 0.30; G['yB'] = (G['yc_f'] + G['yh']) / 2
    G['z_tuer'] = P['tuerlinie']; G['tuer_v'] = G['yc_f'] - 0.05; G['tuer_h'] = G['yh'] + 0.06
    G['z_achse'] = R + (P['portal_versatz'] if P['portalachse'] else 0.0)  # Achsrohrmitte
    G['x_kp'] = G['xw'] - 0.115           # Achsschenkelbolzen
    G['diff_x'] = 0.10
    G['federweg'] = P['federweg']; G['up'] = P['federweg'] * (1 - P['ausfeder_anteil']); G['down'] = P['federweg'] * P['ausfeder_anteil']

# ───────────────────────────── Rahmen ─────────────────────────────
NODES = {}
TUBES = []

def frame_nodes():
    R, yF, yR = G['R'], G['yF'], G['yR']; yfr, yre = G['y_front'], G['y_rear']
    zf, zb, zd, hk = G['zf'], G['zb'], G['zd'], G['hk']
    ycf, yh, ycr = G['yc_f'], G['yh'], G['yc_r']
    za = G['z_achse']
    def n(name, x, y, z): NODES[name + '.r'] = V((x, y, z)); NODES[name + '.l'] = V((-x, y, z))
    n('LF0', 0.34, yfr - 0.06, za + 0.14)
    n('LF1', 0.37, yF + 0.04, za + 0.29)
    n('LF2', 0.44, yF - 0.42, zf + 0.12)
    n('LC0', hk - 0.02, ycf, zf)
    n('LB', hk - 0.02, G['yB'], zf)
    n('LH', hk - 0.02, yh, zf)
    n('LC1', hk - 0.02, ycr, zf)
    n('LR2', 0.46, yR + 0.42, zf + 0.12)
    n('LR1', 0.40, yR - 0.04, za + 0.31)
    n('LR0', 0.36, yre + 0.06, za + 0.20)
    n('UF0', 0.38, yfr - 0.10, zb - 0.13)
    n('UF1', 0.49, yF - 0.02, zb - 0.06)
    n('UC0', hk, ycf, zb - 0.03)
    n('UH', hk, yh, P['tuerlinie'] - 0.02)
    n('UC1', hk, ycr, zb - 0.03)
    n('UR1', 0.52, yR + 0.02, zb - 0.04)
    n('UR0', 0.42, yre + 0.10, zb - 0.08)
    n('AT', hk - 0.09, ycf - 0.45, zd)
    n('BT', hk - 0.07, yh - 0.03, zd + 0.01)
    n('RM', hk - 0.08, (yh + yR) / 2 + 0.05, zd - 0.01)
    n('CT', hk - 0.11, yR - 0.30, zd - 0.13)     # Dach hinten länger und tiefer (Fotos)
    n('HB', hk - 0.03, yh, zb - 0.02)
    n('S0', hk + 0.11, ycf + 0.10, zf + 0.03)
    n('SM', hk + 0.11, yh, zf + 0.03)
    n('S1', hk + 0.11, ycr - 0.08, zf + 0.03)
    NODES['ST'] = V((0, yfr + 0.10, za + 0.24))
    NODES['STH'] = V((0, yre - 0.08, za + 0.30))
    # Federbeinköpfe auf dem Oberrohr
    for s in ('r', 'l'):
        NODES['SF.' + s] = NODES['UF1.' + s].lerp(NODES['UC0.' + s], 0.30)
        NODES['SR.' + s] = NODES['UR1.' + s].lerp(NODES['UC1.' + s], 0.30)

def frame_tubes():
    r1, r2, r3 = P['rohr_haupt'] / 2, P['rohr_neben'] / 2, P['rohr_klein'] / 2
    side = []
    side += [(['LF0', 'LF1', 'LF2', 'LC0', 'LB', 'LH', 'LC1', 'LR2', 'LR1', 'LR0'], r1)]
    side += [(['UF0', 'UF1', 'SF', 'UC0', 'UH', 'UC1', 'SR', 'UR1', 'UR0'], r1)]
    side += [(['LF0', 'UF0'], r2), (['LF1', 'UF1'], r2), (['LC0', 'UC0'], r1), (['LC1', 'UC1'], r1),
             (['LR1', 'UR1'], r2), (['LR0', 'UR0'], r2)]
    side += [(['UC0', 'AT'], r1), (['AT', 'BT', 'RM', 'CT'], r1), (['CT', 'UR0'], r1), (['LH', 'UH', 'HB', 'BT'], r1),
             (['UC1', 'RM'], r2)]
    side += [(['LF2', 'UF1'], r2), (['LR2', 'UR1'], r2), (['LF2', 'SF'], r3)]
    side += [(['S0', 'SM', 'S1'], r1), (['LC0', 'S0'], r2), (['LC1', 'S1'], r2), (['LH', 'SM'], r2)]
    for pts, r in side:
        for s in ('r', 'l'):
            TUBES.append(([p + '.' + s for p in pts], r))
    cross = [('AT', r1), ('BT', r2), ('CT', r1), ('UC0', r1), ('LC0', r1), ('LB', r1), ('LH', r1), ('LC1', r1),
             ('LF0', r1), ('UF0', r1), ('LR0', r1), ('UR0', r1), ('UC1', r2), ('HB', r1), ('LF2', r2), ('LR2', r2)]
    for nme, r in cross:
        TUBES.append(([nme + '.l', nme + '.r'], r))
    TUBES.append((['LF0.l', 'ST', 'LF0.r'], r1))
    TUBES.append((['UF0.l', 'ST'], r2)); TUBES.append((['UF0.r', 'ST'], r2))
    TUBES.append((['LR0.l', 'STH', 'LR0.r'], r1))
    TUBES.append((['LH.l', 'HB.r'], r2))
    TUBES.append((['AT.l', 'BT.r'], r3)); TUBES.append((['AT.r', 'BT.l'], r3))

def host_at(node, exclude):
    """Rohr, das durch node läuft (für Schweißnaht): Richtung + Radius."""
    for k, (pts, r) in enumerate(TUBES):
        if k == exclude: continue
        if node in pts[1:-1]:
            i = pts.index(node)
            d = (NODES[pts[i + 1]] - NODES[pts[i - 1]]).normalized()
            return ('rohr', d, r)
    return None

def saddle(node_p, a, rt, host):
    """Schnittkurve Rohr (Richtung a, Radius rt) mit Wirtsrohr/Kugel → Punkte der Naht."""
    kind, b, rh = host
    u, w = perp(a); pts = []
    for k in range(6):
        th = 2 * math.pi * k / 6; off = rt * (u * math.cos(th) + w * math.sin(th))
        def f(s):
            q = node_p + a * s + off
            if kind == 'rohr':
                d = q - node_p; return (d - b * d.dot(b)).length - rh
            return (q - node_p).length - rh
        lo, hi = 0.0, 0.4
        if f(lo) > 0 or f(hi) < 0: return None
        for _ in range(22):
            m = (lo + hi) / 2
            if f(m) < 0: lo = m
            else: hi = m
        pts.append(node_p + a * hi + off * 1.06)
    return pts

def build_frame(teil):
    frame_nodes(); frame_tubes()
    rad = P['biegeradius']
    ends = {}
    for k, (pts, r) in enumerate(TUBES):
        P_ = [NODES[p] for p in pts]
        path = fillet(P_, rad)
        teil.add(p_sweep(path, r, segs=10, caps=True), 'rahmen', uv='keep')
        for end, nb in ((pts[0], pts[1]), (pts[-1], pts[-2])):
            ends.setdefault(end, []).append((k, (NODES[nb] - NODES[end]).normalized(), r))
    # Schweißnähte + Knotenkugeln
    welds = Teil.alle['Rahmen_Naehte']
    for node, lst in ends.items():
        p = NODES[node]
        hosts = [host_at(node, k) for (k, a, r) in lst]
        if all(h is None for h in hosts):
            rs = max(r for (_, _, r) in lst) * 1.04
            teil.add(p_sphere(p, rs, 12, 8), 'rahmen')
            for (k, a, r) in lst:
                if r < rs * 0.98:
                    s = saddle(p, a, r, ('kugel', None, rs))
                    if s: welds.add(p_weld(s), 'rahmen')
            continue
        for (k, a, r), h in zip(lst, hosts):
            if h is None: continue
            s = saddle(p, a, r, h)
            if s: welds.add(p_weld(s), 'rahmen')
    # Knotenbleche an wichtigen Knoten
    gus = [('LC0', 'UC0', 'LB'), ('LC1', 'UC1', 'LH'), ('UC0', 'AT', 'UH'), ('AT', 'UC0', 'BT'), ('BT', 'HB', 'RM'),
           ('CT', 'UR0', 'RM'), ('UF1', 'LF1', 'UF0'), ('UR1', 'LR1', 'UR0'), ('LH', 'UH', 'LB'), ('UH', 'HB', 'UC0')]
    for a_, b_, c_ in gus:
        for s in ('r', 'l'):
            gusset(teil, NODES[a_ + '.' + s], NODES[b_ + '.' + s], NODES[c_ + '.' + s], 0.11)
    for nm in ('BT', 'AT', 'CT'):
        gusset(teil, NODES[nm + '.r'], NODES[nm + '.l'], NODES[('RM' if nm != 'AT' else 'BT') + '.r'], 0.10)
        gusset(teil, NODES[nm + '.l'], NODES[nm + '.r'], NODES[('RM' if nm != 'AT' else 'BT') + '.l'], 0.10)

def gusset(teil, p, q1, q2, L, t=0.003):
    a = (q1 - p).normalized(); b = (q2 - p).normalized()
    nrm = a.cross(b)
    if nrm.length < 0.2: return
    nrm.normalize()
    ang = math.acos(max(-1, min(1, a.dot(b))))
    if ang > math.radians(135): return
    pts = [p, p + a * L]
    for k in range(1, 6):     # hohle Kante (Blech mit Bogenkante)
        t_ = k / 6
        q = (p + a * L).lerp(p + b * L, t_)
        q = q.lerp(p, 0.32 * math.sin(math.pi * t_))
        pts.append(q)
    pts.append(p + b * L)
    bb = bm_new()
    top = [bb.verts.new(x + nrm * t / 2) for x in pts]; bot = [bb.verts.new(x - nrm * t / 2) for x in pts]
    bb.faces.new(top); bb.faces.new(list(reversed(bot)))
    for i in range(len(pts)):
        j = (i + 1) % len(pts)
        bb.faces.new([top[i], bot[i], bot[j], top[j]])
    bmesh.ops.recalc_face_normals(bb, faces=bb.faces)
    teil.add(bb, 'stahl_roh', smooth=False)

def tab_pair(teil, c, axis, base_dir, L=0.07, w=0.065, gap=0.052, t=0.005, mat='stahl_roh', bolt=True):
    """Doppellasche mit Bolzen: c = Bolzenmitte, axis = Bolzenachse, base_dir = Richtung zum Rahmen."""
    ax = axis.normalized(); bd = (base_dir - ax * base_dir.dot(ax)).normalized(); side = ax.cross(bd)
    out = []
    for k in range(9):
        a = math.pi * k / 8
        out.append((-math.cos(a) * w / 2, -math.sin(a) * w / 2))
    out += [(w / 2, L), (-w / 2, L)]
    out = [(x, y) for (x, y) in out]
    for sgn in (-1, 1):
        M = Matrix.Identity(4)
        o = c + ax * sgn * (gap / 2 + t / 2)
        for i in range(3): M[i][0], M[i][1], M[i][2], M[i][3] = side[i], bd[i], ax[i], o[i]
        teil.add(p_plate(M, out, t, holes=[]), mat, smooth=False)
    if bolt:
        teil.add(p_tube(c - ax * (gap / 2 + t + 0.012), c + ax * (gap / 2 + t + 0.018), 0.008, 10), 'chrom')
        teil.add(p_hex(c - ax * (gap / 2 + t + 0.009), -ax, 0.013, 0.009), 'chrom')
        teil.add(p_hex(c + ax * (gap / 2 + t), ax, 0.013, 0.011), 'chrom')

# ───────────────────────────── Räder ─────────────────────────────
def tire_profile():
    R = G['R']; H = P['profil_tiefe']; Rc = R - H; Wb = P['reifen_b'] / 2
    rim_r = P['felge_zoll'] * 0.0254 / 2
    fw = P['felge_breite'] / 2
    ctrl = [(0.0, Rc), (Wb * 0.42, Rc - 0.002), (Wb * 0.88, Rc - 0.008), (Wb * 0.99, Rc - 0.030), (Wb * 1.03, Rc - 0.068),
            (Wb * 1.045, Rc - 0.12), (Wb * 1.03, (Rc + rim_r) / 2 + 0.03), (Wb * 0.96, rim_r + 0.08), (fw + 0.025, rim_r + 0.042),
            (fw + 0.012, rim_r + 0.028), (fw + 0.004, rim_r + 0.012)]
    pts = catmull([V((x, r, 0)) for (x, r) in ctrl], 2)
    half = [(p.x, p.y) for p in pts]
    s = [0.0]
    for i in range(1, len(half)): s.append(s[-1] + math.hypot(half[i][0] - half[i - 1][0], half[i][1] - half[i - 1][1]))
    return half, s

def prof_at(half, s_arr, s):
    """Punkt (x, r) + Normale (nx, nr) auf dem Profil bei Bogenlänge s (s>=0, +x-Seite)."""
    s = min(max(s, 0.0), s_arr[-1] - 1e-6)
    i = max(0, min(len(s_arr) - 2, np.searchsorted(s_arr, s) - 1))
    t = (s - s_arr[i]) / (s_arr[i + 1] - s_arr[i])
    x = lerp(half[i][0], half[i + 1][0], t); r = lerp(half[i][1], half[i + 1][1], t)
    dx = half[i + 1][0] - half[i][0]; dr = half[i + 1][1] - half[i][1]; l = math.hypot(dx, dr)
    return x, r, -dr / l, dx / l      # Normale nach außen (Fehler bis v8: zeigte nach innen, Stollen steckten in der Karkasse)

def build_tire(teil, c, axis_out, mat='gummi', flat=0.0, seed=0):
    """Reifen mit echtem Profil. axis_out: Radachse nach außen. flat>0: platter Reifen (m Einsinken)."""
    half, s_arr = tire_profile(); R = G['R']; H = P['profil_tiefe']
    ax = axis_out.normalized(); up = V((0, 0, 1)); fwd = up.cross(ax).normalized() if abs(ax.z) < 0.9 else V((0, 1, 0))
    # Karkasse (Lathe)
    full = [(-x, r) for (x, r) in reversed(half)] + [(x, r) for (x, r) in half[1:]]
    full_ra = [(r, x) for (x, r) in full]
    segs = 32
    def place(x, r, ang):
        return c + ax * x + (up * math.cos(ang) + fwd * math.sin(ang)) * r
    b = p_lathe(full_ra, c, ax, segs=segs, twist=up)
    teil.add(b, 'gummi_tief' if mat == 'gummi' else mat, uv='keep')   # Karkasse/Lücken dunkler als die Stollen → Profiltiefe sichtbar
    # Profilblöcke
    Np = P['profil_teilung']; dph = 2 * math.pi / Np
    Rc = R - H
    s_sh = None
    for i in range(len(half)):
        if half[i][1] < Rc - 0.05: s_sh = s_arr[i]; break
    s_sh = s_sh or 0.2
    def hgt(s):
        if s <= s_sh: return H
        return lerp(H, 0.014, sstep(s_sh + 0.05, s_sh + 0.17, s))
    lugs = []   # (s0, s1, ph0, ph1, skew, hscale)
    # Grobes Sumpfprofil: wenige große Blöcke, breite tiefe Lücken (~45 % Hohlraum), Schulterblöcke schräg
    # Sumpfprofil: Blöcke ~30 % des Umfangs je Reihe, dazwischen breite tiefe Lücken (Fotos)
    lugs.append((0.010, 0.074, 0.08, 0.37, 0.04, 1.0))          # Mittelblock (zwei versetzte Reihen)
    lugs.append((0.088, s_sh + 0.095, 0.56, 0.87, 0.06, 1.0))   # Schulterblock, über die Schulter gezogen
    lugs.append((s_sh + 0.060, s_sh + 0.190, 0.12, 0.40, 0.0, 1.0))  # Flankenstollen
    rng = random.Random(seed)
    bb = bm_new(uv=True); uvl = bb.loops.layers.uv['uv']
    def P3(s_signed, ph, h):
        x, r, nx, nr = prof_at(half, s_arr, abs(s_signed))
        if s_signed < 0: x, nx = -x, -nx
        return place(x + nx * h, r + nr * h, ph)
    for k in range(Np):
        for side in (1, -1):
            off = 0.0 if side == 1 else 0.5
            for (s0, s1, p0, p1, skew, hs) in lugs:
                ns = max(2, int((s1 - s0) / 0.05)); nphi = 2
                def ph_of(fu, fs):
                    return (k + off + lerp(p0, p1, fu) + skew * fs) * dph
                top = []; per = []
                for i in range(nphi + 1):
                    row = []
                    for j in range(ns + 1):
                        fs = j / ns; s = lerp(s0, s1, fs)
                        h = hgt(s) * hs - (0.003 if j in (0, ns) or i in (0, nphi) else 0.0)
                        row.append(bb.verts.new(P3(side * s, ph_of(i / nphi, fs), h)))
                    top.append(row)
                for i in range(nphi):
                    for j in range(ns):
                        vs = [top[i][j], top[i + 1][j], top[i + 1][j + 1], top[i][j + 1]]
                        if side < 0: vs.reverse()
                        f = bb.faces.new(vs)
                        for l in f.loops: l[uvl].uv = (l.vert.co.x * 3 + l.vert.co.y, l.vert.co.z * 3)
                # Rand nach unten (leicht ausgestellt)
                ring = [top[i][0] for i in range(nphi + 1)] + [top[nphi][j] for j in range(1, ns + 1)] + \
                       [top[i][ns] for i in range(nphi - 1, -1, -1)] + [top[0][j] for j in range(ns - 1, 0, -1)]
                prm = [(i, 0) for i in range(nphi + 1)] + [(nphi, j) for j in range(1, ns + 1)] + \
                      [(i, ns) for i in range(nphi - 1, -1, -1)] + [(0, j) for j in range(ns - 1, 0, -1)]
                cu, cs = (nphi / 2), (ns / 2)
                bots = []
                for (i, j) in prm:
                    fu = i / nphi + (i - cu) / nphi * 0.05; fs = j / ns + (j - cs) / ns * 0.03
                    s = lerp(s0, s1, fs)
                    bots.append(bb.verts.new(P3(side * s, ph_of(fu, fs), -0.004)))
                m = len(ring)
                bf = bb.faces.new(list(reversed(bots)) if side > 0 else bots)      # Boden: Block geschlossen
                for l in bf.loops: l[uvl].uv = (0, 0)
                for q in range(m):
                    vs = [ring[q], bots[q], bots[(q + 1) % m], ring[(q + 1) % m]]
                    if side < 0: vs.reverse()
                    f = bb.faces.new(vs)
                    for l in f.loops: l[uvl].uv = (l.vert.co.x * 3 + l.vert.co.y, l.vert.co.z * 3)
    bmesh.ops.recalc_face_normals(bb, faces=bb.faces)
    if flat > 0:
        for b_ in (bb,):
            for v in b_.verts:
                d = v.co - c; dz = d.dot(up)
                if dz < -(R - flat - 0.15):
                    t = sstep(-(R - flat - 0.15), -R, dz)
                    v.co += up * (flat * t)
                    lat = d.dot(ax); v.co += ax * (lat * 0.25 * t)
    teil.add(bb, mat, uv='keep')
    if flat > 0:   # Karkasse auch platt drücken
        tb = teil.bm
        for v in tb.verts:
            d = v.co - c
            if d.length < R + 0.05 and abs(d.dot(ax)) < 0.25:
                dz = d.dot(up)
                if dz < -(R - flat - 0.15):
                    t = sstep(-(R - flat - 0.15), -R, dz); v.co += up * (flat * t) + ax * (d.dot(ax) * 0.25 * t)

def build_wheel(teil, c, axis_out, variant, flat=0.0, seed=0):
    ax = axis_out.normalized(); up = V((0, 0, 1))
    rim_r = P['felge_zoll'] * 0.0254 / 2; fw = P['felge_breite'] / 2
    # Felgenbett (Lathe, geschlossenes Profil mit Wandstärke)
    pr = [(rim_r + 0.022, -fw - 0.004), (rim_r + 0.024, -fw + 0.006), (rim_r + 0.004, -fw + 0.012), (rim_r, -fw + 0.03),
          (rim_r - 0.012, -fw + 0.05), (rim_r - 0.022, -0.02), (rim_r - 0.022, 0.03), (rim_r - 0.008, fw - 0.045), (rim_r, fw - 0.02),
          (rim_r + 0.002, fw + 0.004)]
    inner = [(r - 0.007, a) for (r, a) in reversed(pr)]
    teil.add(p_lathe(pr + inner, c, ax, segs=32, closed_prof=True, twist=up), 'alu_guss', uv='keep')
    # Beadlock-Ring außen + Schrauben
    ring_in, ring_out = rim_r - 0.004, rim_r + 0.044
    ra = fw + 0.004
    rp = [(ring_in, ra), (ring_out - 0.004, ra), (ring_out, ra + 0.004), (ring_out, ra + 0.012), (ring_out - 0.005, ra + 0.017),
          (ring_in + 0.006, ra + 0.017), (ring_in, ra + 0.012)]
    teil.add(p_lathe(rp, c, ax, segs=32, closed_prof=True, twist=up), 'alu_guss', uv='keep')
    u, w = perp(ax)
    nb = 20
    for k in range(nb):
        a = 2 * math.pi * (k + 0.5) / nb; d = u * math.cos(a) + w * math.sin(a)
        p = c + ax * (ra + 0.017) + d * (ring_in + ring_out) / 2
        teil.add(p_hex(p, ax, 0.0072, 0.006), 'chrom')
    # Felgenstern: 8 Doppelspeichen als Blech mit Fenstern, nach außen gewölbt
    r_hub = 0.092; r_out = rim_r - 0.016
    holes = []
    nsp = 8
    for k in range(nsp):
        a0 = 2 * math.pi * k / nsp + 0.06; a1 = 2 * math.pi * (k + 1) / nsp - 0.06
        win = []
        for t in np.linspace(0, 1, 7):
            a = lerp(a0 + 0.10, a1 - 0.10, t); win.append(((r_out - 0.018) * math.cos(a), (r_out - 0.018) * math.sin(a)))
        for t in np.linspace(1, 0, 5):
            a = lerp(a0 + 0.22, a1 - 0.22, t); win.append(((r_hub + 0.028) * math.cos(a), (r_hub + 0.028) * math.sin(a)))
        holes.append(win)
    outer = [(r_out * math.cos(2 * math.pi * k / 40), r_out * math.sin(2 * math.pi * k / 40)) for k in range(40)]
    M = frame_z(c + ax * 0.03, ax, up)
    disc = p_plate(M, outer, 0.024, holes=holes)
    for v in disc.verts:     # Wölbung: außen weiter nach außen
        d = v.co - c; rr = (d - ax * d.dot(ax)).length
        v.co += ax * (0.045 * sstep(r_hub, r_out, rr) - 0.012 * sstep(r_out * 0.95, r_out, rr))
    teil.add(disc, 'alu_guss')
    # Nabe, Radmuttern, Kappe
    teil.add(p_lathe([(0.0001, 0.09), (0.04, 0.088), (0.055, 0.075), (0.062, 0.04), (0.095, 0.035), (0.095, 0.02)], c, ax, segs=32, twist=up), 'guss_dunkel', uv='keep')
    for k in range(8):
        a = 2 * math.pi * k / 8; d = u * math.cos(a) + w * math.sin(a)
        p = c + ax * 0.035 + d * 0.0826
        teil.add(p_hex(p, ax, 0.012, 0.022), 'chrom')
        teil.add(p_cone(p + ax * 0.022, p + ax * 0.03, 0.009, 0.004, 8), 'chrom')
    teil.add(p_lathe([(0.0001, 0.105), (0.03, 0.103), (0.038, 0.095), (0.04, 0.085)], c, ax, segs=24, twist=up), 'pulver_schwarz', uv='keep')
    # Ventil
    vp = c + ax * 0.01 + w * (rim_r - 0.01)
    teil.add(p_tube(vp, vp + ax * 0.03 + w * 0.01, 0.004, 8), 'gummi')
    if variant != 'wrack_ohne_reifen':
        build_tire(teil, c, ax, flat=flat, seed=seed)
    # Bremsscheibe (dreht mit)
    rot = c - ax * 0.055
    teil.add(p_lathe([(0.09, -0.012), (0.165, -0.012), (0.165, 0.012), (0.09, 0.012)], rot, ax, segs=32, closed_prof=True, twist=up), 'stahl_roh', uv='keep')
    teil.add(p_lathe([(0.06, -0.01), (0.095, -0.012), (0.095, 0.05), (0.06, 0.05)], rot, ax, segs=24, closed_prof=True, twist=up), 'guss_dunkel', uv='keep')

# ───────────────────────────── Achsen + Fahrwerk ─────────────────────────────
LINKS = []; SHOCKS = []; DATA = {}

def heim(teil, p, d, axis, mat='chrom'):
    """Gelenkkopf (Uniball) bei p, Schaft Richtung d, Bolzenachse axis."""
    teil.add(p_lathe([(0.0001, -0.014), (0.026, -0.014), (0.030, -0.009), (0.030, 0.009), (0.026, 0.014), (0.0001, 0.014)], p, axis, segs=12, twist=d), mat, uv='keep')
    teil.add(p_sphere(p, 0.017, 8, 6), 'chrom')
    teil.add(p_cone(p + axis.normalized() * 0.014, p + axis.normalized() * 0.026, 0.016, 0.010, 10), 'chrom')
    teil.add(p_cone(p - axis.normalized() * 0.014, p - axis.normalized() * 0.026, 0.016, 0.010, 10), 'chrom')
    teil.add(p_tube(p + d * 0.026, p + d * 0.075, 0.0125, 12), mat)
    teil.add(p_hex(p + d * 0.075, d, 0.02, 0.014), 'chrom')

def link(name, a, b, r=0.0254, axis_a=None, axis_b=None):
    """Lenker als eigenes Objekt (Ursprung a, lokal Z → b)."""
    d = (b - a).normalized()
    t = Teil(name, frame_z(a, d), parent='Fahrgestell', gruppe='fahrwerk')
    axa = axis_a or V((1, 0, 0)); axb = axis_b or axa
    heim(t, a, d, axa); heim(t, b, -d, axb)
    t.add(p_tube(a + d * 0.089, b - d * 0.089, r, 16), 'pulver_schwarz', uv='keep')
    LINKS.append({'name': name, 'rahmen': list(a), 'achse': list(b), 'laenge': (b - a).length})
    return t

def coilover(key, top, bot, L_ride, up, down, axle_teil):
    """Federbein: Körper (oben, Fahrgestell), Kolben (unten, Achse), Spirale (Achse, in Z skalierbar)."""
    d = (bot - top).normalized(); L = (bot - top).length
    body = Teil(f'Feder_{key}_Koerper', frame_z(top, d), parent='Fahrgestell', gruppe='fahrwerk')
    kolben = Teil(f'Feder_{key}_Kolben', frame_z(bot, -d), parent=axle_teil, gruppe='fahrwerk')
    Lc = L - up                     # Blocklänge (voll eingefedert)
    body_len = max(0.28, Lc - 0.13)
    rb = 0.033
    # Kopf: Auge + Kappe (rot eloxiert) + Ausgleichsbehälter
    heim(body, top, d, V((1, 0, 0)), mat='eloxal_rot')
    cap0 = top + d * 0.03
    body.add(p_lathe([(0.0001, 0.0), (0.03, 0.0), (0.042, 0.01), (0.042, 0.045), (0.036, 0.05), (0.0001, 0.05)], cap0, d, segs=24), 'eloxal_rot', uv='keep')
    body.add(p_tube(cap0 + d * 0.05, cap0 + d * (0.05 + body_len), rb, 24), 'alu_guss', uv='keep')
    body.add(p_lathe([(0.0001, 0.0), (0.038, 0.0), (0.038, 0.03), (0.02, 0.04), (0.0001, 0.04)], cap0 + d * (0.05 + body_len), d, segs=24), 'eloxal_rot', uv='keep')
    u, w = perp(d)
    side = (u if u.dot(V((0, -1, 0))) > 0 else -u)
    rc = cap0 + side * 0.075 + d * 0.025
    body.add(p_tube(cap0 + d * 0.025, rc, 0.016, 12), 'eloxal_rot')
    body.add(p_tube(rc, rc + d * 0.20, 0.026, 18), 'alu_guss', uv='keep')
    body.add(p_lathe([(0.0001, 0.0), (0.03, 0.0), (0.03, 0.025), (0.0001, 0.025)], rc + d * 0.20, d, segs=18), 'eloxal_rot', uv='keep')
    # oberer Federteller
    st = cap0 + d * 0.05
    body.add(p_lathe([(rb + 0.002, 0.0), (0.066, 0.0), (0.066, 0.012), (rb + 0.002, 0.012)], st, d, segs=28, closed_prof=True), 'eloxal_rot', uv='keep')
    # Kolben (unten)
    rod_len = L - 0.05 - body_len - 0.05 + 0.10
    heim(kolben, bot, -d, V((1, 0, 0)), mat='eloxal_rot')
    kolben.add(p_tube(bot - d * 0.03, bot - d * rod_len, 0.0111, 16), 'chrom', uv='keep')
    kolben.add(p_lathe([(0.0001, 0.0), (0.03, 0.0), (0.034, 0.02), (0.02, 0.035), (0.0001, 0.035)], bot - d * 0.03, -d, segs=20), 'eloxal_rot', uv='keep')
    kolben.add(p_tube(bot - d * 0.07, bot - d * 0.09, 0.03, 18), 'gummi')      # Anschlagpuffer
    lseat = bot - d * 0.05
    kolben.add(p_lathe([(0.012, 0.0), (0.066, 0.0), (0.066, 0.012), (0.012, 0.012)], lseat, -d, segs=28, closed_prof=True), 'eloxal_rot', uv='keep')
    # Spiralfedern: Haupt + Vorfeder mit Gleitring
    spr = Teil(f'Feder_{key}_Spirale', frame_z(lseat - d * 0.012, -d), parent=axle_teil, gruppe='fahrwerk')
    s0 = lseat - d * 0.012; s1 = st + d * 0.012
    Ls = (s1 - s0).length; dd = (s1 - s0).normalized()
    split = 0.62
    def helix(p0, p1, turns, rc_, rw):
        pts = []; n = int(turns * 8)
        uu, ww = perp(dd)
        for i in range(n + 1):
            t = i / n
            # angelegte Enden: Steigung am Ende flach
            tt = t + 0.04 * math.sin(2 * math.pi * t) * -1
            a = 2 * math.pi * turns * t
            pts.append(p0.lerp(p1, min(max(tt, 0), 1)) + rc_ * (uu * math.cos(a) + ww * math.sin(a)))
        spr.add(p_sweep(pts, rw, segs=6), 'pulver_schwarz', uv='keep')
    pm = s0 + dd * Ls * split
    helix(s0 + dd * 0.008, pm - dd * 0.008, 6.5, 0.052, 0.0078)
    helix(pm + dd * 0.012, s1 - dd * 0.008, 7.5, 0.050, 0.0060)
    spr.add(p_lathe([(0.04, -0.008), (0.063, -0.008), (0.063, 0.012), (0.04, 0.012)], pm, dd, segs=24, closed_prof=True), 'eloxal_blau', uv='keep')
    SHOCKS.append({'rad': key, 'oben': list(top), 'unten': list(bot), 'laenge_ruhe': L, 'laenge_block': Lc, 'laenge_aus': L + down,
                   'einfedern': up, 'ausfedern': down})
    return body, kolben, spr

def build_axle(front, variant):
    yA = G['yF'] if front else G['yR']; za = G['z_achse']; R = G['R']; xw = G['xw']; xk = G['x_kp']
    key = 'V' if front else 'H'
    sg = 1 if front else -1                       # Richtung zur Fahrzeugmitte = -sg in y
    ax_t = Teil(f'Achse_{key}', Matrix.Translation(V((0, yA, R))), parent='Wurzel', gruppe='fahrwerk')
    dx = G['diff_x']
    cen = V((dx, yA, za))
    # Differentialgehäuse
    ax_t.add(p_sphere(cen, 0.15, 24, 16, scale=(0.82, 1.0, 1.0)), 'pulver_schwarz')
    pin_dir = V((0, -sg, 0))
    ax_t.add(p_lathe([(0.09, 0.0), (0.085, 0.10), (0.065, 0.16), (0.06, 0.22)], cen, pin_dir, segs=24), 'pulver_schwarz', uv='keep')
    flange = cen + pin_dir * 0.22
    ax_t.add(p_lathe([(0.0001, 0.0), (0.05, 0.0), (0.05, 0.025), (0.035, 0.03), (0.0001, 0.03)], flange, pin_dir, segs=20), 'stahl_roh', uv='keep')
    # Deckel mit Rippen + Schrauben (Rückseite)
    cov = cen - pin_dir * 0.12
    ax_t.add(p_lathe([(0.0001, 0.0), (0.14, 0.0), (0.145, -0.01), (0.135, -0.03), (0.09, -0.06), (0.0001, -0.07)], cov, pin_dir, segs=40), 'alu_guss', uv='keep')
    u, w = perp(pin_dir)
    for k in range(12):
        a = 2 * math.pi * k / 12; dd = u * math.cos(a) + w * math.sin(a)
        ax_t.add(p_hex(cov + dd * 0.128 - pin_dir * 0.005, -pin_dir, 0.009, 0.008), 'chrom')
    for k in range(-2, 3):
        p = cov - pin_dir * 0.04 + V((0, 0, k * 0.035))
        ax_t.add(p_box(p - pin_dir * 0.02, (0.16 - abs(k) * 0.03, 0.02, 0.008)), 'alu_guss')
    ax_t.add(p_hex(cov - pin_dir * 0.07, -pin_dir, 0.014, 0.012), 'chrom')
    # Achsrohre (dick) + Panzerung unten
    for s in (1, -1):
        x0 = dx + s * 0.12; x1 = s * (xk - 0.07)
        ax_t.add(p_tube(V((x0, yA, za)), V((x1, yA, za)), 0.048, 24), 'pulver_schwarz', uv='keep')
        ax_t.add(p_box(V(((x0 + x1) / 2, yA, za - 0.05)), (abs(x1 - x0) * 0.9, 0.07, 0.012)), 'pulver_schwarz')
        # Achsschenkel / Achsende
        endp = V((s * (xk - 0.05), yA, za))
        ax_t.add(p_lathe([(0.0001, -0.02), (0.07, -0.02), (0.075, 0.0), (0.06, 0.03), (0.0001, 0.03)], endp, V((s, 0, 0)), segs=24), 'pulver_schwarz', uv='keep')
        if P['portalachse']:
            # Portalgehäuse: senkrechter Kasten von Achsrohr bis Radmitte
            pc = V((s * (xk + 0.02), yA, (za + R) / 2))
            ax_t.add(p_box(pc, (0.09, 0.22, za - R + 0.24), bevel=0.03, bseg=3), 'alu_guss')
    # Lenkerlaschen an der Achse
    ll = []
    for s in (1, -1):
        lp = V((s * 0.56, yA - sg * 0.02, za - 0.135))
        tab_pair(ax_t, lp, V((1, 0, 0)), V((0, 0, 1)), L=0.10)
        ll.append(lp)
        up_ = V((dx + s * 0.10, yA - sg * 0.06, za + 0.17))
        tab_pair(ax_t, up_, V((1, 0, 0)), V((0, 0, -1)), L=0.12)
        ll.append(up_)
        sb = V((s * 0.72, yA + sg * 0.0, za - 0.075))
        tab_pair(ax_t, sb, V((0, 1, 0)), V((0, 0, 1)), L=0.08, gap=0.045)
        ll.append(sb)
    # Lenkung je Seite
    steer = front or P['hinterachslenkung']
    kn = {}
    for s, side in ((1, 'R'), (-1, 'L')):
        kp = V((s * xk, yA, R))
        rad_key = key + side
        if steer:
            kt = Teil(f'Lenkung_{rad_key}', frame_z(kp, V((0, 0, 1)), V((1, 0, 0))), parent=f'Achse_{key}', gruppe='fahrwerk')
        else:
            kt = ax_t
        # Achsschenkel (C + Kugelgelenke + Lenkhebel)
        kt.add(p_box(kp + V((s * 0.0, 0, 0)), (0.07, 0.10, 0.20), bevel=0.02, bseg=2), 'pulver_schwarz')
        kt.add(p_tube(kp + V((0, 0, 0.10)), kp + V((0, 0, 0.13)), 0.03, 16), 'pulver_schwarz')
        kt.add(p_tube(kp - V((0, 0, 0.10)), kp - V((0, 0, 0.13)), 0.03, 16), 'pulver_schwarz')
        kt.add(p_tube(kp + V((s * 0.035, 0, 0)), kp + V((s * 0.08, 0, 0)), 0.075, 24), 'guss_dunkel')   # Spindel/Nabe
        arm_end = kp + V((-s * 0.06, sg * 0.17, 0.15))
        if steer:
            kt.add(p_sweep([kp + V((0, 0, 0.13)), kp + V((0, sg * 0.08, 0.15)), arm_end], 0.016, 10), 'pulver_schwarz')
        # Bremssattel
        kt.add(p_box(kp + V((s * 0.06, -sg * 0.12, 0.10)), (0.05, 0.12, 0.07), bevel=0.012, bseg=2), 'eloxal_rot')
        kn[side] = (kt, kp, arm_end)
        # Rad
        wc = V((s * xw, yA, R))
        wt = Teil(f'Rad_{rad_key}', frame_x(wc, V((s, 0, 0))), parent=(f'Lenkung_{rad_key}' if steer else f'Achse_{key}'), gruppe='rad')
        flat = 0.0; missing = False
        if variant == 'wrack' and rad_key == 'VR': flat = 0.16
        if variant == 'beschaedigt' and rad_key == 'HL': flat = 0.06
        _s = SEG[0]; SEG[0] = 1.0
        build_wheel(wt, wc, V((s, 0, 0)), variant, flat=flat, seed=hash(rad_key) % 1000)
        SEG[0] = _s
    # Spurstange + Hydraulikzylinder
    if steer:
        a = kn['L'][2]; b = kn['R'][2]
        sp = Teil(f'Spurstange_{key}', frame_z(a, b - a), parent=f'Achse_{key}', gruppe='fahrwerk')
        heim(sp, a, (b - a).normalized(), V((0, 0, 1))); heim(sp, b, (a - b).normalized(), V((0, 0, 1)))
        sp.add(p_tube(a + (b - a).normalized() * 0.08, b - (b - a).normalized() * 0.08, 0.022, 16), 'stahl_roh', uv='keep')
        clamp = a.lerp(b, 0.62)
        sp.add(p_box(clamp, (0.06, 0.05, 0.06), bevel=0.01), 'pulver_schwarz')
        ram0 = V((-0.30, yA + sg * 0.12, za + 0.10))
        tab_pair(ax_t, ram0 - V((0, 0, 0.03)), V((0, 0, 1)), V((0, -sg, 0)), L=0.08, gap=0.04)
        dr = (clamp - ram0).normalized(); Lr = (clamp - ram0).length
        cyl = Teil(f'Lenkzylinder_{key}', frame_z(ram0, dr), parent=f'Achse_{key}', gruppe='fahrwerk')
        heim(cyl, ram0, dr, V((0, 0, 1)), mat='eloxal_rot')
        cyl.add(p_tube(ram0 + dr * 0.08, ram0 + dr * (Lr * 0.62), 0.034, 20), 'eloxal_rot', uv='keep')
        cyl.add(p_tube(ram0 + dr * (Lr * 0.62), clamp - dr * 0.03, 0.013, 14), 'chrom', uv='keep')
        for t_ in (0.2, 0.55):
            pp = ram0 + dr * (Lr * t_)
            cyl.add(p_sweep([pp + V((0, 0, 0.034)), pp + V((0, sg * -0.05, 0.09)), pp + V((0, sg * -0.25, 0.16))], 0.007, 8), 'gummi')
    return ax_t, ll

def build_suspension(variant):
    for front in (True, False):
        key = 'V' if front else 'H'
        ax_t, ll = build_axle(front, variant)
        sg = 1 if front else -1
        R = G['R']; za = G['z_achse']; zf = G['zf']
        # Lenker: unten lang, oben dreiecksförmig
        for i, s in enumerate((1, -1)):
            side = 'R' if s > 0 else 'L'
            low_axle = ll[i * 3 + 0]; up_axle = ll[i * 3 + 1]; shock_axle = ll[i * 3 + 2]
            low_frame = V((s * 0.52, G['yB'] if front else G['yh'], zf - 0.06))
            up_frame = V((s * 0.36, G['yc_f'] if front else G['yc_r'], zf + 0.10))
            for (nm, a, b) in ((f'Lenker_{key}_U{side}', low_frame, low_axle), (f'Lenker_{key}_O{side}', up_frame, up_axle)):
                link(nm, a, b)
                tab_pair(T('Rahmen'), a, V((1, 0, 0)), V((0, 0, 1)) if nm.endswith('U' + side) else V((0, 0, -1)), L=0.09)
            top_node = NODES[('SF.' if front else 'SR.') + side.lower()]
            top = top_node - V((0, 0, 0.075))
            tab_pair(T('Rahmen'), top, V((0, 1, 0)), V((0, 0, 1)), L=0.07, gap=0.045)
            coilover(key + side, top, shock_axle, (shock_axle - top).length, G['up'], G['down'], f'Achse_{key}')
        # Querträger unter den Lenkerlaschen (Bauch)
    T('Rahmen').add(p_tube(V((-0.62, G['yB'], G['zf'] - 0.06)), V((0.62, G['yB'], G['zf'] - 0.06)), 0.024, 14), 'stahl_roh', uv='keep')
    T('Rahmen').add(p_tube(V((-0.62, G['yh'], G['zf'] - 0.06)), V((0.62, G['yh'], G['zf'] - 0.06)), 0.024, 14), 'stahl_roh', uv='keep')

# ───────────────────────────── Karosserie ─────────────────────────────
def body_ends():
    """Wanne: vorn endet das Blech kurz vor der Vorderachse+, hinten knapp hinter dem Hinterrad (wie auf den Fotos)."""
    return G['yF'] + 0.27, G['y_rear'] - 0.02

def top_z(y):
    """Oberkante der Wanne: Haubenlinie fällt nach vorn ab, an der Tür abgesenkt, Heck gerade."""
    zb, zt = G['zb'], G['z_tuer']
    df, dr = G['tuer_v'], G['tuer_h']
    tf = sstep(df - 0.02, df + 0.26, y)
    tr = sstep(dr + 0.02, dr - 0.55, y) ** 0.8     # langer S-Schwung von der Tür zum Heck (Fotos)
    yfe = body_ends()[0]
    nose = 0.02 * sstep(G['yc_f'] + 0.10, yfe, y) ** 1.3 + 0.05 * sstep(yfe - 0.16, yfe, y) ** 2   # Haube fast waagerecht (Fotos)
    return zt + (zb - zt) * max(tf, tr) - nose

def arch_pts(cy, Rr, a0, a1, n=24):
    R = G['R']
    return [(cy + Rr * math.cos(a), R + Rr * math.sin(a)) for a in np.linspace(a0, a1, n)]

def side_outline():
    """Seitenwand der schmalen Wanne mit hohen Radläufen vorn und hinten (Reifen stehen außerhalb)."""
    R, yR, yF, zb = G['R'], G['yR'], G['yF'], G['zb']
    yfe, yre = body_ends(); zlow = G['zf'] + 0.13
    Rr = G['Rr']
    door_f, door_r, door_b = G['tuer_v'], G['tuer_h'], zlow + 0.06
    RR = G['RR']
    pts = [(y, top_z(y) - RR) for y in np.linspace(G['yse'], yre + RR, 64)]
    pts += [(yre + RR, zb - 0.34)]
    zr = zb - 0.34
    # Hinterer Radlauf: von hinten (Höhe zr) über das Rad bis zur Schwelle (zlow)
    a_r = math.asin(max(-1, min(1, (zr - R) / Rr))); a_l = math.asin(max(-1, min(1, (zlow - R) / Rr)))
    pts += [p for p in arch_pts(yR, Rr, math.pi - a_r, a_l) if p[0] > yre + G['RR'] + 0.01]
    # Schweller bis zum vorderen Radlauf
    y_d = yF - 0.72                               # Fotos: Unterkante läuft schräg von der Nase zum Schweller ~0,7 m hinter der Vorderachse
    pts += [(yR + Rr * math.cos(a_l), zlow), (y_d, zlow)]
    z_n = top_z(G['yse']) - RR - 0.10
    for k in range(1, 12):
        t = k / 12
        pts.append((lerp(y_d, G['yse'], t), lerp(zlow, z_n, t) + 0.05 * math.sin(math.pi * t)))
    out = []
    for p in pts:
        if not out or math.hypot(p[0] - out[-1][0], p[1] - out[-1][1]) > 1e-4: out.append((float(p[0]), float(p[1])))
    return out, (door_f, door_r, door_b)

def build_body(variant):
    kar = T('Karosserie'); niet = T('Karosserie_Nieten')
    R, yF, yR, xw = G['R'], G['yF'], G['yR'], G['xw']
    zb, hk = G['zb'], G['hk']
    x_side = hk + 0.035
    out, (df, dr, db) = side_outline()
    th = 0.0025
    for s in (1, -1):
        M = Matrix.Identity(4)
        # Ebene: lokal X=y, Y=z, Z=x (Blech senkrecht)
        M[0][0], M[0][1], M[0][2], M[0][3] = 0, 0, s, s * x_side
        M[1][0], M[1][1], M[1][2], M[1][3] = 1, 0, 0, 0
        M[2][0], M[2][1], M[2][2], M[2][3] = 0, 1, 0, 0
        hole = door_shear(rounded_rect(dr, df, db, G['z_tuer'] + 0.02, 0.09))
        b = p_plate(M, out, th, holes=[hole])
        grid_split(b, 0.25, axes=(1, 2))
        for v in b.verts:     # leichte Einziehung oben (Tumblehome)
            v.co.x -= s * 0.03 * sstep(G['z_tuer'] - 0.25, zb, v.co.z)
        kar.add(b, 'karosserie', smooth=True)
        # Nieten entlang Umriss
        L = 0.0; prev = None
        for (y, z) in out:
            if prev:
                seg = math.hypot(y - prev[0], z - prev[1]); n = int((L + seg) / 0.11) - int(L / 0.11)
                for k in range(n):
                    t = 1 - (k + 1) * 0.11 / max(seg, 1e-6) if seg > 0 else 0
                L += seg
            prev = (y, z)
        pts = sample_poly(out, 0.20, inset=0.018)
        for (y, z) in pts:
            xx = s * (x_side + th / 2 + 0.0005) - s * 0.03 * sstep(G['z_tuer'] - 0.25, zb, z)
            niet.add(p_rivet(V((xx, y, z)), V((s, 0, 0))), 'alu_guss')
        # Tür (eigenes Objekt, Scharnier vorn)
        door = Teil(f'Tuer_{"R" if s > 0 else "L"}', frame_z(V((s * (x_side + 0.004), df - 0.005, (db + G['z_tuer']) / 2)), V((0, 0, 1)), V((0, -1, 0))),
                    parent='Fahrgestell', gruppe='karosserie')
        d_out = door_shear(rounded_rect(dr + 0.006, df - 0.006, db + 0.006, G['z_tuer'] - 0.004, 0.09))
        Md = Matrix.Identity(4)
        Md[0][0], Md[0][1], Md[0][2], Md[0][3] = 0, 0, s, s * (x_side + 0.004)
        Md[1][0], Md[1][1], Md[1][2], Md[1][3] = 1, 0, 0, 0
        Md[2][0], Md[2][1], Md[2][2], Md[2][3] = 0, 1, 0, 0
        bd = p_plate(Md, d_out, th)
        grid_split(bd, 0.25, axes=(1, 2))
        for v in bd.verts: v.co.x -= s * 0.03 * sstep(G['z_tuer'] - 0.25, zb, v.co.z)
        door.add(bd, 'karosserie')
        # Dunkle Gummikante um die Türöffnung (auf den Fotos deutlich sichtbar)
        tz = lambda z: s * (x_side + 0.002 - 0.03 * sstep(G['z_tuer'] - 0.25, zb, z))
        trim = [V((tz(z), y, z)) for (y, z) in hole]
        kar.add(p_sweep(trim + [trim[0]], 0.009, 6), 'gummi', uv='keep')
        # Türrahmenrohr innen + Scharniere + Riegel
        dpath = [V((s * (x_side - 0.02), y, z)) for (y, z) in door_shear(rounded_rect(dr + 0.04, df - 0.04, db + 0.04, G['z_tuer'] - 0.03, 0.06))]
        door.add(p_sweep(dpath + [dpath[0]], 0.0127, 10), 'stahl_roh', uv='keep')
        for z in (db + 0.09, G['z_tuer'] - 0.10):
            hp = V((s * (x_side + 0.012), df + 0.005, z))
            door.add(p_tube(hp - V((0, 0, 0.035)), hp + V((0, 0, 0.035)), 0.009, 10), 'chrom')
        lp = V((s * (x_side + 0.01), dr + 0.04 + 0.40 * (G['z_tuer'] - (db + G['z_tuer']) / 2 - 0.05), (db + G['z_tuer']) / 2 + 0.05))
        door.add(p_box(lp, (0.02, 0.05, 0.02), bevel=0.005), 'pulver_schwarz')
        for (y, z) in sample_poly(d_out, 0.20, inset=0.016):
            xx = s * (x_side + 0.004 + th / 2 + 0.0005) - s * 0.03 * sstep(G['z_tuer'] - 0.25, zb, z)
            T('Karosserie_Nieten').add(p_rivet(V((xx, y, z)), V((s, 0, 0))), 'alu_guss') if False else door.add(p_rivet(V((xx, y, z)), V((s, 0, 0))), 'alu_guss')
        if variant in ('beschaedigt', 'wrack'):
            pass
    xs_ = lambda z: x_side - 0.03 * sstep(G['z_tuer'] - 0.25, zb, z)    # Außenkante mit Einzug oben
    # Haube: schmal zwischen den Wannenseiten, nach vorn abfallend, Kanten gerollt
    yfe, yre_ = body_ends(); ycf = G['yc_f']
    def hood(u, v):
        y = lerp(ycf + 0.01, yfe, u)
        RR = G['RR']; zt_ = top_z(y); yse = G['yse']
        w_in, w_out = xs_(zt_ - RR) - RR, xs_(zt_ - RR) + 0.012
        f = sstep(yse - 0.08, yse + 0.06, y)                     # vor dem Radlauf: Haube deckt die volle Breite
        t = min(1.0, max(0.0, (y - yse) / (yfe - yse)))
        plan = max(0.0, 1 - t ** 4.0) ** 0.25                   # vorn rund zulaufende Nase (Draufsicht)
        W = max(0.02, lerp(w_in, w_out, f) * plan)
        xa = abs(v); x = v * W
        e = min(0.9, RR / W); q = max(0.0, xa - (1 - e)) / e
        drop = RR * 0.9 * f * (1 - math.sqrt(max(0.0, 1 - q * q)))   # Kante rund nach unten gerollt
        z = zt_ + 0.022 * (1 - xa ** 2) - drop - 0.05 * sstep(0.90, 1.0, u) ** 2
        return V((x, y, z + 0.001))
    fb, F0 = p_surface(lambda u, v: hood(u, 2 * v - 1), 16, 14, 0.0025)
    tgt = Teil('Haube', frame_z(V((0, ycf + 0.02, zb)), V((0, 0, 1))), parent='Fahrgestell', gruppe='karosserie')
    tgt.add(fb, 'karosserie')
    for i in range(1, 17, 2):
        for j in (1, 13):
            p = F0[i][j]; tgt.add(p_rivet(p + V((0, 0, 0.0012)), V((0, 0, 1))), 'alu_guss')
    for s in (1, -1):    # Haubenstifte
        p = F0[13][7 + s * 4]
        tgt.add(p_tube(p, p + V((0, 0, 0.03)), 0.005, 8), 'chrom'); tgt.add(p_torus(p + V((0, 0, 0.034)), V((0, 1, 0)), 0.014, 0.0025, 16, 6), 'chrom')
    # Gerollte Oberkante der Wanne + schwarze Innenkotflügel
    for s in (1, -1):
        RR = G['RR']
        def roll(u, v, y0, y1, s=s):    # Viertelrund oben an der Wanne (Fotos: stark gerundete Oberkante)
            y = lerp(y0, y1, u); th = v * math.pi / 2; zt_ = top_z(y)
            return V((s * (xs_(zt_ - RR) - RR + RR * math.cos(th)), y, zt_ - RR + RR * math.sin(th)))
        for (y0, y1, n_) in ((G['yse'], df, 14), (dr, yre_ + RR, 22)):
            rb_, _ = p_surface(lambda u, v, y0=y0, y1=y1: roll(u, v, y0, y1), n_, 5, 0.0025)
            kar.add(rb_, 'karosserie')
        # Heckecke: senkrechtes Viertelrohr + Kugelachtel oben
        zr_c = zb - 0.34
        def corner(u, v, s=s):
            z = lerp(zr_c, zb - RR, u); ph = v * math.pi / 2
            return V((s * (xs_(z) - RR + RR * math.cos(ph)), yre_ + RR - RR * math.sin(ph), z))
        cb_, _ = p_surface(corner, 6, 5, 0.0025); kar.add(cb_, 'karosserie')
        cx_ = xs_(zb - RR) - RR
        def cap(u, v, s=s):
            th = u * math.pi / 2; ph = v * math.pi / 2
            return V((s * (cx_ + RR * math.cos(th) * math.cos(ph)), yre_ + RR - RR * math.cos(th) * math.sin(ph), zb - RR + RR * math.sin(th)))
        kb_, _ = p_surface(cap, 5, 5, 0.0025); kar.add(kb_, 'karosserie')
    RR = G['RR']; cx_ = xs_(zb - RR) - RR
    def rroll(u, v):
        th = v * math.pi / 2
        return V((lerp(-cx_, cx_, u), yre_ + RR - RR * math.cos(th), zb - RR + RR * math.sin(th)))
    rr_, _ = p_surface(rroll, 12, 5, 0.0025); kar.add(rr_, 'karosserie')
    for s in (1, -1):
        for (cy, front) in ((G['yR'], False),):      # vorn kein Radlauf mehr (schräge Unterkante wie auf den Fotos)
            Rr = G['Rr']; zl = G['zf'] + 0.13
            a_l = math.asin(max(-1, min(1, (zl - G['R']) / Rr)))
            if front:
                a0, a1 = math.pi - a_l, G['a_front']
            else:
                a0, a1 = math.pi - math.asin(max(-1, min(1, (zb - 0.34 - G['R']) / Rr))), a_l
                a0 = min(a0, math.acos(max(-1, min(1, (yre_ - G['yR']) / Rr))))
            def liner(u, v, cy=cy, a0=a0, a1=a1, s=s):
                a = lerp(a0, a1, u)
                return V((s * (x_side - 0.045 - 0.26 * v), cy + Rr * math.cos(a), G['R'] + Rr * math.sin(a)))
            lb, _ = p_surface(liner, 20, 2, 0.002)
            kar.add(lb, 'pulver_schwarz')
    rk = P['rohr_klein'] / 2
    # Hinterer Kotflügel (Fotos): breite Wölbung über dem Hinterrad, unten schwarz, Rad taucht darunter
    Rf = G['R'] + 0.13
    a_lo = math.asin(max(-1, min(1, (G['zf'] + 0.20 - G['R']) / Rf)))
    for s in (1, -1):
        for (rad_, mat_, dz) in ((Rf, 'karosserie', 0.0), (Rf - 0.006, 'pulver_schwarz', 0.0)):
            def flare(u, v, s=s, rad_=rad_):
                a = lerp(a_lo, math.pi - a_lo, u)                   # vorn unten → über das Rad → hinten unten
                w = 0.17 * math.sin(lerp(0.15, math.pi - 0.15, u)) ** 0.5   # Ausstellung oben am breitesten
                x = s * (x_side - 0.02 + (w + 0.02) * v)
                rr = rad_ - 0.05 * v ** 3                           # Außenkante nach unten gerollt
                return V((x, G['yR'] + rr * math.cos(a), G['R'] + rr * math.sin(a)))
            fb_, _ = p_surface(flare, 18, 4, 0.002)
            kar.add(fb_, mat_)
    # Schwarze Schwellerleiste unten an der Wanne (Fotos: dunkles Band unter dem weißen Blech)
    zl_ = G['zf'] + 0.13
    for s in (1, -1):
        y0_, y1_ = G['yF'] - 0.70, G['yR'] + G['Rr'] * math.cos(math.asin(max(-1, min(1, (zl_ - G['R']) / G['Rr'])))) - 0.02
        kar.add(p_box(V((s * (x_side + 0.006), (y0_ + y1_) / 2, zl_ + 0.055)), (0.008, y0_ - y1_, 0.11), bevel=0.003), 'pulver_schwarz')
    # Griffleiter an der B-Säule (Fotos): Parallelholm hinter der Säule mit 4 Sprossen
    for sfx in ('r', 'l'):
        hb, bt = NODES['HB.' + sfx], NODES['BT.' + sfx]
        off = V((0, -0.085, 0))
        p0, p1 = hb.lerp(bt, 0.12), hb.lerp(bt, 0.88)
        T('Rahmen').add(p_sweep(fillet([p0, p0 + off, p1 + off, p1], 0.03), rk, 8), 'rahmen', uv='keep')
        for k in range(1, 5):
            q = p0.lerp(p1, k / 5)
            T('Rahmen').add(p_tube(q, q + off, rk * 0.8, 8), 'rahmen', uv='keep')
    # Schweller-Fachwerk unter der Tür (Zickzack-Rohre wie auf den Fotos)
    rk = P['rohr_klein'] / 2
    for s in (1, -1):
        ys = np.linspace(G['yc_f'] + 0.12, G['yc_r'] - 0.05, 7)
        top = [V((s * (x_side - 0.01), y, G['zf'] + 0.12)) for y in ys]
        bot = [V((s * (x_side + 0.08), y, G['zf'] + 0.02)) for y in ys]
        T('Rahmen').add(p_sweep(top, rk * 1.2, 10), 'rahmen', uv='keep')
        for i in range(len(ys) - 1):
            a_, b_ = (top[i], bot[i + 1]) if i % 2 == 0 else (bot[i], top[i + 1])
            T('Rahmen').add(p_tube(a_, b_, rk, 8), 'rahmen', uv='keep')
    # Windlauf (Spritzwand oben) + Spritzwand
    kar.add(p_box(V((0, ycf - 0.06, zb - 0.002)), (2 * hk + 0.07, 0.14, 0.003)), 'karosserie')
    fw_out = [(-hk + 0.02, G['zf'] + 0.05), (hk - 0.02, G['zf'] + 0.05), (hk - 0.02, zb - 0.01), (-hk + 0.02, zb - 0.01)]
    Mf = Matrix.Identity(4)
    Mf[0][0], Mf[1][0], Mf[2][0] = 1, 0, 0
    Mf[0][1], Mf[1][1], Mf[2][1] = 0, 0, 1
    Mf[0][2], Mf[1][2], Mf[2][2] = 0, -1, 0
    Mf[1][3] = ycf + 0.03
    kar.add(p_plate(Mf, fw_out, 0.002), 'alu_blech')
    # Boden + Unterfahrschutz
    kar.add(p_box(V((0, (ycf + G['yc_r']) / 2, G['zf'] - 0.028)), (2 * hk - 0.04, ycf - G['yc_r'], 0.006)), 'alu_blech')
    kar.add(p_box(V((0, G['yF'] - 0.25, G['zf'] + 0.06)), (0.80, 0.55, 0.008), rot=Matrix.Rotation(math.radians(-8), 3, 'X')), 'alu_blech')
    # Heckblech mit Rückleuchten-Ausschnitten
    yre = G['y_rear'] - 0.02
    zr = zb - 0.34; RR = G['RR']
    xs_r = lambda z: x_side - 0.03 * sstep(G['z_tuer'] - 0.25, zb, z) - RR
    zz = list(np.linspace(zr, zb - RR, 5))
    rear_out = [(-xs_r(zr), zr), (xs_r(zr), zr)] + [(xs_r(z), z) for z in zz[1:]] + [(-xs_r(z), z) for z in reversed(zz[1:])]
    holes = []
    TL = []
    for s in (1, -1):
        for dxl in (0.0,):          # eine große runde Rückleuchte je Seite (Fotos)
            czl = zb - 0.19; cxl = s * (xs_r(czl) - 0.09 - dxl)
            holes.append([(cxl + 0.047 * math.cos(2 * math.pi * k / 24), czl + 0.047 * math.sin(2 * math.pi * k / 24)) for k in range(24)])
            TL.append(V((cxl, yre, czl)))
    Mr = Matrix.Identity(4)
    Mr[0][0], Mr[1][0], Mr[2][0] = 1, 0, 0
    Mr[0][1], Mr[1][1], Mr[2][1] = 0, 0, 1
    Mr[0][2], Mr[1][2], Mr[2][2] = 0, -1, 0
    Mr[1][3] = yre
    rb = p_plate(Mr, rear_out, 0.0025, holes=holes); grid_split(rb, 0.15, axes=(0, 2))
    kar.add(rb, 'karosserie')
    for (x, z) in sample_poly(rear_out, 0.20, inset=0.016):
        niet.add(p_rivet(V((x, yre - 0.0018, z)), V((0, -1, 0))), 'alu_guss')
    # Dachblech
    AT, CT = NODES['AT.r'], NODES['CT.r']
    zr_ = G['zd'] + P['rohr_haupt'] / 2 + 0.002
    RL = sorted([(NODES[k + '.r'].y, NODES[k + '.r'].z) for k in ('AT', 'BT', 'RM', 'CT')])
    def zline(y):   # Dachlinie folgt dem Käfig (hinten abfallend)
        return float(np.interp(y, [p[0] for p in RL], [p[1] for p in RL])) + P['rohr_haupt'] / 2 + 0.002
    def roof(u, v):
        y = lerp(AT.y + 0.04, CT.y - 0.03, u)
        hw = lerp(AT.x, CT.x, u) + 0.015
        x = lerp(-hw, hw, v)
        z = zline(y) + 0.012 * (1 - (2 * v - 1) ** 2) - 0.03 * sstep(0.9, 1.0, abs(2 * v - 1)) - 0.03 * sstep(0.0, 0.04, -u + 0.04)
        return V((x, y, z))
    rb2, R0 = p_surface(roof, 24, 14, 0.0025)
    roof_t = Teil('Dach', Matrix.Translation(V((0, (AT.y + CT.y) / 2, zr_))), parent='Fahrgestell', gruppe='karosserie')
    roof_t.add(rb2, 'karosserie')
    for i in range(0, 25, 2):
        for j in (1, 13):
            roof_t.add(p_rivet(R0[i][j] + V((0, 0, 0.0012)), V((0, 0, 1))), 'alu_guss')
    return TL

def door_shear(pts):
    """Türöffnung wie auf den Fotos: Vorderkante senkrecht, Hinterkante nach unten schräg nach vorn."""
    df, dr, zt = G['tuer_v'], G['tuer_h'], G['z_tuer']
    return [(y + max(0.0, zt - z) * 0.40 * max(0.0, (df - y) / (df - dr)), z) for (y, z) in pts]

def rounded_rect(y0, y1, z0, z1, r, n=6):
    pts = []
    for (cy, cz, a0) in ((y1 - r, z0 + r, -math.pi / 2), (y1 - r, z1 - r, 0), (y0 + r, z1 - r, math.pi / 2), (y0 + r, z0 + r, math.pi)):
        for k in range(n + 1):
            a = a0 + (math.pi / 2) * k / n
            pts.append((cy + r * math.cos(a), cz + r * math.sin(a)))
    return pts

def sample_poly(poly, step, inset=0.0):
    """Punkte entlang geschlossenem Polygon, um inset nach innen (Schwerpunkt-Richtung grob)."""
    cx = sum(p[0] for p in poly) / len(poly); cz = sum(p[1] for p in poly) / len(poly)
    out = []; acc = 0.0
    n = len(poly)
    # Orientierung
    area = sum(poly[i][0] * poly[(i + 1) % n][1] - poly[(i + 1) % n][0] * poly[i][1] for i in range(n))
    for i in range(n):
        a = poly[i]; b = poly[(i + 1) % n]
        seg = math.hypot(b[0] - a[0], b[1] - a[1])
        if seg < 1e-6: continue
        tx, tz = (b[0] - a[0]) / seg, (b[1] - a[1]) / seg
        nx, nz = (-tz, tx) if area > 0 else (tz, -tx)
        d = step - acc
        while d <= seg:
            out.append((a[0] + tx * d + nx * inset, a[1] + tz * d + nz * inset))
            d += step
        acc = (acc + seg) % step
    return out

# ───────────────────────────── Motor + Antrieb ─────────────────────────────
def build_engine():
    m = T('Motor')
    yF = G['yF']; zf = G['zf']
    ye = yF - 0.30; ze = zf + 0.30         # Motormitte
    c = V((0, ye, ze))
    L = 0.56
    # Block + Ölwanne
    m.add(p_box(c + V((0, 0, -0.02)), (0.36, L, 0.26), bevel=0.02, bseg=2), 'guss_dunkel')
    m.add(p_box(c + V((0, -0.08, -0.20)), (0.30, L * 0.7, 0.14), bevel=0.03, bseg=2), 'pulver_schwarz')
    # Zylinderköpfe + Ventildeckel (V8, 2×45°)
    for s in (1, -1):
        rot = Matrix.Rotation(-s * math.radians(45), 3, 'Y')
        hc = c + V((s * 0.20, 0, 0.17))
        m.add(p_box(hc, (0.12, L * 0.96, 0.10), rot=rot, bevel=0.01), 'alu_guss')
        vc = c + V((s * 0.245, 0, 0.215))
        m.add(p_box(vc, (0.10, L * 0.92, 0.07), rot=rot, bevel=0.025, bseg=3), 'pulver_schwarz')
        for k in range(4):     # Zündspulen
            cp = vc + V((s * 0.03, -L * 0.36 + k * L * 0.24, 0.045))
            m.add(p_box(cp, (0.04, 0.05, 0.06), rot=rot, bevel=0.006), 'kunststoff_schwarz')
        # Krümmer: 4 Rohre → Sammler
        coll = V((s * 0.36, ye - 0.30, ze - 0.24))
        for k in range(4):
            p0 = c + V((s * 0.24, -L * 0.36 + k * L * 0.24, 0.07))
            p1 = p0 + V((s * 0.10, 0, -0.04))
            p2 = V((s * 0.36, p0.y, ze - 0.10))
            path = fillet([p0, p1, p2, coll + V((0, 0, 0.06)), coll], 0.05)
            m.add(p_sweep(path, 0.0195, 8), 'stahl_roh', uv='keep')
        # Auspuff nach hinten, Schalldämpfer
        ex = [coll, coll + V((0, -0.15, -0.02)), V((s * 0.30, G['yc_f'] - 0.2, zf + 0.02)), V((s * 0.30, G['yc_r'], zf + 0.02)),
              V((s * 0.22, G['yR'] + 0.25, zf + 0.18))]
        m.add(p_sweep(fillet(ex, 0.12), 0.032, 10), 'stahl_roh', uv='keep')
        mu = V((s * 0.22, G['yR'] + 0.25, zf + 0.18))
        m.add(p_tube(mu, mu + V((0, -0.42, 0.04)), 0.07, 20), 'stahl_roh', uv='keep')
        m.add(p_tube(mu + V((0, -0.42, 0.04)), mu + V((0, -0.55, 0.05)), 0.03, 14), 'stahl_roh')
    # Ansaugbrücke + Drosselklappe + Luftfilter
    m.add(p_box(c + V((0, 0.02, 0.23)), (0.22, L * 0.8, 0.10), bevel=0.03, bseg=3), 'alu_guss')
    tb = c + V((0, L * 0.42, 0.24))
    m.add(p_tube(tb, tb + V((0, 0.06, 0)), 0.045, 20), 'alu_guss')
    filt = [(0.0001, 0.0), (0.075, 0.0), (0.085, 0.01)] + [(0.085 + 0.006 * (k % 2), 0.02 + k * 0.01) for k in range(14)] + [(0.07, 0.17), (0.0001, 0.17)]
    m.add(p_lathe(filt, tb + V((0, 0.06, 0)), V((0, 1, 0.15)), segs=40), 'kunststoff_schwarz', uv='keep')
    # Riementrieb vorn: Kurbelwelle, Wasserpumpe, Lichtmaschine, Servopumpe
    fr = ye + L / 2 + 0.03
    pul = [(V((0, fr, ze - 0.10)), 0.085), (V((0, fr, ze + 0.06)), 0.07), (V((0.17, fr, ze + 0.12)), 0.04), (V((-0.17, fr, ze + 0.12)), 0.05), (V((0.08, fr, ze + 0.22)), 0.035)]
    for p, r in pul:
        m.add(p_lathe([(0.0001, -0.015), (r, -0.015), (r - 0.004, 0.0), (r, 0.015), (0.0001, 0.015)], p, V((0, 1, 0)), segs=28), 'stahl_roh', uv='keep')
    m.add(p_box(V((0, fr - 0.03, ze + 0.02)), (0.30, 0.02, 0.28), bevel=0.02), 'alu_guss')
    belt = []
    order = [0, 2, 4, 3, 1]
    pts = [pul[i][0] for i in order]
    cen = sum(pts, V()) / len(pts)
    for i in order:
        p, r = pul[i]; d = (p - cen); d.y = 0; d.normalize()
        belt += [p + d * (r + 0.004)]
    m.add(p_sweep(catmull(belt, 6, closed=True), 0.0, segs=4, closed=True, profile=[(-0.004, -0.012), (0.004, -0.012), (0.004, 0.012), (-0.004, 0.012)]), 'gummi')
    alt = V((0.17, fr - 0.08, ze + 0.12))
    m.add(p_tube(alt, alt - V((0, 0.12, 0)), 0.065, 24), 'alu_guss')
    m.add(p_tube(V((-0.17, fr - 0.06, ze + 0.12)), V((-0.17, fr - 0.16, ze + 0.12)), 0.05, 20), 'alu_guss')
    res = V((-0.20, fr - 0.10, ze + 0.26))
    m.add(p_tube(res, res + V((0, 0, 0.12)), 0.045, 20), 'alu_guss'); m.add(p_tube(res + V((0, 0, 0.12)), res + V((0, 0, 0.14)), 0.03, 16), 'eloxal_rot')
    # Getriebe + Verteilergetriebe
    gb0 = V((0, ye - L / 2, ze - 0.02))
    m.add(p_lathe([(0.20, 0.0), (0.17, 0.10), (0.13, 0.20), (0.12, 0.55), (0.10, 0.62)], gb0, V((0, -1, -0.12)), segs=24), 'alu_guss', uv='keep')
    tc = V((0.05, ye - L / 2 - 0.75, ze - 0.12))
    m.add(p_box(tc, (0.26, 0.20, 0.34), bevel=0.04, bseg=3), 'alu_guss')
    G['tc_vorn'] = tc + V((0.05, 0.10, -0.10)); G['tc_hinten'] = tc + V((0.05, -0.10, -0.08))
    # Kühler hinten (schräg) mit 2 Lüftern
    kc = V((0, G['yR'] + 0.40, G['zb'] - 0.14))
    rot = Matrix.Rotation(math.radians(-68), 3, 'X')
    m.add(p_box(kc, (0.78, 0.06, 0.48), rot=rot), 'kuehlernetz')
    for s in (1, -1):
        m.add(p_box(kc + rot @ V((s * 0.41, 0, 0)), (0.04, 0.08, 0.50), rot=rot, bevel=0.008), 'alu_guss')
    for s in (1, -1):
        fc = kc + rot @ V((s * 0.19, -0.07, 0))
        fa = (rot @ V((0, -1, 0))).normalized()
        m.add(p_lathe([(0.17, 0.0), (0.17, 0.05), (0.18, 0.06)], fc, fa, segs=32), 'kunststoff_schwarz', uv='keep')
        m.add(p_tube(fc, fc + fa * 0.04, 0.04, 16), 'kunststoff_schwarz')
        u, w = perp(fa)
        for k in range(7):
            a = 2 * math.pi * k / 7; d = u * math.cos(a) + w * math.sin(a); d2 = fa.cross(d)
            blade = [(0.04, -0.025), (0.16, -0.03), (0.165, 0.02), (0.04, 0.025)]
            bb = bm_new(); vs = [bb.verts.new(fc + fa * 0.025 + d * x + d2 * y + fa * (y * 0.4)) for (x, y) in blade]; bb.faces.new(vs)
            bmesh.ops.solidify(bb, geom=list(bb.faces), thickness=0.003)
            m.add(bb, 'kunststoff_schwarz')
    # Kühlerschläuche nach vorn
    for s, z in ((1, 0.18), (-1, 0.12)):
        hp = [kc + V((s * 0.30, 0.05, -0.15)), V((s * 0.12, G['yc_r'], G['zf'] + z)), V((s * 0.12, G['yc_f'] - 0.2, G['zf'] + z)), V((s * 0.05, ye + L / 2, ze + 0.06))]
        m.add(p_sweep(fillet(hp, 0.15), 0.019, 12), 'gummi', uv='keep')
    # Tank hinten unten
    yt = G['yc_r'] - 0.22
    m.add(p_box(V((0, yt, G['zf'] + 0.22)), (0.56, 0.36, 0.30), bevel=0.02, bseg=2), 'alu_blech')
    m.add(p_tube(V((0.18, yt, G['zf'] + 0.37)), V((0.18, yt, G['zf'] + 0.40)), 0.045, 20), 'pulver_schwarz')
    # Batterie
    m.add(p_box(V((0.30, G['yc_r'] - 0.15, G['zf'] + 0.12)), (0.20, 0.30, 0.20), bevel=0.01), 'kunststoff_schwarz')

def build_driveshafts():
    for key, y_axle, tcp in (('V', G['yF'], G['tc_vorn']), ('H', G['yR'], G['tc_hinten'])):
        sg = 1 if key == 'V' else -1
        flange = V((G['diff_x'], y_axle - sg * 0.22, G['z_achse']))
        d = (flange - tcp).normalized(); L = (flange - tcp).length
        t = Teil(f'Antriebswelle_{key}', frame_z(tcp, d), parent='Fahrgestell', gruppe='fahrwerk')
        for p, q in ((tcp, d), (flange, -d)):
            t.add(p_lathe([(0.0001, 0.0), (0.05, 0.0), (0.05, 0.02), (0.0001, 0.02)], p, q, segs=20), 'stahl_roh', uv='keep')
            uj = p + q * 0.05
            t.add(p_box(uj, (0.07, 0.03, 0.03), rot=frame_z(V(), q).to_3x3()), 'stahl_roh')
            t.add(p_box(uj, (0.03, 0.07, 0.03), rot=frame_z(V(), q).to_3x3()), 'stahl_roh')
        t.add(p_tube(tcp + d * 0.09, tcp + d * (L * 0.45), 0.032, 18), 'stahl_roh', uv='keep')
        t.add(p_tube(tcp + d * (L * 0.45), flange - d * 0.09, 0.038, 18), 'stahl_roh', uv='keep')
        t.add(p_tube(tcp + d * (L * 0.42), tcp + d * (L * 0.48), 0.044, 18), 'gummi')

# ───────────────────────────── Innenraum ─────────────────────────────
def seat(teil, hip, side):
    """Schalensitz: Schale (schwarz) + Polster (Leder/Stoff) – Kastenmodell + Unterteilung."""
    tmp = []
    def boxes(parts, mat, subdiv=2):
        bb = bm_new()
        for (c, sz, rot, bev) in parts:
            b2 = p_box(c, sz, rot=rot, bevel=bev, bseg=1)
            vm = [bb.verts.new(v.co) for v in b2.verts]
            b2.verts.index_update()
            for f in b2.faces: bb.faces.new([vm[v.index] for v in f.verts])
            b2.free()
        bmesh.ops.subdivide_edges(bb, edges=list(bb.edges), cuts=1, use_grid_fill=True, smooth=0.6) if subdiv else None
        teil.add(bb, mat)
    back_rot = Matrix.Rotation(math.radians(-14), 3, 'X')
    bc = hip + V((0, -0.08, 0.38))
    up = back_rot @ V((0, 0, 1)); fw = back_rot @ V((0, 1, 0))
    shell = [
        (hip + V((0, 0.17, 0.02)), (0.52, 0.48, 0.06), None, 0.02),
        (bc - fw * 0.06, (0.54, 0.06, 0.80), back_rot, 0.025),
        (bc - fw * 0.02 + V((0.25, 0, 0)), (0.05, 0.16, 0.70), back_rot, 0.02),
        (bc - fw * 0.02 + V((-0.25, 0, 0)), (0.05, 0.16, 0.70), back_rot, 0.02),
        (hip + V((0.25, 0.17, 0.09)), (0.05, 0.46, 0.14), None, 0.02),
        (hip + V((-0.25, 0.17, 0.09)), (0.05, 0.46, 0.14), None, 0.02),
    ]
    boxes(shell, 'kunststoff_schwarz')
    pads = [
        (hip + V((0, 0.17, 0.075)), (0.38, 0.44, 0.06), None, 0.025),
        (bc + fw * 0.0 - up * 0.02, (0.36, 0.06, 0.62), back_rot, 0.025),
    ]
    boxes(pads, 'sitz')
    bol = [
        (hip + V((s * 0.205, 0.17, 0.12)), (0.07, 0.44, 0.09), Matrix.Rotation(-s * math.radians(18), 3, 'Y'), 0.025) for s in (1, -1)
    ] + [
        (bc + fw * 0.04 + V((s * 0.205, 0, -0.06)), (0.07, 0.12, 0.52), back_rot @ Matrix.Rotation(s * math.radians(25), 3, 'Z'), 0.025) for s in (1, -1)
    ]
    boxes(bol, 'stoff_schwarz')
    # Gurtschlitze
    for s in (1, -1):
        sp = bc + up * 0.29 + fw * 0.002 + V((s * 0.09, 0, 0))
        teil.add(p_box(sp, (0.06, 0.03, 0.025), rot=back_rot), 'kunststoff_schwarz')
    # Konsolen
    for s in (1, -1):
        teil.add(p_box(hip + V((s * 0.20, 0.15, -0.06)), (0.03, 0.40, 0.06)), 'pulver_schwarz')

def harness(teil, hip, bar_y, bar_z):
    back_rot = Matrix.Rotation(math.radians(-14), 3, 'X')
    bc = hip + V((0, -0.08, 0.38)); up = back_rot @ V((0, 0, 1)); fw = back_rot @ V((0, 1, 0))
    prof = [(-0.024, -0.0015), (0.024, -0.0015), (0.024, 0.0015), (-0.024, 0.0015)]
    buckle = hip + V((0, 0.30, 0.26))
    for s in (1, -1):
        slot = bc + up * 0.29 + V((s * 0.09, 0, 0))
        path = [V((s * 0.10, bar_y, bar_z + 0.03)), V((s * 0.10, bar_y + 0.1, bar_z + 0.01)), slot - fw * 0.02, slot + fw * 0.10, buckle + V((s * 0.08, -0.02, 0.18)), buckle + V((s * 0.02, 0, 0.02))]
        teil.add(p_sweep(catmull(path, 4), 0, segs=4, profile=prof, twist_ref=V((1, 0, 0))), 'gurt')
        lap = [hip + V((s * 0.26, 0.05, 0.10)), hip + V((s * 0.22, 0.22, 0.17)), buckle + V((s * 0.06, 0, -0.02)), buckle + V((s * 0.02, 0, 0))]
        teil.add(p_sweep(catmull(lap, 4), 0, segs=4, profile=prof, twist_ref=V((0, 0, 1))), 'gurt')
    teil.add(p_tube(buckle - V((0, 0.012, 0)), buckle + V((0, 0.012, 0)), 0.045, 24), 'alu_guss')
    teil.add(p_tube(buckle + V((0, 0.012, 0)), buckle + V((0, 0.02, 0)), 0.02, 16), 'eloxal_rot')
    sub = [buckle, hip + V((0, 0.24, 0.10)), hip + V((0, 0.20, 0.06))]
    teil.add(p_sweep(catmull(sub, 4), 0, segs=4, profile=prof, twist_ref=V((1, 0, 0))), 'gurt')

def build_interior():
    inn = T('Innenraum')
    zf = G['zf']; ycf = G['yc_f']
    xs = 0.34
    seats = [(-xs, 'Fahrer'), (xs, 'Beifahrer')]
    if P['sitze'] >= 4: seats += [(-xs, 'Hinten_L'), (xs, 'Hinten_R')]
    for i, (x, nm) in enumerate(seats):
        y = (ycf - 0.93) if i < 2 else (ycf - 1.75)
        hip = V((x, y, zf + 0.06))
        seat(inn, hip, x)
        harness(inn, hip, G['yh'], NODES['HB.r'].z)
        DATA.setdefault('sitze', {})[nm] = list(hip + V((0, 0.15, 0.10)))
    # Armaturenbrett
    dash_y = ycf - 0.08
    out = [(-0.62, -0.13), (0.62, -0.13), (0.62, 0.0), (0.55, 0.07), (-0.55, 0.07), (-0.62, 0.0)]
    gauges = [(-0.34 + dx, 0.0) for dx in (-0.09, 0.0, 0.09)] + [(0.0, -0.04), (0.08, -0.04)]
    holes = [[(gx + 0.032 * math.cos(2 * math.pi * k / 20), gz + 0.032 * math.sin(2 * math.pi * k / 20)) for k in range(20)] for (gx, gz) in gauges]
    Md = Matrix.Identity(4)
    Md[0][0], Md[1][0], Md[2][0] = 1, 0, 0
    Md[0][1], Md[1][1], Md[2][1] = 0, -0.34, 0.94
    Md[0][2], Md[1][2], Md[2][2] = 0, -0.94, -0.34
    Md[1][3], Md[2][3] = dash_y, G['zb'] - 0.06
    inn.add(p_plate(Md, out, 0.003, holes=holes), 'alu_blech')
    for (gx, gz) in gauges:
        p = Md @ V((gx, gz, -0.01)); nrm = (Md.to_3x3() @ V((0, 0, -1))).normalized()
        inn.add(p_tube(p + nrm * 0.03, p - nrm * 0.03, 0.03, 20), 'kunststoff_schwarz')
        inn.add(p_torus(p - nrm * 0.03, nrm, 0.031, 0.004, 24, 6), 'chrom')
        inn.add(p_tube(p - nrm * 0.026, p - nrm * 0.028, 0.029, 20), 'glas')
    for k in range(6):     # Kippschalter
        p = Md @ V((0.20 + k * 0.045, 0.02, -0.005)); nrm = (Md.to_3x3() @ V((0, 0, -1))).normalized()
        inn.add(p_hex(p, nrm, 0.008, 0.006), 'chrom'); inn.add(p_tube(p + nrm * 0.006, p + nrm * 0.03 + V((0, 0, 0.008)), 0.0025, 6), 'chrom')
        inn.add(p_box(p + nrm * 0.004 + V((0, 0, 0.02)), (0.035, 0.005, 0.012), rot=Md.to_3x3()), 'eloxal_rot')
    # Lenksäule + Lenkrad (eigenes Objekt)
    sw_c = V((-xs, ycf - 0.45, zf + 0.62))
    col_dir = V((0, 1, -0.55)).normalized()
    inn.add(p_tube(sw_c + col_dir * 0.08, sw_c + col_dir * 0.62, 0.019, 14), 'pulver_schwarz')
    inn.add(p_box(sw_c + col_dir * 0.62, (0.12, 0.12, 0.10), bevel=0.01), 'alu_guss')   # Lenkventil
    lw = Teil('Lenkrad', frame_z(sw_c, -col_dir, V((1, 0, 0))), parent='Fahrgestell', gruppe='innen')
    lw.add(p_torus(sw_c - col_dir * 0.025, col_dir, 0.165, 0.016, 48, 10), 'leder_schwarz')
    u, w = perp(col_dir)
    for a in (math.radians(0), math.radians(180), math.radians(270)):
        d = (V((1, 0, 0)) * math.cos(a) + (col_dir.cross(V((1, 0, 0)))) * math.sin(a)).normalized()
        lw.add(p_box(sw_c - col_dir * 0.01 + d * 0.085, (0.15, 0.012, 0.035), rot=frame_x(V(), d, col_dir).to_3x3()), 'alu_guss')
    lw.add(p_tube(sw_c + col_dir * 0.01, sw_c + col_dir * 0.08, 0.035, 20), 'alu_guss')
    lw.add(p_tube(sw_c + col_dir * 0.04, sw_c + col_dir * 0.05, 0.042, 20), 'eloxal_rot')
    DATA['lenkrad'] = {'mitte': list(sw_c), 'achse': list(-col_dir), 'radius': 0.165, 'uebersetzung': 3.5}
    DATA['haende'] = {'L': list(sw_c + V((-0.155, 0, 0.04))), 'R': list(sw_c + V((0.155, 0, 0.04)))}
    # Pedale
    for k, x in enumerate((-xs + 0.08, -xs - 0.06)):
        pv = V((x, ycf - 0.10, zf + 0.30)); pe = V((x, ycf - 0.22, zf + 0.10))
        inn.add(p_tube(pv, pe, 0.008, 8), 'pulver_schwarz')
        inn.add(p_box(pe, (0.06 if k else 0.09, 0.012, 0.10), rot=Matrix.Rotation(math.radians(-30), 3, 'X')), 'alu_guss')
    # Mitteltunnel + Schalthebel + hydraulische Handbremse
    inn.add(p_box(V((0.03, (ycf + G['yc_r']) / 2, zf + 0.12)), (0.24, ycf - G['yc_r'], 0.24), bevel=0.04, bseg=2), 'alu_blech')
    for k, (x, h) in enumerate(((0.02, 0.32), (0.08, 0.28), (-0.05, 0.40))):
        b = V((x, ycf - 0.72 + k * 0.05, zf + 0.24))
        inn.add(p_tube(b, b + V((0, -0.03, h)), 0.008 if k < 2 else 0.011, 8), 'chrom')
        inn.add(p_sphere(b + V((0, -0.03, h + 0.02)), 0.022, 12, 8), 'kunststoff_schwarz' if k < 2 else 'eloxal_rot')
    # Feuerlöscher am Käfig
    fe = V((0.0, G['yh'] + 0.06, G['zb'] + 0.08))
    inn.add(p_tube(fe - V((0.20, 0, 0)), fe + V((0.20, 0, 0)), 0.045, 20), 'eloxal_rot')
    inn.add(p_tube(fe + V((0.20, 0, 0)), fe + V((0.26, 0, 0)), 0.02, 12), 'chrom')
    for dx in (-0.12, 0.12):
        inn.add(p_torus(fe + V((dx, 0, 0)), V((1, 0, 0)), 0.048, 0.006, 24, 6), 'pulver_schwarz')
    # Hydraulikleitungen Lenkung zur Vorderachse (am Rahmen)
    hp = [sw_c + col_dir * 0.65, V((-0.45, G['yF'] - 0.40, G['zf'] + 0.15)), V((-0.30, G['yF'] + 0.08, G['z_achse'] + 0.20))]
    inn.add(p_sweep(fillet(hp, 0.2), 0.007, 8), 'gummi', uv='keep')

# ───────────────────────────── Lichter + Anbauteile ─────────────────────────────
def build_lights(TL, variant):
    li = T('Lichter'); em = T('Lichter_Leuchtmittel')
    AT = NODES['AT.r']
    # LED-Leiste vorn am Dach (Zubehör, auf den Fotos nicht vorhanden → Standard aus)
    bar_c = V((0, AT.y + 0.06, G['zd'] + 0.07))
    if P['lichtleiste']:
      li.add(p_box(bar_c, (1.02, 0.07, 0.085), bevel=0.012, bseg=2), 'pulver_schwarz')
    for k in (range(24) if P['lichtleiste'] else []):
        x = -0.46 + k * 0.04
        p = bar_c + V((x, 0.036, 0))
        li.add(p_cone(p - V((0, 0.03, 0)), p, 0.004, 0.017, 12), 'reflektor')
        if not (variant == 'wrack' and k % 3 == 0):
            em.add(p_sphere(p - V((0, 0.026, 0)), 0.0045, 8, 6), 'led_weiss')
    DATA.setdefault('lichter', {})
    if P['lichtleiste']:
        if variant != 'wrack':
            li.add(p_box(bar_c + V((0, 0.037, 0)), (0.99, 0.003, 0.07)), 'glas')
        for s in (1, -1):
            li.add(p_box(bar_c + V((s * 0.45, -0.04, -0.06)), (0.02, 0.06, 0.07)), 'pulver_schwarz')
        DATA['lichter']['Lichtleiste'] = list(bar_c + V((0, 0.05, 0)))
    # Runde Zusatzscheinwerfer vorn (auf Stoßfänger)
    for s in (1, -1):
        p = NODES['UF0.r' if s > 0 else 'UF0.l'] + V((-s * 0.10, 0.06, -0.16))
        li.add(p_lathe([(0.0001, -0.07), (0.035, -0.07), (0.075, -0.03), (0.082, 0.0), (0.082, 0.012), (0.07, 0.012)], p, V((0, 1, 0)), segs=32), 'pulver_schwarz', uv='keep')
        li.add(p_lathe([(0.0, -0.05), (0.072, 0.005)], p, V((0, 1, 0)), segs=32), 'reflektor', uv='keep')
        em.add(p_sphere(p + V((0, -0.03, 0)), 0.012, 10, 8), 'led_weiss')
        if not (variant in ('beschaedigt', 'wrack') and s > 0):
            li.add(p_lathe([(0.0001, 0.018), (0.07, 0.012)], p, V((0, 1, 0)), segs=32), 'glas', uv='keep')
        li.add(p_tube(p - V((0, 0.05, 0.08)), p - V((0, 0.05, 0.0)), 0.012, 8), 'pulver_schwarz')
        DATA['lichter']['Scheinwerfer_' + ('R' if s > 0 else 'L')] = list(p)
    # Rückleuchten
    for k, p in enumerate(TL):
        li.add(p_lathe([(0.0001, 0.03), (0.042, 0.03), (0.05, 0.0), (0.05, -0.008), (0.044, -0.012)], p, V((0, -1, 0)), segs=24), 'chrom', uv='keep')
        if not (variant == 'wrack' and k == 0):
            li.add(p_lathe([(0.0001, 0.036), (0.025, 0.034), (0.041, 0.028), (0.043, 0.02)], p, V((0, -1, 0)), segs=24), 'glas_rot', uv='keep')
        em.add(p_sphere(p + V((0, -0.02, 0)), 0.02, 10, 6), 'led_rot')
    DATA['lichter']['Heck'] = [list(p) for p in TL]
    # Seilwinde vorn
    w = T('Anbauteile')
    wc = V((0, G['y_front'] - 0.12, NODES['LF0.r'].z + 0.07))
    w.add(p_tube(wc - V((0.16, 0, 0)), wc + V((0.16, 0, 0)), 0.045, 24), 'pulver_schwarz')
    rope = [(0.046 + 0.006 * abs(math.sin(k * 1.7)), -0.14 + k * 0.0093) for k in range(31)]
    w.add(p_lathe([(r, a) for (r, a) in rope], wc, V((1, 0, 0)), segs=32), 'eloxal_rot', uv='keep')
    w.add(p_tube(wc + V((0.16, 0, 0)), wc + V((0.34, 0, 0)), 0.055, 24), 'pulver_schwarz')
    w.add(p_box(wc - V((0.22, 0, 0)), (0.12, 0.12, 0.12), bevel=0.01), 'pulver_schwarz')
    w.add(p_box(wc + V((0, 0.10, 0.02)), (0.26, 0.012, 0.08), bevel=0.004), 'alu_guss')
    w.add(p_sweep([wc + V((0, 0.0, 0.05)), wc + V((0, 0.06, 0.04)), wc + V((0, 0.11, 0.02))], 0.005, 8), 'eloxal_rot')
    hook = wc + V((0, 0.13, 0.02))
    w.add(p_torus(hook, V((1, 0, 0)), 0.022, 0.006, 20, 6), 'chrom')
    # Schäkelaufnahmen + Schäkel (vorn/hinten)
    for (p, d) in ((NODES['ST'], V((0, 1, 0))), (NODES['STH'], V((0, -1, 0)))):
        w.add(p_box(p + d * 0.05, (0.012, 0.08, 0.08), bevel=0.004), 'stahl_roh')
        w.add(p_torus(p + d * 0.10, V((0, 0, 1)), 0.03, 0.008, 20, 6), 'eloxal_rot')
    # Peitschenantenne mit Fahne hinten links (Zubehör, Standard aus)
    if not P['antenne']: return
    base = NODES['CT.l'] + V((0, -0.02, 0.02))
    w.add(p_tube(base, base + V((0, -0.05, 1.3)), 0.004, 6), 'kunststoff_schwarz')
    fl = base + V((0, -0.05, 1.3))
    bb = bm_new(); vs = [bb.verts.new(fl + V((0, dy, dz))) for (dy, dz) in ((0, 0), (-0.25, -0.06), (0, -0.16))]; bb.faces.new(vs)
    bmesh.ops.solidify(bb, geom=list(bb.faces), thickness=0.002)
    w.add(bb, 'glas_orange')

# ───────────────────────────── Varianten: Eckfarben + Schäden ─────────────────────────────
def hash3(p, s=0):
    x = math.sin(p.x * 12.9898 + p.y * 78.233 + p.z * 37.719 + s * 4.1) * 43758.5453
    return x - math.floor(x)

def vnoise(p, f, s=0):
    """glattes Wertrauschen (trilinear)"""
    q = p * f; i = V((math.floor(q.x), math.floor(q.y), math.floor(q.z))); t = q - i
    t = V((t.x * t.x * (3 - 2 * t.x), t.y * t.y * (3 - 2 * t.y), t.z * t.z * (3 - 2 * t.z)))
    acc = 0.0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (t.x if dx else 1 - t.x) * (t.y if dy else 1 - t.y) * (t.z if dz else 1 - t.z)
                acc += w * hash3(i + V((dx, dy, dz)), s)
    return acc

def vertex_colors(obj, variant):
    me = obj.data
    if variant == 'heil' or len(me.vertices) == 0: return
    ca = me.color_attributes.new('Col', 'BYTE_COLOR', 'POINT')
    mw = obj.matrix_world
    wear = WEAR[variant]
    mud = (0.42, 0.33, 0.24); moss = (0.40, 0.46, 0.25); dust = (0.86, 0.82, 0.76)
    is_tire = obj.name.startswith('Rad_')
    cols = []
    me.calc_loop_triangles()
    nrm = [mw.to_3x3() @ v.normal for v in me.vertices]
    for v, n in zip(me.vertices, nrm):
        p = mw @ v.co
        c = [1.0, 1.0, 1.0]
        # Staub überall, stärker oben auf waagerechten Flächen
        dfac = wear * 0.35 * (0.5 + 0.5 * max(n.z, 0)) * (0.6 + 0.4 * vnoise(p, 3.0, 1))
        c = [lerp(c[i], dust[i], dfac) for i in range(3)]
        # Schlamm unten (Spritzer, Rauschen)
        h = sstep(0.95 + 0.25 * wear, 0.25, p.z)
        if is_tire: h = max(h, 0.6)
        m = h * sstep(0.30, 0.70, vnoise(p, 6.0, 2) * 0.6 + vnoise(p, 22.0, 3) * 0.4 + 0.30 * wear) * (0.70 + 0.30 * wear)
        c = [lerp(c[i], mud[i], m) for i in range(3)]
        # Bewuchs/Moos beim Wrack auf Oberseiten
        if variant == 'wrack':
            mo = sstep(0.55, 0.9, n.z) * sstep(0.55, 0.8, vnoise(p, 4.0, 5)) * 0.85
            c = [lerp(c[i], moss[i], mo) for i in range(3)]
        cols.append((*c, 1.0))
    for i, c in enumerate(cols): ca.data[i].color = c
    me.color_attributes.active_color = ca
    try: me.color_attributes.render_color_index = 0
    except Exception: pass

def dent(teil, center, radius, depth, direction):
    for v in teil.bm.verts:
        d = (v.co - center).length
        if d < radius:
            f = (1 - d / radius); f = f * f * (3 - 2 * f)
            v.co += direction * depth * f

def tear_holes(teil, center, radius, rng):
    kill = [f for f in teil.bm.faces if (f.calc_center_median() - center).length < radius * (0.7 + 0.6 * rng.random())]
    bmesh.ops.delete(teil.bm, geom=kill, context='FACES')

def apply_damage(variant):
    rng = random.Random(P['seed'] + 11)
    if variant in ('beschaedigt', 'wrack'):
        sc = 1.0 if variant == 'beschaedigt' else 2.2
        kar = T('Karosserie')
        spots = [(V((G['hk'] + 0.04, 0.55, 0.85)), V((-1, 0, 0))), (V((-G['hk'] - 0.04, -1.1, 0.95)), V((1, 0, 0))),
                 (V((0.9, G['yF'] + 0.25, 1.05)), V((-0.3, 0, -1))), (V((-0.8, G['yR'] - 0.35, 1.0)), V((0.2, 0.3, -1))),
                 (V((0.3, G['y_rear'] - 0.02, 0.95)), V((0, 1, 0)))]
        for c, d in spots:
            dent(kar, c, 0.18 * sc ** 0.5, 0.035 * sc, d.normalized())
        dent(T('Rahmen'), NODES['LF0.r'] + V((0.05, 0.05, 0)), 0.28, 0.06 * sc, V((-0.3, -1, 0.1)).normalized())
        dent(T('Rahmen_Naehte'), NODES['LF0.r'] + V((0.05, 0.05, 0)), 0.28, 0.06 * sc, V((-0.3, -1, 0.1)).normalized())
        dent(T('Dach'), NODES['AT.l'] + V((0.05, 0.05, 0.03)), 0.35, 0.05 * sc, V((0, 0, -1)))
        dent(T('Haube'), V((0.2, G['y_front'] - 0.3, G['zb'])), 0.30, 0.04 * sc, V((0, 0, -1)))
    if variant == 'wrack':
        kar = T('Karosserie')
        for c in (V((G['hk'] + 0.04, -0.8, 0.85)), V((-G['hk'] - 0.04, 0.6, 0.75)), V((0.95, G['yF'] + 0.1, 1.08)), V((-0.2, G['y_rear'], 0.9))):
            tear_holes(kar, c, 0.10, rng)
        tear_holes(T('Dach'), V((0.25, -0.7, G['zd'])), 0.32, rng)
        dent(T('Rahmen'), NODES['CT.r'] + V((0, 0, 0.02)), 0.5, 0.10, V((-0.4, 0.2, -1)).normalized())
        dent(T('Rahmen_Naehte'), NODES['CT.r'] + V((0, 0, 0.02)), 0.5, 0.10, V((-0.4, 0.2, -1)).normalized())
        dent(T('Dach'), NODES['CT.r'] + V((0, 0, 0.02)), 0.5, 0.10, V((-0.4, 0.2, -1)).normalized())
        dent(T('Lichter'), V((0.4, NODES['AT.r'].y + 0.06, G['zd'] + 0.07)), 0.35, 0.08, V((0, 0.3, -1)).normalized())
        dent(T('Lichter_Leuchtmittel'), V((0.4, NODES['AT.r'].y + 0.06, G['zd'] + 0.07)), 0.35, 0.08, V((0, 0.3, -1)).normalized())

# ───────────────────────────── Szene ─────────────────────────────
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    Teil.alle.clear(); NODES.clear(); TUBES.clear(); LINKS.clear(); SHOCKS.clear(); DATA.clear()

def build(variant, texdir):
    reset(); masse()
    build_materials(variant, texdir)
    coll = bpy.context.scene.collection
    for nm, grp in (('Rahmen', 'rahmen'), ('Rahmen_Naehte', 'klein'), ('Karosserie', 'karosserie'), ('Karosserie_Nieten', 'klein'),
                    ('Motor', 'motor'), ('Innenraum', 'innen'), ('Lichter', 'licht'), ('Lichter_Leuchtmittel', 'licht'), ('Anbauteile', 'anbau')):
        Teil(nm, parent='Fahrgestell', gruppe=grp)
    build_frame(T('Rahmen'))
    SEG[0] = 0.7
    build_suspension(variant)
    SEG[0] = 1.0
    TL = build_body(variant)
    SEG[0] = 0.5
    build_engine(); build_driveshafts()
    build_interior()
    build_lights(TL, variant)
    SEG[0] = 1.0
    apply_damage(variant)
    # Wrack: fehlende Teile
    drop = set()
    if variant == 'wrack':
        drop |= {'Tuer_R', 'Haube'}
    # Objekte erzeugen + Hierarchie
    root = bpy.data.objects.new('RockCrawler', None); coll.objects.link(root)
    fg = bpy.data.objects.new('Fahrgestell', None); coll.objects.link(fg); fg.parent = root
    objs = {'Wurzel': root, 'Fahrgestell': fg}
    order = sorted(Teil.alle.values(), key=lambda t: (t.parent not in ('Wurzel', 'Fahrgestell'), t.name.startswith('Rad_')))
    pending = list(Teil.alle.values())
    while pending:
        rest = []
        for t in pending:
            if t.parent in objs or t.parent is None:
                if t.name in drop: t.bm.free(); objs[t.name] = None; continue
                o = t.build(coll)
                par = objs.get(t.parent or 'Fahrgestell')
                if par is not None:
                    pw = par.matrix_world.copy()
                    o.parent = par; o.matrix_parent_inverse.identity(); o.matrix_basis = pw.inverted() @ t.M
                objs[t.name] = o
                bpy.context.view_layer.update()
            else:
                rest.append(t)
        if len(rest) == len(pending): raise RuntimeError('Elternteil fehlt: ' + str([t.name for t in rest]))
        pending = rest
    # Wrack: offene Tür, schief liegend
    if variant == 'wrack' and objs.get('Tuer_L'):
        objs['Tuer_L'].matrix_basis = objs['Tuer_L'].matrix_basis @ Matrix.Rotation(math.radians(-38), 4, 'Z')
    if variant == 'beschaedigt' and objs.get('Tuer_L'):
        objs['Tuer_L'].matrix_basis = objs['Tuer_L'].matrix_basis @ Matrix.Rotation(math.radians(-6), 4, 'Z')
    if variant == 'wrack':
        fg.matrix_basis = Matrix.Translation(V((0, 0, -0.10))) @ Matrix.Rotation(math.radians(2.5), 4, 'Y') @ Matrix.Rotation(math.radians(-1.5), 4, 'X')
    bpy.context.view_layer.update()
    for o in bpy.data.objects:
        if o.type == 'MESH': vertex_colors(o, variant)
    markers(objs)
    return objs

def markers(objs):
    fg = objs['Fahrgestell']
    def mk(name, p, parent=fg):
        e = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(e)
        e.empty_display_size = 0.08; e.parent = parent; e.matrix_parent_inverse = parent.matrix_world.inverted()
        e.matrix_world = Matrix.Translation(V(p)) if not isinstance(p, Matrix) else p
    for nm, p in DATA.get('sitze', {}).items(): mk('Sitz_' + nm, p)
    mk('Hand_Lenkrad_L', DATA['haende']['L'], objs['Lenkrad']); mk('Hand_Lenkrad_R', DATA['haende']['R'], objs['Lenkrad'])
    for nm, p in DATA.get('lichter', {}).items():
        if nm != 'Heck': mk('Licht_' + nm, p)
    mk('Kamera_Fahrer', V(DATA['sitze']['Fahrer']) + V((0, -0.08, 0.68)))

def daten_json(path):
    R = G['R']
    d = {
        'einheit': 'Meter, Blender-Koordinaten (+Y vorn, +Z oben); Godot: x=x, y=z, z=-y',
        'parameter': P,
        'rad': {'radius': R, 'breite': P['reifen_b'], 'masse_kg': 68.0, 'traegheit_kgm2': round(0.5 * 68 * (R ** 2 + (P['felge_zoll'] * 0.0127) ** 2) * 0.8, 2),
                'positionen': {f'Rad_{a}{s}': [(1 if s == 'R' else -1) * G['xw'], G['yF'] if a == 'V' else G['yR'], R] for a in 'VH' for s in 'LR'}},
        'lenkung': {'achsschenkel_x': G['x_kp'], 'max_einschlag_grad': P['lenkeinschlag'], 'hinterachslenkung': bool(P['hinterachslenkung']),
                    'ackermann': 'Spurstange vor/hinter der Achse, Hebel 0,17 m', 'lenkrad': DATA.get('lenkrad')},
        'federung': {'federweg': P['federweg'], 'einfedern': G['up'], 'ausfedern': G['down'], 'federbeine': SHOCKS,
                     'federrate_N_m_empf': round(P['masse_leer'] * 9.81 / 4 / (G['up'] * 0.55), -2),
                     'daempfung_N_s_m_empf': round(2 * 0.35 * math.sqrt((P['masse_leer'] * 9.81 / 4 / (G['up'] * 0.55)) * P['masse_leer'] / 4), -1),
                     'achsen': 'Starrachsen, 4-Lenker (unten lang, oben dreiecksförmig), Verschränkung um Achse_V/H lokal Y'},
        'lenker': LINKS,
        'achsen': {'V': [0, G['yF'], R], 'H': [0, G['yR'], R], 'achsrohr_z': G['z_achse'], 'portal': bool(P['portalachse'])},
        'masse': {'leer_kg': P['masse_leer'], 'schwerpunkt': [0.02, 0.15, 0.78]},
        'sitze': DATA.get('sitze'), 'lichter': DATA.get('lichter'), 'haende': DATA.get('haende'),
    }
    json.dump(d, open(path, 'w'), indent=1, ensure_ascii=False, default=lambda o: list(o) if hasattr(o, '__iter__') else str(o))

# ───────────────────────────── Kollision, LOD, Export ─────────────────────────────
def hull_obj(name, objs_pts, parent):
    bb = bm_new()
    for p in objs_pts: bb.verts.new(p)
    res = bmesh.ops.convex_hull(bb, input=list(bb.verts))
    kill = {v for v in res.get('geom_interior', []) + res.get('geom_unused', []) if isinstance(v, bmesh.types.BMVert) and v.is_valid}
    bmesh.ops.delete(bb, geom=list(kill), context='VERTS')
    me = bpy.data.meshes.new(name); bb.to_mesh(me); bb.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    o.parent = parent; o.matrix_parent_inverse = parent.matrix_world.inverted()
    return o

def collision(objs):
    """konvexe Hüllen für Godot (-convcolonly): Rumpf unten, Käfig, Front, Heck. Räder: Raycasts im Fahrzeug-Code."""
    fg = objs['Fahrgestell']
    def pts(names, zmin=-9, zmax=9, ymin=-9, ymax=9):
        out = []
        for n in names:
            o = objs.get(n)
            if not o: continue
            mw = o.matrix_world
            for v in list(o.data.vertices)[::7]:
                p = mw @ v.co
                if zmin <= p.z <= zmax and ymin <= p.y <= ymax: out.append(p)
        return out
    hull_obj('Kollision_Rumpf-convcolonly', pts(['Rahmen', 'Karosserie'], zmax=G['zb'] + 0.12, ymin=G['yc_r'] - 0.05, ymax=G['yc_f'] + 0.05), fg)
    hull_obj('Kollision_Kaefig-convcolonly', pts(['Rahmen', 'Dach'], zmin=G['zb'] - 0.05, ymin=G['yR'] - 0.1, ymax=G['yc_f'] + 0.05), fg)
    hull_obj('Kollision_Front-convcolonly', pts(['Rahmen', 'Haube', 'Motor', 'Anbauteile'], ymin=G['yc_f'] - 0.02, zmin=G['zf'] - 0.05), fg)
    hull_obj('Kollision_Heck-convcolonly', pts(['Rahmen', 'Karosserie', 'Motor'], ymax=G['yc_r'] + 0.02, zmin=G['zf'] - 0.05), fg)
    for o in bpy.data.objects:
        if o.name.startswith('Kollision_'): o.display_type = 'WIRE'; o.hide_render = True

def tri_count(objs=None):
    n = 0
    dg = bpy.context.evaluated_depsgraph_get()
    for o in (objs or bpy.data.objects):
        if o.type == 'MESH' and not o.name.startswith('Kollision'):
            me = o.data; me.calc_loop_triangles(); n += len(me.loop_triangles)
    return n

def make_lod(level):
    """LOD1: Kleinteile weg, 45 %; LOD2: 15 %."""
    ratio = {1: 0.45, 2: 0.15}[level]
    for o in list(bpy.data.objects):
        if o.type != 'MESH' or o.name.startswith('Kollision'): continue
        if o.get('gruppe') == 'klein':
            bpy.data.objects.remove(o); continue
        mod = o.modifiers.new('lod', 'DECIMATE'); mod.ratio = ratio; mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = o
        for x in bpy.context.view_layer.objects: x.select_set(x == o)
        bpy.ops.object.modifier_apply(modifier='lod')

def export_glb(path):
    for o in bpy.context.view_layer.objects: o.select_set(True)
    kw = dict(filepath=path, export_format='GLB', use_selection=False, export_apply=True, export_yup=True,
              export_image_format='JPEG', export_jpeg_quality=90, export_extras=True)
    try:
        bpy.ops.export_scene.gltf(**kw, export_vertex_color='ACTIVE')
    except TypeError:
        bpy.ops.export_scene.gltf(**kw)
    strip_jpeg_meta(path)

def strip_jpeg_meta(path):
    """APP1–APP15/COM aus JPEGs im GLB entfernen (Asset-Test des Projekts verlangt das)."""
    import struct
    def strip(j):
        out, i = bytearray(b'\xff\xd8'), 2
        while i < len(j):
            m = j[i + 1]
            if m == 0xDA: out += j[i:]; break
            n = struct.unpack('>H', j[i + 2:i + 4])[0]
            if not (0xE1 <= m <= 0xEF or m == 0xFE): out += j[i:i + 2 + n]
            i += 2 + n
        return bytes(out)
    b = open(path, 'rb').read()
    jl = struct.unpack('<I', b[12:16])[0]; js = json.loads(b[20:20 + jl])
    bo = 20 + jl + 8; bl = struct.unpack('<I', b[20 + jl:24 + jl])[0]; binb = b[bo:bo + bl]
    imgs = {im['bufferView'] for im in js.get('images', []) if im.get('mimeType') == 'image/jpeg'}
    parts = []; off = 0
    for k, v in enumerate(js['bufferViews']):
        data = binb[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']]
        if k in imgs: data = strip(data)
        pad = (-off) % 4; parts.append(b'\0' * pad); off += pad
        v['byteOffset'] = off; v['byteLength'] = len(data); parts.append(data); off += len(data)
    nb = b''.join(parts); nb += b'\0' * ((-len(nb)) % 4)
    js['buffers'][0]['byteLength'] = len(nb)
    jb = json.dumps(js, separators=(',', ':')).encode(); jb += b' ' * ((-len(jb)) % 4)
    out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(jb) + 8 + len(nb)) + struct.pack('<II', len(jb), 0x4E4F534A) + jb + struct.pack('<II', len(nb), 0x004E4942) + nb
    open(path, 'wb').write(out)

# ───────────────────────────── Vorschau-Render ─────────────────────────────
STUDIO = [False]

def render_setup(samples, hdri=None):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples
    try: sc.cycles.use_denoising = True
    except Exception: pass
    sc.render.resolution_x, sc.render.resolution_y = 1600, 1000
    sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast' if 'AgX - Medium High Contrast' in [l for l in ['AgX - Medium High Contrast']] else 'None'
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    nt = w.node_tree; bg = nt.nodes['Background']
    if hdri and os.path.exists(hdri):
        env = nt.nodes.new('ShaderNodeTexEnvironment'); env.image = bpy.data.images.load(hdri)
        nt.links.new(env.outputs['Color'], bg.inputs['Color']); bg.inputs['Strength'].default_value = 0.35 if STUDIO[0] else 1.0
        if STUDIO[0]:   # Hintergrund für die Kamera dunkel, Spiegelungen (Felgen, Lack) bekommen die Umgebung
            lp = nt.nodes.new('ShaderNodeLightPath'); bk = nt.nodes.new('ShaderNodeBackground'); mx = nt.nodes.new('ShaderNodeMixShader')
            bk.inputs['Color'].default_value = (0.006, 0.006, 0.007, 1)
            out = nt.nodes['World Output']
            bg2 = nt.nodes.new('ShaderNodeBackground'); bg2.inputs['Strength'].default_value = 1.6
            nt.links.new(env.outputs['Color'], bg2.inputs['Color'])
            mg = nt.nodes.new('ShaderNodeMixShader')            # Spiegelungen heller (Werkstattfotos mit Softboxen)
            nt.links.new(lp.outputs['Is Glossy Ray'], mg.inputs[0]); nt.links.new(bg.outputs[0], mg.inputs[1]); nt.links.new(bg2.outputs[0], mg.inputs[2])
            nt.links.new(lp.outputs['Is Camera Ray'], mx.inputs[0]); nt.links.new(mg.outputs[0], mx.inputs[1]); nt.links.new(bk.outputs[0], mx.inputs[2])
            nt.links.new(mx.outputs[0], out.inputs['Surface'])
    else:
        sky = nt.nodes.new('ShaderNodeTexSky')
        nt.links.new(sky.outputs['Color'], bg.inputs['Color']); bg.inputs['Strength'].default_value = 0.3
    # Boden
    bpy.ops.mesh.primitive_plane_add(size=40)
    g = bpy.context.active_object; g.name = 'Vorschau_Boden'
    gm = bpy.data.materials.new('boden'); gm.use_nodes = True
    bs = gm.node_tree.nodes['Principled BSDF']
    nz = gm.node_tree.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 3.0
    cr = gm.node_tree.nodes.new('ShaderNodeValToRGB')
    cr.color_ramp.elements[0].color = (0.10, 0.095, 0.09, 1); cr.color_ramp.elements[1].color = (0.20, 0.19, 0.17, 1)
    if STUDIO[0]:   # dunkler Werkstattboden wie auf den Fotos
        cr.color_ramp.elements[0].color = (0.025, 0.025, 0.026, 1); cr.color_ramp.elements[1].color = (0.06, 0.06, 0.062, 1)
    gm.node_tree.links.new(nz.outputs['Fac'], cr.inputs['Fac']); gm.node_tree.links.new(cr.outputs['Color'], bs.inputs['Base Color'])
    bs.inputs['Roughness'].default_value = 0.8
    g.data.materials.append(gm)
    if STUDIO[0]:   # Fotostudio: großes Softbox-Licht oben vorn, Gegenlicht hinten, schwache Aufhellung
        for (pos, en, sz) in ((V((-3.5, 3.5, 5.0)), 900, 5), (V((0.5, -5.0, 4.0)), 600, 3), (V((5, 2, 2)), 120, 3), (V((-6.5, 0.5, 1.3)), 450, 4)):
            l = bpy.data.objects.new('Flaeche', bpy.data.lights.new('Flaeche', 'AREA')); sc.collection.objects.link(l)
            l.data.energy = en; l.data.size = sz; l.location = pos
            l.rotation_euler = (V((0, 0, 0.9)) - pos).to_track_quat('-Z', 'Y').to_euler()
        return
    sun = bpy.data.objects.new('Sonne', bpy.data.lights.new('Sonne', 'SUN')); sc.collection.objects.link(sun)
    sun.data.energy = 2.2; sun.data.angle = math.radians(3); sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-35))
    for (pos, en, sz) in ((V((-5, 4, 4)), 1500, 4), (V((5, -3, 3)), 900, 4)):
        l = bpy.data.objects.new('Flaeche', bpy.data.lights.new('Flaeche', 'AREA')); sc.collection.objects.link(l)
        l.data.energy = en; l.data.size = sz; l.location = pos
        l.rotation_euler = (V((0, 0, 0.9)) - pos).to_track_quat('-Z', 'Y').to_euler()

def render_view(path, cam_pos, target=V((0, 0, 0.9)), lens=42):
    sc = bpy.context.scene
    cam = sc.camera
    if cam is None:
        cam = bpy.data.objects.new('Kamera', bpy.data.cameras.new('Kamera')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = lens
    cam.location = cam_pos; cam.rotation_euler = (target - cam_pos).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)

# ───────────────────────────── Hauptprogramm ─────────────────────────────
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    out = os.path.abspath('rock_crawler_aus'); variants = list(WEAR.keys()); do_render = False; samples = 48; nur_blend = False
    hdri = None; views = 'standard'
    i = 0
    while i < len(argv):
        a = argv[i]
        if a == '--aus': out = os.path.abspath(argv[i + 1]); i += 1
        elif a == '--varianten': variants = argv[i + 1].split(','); i += 1
        elif a == '--set':
            k, v = argv[i + 1].split('='); i += 1
            P[k] = type(P[k])(v) if not isinstance(P[k], str) else v
        elif a == '--render': do_render = True
        elif a == '--proben': samples = int(argv[i + 1]); i += 1
        elif a == '--textur': P['textur'] = int(argv[i + 1]); i += 1
        elif a == '--nur_blend': nur_blend = True
        elif a == '--hdri': hdri = argv[i + 1]; i += 1
        elif a == '--studio': STUDIO[0] = True
        elif a == '--ansichten': views = argv[i + 1]; i += 1
        i += 1
    os.makedirs(out, exist_ok=True)
    texdir = os.path.join(out, 'texturen')
    bericht = {}
    for var in variants:
        t0 = time.time()
        objs = build(var, texdir)
        collision(objs)
        n0 = tri_count()
        if var == variants[0]: daten_json(os.path.join(out, 'rock_crawler_daten.json'))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, f'rock_crawler_{var}.blend'))
        if do_render:
            render_setup(samples, hdri)
            cams = {'schraeg_vorn': (V((5.2, 5.6, 2.2)), 40), 'seite': (V((-7.4, 0.1, 1.3)), 45), 'schraeg_hinten': (V((-4.8, -5.4, 1.6)), 40),
                    'nah_vorderrad': (V((2.6, 3.2, 0.7)), 38), 'nah_hinterrad': (V((-3.0, -2.6, 1.3)), 38),
                    # Blickwinkel wie Lords Fotos (Seite tief, 3/4 vorn erhöht, 3/4 hinten bodennah)
                    'foto_seite': (V((-8.5, 1.2, 0.95)), 55), 'foto_vorn': (V((-3.7, 4.1, 2.7)), 30), 'foto_hinten': (V((-2.4, -3.6, 0.40)), 20)}
            sel = cams if views == 'alle' else {k: cams[k] for k in (views.split(',') if views != 'standard' else ['schraeg_vorn', 'seite'])}
            for k, (pos, lens) in sel.items():
                tgt = {'nah_vorderrad': V((G['xw'], G['yF'] - 0.2, 0.55)), 'nah_hinterrad': V((-G['xw'] * 0.7, G['yR'], 0.95)), 'foto_seite': V((0, 0.1, 0.95)), 'foto_vorn': V((0, 0.2, 0.75)), 'foto_hinten': V((0, -0.6, 1.0))}.get(k, V((0, 0, 0.85)))
                render_view(os.path.join(out, f'vorschau_{var}_{k}.png'), pos, tgt, lens)
            for o in [o for o in bpy.data.objects if o.name in ('Vorschau_Boden', 'Sonne', 'Kamera') or o.name.startswith('Flaeche')]:
                bpy.data.objects.remove(o)
        if not nur_blend:
            export_glb(os.path.join(out, f'rock_crawler_{var}.glb'))
            lods = [n0]
            for lv in (1, 2):
                make_lod(lv)
                for o in [o for o in bpy.data.objects if o.name.startswith('Kollision')]: bpy.data.objects.remove(o)
                lods.append(tri_count())
                export_glb(os.path.join(out, f'rock_crawler_{var}_lod{lv}.glb'))
        else:
            lods = [n0]
        bericht[var] = {'dreiecke_lod': lods, 'sekunden': round(time.time() - t0, 1)}
        print('FERTIG', var, bericht[var], flush=True)
    json.dump(bericht, open(os.path.join(out, 'bericht.json'), 'w'), indent=1)

if __name__ == '__main__':
    main()
