"""Wellblech-Materialien (gemeinsam fuer Wandsets und Vordaecher)."""
import numpy as np
import cc0mat as C


def _fbm(rng, n, octs=(4, 8, 16, 32, 64), w=(1.0, 0.7, 0.5, 0.3, 0.2)):
    from PIL import Image
    a = np.zeros((n, n), np.float32)
    for o, ww in zip(octs, w):
        r = rng.random((o, o)).astype(np.float32)
        a += ww * np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), np.float32) / 255.0
    a -= a.min(); return a / max(a.max(), 1e-6)


_WB = {}
def wb_mat(zust, k, tint=None, dach=False):
    """Wellblech-Material: verzinkt (Zinkblume, Walzstreifen); Alterung: Rost beginnt an Schrauben (Laeufer nach unten), Unterkante, Ueberlappung, Schnittkanten; Flaechen stumpf-grau mit Weissrost."""
    key = (zust, k, tint, dach)
    if key in _WB: return _WB[key]
    from PIL import Image
    n = 512; rng = np.random.default_rng(777 + k * 13 + len(zust)); yy = np.linspace(0, 1, n)[:, None]; xx = np.linspace(0, 1, n)[None, :]
    base = np.array(tint if tint else [[168, 174, 178], [156, 162, 168], [178, 182, 184]][k % 3], np.float32)
    spangle = _fbm(rng, n, (14, 28, 56, 112), (1, .7, .5, .3))                 # Zinkblumen
    brush = np.asarray(Image.fromarray((rng.random((n, 1)) * 255).astype(np.uint8)).resize((n, n)), np.float32) / 255.0
    a = base[None, None, :] * (0.84 + 0.2 * spangle[..., None] + 0.05 * brush[..., None])
    rough = 0.36 + 0.18 * spangle; metal = np.full((n, n), 0.6, np.float32)
    if tint is not None: rough = 0.5 + 0.2 * spangle; metal = np.full((n, n), 0.15, np.float32); a = base[None, None, :] * (0.92 + 0.12 * spangle[..., None])   # Lack statt Zink
    rust = np.zeros((n, n), np.float32); weiss = np.zeros((n, n), np.float32)
    if zust != "heil":
        st = {"verwittert": 0.55, "beschaedigt": 0.8, "zerstoert": 1.0}[zust]
        pxm = lambda u: int((u % 1.0) * n); pym = lambda y: int((1 - y) * n)
        Y, X = np.mgrid[0:n, 0:n]
        wave = 1.0 / 13
        for pnx in (-0.5, 0.0):                                       # Schraubenpositionen beider Tafeln (u = x mod 1, v = 1 - y)
            for kk in range(6):
                sxu = pnx + kk * wave + wave * 0.5
                for sy in (0.18, 0.5, 0.82):
                    if dach: continue
                    cx, cy = pxm(sxu), pym(sy)
                    if (not dach) and rng.random() < 0.12 + 0.3 * st:
                        sk = 0.25 + 1.8 * rng.random() ** 2.5      # wenige Schrauben stark, viele fast sauber
                        r = (4 + rng.random() * 4 * st) * sk
                        halo = np.clip(1 - np.hypot(X - cx, Y - cy) / (r * 2.4), 0, 1) ** 1.5
                        ln = int((30 + rng.random() * 200) * st * sk); w = 1.8 + rng.random() * 3.0 * sk
                        lauf = ((np.abs(X - cx) < w) & (Y >= cy) & (Y < cy + ln)) * np.clip(1 - (Y - cy) / max(ln, 1), 0, 1) ** 0.6
                        rust = np.maximum(rust, np.clip(halo * 1.6 + lauf * 0.9, 0, 1))
        nz = _fbm(rng, n, (30, 60, 120), (1, .6, .4))
        unter = np.clip((0.07 - (1 - yy) * 0 - yy[::-1]) / 0.07, 0, 1)            # Unterkante (unten = Bild unten)
        unter = np.clip((yy - 0.93) / 0.07, 0, 1) * (0.5 + nz)                   # y=0 ist Bildunterkante
        mitte = np.clip(1 - np.abs(yy - 0.5) / 0.02, 0, 1) * 0.0
        rust = np.maximum(rust, np.clip(unter * st * 1.4, 0, 1))
        rust = np.maximum(rust, np.clip((nz - (1.0 - (0.55 if dach else 0.28) * st)) * 8, 0, 1))      # Rostnester (Dach: mehr)
        weiss = np.clip((_fbm(rng, n, (5, 14, 40), (1, .7, .5)) - 0.5) * 3.0, 0, 1) * (0.5 + 0.5 * st)
        a = a * (1 - 0.35 * weiss[..., None]) + np.array([196, 196, 190], np.float32) * weiss[..., None] * 0.35       # Weissrost, stumpf
        rough = rough * (1 - weiss) + 0.75 * weiss; metal = metal * (1 - 0.8 * weiss)
        col = np.array([[130, 66, 30], [152, 80, 36], [104, 54, 28]][k % 3], np.float32)
        tone = (0.65 + 0.6 * _fbm(rng, n, (16, 64), (1, .6)))[..., None]
        a = a * (1 - rust[..., None]) + col * tone * rust[..., None]
        rough = rough * (1 - rust) + (0.86 + 0.1 * spangle) * rust; metal = metal * (1 - rust) + 0.1 * rust
    h = 0.4 * spangle + 0.9 * rust * _fbm(rng, n, (16, 48), (1, .6))
    gx = np.gradient(h, axis=1) * 6; gy = np.gradient(h, axis=0) * 6
    nrm = np.stack([128 - gx * 128, 128 + gy * 128, np.full((n, n), 255.0)], -1)
    orm = np.stack([np.full((n, n), 255.0) * (1 - 0.35 * rust), rough * 255, metal * 255], -1)
    f = lambda arr, q=90: C._jpg(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), q)
    m = C.Mat("ls_wb_%s_%d_%s%s" % (zust, k, "t%d" % (abs(hash(tint)) % 999) if tint else "", "d" if dach else ""), "ls_wb", custom=(f(a), f(nrm, 85), f(orm)), metal=1.0, rough=1.0, uv=1.0)
    _WB[key] = m; return m


