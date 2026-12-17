"""P30 Rolltore als eigene Bloecke im Blockraster (Block-Bauer 2, 16.12.; Master v19 Kap. 04d, S23 Werkstatt/Tankstelle).
Der Torblock IST die Oeffnung (w x h ganze Bloecke, Lord 16.12. 08:23): Fuehrungsschienen sitzen an den Laibungen (Stirnseiten der
Nachbar-Wandbloecke), Wickelwelle mit Blende im oberen Teil des Blocks, kein Mauerwerk im Block. Sturz = Block von Block-Bauer 1.
Alles aus Poly-Haven-CC0-Scans (quellen_cloud/polyhaven_tore_16-12), Lamellen als echte Profil-Geometrie, die genau auf den
Lamellen des Scans sitzen (Phase aus der Hoehenkarte).

Knoten (Vertrag Spiel-Thread, claude/animierte-tueren): Wurzel <id> mit Kollision "<id>-col" (Schienen, Kasten), bewegter Panzer
"blatt" mit "blatt-col"; Clips open/close, Ruhelage = zu. Oeffnen = Panzer wickelt sich in den Kasten (Skalierung in y um die
Wickelkante). Zustand _zerstoert: Panzer ausgerissen, fest, ohne Clip.
IDs: ls_block_rolltor_<variante>_<w>x<h>_<lage>[_<zustand>]; Lagen mitte/vorn/hinten, Zustaende heil (ohne Suffix), _verwittert, _beschaedigt, _zerstoert.
Aufruf: python p30_rolltor.py <ausgabeordner> [varianten] [groessen] [lagen] [zustaende]   (Listen mit Komma, leer = alle)"""
import os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")          # animierte Bloecke behalten -col (Spiel-Thread), Lader blendet -col-Netze aus
import glbbau
from glbbau import Mesh, write_glb, Mat
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p30"
def _arg(i, alle):
    return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

GROESSEN = [(3, 3), (4, 3), (5, 3), (5, 4), (6, 4), (7, 4)]
LAGEN = {"mitte": (0.0, -1), "vorn": (0.447, -1), "hinten": (-0.452, +1)}   # (Panzerebene z, Seite der Wickelwelle)
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]

# Varianten: Scan des Panzers, Kachel (m), Lamellen je Kachel, Farbe heil, Profil (Woelbung m, Dicke m), Fensterreihen
VARIANTEN = {
    "stahl":     dict(scan="painted_metal_shutter", kachel=2.0, n=31, tint=None, alt="rusty_metal_shutter", alt_kachel=1.9, alt_n=30, bauch=0.009, dicke=0.0012, fenster=0),
    "alu":       dict(scan="painted_metal_shutter", kachel=2.0, n=31, tint=(228, 228, 222), alt="painted_metal_shutter", alt_kachel=2.0, alt_n=31, bauch=0.006, dicke=0.019, fenster=2),
    "industrie": dict(scan="painted_metal_shutter", kachel=2.0, n=31, tint=(52, 86, 128), alt="rusted_shutter", alt_kachel=1.8, alt_n=23, bauch=0.011, dicke=0.0015, fenster=0),
    "dunkel":    dict(scan="worn_shutter", kachel=1.37, n=29, tint=None, alt="worn_shutter", alt_kachel=1.37, alt_n=29, bauch=0.007, dicke=0.0012, fenster=1),
}

KASTEN_H = 0.40          # Hoehe Wickelraum oben im Block
KASTEN_T = 0.40          # Tiefe Wickelraum hinter dem Panzer
SCHIENE_B, SCHIENE_T = 0.075, 0.090


def mats(v, zust):
    V = VARIANTEN[v]; verw = zust != "heil"
    if not verw:
        panzer = PH.mat(V["scan"], V["kachel"], name="ls_rolltor_panzer_%s" % v, tint=V["tint"], ruhig=0.25)
        n, kachel, scan = V["n"], V["kachel"], V["scan"]
    else:
        tint = V["tint"] if V["alt"] == V["scan"] else None
        panzer = PH.mat(V["alt"], V["alt_kachel"], name="ls_rolltor_panzer_%s_alt" % v, tint=(tint if v != "alu" else (198, 196, 186)), dunkel=0.9 if zust == "verwittert" else 0.82,
                        rost_von="rusty_metal_02" if V["alt"] in ("painted_metal_shutter", "worn_shutter") and v != "alu" else None,     # Alu rostet nicht: nur Schmutz/Abdunklung
                        rost=0.35 if zust == "verwittert" else 0.6, rough_add=0.05)
        n, kachel, scan = V["alt_n"], V["alt_kachel"], V["alt"]
    schiene = PH.mat("rusty_metal_sheet", 2.0, name="ls_rolltor_schiene" + ("" if not verw else "_alt"), n=512, ruhig=0.75 if not verw else 0.0, dunkel=1.0 if not verw else 0.85)
    blende_tint = V["tint"] or (150, 154, 156)
    blende = PH.mat("blue_metal_plate", 2.5, name="ls_rolltor_blende_%s%s" % (v, "_alt" if verw else ""), n=512, tint=blende_tint, ruhig=0.4 if not verw else 0.0,
                    rost_von="rusty_metal_02" if verw else None, rost=0.25 if zust == "verwittert" else 0.5)
    konsole = PH.mat("metal_plate_02", 2.0, name="ls_rolltor_konsole", n=256, ruhig=0.3, dunkel=0.8)
    motor = PH.mat("blue_metal_plate", 2.5, name="ls_rolltor_motor", n=256, tint=(70, 78, 86), ruhig=0.6)
    rueck = PH.mat("rusty_metal_sheet", 2.0, name="ls_rolltor_panzer_rueck" + ("_alt" if verw else ""), ruhig=0.85 if not verw else 0.2, dunkel=0.92 if not verw else 0.8, n=512, grau=0.85 if not verw else 0.3)
    if not verw:
        unten = [PH.mat(V["scan"], V["kachel"], name="ls_rolltor_panzer_%s_u%d" % (v, k), tint=V["tint"], ruhig=0.25, dunkel=d_, rost_von="rusty_metal_02", rost=r_, n=512, rost_fein=3, rost_ton=0.62)
                 for k, (d_, r_) in enumerate(((0.80, 0.10), (0.88, 0.05)))]
    else:
        unten = [PH.mat(V["alt"], V["alt_kachel"], name="ls_rolltor_panzer_%s_alt_u%d" % (v, k), tint=(tint if v != "alu" else (198, 196, 186)), dunkel=d_ * (0.9 if zust == "verwittert" else 0.82), rost_von=None if v == "alu" else "rusty_metal_02", rost=r_, rough_add=0.08, n=512, rost_fein=3, rost_ton=0.6)
                 for k, (d_, r_) in enumerate(((0.62, 0.45), (0.72, 0.32), (0.82, 0.2)))]   # Spritzwasserzone: dunkler Schmutz + feine Rostansaetze, nach oben auslaufend
    return dict(panzer=panzer, rueck=rueck, unten=unten, n=n, kachel=kachel, phase=PH.lamellen_phase(scan, n), schiene=schiene, blende=blende, konsole=konsole, motor=motor,
                gummi=PH.farbe("ls_gummi_schwarz", (18, 18, 18), rough=0.85), buerste=PH.farbe("ls_buerste_schwarz", (24, 24, 26), rough=0.95),
                chrom=PH.farbe("ls_beschlag_zink", (150, 152, 150), rough=0.35, metal=1.0), alu=PH.mat("painted_metal_shutter", 2.0, name="ls_rolltor_endleiste", tint=(176, 178, 176), ruhig=0.8, n=256),
                glas=_glas(), kette=PH.farbe("ls_kette_stahl", (96, 96, 92), rough=0.5, metal=1.0), rot=PH.farbe("ls_haspel_rot", (150, 30, 24), rough=0.5))


def _glas():
    m = PH.farbe("ls_glas_acryl", (34, 40, 42), rough=0.12)
    m.alpha = 0.72; m.double = True              # Acryl-Sichtfenster wirken von aussen dunkel (Innenraum), nicht milchig weiss
    return m


def profil(bauch):
    """Querschnitt einer Lamelle, t 0..1 von unten nach oben -> z-Versatz (Fuge eingezogen, Bauch nach aussen)."""
    ts = [0.0, 0.09, 0.28, 0.5, 0.72, 0.91, 1.0]          # 7 Stuetzstellen (vorher 11): weiche Normalen tragen die Woelbung, -35 % Punkte (Budget 2 GB, BB1 16.12.)
    zs = []
    for t in ts:
        if t < 0.09: z = -0.004 + (t / 0.09) * 0.006
        elif t > 0.91: z = -0.004 + ((1 - t) / 0.09) * 0.006
        else: z = 0.002 + bauch * math.sin(math.pi * (t - 0.09) / 0.82)
        zs.append(z)
    return ts, zs


UOFF = 0.0                   # Haken p51: Wolkenversatz je Block (u), Lamellenphase (v) bleibt


def panzer(M, m, w, h_zu, V, delle=None, schnitt=None, fenster_reihen=0, rueck=True):
    """Lamellenpanzer in lokalen Koordinaten des Knotens 'blatt': y von -h_zu (unten) bis 0 (Wickelkante), Ebene z = 0.
    delle(x, y) -> dz; schnitt(i) -> (x0, x1) Teilbreite je Lamelle (ausgerissen)."""
    P = m["kachel"] / m["n"]; ph = m["phase"]
    x0, x1 = -w / 2 + 0.035, w / 2 - 0.035
    ts, zs = profil(V["bauch"])
    nl = int(math.ceil((h_zu - 0.07) / P))
    nx = max(4, int(w / 0.6)) if delle else 1          # BB1 17.12.: LOD0 sparen (Dellen sind weich)          # ohne Verformung reicht ein Streifen je Lamellenprofil
    xs = np.linspace(x0, x1, nx + 1)
    kachel = m["kachel"]
    fen_k = set()
    if fenster_reihen:
        k0 = int((h_zu * 0.58) / P)
        fen_k = set(range(k0, k0 + fenster_reihen))
    for i in range(nl):
        yb = -h_zu + 0.065 + i * P
        if yb >= -0.001: break
        lx0, lx1 = (x0, x1) if schnitt is None else schnitt(i)
        if lx1 - lx0 < 0.05: continue
        segs = [(lx0, lx1)]
        if i in fen_k:            # Sichtlamelle: Acrylfenster 0,30 breit im Raster 0,60
            segs = []; a = lx0; nf = int((lx1 - lx0) / 0.6)
            rand = ((lx1 - lx0) - nf * 0.6) / 2
            cur = lx0
            for f in range(nf):
                fa = lx0 + rand + f * 0.6 + 0.15; fb = fa + 0.30
                segs.append((cur, fa)); cur = fb
                # Glas + Gummirahmen
                gy0, gy1 = yb + P * 0.12, yb + P * 0.88
                M.quad(m["glas"], (fa, gy0, 0.004), (fb, gy0, 0.004), (fb, gy1, 0.004), (fa, gy1, 0.004), hint=np.array([0, 0, 1.0]))
                for (bx0, bx1, by0, by1) in ((fa - 0.01, fb + 0.01, gy0 - 0.008, gy0), (fa - 0.01, fb + 0.01, gy1, gy1 + 0.008), (fa - 0.01, fa, gy0, gy1), (fb, fb + 0.01, gy0, gy1)):
                    M.box(m["gummi"], bx0, bx1, by0, by1, -0.004, 0.009, ch=0.002, col=False)
            segs.append((cur, lx1))
        for (sa, sb) in segs:
            if sb - sa < 0.01: continue
            xx = [sa] + [x for x in xs if sa < x < sb] + [sb]
            for side, off, hint in ((1, 0.0, 1.0), (-1, -V["dicke"], -1.0)):
                if side < 0 and not rueck: continue
                mt = (m["unten"][min(i, len(m["unten"]) - 1)] if i < len(m["unten"]) else m["panzer"]) if side > 0 else m["rueck"]   # unterste Lamellen: Spritzwasser/Schmutz
                P_ = []; UV_ = []
                for tk in (range(len(ts)) if side > 0 else (0, 3, 6)):                # Rueckseite: 3 Stuetzstellen (BB1 17.12. LOD0)
                    rowp = []; rowu = []
                    for xa in xx:
                        y = yb + ts[tk] * P; z = zs[tk] + off
                        if delle: z += delle(xa, y)
                        rowp.append((xa, y, z)); rowu.append((xa / kachel + UOFF, -((i + ts[tk]) / m["n"] + ph)))
                    P_.append(rowp); UV_.append(rowu)
                M.gitter(mt, P_, UV_, hint=np.array([0, 0, hint]))
    return nl


def endleiste(M, m, w, h_zu, delle=None, kaputt=False):
    """Endleiste (Alu-Profil) mit Bodengummi, Griffe und Schloss - im Knoten 'blatt' (y negativ)."""
    y0 = -h_zu
    lift = lambda x: 0.0
    kick = (lambda x: 0.0) if not kaputt else (lambda x: 0.07 * max(0.0, 1 - abs(x + w * 0.18) / (w * 0.3)))
    n = 8; xs = np.linspace(-w / 2 + 0.02, w / 2 - 0.02, n + 1)
    for a in range(n):
        xa, xb = xs[a], xs[a + 1]; la, lb = lift(xa), lift(xb); l = (la + lb) / 2
        kz = (kick(xa) + kick(xb)) / 2
        M.box(m["alu"], xa, xb, y0 + l + 0.012, y0 + l + 0.068, -0.016 + kz, 0.018 + kz, ch=0.004, col=False)
        M.box(m["gummi"], xa, xb, y0 + l - 0.004, y0 + l + 0.016, -0.026 + kz, 0.026 + kz, ch=0.003, col=False)   # Bodengummi liegt auf (in den Boden), kein Lichtspalt
    # Griffe aussen/innen und Schliesszylinder
    for gx in (-w * 0.3, w * 0.3):
        for s in (1, -1):
            if kaputt and gx < 0 and s > 0: continue           # ein Griff abgerissen
            gy = y0 + 0.30 + (lift(gx) if kaputt else 0)
            z0 = 0.014 if s > 0 else -0.004
            M.box(m["chrom"], gx - 0.07, gx - 0.05, gy, gy + 0.03, z0 if s > 0 else z0 - 0.035, z0 + 0.035 if s > 0 else z0, ch=0.004, col=False)
            M.box(m["chrom"], gx + 0.05, gx + 0.07, gy, gy + 0.03, z0 if s > 0 else z0 - 0.035, z0 + 0.035 if s > 0 else z0, ch=0.004, col=False)
            zz = z0 + 0.03 if s > 0 else z0 - 0.03
            M.tube(m["chrom"], (gx - 0.06, gy + 0.015, zz), (gx + 0.06, gy + 0.015, zz), 0.011, segs=10, col=False)
    M.tube(m["chrom"], (0, y0 + 0.42, 0.012), (0, y0 + 0.42, 0.024), 0.024, segs=16, col=False)
    M.tube(m["gummi"], (0, y0 + 0.42, 0.0245), (0, y0 + 0.42, 0.026), 0.006, segs=8, col=False)


def laub(M, m, w, zc, rng, k):
    """Schmutz und Laub an der Unterkante beidseits des Panzers (in der Zelle)."""
    if "laub" not in m:
        m["laub"] = [PH.farbe("ls_laub_braun", (78, 52, 26), rough=0.9), PH.farbe("ls_laub_dunkel", (50, 38, 22), rough=0.95), PH.farbe("ls_laub_gelb", (112, 86, 38), rough=0.9)]
        m["dreck"] = PH.farbe("ls_dreck_saum", (44, 38, 30), rough=1.0)
    for sd in (-1, 1):
        z0 = max(-0.49, min(0.49, zc + sd * 0.03)); z1 = max(-0.49, min(0.49, zc + sd * 0.11))
        M.box(m["dreck"], -w / 2 + 0.08, w / 2 - 0.08, 0.0, 0.004, min(z0, z1), max(z0, z1), ch=0.0, col=False)   # Schmutzsaum
    for _ in range(k):
        x = rng.uniform(-w / 2 + 0.1, w / 2 - 0.1); z = max(-0.47, min(0.47, zc + rng.choice((-1, 1)) * rng.uniform(0.03, 0.22)))
        a = rng.uniform(0, math.pi); r = rng.uniform(0.025, 0.05); y = 0.005 + rng.uniform(0, 0.003)
        c, s_ = math.cos(a), math.sin(a)
        pts = [(x + c * r, y, z + s_ * r), (x - s_ * r * 0.55, y + 0.002, z + c * r * 0.55), (x - c * r, y, z - s_ * r), (x + s_ * r * 0.55, y + 0.002, z - c * r * 0.55)]
        M.quad(m["laub"][int(rng.integers(0, 3))], *pts, hint=np.array([0, 1.0, 0]))


def schienen(M, m, w, h, zc, s, verbogen=False):
    """U-Fuehrungsschienen an beiden Laibungen, Buersten, Befestigungsschrauben, Fussplatte."""
    hs = h - KASTEN_H + 0.04
    for sx in (-1, 1):
        xo = sx * w / 2; xi = xo - sx * SCHIENE_B
        lo, hi = min(xo, xi), max(xo, xi)
        tz = SCHIENE_T / 2
        neig = (lambda y: 0.0) if not (verbogen and sx < 0) else (lambda y: 0.09 * max(0.0, (y - hs * 0.45) / (hs * 0.55)) ** 2)
        nseg = 1 if not (verbogen and sx < 0) else 6
        for k in range(nseg):
            ya, yb = hs * k / nseg, hs * (k + 1) / nseg; dz = neig((ya + yb) / 2)
            M.box(m["schiene"], lo if sx < 0 else hi - 0.004, lo + 0.004 if sx < 0 else hi, ya, yb, zc - tz + dz, zc + tz + dz, ch=0.0015)        # Steg an der Laibung
            for fz in (zc + tz - 0.004, zc - tz):
                M.box(m["schiene"], lo, hi, ya, yb, fz + dz, fz + 0.004 + dz, ch=0.0015)                                                         # Flansche
                lip_z = (fz - 0.012, fz) if fz > zc else (fz + 0.004, fz + 0.016)
                xl = (xi, xi + sx * 0.004) if sx > 0 else (xi - 0.004, xi)
                M.box(m["schiene"], min(xi, xi + sx * 0.004), max(xi, xi + sx * 0.004), ya, yb, lip_z[0] + dz, lip_z[1] + dz, ch=0.001, col=False)  # Abkantung
                M.box(m["buerste"], min(xi, xi + sx * 0.02), max(xi, xi + sx * 0.02), ya, yb, (fz - 0.008 if fz > zc else fz + 0.004) + dz, (fz if fz > zc else fz + 0.012) + dz, ch=0.0, col=False)
        # Schrauben an der Vorderseite der Schiene (Laibungsanker), Fussplatte
        for yb_ in np.arange(0.25, hs - 0.1, 0.55):
            dz = neig(yb_)
            for fz, d in ((zc + tz, 1), (zc - tz, -1)):
                c = np.array([(lo + hi) / 2 + sx * 0.012, yb_, fz + dz]); M.tube(m["chrom"], c, c + np.array([0, 0, d * 0.006]), 0.0085, segs=6, col=False)
        M.box(m["konsole"], lo - (0.0 if sx < 0 else 0.03) + (0.0 if sx > 0 else 0.0), hi + (0.03 if sx < 0 else 0.0), 0.0, 0.006, zc - tz - 0.03, zc + tz + 0.03, ch=0.002, col=False)


def wickel(M, m, xa, xb, yw, zw, r, segs=40):
    """Aufgewickelter Panzer: Lamellenfugen laufen parallel zur Welle (v = Bogenlaenge), u = x wie am Panzer."""
    mt = m["panzer"]; k = m["kachel"]; P = k / m["n"]
    for i in range(segs):
        a0, a1 = 2 * math.pi * i / segs, 2 * math.pi * (i + 1) / segs
        p = lambda x, a: np.array([x, yw + r * math.cos(a), zw + r * math.sin(a)])
        nrm = lambda a: np.array([0, math.cos(a), math.sin(a)])
        v0, v1 = r * a0 / k, r * a1 / k
        M._add(mt, [p(xa, a0), p(xa, a1), p(xb, a1), p(xb, a0)], [nrm(a0), nrm(a1), nrm(a1), nrm(a0)], [(xa / k, -v0), (xa / k, -v1), (xb / k, -v1), (xb / k, -v0)])
    for x, d in ((xa, -1), (xb, 1)):
        for i in range(segs):
            a0, a1 = 2 * math.pi * i / segs, 2 * math.pi * (i + 1) / segs
            M.tri(m["konsole"], np.array([x, yw, zw]), np.array([x, yw + r * math.cos(a0), zw + r * math.sin(a0)]), np.array([x, yw + r * math.cos(a1), zw + r * math.sin(a1)]), hint=np.array([d, 0, 0.]))


def kasten(M, m, w, h, zc, s, zust):
    """Wickelraum oben: Lagerkonsolen, Welle mit aufgewickeltem Panzer, Blende zur Aussenseite, Getriebemotor + Haspelkette innen."""
    y0 = h - KASTEN_H
    zw = zc + s * 0.21                       # Wellenachse
    yw = y0 + 0.205
    # Konsolen (Stahlplatten an den Laibungen)
    for sx in (-1, 1):
        xo = sx * (w / 2 - 0.003)
        zz = sorted([zc + s * 0.42, zc - s * 0.05])
        M.box(m["konsole"], min(xo, xo - sx * 0.008), max(xo, xo - sx * 0.008), y0 - 0.02, h - 0.005, zz[0], zz[1], ch=0.002)
        M.tube(m["chrom"], (xo - sx * 0.008, yw, zw), (xo - sx * 0.05, yw, zw), 0.045, segs=16, col=False)       # Lagerschale
    # Wickel (aufgerollter Panzer) + Welle
    r = 0.165 if zust != "zerstoert" else 0.11
    wickel(M, m, -w / 2 + 0.06, w / 2 - 0.52, yw, zw, r)
    M.tube(m["konsole"], (-w / 2 + 0.01, yw, zw), (w / 2 - 0.01, yw, zw), 0.03, segs=12, col=False)
    for xr in np.linspace(-w / 2 + 0.25, w / 2 - 0.6, max(2, int(w / 1.2))):
        M.tube(m["konsole"], (xr - 0.004, yw, zw), (xr + 0.004, yw, zw), r + 0.006, segs=28, col=False)      # Wickelscheiben
    # Blende auf der Aussenseite (bei s=-1 vor dem Panzer, bei s=+1 vor der Welle)
    zb = zc + 0.05 if s < 0 else zc + 0.43
    hb = 0.0025
    M.box(m["blende"], -w / 2 + 0.002, w / 2 - 0.002, y0 - 0.005, h - 0.004, zb, zb + hb, ch=0.0)
    for (ya, yb_) in ((y0 - 0.005, y0 + 0.01), (h - 0.02, h - 0.004)):   # Abkantungen oben/unten
        M.box(m["blende"], -w / 2 + 0.002, w / 2 - 0.002, ya, yb_, zb - 0.03, zb + hb, ch=0.002, col=False)
    for xr in np.linspace(-w / 2 + 0.12, w / 2 - 0.12, max(3, int(w / 0.7))):
        c = np.array([xr, y0 + 0.2, zb + hb]); M.tube(m["chrom"], c, c + np.array([0, 0, 0.004]), 0.006, segs=6, col=False)
    if zust == "beschaedigt" or zust == "zerstoert":   # Blende eingedrueckt: zweite, verkippte Haut ueber einem Drittel
        pass
    # Getriebemotor rechts (innen) und Haspelkette
    zi = zc - 0.21 if s < 0 else zc + 0.21                 # innen = Seite der Welle
    xm = w / 2 - 0.06
    M.tube(m["konsole"], (w / 2 - 0.52, yw, zw), (xm - 0.40, yw, zw), 0.04, segs=12, col=False)
    M.tube(m["motor"], (xm - 0.33, yw, zw), (xm - 0.05, yw, zw), 0.075, segs=20, col=False)
    M.box(m["motor"], xm - 0.40, xm - 0.30, yw - 0.09, yw + 0.09, zw - 0.09, zw + 0.09, ch=0.01, col=False)
    for k in range(4):
        xr = xm - 0.30 + k * 0.06
        M.tube(m["motor"], (xr, yw, zw), (xr + 0.012, yw, zw), 0.082, segs=20, col=False)           # Kuehlrippen
    M.tube(m["rot"], (xm - 0.47, yw, zw), (xm - 0.44, yw, zw), 0.12, segs=24, col=False)              # Haspelrad
    if zust != "zerstoert":
        # Haspelkette haengt immer auf der Innenseite (Raumseite = -z) des Panzers
        zk = zw if s < 0 else zc - 0.07
        for d in (-0.06, 0.06):
            M.tube(m["kette"], (xm - 0.455, yw - 0.02, zk + d), (xm - 0.455, 1.05, zk + d), 0.004, segs=6, col=False)
        M.tube(m["kette"], (xm - 0.455, 1.05, zk - 0.06), (xm - 0.455, 1.05, zk + 0.06), 0.004, segs=6, col=False)
    # Kabelkanal vom Motor zur Wand
    M.box(m["gummi"], xm - 0.24, xm - 0.22, yw - 0.30, yw - 0.07, zw - 0.01, zw + 0.01, ch=0.002, col=False)


def kurbel(w, h):
    """Kurbeldaten nach Bunkertor-Muster (NeueBloeckeTest): kleines Getriebe bis 4 m Breite, grosses darueber."""
    gross = w >= 5
    return dict(umdrehungen_gesamt=int(round(h * (6 if gross else 5))), kurbel_sekunden_pro_umdrehung=1.6 if gross else 1.2, drehrichtung_auf="uhrzeigersinn",
                wellen_achse="+Z", mittelpunkt_hoehe_m=1.1, griff_radius_m=0.25 if gross else 0.18,
                modell="ls_block_tor_handkurbel_gross_1x1" if gross else "ls_block_tor_handkurbel_klein_1x1")


NAME_FN = None          # Haken fuer Remaster (p51: alte IDs ls_block_rolltor_<w>x<h>_<lage>)
EXTRAS_ADD = {}         # Haken fuer Remaster: zusaetzliche extras (z. B. textur_quelle)


def _scher(M, mk, f):
    """Verformt alle Punkte nach mark() mit f(P[n,3]) -> P (Normalen bleiben, kleine Verformung)."""
    for m, d in M.prims.items():
        i0 = mk[0].get(m, 0)
        if i0 >= len(d["P"]): continue
        P = f(np.array(d["P"][i0:], float)); d["P"][i0:] = [tuple(x) for x in P]


def baue(v, w, h, lage, zust, out):
    V = VARIANTEN[v]; zc, s = LAGEN[lage]
    m = mats(v, zust)
    nm = NAME_FN(v, w, h, lage, zust) if NAME_FN else "ls_block_rolltor_%s_%dx%d_%s%s" % (v, w, h, lage, "" if zust == "heil" else "_" + zust)
    root = Mesh(); blatt = Mesh()
    schienen(root, m, w, h, zc, s, verbogen=(zust == "zerstoert"))
    kasten(root, m, w, h, zc, s, zust)
    ytop = h - KASTEN_H + 0.03          # Wickelkante: Panzer verschwindet hier im Kasten
    h_zu = ytop
    rng = np.random.default_rng(w * 100 + h + len(v))
    extras = dict(funktion="animiert", block_masse=[w, h, 1], lage=lage, zustand=zust, variante=v,
                  quellen=["Poly Haven CC0: painted_metal_shutter, rusted_shutter, worn_shutter, rusty_metal_shutter, rusty_metal_sheet, blue_metal_plate, metal_plate_02, rusty_metal_02"],
                  oeffnung_licht=[round(w - 2 * SCHIENE_B, 3), round(ytop, 3)], **EXTRAS_ADD)
    if zust == "halboffen":
        # klemmt halb offen (alt: Panzer schief halb hochgezogen): zur Haelfte aufgewickelt, Unterkante schraeg verkantet
        # (eine Seite ~0,2 m tiefer), Endleiste haengt mit; statisch, Kurbel-Anschluss bleibt; alles in der Zelle.
        h_vis = h_zu * 0.5; kipp = 0.36
        mk = root.mark()
        panzer(root, m, w, h_vis, V, fenster_reihen=0)
        endleiste(root, m, w, h_vis)
        def sch(P):
            y = P[:, 1]; f = np.clip(-y / h_vis, 0, 1.2)
            P[:, 1] = y - kipp * (0.5 - (P[:, 0] + w / 2) / w) * f          # links tiefer, rechts hoeher
            P[:, 2] = P[:, 2] + 0.012 * np.sin(P[:, 0] * 2.1) * f            # leicht gewellt (verklemmt)
            return P
        _scher(root, mk, sch)
        root.xform(mk, None, (0, ytop, zc))
        yu = ytop - h_vis - kipp / 2 - 0.03
        root.cols.append(("box", (-w / 2 + 0.035, w / 2 - 0.035, max(0.0, yu), ytop, zc - 0.03, zc + 0.04)))
        root.einpassen((-w / 2, 0.0, -0.5), (w / 2, h, 0.5))
        kd = kurbel(w, h); zk = max(-0.49, min(0.49, zc + s * 0.1))
        empties = [dict(name="ls_crank_mount", parent=nm, t=(round(w / 2 - SCHIENE_B / 2, 3), kd["mittelpunkt_hoehe_m"], round(zk, 3)), extras=dict(art="handkurbel"))]
        os.environ["LS_COLNAME"] = "-colonly"
        res = write_glb(os.path.join(out, nm + ".glb"), nm, root, empties=empties,
                        extras=dict(extras, funktion="statisch", clips=[], braucht_strom=False, strom_fallback="keiner", verbrauch_w=0,
                                    oeffnung_licht=[round(w - 2 * SCHIENE_B, 3), round(max(0.0, yu), 3)], zustand_info="klemmt halb offen, schief verkantet (Durchgang geduckt)"))
        os.environ["LS_COLNAME"] = "-col"
        return res
    if zust == "zerstoert":
        # ausgerissen: oberer Teil haengt schief, unten fehlen Lamellen, Endleiste liegt verbogen vor dem Tor
        P_ = m["kachel"] / m["n"]; nl_ = int(h_zu / P_); i_cut = int(nl_ * 0.48)
        # ausgerissen: unten fehlt die Mitte; Reste haengen links/rechts an den Schienen (Laenge nach unten abnehmend, nie frei schwebend),
        # freie Enden verbogen nach aussen (Pruefstelle 20:48)
        # Reste haengen links/rechts an den Schienen (jede Lamelle haengt in der Schiene), Laengen unregelmaessig, freie Enden
        # haengen schraeg herab und sind verdreht, Bruchkanten gezackt, einzelne aus der Schiene gesprungen, Panzer darueber eingebeult
        # (Pruefstelle 20:57).
        i_lo = i_cut - 18; i_top = i_cut + 3; xa0, xa1 = -w / 2 + 0.035, w / 2 - 0.035; Lmax = (xa1 - xa0)
        Ll = {}; Lr = {}; sp = {}
        for i in range(i_top, i_lo - 1, -1):
            t = (i - i_lo) / (i_top - i_lo)                                  # 1 oben .. 0 unten
            l_ = Lmax * (0.08 + 0.3 * t) * rng.uniform(0.35, 1.35); r_ = Lmax * (0.06 + 0.24 * t) * rng.uniform(0.35, 1.35)
            Ll[i] = l_ if l_ > 0.1 else 0.0; Lr[i] = r_ if r_ > 0.1 else 0.0
            sp[i] = rng.random() < 0.15                                    # aus der Schiene gesprungen (haengt an der Lamelle darueber)
        def cut_l(i):
            if i < i_lo: return (0.0, 0.0)
            if i > i_top: return (xa0, xa1)
            return (xa0 + (0.06 if sp[i] else 0.0), xa0 + Ll[i])
        def cut_r(i):
            if i < i_lo or i > i_top: return (0.0, 0.0)
            return (xa1 - Lr[i], xa1 - (0.06 if sp.get(i - 1000, False) else 0.0))
        droop = {i: rng.uniform(0.03, 0.15) for i in Ll}; twist = {i: rng.uniform(-0.12, 0.16) for i in Ll}
        jag = rng.uniform(0, 100)
        bx, by = rng.uniform(-w * 0.15, w * 0.15), -h_zu + (i_top + 4) * P_
        def delle(x, y):                                                   # Panzer ueber dem Riss nach innen gebeult + Knickfalten
            d = math.hypot((x - bx) / (w * 0.35), (y - by) / 0.45)
            return -0.11 * max(0.0, 1 - d) ** 1.6 - 0.025 * max(0.0, 1 - abs(y - by + 0.12) / 0.04) * max(0.0, 1 - abs(x - bx) / (w * 0.3))
        def haengen(links):
            def f(P):
                y = P[:, 1]; x = P[:, 0]
                i = np.floor((y + h_zu - 0.065) / P_).astype(int)
                for k in np.unique(i):
                    if k not in Ll: continue
                    sel = i == k; L = Ll[k] if links else Lr[k]
                    if L <= 0: continue
                    tt = np.clip(((x[sel] - xa0) if links else (xa1 - x[sel])) / L, 0, 1)
                    e = tt > 0.999                                             # gezackte Bruchkante: Endpunkte je Profilhoehe versetzt
                    xj = x[sel] + np.where(e, (np.sin(y[sel] * 431 + jag + k) * 0.02) * (1 if links else -1), 0.0)
                    P[sel, 0] = xj
                    P[sel, 1] = y[sel] - droop[k] * tt ** 2                    # freies Ende haengt herab
                    P[sel, 2] = P[sel, 2] + twist[k] * tt ** 2 + (0.03 if sp[k] else 0.0)   # verdreht, gesprungene stehen vor
                return P
            return f
        mk = root.mark()
        panzer(root, m, w, h_zu, V, delle=delle, schnitt=cut_r, fenster_reihen=0)
        _scher(root, mk, haengen(False))
        root.xform(mk, None, (0, ytop, zc))
        mk = root.mark()
        panzer(root, m, w, h_zu, V, delle=delle, schnitt=cut_l, fenster_reihen=0)
        _scher(root, mk, haengen(True))
        root.xform(mk, None, (0, ytop, zc))
        laub(root, m, w, zc, rng, 30)
        mk = root.mark()
        endleiste(root, m, w * 0.8, 0.0, kaputt=True)
        R = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)      # flach auf den Boden gekippt
        root.xform(mk, R, (0.1 * w, 0.02, zc + (0.2 if s < 0 else -0.2)))
        root.einpassen((-w / 2, 0.0, -0.5), (w / 2, h, 0.5))            # Delle/Endleiste bleiben in der Zelle (Lord 14:07, Vorabpruefung)
        res = write_glb(os.path.join(out, nm + ".glb"), nm, root, extras=dict(extras, funktion="statisch", clips=[], braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, strom_info="zerstoert, nicht bedienbar"))
        return res
    delle = None
    if zust == "beschaedigt":
        cx, cy = rng.uniform(-w * 0.25, w * 0.15), -h_zu + rng.uniform(0.7, 1.3)
        ex = -w * 0.18
        P_ = m["kachel"] / m["n"]
        ruck = {i: rng.uniform(-0.012, 0.012) for i in range(200)}
        ang = rng.uniform(0.5, 1.0)
        def delle(x, y):
            d = math.hypot((x - cx) / 0.85, (y - cy) / 0.55)
            kegel = -0.16 * max(0.0, 1 - d) ** 1.4                         # spitzer Einschlag (Kegel, keine Gausskuppel)
            lx = (x - cx) * math.cos(ang) + (y - cy) * math.sin(ang)       # Knickfalte quer durch den Einschlag
            ly = -(x - cx) * math.sin(ang) + (y - cy) * math.cos(ang)
            falte = -0.05 * max(0.0, 1 - abs(ly) / 0.05) * max(0.0, 1 - abs(lx) / 1.1)
            i = int((y + h_zu - 0.065) / P_)
            spring = ruck[i % 200] * max(0.0, 1 - d * 0.8)                # Lamellen aus dem Verbund gesprungen
            fuss = 0.07 * max(0.0, 1 - abs(x - ex) / (w * 0.3)) * max(0.0, 1 - (y + h_zu) / 0.5)
            return kegel + falte + spring + fuss
    if zust == "verwittert":                      # eine verbeulte Lamelle (Stoss) unten
        cx, cy = rng.uniform(-w * 0.3, w * 0.3), -h_zu + rng.uniform(0.6, 1.1); P_ = m["kachel"] / m["n"]
        def delle(x, y):
            return -0.03 * math.exp(-((x - cx) / 0.28) ** 2 - ((y - cy) / (1.2 * P_)) ** 2)
    if zust in ("verwittert", "beschaedigt"): laub(root, m, w, zc, rng, 14 if zust == "verwittert" else 22)
    pz = Mesh()                                   # sichtbarer Panzer: eigener Knoten ohne Kollision, wickelt sich (Skalierung y) in den Kasten
    panzer(pz, m, w, h_zu, V, delle=delle, fenster_reihen=V["fenster"])
    endleiste(blatt, m, w, h_zu, kaputt=(zust == "beschaedigt"))
    blatt.cols.append(("box", (-w / 2 + 0.035, w / 2 - 0.035, -h_zu, 0.0, -0.02, 0.03)))
    T = 2.4 if w <= 4 else 3.2
    ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    sc = [(1, max(0.025, 1 - k), 1) for k in ks]
    hub = [(0.0, ytop + k * h_zu, zc) for k in ks]   # offen: Unterkante der Kollision genau an der Wickelkante (lichte Hoehe = ytop)   # "blatt" (Endleiste + Kollision) faehrt nur nach oben (BB1/Spielvertrag: keine Skalierung an Kollision)
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="translation", values=hub), dict(node="panzer", path="scale", values=sc)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="translation", values=hub[::-1]), dict(node="panzer", path="scale", values=sc[::-1])], times=[k * T for k in ks])]
    kd = kurbel(w, h)                             # Motortor (Lord 15.12., Master S21): ohne Strom Handkurbel an der Fuehrungsschiene innen (Wickelseite)
    zk = max(-0.49, min(0.49, zc + s * 0.1))
    empties = [dict(name="ls_crank_mount", parent=nm, t=(round(w / 2 - SCHIENE_B / 2, 3), kd["mittelpunkt_hoehe_m"], round(zk, 3)), extras=dict(art="handkurbel"))]
    res = write_glb(os.path.join(out, nm + ".glb"), nm, root, parts={"panzer": pz, "blatt": blatt}, part_t={"panzer": [0.0, ytop, zc], "blatt": [0.0, ytop, zc]}, anims=anims, empties=empties,
                    extras=dict(extras, clips=["open", "close"], ruhelage="zu", dauer_s=T, braucht_strom=True, strom_fallback="handkurbel", verbrauch_w=400, kurbel=kd))
    return res


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); gs = [tuple(map(int, g.split("x"))) for g in _arg(3, ["%dx%d" % g for g in GROESSEN])]
    ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE)
    log = []
    for v in vs:
        for (w, h) in gs:
            for l in ls:
                for z in zs:
                    r = baue(v, w, h, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    json.dump(log, open(os.path.join(OUT, "p30_log.json"), "w"), indent=1)
