"""P49-Texturen (Block-Bauer 3): Werkbank rostig an das Original angeglichen (Fab Rusty_Metal_Workbench -> nur Messwerte,
Regel Lord 16.12. 20:03: naechster CC0-Scan, per Histogramm angeglichen). Quelle: Poly Haven rusty_metal_02 (CC0).
Original (docs/qs/bilder_veredelung/nah/werkbank_rostig_1x1.jpg): Platte rot lackiert, grossflaechig abgeplatzt mit cremefarbener
Grundierung und dunklem Stahl darunter; Beine grau verwittert mit Rostlaeufern. Messwert Gesamtatlas sRGB 97/81/69, P5/P50/P95 57/74/150.
Aufruf: python3 p49_texturen.py <texordner>   -> <texordner>/wb_platte_rot, <texordner>/wb_bein_grau (diff/rough/nor.jpg)"""
import os, sys, shutil
import numpy as np
from PIL import Image, ImageFilter

TEX = sys.argv[1]
Q = os.path.join(TEX, "rusty_metal_02")
d = np.asarray(Image.open(os.path.join(Q, "diff.jpg")).convert("RGB")).astype(np.float32) / 255.0
r, g, b = d[..., 0], d[..., 1], d[..., 2]
# Rostmaske aus dem Scan: Rost ist orange (r >> b), Lack grauweiss
rost = np.clip((r - b - 0.10) / 0.25, 0, 1)
hell = d.mean(axis=2)


def weich(a, rad):
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(rad))
    return np.asarray(im).astype(np.float32) / 255.0


def speichern(ordner, alb, rough):
    os.makedirs(ordner, exist_ok=True)
    Image.fromarray((np.clip(alb, 0, 1) * 255).astype(np.uint8)).save(os.path.join(ordner, "diff.jpg"), quality=92)
    Image.fromarray((np.clip(rough, 0, 1) * 255).astype(np.uint8)).save(os.path.join(ordner, "rough.jpg"), quality=92)
    shutil.copy(os.path.join(Q, "nor.jpg"), os.path.join(ordner, "nor.jpg"))


# --- Platte: rotes Lackfeld, Abplatzer = vergroeberte Rostflecken; Rand des Abplatzers creme, Kern dunkler Stahl/Rost ---
ab = weich(rost * 0.35, 6) + weich(rost * 0.35, 18)   # unter 1 halten, sonst saettigt die Maske und das Perzentil greift nicht
abpl = (ab > np.percentile(ab, 86)).astype(np.float32)      # Abplatzer ~22 % der Flaeche (Original: Lack ueberwiegt)
kern = (ab > np.percentile(ab, 95.5)).astype(np.float32)   # dunkler Kern nur in der Mitte grosser Abplatzer, Rand bleibt creme
lack = np.array([0.50, 0.075, 0.06], np.float32)            # Signalrot, leicht gealtert (Original ~ sRGB 160/30/25)
creme = np.array([0.86, 0.80, 0.66], np.float32)
stahl = np.array([0.30, 0.28, 0.27], np.float32)
glatt = hell - weich(hell, 10); var = glatt[..., None] * 0.25   # nur Feinstruktur des Scans, keine Rostpunkte im Lack
alb = lack[None, None] + var
alb = alb * (1 - abpl[..., None]) + (creme[None, None] + var * 0.5) * abpl[..., None]
alb = alb * (1 - kern[..., None]) + (stahl[None, None] * 0.6 + d * 0.4) * kern[..., None]
schmutz = weich(1 - hell, 30); schmutz = ((schmutz - schmutz.min()) / np.ptp(schmutz))[..., None]   # dunkle Wischspuren, normiert
alb = alb * (1 - 0.7 * schmutz ** 2)
rough = 0.55 + 0.25 * abpl + 0.15 * kern
speichern(os.path.join(TEX, "wb_platte_rot"), alb, rough)

# --- Beine/Zarge: grau verwitterter Stahl, Rostlaeufer (Scan entsaettigt, abgedunkelt, Rost braun) ---
grau = (0.62 + glatt * 0.5 + (weich(hell, 40) - hell.mean()) * 0.6)[..., None] * np.array([0.50, 0.51, 0.52], np.float32)   # Grau ohne Scan-Rostpunkte
rostfarbe = np.array([0.30, 0.17, 0.09], np.float32)[None, None] * (0.8 + 0.4 * d)
roh = (r - b); rb = np.clip((roh - np.percentile(roh, 82)) / (np.percentile(roh, 99.8) - np.percentile(roh, 82) + 1e-4), 0, 1) * 0.8   # Rost-Rohwert (ungesaettigt), nur obere 18 %
# Laeufer von oben statt Punkte (Pruefstelle 16.12.): Maske senkrecht verschmieren (Kachel-V = Hoehe am Bein)
hh, ww_ = rb.shape
lauf = np.asarray(Image.fromarray((rb * 255).astype(np.uint8)).resize((ww_, hh // 16), Image.BILINEAR).resize((ww_, hh), Image.BICUBIC)).astype(np.float32) / 255.0
rb = np.clip(lauf * 2.2, 0, 0.9)
alb = grau * (1 - rb[..., None]) + rostfarbe * rb[..., None]
rough = 0.62 + 0.3 * rb
speichern(os.path.join(TEX, "wb_bein_grau"), alb, rough)

for n in ("wb_platte_rot", "wb_bein_grau"):
    a = np.asarray(Image.open(os.path.join(TEX, n, "diff.jpg")).convert("RGB")).astype(np.float32)
    lum = a @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    print(n, "mittl. sRGB", a.reshape(-1, 3).mean(0).round(0), "P5/P50/P95", np.percentile(lum, [5, 50, 95]).round(0))
