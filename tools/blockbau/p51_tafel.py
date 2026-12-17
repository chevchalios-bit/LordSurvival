"""Vorschau Innenputz (kein Spielbild): rechnet die Rueckseiten-Logik aus wandset_stein.gdshader mit numpy nach (Rauschen nur sinngemaess),
rendert die Wand in Blender und setzt die Bilder einspaltig zusammen. Aufruf: python p51_tafel.py <ziel.jpg> <arbeitsordner> [blender.exe]"""
import os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

WURZEL = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MAT = os.path.join(WURZEL, "game", "assets", "materials", "innenputz", "innenputz_cc0_")
B, H, PPM = 4.0, 2.6, 400


def vn(x, y, seed):
    r = np.random.default_rng(seed).random((256, 256))
    xi, yi = np.floor(x).astype(int), np.floor(y).astype(int); fx, fy = x - xi, y - yi
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    g = lambda i, j: r[i % 256, j % 256]
    return (g(xi, yi) * (1 - fx) + g(xi + 1, yi) * fx) * (1 - fy) + (g(xi, yi + 1) * (1 - fx) + g(xi + 1, yi + 1) * fx) * fy


def stufe(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def mix(a, b, m): return a + (b - a) * m[..., None]


def lin(a): return np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)


def srgb(a): return np.where(a <= 0.0031308, a * 12.92, 1.055 * np.clip(a, 0, 1) ** (1 / 2.4) - 0.055)


def probe(karte, u, v):
    a = np.asarray(Image.open(MAT + karte + ".jpg").convert("RGB"), np.float32) / 255.0; h, w, _ = a.shape
    return a[(np.mod(v / 0.71, 1) * h).astype(int) % h, (np.mod(u / 1.48, 1) * w).astype(int) % w]


def wand(neu, spuren):
    X, Y = np.meshgrid((np.arange(int(B * PPM)) + 0.5) / PPM, H - (np.arange(int(H * PPM)) + 0.5) / PPM)
    nr = vn(X * 0.7, Y * 0.7, 1) * 0.6 + vn(X * 2.3, Y * 2.3, 2) * 0.4; fl = vn(X * 0.4 + 9, Y * 0.4, 3)
    misch = stufe(0.44, 0.56, vn(X * 1.1, Y * 1.9, 4))
    norm = np.zeros(X.shape + (3,), np.float32) + (0.5, 0.5, 1.0)
    if neu:
        t = mix(lin(probe("diff", X, -Y)), lin(probe("diff", -X + 0.37 * 1.48, -Y + 0.5 * 0.71)), misch)
        kr = 0.25 + 1.05 * stufe(0.42, 0.70, vn(X * 0.9 + 3, Y * 1.3, 29))
        col = np.array((0.70, 0.64, 0.53)) * np.maximum(mix(np.ones_like(t), t / np.array((0.4394, 0.4206, 0.3685)), kr), 0.2) * ((1 + (nr - 0.5) * 0.12) * (1 - 0.12 * stufe(0.55, 0.85, fl)))[..., None]
        n2 = probe("nor_gl", -X + 0.37 * 1.48, -Y + 0.5 * 0.71).copy(); n2[..., 0] = 1 - n2[..., 0]
        norm = mix(probe("nor_gl", X, -Y), n2, misch)
    else:
        col = np.array((0.74, 0.67, 0.55)) * ((1 + (vn(X * 40, Y * 40, 5) - 0.5) * 0.16) * (1 + (nr - 0.5) * 0.30) * (1 - 0.20 * stufe(0.55, 0.85, fl)))[..., None]
    sn = vn(X * 5, X * 0, 6) * 0.6 + vn(X * 17, X * 0, 7) * 0.4
    col = col * (1 - stufe(0.30 + sn * 0.2, 0.0, Y) * 0.30)[..., None]
    wf = vn(X * 1.3 + 5, Y * 0.45, 8) * 0.7 + vn(X * 4, Y * 1.5, 9) * 0.3
    ring = stufe(0.56, 0.60, wf) * (1 - stufe(0.60, 0.68, wf))
    col = mix(col, col * np.array((0.86, 0.80, 0.66)), stufe(0.60, 0.70, wf) * 0.35 + ring * 0.35)
    col = mix(col, col * 0.82, stufe(0.78, 0.9, vn(X * 12, Y * 3, 10)) * stufe(1.6, 0.4, Y) * 0.5)
    if spuren:
        for u0, offen in ((1.15, True), (2.95, False)):
            du = X - u0; oben = (Y > 0.30) & (Y < 2.45)
            rand = (vn(Y * 14, Y * 0, 11) - 0.5) * 0.018
            schlitz = (1 - stufe(0.0195, 0.0245, np.abs(du + rand))) * oben
            col = mix(col, col * np.array((0.60, 0.59, 0.58)) * (0.85 + 0.3 * vn(X * 55, Y * 55, 12))[..., None], schlitz)
            if offen: col = mix(col, np.zeros_like(col) + 0.025, (np.abs(du - 0.006 * np.sin(Y * 9)) < 0.004) * ((Y > 0.3) & (Y < 1.15)) * 1.0)
            d = np.hypot(du, Y - 0.30)
            col = mix(col, col * 0.62, 1.0 * (d < 0.048)); col = mix(col, np.zeros_like(col) + 0.028, 1.0 * (d < 0.034))
            col = mix(col, np.zeros_like(col) + (0.20, 0.09, 0.04), 1.0 * (np.hypot(np.abs(du) - 0.041, Y - 0.30) < 0.006))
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
c = bpy.data.cameras.new("c"); c.type = "ORTHO"; c.ortho_scale = 4.0 if "nah" not in n else 1.4; co = bpy.data.objects.new("c", c); sc.collection.objects.link(co)
co.location = (0, -5, 0) if "nah" not in n else (-0.85, -5, -0.75); co.rotation_euler = (math.pi / 2, 0, 0); sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = 32; sc.cycles.use_denoising = False
sc.render.resolution_x = 560; sc.render.resolution_y = 364; sc.view_settings.view_transform = "Standard"
sc.render.filepath = d + "/" + n + ".png"; bpy.ops.render.render(write_still=True)
'''

if __name__ == "__main__":
    ziel, ordner = sys.argv[1], sys.argv[2].replace("\\", "/")
    blender = sys.argv[3] if len(sys.argv) > 3 else r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
    os.makedirs(ordner, exist_ok=True)
    skript = ordner + "/render.py"; open(skript, "w", encoding="utf-8").write(BLEND)
    bilder = [("alt", False, False, "ALT (Nachbau): glatter Putz, Feinkorn aus Plaster001"), ("neu", True, False, "NEU: geweisster Putz aus cc0-Scan, Risse, Abplatzer"),
              ("spur", True, True, "NEU mit Spuren: Dosenlöcher, Leitungsschlitz, Kabel"), ("spur_nah", True, True, "NEU nah (1,4 m breit)")]
    f = ImageFont.truetype("arial.ttf", 17); fett = ImageFont.truetype("arialbd.ttf", 18)
    s = Image.new("RGB", (560, 32 + len(bilder) * 392), (28, 28, 28)); d = ImageDraw.Draw(s)
    d.text((8, 6), "Blender-Vorschau, kein Spielbild (Wand 4 x 2,6 m)", font=fett, fill=(255, 210, 60))
    for i, (n, neu, spuren, text) in enumerate(bilder):
        a, nm = wand(neu, spuren)
        for karte, bild in (("a", a), ("n", nm)): Image.fromarray((np.clip(bild, 0, 1) * 255).astype(np.uint8)).save("%s/%s_%s.png" % (ordner, n, karte))
        subprocess.run([blender, "--factory-startup", "-b", "-P", skript, "--", ordner, n], check=True, capture_output=True)
        y = 32 + i * 392
        d.text((8, y + 4), text, font=f, fill=(235, 235, 235)); s.paste(Image.open("%s/%s.png" % (ordner, n)).convert("RGB"), (0, y + 26))
    s.save(ziel, quality=86)
