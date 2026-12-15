#!/usr/bin/env python3
"""P17 Theken-Varianten (Lord 15.12.): andere Tueren und Schubladen, Eckformen. Je Stil (6) x Front x Form x Zustand.
Fronten: schub2/3/4, tuer1, tuer2, schiebe, offen, misch (Schubladen + Tuer). Formen: gerade, ende, ecke_innen (konkav), ecke_aussen (konvex, Stirnfront).
Zustaende: heil, verwittert (andere Foto-/Laminattexturen + Overlay), beschaedigt (Schublade herausgezogen / Tuer fehlt bzw. haengt), nur gerade.
Keine Aufsteller/Kleindetails auf der Platte. Aufruf: python p17_theken_varianten.py [ausgabeordner]"""
import sys, os
import numpy as np
import p16_theken as P
import p7_familien as p7
import p2_ausstattung as p2
from glbbau import Mesh

OUT = next((a for a in sys.argv[1:] if os.sep in a or "/" in a), r"I:\LordSurvival\_neue_bloecke\welle33_theken_varianten\glb")
p7.OUT = OUT; os.makedirs(OUT, exist_ok=True)
T0 = 0.7
FRONTEN = ["schub2", "schub3", "schub4", "tuer1", "tuer2", "schiebe", "offen", "misch"]
FORMEN = ["gerade", "ende", "ecke_innen", "ecke_aussen"]
CH = p7.CHROM
SW = P.SCHWARZ


def _details(name, m, lo, hi, h):
    """Nur Abtropfblech / Glasablage; Tuer-/Schubladendetails liefert die Front selbst."""
    sty = next((k for k in p7.STILE if k in name), None)
    if sty is None: return
    if sty in ("metzger_vitrine", "baeckerei_glas") and "ecke" not in name:
        m.box(P.SCHR, -0.42, 0.42, h + 0.001, h + 0.012, 0.15, 0.55, ch=0.003, col=False)
        for z in np.arange(0.18, 0.54, 0.05): m.box(P.SCHR, -0.4, 0.4, h + 0.012, h + 0.017, z, z + 0.012, ch=0.001, col=False)
P._details = _details


def front(m, s, rahmen, kind, u0, u1, h, dmg=False):
    """Front in lokalen Koordinaten: Ebene z = T0, Breite u0..u1 (x), y von 0.2 bis h-0.12. Dunkler Unterbau erzeugt echte Fugen."""
    y0, y1 = 0.2, h - 0.12
    w = u1 - u0
    if kind in ("tuer2", "schiebe") and w < 0.45: kind = "tuer1"
    if kind == "offen" and w < 0.45: kind = "tuer1"
    gap = 0.012
    korp = s["korpus"]
    m.box(SW, u0, u1, y0, y1, T0, T0 + 0.006, ch=0.0, col=False)

    def griff_h(cx, cy, ww):
        ww = min(ww, 0.16)
        m.tube(CH, (cx - ww / 2, cy, T0 + 0.03), (cx + ww / 2, cy, T0 + 0.03), 0.009, segs=8, col=False)
        for gx in (cx - ww / 2, cx + ww / 2): m.tube(CH, (gx, cy, T0 + 0.018), (gx, cy, T0 + 0.03), 0.007, segs=6, col=False)

    def griff_v(cx, cy, hh):
        hh = min(hh, 0.22)
        m.tube(CH, (cx, cy - hh / 2, T0 + 0.03), (cx, cy + hh / 2, T0 + 0.03), 0.009, segs=8, col=False)
        for gy in (cy - hh / 2, cy + hh / 2): m.tube(CH, (cx, gy, T0 + 0.018), (cx, gy, T0 + 0.03), 0.007, segs=6, col=False)

    def plate(a0, a1, b0, b1, z=0.0, rahm=True):
        m.box(korp, a0, a1, b0, b1, T0 + 0.006 + z, T0 + 0.024 + z, ch=0.003, col=False)
        if rahm:   # umlaufende schmale Rahmenleiste (Alu/Edelstahl) an der Oberkante der Front
            m.box(rahmen, a0, a1, b1 - 0.012, b1, T0 + 0.024 + z, T0 + 0.027 + z, ch=0.001, col=False)

    def schub(a0, a1, b0, b1, idx):
        """Schublade; beschaedigt: Nr. 1 herausgezogen und schief, Nr. 0 fehlt (dunkles Loch)."""
        if dmg and idx == 0:
            m.box(SW, a0, a1, b0, b1, T0 + 0.006, T0 + 0.012, ch=0.0, col=False); return
        mk = m.mark()
        plate(a0, a1, b0, b1); griff_h((a0 + a1) / 2, (b0 + b1) / 2, a1 - a0 - 0.2)
        if dmg and idx == 1:
            m.box(P.SCHR, a0 + 0.02, a0 + 0.04, b0 + 0.02, b0 + 0.1, T0 - 0.12, T0 + 0.005, ch=0.001, col=False)   # Schiene
            m.xform(mk, p2.rot_x(0.12), (0, b0 * -0.12, 0.16))

    def tuer(a0, a1, b0, b1, hinge, idx, vgriff=True):
        """Drehtuer; beschaedigt: Nr. 0 fehlt (Innenraum dunkel), Nr. 1 haengt schief am Scharnier."""
        if dmg and idx == 0:
            m.box(SW, a0, a1, b0, b1, T0 + 0.006, T0 + 0.012, ch=0.0, col=False); return
        sc = -1 if hinge == "l" else 1
        mk = m.mark()
        hx = a0 if hinge == "l" else a1
        m.box(korp, min(a0, a1) - hx, max(a0, a1) - hx, b0, b1, 0.0, 0.018, ch=0.003, col=False)
        gx = (a1 + a0) / 2 - hx + (0.0)
        sgn = 1 if hinge == "l" else -1
        # Griffseite gegenueber dem Scharnier
        cx = (a1 - hx - 0.05) if hinge == "l" else (a0 - hx + 0.05)
        m.tube(CH, (cx, (b0 + b1) / 2 - 0.1, 0.03), (cx, (b0 + b1) / 2 + 0.1, 0.03), 0.009, segs=8, col=False)
        for gy in ((b0 + b1) / 2 - 0.1, (b0 + b1) / 2 + 0.1): m.tube(CH, (cx, gy, 0.018), (cx, gy, 0.03), 0.007, segs=6, col=False)
        for yy in (b0 + 0.06, b1 - 0.06):   # Scharniere
            m.tube(P.SCHR, (0.0, yy - 0.03, 0.02), (0.0, yy + 0.03, 0.02), 0.008, segs=8, col=False)
        ang = (-0.55 if hinge == "l" else 0.55) if (dmg and idx == 1) else 0.0
        m.xform(mk, p2.rot_y(ang), (hx, 0.0, T0 + 0.006))

    if kind in ("schub2", "schub3", "schub4"):
        n = int(kind[-1]); hh = (y1 - y0 - gap * (n + 1)) / n
        for i in range(n):
            b0 = y0 + gap + i * (hh + gap); schub(u0 + gap, u1 - gap, b0, b0 + hh, i)
    elif kind == "tuer1":
        tuer(u0 + gap, u1 - gap, y0 + gap, y1 - gap, "r", 1 if dmg else 1)
        if dmg: pass
    elif kind == "tuer2":
        mid = (u0 + u1) / 2
        tuer(u0 + gap, mid - gap / 2, y0 + gap, y1 - gap, "l", 0); tuer(mid + gap / 2, u1 - gap, y0 + gap, y1 - gap, "r", 1)
    elif kind == "misch":   # oben Schublade, darunter zwei Tueren
        sh = 0.2; schub(u0 + gap, u1 - gap, y1 - gap - sh, y1 - gap, 1 if dmg else 0)
        mid = (u0 + u1) / 2
        if w >= 0.45:
            tuer(u0 + gap, mid - gap / 2, y0 + gap, y1 - sh - 2 * gap, "l", 2); tuer(mid + gap / 2, u1 - gap, y0 + gap, y1 - sh - 2 * gap, "r", 1 if dmg else 2)
        else:
            tuer(u0 + gap, u1 - gap, y0 + gap, y1 - sh - 2 * gap, "r", 2)
    elif kind == "schiebe":   # zwei Schiebetueren in Laufschienen, hintere/vordere Ebene versetzt
        mid = (u0 + u1) / 2
        m.box(P.SCHR, u0, u1, y1 - 0.025, y1, T0 + 0.006, T0 + 0.05, ch=0.002, col=False)      # obere Laufschiene
        m.box(P.SCHR, u0, u1, y0, y0 + 0.025, T0 + 0.006, T0 + 0.05, ch=0.002, col=False)      # untere
        if dmg:    # linke Schiebetuer fehlt
            m.box(SW, u0 + gap, mid + 0.02, y0 + 0.03, y1 - 0.03, T0 + 0.006, T0 + 0.012, ch=0.0, col=False)
        else:
            m.box(korp, u0 + gap, mid + 0.02, y0 + 0.03, y1 - 0.03, T0 + 0.006, T0 + 0.024, ch=0.003, col=False)
            m.box(P.SCHR, mid - 0.03, mid + 0.02, y0 + 0.2, y0 + 0.4, T0 + 0.024, T0 + 0.03, ch=0.001, col=False)   # Griffmulde
        m.box(korp, mid - 0.02, u1 - gap, y0 + 0.03, y1 - 0.03, T0 + 0.026, T0 + 0.044, ch=0.003, col=False)
        m.box(P.SCHR, mid - 0.0, mid + 0.04, y0 + 0.2, y0 + 0.4, T0 + 0.044, T0 + 0.05, ch=0.001, col=False)
    elif kind == "offen":   # offene Faecher: Rahmen, dunkler Rueckwand, Fachboeden
        m.box(SW, u0 + 0.02, u1 - 0.02, y0 + 0.02, y1 - 0.02, T0 + 0.006, T0 + 0.012, ch=0.0, col=False)
        for fx in (u0, u1 - 0.03): m.box(rahmen, fx, fx + 0.03, y0, y1, T0 + 0.006, T0 + 0.07, ch=0.002, col=False)
        m.box(rahmen, u0, u1, y1 - 0.03, y1, T0 + 0.006, T0 + 0.07, ch=0.002, col=False)
        m.box(rahmen, u0, u1, y0, y0 + 0.03, T0 + 0.006, T0 + 0.07, ch=0.002, col=False)
        mid_y = (y0 + y1) / 2
        m.box(korp, u0 + 0.03, u1 - 0.03, mid_y - 0.012, mid_y + 0.012, T0 + 0.006, T0 + 0.065, ch=0.002, col=False)
        if dmg:   # Fachboden abgebrochen und schief
            mk = m.mark(); m.box(korp, -0.2, 0.2, 0.0, 0.024, 0.0, 0.06, ch=0.002, col=False); m.xform(mk, p2.rot_z(0.28), ((u0 + u1) / 2, y0 + 0.12, T0 + 0.01))


def theke_v(name, stil, form, fr, dmg=False):
    s = p7.STILE[stil]; h = s["hoehe"]; m = Mesh(); rahmen = p7.HOLZ if s["korpus"] is not p7.HOLZ else p7.PUTZ_G
    gl = p7.GLAS_PANZER if s["aufsatz"] == "panzer" else p7.GLAS

    def korpus(x0, x1, z1=T0):
        m.box(s["korpus"], x0, x1, 0.1, h - 0.05, 0.0, z1, ch=0.008)
        m.box(p7.DICHT, x0 + 0.01, x1 - 0.01, 0.0, 0.1, 0.0, z1 - 0.06, ch=0.002)
        m.box(rahmen, x0, x1, 0.1, 0.13, z1 - 0.005, z1 + 0.02, ch=0.004, col=False)      # Sockelleiste
        m.box(s["platte"], x0 - 0.01, x1 + 0.01, h - 0.05, h, -0.01, z1 + 0.06, ch=0.012)
        m.box(CH, x0 - 0.011, x1 + 0.011, h - 0.045, h - 0.03, z1 + 0.058, z1 + 0.062, ch=0.001, col=False)

    def aufsatz(x0, x1):
        a = s["aufsatz"]
        if a == "keiner": return
        top = {"glas": h + 0.42, "glas_niedrig": h + 0.3, "panzer": h + 0.55}[a]
        m.box(gl, x0 + 0.02, x1 - 0.02, h + 0.1, top, T0 - 0.05, T0 - 0.035, ch=0.0, col=(a == "panzer"))
        for x in (x0 + 0.02, x1 - 0.04): m.box(CH, x, x + 0.02, h, top + 0.02, T0 - 0.06, T0 - 0.02, ch=0.003, col=False)
        m.box(CH, x0 + 0.02, x1 - 0.02, top, top + 0.02, T0 - 0.06, T0 - 0.02, ch=0.003, col=False)

    def pfosten(x):
        m.box(rahmen, x - 0.022, x + 0.022, 0.1, h - 0.05, T0 - 0.005, T0 + 0.02, ch=0.003, col=False)

    if form == "gerade":
        korpus(-0.5, 0.5); pfosten(-0.5 + 0.022); pfosten(0.5 - 0.022); aufsatz(-0.5, 0.5)
        mk = m.mark(); front(m, s, rahmen, fr, -0.45, 0.45, h, dmg)
    elif form == "ende":
        korpus(-0.5, 0.5); m.box(s["korpus"], 0.5, 0.54, 0.0, h, 0.0, T0 + 0.04, ch=0.004)
        pfosten(-0.5 + 0.022); pfosten(0.5 - 0.022); aufsatz(-0.5, 0.5)
        front(m, s, rahmen, fr, -0.45, 0.45, h, dmg)
    elif form == "ecke_innen":   # konkav: Hauptzeile + Schenkel nach +z am linken Rand, Fronten auf beiden Flaechen
        korpus(-0.5, 0.5)
        m.box(s["korpus"], -0.5, -0.5 + T0, 0.1, h - 0.05, T0, 1.0, ch=0.008)
        m.box(p7.DICHT, -0.49, -0.5 + T0 - 0.01, 0.0, 0.1, T0, 0.94, ch=0.002)
        m.box(s["platte"], -0.51, -0.5 + T0 + 0.06, h - 0.05, h, T0, 1.0, ch=0.006)
        m.box(CH, -0.51, -0.5 + T0 + 0.06, h - 0.045, h - 0.03, T0 + 0.058, 1.0 - 0.002, ch=0.001, col=False)
        pfosten(0.5 - 0.022); aufsatz(-0.5 + T0, 0.5)
        front(m, s, rahmen, fr, -0.5 + T0 + 0.04, 0.45, h, dmg)
        mk = m.mark(); front(m, s, rahmen, fr, -0.13, 0.13, h, False)   # Schenkelfront: lokal gebaut, dann auf die +x-Flaeche des Schenkels gedreht
        m.xform(mk, p2.rot_y(np.pi / 2), (-0.5, 0.0, 0.85))
    elif form == "ecke_aussen":   # konvex: Stirnflaeche (x = +0.5) bekommt ebenfalls eine Front
        korpus(-0.5, 0.5); m.box(s["platte"], 0.5, 0.54, h - 0.05, h, -0.01, T0 + 0.06, ch=0.006)
        pfosten(-0.5 + 0.022); aufsatz(-0.5, 0.5)
        front(m, s, rahmen, fr, -0.45, 0.45 - 0.0, h, dmg)
        mk = m.mark(); front(m, s, rahmen, fr, -0.3, 0.3, h, False)
        m.xform(mk, p2.rot_y(np.pi / 2), (0.5 - T0, 0.0, T0 / 2))
    p7.fertig(name, m)


def bauen(zust, suf):
    p7.STILE.clear(); p7.STILE.update(P.stile(zust)); sat = P.satz(zust)
    for stil in p7.STILE:
        p7.HOLZ = p7.PUTZ_G = sat[P.RAHMEN[stil]]
        for fr in FRONTEN:
            for form in FORMEN:
                if fr == "tuer2" and form in ("gerade", "ende"): continue   # bestehen als P16-Standard
                theke_v(f"ls_block_theke_{stil}_{form}_1x1_{fr}{suf}", stil, form, fr)
            if fr != "tuer2": theke_v(f"ls_block_theke_{stil}_gerade_1x1_{fr}_beschaedigt{suf}", stil, "gerade", fr, True)


if __name__ == "__main__":
    bauen("heil", ""); bauen("verwittert", "_verwittert")
    print(len(p7.log), "Bloecke")
