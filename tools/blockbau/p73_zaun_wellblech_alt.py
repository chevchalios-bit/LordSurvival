"""P73 Remaster alter Wellblechzaun 2x2 (alte IDs ls_block_zaun_wellblech_{gerade,ende,ecke}_2x2 und
ls_block_zaun_wellblech_gerade_2x2_flickwerk), Block-Bauer 2, 17.12.; Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10";
Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_zaun_wellblech_*.jpg (Merkmale: block_katalog/tore_bb2/MERKMALE_zaun_wellblech_alt.md):
  durchgehendes, eng gesicktes Wellblech (Sickenabstand ~3,3 cm) braun-oliv (Messwert 70/63/51), streifig, schwache Rostflecken,
  Oberkante gerade; dunkle blaugraue Vierkantpfosten (44/49/53) an beiden Enden, etwas hoeher als das Blech;
  innen zwei Riegel und ein Mittelpfosten; ende = Schraegstuetze am Endpfosten auf Betonplatte; ecke = L mit Eckpfosten aussen;
  flickwerk = zwei rotbraune, waagrecht genagelte Brettflicken (76/47/39).
Texturen: ls_wellblech_verzinkt ist unbelegt (nur Messwert) -> CC0 rusty_corrugated_iron (gleiches Sickenraster) per Ton angeglichen;
  ls_stahl_anthrazit = CC0 alu_profil_anthrazit_pulverlack (Original), ls_beton_grau = CC0 ls_beton (Original), Brett = CC0 wood_shutter.
Zustaende: heil (benutzt: Rostflecken, Spritzsaum, einzelne Rostlaeufer), verwittert (mehr Rost/Laeufer, Oberkante unruhig, Moos),
  beschaedigt (Dellen, Ecke unten aufgebogen, Schrauben fehlen), zerstoert (Feld eingedrueckt und schief zur Zellmitte, oberes
  Blechstueck abgerissen und liegt im Feld, Riegel sichtbar; Ecke ohne Schieflage) - alles bleibt in der Zelle (Lord 16.12. 14:07).
IDs: <id> (Grundform = mitte heil) und <id>_<mitte|vorn|hinten>[_zustand]
Aufruf: python p73_zaun_wellblech_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math
import numpy as np
os.environ["LS_COLNAME"] = "-colonly"
from glbbau import Mesh, write_glb
import phmat as PH
import p31_zaun_wellblech as P31

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p73"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = {"gerade": "ls_block_zaun_wellblech_gerade_2x2", "ende": "ls_block_zaun_wellblech_ende_2x2",
          "ecke": "ls_block_zaun_wellblech_ecke_2x2", "flickwerk": "ls_block_zaun_wellblech_gerade_2x2_flickwerk"}
ALT_M = {"gerade": [2.08, 2.111, 0.095], "ende": [2.24, 2.111, 1.04], "ecke": [2.08, 2.111, 2.04], "flickwerk": [2.08, 2.111, 0.115]}
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}
KACHEL, NS, AMP = 2.0, 61, 0.006            # rusty_corrugated_iron: 61 Sicken je 2-m-Kachel = 3,3 cm wie alt
PB = 0.07                                   # Pfosten 70 mm Vierkant
HP, HB = 2.0, 1.95                          # Pfostenkopf (mit Kappe), Blechoberkante
RIEGEL = (0.32, 1.56)
TQ = ("fab-angeglichen:rusty_corrugated_iron (ls_wellblech_verzinkt Herkunft unbelegt, Ton auf Messwert 70/63/51), "
      "cc0:alu_profil_anthrazit_pulverlack (= ls_stahl_anthrazit), cc0:ls_beton (= ls_beton_grau), "
      "fab-angeglichen:wood_shutter (ls_holz_alt unbelegt, Ton auf Messwert 76/47/39), cc0:stahl_verzinkt_rostadern")


def mats(zust):
    st = ST[zust]; v = st > 0
    blech = PH.mat("rusty_corrugated_iron", KACHEL, name="ls_wbz_blech_%d" % st, tint=(92, 85, 72), n=1024, metal=0.55,
                   dunkel=(1.0, 0.92, 0.9, 0.86)[st], rost_von="rusty_metal_02", rost=(0.2, 0.44, 0.52, 0.6)[st], rost_fein=(3, 2, 2, 2)[st], rost_ton=0.75,
                   flach=0.5, saat=7 + st, rough_add=0.05)
    pf = PH.mat("alu_profil_anthrazit_pulverlack", 1.0, name="ls_wbz_pfosten_%d" % min(st, 2), tint=(44, 50, 58), n=512, metal=0.45,
                flach=0.3, rost_von="rusty_metal_02" if v else None, rost=0.3, rost_fein=2, rost_ton=0.6, rost_flecken=0.12 if v else 0.0,
                saat=31, rost_farbe=(0.3, 0.22, 0.18) if v else None)
    beton = PH.mat("ls_beton", 1.0, name="ls_wbz_beton", n=512, metal=0.0, dunkel=0.95)
    holz = PH.mat("wood_shutter", 0.6, name="ls_wbz_brett_%d" % min(st, 1), tint=(96, 58, 46), n=512, metal=0.0, flach=0.15,
                  dunkel=1.0 if not v else 0.88, rough_add=0.15)
    m = dict(st=st, blech=blech, pf=pf, beton=beton, holz=holz, schmutz=P31.schmutzmaske(zust),
             schraube=PH.farbe("ls_wbz_schraube", (128, 128, 124) if not v else (104, 92, 80), rough=0.45, metal=1.0),
             scheibe=PH.farbe("ls_wbz_dichtscheibe", (30, 30, 29), rough=0.8, metal=0.0),
             nagel=PH.farbe("ls_wbz_nagel", (58, 54, 50), rough=0.6, metal=0.8),
             rostlauf=PH.farbe("ls_wbz_rostlaeufer", (84, 48, 30), rough=0.85, metal=0.1),
             moos=PH.farbe("ls_wbz_moos", (62, 74, 36), rough=0.95, metal=0.0))
    m["moos"].double = True
    return m


def pfosten(M, m, x, z, y1=HP, kappe=True):
    """Vierkantpfosten 70 mm, Mitte (x, z), mit Kopfplatte; steht im Boden (kein Fuss sichtbar, wie alt)."""
    h = PB / 2
    M.box(m["pf"], x - h, x + h, -0.02, y1 - 0.006, z - h, z + h, ch=0.004)
    if kappe: M.box(m["pf"], x - h - 0.003, x + h + 0.003, y1 - 0.006, y1, z - h - 0.003, z + h + 0.003, ch=0.002, col=False)


def laeufer(M, m, x, y, z, L, rng, breit=1.0):
    bw = rng.uniform(0.003, 0.006) * breit; dx = rng.uniform(-0.004, 0.004)
    M.tri(m["rostlauf"], (x - bw, y, z), (x + bw, y, z), (x + dx, y - L, z), uvs=((0.45, 0.0), (0.55, 0.0), (0.5, L / 0.4)), hint=np.array([0, 0, 1.0]))


def feld(M, m, x0, x1, zf, rng, zust, mitte=True, flick=False, riss=None):
    """Zaunfeld lokal entlang x (x0..x1 = Innenkanten der Pfosten), Blechebene zf..zf+AMP (Sicken nach +z = aussen),
    Riegel/Mittelpfosten innen (zf-0.045..zf). riss: (x_a, x_b, y_riss) oberer Blechteil fehlt dort (zerstoert)."""
    st = m["st"]; P = KACHEL / NS
    for yr in RIEGEL:                                                    # Riegel 60x40, innen direkt hinter dem Blech
        M.box(m["pf"], x0, x1, yr, yr + 0.06, zf - 0.042, zf - 0.002, ch=0.003)
    if mitte and x1 - x0 > 1.2:
        xm = (x0 + x1) / 2; M.box(m["pf"], xm - 0.03, xm + 0.03, -0.02, HB - 0.03, zf - 0.044, zf - 0.002, ch=0.003)
    # Bleche: zwei Tafeln je 2 m (eine Sicke Ueberlappung), Oberkante gerade
    L = x1 - x0; nb = max(1, int(round(L / 1.0))); bw = L / nb
    for k in range(nb):
        a = x0 + k * bw - (0.0 if k == 0 else P); b = x0 + (k + 1) * bw
        zo = zf + AMP + 0.001 + (k % 2) * 0.0075
        delle = None; kante = 0
        if st >= 2:
            cx, cy, d = rng.uniform(a + 0.2, b - 0.2), rng.uniform(0.5, 1.4), rng.uniform(0.03, 0.06) * (1.0 if st == 2 else 1.8)
            delle = lambda xx, yy, cx=cx, cy=cy, d=d: -d * max(0.0, 1 - math.hypot((xx - cx) / 0.32, (yy - cy) / 0.42)) ** 1.4
            if k == nb - 1 or rng.random() < 0.4:                       # untere Ecke aufgebogen
                ex = b if k == nb - 1 else a; d0 = delle; up = 0.07 if st == 2 else 0.12
                delle = lambda xx, yy, d0=d0, ex=ex, up=up: d0(xx, yy) + up * max(0.0, 1 - math.hypot((xx - ex) / 0.4, yy / 0.5)) ** 2
        elif st == 1 and rng.random() < 0.5:
            cx, cy = rng.uniform(a + 0.2, b - 0.2), rng.uniform(0.3, 0.9)
            delle = lambda xx, yy, cx=cx, cy=cy: -0.015 * max(0.0, 1 - math.hypot((xx - cx) / 0.25, (yy - cy) / 0.3)) ** 1.5
        top = HB + rng.uniform(-0.006, 0.004); rau = (0.08, 0.35, 0.5, 0.9)[st]
        if riss and a < riss[1] and b > riss[0]:
            ya = riss[2]; top = ya
            rau = 1.6
        sh = (0.16, 0.26, 0.3, 0.32)[st]
        P31.blech(M, m["blech"], KACHEL, NS, AMP, a, b, 0.03, top, top + rng.uniform(-0.004, 0.004), zo, rng, delle, None, rau=rau,
                  schmutz=(m["schmutz"], sh), kante=kante)
        # Schrauben auf den Sickenbergen je Riegel (fehlen teils ab beschaedigt), Rostlaeufer darunter
        for yr in [r + 0.03 for r in RIEGEL]:
            if yr > top - 0.03: continue
            for xx in np.arange(a + 0.05, b - 0.04, 3 * P):
                xc = P * (round(xx / P - 0.25) + 0.25)
                if st >= 2 and rng.random() < 0.18 * (st - 1): continue
                zc = zo + AMP + 0.0004 + (delle(xc, yr) if delle else 0.0)
                M.tube(m["schraube"], (xc, yr, zc - 0.001), (xc, yr, zc + 0.0022), 0.0055, segs=6, col=False)
                if rng.random() < (0.12, 0.35, 0.4, 0.45)[st]:
                    laeufer(M, m, xc, yr - 0.01, zc + 0.0003, rng.uniform(0.04, 0.12) * (1 + st * 0.6), rng)
    if st:                                                               # Rostlaeufer von der Oberkante (Wasser laeuft an den Sicken ab)
        for _ in range((0, 16, 20, 24)[st]):
            xc = P * (round(rng.uniform(x0 + 0.05, x1 - 0.05) / P - 0.25) + 0.25)
            if riss and riss[0] - 0.02 < xc < riss[1] + 0.02: continue
            k = min(nb - 1, max(0, int((xc - x0) / bw))); zo = zf + AMP + 0.001 + (k % 2) * 0.0075
            laeufer(M, m, xc, HB - 0.015, zo + AMP + 0.0004, rng.uniform(0.1, 0.5), rng, breit=2.2)
    if flick:
        flicken(M, m, rng, zf + 0.0075 + 2 * AMP + 0.002)
    M.cols.append(("box", (x0, x1, 0.0, HB, zf - 0.045, zf + 0.022)))


def flicken(M, m, rng, zb):
    """Zwei rotbraune Brettflicken, waagrecht genagelt (alt: unten links 4 Bretter, oben rechts 4 Bretter, teils gestossen)."""
    st = m["st"]
    for (xa, xb, ya) in ((-0.93, -0.33, 0.58), (0.12, 0.72, 1.2)):
        for i in range(4):
            y = ya + i * 0.112; bh = rng.uniform(0.085, 0.095)
            stoss = rng.random() < 0.45                                        # Brett aus zwei Stuecken (wie alt)
            stuecke = [(xa + rng.uniform(-0.03, 0.02), xb + rng.uniform(-0.02, 0.04))]
            if stoss:
                xs = rng.uniform(xa + 0.2, xb - 0.2); stuecke = [(stuecke[0][0], xs - 0.004), (xs + 0.004, stuecke[0][1])]
            for (p, q) in stuecke:
                q = min(q, 0.93)
                j = int(rng.integers(0, 6)); uc = (0.074 + 0.147 * j) * 0.6                # Brettmitte im Scan (Maserung laengs)
                mk = M.mark()
                ln = q - p
                M.box(m["holz"], uc - bh / 2, uc + bh / 2, 0.2, 0.2 + ln, 0.0, 0.02, ch=0.003, col=False)
                # Brett liegt: lokal y (Laenge) -> Welt x; dabei leicht schief (+-1 Grad)
                a = math.radians(rng.uniform(-1.2, 1.2))
                R = np.array([[0, 1, 0], [-1, 0, 0], [0, 0, 1.0]]); Ra = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
                M.xform(mk, None, (-uc, -0.2, 0.0)); M.xform(mk, Ra @ R, (p, y + bh / 2, zb))
                for xn in (p + 0.035, q - 0.035):                                 # je Ende zwei Naegel
                    for dy in (-0.025, 0.025):
                        c = np.array([xn, y + bh / 2 + dy + math.tan(a) * (xn - p), zb + 0.02])
                        M.tube(m["nagel"], c, c + np.array([0, 0, 0.002]), 0.0045, segs=6, col=False)
                        if st and rng.random() < 0.3:
                            laeufer(M, m, c[0], c[1] - 0.006, zb + 0.0203, rng.uniform(0.02, 0.06), rng)


def strebe(M, m, x, zf, sz, rng, zust):
    """Schraegstuetze am Endpfosten (Vierkant 50 mm) auf Betonplatte, zeigt nach sz (+1/-1) in die Zelle."""
    zz = zf + sz * (0.47 + abs(zf) - 0.2) if abs(zf) > 0.01 else zf + sz * 0.3
    zz = float(np.clip(zz, -0.32, 0.32))
    p0 = np.array([x, 1.62, zf + sz * 0.035]); p1 = np.array([x, 0.09, zz])
    d = p1 - p0; L = np.linalg.norm(d); e = d / L
    mk = M.mark(); M.box(m["pf"], -0.025, 0.025, 0.0, L, -0.025, 0.025, ch=0.003, col=False)
    yax = -e; zax = np.array([1.0, 0, 0]); xax = np.cross(yax, zax)
    R = np.stack([xax, yax, zax], 1); M.xform(mk, R, p1)
    M.box(m["pf"], x - 0.04, x + 0.04, 1.58, 1.68, zf + sz * 0.035, zf + sz * 0.041, ch=0.001, col=False)      # Anschlusslasche
    M.box(m["beton"], x - 0.17, x + 0.17, 0.0, 0.07, zz - 0.13, zz + 0.13, ch=0.012)                        # Betonplatte (alt: lose Platte)
    M.box(m["pf"], x - 0.05, x + 0.05, 0.07, 0.075, zz - 0.05, zz + 0.05, ch=0.001, col=False)
    for dx in (-0.032, 0.032):
        M.tube(m["schraube"], (x + dx, 0.075, zz), (x + dx, 0.085, zz), 0.007, segs=6, col=False)
    M.cols.append(("box", (x - 0.17, x + 0.17, 0.0, 0.07, zz - 0.13, zz + 0.13)))


def moos(M, m, x0, x1, zf, rng, n):
    for _ in range(n):
        x = rng.uniform(x0, x1); w = rng.uniform(0.05, 0.14); h = rng.uniform(0.03, 0.08)
        for s in (1, -1):
            z = zf + s * rng.uniform(0.012, 0.02)
            M.tri(m["moos"], (x - w / 2, 0.0, z), (x + w / 2, 0.0, z), (x + rng.uniform(-0.02, 0.02), h, z), hint=np.array([0, 0, s]))


def liegendes_stueck(M, m, xa, xb, zc, rng):
    """Abgerissenes Blechstueck liegt flach im Feld (zerstoert): gebaut senkrecht, dann gekippt, bleibt in der Zelle."""
    mk = M.mark()
    w = min(0.8, xb - xa); x0 = rng.uniform(xa, xb - w)
    P31.blech(M, m["blech"], KACHEL, NS, AMP, x0, x0 + w, 0.0, 0.5, 0.48, 0.0, rng, rau=1.8)
    M.cols.pop()
    a = math.radians(rng.uniform(76, 84)) * (1 if zc < 0 else -1)
    R = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
    M.xform(mk, R, (0.0, 0.035, zc))


def baue(form, lage, zust, out, grund=False):
    idb = FORMEN[form]; zf = LAGEN[lage]; st = ST[zust]
    if grund and form == "ecke": zf = LAGEN["vorn"]                            # alte Ecke: Arme ueber die ganzen 2 m (Ecke an der Zellkante, alt 2,08 x 2,04)
    nm = idb if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p73", form, lage, zust)).encode()))
    m = mats(zust); M = Mesh()
    sz = -1.0 if zf > 0.01 else (1.0 if zf < -0.01 else -1.0)                  # Richtung Zellmitte (innen)
    xi = 1.0 - PB - 0.004                                                       # Innenkante Endpfosten
    if form != "ecke":
        riss = None
        if st == 3: xa = rng.uniform(0.0, 0.25); riss = (xa, xa + 0.9, rng.uniform(1.0, 1.25))
        for sg in (-1, 1): pfosten(M, m, sg * (1.0 - PB / 2 - 0.004), zf - 0.01)
        feld(M, m, -xi, xi, zf, rng, zust, flick=form == "flickwerk", riss=riss)
        if form == "ende": strebe(M, m, xi + PB / 2, zf, sz, rng, zust)
        if st: moos(M, m, -0.95, 0.95, zf, rng, 6 * st)
        bm = [2, 2, 1]; lo, hi = (-1.0, -0.02, -0.5), (1.0, 2.0, 0.5)
        if st == 3:
            raum = 0.45 + abs(zf); a = sz * min(math.radians(rng.uniform(8, 11)), math.asin(min(0.95, raum / 2.1)))
            R = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
            mk = ({k: 0 for k in M.prims}, 0); M.xform(mk, None, (0, 0, -zf)); M.xform(mk, R, (0, 0, zf))
            M.cols[:] = [("box", (-1.0, 1.0, 0.0, 1.85, -0.5, 0.5))]
            liegendes_stueck(M, m, riss[0], riss[1], zf + sz * 0.25, rng)
    else:
        c = 0.5 + zf                                                            # Ecke im (+x,+z)-Feld, Lage wie im Einzelfeld
        xi2 = c - 0.01 - PB / 2                                                 # Innenkante Eckpfosten (Blech endet dort)
        pfosten(M, m, c - 0.01, c - 0.01)
        pfosten(M, m, -1.0 + PB / 2 + 0.004, c - 0.01)
        riss = None
        if st == 3: riss = (-0.7, 0.1, rng.uniform(1.0, 1.25))
        feld(M, m, -1.0 + PB + 0.004, xi2, c, rng, zust, riss=riss)
        mk = M.mark()
        pfosten(M, m, 1.0 - PB / 2 - 0.004, 0.0 - 0.01)                        # Arm 2 lokal: x = Welt -z (Endpfosten bei Welt z=-0.96)
        feld(M, m, -xi2, 1.0 - PB - 0.004, 0.0, rng, "beschaedigt" if st == 3 else zust)
        if st: moos(M, m, -xi2, 0.95, 0.0, rng, 4 * st)
        R = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)                # lokal x -> Welt -z, lokal z -> Welt +x
        M.xform(mk, R, (c, 0.0, 0.0))
        if st: moos(M, m, -0.95, xi2, c, rng, 4 * st)
        if st == 3: liegendes_stueck(M, m, -0.7, 0.1, c - 0.45, rng)
        bm = [2, 2, 2]; lo, hi = (-1.0, -0.02, -1.0), (1.0, 2.0, 1.0)
    extras = dict(funktion="statisch", form="gerade" if form == "flickwerk" else form, variante="flickwerk" if form == "flickwerk" else "alt",
                  lage=lage, zustand=zust, block_masse=bm, remaster_von_alt=True, alt_masse_m=ALT_M[form], textur_quelle=TQ,
                  quellen=["Poly Haven CC0 rusty_corrugated_iron, rusty_metal_02, wood_shutter; CC0 alu_profil_anthrazit_pulverlack, ls_beton (aus alten GLBs)"])
    if st == 3: extras["zustand_info"] = "eingedrueckt und schief zur Zellmitte, oberes Blechstueck abgerissen und liegt im Feld" if form != "ecke" else "Arme verbeult, Blech oben abgerissen, Stueck liegt innen"
    M.einpassen(lo, hi, rand=-0.005)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            print(baue(f, "mitte", "heil", OUT, grund=True)["name"])
