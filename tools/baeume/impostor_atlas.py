"""Impostor-Atlas für Scan-Bäume (Stufe 5 Endgrafik, Master v19 Kap. 04a/13d).
Liest die Ansichten aus BaumImpostorBacken (je Baum 8 × Albedo + Normale, 256 × 384) und baut zwei Atlanten:
Spalte = Ansicht (0..7, Blick aus Richtung sin/cos), Zeile = Baum × 3 + Ring (0°, 25°, 50° von oben). Bild je Ansicht 128 × 192,
Rahmen 1,2 × (Breite, Höhe) um die halbe Baumhöhe.
Albedo: Alpha hart (0/255), Farbe in leere Pixel ausgedehnt (keine dunklen Säume in Mips).
Normale: Viewport speichert sRGB → hier zurück nach linear, Baumraum, 0.5-kodiert.
Aufruf: python3 -I impostor_atlas.py /tmp/impostor game/assets/baeume/birke
"""
import sys, os, json
import numpy as np
from PIL import Image

SRC, OUT = sys.argv[1], sys.argv[2]
FW, FH, N = 128, 192, 8
RINGE, RING_GRAD, RAHMEN = 3, [0, 25, 50], 1.2
# Farbangleich je Baumart an den vollen Baum (Bildfolge 120/140/160 m, 17.12.: Fichten-Impostor ~18 % heller und gelber,
# weil die gebackene Krone ohne Eigenschatten ist); linear auf die Albedo
TON = {"fichte": (0.44, 0.46, 0.78)}   # R5 (0,80/0,84/0,96) war zu schwach: 25°-Folge 120→140 m noch +26 % und oliv (Bild-QS)
masse = [l.split() for l in open(os.path.join(SRC, "masse.txt")) if l.strip()]
alb = np.zeros((FH * len(masse) * RINGE, FW * N, 4), np.float32)
nor = np.zeros((FH * len(masse) * RINGE, FW * N, 3), np.float32)


def srgb2lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def ausdehnen(rgb, mask, schritte=12):
    rgb = rgb.copy(); m = mask.copy()
    for _ in range(schritte):
        acc = np.zeros_like(rgb); cnt = np.zeros(m.shape, np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            sm = np.roll(np.roll(m, dy, 0), dx, 1); sr = np.roll(np.roll(rgb, dy, 0), dx, 1)
            acc += sr * sm[..., None]; cnt += sm
        neu = (~m.astype(bool)) & (cnt > 0)
        rgb[neu] = acc[neu] / cnt[neu][:, None]; m = m | neu
    # Rest: Mittelwert der Bildfläche
    if (~m).any(): rgb[~m] = rgb[m].mean(0) if m.any() else 0.5
    return rgb


info = {}
for row, (name, w, h) in enumerate(masse):
    for ring in range(RINGE):
      for k in range(N):
        a = Image.open(os.path.join(SRC, f"{name}_albedo_{ring}_{k}.png")).convert("RGBA").resize((FW, FH), Image.LANCZOS)
        n = Image.open(os.path.join(SRC, f"{name}_normal_{ring}_{k}.png")).convert("RGBA").resize((FW, FH), Image.LANCZOS)
        a = np.asarray(a, np.float32) / 255; n = np.asarray(n, np.float32) / 255
        mask = a[..., 3] >= 0.5
        rgb = np.where(mask[..., None], a[..., :3] / np.maximum(a[..., 3:], 1e-3), 0)
        rgb = ausdehnen(np.clip(rgb, 0, 1), mask)
        ton = next((t for k, t in TON.items() if name.startswith(k)), None)
        if ton: rgb = np.clip(srgb2lin(rgb) * np.array(ton), 0, 1) ** (1 / 2.2)
        nn = srgb2lin(n[..., :3] / np.maximum(n[..., 3:], 1e-3)) * 2 - 1
        nn = nn / np.maximum(np.linalg.norm(nn, axis=-1, keepdims=True), 1e-3)
        nn = ausdehnen(nn * 0.5 + 0.5, mask)
        y0, x0 = (row * RINGE + ring) * FH, k * FW
        alb[y0:y0 + FH, x0:x0 + FW, :3] = rgb; alb[y0:y0 + FH, x0:x0 + FW, 3] = mask
        nor[y0:y0 + FH, x0:x0 + FW] = nn
    info[name] = {"zeile": row, "breite_m": float(w), "hoehe_m": float(h)}
Image.fromarray((alb * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(OUT, "impostor_albedo.webp"), "WEBP", quality=92, method=6, exact=True)
Image.fromarray((nor * 255 + 0.5).astype(np.uint8), "RGB").save(os.path.join(OUT, "impostor_normal.webp"), "WEBP", quality=92, method=6)
json.dump({"ansichten": N, "ringe": RINGE, "ring_grad": RING_GRAD, "rahmen": RAHMEN, "baeume": info}, open(os.path.join(OUT, "impostor.json"), "w"), indent=1)
print("Atlas", alb.shape, {k: os.path.getsize(os.path.join(OUT, k)) // 1024 for k in ("impostor_albedo.webp", "impostor_normal.webp")})
