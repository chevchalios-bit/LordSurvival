"""CC0-Einzelstein-Kandidaten aus ambientCG (nur CC0): findet ganze Steine, die Handsichtung waehlt aus (steinpool_cc0.json)."""
import numpy as np, glob, json, sys
from PIL import Image, ImageDraw
from scipy import ndimage as ndi
R = "I:/LordSurvival/_quellen/texturen/ambientcg_cc0/entpackt/"
def kand(mid, mode):
    f = R + mid + "/" + mid + "_1K-JPG_Color.jpg"; im = np.asarray(Image.open(f).convert("RGB"), np.float32); L = im.mean(2)
    if mode == "sat": mask = ndi.binary_opening(((im.max(2) - im.min(2)) / np.maximum(im.max(2), 1)) > 0.28, iterations=1)
    else: mask = ndi.binary_opening(ndi.gaussian_filter(L, 1.0) < ndi.gaussian_filter(L, 18) - 4, iterations=1)
    lab, k = ndi.label(mask); out = []
    for i, sl in enumerate(ndi.find_objects(lab), 1):
        y0, y1, x0, x1 = sl[0].start, sl[0].stop, sl[1].start, sl[1].stop; w, h = x1 - x0, y1 - y0
        if y0 < 2 or x0 < 2 or y1 > im.shape[0] - 2 or x1 > im.shape[1] - 2: continue
        if not (2.7 <= w / h <= 4.2) or not (14 <= h <= 70): continue
        m = lab[sl] == i
        if m.mean() < 0.85: continue
        inner = m & ndi.binary_erosion(m, iterations=2)
        if inner.sum() < 150: continue
        Ls = L[sl]; reg = im[sl]; pix = Ls[inner]
        lhp = ndi.gaussian_filter(Ls, 1.5) - ndi.gaussian_filter(Ls, 5)
        if np.abs(lhp[inner]).max() > 22 or pix.max() > np.percentile(pix, 50) + 55: continue
        out.append((x0 + 2, y0 + 2, w - 4, h - 4))
    return out
if __name__ == "__main__":
    res = {}
    for mid, mo in (("Bricks054","dunkel"),("Bricks057","dunkel"),("Bricks059","sat"),("Bricks005","sat"),("Bricks077","sat"),("Bricks101","sat"),("Bricks034","dunkel"),("Bricks094","sat"),("Bricks096","dunkel")):
        for m_ in (mo, "dunkel" if mo == "sat" else "sat"):
            try: b = kand(mid, m_)
            except Exception as e: print(mid, e); continue
            if len(b) > len(res.get(mid, [])): res[mid] = b
        print(mid, len(res.get(mid, [])))
    json.dump(res, open("E:/LordSurvival/_arbeit/wsv3/cc0_kand.json", "w"))
