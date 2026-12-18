"""Waldgrund-Lagen für den Bodenscan-Stapel (Lord 18.12. 11:19: Waldboden „maximal 5, muss auf 9“, „natürlicher, organischer“).
Hängt an game/assets/materials/ground/boden_albedo.webp + boden_normal.webp (8 Poly-Haven-Lagen) drei vollflächige
Megascans-Waldböden (Fab, Fab Standard License, nur privat; Kopie PC _ta_pruef\\waldboden_18-12b\\) als Lagen 8–10 an:
  8 Fallen_Pine_Needles (Nadelboden), 9 Forest_Moss (Waldmoos), 10 Mossy_Forest_Floor (bemooster Waldboden).
Format wie die alten Lagen: Albedo RGB + A Rauheit; Normal RG (OpenGL) + B Höhe + A AO (aus der Höhe: Senken dunkler).
Nimmt immer nur die ersten 8 Lagen der vorhandenen Stapel (mehrfach ausführbar).
Aufruf: python3 -I waldgrund_lagen.py <fab-ordner waldboden_18-12b> <game/assets/materials/ground>"""
import os, sys, json
import numpy as np
from PIL import Image, ImageFilter

N = 1024
LAGEN = [  # Ordner, Dateistamm, Name, Rauheit
    ("Fallen_Pine_Needles_7603ba", "Fallen_Pine_Needles_xdoldde_2K", "wald_nadelboden_fallen_pine_needles", 0.88),
    ("Forest_Moss_bc9925", "Forest_Moss_ti2nbdtr_2K", "wald_moos_forest_moss", 0.80),
    ("Mossy_Forest_Floor_31b154", "Mossy_Forest_Floor_vfylbge_2K", "wald_moosboden_mossy_forest_floor", 0.85),
]


def lade(pfad, modus):
    return Image.open(pfad).convert(modus).resize((N, N), Image.LANCZOS)


def main(quelle, ziel):
    alb = np.asarray(Image.open(os.path.join(ziel, "boden_albedo.webp")).convert("RGBA"))[: 8 * N]
    nrm = np.asarray(Image.open(os.path.join(ziel, "boden_normal.webp")).convert("RGBA"))[: 8 * N]
    neu_a, neu_n, info = [alb], [nrm], []
    for o, s, name, rau in LAGEN:
        p = os.path.join(quelle, o, s)
        farbe = np.asarray(lade(p + "_BaseColor.jpg", "RGB"))
        disp = np.asarray(lade(p + "_Displacement.jpg", "L")).astype(np.float32) / 255.0
        nor = np.asarray(lade(p + "_Normal.jpg", "RGB"))
        # Höhe auf den Umfang der alten Lagen (Mittel ~0,4, Streuung ~0,12) bringen
        h = (disp - disp.mean()) / max(1e-3, disp.std()) * 0.12 + 0.42
        # AO: Senken gegenüber der Umgebung (Unschärfe 24 px ≈ 5 cm) dunkler, Mittel ~0,8
        umg = np.asarray(Image.fromarray((disp * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(24))).astype(np.float32) / 255.0
        ao = np.clip(0.82 + (disp - umg) * 2.2, 0.45, 1.0)
        r = np.clip(rau + (0.5 - disp) * 0.1, 0, 1)
        a = np.dstack([farbe, (r * 255).astype(np.uint8)])
        n = np.dstack([nor[..., 0], nor[..., 1], (np.clip(h, 0, 1) * 255).astype(np.uint8), (ao * 255).astype(np.uint8)])
        neu_a.append(a); neu_n.append(n)
        info.append({"lage": 8 + len(info), "name": name, "quelle": "Quixel Megascans über Fab (Lords Konto)",
                     "lizenz": "Fab Standard License, nur privat", "flaeche_m": [2.0, 2.0],
                     "mittel_srgb": [int(v) for v in farbe.reshape(-1, 3).mean(0)]})
        print("Lage", info[-1]["lage"], name, info[-1]["mittel_srgb"])
    Image.fromarray(np.concatenate(neu_a), "RGBA").save(os.path.join(ziel, "boden_albedo.webp"), quality=95, method=4)
    Image.fromarray(np.concatenate(neu_n), "RGBA").save(os.path.join(ziel, "boden_normal.webp"), quality=95, method=4)
    jp = os.path.join(ziel, "boden_lagen.json")
    alt = [e for e in json.load(open(jp)) if e["lage"] < 8]
    json.dump(alt + info, open(jp, "w"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
