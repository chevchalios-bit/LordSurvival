# Waldstreu-Atlas fürs Gelände (Lord 18.12.: Waldboden „wie aus einem Guss“, Referenzen referenz_intern/waldboden_lord_18-12/).
# Quelle: Quixel-Megascans-Decals über Fab (Fab Standard License, nur privat), Kopie auf dem PC _ta_pruef\waldboden_18-12\.
# Schreibt game/assets/materials/ground/streu_albedo.webp: 10 Lagen 1024² senkrecht gestapelt, RGB = Farbe, A = Deckung.
# Durchsichtige Stellen bekommen die gewichtete Umgebungsfarbe (sonst dunkle Säume in den Mip-Stufen).
#   python3 -I waldstreu_atlas.py <quellordner> <ziel.webp>
import sys, os
from PIL import Image, ImageFilter
LAGEN = [  # Ordner, Dateistamm  (Reihenfolge = Lagenindex im terrain.gdshader)
    ("Thick_Pine_Needles_70cf1a", "Thick_Pine_Needles_sfpkrmh"),       # 0 dichte Nadelstreu
    ("Pine_Needles_35eb3e", "Pine_Needles_sl1mybn"),                   # 1 Nadelflecken
    ("Pine_Needles_82bd70", "Pine_Needles_sg2ez2o"),                   # 2 lose Nadeln
    ("Sticks_and_Twigs_bce49a", "Sticks_and_Twigs_tbopdno"),           # 3 Zweige dicht
    ("Broken_Twigs_f45f06", "Broken_Twigs_skymiqn"),                   # 4 Bruchzweige
    ("Fallen_Leaves_And_Twigs_a1d19b", "Fallen_Leaves_And_Twigs_shmkcqg"),  # 5 Laub + Zweige
    ("Pine_Cones_6c2420", "Pine_Cones_sgmlfzh"),                       # 6 Zapfen
    ("Scattered_Sticks_And_Twigs_f782dd", "Scattered_Sticks_And_Twigs_skdqukl"),  # 7 einzelne Stöcke
    ("../waldboden_18-12b/Moss_Patch_b5fad4", "Moss_Patch_tjxpndh"),   # 8 Moospolster (Welle B)
    ("../waldboden_18-12b/Moss_5a5c5c", "Moss_sikqyan"),               # 9 Moosflecken (Welle B)
]
N = 1024

def lade(pfad, modus):
    im = Image.open(pfad); im.draft(modus, (N * 2, N * 2))
    return im.convert(modus).resize((N, N), Image.LANCZOS)

def lage(q, ordner, stamm):
    rgb = lade(os.path.join(q, ordner, stamm + "_4K_BaseColor.jpg"), "RGB")
    a = lade(os.path.join(q, ordner, stamm + "_4K_Opacity.jpg"), "L")
    # Farbe in durchsichtige Bereiche ausbreiten: (rgb·a) weich / a weich, auf Viertelgröße
    k = N // 4
    pm = Image.composite(rgb, Image.new("RGB", (N, N)), a).resize((k, k), Image.BOX)
    ak = a.resize((k, k), Image.BOX)
    for r in (2, 6, 18):
        pmb = pm.filter(ImageFilter.GaussianBlur(r)); akb = ak.filter(ImageFilter.GaussianBlur(r))
        px, pa = pmb.load(), akb.load()
        for y in range(k):
            for x in range(k):
                w = max(pa[x, y], 1) / 255.0
                c = px[x, y]; px[x, y] = tuple(min(255, int(v / w)) for v in c)
        if r == 2: fuell = pmb
        else: fuell = Image.composite(fuell, pmb, akb.point(lambda v: 255 if v > 8 else 0))
    fuell = fuell.resize((N, N), Image.BILINEAR)
    rgb = Image.composite(rgb, fuell, a)
    out = rgb.convert("RGBA"); out.putalpha(a)
    return out

def main():
    q, ziel = sys.argv[1], sys.argv[2]
    atlas = Image.new("RGBA", (N, N * len(LAGEN)))
    for i, (o, s) in enumerate(LAGEN):
        atlas.paste(lage(q, o, s), (0, i * N)); print("Lage", i, o)
    atlas.save(ziel, lossless=True)
    print("geschrieben", ziel, atlas.size)

if __name__ == "__main__":
    main()
