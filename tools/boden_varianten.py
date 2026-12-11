#!/usr/bin/env python3
"""Bodenstapel auf 16 Lagen erweitern (Lord 9.12. 11:44: viele Texturen, sauber verzahnt): Lagen 0–7 bleiben (QS-freigegeben),
8–15 sind je eine Variante der Lage i−8 aus CC0-Scans (Poly Haven / ambientCG), Farbmittel je Kanal auf die Grundlage
angeglichen, damit lage_ton und Biomfarben gleich bleiben. Höhe (nrm.b) aus der Helligkeit (Scans ohne Displacement).
Aufruf: boden_varianten.py <boden_cc0> <ground-Ordner>"""
import sys, glob
import numpy as np
from PIL import Image, ImageFilter
src, dst = sys.argv[1], sys.argv[2]
N = 1024
VAR = ["Grass007", "dry_decay_leaves", "forrest_ground_03", "brown_mud_03", "Ground037", "gravel_ground_01", "dry_ground_01", "leaf_scattered_gravel"]
def lin(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def srgb(c): return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(np.maximum(c, 0), 1 / 2.4) - 0.055)
def eins(d, *muster):
    for m in muster:
        f = glob.glob(f"{src}/{d}/*{m}*")
        if f: return f[0]
    raise SystemExit(f"fehlt {d} {muster}")
A = np.asarray(Image.open(f"{dst}/boden_albedo.webp").convert("RGBA")).copy()
Nm = np.asarray(Image.open(f"{dst}/boden_normal.webp").convert("RGBA")).copy()
A = np.concatenate([A, np.zeros_like(A)]); Nm = np.concatenate([Nm, np.zeros_like(Nm)])
for k, d in enumerate(VAR):
    i = 8 + k
    rgb = lin(np.asarray(Image.open(eins(d, "diff", "Color")).convert("RGB").resize((N, N), Image.LANCZOS), np.float64) / 255)
    basis = lin(A[k * N:(k + 1) * N, :, :3].astype(np.float64) / 255).reshape(-1, 3).mean(0)
    rgb = rgb / np.maximum(rgb.reshape(-1, 3).mean(0), 1e-4) * basis
    rau = np.asarray(Image.open(eins(d, "rough", "Roughness")).convert("L").resize((N, N), Image.LANCZOS))
    nor = np.asarray(Image.open(eins(d, "nor_gl", "NormalGL")).convert("RGB").resize((N, N), Image.LANCZOS))
    ao = np.asarray(Image.open(eins(d, "_ao_", "AmbientOcclusion")).convert("L").resize((N, N), Image.LANCZOS))
    lum = Image.fromarray(np.clip(srgb(rgb.mean(2) / max(basis.mean(), 1e-4) * 0.5) * 255, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2))
    h = np.asarray(lum, np.float64); h = (h - np.percentile(h, 2)) / max(np.percentile(h, 98) - np.percentile(h, 2), 1); h = np.clip(h, 0, 1)
    A[i * N:(i + 1) * N] = np.dstack([np.clip(np.rint(srgb(rgb) * 255), 0, 255).astype(np.uint8), rau])
    Nm[i * N:(i + 1) * N] = np.dstack([nor[..., 0], nor[..., 1], np.rint(h * 255).astype(np.uint8), ao])
    print(i, d, "Mittel linear", rgb.reshape(-1, 3).mean(0).round(4))
# WebP erlaubt höchstens 16383 px Kantenlänge: 16 Lagen als 2 Spalten × 8 Zeilen, Godot liest zeilenweise (Lage = Zeile·2 + Spalte)
def raster(X):
    out = np.zeros((8 * N, 2 * N, 4), np.uint8)
    for k in range(16):
        out[(k // 2) * N:(k // 2 + 1) * N, (k % 2) * N:(k % 2 + 1) * N] = X[k * N:(k + 1) * N]
    return out
Image.fromarray(raster(A), "RGBA").save(f"{dst}/boden_albedo.webp", lossless=True)
Image.fromarray(raster(Nm), "RGBA").save(f"{dst}/boden_normal.webp", lossless=True)
