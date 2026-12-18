"""Texturen der Robinien-Sträucher (Megascans „Black Locust“ wdvhberja über Fab, Fab Standard License, nur privat) ins Spielformat:
<aus>/strauch_laub_{albedo,normal,smra}.webp + .webp.import und die glb aus straeucher_export_blender.py nach <aus> kopieren.
Albedo: BaseColor 4K + Opacity (gestreckt) als Alpha → 2048. smra: R Spec 0,5, G Metall 0, B Rauheit, A AO 1.
Aufruf: python3 -I straeucher_umwandeln.py <Fab-Ordner> <glb-Ordner> <aus> [Dateikopf Name]
(Zwergbirke: Dwarf_Birch_xblnaabqx_High_4K_ zwergbirke)"""
import os, sys, shutil
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from jungfichten_umwandeln import speichern

KOPF = "Black_Locust_wdvhberja_High_4K_"


def main(quelle, glb, aus, kopf=KOPF, name="strauch"):
    os.makedirs(aus, exist_ok=True)
    def lade(n): return Image.open(os.path.join(quelle, kopf + n + ".jpg"))
    farbe = lade("BaseColor").convert("RGB")
    # Die Opacity-Karte dieses Pakets ist auf 76/255 statt Weiß gespeichert → auf 0–255 strecken (sonst schneidet alpha_schwelle alles weg)
    op = np.asarray(lade("Opacity").convert("L")).astype(np.float32)
    alpha = Image.fromarray(np.clip(op * 255.0 / max(1.0, float(np.percentile(op, 99.5))), 0, 255).astype(np.uint8), "L")
    alb = farbe.copy(); alb.putalpha(alpha)
    speichern(alb, os.path.join(aus, name + "_laub_albedo.webp"), 2048)
    speichern(lade("Normal").convert("RGB"), os.path.join(aus, name + "_laub_normal.webp"), 1024, normal=True)
    if os.path.exists(os.path.join(quelle, kopf + "Roughness.jpg")):
        rau = np.asarray(lade("Roughness").convert("L").resize((1024, 1024), Image.LANCZOS))
    else:   # Pakete ohne Rauheitskarte (Sauerklee): Blätter matt 0,8
        rau = np.full((1024, 1024), 204, np.uint8)
    smra = np.stack([np.full(rau.shape, 128, np.uint8), np.zeros_like(rau), rau, np.full(rau.shape, 255, np.uint8)], -1)
    speichern(Image.fromarray(smra, "RGBA"), os.path.join(aus, name + "_laub_smra.webp"), 1024, verlustfrei=True)
    for f in sorted(os.listdir(glb)):
        if f.endswith(".glb"):
            shutil.copy(os.path.join(glb, f), os.path.join(aus, f)); print("glb", f)


if __name__ == "__main__":
    main(*sys.argv[1:6])
