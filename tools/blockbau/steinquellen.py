"""Weitere Einzelziegel-Quellen fuer den Klinker-Steinpool (Bild-QS 15.12.): Flecken/Striche -> Stein streichen, nicht despeckeln."""
import numpy as np, glob
from PIL import Image
from scipy import ndimage as ndi
Q = "E:/LordSurvival/_arbeit/wsv3/bq/"
LMAX = 12.5
SPITZE = 60.0
LH = 16.0
def steine(ordner, mode, n=30, s=2.0, fl=0.7):
    f = glob.glob(Q + ordner + "/*BaseColor.jpg")[0]
    im = np.asarray(Image.open(f).convert("RGB"), np.float32); L = im.mean(2)
    if mode == "sat": mask = ndi.binary_opening(((im.max(2) - im.min(2)) / np.maximum(im.max(2), 1)) > 0.30, iterations=2)
    else:
        lb = ndi.gaussian_filter(L, 25); mask = ndi.binary_opening(ndi.gaussian_filter(L, 1.5) < lb - 1.5, iterations=2) if mode == "dunkel" else None
    lab, k = ndi.label(mask); out = []
    for i, sl in enumerate(ndi.find_objects(lab), 1):
        y0, y1, x0, x1 = sl[0].start, sl[0].stop, sl[1].start, sl[1].stop; w, h = x1 - x0, y1 - y0
        if y0 < 4 or x0 < 4 or y1 > im.shape[0] - 4 or x1 > im.shape[1] - 4: continue
        if not (2.8 <= w / h <= 4.8) or not (40 <= h <= 110): continue
        m = lab[sl] == i
        if m.mean() < 0.8: continue
        inner = m & ndi.binary_erosion(m, iterations=4)
        if inner.sum() < 600: continue
        reg = im[sl]; Ls = L[sl]; pix = Ls[inner]
        ch = reg[..., 0] - reg[..., 2]
        hp = ndi.gaussian_filter(ch, 2.0) - ndi.gaussian_filter(ch, 7.0); lhp = ndi.gaussian_filter(Ls, 2.0) - ndi.gaussian_filter(Ls, 7.0)
        lhp2 = ndi.gaussian_filter(Ls, 3.0) - ndi.gaussian_filter(Ls, 14.0)
        fleck = max(np.abs(hp[inner]).max() / 22.0, np.abs(lhp[inner]).max() / LH, lhp2[inner].max() / LMAX)
        hell = float((pix > np.percentile(pix, 50) + 42).mean()); hell = 0.0 if hell < 0.0015 else hell
        if fleck > fl or pix.max() > np.percentile(pix, 50) + SPITZE or hell > 0.004 or pix.std() > 40: continue
        out.append((fleck, (x0 + 3, y0 + 3, w - 6, h - 6)))
    out.sort(key=lambda t: t[0]); return [b for _, b in out[:n]], f
if __name__ == "__main__":
    for o, mo in (("Brick_Wall_uckneatfw".lower(), "sat"),):
        pass
    import os
    for d in os.listdir(Q):
        if d.startswith(("brick_wall_uck", "dark_brick")):
            for mo in ("sat", "dunkel"):
                try: b, f = steine(d, mo)
                except Exception as e: print(d, mo, "ERR", e); continue
                print(d, mo, len(b))
