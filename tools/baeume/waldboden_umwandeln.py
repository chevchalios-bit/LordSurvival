"""Waldboden-Streugut aus Poly Haven (CC0) für LordSurvival (Master v19 Kap. 04a „überwuchert, viel Streugut“, Stufe 5b).

Je Netz des Poly-Haven-glTF ein eigenes glb (Ursprung unten mittig, Meter), optional mit pyfqmr vereinfacht.
Bilder bleiben extern (webp + .import nach LP-20-Weg: BC7/BC5, Mips), das glb verweist per URI darauf:
<name>_albedo.webp (RGB oder RGBA mit Maske), <name>_normal.webp (OpenGL), <name>_orm.webp (R AO, G Rauheit, B Metall).

Aufruf: python3 -I waldboden_umwandeln.py <gltf> <ausgabeordner> <name> [ziel_dreiecke]
"""
import json, os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from nadel_karten import Gltf, schreibe_glb, vereinfachen

SRC, OUT, NAME = sys.argv[1], sys.argv[2], sys.argv[3]
ZIEL = int(sys.argv[4]) if len(sys.argv) > 4 else 0
os.makedirs(OUT, exist_ok=True)
g = Gltf(SRC)
mat = g.j["materials"][0]
maske = mat.get("alphaMode") in ("MASK", "BLEND")
tdir = os.path.join(os.path.dirname(SRC), "textures")
bilder = sorted(os.listdir(tdir))
pick = lambda k: os.path.join(tdir, next(f for f in bilder if f"_{k}_" in f))

# Texturen
alb = Image.open(pick("diff")).convert("RGB")
if maske:
    try:
        alb.putalpha(Image.open(pick("alpha")).convert("L"))
    except StopIteration:
        pass
alb.save(os.path.join(OUT, f"{NAME}_albedo.webp"), "WEBP", lossless=maske, quality=92)
Image.open(pick("nor_gl")).convert("RGB").save(os.path.join(OUT, f"{NAME}_normal.webp"), "WEBP", quality=92)
Image.open(pick("arm")).convert("RGB").save(os.path.join(OUT, f"{NAME}_orm.webp"), "WEBP", quality=92)

material = {"name": NAME, "doubleSided": maske, "pbrMetallicRoughness": {"baseColorTexture": {"index": 0}, "metallicRoughnessTexture": {"index": 2}, "metallicFactor": 1.0, "roughnessFactor": 1.0},
            "normalTexture": {"index": 1}, "occlusionTexture": {"index": 2}}
if maske: material.update(alphaMode="MASK", alphaCutoff=0.45)
uris = [f"{NAME}_albedo.webp", f"{NAME}_normal.webp", f"{NAME}_orm.webp"]

for mi in range(len(g.j["meshes"])):
    p = list(g.prims(mi).values())[0]
    if ZIEL and len(p["idx"]) > ZIEL:
        p = vereinfachen(p, ZIEL)
    pos = p["pos"].astype(np.float64)
    pos[:, 0] -= (pos[:, 0].max() + pos[:, 0].min()) / 2; pos[:, 2] -= (pos[:, 2].max() + pos[:, 2].min()) / 2; pos[:, 1] -= pos[:, 1].min()
    n = f"{NAME}_{mi + 1:02d}" if len(g.j["meshes"]) > 1 else NAME
    schreibe_glb(os.path.join(OUT, n + ".glb"), [dict(pos=pos, nor=p["nor"], uv=p["uv"], idx=p["idx"], material=0)], [material], uris)
    print(n, len(p["idx"]), "Dreiecke", np.round(pos.max(0) - pos.min(0), 2))
