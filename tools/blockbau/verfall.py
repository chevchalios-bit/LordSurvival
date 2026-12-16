"""Gemeinsame Verfalls-Bibliothek fuer alle Block-Bauer (Thread "Block-Bau schneller machen", 16.12.; Master v19 Kap. 04d, S21).
Ein Befund (z. B. "Rost zu fleckig") wird hier EINMAL behoben und gilt fuer BB1, BB2 und BB3.

Inhalt:
- ZUSTAENDE / STUFE: Zustaende und Staerken. Die Werte stammen aus BB3 p30_zustaende.py (nach dem BB1-Spielbefund 16.12.),
  p30 kann sie von hier lesen (reines Python, laeuft auch in Blender).
- LORD_STUFE: Lords Verfallsstufen (15.12. 21:09) leicht/mittel/stark = verwittert/beschaedigt/zerstoert.
- lack(), metall(), holz(): Scan-Materialien (Poly Haven CC0 ueber phmat) mit einheitlichem Rost/Schmutz je Zustand.
  Lehren eingebaut: Lack-Albedo flach (Variation ca. +-1,2 %, BB3), Rost fein gekachelt + dunkelbraun (BB2/BB1), Alu/Holz rosten nicht.
- delle(): Tritt-/Stossdelle mit Knickfalte und aufgebogener Ecke (aus BB2 p32), abgestuft nach Zustand.
- neigung(): Schiefstellung nach Zustand (zerstoert bleibt in der Zelle, Lord 16.12. 14:07; kein Umkippen).
- in_zelle(): Verschiebung, die Punkte in die Zelle zurueckholt (Raster-Regel BB1 16.12.: Ueberstand <= 0,02 m)."""
import math
import numpy as np

ZUSTAENDE = ("heil", "verwittert", "beschaedigt", "zerstoert")
LORD_STUFE = {"heil": None, "verwittert": "leicht", "beschaedigt": "mittel", "zerstoert": "stark"}
# Rostanteil, Schmutz, Delle (m), Neigung (Grad) - gleiche Zahlen wie BB3 p30 STUFE (ohne "umgekippt", Lord 14:07)
STUFE = {
    "heil": (0.0, 0.0, 0.0, 0.0),
    "verwittert": (0.30, 0.40, 0.0, 0.0),
    "beschaedigt": (0.56, 0.60, 0.012, 2.5),
    "zerstoert": (0.74, 0.85, 0.030, 6.0),
}
# Rostgewicht auf dem Scan-Material (phmat): BB2-Werte nach Spieltest (feiner Rost statt Tarnflecken)
ROST_GEWICHT = {"heil": 0.0, "verwittert": 0.20, "beschaedigt": 0.38, "zerstoert": 0.50}
ROST_SCAN = "rusty_metal_02"
ROST_FEIN, ROST_TON = 4, 0.62          # 4x gekachelt = feine Ansaetze, Ton 0,62 = dunkelbraun (BB1-Befund 16.12.)


def stufe(zust):
    """(rost, schmutz, delle_m, neigung_grad) fuer einen Zustand."""
    return STUFE.get(zust, STUFE["heil"])


def alt(zust):
    return zust != "heil"


def lack(pid, kachel_m, name, tint, zust, n=1024, rostet=True, rough_add=0.15, **kw):
    """Lackiertes Blech/Stahl (Pulverlack = Dielektrikum, metal 0). tint = RGB (sRGB, z. B. RAL).
    heil: ruhiger, flacher Lack; verwittert..zerstoert: feiner Rost aus dem Scan + mehr Rauheit, leicht dunkler."""
    import phmat as PH
    r, s, _, _ = stufe(zust)
    return PH.mat(pid, kachel_m, name="%s%s" % (name, "_" + zust if alt(zust) else ""), tint=tint, n=n, metal=0.0,
                  ruhig=0.55 if not alt(zust) else 0.15, flach=0.9 if not alt(zust) else 0.6,          # Lack-Albedo heil ca. +-1,2 % (BB3-Lehre: sonst fleckig)
                  rough_add=rough_add + 0.12 * s, dunkel=1.0 - 0.12 * s,
                  rost_von=ROST_SCAN if (rostet and alt(zust)) else None, rost=ROST_GEWICHT[zust] if rostet else 0.0,
                  rost_fein=ROST_FEIN, rost_ton=ROST_TON, **kw)


def metall(pid, kachel_m, name, zust, n=1024, rostet=True, tint=None, **kw):
    """Blankes Metall (verzinkt, Edelstahl, Alu: rostet=False -> nur Schmutz/Rauheit)."""
    import phmat as PH
    r, s, _, _ = stufe(zust)
    return PH.mat(pid, kachel_m, name="%s%s" % (name, "_" + zust if alt(zust) else ""), tint=tint, n=n, metal=1.0,
                  ruhig=0.3 if not alt(zust) else 0.0, rough_add=0.1 * s, dunkel=1.0 - 0.1 * s,
                  rost_von=ROST_SCAN if (rostet and alt(zust)) else None, rost=ROST_GEWICHT[zust] if rostet else 0.0,
                  rost_fein=ROST_FEIN, rost_ton=ROST_TON, **kw)


def holz(pid, kachel_m, name, zust, n=1024, tint=None, **kw):
    """Holz (rostet nie): verwittert = grauer, rauer, dunkler (Vergrauung statt Rost)."""
    import phmat as PH
    r, s, _, _ = stufe(zust)
    return PH.mat(pid, kachel_m, name="%s%s" % (name, "_" + zust if alt(zust) else ""), tint=tint, n=n, metal=0.0,
                  grau=0.45 * s, rough_add=0.1 + 0.1 * s, dunkel=1.0 - 0.15 * s, **kw)


def delle(rng, zust, breite, hoehe, y0=0.0, ecke=True):
    """Verschiebung d(x, y) senkrecht zur Flaeche (m) fuer eine Platte breite x hoehe (lokal x 0..breite, y y0..y0+hoehe).
    heil/verwittert: 0. beschaedigt/zerstoert: spitze Stossdelle + Knickfalte (+ aufgebogene Ecke unten an der Schlossseite)."""
    _, _, tief, _ = stufe(zust)
    if tief <= 0: return lambda x, y: 0.0
    tief = tief * 2.2                                                     # Platte: 0,012 -> 0,026 m, 0,030 -> 0,066 m (wie p32)
    cx, cy = rng.uniform(0.35, 0.65) * breite, y0 + rng.uniform(0.3, 0.6) * hoehe
    rx, ry = 0.35 * breite, 0.2 * hoehe; ka = rng.uniform(0.4, 1.1); hub = (0.05 if zust == "beschaedigt" else 0.11) if ecke else 0.0

    def d(x, y):
        r_ = math.hypot((x - cx) / rx, (y - cy) / ry)
        kegel = -tief * max(0.0, 1 - r_) ** 1.5
        lx = (x - cx) * math.cos(ka) + (y - cy) * math.sin(ka)
        knick = -0.35 * tief * math.exp(-abs(lx) / 0.025) * max(0.0, 1 - r_ / 1.6)
        auf = hub * max(0.0, 1 - math.hypot((x - breite) / (0.35 * breite), (y - y0) / (0.18 * hoehe))) ** 2
        return kegel + knick + auf
    return d


def neigung(rng, zust):
    """Schiefstellung (rad) nach Zustand, zufaellig in der Richtung, Betrag 50-100 % der Stufe."""
    g = stufe(zust)[3]
    return math.radians(g * rng.uniform(0.5, 1.0)) * (1 if rng.random() < 0.5 else -1)


def in_zelle(P, breite, tiefe=1.0, hoehe=None, rand=0.01):
    """Verschiebung (dx, dy, dz), die die Punkte P (n x 3) in die Zelle x +-breite/2, z +-tiefe/2, y >= 0 holt (Rand innen)."""
    P = np.asarray(P, float); hx, hz = breite / 2 - rand, tiefe / 2 - rand
    dx = min(0.0, hx - P[:, 0].max()) + max(0.0, -hx - P[:, 0].min())
    dz = min(0.0, hz - P[:, 2].max()) + max(0.0, -hz - P[:, 2].min())
    dy = -P[:, 1].min() + 0.002
    if hoehe is not None: dy = min(dy, hoehe - rand - P[:, 1].max())
    return dx, dy, dz
