"""Texturen der Jungfichten (Fab „Fir trees pack“) ins Spielformat: <aus>/jungfichte_{laub,rinde}_{albedo,normal,smra}.webp
+ .webp.import (VRAM-komprimiert, Mips, Normalen als Normalkarte) und die glb nach <aus> kopieren.
Eingang: Ordner mit den aus der .blend ausgepackten Texturen (tex/) und den glb aus jungfichten_export_blender.py.
smra wie eigene Bäume: R Spec 0,5, G Metall, B Rauheit, A AO (Quelle MRAO: R Metall, G Rauheit, B AO).
Aufruf: python3 -I jungfichten_umwandeln.py <quelle> <aus>"""
import os, sys, shutil
import numpy as np
from PIL import Image

IMPORT = """[remap]

importer="texture"
type="CompressedTexture2D"

[params]

compress/mode=2
compress/high_quality=false
compress/normal_map={nm}
mipmaps/generate=true
process/fix_alpha_border=true
detect_3d/compress_to=0
"""


def speichern(img, pfad, groesse, normal=False, verlustfrei=False):
    img = img.resize((groesse, groesse * img.height // img.width), Image.LANCZOS)
    img.save(pfad, "WEBP", lossless=verlustfrei, quality=92)
    with open(pfad + ".import", "w") as f:
        f.write(IMPORT.format(nm=1 if normal else 2))


def smra(mrao):
    a = np.asarray(mrao.convert("RGB"))
    out = np.stack([np.full(a.shape[:2], 128, np.uint8), a[..., 0], a[..., 1], a[..., 2]], -1)
    return Image.fromarray(out, "RGBA")


def main(quelle, aus):
    t = os.path.join(quelle, "tex")
    os.makedirs(aus, exist_ok=True)
    speichern(Image.open(os.path.join(t, "BrunchesAlbedo.png")).convert("RGBA"), os.path.join(aus, "jungfichte_laub_albedo.webp"), 2048)
    speichern(Image.open(os.path.join(t, "Brunches_normal.png")).convert("RGB"), os.path.join(aus, "jungfichte_laub_normal.webp"), 1024, normal=True)
    speichern(smra(Image.open(os.path.join(t, "Brunches_MRAO.png"))), os.path.join(aus, "jungfichte_laub_smra.webp"), 1024, verlustfrei=True)
    speichern(Image.open(os.path.join(t, "BarkAlbedo.png")).convert("RGB"), os.path.join(aus, "jungfichte_rinde_albedo.webp"), 1024)
    speichern(Image.open(os.path.join(t, "Bark_normal.png")).convert("RGB"), os.path.join(aus, "jungfichte_rinde_normal.webp"), 512, normal=True)
    speichern(smra(Image.open(os.path.join(t, "Bark_MRAO.png"))), os.path.join(aus, "jungfichte_rinde_smra.webp"), 512, verlustfrei=True)
    for f in sorted(os.listdir(quelle)):
        if f.endswith(".glb"):
            shutil.copy(os.path.join(quelle, f), os.path.join(aus, f))
            print("glb", f)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
