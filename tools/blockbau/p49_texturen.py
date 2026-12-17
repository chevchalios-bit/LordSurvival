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


# --- Platte (v6, Pruefstelle 17.12.): plattenbezogene Textur (UV 0..1 ueber die ganze Platte, v=0 Vorderkante, p49 plattenuv).
# Rot dunkler/matter, 2-3 grosse dunkle Wisch-/Oelzonen (hinten rechts fast schwarz), Abplatzer als Cluster an der
# Vorderkante und an der vorderen rechten Ecke (Arbeitszone), dazwischen grosse ungestoerte Lackflaechen.
HP, WP = 1490, 2048                                    # Seitenverhaeltnis Platte 0,72 : 0,99
sc = lambda a: np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((WP, HP), Image.BICUBIC)).astype(np.float32) / 255.0
ds = sc(rost); hs = sc(hell); dd = np.stack([sc(d[..., i]) for i in range(3)], -1)
vv, uu = np.mgrid[0:HP, 0:WP].astype(np.float32); u = uu / WP; v = 1 - vv / HP     # Bildzeile 0 = v 1 (hinten)
ab = weich(ds * 0.35, 6) + weich(ds * 0.35, 18)
rausch = weich(hs, 25); rausch = (rausch - rausch.min()) / np.ptp(rausch)
zone = np.clip(np.exp(-v / 0.07) * (0.4 + 1.2 * rausch) + np.exp(-((u - 0.86) ** 2 / 0.010 + (v - 0.12) ** 2 / 0.02)) * 1.1, 0, 1.4)   # Vorderkante (unterbrochen) + Ecke vorn rechts
wert = ab * (0.15 + zone)
abpl = (wert > np.percentile(wert, 93)).astype(np.float32)
kern = (wert > np.percentile(wert, 97.5)).astype(np.float32)
lack = np.array([0.43, 0.065, 0.05], np.float32)                     # dunkler + matter als v5 (Original-Rot wirkt gealtert)
creme = np.array([0.70, 0.64, 0.50], np.float32)
stahl = np.array([0.30, 0.28, 0.27], np.float32)
glatt_p = hs - weich(hs, 10)
var = glatt_p[..., None] * 0.22 + (weich(hs, 60) - hs.mean())[..., None] * np.array([0.45, 0.10, 0.08], np.float32)
alb = lack[None, None] + var
alb = alb * (1 - abpl[..., None]) + (creme[None, None] + var * 0.4) * abpl[..., None]
alb = alb * (1 - kern[..., None]) + (stahl[None, None] * 0.6 + dd * 0.4) * kern[..., None]
# grosse dunkle Zonen: hinten rechts fast schwarz (Oel), Mitte-links Wischschatten, vorn links Oelfleck; Rand fransig aus dem Scan
fr = weich(hs, 14) - 0.5
def zone_e(cu, cv, ru, rv): return np.exp(-(((u - cu) / ru) ** 2 + ((v - cv) / rv) ** 2))
fl = weich(hs, 5); fl = (fl - fl.min()) / np.ptp(fl)                     # fransige Raender aus dem Scan statt Airbrush-Blobs
roh_d = zone_e(0.90, 0.88, 0.22, 0.24) * 1.6 + zone_e(0.40, 0.56, 0.24, 0.15) * 0.9 + zone_e(0.17, 0.24, 0.10, 0.08) * 1.1
dunkel = np.clip((roh_d * (0.55 + 0.9 * fl) - 0.45) * 1.6, 0, 0.97)
dunkel = weich(dunkel, 2)[..., None]
alb = alb * (1 - 0.85 * dunkel) + np.array([0.035, 0.025, 0.02], np.float32)[None, None] * 0.85 * dunkel
wisch = np.asarray(Image.fromarray((weich(ds * 0.4, 3) * 255).astype(np.uint8)).resize((WP // 24, HP), Image.BILINEAR).resize((WP, HP), Image.BICUBIC)).astype(np.float32) / 255.0
wisch = np.clip((wisch - np.percentile(wisch, 75)) / (np.ptp(wisch) * 0.5 + 1e-4), 0, 1)[..., None]
alb = alb * (1 - 0.35 * wisch) + np.array([0.50, 0.24, 0.20], np.float32)[None, None] * 0.35 * wisch * (1 - dunkel)
rough = 0.68 + 0.2 * abpl + 0.1 * kern - 0.35 * dunkel[..., 0]       # Lack matt, Oel glaenzt
speichern(os.path.join(TEX, "wb_platte_rot"), alb, rough)
# Normal der Platte: Scan-Normal auf Plattenformat skaliert
Image.open(os.path.join(Q, "nor.jpg")).convert("RGB").resize((WP, HP), Image.BICUBIC).save(os.path.join(TEX, "wb_platte_rot", "nor.jpg"), quality=92)

glatt = hell - weich(hell, 10)
# --- Beine/Zarge: grau verwitterter Stahl, Rostlaeufer (Scan entsaettigt, abgedunkelt, Rost braun) ---
grau = (0.74 + glatt * 0.5 + (weich(hell, 40) - hell.mean()) * 0.6)[..., None] * np.array([0.50, 0.51, 0.52], np.float32)   # Grau ohne Scan-Rostpunkte
rostfarbe = np.array([0.30, 0.17, 0.09], np.float32)[None, None] * (0.8 + 0.4 * d)
roh = (r - b); rb = np.clip((roh - np.percentile(roh, 82)) / (np.percentile(roh, 99.8) - np.percentile(roh, 82) + 1e-4), 0, 1) * 0.8   # Rost-Rohwert (ungesaettigt), nur obere 18 %
# Laeufer von oben statt Punkte (Pruefstelle 16.12.): Maske senkrecht verschmieren (Kachel-V = Hoehe am Bein)
hh, ww_ = rb.shape
lauf = np.asarray(Image.fromarray((rb * 255).astype(np.uint8)).resize((ww_, hh // 16), Image.BILINEAR).resize((ww_, hh), Image.BICUBIC)).astype(np.float32) / 255.0
rb = np.clip(lauf * 1.5, 0, 0.75)
# dunkle Wolken (Original: fleckig dunkles Grau statt Orangepunkte)
wolke = weich(1 - hell, 24); wolke = ((wolke - wolke.min()) / np.ptp(wolke))[..., None]
grau = grau * (1 - 0.35 * wolke ** 1.5)
alb = grau * (1 - rb[..., None]) + rostfarbe * rb[..., None]
rough = 0.62 + 0.3 * rb
speichern(os.path.join(TEX, "wb_bein_grau"), alb, rough)

for n in ("wb_platte_rot", "wb_bein_grau"):
    a = np.asarray(Image.open(os.path.join(TEX, n, "diff.jpg")).convert("RGB")).astype(np.float32)
    lum = a @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    print(n, "mittl. sRGB", a.reshape(-1, 3).mean(0).round(0), "P5/P50/P95", np.percentile(lum, [5, 50, 95]).round(0))
