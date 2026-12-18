"""Gemeinsame Gebrauchsspuren fuer Block-Bauer 2 (18.12., Lord "Alle Punkte umsetzen": Ursachen zentral loesen).
Die Pruefstelle hat dieselben Fehler mehrfach gemeldet; hier stehen die abgenommenen Loesungen einmal fuer alle Familien:
- rostwolken():  grosse weiche braun-orange Wolken + kleine Hoefe an Kanten (Domschacht v3 FREI) statt Aufkleber-Kleckse/Sprenkel.
- laeufer():     Rostwolke am Ausgangspunkt + 1-2 weiche, ungleich breite Fahnen (Kuehlraumtuer v4 FREI) statt Filzstift-Strichen/Naegeln.
- moos_saum():   dunkel oliv, ungleich hoch, mit Luecken, Wetterseite staerker (Dachluke v3 FREI) statt gleich hohem Band.
- fleckengruppen(): unscharfe braun-graue Gruppen (Hof + Tupfer) statt runder Kuhflecken (Kuehlraumtuer v2).
- aufleger_mat(): RGBA-Bild -> glbbau.Mat (alpha, noatlas).
Alle Funktionen malen auf ein PIL-RGBA-Bild (Koordinaten in Pixeln) und geben es zurueck. Weichzeichnen auf Viertelgroesse (schnell).
Werkzeug: python spuren_bb2.py --verwaist <repo>  listet/entfernt bb2/tex-Dateien, die keine GLB mehr nutzt (nach Iterationen)."""
import io, math, os, sys, json, struct, glob
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


def _blur_viertel(lay, r):
    W, H = lay.size; k = lay.resize((max(1, W // 4), max(1, H // 4)), Image.BILINEAR).filter(ImageFilter.GaussianBlur(max(0.5, r / 4)))
    return k.resize((W, H), Image.BICUBIC)


def rostwolken(im, rng, orte, st=0, farbe=(132, 72, 38)):
    """orte: [(u, v, radius_anteil)] in 0..1. st 0..2 = Zustand (groesser/dunkler)."""
    W, H = im.size
    for (u0, v0, r0) in orte:
        lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay); r = r0 * (1 + 0.3 * st) * min(W, H)
        for _ in range(14):
            cx, cy = u0 * W + rng.normal(0, r * 0.45), v0 * H + rng.normal(0, r * 0.45); rr = r * rng.uniform(0.3, 0.7)
            d.ellipse((cx - rr * rng.uniform(0.8, 1.4), cy - rr * rng.uniform(0.6, 1.1), cx + rr * rng.uniform(0.8, 1.4), cy + rr * rng.uniform(0.6, 1.1)),
                      fill=(farbe[0] - 14 * st, farbe[1] - 8 * st, farbe[2], int(rng.uniform(65, 110) + 20 * st)))
        im = Image.alpha_composite(im, _blur_viertel(lay, r * 0.28))
    return im


def kantenhoefe(im, rng, n, r_px=(4, 14), farbe=(110, 62, 34)):
    W, H = im.size; lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range(n):
        t = rng.random(); s = rng.integers(4); r = rng.uniform(*r_px)
        x, y = [(t * W, 0.02 * H), (t * W, 0.98 * H), (0.02 * W, t * H), (0.98 * W, t * H)][s]
        d.ellipse((x - r, y - r, x + r, y + r), fill=farbe + (int(rng.uniform(90, 150)),))
    return Image.alpha_composite(im, _blur_viertel(lay, 5))


def laeufer(im, rng, x, y, laenge, breite=(14, 24), farbe=(112, 76, 46), deckung=120, wolke=True):
    """Rostlaeufer ab (x, y) nach unten (Pixel): Wolke am Ursprung, weiche ungleiche Fahne, kein Kopf, keine Spitze."""
    W, H = im.size; lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    if wolke:
        for _ in range(6):
            cx, cy = x + rng.normal(0, 22), y + rng.normal(0, 8); rr = rng.uniform(10, 22)
            d.ellipse((cx - rr * 1.4, cy - rr * 0.7, cx + rr * 1.4, cy + rr * 0.7), fill=farbe + (int(rng.uniform(0.7, 1.0) * deckung),))
    for _ in range(int(rng.integers(1, 3))):
        x0 = x + rng.normal(0, 15); L = laenge * rng.uniform(0.6, 1.2); b0 = rng.uniform(*breite); dx = rng.normal(0, 6)
        for k in range(16):
            f0, f1 = k / 16, (k + 1) / 16
            w0 = b0 * (0.75 + 0.5 * rng.random()) * (1 - 0.5 * f0); w1 = b0 * (0.75 + 0.5 * rng.random()) * (1 - 0.5 * f1)
            d.polygon([(x0 + dx * f0 - w0 / 2, y + L * f0), (x0 + dx * f0 + w0 / 2, y + L * f0), (x0 + dx * f1 + w1 / 2, y + L * f1), (x0 + dx * f1 - w1 / 2, y + L * f1)],
                      fill=farbe + (int(deckung * (1 - f0) ** 1.1),))
    return Image.alpha_composite(im, _blur_viertel(lay, 5))


def moos_saum(im, rng, st=1, wetter=1.0, farbe=((46, 60), (62, 80), (26, 36))):
    """Moos/Algen am Fuss (unten im Bild): ungleich hoch, Luecken, Faeden in Fugen. wetter 0,4 (geschuetzt) .. 1,4 (Wetterseite)."""
    W, H = im.size; lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    hoch = np.convolve(rng.random(W + 64), np.ones(64) / 64, "valid")[:W]
    for _ in range(int(300 * st * wetter * W / 512)):
        x = rng.uniform(0, W - 1)
        if hoch[int(x)] < 0.35: continue
        h = (0.08 + 0.4 * hoch[int(x)] ** 2 * wetter) * H; y = H - rng.uniform(0, 1) ** 1.6 * h; r = rng.uniform(3, 9)
        d.ellipse((x - r * 1.4, y - r, x + r * 1.4, y + r), fill=tuple(int(rng.uniform(*c)) for c in farbe) + (int(rng.uniform(120, 200)),))
    for _ in range(int(14 * st * wetter)):
        y = H * rng.uniform(0.55, 0.95); x = rng.uniform(0, W); L = rng.uniform(10, 40)
        d.line((x, y, x + L, y + rng.normal(0, 1)), fill=(46, 56, 30, 110), width=2)
    return Image.alpha_composite(im, lay.filter(ImageFilter.GaussianBlur(4.0)))


def fleckengruppen(im, rng, n, r_px=(3, 9), q=4):
    """Schmutz-/Schimmelgruppen: blasser Hof + viele kleine unregelmaessige Tupfer, braun-grau, leicht unscharf."""
    W, H = im.size; lay = Image.new("RGBA", (W // q, H // q), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range(n):
        x, y = rng.uniform(0, W // q), rng.uniform(0, H // q); r = rng.uniform(*r_px)
        d.ellipse((x - r * 1.3, y - r, x + r * 1.3, y + r), fill=(120, 108, 84, int(rng.uniform(25, 45))))
        for _k in range(int(rng.integers(6, 16))):
            cx, cy = x + rng.normal(0, r * 0.6), y + rng.normal(0, r * 0.6); rr = rng.uniform(0.6, 2.2)
            d.polygon([(cx + math.cos(t) * rr * rng.uniform(0.5, 1.5), cy + math.sin(t) * rr * rng.uniform(0.5, 1.5)) for t in np.linspace(0, 6.28, 7, endpoint=False)],
                      fill=(int(rng.uniform(90, 120)), int(rng.uniform(80, 98)), int(rng.uniform(60, 76)), int(rng.uniform(80, 150))))
    return Image.alpha_composite(im, lay.filter(ImageFilter.GaussianBlur(0.9)).resize((W, H), Image.BICUBIC))


def aufleger_mat(name, im, orm=(255, 235, 0)):
    from glbbau import Mat
    b = io.BytesIO(); im.save(b, "PNG")
    b0 = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(b0, "PNG")
    b1 = io.BytesIO(); Image.new("RGB", (8, 8), orm).save(b1, "PNG")
    g = Mat(name, "x", custom=(b.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0, alpha=1.0); g.noatlas = True
    return g


def verwaiste_texturen(repo, loeschen=False):
    """bb2/tex-Dateien, die keine GLB in bb2/*/ mehr referenziert (Zwischenstaende aus Iterationen)."""
    used = set()
    for f in glob.glob(os.path.join(repo, "game/assets/neue_bloecke/bb2/*/*.glb")):
        b = open(f, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n])
        used |= {os.path.basename(i["uri"]) for i in j.get("images", []) if "uri" in i}
    alle = glob.glob(os.path.join(repo, "game/assets/neue_bloecke/bb2/tex/*"))
    weg = [p for p in alle if os.path.basename(p) not in used]
    if loeschen:
        for p in weg: os.remove(p)
    return weg, len(alle)


if __name__ == "__main__":
    if len(sys.argv) > 2 and sys.argv[1] == "--verwaist":
        weg, n = verwaiste_texturen(sys.argv[2], loeschen="--loeschen" in sys.argv)
        print("%d von %d Texturdateien verwaist%s" % (len(weg), n, " (geloescht)" if "--loeschen" in sys.argv else ""))
        for p in weg[:20]: print(" ", os.path.basename(p))
