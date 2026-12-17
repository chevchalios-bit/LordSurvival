"""Kleine Tafel zu den Halb-/Giebelformen p58 (nutzt den Blender-Aufbau aus p57_tafel). KEIN Spielbild.
Aufruf: python p58_tafel.py <ziel.jpg> <arbeitsordner>"""
import json, os, subprocess, sys
from PIL import Image, ImageDraw, ImageFont
import p57_tafel as T

QS = os.path.join(T.WURZEL, "docs", "qs", "bilder_prio_a")
# je Spalte (obere Reihe, untere Reihe); beide zusammen ergeben den vollen Block
PAARE = (("halb_oben", "halb_unten"), ("halb_links", "halb_rechts"), ("giebel_oben_rechts", "giebel_unten_links"), ("giebel_oben_links", "giebel_unten_rechts"))


def glb(art, form):
    ordner = "wandset_muster_glb" if form in ("halb_unten", "giebel_unten_links", "giebel_unten_rechts") else "wandset_formen_glb"
    return os.path.join(QS, ordner, "ls_block_wandset_%s_%s_1x1.glb" % (art, form))


def main():
    ziel, ordner = sys.argv[1], os.path.abspath(sys.argv[2]); os.makedirs(ordner, exist_ok=True)
    if "godot" in subprocess.run(["tasklist"], capture_output=True, text=True, errors="ignore").stdout.lower(): sys.exit("Godot laeuft - kein Render.")
    szenen = []
    for art in ("holz", "wellblech"):
        einzeln = [[glb(art, f), i * 1.3 - 1.95, 1.3 * (1 - j)] for i, paar in enumerate(PAARE) for j, f in enumerate(paar)]
        zusammen = [[glb(art, f), i * 1.3 - 1.95, 0.0] for i, paar in enumerate(PAARE) for f in paar]
        szenen += [(einzeln, (0, 1.15, 0.48, 14, 6, 6.6, 46, 1200, 600)), (zusammen, (0, 0.5, 0.48, 14, 6, 6.6, 46, 1200, 300))]
    job = os.path.join(ordner, "job.json"); json.dump(dict(szenen=szenen, ordner=ordner), open(job, "w", encoding="utf-8"))
    r = subprocess.run([T.BLENDER, "-b", "--factory-startup", "-t", "8", "--python-exit-code", "1", "-P", T.__file__, "--", job], capture_output=True, text=True, errors="ignore")
    if r.returncode: sys.exit(r.stdout[-3000:] + r.stderr[-2000:])
    C = Image.new("RGB", (1200, 36 + 2 * (600 + 300 + 56)), (20, 20, 20)); d = ImageDraw.Draw(C); f = ImageFont.truetype("arialbd.ttf", 17)
    d.text((10, 8), "Blender-Vorschau, kein Spielbild - duenne Wandsets MUSTER: Halb- und Giebelformen (halb_unten, giebel_unten_* aus p47)", font=f, fill=(255, 220, 80))
    y = 36
    for i in range(4):
        art = ("Holz", "Wellblech")[i // 2]
        d.text((10, y + 4), art + (": oben halb_oben, halb_links, giebel_oben_rechts, giebel_oben_links / unten halb_unten, halb_rechts, giebel_unten_links, giebel_unten_rechts"
               if i % 2 == 0 else ": Paare je Spalte zusammengesetzt = voller Block"), font=f, fill=(150, 200, 255))
        im = Image.open(os.path.join(ordner, "s%d.png" % i)).convert("RGB"); C.paste(im, (0, y + 28)); y += 28 + im.height
    C.save(ziel, quality=85)


if __name__ == "__main__":
    main()
