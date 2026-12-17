#!/usr/bin/env python3
"""Eigene Klang-Synthese für Fahrzeug-Zubehör (Lord 17.12.: Klingel, Hupe, Federung wie beim 7-Days-Fahrrad, nichts kopieren).

Master v19 Kap. 11a („nachvollziehbare Motor-, Reifen- und Federungsgeräusche“), 11h (Fahrrad leise, Motorrad laut).
Alles aus Formeln (Lizenz: eigen, CC0), Bausteine aus fahrzeuge_waffen_synth.py. Je Klang 8 Varianten, feste Seeds.
Freesound ist aus der Cloud nicht erreichbar; der Sound-Designer kann die Dateien später 1:1 (gleiche Namen) ersetzen.
    python3 tools/sound/fahrzeuge_zubehoer_synth.py game/assets/sounds
Schreibt <Ziel>/fahrzeuge/fahrrad_klingel_NN.ogg, motorrad_hupe_NN.ogg, auto_hupe_NN.ogg, fahrzeug_federung_NN.ogg (Zusatz „auto“: nur auto_hupe).
"""
import os, sys, tempfile
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fahrzeuge_waffen_synth import SR, noise, env_decay, normalize, fade, write_ogg, band


def klingel(seed, laenge=1.3):
    """Daumenklingel: Hebel schlägt 3–5× schnell auf eine Stahlglocke (Schalenglocke, unharmonische Teiltöne), dann Ausklingen."""
    rng = np.random.default_rng(seed)
    n = int(laenge * SR); t = np.arange(n) / SR; x = np.zeros(n)
    f0 = 2050 * (1 + rng.uniform(-0.03, 0.03))
    teile = [(1.0, 1.0, 0.55), (2.41, 0.55, 0.35), (3.86, 0.35, 0.22), (5.52, 0.18, 0.14), (0.52, 0.12, 0.7)]   # Verhältnis, Pegel, Abklingzeit s
    schlaege = rng.integers(3, 6); takt = 1 / rng.uniform(13, 17)
    for k in range(schlaege):
        p = int((k * takt + rng.uniform(-0.004, 0.004)) * SR)
        if p < 0 or p >= n: continue
        m = n - p; tt = np.arange(m) / SR
        st = 0.75 + 0.25 * rng.random()
        for r, a, tau in teile:
            f = f0 * r * (1 + rng.uniform(-0.002, 0.002))
            x[p:] += st * a * np.sin(2 * np.pi * f * tt + rng.uniform(0, 6.28)) * np.exp(-tt / tau) * (1 + 0.04 * np.sin(2 * np.pi * 5.3 * tt))
        klick = noise(int(0.004 * SR), rng, 2500, 9000) * np.hanning(int(0.004 * SR)) * 0.6   # Hebel trifft Glocke
        x[p:p + len(klick)] += klick
    return x


def hupe(seed, laenge=0.75):
    """Elektrische Motorradhupe: Membran ~400 Hz, stark verzerrt (Rechteck-ähnlich), Trichterresonanz um 2,4 kHz."""
    rng = np.random.default_rng(seed)
    n = int(laenge * SR); t = np.arange(n) / SR
    f = 405 * (1 + rng.uniform(-0.04, 0.04)) * (1 + 0.004 * np.sin(2 * np.pi * 7 * t))
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.tanh(4.5 * np.sin(ph)) + 0.25 * np.tanh(3 * np.sin(2 * ph + 0.3))
    x = x + 0.9 * band(x, 1900, 3100)
    an = np.clip(t / 0.015, 0, 1); ab = np.clip((laenge - t) / 0.04, 0, 1)
    return x * an * ab + noise(n, rng, 2000, 8000) * 0.015 * an * ab


def autohupe(seed, laenge=0.9):
    """Pkw-Zweiklanghupe (Lord 17.12. 21:16): zwei Schneckenhörner ~350/440 Hz gleichzeitig, weicher als die Motorradhupe, Blechresonanz um 1,6 kHz."""
    rng = np.random.default_rng(seed)
    n = int(laenge * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for f0, a in ((352, 1.0), (440, 0.85)):
        f = f0 * (1 + rng.uniform(-0.03, 0.03)) * (1 + 0.003 * np.sin(2 * np.pi * 6 * t))
        ph = 2 * np.pi * np.cumsum(f) / SR
        x += a * (np.tanh(3.0 * np.sin(ph)) + 0.2 * np.tanh(2 * np.sin(2 * ph + 0.5)))
    x = x + 0.6 * band(x, 1300, 2200)
    an = np.clip(t / 0.02, 0, 1); ab = np.clip((laenge - t) / 0.05, 0, 1)
    return x * an * ab + noise(n, rng, 1500, 6000) * 0.01 * an * ab


def federung(seed, laenge=0.5):
    """Stoß in der Federung: dumpfer Schlag (Reifen/Gabel) plus klapperndes Blech (Schutzblech, Ständer, Kette)."""
    rng = np.random.default_rng(seed)
    n = int(laenge * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * rng.uniform(70, 110) * t) * env_decay(n, 0.05) * 1.0
    x += noise(n, rng, 60, 400) * env_decay(n, 0.04) * 0.6
    for k in range(rng.integers(4, 8)):
        p = int(rng.uniform(0.005, 0.25) * SR)
        m = int(rng.uniform(0.008, 0.02) * SR)
        if p + m >= n: continue
        f = rng.uniform(900, 2600)
        tt = np.arange(m) / SR
        x[p:p + m] += (np.sin(2 * np.pi * f * tt) * 0.5 + noise(m, rng, 1500, 6000)) * np.exp(-tt / 0.006) * rng.uniform(0.2, 0.5)
    return x


def main():
    ziel = sys.argv[1] if len(sys.argv) > 1 else 'game/assets/sounds'
    fz = os.path.join(ziel, 'fahrzeuge'); os.makedirs(fz, exist_ok=True)
    nur_auto = len(sys.argv) > 2 and sys.argv[2] == 'auto'
    with tempfile.TemporaryDirectory() as td:
        for i in range(8):
            write_ogg(normalize(fade(autohupe(1200 + i), 0.001, 0.03)), os.path.join(fz, f'auto_hupe_{i+1:02d}.ogg'), td)
            if nur_auto: continue
            write_ogg(normalize(fade(klingel(900 + i), 0.001, 0.05)), os.path.join(fz, f'fahrrad_klingel_{i+1:02d}.ogg'), td)
            write_ogg(normalize(fade(hupe(1000 + i), 0.001, 0.02)), os.path.join(fz, f'motorrad_hupe_{i+1:02d}.ogg'), td)
            write_ogg(normalize(fade(federung(1100 + i), 0.001, 0.03), rms_db=-22), os.path.join(fz, f'fahrzeug_federung_{i+1:02d}.ogg'), td)
    print('ZUBEHOER fertig', fz)


if __name__ == '__main__':
    main()
