"""Vorschaubild zum Fenster-Muster p46: ALT (p25, heil) und NEU in derselben Klinkerwand, nah / 5 m / 20 m, einspaltig.
Bildet die Material-Eingriffe des Spiels nach (WandsetStein.cs, fensterglas.gdshader): Profil x0,74, Alu-Sohlbank grau, Laibung = Klinker,
Glas nach Shader-Formel (ALT mit den geklemmten planaren UVs), Schmutzfahnen als Ersatz fuer das Decal. Trotzdem KEIN Spielbild.
Aufruf: python p46_fenster_muster_tafel.py <ziel.jpg> <arbeitsordner>"""
import copy, io, math, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
ZIEL, ARBEIT = sys.argv[1], sys.argv[2]
RUNDE2 = sys.argv[3] if len(sys.argv) > 3 else ""
sys.argv = sys.argv[:1]         # p18 (ueber p25 geladen) legt sonst argv[1] als Ordner an
import p22_fenster as F
import p25_fenster_block as B
import cc0mat as C
from glbbau import Mat, Mesh, write_glb

PBR = r"E:\LordSurvival\_arbeit\pbr_vorschau.py"
XS = (-2, 0, 2)         # Fensterzellen in der Wand (y = 1..2)
W_, H_ = 900, 640


def bild(b): return np.asarray(Image.open(io.BytesIO(b)).convert("RGB"), np.float32)
def lin(s): return np.where(s <= 0.04045, s / 12.92, ((s + 0.055) / 1.055) ** 2.4)
def srgb(l): return np.where(l <= 0.0031308, l * 12.92, 1.055 * np.maximum(l, 0) ** (1 / 2.4) - 0.055)


def png(a):
    b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(b, "PNG"); return b.getvalue()


def klinker():
    m = copy.copy(C.mat("Bricks097", 1.0, "heil"))
    m.custom = (F._f(bild(m.custom[0]) * (0.46, 0.37, 0.35)), m.custom[1], m.custom[2]); m.name = "v_klinker"; return m


def glas_spiel(m):
    orm = bild(m.custom[2]); alb = bild(m.custom[0]) / 255.0; n = orm.shape[0]
    dreck = np.clip((orm[..., 1] / 255.0 - 0.118) / 0.784, 0, 1)
    if getattr(m, "fit", False):
        yy, xx = np.mgrid[0:n, 0:n] / (n - 1)
        r = np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy)); t = np.clip(r / 0.10, 0, 1); kante = 1 - t * t * (3 - 2 * t)
    else:       # ALT: UV ausserhalb 0..1 -> Spiel klemmt auf die oberste Texturzeile, kante = 1
        dreck = np.full_like(dreck, dreck[0].mean()); alb = np.ones_like(alb) * alb[0].mean(0); kante = 1.0
    d = np.clip(dreck + kante * 0.25, 0, 1)[..., None]
    farbe = srgb(lin(np.array((0.0, 0.0, 0.0))) + np.array((0.010, 0.028, 0.022)) * (1 - d) + lin(alb) * 0.8 * d)
    a = np.clip((0.32 + 0.03) * (1 - d) + 0.85 * d, 0, 1)
    g = Mat("v_glas_%x" % id(m), "v", custom=(png(np.dstack([farbe * 255, a * 255])), m.custom[1], F._f(np.dstack([np.full((n, n), 255), (0.04 + 0.71 * d[..., 0]) * 255, np.zeros((n, n))]))), metal=1.0, rough=1.0, alpha=1.0, double=True)
    return g


def wie_spiel(m, wand):
    n = m.name
    if n.startswith("ls_laibung") and not n.startswith("ls_laibung_innen"): return wand
    if n.startswith("ls_fensterglas"): return glas_spiel(m)
    c = copy.copy(m)
    if n.startswith(("ls_pvcprofil", "ls_fensterlack")): c.custom = (F._f(bild(m.custom[0]) * 0.74), m.custom[1], m.custom[2])
    if n.startswith("ls_sohlbank_alu"): c.custom = (F._f(np.ones((8, 8, 3)) * (118, 120, 122)), m.custom[1], F._f(np.ones((8, 8, 3)) * (255, 133, 77)))
    return c


def dazu(ziel, quelle, t, wand, cache):
    for mat, d in quelle.prims.items():
        if mat not in cache: cache[mat] = wie_spiel(mat, wand)
        dd = ziel._p(cache[mat]); o = len(dd["P"])
        dd["P"].extend([(p[0] + t[0], p[1] + t[1], p[2] + t[2]) for p in d["P"]]); dd["N"].extend(d["N"]); dd["T"].extend(d["T"]); dd["I"].extend([o + i for i in d["I"]])
        dd["C"].extend([0] * len(d["P"])); dd["S"].extend([None] * len(d["P"]))


def fahne():
    w, h = 32, 128; rng = np.random.default_rng(11)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    a = np.clip((1 - np.abs((xx + 0.5) / w * 2 - 1)) * 1.3, 0, 1) * (1 - yy / h) ** 0.8 * np.clip(0.75 + (F._streif(rng, 128, 9, 14)[:, :w] - 0.5) * 1.6, 0, 1) * 0.9
    m = Mat("v_fahne", "v", custom=(png(np.dstack([np.full((h, w, 3), (23, 22, 17)), a * 255])), F._f(np.ones((8, 8, 3)) * (128, 128, 255)), F._f(np.ones((8, 8, 3)) * (255, 230, 0))), metal=1.0, rough=1.0, alpha=1.0)
    m.fit = True; return m


def szene(name, fenster, fahnen, xs=XS):
    wand = klinker(); m = Mesh()
    for x in range(-4, 5):
        for y in range(0, 3):
            if not (y == 1 and x in xs): m.box(wand, x - 0.5, x + 0.5, y, y + 1, -0.5, 0.5, ch=0.0, col=False)
    m.box(C.flach((74, 92, 52), "v_boden", 0.95), -30, 30, -0.05, 0.0, -30, 30, ch=0.0, col=False)
    m.box(C.flach((34, 30, 26), "v_raum", 0.95), -4.5, 4.5, 0.0, 3.0, -2.3, -2.2, ch=0.0, col=False)       # Zimmer dahinter
    cache = {}
    for x, (nm, fm, blatts, part_t, anims, extras) in zip(xs, fenster):
        dazu(m, fm, (x, 1, 0), wand, cache)
        for k, bm in blatts.items(): dazu(m, bm, np.add(part_t[k], (x, 1, 0)), wand, cache)
        if fahnen:
            f = cache.setdefault("fahne", fahne())
            for xx, L in ((x - 0.43, 0.70), (x + 0.43, 0.52)):
                m._fit = (np.array((xx - 0.085, 1.02 - L, 0.501)), np.array((xx + 0.085, 1.02, 0.501)))
                m.quad(f, (xx - 0.085, 1.02 - L, 0.501), (xx + 0.085, 1.02 - L, 0.501), (xx + 0.085, 1.02, 0.501), (xx - 0.085, 1.02, 0.501), hint=(0, 0, 1))
    pfad = os.path.join(ARBEIT, name + ".glb"); write_glb(pfad, name, m); return pfad


def main():
    import p46_fenster_muster as N
    os.makedirs(ARBEIT, exist_ok=True)
    alt = [B.bauen(mat, stil, 1, "heil", "mitte", 1) for mat, stil, var in N.MUSTER]          # vor den Ersetzungen durch p46 bauen
    alt[1] = alt[0]
    a = szene("alt", alt, False)
    neu = [N.bauen(*muster) for muster in N.MUSTER]
    n = szene("neu", neu, True)
    p1 = szene("pvc", [neu[0]], True, (0,)); h1 = szene("holz", [neu[2]], True, (0,))
    farbe = {f: szene(f, [N.bauen("pvc", "einfluegel", 1, "mitte", f), N.bauen("holz", "sprossen", 1, "mitte", f)], True, (-1, 1)) for f in ("braun", "anthrazit")}
    AN = ("ALT", "NEU"); FA = ("BRAUN (links PVC, rechts Holz)", "ANTHRAZIT (links PVC, rechts Holz)")
    vor = []
    if len(RUNDE2) > 0:                  # Vorher/Nachher gegen den Stand der letzten Runde (Pfad zur alten p46-Datei)
        import importlib.util
        sp = importlib.util.spec_from_file_location("p46_vorher", RUNDE2); R2 = importlib.util.module_from_spec(sp); sp.loader.exec_module(R2)
        g2 = szene("r2_gard", [R2.bauen("pvc", "einfluegel", 2)], True, (0,)); h2 = szene("r2_holz", [R2.bauen("holz", "sprossen", 1)], True, (0,))
        g3 = szene("r3_gard", [N.bauen("pvc", "einfluegel", 2)], True, (0,)); h3 = szene("r3_holz", [N.bauen("holz", "sprossen", 1)], True, (0,))
        vor = [("Gardine nah: Runde 2 / Runde 3", g2, g3, ("RUNDE 2", "RUNDE 3"), "-0.02,1.50,0.0,-6,4,1.05,42"),
               ("Holzlack nah: Runde 2 / Runde 3", h2, h3, ("RUNDE 2", "RUNDE 3"), "-0.24,1.22,0.05,18,14,0.65,40")]
    reihen = tuple(vor) + (("nah: PVC einflügelig (A)", a, n, AN, "-2,1.38,0.2,22,14,2.0,42"),
              ("nah: PVC _v2, Gardinenrest + Aufkleber (ALT = gleiches Fenster wie A)", a, n, AN, "0,1.42,0.1,-12,9,1.7,42"),
              ("nah: Holz Sprossen", a, n, AN, "2,1.38,0.2,20,14,2.0,42"),
              ("Detail untere Ecke", p1, h1, ("PVC", "HOLZ"), "-0.30,1.20,0.05,24,20,0.85,40"),
              ("Farbvarianten, 3 m", farbe["braun"], farbe["anthrazit"], FA, "0,1.45,0.2,8,6,3.0,50"),
              ("5 m, Spielsicht FOV 80", a, n, AN, "0,1.5,0.5,12,3,5,80"),
              ("20 m, FOV 80, Ausschnitt 3x", a, n, AN, "0,1.5,0.5,0,1,20,80"),
              ("20 m Farbvarianten, Ausschnitt 3x", farbe["braun"], farbe["anthrazit"], FA, "0,1.5,0.5,0,1,20,80"))
    roh = os.path.join(ARBEIT, "roh.png")
    arg = [sys.executable, PBR, roh, "--breite", str(W_), "--hoehe", str(H_), "--samples", "96"]
    for i, (titel, g1, g2, marken, kam) in enumerate(reihen): arg += ["--szene", "|".join((str(i), g1, g2, kam))]
    subprocess.run(arg, check=True)
    R = Image.open(roh).convert("RGB"); teile = [R.crop((0, 50 + i * (H_ + 44) + 44, W_, 50 + (i + 1) * (H_ + 44))) for i in range(2 * len(reihen))]
    for i, t in enumerate(teile): t.save(os.path.join(ARBEIT, "teil%d.png" % i))
    f = W_ / 2 / math.tan(math.radians(40)) / 19.5
    px = lambda x, y: (int(round(W_ / 2 + x * f)), int(round(H_ / 2 - (y - 1.5) * f)))
    o = 2 * len(vor)
    for i, seite, xs in ((o + 12, "ALT", XS), (o + 13, "NEU", XS), (o + 14, "braun", (-1, 1)), (o + 15, "anthrazit", (-1, 1))):       # Helligkeit Fensterzellen gegen Klinker
        g = np.asarray(teile[i].convert("L"), np.float32); zellen, rahmen, wand = [], [], []
        for x in xs:
            (x0, y0), (x1, y1) = px(x - 0.5, 2), px(x + 0.5, 1); z = g[y0 + 1:y1 - 1, x0 + 1:x1 - 1]; zellen.append(z.mean()); rahmen.append(np.percentile(z, 90))
            (x0, y0), (x1, y1) = px(x - 0.5, 3), px(x + 0.5, 2.1); w = g[y0:y1, x0:x1]; wand.append((w.mean(), np.percentile(w, 90)))
        print("20 m %s: Fensterzelle Mittel %.0f, P90 %.0f; Klinker Mittel %.0f, P90 %.0f" % (seite, np.mean(zellen), np.mean(rahmen), np.mean([w[0] for w in wand]), np.mean([w[1] for w in wand])))
    fett = ImageFont.truetype("arialbd.ttf", 22); normal = ImageFont.truetype("arial.ttf", 19)
    C_ = Image.new("RGB", (800, 76 + len(teile) * 640 + 34 * len(reihen)), (20, 20, 20)); d = ImageDraw.Draw(C_)
    d.text((12, 8), "Fenster-MUSTER heil, 1x1 Block, Lage _mitte, Runde 3, 17.12. (p46)", font=fett, fill=(255, 255, 255))
    d.text((12, 40), "Vorschau Blender Cycles mit nachgestellten Spiel-Materialien, KEIN Spielbild", font=normal, fill=(255, 220, 80))
    y = 76
    for i, t in enumerate(teile):
        if i // 2 >= 6 + len(vor): t = t.crop((W_ // 3, H_ // 3 + 10, 2 * W_ // 3, 2 * H_ // 3 - 25)).resize((W_, (H_ // 3 - 35) * 3), Image.BICUBIC)
        t = t.resize((800, int(t.height * 800 / W_)), Image.LANCZOS)
        if i % 2 == 0: d.text((12, y + 5), reihen[i // 2][0], font=fett, fill=(150, 200, 255)); y += 34
        d.text((12, y + 4), reihen[i // 2][3][i % 2], font=fett, fill=(255, 255, 255)); y += 30
        C_.paste(t, (0, y)); y += t.height
    C_.crop((0, 0, 800, y)).save(ZIEL, quality=88)


if __name__ == "__main__":
    main()
