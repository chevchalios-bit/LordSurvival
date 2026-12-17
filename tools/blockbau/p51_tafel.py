"""Vorschau Innenputz (kein Spielbild): rechnet die Rueckseiten-Logik aus wandset_stein.gdshader mit numpy nach (Rauschen nur sinngemaess),
rendert die Wand in Blender und setzt die Bilder einspaltig zusammen. Aufruf: python p51_tafel.py <ziel.jpg> <arbeitsordner> [blender.exe]"""
import os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

WURZEL = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MAT = os.path.join(WURZEL, "game", "assets", "materials", "innenputz", "innenputz_cc0_")
B, H, PPM = 4.0, 2.6, 400


def fract(x): return x - np.floor(x)


def h31(x, y, z):
    """Wie im Shader."""
    x, y, z = fract(np.asarray(x, np.float64) * 0.1031), fract(np.asarray(y, np.float64) * 0.1030), fract(np.asarray(z, np.float64) * 0.0973)
    d = x * (y + 33.33) + y * (x + 33.33) + z * (z * 0 + x + 33.33)
    x, y, z = x + d, y + d, z + d
    return fract((x + y) * z)


def vn(x, y, z):
    x, y, z = np.broadcast_arrays(x, y, z)
    i, j, k = np.floor(x), np.floor(y), np.floor(z)
    fx, fy, fz = (v * v * (3 - 2 * v) for v in (x - i, y - j, z - k))
    q = lambda a, b, c: h31(i + a, j + b, k + c)
    l = lambda a, b, m: a + (b - a) * m
    return l(l(l(q(0, 0, 0), q(1, 0, 0), fx), l(q(0, 1, 0), q(1, 1, 0), fx), fy), l(l(q(0, 0, 1), q(1, 0, 1), fx), l(q(0, 1, 1), q(1, 1, 1), fx), fy), fz)


def stufe(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def mix(a, b, m): return a + (b - a) * m[..., None]


def lin(a): return np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)


def srgb(a): return np.where(a <= 0.0031308, a * 12.92, 1.055 * np.clip(a, 0, 1) ** (1 / 2.4) - 0.055)


_karten = {}


def probe(karte, u, v):
    """u, v in Texturanteilen (0..1)."""
    if karte not in _karten:
        _karten[karte] = np.asarray(Image.open(MAT + karte + ".jpg").convert("RGB"), np.float32) / 255.0
    a = _karten[karte]; h, w, _ = a.shape
    return a[(np.mod(v, 1) * h).astype(int) % h, (np.mod(u, 1) * w).astype(int) % w]


def mirr(w): return 1.0 - np.abs(1.0 - 2.0 * fract(w * 0.5))


def platz(px, py, zelle, anteil, rmin, rmax, salz):
    """ip_platz aus dem Shader."""
    pwx = px + (vn(px * 2.6 / rmax, py * 2.6 / rmax, salz) - 0.5) * rmax * 0.8 + (vn(px * 9 / rmax, py * 9 / rmax, salz + 4) - 0.5) * rmax * 0.22
    pwy = py + (vn(px * 2.6 / rmax, py * 2.6 / rmax, salz + 9) - 0.5) * rmax * 0.8 + (vn(px * 9 / rmax, py * 9 / rmax, salz + 7) - 0.5) * rmax * 0.22
    rx, ry = 0.8 * pwx - 0.6 * pwy, 0.6 * pwx + 0.8 * pwy
    i0, j0 = np.floor(rx / zelle), np.floor(ry / zelle)
    cov = np.zeros(px.shape); kante = np.zeros(px.shape); mitte = np.ones(px.shape); saum = np.zeros(px.shape)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            cx, cy = i0 + i, j0 + j
            da = h31(cx, cy, salz) <= anteil
            mx, my = (cx + h31(cx, cy, salz + 1)) * zelle, (cy + h31(cx, cy, salz + 2)) * zelle
            r = rmin + (rmax - rmin) * h31(cx, cy, salz + 3) ** 2
            ax, ay = rx - mx, ry - my
            dx, dy = 0.8 * ax + 0.6 * ay, -0.6 * ax + 0.8 * ay
            w = h31(cx, cy, salz + 5) * 6.2832
            ex, ey = np.cos(w) * dx - np.sin(w) * dy, np.sin(w) * dx + np.cos(w) * dy
            q = np.hypot(ex, ey * (1 + 1.3 * h31(cx, cy, salz + 6))) / r
            c = np.where(da, 1 - stufe(0.93, 1.03, q), 0.0)
            saum = np.maximum(saum, np.where(da, stufe(1.28, 1.05, q) * (1 - c), 0.0))
            neu = c > cov
            kante = np.where(neu, np.clip(dy / np.maximum(np.hypot(dx, dy), 1e-4), -1, 1) * stufe(0.55, 0.95, q), kante)
            mitte = np.where(neu, q, mitte); cov = np.where(neu, c, cov)
    return cov, kante, mitte, saum


def grundputz(X, Y, nr, fl):
    tkx, tky = X / 0.78, -Y / 0.71
    skx, sky = X * 2.3, Y * 2.3
    skx, sky = skx, sky * 1.1547 - skx * 0.57735
    bx, by = np.floor(skx), np.floor(sky); fx, fy = skx - bx, sky - by; bz = 1 - fx - fy; u = bz > 0
    wt = [np.abs(bz), np.where(u, fy, 1 - fy), np.where(u, fx, 1 - fx)]
    ecken = [(bx + np.where(u, 0, 1), by + np.where(u, 0, 1)), (bx + np.where(u, 0, 1), by + np.where(u, 1, 0)), (bx + np.where(u, 1, 0), by + np.where(u, 0, 1))]
    wt = [w ** 3 for w in wt]; s = wt[0] + wt[1] + wt[2]; wt = [w / s for w in wt]
    col = 0; nm = np.zeros(X.shape + (3,), np.float32); best = -np.ones(X.shape)
    for (vx, vy), g in zip(ecken, wt):
        wx, wy = tkx + h31(vx, vy, 1) * 7, tky + h31(vx, vy, 2) * 7
        uu, vv = 0.45 + mirr(wx) * 0.53, mirr(wy)
        col = col + lin(probe("diff", uu, vv)) * g[..., None]
        n = probe("nor_gl", uu, vv).copy()
        n[..., 0] = np.where(fract(wx * 0.5) < 0.5, n[..., 0], 1 - n[..., 0]); n[..., 1] = np.where(fract(wy * 0.5) < 0.5, n[..., 1], 1 - n[..., 1])
        neu = g > best; nm[neu] = n[neu]; best = np.where(neu, g, best)
    col = np.array((0.70, 0.64, 0.53)) * np.maximum(col / np.array((0.4394, 0.4206, 0.3685)), 0.2) * ((1 + (nr - 0.5) * 0.12) * (1 - 0.12 * stufe(0.55, 0.85, fl)))[..., None]
    paX, paY = X + 37.3 * 3, Y + 11.7 * 3
    haeuf = stufe(0.30, 0.70, vn(paX * 0.6, paY * 0.6, 29))
    g_ = platz(paX, paY, 1.5, 0.28 + 0.45 * haeuf, 0.08, 0.28, 101.0)
    k_ = platz(paX, paY, 0.27, 0.20 + 0.42 * haeuf, 0.006, 0.030, 131.0)
    gross = g_[0] > k_[0]
    cov, kante, mitte = (np.where(gross, g_[i], k_[i]) for i in range(3))
    col = col * (1 + 0.09 * np.maximum(g_[3], k_[3]))[..., None]
    innen = np.array((0.46, 0.39, 0.30)) * ((0.72 + 0.55 * vn(paX * 55, paY * 55, 3)) * (0.90 + 0.20 * vn(paX * 8, paY * 8, 5)))[..., None]
    ziegel = g_[0] * (1 - stufe(0.35, 0.60, g_[2] + (vn(paX * 19, paY * 19, 6) - 0.5) * 0.5)) * (vn(paX * 0.9, paY * 0.9, 41) >= 0.55)
    innen = mix(innen, np.array((0.38, 0.21, 0.15)) * (0.8 + 0.4 * vn(paX * 40, paY * 40, 8))[..., None], ziegel)
    col = mix(col, innen, cov)
    col = col * (1 - cov * np.maximum(kante, 0) * 0.45)[..., None]
    col = mix(col, np.array((0.80, 0.74, 0.62)), cov * np.maximum(-kante, 0) * 0.45)
    korn = np.stack([0.5 + (vn(paX * 45, paY * 45, 1) - 0.5) * 0.5, 0.5 + (vn(paX * 45, paY * 45, 2) - 0.5) * 0.5 - kante * 0.25, np.ones_like(cov)], -1)
    return col, mix(nm, korn.astype(np.float32), cov)


def elektrik(col, X, Y, mitte, feld):
    """Spuren-Block aus dem Shader; dose_y = 0, mitte = Saeulenmitte (u)."""
    sx, sz = np.floor(mitte * 2 + 0.5), float(feld); sy = 0.0
    du = X - (mitte + (h31(sx + 3, sy + 3, sz + 3) - 0.5) * 0.36)
    aa = 1.0 / PPM; h = Y
    weg = (vn(h * 2.3, sx, sz) - 0.5) * 0.045 + (vn(h * 11, sz, 7) - 0.5) * 0.012 + (h - 0.30) * (h31(sx + 5, sy + 5, sz + 5) - 0.5) * 0.05
    x = du - weg
    bl = 0.010 + 0.022 * vn(h * 5.3, sx, 11) + 0.008 * vn(h * 27, sz, 12)
    br = 0.010 + 0.022 * vn(h * 4.1, sz, 13) + 0.008 * vn(h * 31, sx, 14)
    hoch = 2.25 + (vn(x * 60, sx, 2) - 0.5) * 0.14
    schlitz = stufe(-bl - aa, -bl + aa, x) * (1 - stufe(br - aa, br + aa, x)) * ((h >= 0.31) & (h <= hoch))
    m1 = stufe(0.35, 0.65, vn(x * 30, h * 4, sz))
    flick = mix(np.zeros(X.shape + (3,)) + (0.34, 0.32, 0.28), np.array((0.56, 0.51, 0.42)), m1) * (0.82 + 0.36 * vn(x * 90, h * 90, 4))[..., None]
    col = mix(col, flick, schlitz)
    col = col * (1 - 0.28 * schlitz * stufe(0.52, 0.62, vn(h * 3.7, sx + sz, 41)))[..., None]
    col = col * (1 - 0.35 * schlitz * (1 - stufe(0.0, 0.007, br - x)))[..., None]
    col = mix(col, np.array((0.80, 0.75, 0.64)), schlitz * (1 - stufe(0.0, 0.005, x + bl)) * 0.5)
    rest = stufe(0.64, 0.78, 0.6 * vn(x * 38, h * 17, sx + 21) + 0.4 * vn(x * 11, h * 3.1, sz + 23)) * (1 - stufe(0.03, 0.085, np.abs(x))) * ((h >= 0.25) & (h <= hoch + 0.05))
    col = mix(col, np.array((0.82, 0.78, 0.68)) * (0.9 + 0.2 * vn(x * 70, h * 70, 9))[..., None], rest * 0.55)
    fleck = lambda farbe, m: mix(col, np.zeros_like(col) + farbe, m * 1.0)
    if h31(sx + 7, sy + 7, sz + 7) < 0.35:
        col = fleck(0.025, (1 - stufe(0.004 - aa / 2, 0.004 + aa / 2, np.abs(x - 0.007 * np.sin(h * 8)))) * ((h >= 0.31) & (h <= 1.15)))
    px, py = du, h - 0.30
    rad = np.hypot(px, py)
    hof = 0.052 + 0.022 * vn(px / np.maximum(rad, 1e-4) * 2.5 + sx, py / np.maximum(rad, 1e-4) * 2.5 + sx, 31)
    col = mix(col, flick * 0.85, 1 - stufe(hof - aa, hof + aa, rad))
    oben = py / np.maximum(rad, 1e-4)
    ring = lambda farbe, r, hell: mix(col, np.zeros_like(col) + np.array(farbe) * (1 + hell * oben)[..., None], 1 - stufe(r - aa, r + aa, rad))
    col = ring((0.50, 0.49, 0.46), 0.043, -0.22)
    col = ring((0.64, 0.65, 0.66), 0.0395, -0.12)
    col = ring((0.17, 0.165, 0.155), 0.0285, 0.0)
    col = ring((0.42, 0.42, 0.41), 0.0265, 0.10)
    sx_, sy_ = np.abs(px) - 0.034, py
    lang = np.hypot(sx_, sy_)
    col = fleck(0.30, 1 - stufe(0.0048 - aa, 0.0048 + aa, lang))
    col = fleck(0.08, (1 - stufe(0.0009 - aa / 2, 0.0009 + aa / 2, np.abs(sy_ - sx_ * np.sign(px) * 0.6))) * (lang <= 0.0042))
    col = fleck(0.025, 1 - stufe(0.0048 - aa, 0.0048 + aa, np.hypot(np.abs(px) - 0.0095, py)))
    return col


def wand(neu, spuren):
    X, Y = np.meshgrid((np.arange(int(B * PPM)) + 0.5) / PPM, H - (np.arange(int(H * PPM)) + 0.5) / PPM)
    nr = vn(X * 0.7, Y * 0.7, 0) * 0.6 + vn(X * 2.3 + 3, Y * 2.3 + 3, 3) * 0.4; fl = vn(X * 0.4 + 9, Y * 0.4 + 9, 9)
    norm = np.zeros(X.shape + (3,), np.float32) + (0.5, 0.5, 1.0)
    if neu:
        col, n = grundputz(X, Y, nr, fl)
        norm[..., :2] = n[..., :2]
    else:
        col = np.array((0.74, 0.67, 0.55)) * ((1 + (vn(X * 40, Y * 40, 5) - 0.5) * 0.16) * (1 + (nr - 0.5) * 0.30) * (1 - 0.20 * stufe(0.55, 0.85, fl)))[..., None]
    sn = vn(X * 5, 0, 3) * 0.6 + vn(X * 17, 0, 6) * 0.4
    col = col * (1 - stufe(0.30 + sn * 0.2, 0.0, Y) * 0.30)[..., None]
    wf = vn(X * 1.3 + 5, Y * 0.45 + 5, 5) * 0.7 + vn(X * 4, Y * 1.5, 0) * 0.3
    ring = stufe(0.56, 0.60, wf) * (1 - stufe(0.60, 0.68, wf))
    col = mix(col, col * np.array((0.86, 0.80, 0.66)), stufe(0.60, 0.70, wf) * 0.35 + ring * 0.35)
    col = mix(col, col * 0.82, stufe(0.78, 0.9, vn(X * 12, Y * 3, 0)) * stufe(1.6, 0.4, Y) * 0.5)
    if spuren:
        for feld, mitte in ((0, 1.0), (4, 3.0)):
            nah = np.abs(X - mitte) < 0.5
            col = np.where(nah[..., None], elektrik(col, X, Y, mitte, feld), col)
    return srgb(col), norm


BLEND = r'''
import bpy, sys, mathutils, math
d, n = sys.argv[-2], sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
bpy.ops.mesh.primitive_plane_add(size=1); o = bpy.context.object; o.scale = (4.0, 2.6, 1); o.rotation_euler = (math.pi / 2, 0, 0)
m = bpy.data.materials.new("m"); m.use_nodes = True; o.data.materials.append(m); nt = m.node_tree; b = nt.nodes["Principled BSDF"]
b.inputs["Roughness"].default_value = 0.9
a = nt.nodes.new("ShaderNodeTexImage"); a.image = bpy.data.images.load(d + "/" + n + "_a.png"); nt.links.new(a.outputs[0], b.inputs["Base Color"])
t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(d + "/" + n + "_n.png"); t.image.colorspace_settings.name = "Non-Color"
nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(t.outputs[0], nm.inputs["Color"]); nt.links.new(nm.outputs[0], b.inputs["Normal"])
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.5, 0.52, 0.56, 1); bg.inputs[1].default_value = 0.55
l = bpy.data.lights.new("s", "SUN"); l.energy = 2.2; lo = bpy.data.objects.new("s", l); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(55), math.radians(-55), 0)
c = bpy.data.cameras.new("c"); c.type = "ORTHO"; c.ortho_scale = 4.0 if "nah" not in n else 0.8; co = bpy.data.objects.new("c", c); sc.collection.objects.link(co)
co.location = (0, -5, 0) if "nah" not in n else (-1.0, -5, -0.85); co.rotation_euler = (math.pi / 2, 0, 0); sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = 32; sc.cycles.use_denoising = False
sc.render.resolution_x = 560; sc.render.resolution_y = 364; sc.view_settings.view_transform = "Standard"
sc.render.filepath = d + "/" + n + ".png"; bpy.ops.render.render(write_still=True)
'''

if __name__ == "__main__":
    ziel, ordner = sys.argv[1], sys.argv[2].replace("\\", "/")
    blender = sys.argv[3] if len(sys.argv) > 3 else r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
    os.makedirs(ordner, exist_ok=True)
    skript = ordner + "/render.py"; open(skript, "w", encoding="utf-8").write(BLEND)
    bilder = [("alt", False, False, "ALT (Nachbau): glatter Putz, Feinkorn aus Plaster001"), ("neu", True, False, "NEU: Scan-Grundputz ohne Kachelreihen, gestreute Abplatzer"),
              ("spur", True, True, "NEU mit Dose und Schlitz (nur an glatten Wandsäulen)"), ("spur_nah", True, True, "NEU nah (0,8 m breit)")]
    f = ImageFont.truetype("arial.ttf", 17); fett = ImageFont.truetype("arialbd.ttf", 18)
    s = Image.new("RGB", (560, 32 + (len(bilder) + 1) * 392), (28, 28, 28)); d = ImageDraw.Draw(s)
    d.text((8, 6), "Blender-Vorschau, kein Spielbild (Wand 4 x 2,6 m)", font=fett, fill=(255, 210, 60))
    for i, (n, neu, spuren, text) in enumerate(bilder):
        a, nm = wand(neu, spuren)
        for karte, bild in (("a", a), ("n", nm)): Image.fromarray((np.clip(bild, 0, 1) * 255).astype(np.uint8)).save("%s/%s_%s.png" % (ordner, n, karte))
        subprocess.run([blender, "--factory-startup", "-b", "-P", skript, "--", ordner, n], check=True, capture_output=True)
        y = 32 + i * 392
        d.text((8, y + 4), text, font=f, fill=(235, 235, 235)); s.paste(Image.open("%s/%s.png" % (ordner, n)).convert("RGB"), (0, y + 26))
    PPM = 3200                                                                 # Dose sehr nah, direkt aus der nachgerechneten Albedo (ohne Licht)
    mitte = 1.0; du = (h31(np.floor(mitte * 2 + 0.5) + 3, 3, 3) - 0.5) * 0.36
    X, Y = np.meshgrid(mitte + du - 0.0875 + (np.arange(560) + 0.5) / PPM, 0.30 + 0.057 - (np.arange(364) + 0.5) / PPM)
    nah = srgb(elektrik(grundputz(X, Y, 0.5, np.zeros_like(X))[0], X, Y, mitte, 0))
    y = 32 + len(bilder) * 392
    d.text((8, y + 4), "Dose sehr nah (17,5 cm breit), nur Farbe ohne Licht", font=f, fill=(235, 235, 235))
    s.paste(Image.fromarray((np.clip(nah, 0, 1) * 255).astype(np.uint8)), (0, y + 26))
    s.save(ziel, quality=86)
