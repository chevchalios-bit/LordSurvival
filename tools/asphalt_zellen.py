#!/usr/bin/env python3
"""Asphalt-Zellkarten für terrain.gdshader (Leistungsprüfer #77: Rechen-Voronoi kostete +0,18–0,22 ms GPU).

Erzeugt nahtlos kachelnde Karten nach game/assets/materials/strasse/:
  asph_a.png  2048² über 64 m (3,1 cm/px): R Rissabstand vorzeichenbehaftet (0,5 + m/0,5; Bild-QS R9: unvorzeichenbehaftet gab am 3-cm-Raster eine Perlenkette), G Flickkante vorzeichenbehaftet (0,5 + m), B Rissabstand OHNE Vorzeichen (m/0,25; Code-QS R10 P1: Vorzeichen kippt, wo die zweitnächste Zelle wechselt → Shader nimmt max(|R|, B − Saum), Phantomrisse nur noch im Saum am echten Riss),
              B Flickfugen-Abstand (m/0,25), A Abstand zum Zellpunkt (m/1,0)
  asph_b.png  1024² über 64 m: R Rissgate je Kante (7-m-Zellen), G h4 (3-m-Zelle), B/A Richtung Zellpunkt→Pixel (×0,5+0,5)
  asph_korn.png 1024² über 4 m (4 mm/px): R Korn 2,5 cm, G Korn 8 cm, B Splitt, A Schlagloch-Ausfransung
Zellzahlen ganzzahlig je Periode: Risszellen 9 (7,1 m), Schlaglochzellen 21 (3,05 m). Master v18 Kap. 12 Optik/T3.
"""
import os, sys
import numpy as np
from PIL import Image

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "..", "game", "assets", "materials", "strasse")
P = 64.0


def hash2(ix, iy, seed):
    h = (ix.astype(np.uint32) * np.uint32(0x8DA6B343)) ^ (iy.astype(np.uint32) * np.uint32(0xD8163841)) ^ np.uint32(seed * 0x9E3779B1 & 0xFFFFFFFF)
    h ^= h >> np.uint32(13); h *= np.uint32(0x5BD1E995); h ^= h >> np.uint32(15)
    return (h & np.uint32(0xFFFFFF)).astype(np.float64) / 16777215.0


def wr(x, y, per, seed):
    """Wertrauschen wie wr() im Shader, Gitter mit Periode per."""
    ix, iy = np.floor(x), np.floor(y)
    fx, fy = x - ix, y - iy
    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    ix = ix.astype(np.int64); iy = iy.astype(np.int64)
    g = lambda a, b: hash2((ix + a) % per, (iy + b) % per, seed)
    return (g(0, 0) * (1 - fx) + g(1, 0) * fx) * (1 - fy) + (g(0, 1) * (1 - fx) + g(1, 1) * fx) * fy


def zellen(x, y, per, seed):
    """Voronoi F1/F2 einpassig wie asph_zellen(): Kantenabstand, Zellhash, Punktabstand, Richtung Punkt→Pixel (Zelleinheiten)."""
    nx, ny = np.floor(x), np.floor(y)
    fx, fy = x - nx, y - ny
    nx = nx.astype(np.int64); ny = ny.astype(np.int64)
    m1 = np.full(x.shape, 8.0); m2 = np.full(x.shape, 8.0)
    r1x = np.ones(x.shape); r1y = np.ones(x.shape); r2x = np.full(x.shape, 2.0); r2y = np.full(x.shape, 2.0)
    g1x = np.zeros(x.shape, np.int64); g1y = np.zeros(x.shape, np.int64)
    g2x = np.zeros(x.shape, np.int64); g2y = np.zeros(x.shape, np.int64)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            cx, cy = (nx + i) % per, (ny + j) % per
            rx = i + hash2(cx, cy, seed) - fx
            ry = j + hash2(cx, cy, seed + 1) - fy
            d = rx * rx + ry * ry
            a = d < m1
            b = (~a) & (d < m2)
            m2 = np.where(a, m1, np.where(b, d, m2))
            r2x = np.where(a, r1x, np.where(b, rx, r2x)); r2y = np.where(a, r1y, np.where(b, ry, r2y))
            g2x = np.where(a, g1x, np.where(b, i, g2x)); g2y = np.where(a, g1y, np.where(b, j, g2y))
            m1 = np.where(a, d, m1); r1x = np.where(a, rx, r1x); r1y = np.where(a, ry, r1y)
            g1x = np.where(a, i, g1x); g1y = np.where(a, j, g1y)
    kante = (m2 - m1) / (2 * np.maximum(np.hypot(r2x - r1x, r2y - r1y), 1e-4))
    c1x, c1y = (nx + g1x) % per, (ny + g1y) % per
    c2x, c2y = (nx + g2x) % per, (ny + g2y) % per
    h = hash2(c1x, c1y, seed + 2)
    h2 = hash2(c2x, c2y, seed + 2)
    # Kantenwert: gleich auf beiden Seiten einer Kante (Riss ganz oder gar nicht, nicht halbseitig)
    i1, i2 = c1y * per + c1x, c2y * per + c2x
    hk = hash2(np.minimum(i1, i2), np.maximum(i1, i2), seed + 5)
    d1 = np.sqrt(m1)
    rx, ry = -r1x / np.maximum(d1, 1e-5), -r1y / np.maximum(d1, 1e-5)
    vz = np.where(i1 < i2, 1.0, -1.0)   # Seite der Kante: kleinere Zell-Nr. positiv → vorzeichenbehafteter Abstand, linear filterbar
    return kante, h, d1, rx, ry, h2, hk, vz


def gitter(n, laenge):
    t = (np.arange(n) + 0.5) / n * laenge
    return np.meshgrid(t, t)   # x = Spalte, y = Zeile (Shader: p.x → u, p.y(z) → v)


def u8(v):
    return np.clip(np.rint(v * 255.0), 0, 255).astype(np.uint8)


def main():
    os.makedirs(OUT, exist_ok=True)
    # --- Karte A + B (64 m) ---
    for n, name in ((2048, "a"), (1024, "b")):
        X, Y = gitter(n, P)
        # Risse: 9 Zellen je 64 m, leicht verzerrt (wr mit 58 Gitterpunkten je Periode ≈ p·0,9)
        wx = (wr(X * 58 / P, Y * 58 / P, 58, 11) - 0.5) * 0.12
        wy = (wr(X * 58 / P + 7, Y * 58 / P + 3, 58, 12) - 0.5) * 0.12
        k1, _, _, _, _, _, hk1, vz1 = zellen(X * 9 / P + wx, Y * 9 / P + wy, 9, 21)
        k4, h4, d4, rx, ry, h4b, _, _ = zellen(X * 21 / P, Y * 21 / P, 21, 31)
        cell1, cell4 = P / 9, P / 21
        # Flickstellen (Bild-QS #77 R11 P1: wie 7D-Bitumenflicken): gefräste Rechtecke 0,5–2,6 m, teils zu L/Doppel gekoppelt,
        # unregelmäßig verteilt, ~2,5 % Fläche, leicht gedreht (±5°). G = vorzeichenbehafteter Abstand zur Flickkante (> 0 innen), 0,5 + d.
        rng = np.random.default_rng(71)
        sd = np.full(X.shape, -0.5)
        rects = []
        for _ in range(64):
            cx, cy = rng.uniform(0, P, 2)
            w, h = rng.uniform(0.5, 2.6), rng.uniform(0.4, 1.6)
            a = rng.uniform(-0.09, 0.09) + (np.pi / 2 if rng.random() < 0.5 else 0.0)
            rects.append((cx, cy, w, h, a))
            if rng.random() < 0.3:   # angesetzter zweiter Flick (L-Form/Verlängerung)
                ox = (w / 2 + rng.uniform(0.2, 0.9)) * (1 if rng.random() < 0.5 else -1)
                oy = rng.uniform(-h / 2, h / 2)
                rects.append((cx + ox * np.cos(a) - oy * np.sin(a), cy + ox * np.sin(a) + oy * np.cos(a), rng.uniform(0.6, 1.6), rng.uniform(0.4, 1.2), a))
        for cx, cy, w, h, a in rects:
            dx = np.mod(X - cx + P / 2, P) - P / 2
            dy = np.mod(Y - cy + P / 2, P) - P / 2
            lx = np.abs(dx * np.cos(a) + dy * np.sin(a)) - w / 2
            ly = np.abs(-dx * np.sin(a) + dy * np.cos(a)) - h / 2
            box = np.hypot(np.maximum(lx, 0), np.maximum(ly, 0)) + np.minimum(np.maximum(lx, ly), 0)
            sd = np.maximum(sd, -box)
        sd = np.clip(sd, -0.5, 0.5)
        if name == "a":
            img = np.dstack([u8(0.5 + np.clip(vz1 * k1 * cell1, -0.25, 0.25) / 0.5), u8(0.5 + sd / 0.5 * 0.5), u8(k1 * cell1 / 0.25), u8(d4 * cell4 / 1.0)])
        else:
            img = np.dstack([u8(hk1), u8(h4), u8(rx * 0.5 + 0.5), u8(ry * 0.5 + 0.5)])
        Image.fromarray(img, "RGBA").save(os.path.join(OUT, f"asph_{name}.png"), optimize=True)
    # --- Korn (4 m) ---
    L = 4.0
    X, Y = gitter(1024, L)
    k40 = wr(X * 160 / L, Y * 160 / L, 160, 41)        # ≈ p·40
    k12 = wr(X * 48 / L + 3, Y * 48 / L + 6, 48, 42)    # ≈ p·12
    spl = wr(X * 120 / L + 17, Y * 120 / L + 3, 120, 43)  # ≈ p·30
    fr = (0.55 * wr(X * 12 / L, Y * 12 / L, 12, 44) + 0.25 * wr(X * 44 / L, Y * 44 / L, 44, 45)) / 0.8
    Image.fromarray(np.dstack([u8(k40), u8(k12), u8(spl), u8(fr)]), "RGBA").save(os.path.join(OUT, "asph_korn.png"), optimize=True)
    print("ok", OUT)


if __name__ == "__main__":
    main()
