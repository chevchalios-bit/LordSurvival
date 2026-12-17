"""Vorschaubild zu den grossen Fenster-Mustern (p46 'gross'): ALT (p25, heil) und NEU, 2x1 und 2x2, links PVC, rechts Holz, in Klinker.
Nachgestellte Spiel-Materialien wie in p46_fenster_muster_tafel, KEIN Spielbild.
Aufruf: python p55_fenster_gross_tafel.py <ziel.jpg> <arbeitsordner>"""
import os, subprocess, sys
from PIL import Image, ImageDraw, ImageFont
ZIEL, ARBEIT = sys.argv[1], sys.argv[2]
sys.argv = [sys.argv[0], ZIEL, ARBEIT]
import p46_fenster_muster_tafel as T
import p22_fenster as F, p25_fenster_block as B, cc0mat as C
from glbbau import Mesh, write_glb

XS = (-2, 2)


def szene(name, fenster, h, fahnen):
    wand = T.klinker(); m = Mesh(); cache = {}
    for i in range(-5, 5):
        for y in range(0, h + 2):
            if not (1 <= y < 1 + h and any(x - 1 <= i < x + 1 for x in XS)): m.box(wand, i, i + 1, y, y + 1, -0.5, 0.5, ch=0.0, col=False)
    m.box(C.flach((74, 92, 52), "v_boden", 0.95), -30, 30, -0.05, 0.0, -30, 30, ch=0.0, col=False)
    m.box(C.flach((34, 30, 26), "v_raum", 0.95), -5.5, 5.5, 0.0, h + 2.0, -2.3, -2.2, ch=0.0, col=False)
    for x, (nm, fm, blatts, part_t, anims, extras) in zip(XS, fenster):
        T.dazu(m, fm, (x, 1, 0), wand, cache)
        for k, bm in blatts.items(): T.dazu(m, bm, (part_t[k][0] + x, part_t[k][1] + 1, part_t[k][2]), wand, cache)
        if fahnen:
            f = cache.setdefault("fahne", T.fahne())
            for xx, L in ((x - 0.90, 0.70), (x + 0.90, 0.52)):
                m.quad(f, (xx - 0.085, 1.02 - L, 0.501), (xx + 0.085, 1.02 - L, 0.501), (xx + 0.085, 1.02, 0.501), (xx - 0.085, 1.02, 0.501), hint=(0, 0, 1))
    pfad = os.path.join(ARBEIT, name + ".glb"); write_glb(pfad, name, m); return pfad


def main():
    import p46_fenster_muster as N
    os.makedirs(ARBEIT, exist_ok=True)
    alt = {h: [B.bauen(mat, stil, 2, "heil", "mitte", h) for mat, stil in N.GROSS] for h in (1, 2)}       # vor den Ersetzungen durch p46
    for liste in alt.values():
        for f in liste:
            for ms in [f[1]] + list(f[2].values()):
                for mt in ms.prims:
                    if mt.name.startswith("ls_fensterglas"): mt.fit = True
    pa = {h: szene("alt%d" % h, alt[h], h, False) for h in (1, 2)}
    pn = {h: szene("neu%d" % h, [N.bauen(mat, stil, 1, "mitte", "weiss", 2, h) for mat, stil in N.GROSS], h, True) for h in (1, 2)}
    reihen = (("2x1 (links PVC, rechts Holz mit Sprossen)", 1, "0,1.5,0.3,9,6,4.6,66"), ("2x2", 2, "0,2.0,0.3,9,4,5.4,66"),
              ("nah: Holz 2x1, Setzholz und Sohlbank", 1, "2,1.35,0.2,24,18,1.9,48"))
    roh = os.path.join(ARBEIT, "roh.png"); W, H = 760, 520
    arg = [sys.executable, T.PBR, roh, "--breite", str(W), "--hoehe", str(H), "--samples", "64"]
    for i, (titel, h, kam) in enumerate(reihen): arg += ["--szene", "|".join((str(i), pa[h], pn[h], kam))]
    subprocess.run(arg, check=True)
    R = Image.open(roh).convert("RGB")
    teile = [R.crop((0, 50 + i * (H + 44) + 44, W, 50 + (i + 1) * (H + 44))).resize((600, H * 600 // W), Image.LANCZOS) for i in range(2 * len(reihen))]
    th = teile[0].height; C_ = Image.new("RGB", (1210, 44 + len(reihen) * (th + 30)), (20, 20, 20)); d = ImageDraw.Draw(C_)
    fett = ImageFont.truetype("arialbd.ttf", 18)
    d.text((10, 10), "Blender-Vorschau, kein Spielbild - Fenster-MUSTER 2x1 / 2x2 (p46), links ALT, rechts NEU", font=fett, fill=(255, 220, 80))
    for i, (titel, h, kam) in enumerate(reihen):
        y = 44 + i * (th + 30); d.text((10, y + 4), titel, font=fett, fill=(150, 200, 255))
        C_.paste(teile[2 * i], (0, y + 30)); C_.paste(teile[2 * i + 1], (610, y + 30))
    C_.save(ZIEL, quality=86)


if __name__ == "__main__":
    main()
