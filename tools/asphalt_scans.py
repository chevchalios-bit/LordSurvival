#!/usr/bin/env python3
"""Packt drei Poly-Haven-Asphaltscans (CC0 1.0) zu zwei Texturstapeln für terrain.gdshader (Lord 9.12. 15:17: „mehr wie 7 Days“).
asph_scan_alb: RGB Grundfarbe (auf Ziel-Mittel gebracht), A Rauheit. asph_scan_nrm: RG Normal (OpenGL), B Höhe, A frei.
Lagen: 0 asphalt_07 (Fahrbahn, Splitt), 1 road_damaged_clean (alt/ausgeblichen, entsättigt), 2 clean_asphalt (Flicken/Bitumen).
Aufruf: asphalt_scans.py <boden_cc0-Ordner> <Ziel>"""
import sys
import numpy as np
from PIL import Image
src, dst = sys.argv[1], sys.argv[2]
N = 1024
LAGEN = [("asphalt_07", (0.050, 0.046, 0.041), 0.0), ("road_damaged_clean", (0.080, 0.075, 0.068), 0.6), ("clean_asphalt", (0.030, 0.029, 0.028), 0.0)]
def lin(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def srgb(c): return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(np.maximum(c, 0), 1 / 2.4) - 0.055)
alb = np.zeros((N * len(LAGEN), N, 4), np.uint8); nrm = np.zeros_like(alb)
for k, (n, ziel, entsatt) in enumerate(LAGEN):
    d = f"{src}/{n}/{n}"
    a = lin(np.asarray(Image.open(f"{d}_diff_2k.jpg").convert("RGB").resize((N, N), Image.LANCZOS), np.float64) / 255)
    g = a.mean(axis=2, keepdims=True); a = a * (1 - entsatt) + g * entsatt
    a = a / a.reshape(-1, 3).mean(0) * np.array(ziel)   # Mittel je Kanal auf Ziel: Ton kommt vom Shader-Abgleich, Struktur vom Scan
    r = np.asarray(Image.open(f"{d}_rough_2k.jpg").convert("L").resize((N, N), Image.LANCZOS))
    nm = np.asarray(Image.open(f"{d}_nor_gl_2k.jpg").convert("RGB").resize((N, N), Image.LANCZOS))
    h = np.asarray(Image.open(f"{d}_disp_2k.png").resize((N, N), Image.LANCZOS), np.float64)
    h = (h - h.min()) / max(h.max() - h.min(), 1e-6)
    alb[k * N:(k + 1) * N] = np.dstack([np.clip(np.rint(srgb(a) * 255), 0, 255).astype(np.uint8), r])
    nrm[k * N:(k + 1) * N] = np.dstack([nm[..., 0], nm[..., 1], np.rint(h * 255).astype(np.uint8), np.full((N, N), 255, np.uint8)])
    print(n, "Mittel linear", a.reshape(-1, 3).mean(0).round(4))
Image.fromarray(alb, "RGBA").save(f"{dst}/asph_scan_alb.png"); Image.fromarray(nrm, "RGBA").save(f"{dst}/asph_scan_nrm.png")
