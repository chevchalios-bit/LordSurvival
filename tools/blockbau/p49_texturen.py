"""P49-Texturen (Block-Bauer 3): Werkbank rostig an das Original angeglichen (Fab Rusty_Metal_Workbench -> nur Messwerte,
Regel Lord 16.12. 20:03: naechster CC0-Scan, per Histogramm angeglichen). Quelle: Poly Haven rusty_metal_02 (CC0).
Original (docs/qs/bilder_veredelung/nah/werkbank_rostig_1x1.jpg): Platte rot lackiert, grossflaechig abgeplatzt mit cremefarbener
Grundierung und dunklem Stahl darunter; Beine grau verwittert mit Rostlaeufern. Messwert Gesamtatlas sRGB 97/81/69, P5/P50/P95 57/74/150.
Aufruf: python3 p49_texturen.py <texordner>   -> <texordner>/wb_platte_rot, <texordner>/wb_bein_grau (diff/rough/nor.jpg)"""
import os, sys, shutil, math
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


# --- Platte (v7, Pruefstelle 17.12. v6 7,8): plattenbezogene Textur (UV 0..1, v=0 Vorderkante, p49 plattenuv).
# Stumpfes Signalrot (Saettigung -15 %, matt) mit Mikrokratzern in Arbeitsrichtung (x); Abplatzer laenglich/gestreift,
# unterbrochen, verschieden gross, gehaeuft an Vorderkante + Ecke vorn rechts, dazu Kratzer/Schlagstellen in die Flaeche;
# Oel-/Wischspuren gerichtet und unregelmaessig (verschmierte Zone hinten rechts, Wischbahnen, Tropfen) statt Kreisen.
import random
from PIL import ImageDraw
rng = random.Random(49)
HP, WP = 1490, 2048                                    # Seitenverhaeltnis Platte 0,72 : 0,99
sc = lambda a: np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((WP, HP), Image.BICUBIC)).astype(np.float32) / 255.0
def quer(a, fx, fy=1):   # in x verschmieren (Wisch-/Arbeitsrichtung)
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
    return np.asarray(im.resize((max(8, a.shape[1] // fx), max(8, a.shape[0] // fy)), Image.BILINEAR).resize((a.shape[1], a.shape[0]), Image.BICUBIC)).astype(np.float32) / 255.0
def norm(a): return (a - a.min()) / (np.ptp(a) + 1e-6)
ds = sc(rost); hs = sc(hell); dd = np.stack([sc(d[..., i]) for i in range(3)], -1)
vv, uu = np.mgrid[0:HP, 0:WP].astype(np.float32); u = uu / WP; v = 1 - vv / HP     # Bildzeile 0 = v 1 (hinten)
# Abplatzer: Scan-Rostmaske 4x quer gestreckt -> laengliche, gestreifte Inseln; Zone = Vorderkante (zerrissen) + Ecke
ab = norm(quer(weich(ds * 0.35, 3) + weich(ds * 0.35, 10), 4, 1))
# v8 (Pruefstelle 17.12. v7): Lage wie im Original-Nahbild abgelesen: grosse Flaeche an der HINTERKANTE links,
# laengliche Streifen quer durch Mitte/links, einzelne rechts; Vorderkante ruhig.
def ell(cu, cv, ru, rv): return np.exp(-(((u - cu) / ru) ** 2 + ((v - cv) / rv) ** 2))
zone = (ell(0.24, 0.97, 0.30, 0.12) * 1.25 + ell(0.26, 0.62, 0.17, 0.065) + ell(0.46, 0.76, 0.15, 0.058) + ell(0.40, 0.32, 0.15, 0.058)
        + ell(0.62, 0.50, 0.13, 0.05) * 0.95 + ell(0.90, 0.42, 0.09, 0.045) * 0.9 + ell(0.14, 0.42, 0.10, 0.05) * 0.9
        + ell(0.72, 0.66, 0.11, 0.045) * 0.85 + ell(0.30, 0.82, 0.13, 0.05) * 0.9 + ell(0.58, 0.22, 0.11, 0.045) * 0.75
        + ell(0.52, 0.40, 0.10, 0.04) * 0.85 + ell(0.84, 0.58, 0.09, 0.04) * 0.8 + ell(0.18, 0.28, 0.09, 0.035) * 0.7
        + np.exp(-v / 0.03) * 0.15 + 0.08)
def rang(a): r_ = np.empty(a.size, np.float32); r_[a.ravel().argsort()] = np.linspace(0, 1, a.size, dtype=np.float32); return r_.reshape(a.shape)
ab2 = rang(quer(weich(ds, 1.5) + 0.5 * weich(hs, 2), 3, 1)); ab = rang(ab)   # Rang statt min/max: Ausreisser stauchen sonst alles   # feiner, kontrastreich -> zerrissene Raender, Splitter
wert = 1.35 * np.minimum(zone, 0.78) + 0.9 * (ab2 - 0.5) + 0.4 * (ab - 0.5)   # Rauschen addiert: zerrissene Raender, Loecher, Splitter
abpl = (wert > np.percentile(wert, 86.5)).astype(np.float32)   # v9: deutlich mehr abgenutzt (Pruefstelle v8)
blank = (wert > np.percentile(wert, 99.4)).astype(np.float32)                        # blankes Metall nur im Kern, grau (kein Rostring)
lack = np.array([0.33, 0.10, 0.08], np.float32)                     # BB1 1812b: Lackreste wirkten wie Blut -> stumpferes Ziegelrot
creme = np.array([0.66, 0.60, 0.48], np.float32)
glatt_p = hs - weich(hs, 10)
var = glatt_p[..., None] * 0.18 + (weich(hs, 60) - hs.mean())[..., None] * np.array([0.40, 0.11, 0.09], np.float32)
alb = lack[None, None] + var
alb = alb * (1 - abpl[..., None]) + (creme[None, None] + var * 0.3) * abpl[..., None]
alb = alb * (1 - blank[..., None]) + (np.array([0.30, 0.28, 0.26], np.float32)[None, None] * 0.8 + dd * 0.2) * blank[..., None]
# Kratzer + Schlagstellen (Arbeitsrichtung x, haeufiger vorn), hell = Grundierung
kr = Image.new("L", (WP, HP), 0); dr = ImageDraw.Draw(kr)
for _ in range(260):
    vy = min(0.98, rng.expovariate(1 / 0.28)); y = (1 - vy) * HP; x = rng.uniform(0, WP); l = rng.uniform(15, 140); a = rng.gauss(0, 0.12)
    dr.line([(x, y), (x + l * math.cos(a), y + l * math.sin(a))], fill=rng.randint(90, 200), width=rng.choice((1, 1, 2)))
for _ in range(10):   # Schlagstellen
    vy = min(0.95, rng.expovariate(1 / 0.25)); y = (1 - vy) * HP; x = rng.uniform(0, WP); r_ = rng.uniform(2, 5)
    dr.ellipse([x - r_ * 1.6, y - r_, x + r_ * 1.6, y + r_], fill=220)
kr = np.asarray(kr).astype(np.float32)[..., None] / 255.0
alb = alb * (1 - 0.8 * kr) + creme[None, None] * 0.8 * kr
# Mikrokratzer: feines quer verschmiertes Rauschen, hellt den Lack leicht auf
# v9: frei gezeichnete feine Kratzer (vorher verschmiertes Zufallsraster -> sichtbares Ziegelmuster, Pruefstelle v8)
mi = Image.new("L", (WP, HP), 0); dm = ImageDraw.Draw(mi)
for _ in range(1800):
    x = rng.uniform(0, WP); y = rng.uniform(0, HP); l = rng.uniform(8, 70); a = rng.gauss(0, 0.18)
    dm.line([(x, y), (x + l * math.cos(a), y + l * math.sin(a))], fill=rng.randint(30, 110), width=1)
mk = np.asarray(mi).astype(np.float32)[..., None] / 255.0
alb = alb * (1 - 0.35 * mk) + np.array([0.55, 0.30, 0.26], np.float32)[None, None] * 0.35 * mk
# dunkle Schmutzpunkte
sp = Image.new("L", (WP, HP), 0); dp = ImageDraw.Draw(sp)
for _ in range(90):
    x = rng.uniform(0, WP); y = rng.uniform(0, HP); r_ = rng.uniform(1.5, 6)
    dp.ellipse([x - r_ * rng.uniform(0.7, 1.6), y - r_, x + r_, y + r_ * rng.uniform(0.7, 1.4)], fill=rng.randint(100, 230))
sp = weich(np.asarray(sp).astype(np.float32) / 255.0, 1)[..., None]
alb = alb * (1 - 0.8 * sp) + np.array([0.04, 0.03, 0.025], np.float32)[None, None] * 0.8 * sp
# Oel/Wisch: gerichtete Bahnen (quer verschmiertes Rauschen) in Huellen, Zone hinten rechts verschmiert fast schwarz, Tropfen
fahne = norm(quer(weich(hs, 8), 10, 2))                                          # leichte Wischfahnen nach links
dunkel = np.clip(ell(0.80, 0.84, 0.20, 0.15) ** 0.8 * 0.95 * (0.75 + 0.35 * fahne) + ell(0.58, 0.84, 0.22, 0.07) * 0.35 * fahne, 0, 0.95)
dunkel = weich(dunkel, 12)
tr = Image.new("L", (WP, HP), 0); dt = ImageDraw.Draw(tr)
for _ in range(6):   # wenige Oeltropfen, unregelmaessig
    x = rng.uniform(0.15, 0.95) * WP; y = rng.uniform(0.05, 0.6) * HP; r_ = rng.uniform(4, 14)
    dt.ellipse([x - r_, y - r_ * rng.uniform(0.6, 1.0), x + r_ * rng.uniform(1.0, 1.8), y + r_], fill=rng.randint(120, 220))
dunkel = np.maximum(dunkel, weich(np.asarray(tr).astype(np.float32) / 255.0, 2) * 0.8)[..., None]
alb = alb * (1 - 0.88 * dunkel) + np.array([0.03, 0.022, 0.018], np.float32)[None, None] * 0.88 * dunkel
rough = 0.82 + 0.1 * abpl - 0.25 * blank - 0.45 * dunkel[..., 0] - 0.1 * kr[..., 0]   # Lack stumpf, Oel und blanke Stellen glaenzen
speichern(os.path.join(TEX, "wb_platte_rot"), alb, rough)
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

# --- Plattenkante (v7): hell abgegriffen mit blanken Stellen (Original: Kante hell) ---
blankk = np.clip((weich(hell, 3) - np.percentile(weich(hell, 3), 70)) * 6, 0, 1)[..., None]
kante = (0.80 + glatt * 0.5)[..., None] * np.array([0.56, 0.57, 0.58], np.float32)
kante = kante * (1 - blankk) + np.array([0.72, 0.72, 0.73], np.float32) * blankk
speichern(os.path.join(TEX, "wb_kante_hell"), kante, 0.55 - 0.25 * blankk[..., 0])

for n in ("wb_platte_rot", "wb_bein_grau", "wb_kante_hell"):
    a = np.asarray(Image.open(os.path.join(TEX, n, "diff.jpg")).convert("RGB")).astype(np.float32)
    lum = a @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    print(n, "mittl. sRGB", a.reshape(-1, 3).mean(0).round(0), "P5/P50/P95", np.percentile(lum, [5, 50, 95]).round(0))
