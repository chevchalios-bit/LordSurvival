"""Vorschau Innenputz (kein Spielbild): rechnet die Rueckseiten-Logik aus wandset_stein.gdshader mit numpy nach (Rauschen nur sinngemaess,
Tiefenversatz passend zur Kamera) und rendert die Wand perspektivisch in Blender.
Aufruf: python p51_tafel.py <ziel.jpg> <arbeitsordner> [altbild.jpg alt_oben alt_hoehe]"""
import json, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

WURZEL = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MAT = os.path.join(WURZEL, "game", "assets", "materials", "innenputz", "innenputz_cc0_")
B, H = 4.0, 2.6
BLENDER = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"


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
    """ip_platz aus dem Shader: Abdeckung, Richtung u, Richtung oben, Abstand q, Saum."""
    pwx = px + (vn(px * 2.6 / rmax, py * 2.6 / rmax, salz) - 0.5) * rmax * 0.8 + (vn(px * 9 / rmax, py * 9 / rmax, salz + 4) - 0.5) * rmax * 0.22
    pwy = py + (vn(px * 2.6 / rmax, py * 2.6 / rmax, salz + 9) - 0.5) * rmax * 0.8 + (vn(px * 9 / rmax, py * 9 / rmax, salz + 7) - 0.5) * rmax * 0.22
    rx, ry = 0.8 * pwx - 0.6 * pwy, 0.6 * pwx + 0.8 * pwy
    i0, j0 = np.floor(rx / zelle), np.floor(ry / zelle)
    cov = np.zeros(px.shape); du = np.zeros(px.shape); dv = np.zeros(px.shape); q_ = np.full(px.shape, 9.0); saum = np.zeros(px.shape)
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
            c = np.where(da, 1 - stufe(0.96, 1.02, q), 0.0)
            saum = np.maximum(saum, np.where(da, stufe(1.22, 1.03, q) * (1 - c), 0.0))
            nah = da & (q < q_); n = np.maximum(np.hypot(dx, dy), 1e-4)
            du = np.where(nah, dx / n, du); dv = np.where(nah, dy / n, dv); cov = np.where(nah, c, cov); q_ = np.where(nah, q, q_)
    return cov, du, dv, q_, saum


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
    return col, nm


def abplatzer(X, Y, col, nm, offx, offy, aa):
    """Abplatzer-Block aus dem Shader; offx/offy = Blickrichtung in der Wandebene / Anteil senkrecht."""
    sx, sy = 37.3 * 3, 11.7 * 3; paX, paY = X + sx, Y + sy
    haeuf = stufe(0.30, 0.70, vn(paX * 0.6, paY * 0.6, 29))
    par = {True: (1.5, 0.28 + 0.45 * haeuf, 0.08, 0.28, 101.0), False: (0.27, 0.20 + 0.42 * haeuf, 0.006, 0.030, 131.0)}
    gr, kl = platz(paX, paY, *par[True]), platz(paX, paY, *par[False])
    gross = gr[0] >= kl[0]
    ab = [np.where(gross, gr[i], kl[i]) for i in range(4)]
    rg = gr[4] > kl[4]; staerke = np.maximum(gr[4], kl[4]) * 0.16
    nm[..., 0] += np.where(rg, gr[1], kl[1]) * staerke; nm[..., 1] += np.where(rg, gr[2], kl[2]) * staerke
    korn = vn(paX * 180, paY * 180, 3)
    for ist in (True, False):
        maske = (gross == ist) & (ab[0] > 0.001)
        tief = 0.016 if ist else 0.004
        hl = par[ist][1]
        bo = platz(paX - offx * tief, paY - offy * tief, par[ist][0], hl, *par[ist][2:])
        flanke = bo[0] < 0.5
        wx, wy = X - offx * tief, Y - offy * tief
        if ist:
            lage = np.floor(wy * 12); xs = wx * 4 + 0.5 * np.mod(lage, 2)
            imx, imy = fract(xs) * 0.25, fract(wy * 12) / 12
            rdx, rdy = np.minimum(imx, 0.25 - imx), np.minimum(imy, 1 / 12 - imy)
            fuge = 1 - stufe(0.006 - aa, 0.006 + aa, np.minimum(rdx, rdy))
            hs = h31(np.floor(xs), lage, 57)
            stein = mix(np.zeros(X.shape + (3,)) + (0.34, 0.15, 0.10), np.array((0.50, 0.25, 0.15)), hs) * ((0.80 + 0.40 * vn(wx * 70, wy * 70, 8)) * (0.90 + 0.20 * korn))[..., None]
            moertel = np.array((0.45, 0.41, 0.34)) * (0.70 + 0.55 * korn)[..., None]
            rest = stufe(0.52, 0.66, vn(wx * 22, wy * 22, 61) + 0.45 * stufe(0.55, 1.0, bo[3]) - 0.12)
            innen = mix(mix(stein, moertel * 1.08, rest), moertel * 0.80, fuge)
            nkx = np.where(imx < 0.125, -1.0, 1.0) * (1 - stufe(0.006, 0.013, rdx)) * (rdx >= 0.004) * 0.55 * (1 - rest) + (vn(wx * 90, wy * 90, 1) - 0.5) * 0.55
            nky = np.where(imy < 1 / 24, -1.0, 1.0) * (1 - stufe(0.006, 0.013, rdy)) * (rdy >= 0.004) * 0.55 * (1 - rest) + (vn(wx * 90, wy * 90, 2) - 0.5) * 0.55
        else:
            innen = np.array((0.47, 0.42, 0.33)) * ((0.70 + 0.55 * korn) * (0.90 + 0.20 * vn(paX * 40, paY * 40, 5)))[..., None]
            nkx, nky = (vn(paX * 110, paY * 110, 1) - 0.5) * 0.6, (vn(paX * 110, paY * 110, 2) - 0.5) * 0.6
        ol = np.maximum(np.hypot(offx + 1e-5, offy + 1e-5), 1e-6)
        innen = np.where(flanke[..., None], np.array((0.56, 0.50, 0.40)) * (0.75 + 0.45 * korn)[..., None], innen)
        nkx = np.where(flanke, (offx + 1e-5) / ol * 0.95, nkx); nky = np.where(flanke, (offy + 1e-5) / ol * 0.95, nky)
        lippe = stufe(0.78, 0.97, ab[3])
        nkx = nkx - ab[1] * lippe * 0.75; nky = nky - ab[2] * lippe * 0.75
        innen = innen * (1 - 0.35 * stufe(0.55, 1.0, bo[3]) * np.maximum(bo[2], 0) * (1.0 if ist else 0.5) - (0.08 if ist else 0.0))[..., None]
        m = np.where(maske, ab[0], 0.0)
        col = mix(col, innen, m)
        nm[..., 0] = nm[..., 0] + (nkx * 0.5 + 0.5 - nm[..., 0]) * m; nm[..., 1] = nm[..., 1] + (nky * 0.5 + 0.5 - nm[..., 1]) * m
    return col, nm


def wand(x0, x1, y0, y1, ppm, cam):
    """cam = (x, y, Abstand) in Wandkoordinaten."""
    X, Y = np.meshgrid(x0 + (np.arange(int((x1 - x0) * ppm)) + 0.5) / ppm, y1 - (np.arange(int((y1 - y0) * ppm)) + 0.5) / ppm)
    nr = vn(X * 0.7, Y * 0.7, 0) * 0.6 + vn(X * 2.3 + 3, Y * 2.3 + 3, 3) * 0.4; fl = vn(X * 0.4 + 9, Y * 0.4 + 9, 9)
    col, n = grundputz(X, Y, nr, fl)
    norm = np.zeros(X.shape + (3,), np.float32) + (0.5, 0.5, 1.0); norm[..., :2] = n[..., :2]
    vx, vy, vz = cam[0] - X, cam[1] - Y, cam[2] + 0 * X; L = np.sqrt(vx * vx + vy * vy + vz * vz)
    nz = np.maximum(vz / L, 0.35)
    col, norm = abplatzer(X, Y, col, norm, vx / L / nz, vy / L / nz, 0.7 / ppm)
    sn = vn(X * 5, 0, 3) * 0.6 + vn(X * 17, 0, 6) * 0.4
    col = col * (1 - stufe(0.30 + sn * 0.2, 0.0, Y) * 0.30)[..., None]
    wf = vn(X * 1.3 + 5, Y * 0.45 + 5, 5) * 0.7 + vn(X * 4, Y * 1.5, 0) * 0.3
    ring = stufe(0.56, 0.60, wf) * (1 - stufe(0.60, 0.68, wf))
    col = mix(col, col * np.array((0.86, 0.80, 0.66)), stufe(0.60, 0.70, wf) * 0.35 + ring * 0.35)
    col = mix(col, col * 0.82, stufe(0.78, 0.9, vn(X * 12, Y * 3, 0)) * stufe(1.6, 0.4, Y) * 0.5)
    return srgb(col), norm


def mitte_ausbruch():
    """Mitte eines grossen Ausbruchs in Augennaehe (fuer die Nahaufnahme)."""
    X, Y = np.meshgrid(np.arange(0.7, 3.3, 0.02), np.arange(0.6, 1.9, 0.02))
    haeuf = stufe(0.30, 0.70, vn((X + 111.9) * 0.6, (Y + 35.1) * 0.6, 29))
    c = platz(X + 111.9, Y + 35.1, 1.5, 0.28 + 0.45 * haeuf, 0.08, 0.28, 101.0)[0] > 0.5
    dicht = np.asarray(Image.fromarray((c * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5)), float)
    j, i = np.unravel_index(np.argmax(dicht), dicht.shape); return float(X[j, i]), float(Y[j, i])


BLEND = r'''
import bpy, sys, math, mathutils, json
d, n, J = sys.argv[-3], sys.argv[-2], json.loads(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
x0, x1, y0, y1 = J["feld"]
bpy.ops.mesh.primitive_plane_add(size=1); o = bpy.context.object; o.scale = (x1 - x0, y1 - y0, 1); o.rotation_euler = (math.pi / 2, 0, 0)
o.location = ((x0 + x1) / 2, 0, (y0 + y1) / 2)
m = bpy.data.materials.new("m"); m.use_nodes = True; o.data.materials.append(m); nt = m.node_tree; b = nt.nodes["Principled BSDF"]
b.inputs["Roughness"].default_value = 0.9
a = nt.nodes.new("ShaderNodeTexImage"); a.image = bpy.data.images.load(d + "/" + n + "_a.png"); a.extension = "EXTEND"; nt.links.new(a.outputs[0], b.inputs["Base Color"])
t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(d + "/" + n + "_n.png"); t.image.colorspace_settings.name = "Non-Color"; t.extension = "EXTEND"
nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(t.outputs[0], nm.inputs["Color"]); nt.links.new(nm.outputs[0], b.inputs["Normal"])
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.5, 0.52, 0.56, 1); bg.inputs[1].default_value = 0.55
l = bpy.data.lights.new("s", "SUN"); l.energy = 2.4; lo = bpy.data.objects.new("s", l); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(52), math.radians(-40), 0)
c = bpy.data.cameras.new("c"); c.angle = math.radians(J["fov"]); c.clip_start = 0.02; co = bpy.data.objects.new("c", c); sc.collection.objects.link(co); sc.camera = co
cam, ziel = J["cam"], J["ziel"]
co.location = (cam[0], -cam[2], cam[1]); co.rotation_euler = (mathutils.Vector((ziel[0], 0, ziel[1])) - co.location).to_track_quat("-Z", "Y").to_euler()
sc.render.engine = "CYCLES"; sc.cycles.samples = 32; sc.cycles.use_denoising = False
sc.render.resolution_x = 760; sc.render.resolution_y = 500; sc.view_settings.view_transform = "Standard"
sc.render.filepath = d + "/" + n + ".png"; bpy.ops.render.render(write_still=True)
'''

if __name__ == "__main__":
    ziel, ordner = sys.argv[1], sys.argv[2].replace("\\", "/")
    os.makedirs(ordner, exist_ok=True)
    if "godot" in subprocess.run(["tasklist"], capture_output=True, text=True, errors="ignore").stdout.lower(): sys.exit("Godot laeuft - kein Render.")
    skript = ordner + "/render.py"; open(skript, "w", encoding="utf-8").write(BLEND)
    mx, my = mitte_ausbruch()
    ansichten = [("fern", "NEU aus 3 m (Wand 4 x 2,6 m)", (0, 4, 0, 2.6), 420, (2.7, 1.6, 2.95), (2.0, 1.3), 60),
                 ("nah", "NEU nah, frontal (grosser Abplatzer)", (mx - 0.6, mx + 0.6, my - 0.45, my + 0.45), 1100, (mx, my, 0.85), (mx, my), 46),
                 ("schraeg", "NEU nah, schraeg (Tiefe, Putzflanke)", (mx - 0.6, mx + 0.6, my - 0.45, my + 0.45), 1100, (mx + 0.62, my + 0.18, 0.55), (mx, my), 46)]
    bilder = []
    for n, text, feld, ppm, cam, blick, fov in ansichten:
        a, nm = wand(*feld, ppm, cam)
        for karte, bild in (("a", a), ("n", nm)): Image.fromarray((np.clip(bild, 0, 1) * 255).astype(np.uint8)).save("%s/%s_%s.png" % (ordner, n, karte))
        subprocess.run([BLENDER, "--factory-startup", "--disable-autoexec", "-b", "-t", "8", "--python-exit-code", "1", "-P", skript, "--", ordner, n,
                        json.dumps(dict(feld=feld, cam=cam, ziel=blick, fov=fov))], check=True, capture_output=True)
        bilder.append((text, Image.open("%s/%s.png" % (ordner, n)).convert("RGB")))
    if len(sys.argv) > 5:
        alt = Image.open(sys.argv[3]).convert("RGB").crop((0, int(sys.argv[4]), 560, int(sys.argv[4]) + int(sys.argv[5])))
        bilder.insert(0, ("ALT: gemalte Dose und Schlitz", alt.resize((760, round(760 * alt.height / 560)))))
    f = ImageFont.truetype("arial.ttf", 17); fett = ImageFont.truetype("arialbd.ttf", 18)
    s = Image.new("RGB", (1520, 32 + 2 * 526), (28, 28, 28)); d = ImageDraw.Draw(s)
    d.text((8, 6), "Innenputz - Blender-Vorschau, kein Spielbild (Shaderlogik in numpy nachgerechnet)", font=fett, fill=(255, 210, 60))
    for i, (text, bild) in enumerate(bilder):
        x, y = (i % 2) * 760, 32 + (i // 2) * 526
        d.text((x + 8, y + 4), text, font=f, fill=(235, 235, 235)); s.paste(bild, (x, y + 26))
    s.save(ziel, quality=86)
