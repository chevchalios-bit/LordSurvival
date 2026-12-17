#!/usr/bin/env python3
"""Vorschautafel zu p48 (Beton/Stahlbeton-Muster). ALT = Nachbau des heutigen Spielbilds (Shader beton_sicht / wandset_stein:
gleicher Scan in Weltkoordinaten, Beton mit Tafeln 2,5 x 1,25 m), plus echtes Spielbild v35 aus docs/qs. Alles Blender Cycles, ein Prozess nach dem anderen."""
import json, math, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import glbbau
from glbbau import Mesh, write_glb
import p48_beton_muster as P

VS = r"E:\LordSurvival\_arbeit\pbr_vorschau.py"


def alt_mat(art):
    """4 x 4 m ALT-Bild (2048 px, 512 Texel/m), Weltabbildung wie im Spiel."""
    s = P.scan(art)
    def kachel(k):
        a = Image.fromarray(s[k].astype(np.uint8)).resize((1024, 1024), Image.LANCZOS)
        return np.tile(np.asarray(a, np.float32), (2, 2, 1))
    c = kachel("diff"); n = kachel("nor_gl") / 127.5 - 1; r = kachel("arm")[..., 1] / 255
    if art == "beton":
        px = 512.0; im = Image.new("L", (2048, 2048), 255); d = ImageDraw.Draw(im)
        for i in range(0, 3):
            x = int((i * 2.5 - 0.35 + 0.5) * px); d.line([(x, 0), (x, 2048)], fill=190, width=2)
        for j in range(0, 4):
            y = int(2048 - j * 1.25 * px); d.line([(0, y), (2048, y)], fill=190, width=2)
        for i in range(-1, 3):
            for j in range(0, 4):
                for sx in (0.3, 0.95, 1.55, 2.2):
                    for sy in (0.32, 0.93):
                        x = (i * 2.5 - 0.35 + sx) * px; y = 2048 - (j * 1.25 + sy) * px; d.ellipse([x - 13, y - 13, x + 13, y + 13], fill=140)
        c = c * (np.asarray(im, np.float32) / 255)[..., None]
    return P.mat("ls_alt_%s" % art, c, n, np.clip(r, 0.5, 1))


def alt_wand(mt, x0, x1, hoehe, fenster=None, z=0.5):
    """ALT-Wand aus glatten Quadern; UV in Weltmetern / 4."""
    m = Mesh()
    def q(p, uv, h): P.viereck(m, mt, p, uv, h)
    def front(a, b, c_, d):
        p = [(a, c_, z), (b, c_, z), (b, d, z), (a, d, z)]; q(p, [(v[0] / 4 + 0.125, 1 - v[1] / 4) for v in p], (0, 0, 1))
    teile = [(x0, x1, 0, hoehe)]
    if fenster:
        fx0, fx1, fy0, fy1 = fenster
        teile = [(x0, x1, 0, fy0), (x0, x1, fy1, hoehe), (x0, fx0, fy0, fy1), (fx1, x1, fy0, fy1)]
        for a, b, h in (((fx0, fy0), (fx1, fy0), (0, 1, 0)), ((fx1, fy0), (fx1, fy1), (-1, 0, 0)), ((fx1, fy1), (fx0, fy1), (0, -1, 0)), ((fx0, fy1), (fx0, fy0), (1, 0, 0))):
            p = [(a[0], a[1], z), (b[0], b[1], z), (b[0], b[1], z - 1), (a[0], a[1], z - 1)]; q(p, [((v[0] + v[2]) / 4, 1 - (v[1] + v[2]) / 4) for v in p], h)
    for t in teile: front(*t)
    for x, h in ((x0, -1), (x1, 1)):
        p = [(x, 0, z), (x, 0, z - 1), (x, hoehe, z - 1), (x, hoehe, z)]; q(p, [(v[2] / 4, 1 - v[1] / 4) for v in p], (h, 0, 0))
    p = [(x0, hoehe, z), (x1, hoehe, z), (x1, hoehe, z - 1), (x0, hoehe, z - 1)]; q(p, [(v[0] / 4, v[2] / 4) for v in p], (0, 1, 0))
    return m


def anhaengen(ziel, quelle, t=(0, 0, 0)):
    for mt, d in quelle.prims.items():
        z = ziel._p(mt); o = len(z["P"])
        z["P"].extend([(p[0] + t[0], p[1] + t[1], p[2] + t[2]) for p in d["P"]])
        for k in ("N", "T", "C", "S"): z[k].extend(d[k])
        z["I"].extend([i + o for i in d["I"]])


_boden = []
def szene(pfad, teile):
    m = Mesh()
    for q, t in teile: anhaengen(m, q, t)
    if not _boden: _boden.append(glbbau.Mat("ls_vorschau_boden", "x", custom=P.mat("b", np.zeros((4, 4, 3)) + (92, 88, 72), np.zeros((4, 4, 3)) + (0, 0, 1.0), 0.95).custom))
    P.viereck(m, _boden[0], [(-30, -0.001, -20), (30, -0.001, -20), (30, -0.001, 30), (-30, -0.001, 30)], [(0, 0), (1, 0), (1, 1), (0, 1)], (0, 1, 0))
    write_glb(pfad, "szene", m)


def neu_wand(alle, art, zust="heil"):
    """5 m breit, 3 m hoch: Sockelreihe, Fensterblock, vier Varianten gemischt, Ecke rechts."""
    def g(form, z="heil", v=1):
        k = (art, form, z, v)
        if k not in alle: k = (art, form, "heil", v)
        return alle[k]
    teile = []
    for x in (-2, -1, 0, 1): teile.append((g("sockel", zust), (x, 0, 0)))
    teile.append((g("ecke", zust, 2), (2, 0, 0)))
    for x, v in zip((-2, -1, 0, 1), (2, 1, 3, 1)):
        if x == 0: teile.append((g("fenster", zust), (x, 1, 0)))
        else: teile.append((g("voll", zust, v), (x, 1, 0)))
    for x, v in zip((-2, -1, 0, 1), (1, 3, 2, 3)): teile.append((g("voll", zust, v), (x, 2, 0)))
    teile += [(g("ecke", zust), (2, 1, 0)), (g("ecke", zust), (2, 2, 0))]
    return teile


def tafel(ziel, arbeit, alle):
    os.makedirs(arbeit, exist_ok=True); jobs = []
    def job(key, teile, kam, w, h):
        p = os.path.join(arbeit, key + ".glb"); szene(p, teile)
        jobs.append(dict(titel=key, glb=p, kamera=kam, aus=os.path.join(arbeit, key + ".png"), w=w, h=h))
    for art in ("beton", "stahlbeton"):
        am = alt_mat(art)
        aw = [(alt_wand(am, -2.5, 2.5, 3.0, fenster=(-0.36, 0.36, 1.16, 1.84)), (0, 0, 0))]
        nw = neu_wand(alle, art)
        nah = [0.75, 1.0, 0.45, 30, 6, 2.3, 55]; w5 = [0.0, 1.45, 0.3, 24, 4, 6.0, 62]; w20 = [0.0, 1.45, 0.3, 14, 2, 20.0, 30]
        for tag, teile in (("alt", aw), ("neu", nw)):
            job("%s_%s_nah" % (art, tag), teile, nah, 900, 600)
            job("%s_%s_20" % (art, tag), teile, w20, 450, 340)
            job("%s_%s_flach" % (art, tag), [(alt_wand(am, -0.5, 0.5, 1.0), (0, 0, 0))] if tag == "alt" else [(alle[(art, "voll", "heil", 1)], (0, 0, 0))], [0.0, 0.5, 0.5, 0, 0, 2.2, 30], 450, 450)
        job("%s_wand5" % art, nw, w5, 900, 640)
        job("%s_wand5v" % art, neu_wand(alle, art, "verwittert"), w5, 900, 640)
        job("%s_fenster" % art, [(alle[(art, "fenster", "heil", 1)], (0, 0, 0))], [0.0, 0.45, 0.45, 22, 6, 1.75, 40], 450, 450)
        job("%s_sockel" % art, [(alle[(art, "sockel", "heil", 1)], (-0.5, 0, 0)), (alle[(art, "ecke", "heil", 2)], (0.5, 0, 0))], [0.2, 0.42, 0.5, 30, 10, 2.3, 45], 450, 450)
        for z in P.ZUST:
            job("%s_z_%s" % (art, z), [(alle[(art, "voll", z, 1)], (0, 0, 0))], [0.0, 0.48, 0.45, 24, 9, 1.85, 40], 450, 450)
    rendern(jobs, arbeit); zusammen(ziel, arbeit)


def zusammen(ziel, arbeit):
    F = ImageFont.truetype("arial.ttf", 22); FK = ImageFont.truetype("arial.ttf", 18)
    def lade(k):
        im = Image.open(os.path.join(arbeit, k + ".png")).convert("RGBA"); bg = Image.new("RGBA", im.size, (150, 168, 188, 255)); bg.alpha_composite(im); return bg.convert("RGB")
    def ton(k):
        a = np.asarray(Image.open(os.path.join(arbeit, k + ".png")).convert("RGBA"), np.float32)
        h, w = a.shape[:2]; m = a[int(h * 0.3):int(h * 0.7), int(w * 0.3):int(w * 0.7), :3].mean((0, 1)); return m
    v35 = Image.open(os.path.join(P.WURZEL, "docs", "qs", "bilder_wandsets_v3", "beton_stahlbeton_v35.png")).convert("RGB")
    spiel = {"beton": [(4, 1122, 796, 1642), (4, 1672, 796, 2192)], "stahlbeton": [(4, 22, 796, 542), (4, 572, 796, 1092)]}
    Cv = Image.new("RGB", (900, 12000), (22, 22, 22)); d = ImageDraw.Draw(Cv); y = 8; werte = {}
    def text(t, f=F, farbe=(255, 255, 255)):
        nonlocal y
        d.text((10, y + 4), t, font=f, fill=farbe); y += f.size + 12
    def bilder(keys, namen, br, ho):
        nonlocal y
        for i, k in enumerate(keys):
            Cv.paste(lade(k).resize((br, ho), Image.LANCZOS), (i * br, y)); d.text((i * br + 8, y + 6), namen[i], font=FK, fill=(0, 0, 0))
        y += ho + 6
    text("MUSTER Beton / Stahlbeton - Blender-Vorschau, kein Spielbild, nicht ausgerollt", F, (255, 220, 80))
    text("ALT = Nachbau des heutigen Spiel-Shaders (gleicher Scan, gleiche Kamera)", FK, (255, 220, 80))
    for art, titel in (("beton", "BETON"), ("stahlbeton", "STAHLBETON")):
        text(titel + " - ALT nah")
        bilder([art + "_alt_nah"], ["ALT"], 900, 600)
        text(titel + " - NEU nah (gleiche Kamera)")
        bilder([art + "_neu_nah"], ["NEU"], 900, 600)
        a, n = ton(art + "_alt_flach"), ton(art + "_neu_flach"); werte[art] = (a, n)
        text("Ton 1 m-Stueck von vorn (Mitte, RGB): ALT %d/%d/%d, NEU %d/%d/%d" % (tuple(a) + tuple(n)), FK)
        bilder([art + "_alt_flach", art + "_neu_flach"], ["ALT", "NEU"], 450, 450)
        text("5 m Wand NEU heil (Sockelreihe, Oeffnung, Ecke)")
        bilder([art + "_wand5"], ["heil"], 900, 640)
        text("5 m Wand NEU verwittert")
        bilder([art + "_wand5v"], ["verwittert"], 900, 640)
        text("Aus 20 m: links ALT, rechts NEU")
        bilder([art + "_alt_20", art + "_neu_20"], ["ALT", "NEU"], 450, 340)
        text("Laibung / Sockel mit Ecke")
        bilder([art + "_fenster", art + "_sockel"], ["Oeffnung", "Sockel + Ecke"], 450, 450)
        text("Zustaende")
        bilder([art + "_z_heil", art + "_z_verwittert"], ["heil (gebraucht)", "verwittert"], 450, 450)
        bilder([art + "_z_beschaedigt", art + "_z_zerstoert"], ["beschaedigt", "zerstoert"], 450, 450)
        text("Echtes Spielbild heute (v35, zum Vergleich), 10 m")
        im = v35.crop(spiel[art][0]); Cv.paste(im.resize((900, int(im.height * 900 / im.width)), Image.LANCZOS), (0, y)); y += int(im.height * 900 / im.width) + 6
    Cv.crop((0, 0, 900, y)).resize((720, y * 4 // 5), Image.LANCZOS).save(ziel, quality=82)
    for k, (a, n) in werte.items(): print("Ton", k, "ALT", a.round(1), "NEU", n.round(1))


def rendern(jobs, arbeit):
    sys.path.insert(0, os.path.dirname(VS)); import pbr_vorschau as V
    for wh in sorted({(j["w"], j["h"]) for j in jobs}):
        jf = os.path.join(arbeit, "job_%dx%d.json" % wh)
        json.dump(dict(bilder=[j for j in jobs if (j["w"], j["h"]) == wh], samples=40, breite=wh[0], hoehe=wh[1]), open(jf, "w", encoding="utf-8"))
        r = subprocess.run([V.BLENDER, "-b", "--factory-startup", "-t", "8", "--python-exit-code", "1", "-P", VS, "--", jf], capture_output=True, text=True, errors="ignore")
        if r.returncode: sys.exit(r.stdout[-4000:] + r.stderr[-2000:])
