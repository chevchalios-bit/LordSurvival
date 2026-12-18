"""P43 Bunkertueren und -tore mit Zustaenden (Block-Bauer 2, 16.12.; Audit alte Bloecke: Bunkertor 8, nur Zustaende fehlen -> CC0-Neubau
mit allen Zustaenden und Lagen; Lord-Regel 07:05 drei Lagen, 14:07 zerstoert bleibt in der Zelle; Master v19 Kap. 04d, S23).
Bauarten: tuer_1x2 (Schutztuer 1 Fluegel, 4 Vorreiber), tuer_2x2 (2 Fluegel), tor_3x2 / tor_3x3 (Doppeltor), schott_2x2 (Panzerschott mit
Handrad, runde Ecken, hohe Schwelle). Stahlzarge (Winkel) an den Zellkanten, Fluegel 12 cm dick mit Randrahmen und Aussteifung.
Varianten: oliv, grau, sand, signal (gelb mit Warnstreifen am Rahmen). Lagen: mitte 0, vorn +0,33, hinten -0,33 (Baender bleiben in der Zelle) (Zargentiefe 0,24).
Zustaende: heil, _verwittert (Rost aus Scan), _beschaedigt (Beulen im Blech), _zerstoert (oberes Band abgesprengt, Fluegel abgesackt und
einen Spalt offen verkantet, Beulen; statisch, bleibt in der Zelle).
Knoten: Wurzel <id> + "<id>-col" (Zarge), "blatt"/"blatt2" mit Kollision, Clips open/close (100 Grad), Ruhelage zu.
IDs: ls_block_bunker_<bauart>_<variante>_<lage>[_zustand]"""
import zlib, os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p43"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

BAUARTEN = {"tuer_1x2": (1, 2, 1), "tuer_2x2": (2, 2, 2), "tor_3x2": (3, 2, 2), "tor_3x3": (3, 3, 2), "schott_2x2": (2, 2, 1)}
VARIANTEN = {"oliv": (74, 82, 58), "grau": (98, 102, 104), "sand": (168, 150, 112), "signal": (206, 160, 28)}
LAGEN = {"mitte": 0.0, "vorn": 0.33, "hinten": -0.33}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
VORREIBER = True
AUSSTEIFUNG = True           # Haken p44: Sicherheitstuer hat eigene Querriegel
BAND_Y = None                # Haken p44: Bandhoehen als Funktion von H
DELLEN_FN = None             # Haken p44: eigene Beulenliste (zust, rng, xa, xb, H)
ZERST_SACK = (1.5, 3.0)      # Haken p44: Absacken zerstoert in Grad
ZERST_AUF = (8, 14)          # Haken p44: Spalt zerstoert in Grad
ZW, ZT = 0.08, 0.24          # Zarge Ansicht / Tiefe
BD = 0.12                    # Fluegeldicke


def mats(v, zust):
    verw = zust != "heil"; r = {"heil": 0.0, "verwittert": 0.35, "beschaedigt": 0.4, "zerstoert": 0.55}[zust]
    lack = PH.mat("blue_metal_plate", 2.5, name="ls_bunker_lack_%s%s" % (v, "_alt" if verw else ""), tint=VARIANTEN[v], ruhig=0.5 if not verw else 0.1, n=1024,
                  metal=0.0, flach=0.25 if not verw else 0.0, rough_add=0.15, rost_von="rusty_metal_02" if verw else None, rost=r, rost_fein=3, rost_ton=0.65)
    return dict(lack=lack,
                stahl=PH.mat("metal_plate_02", 2.0, name="ls_bunker_stahl%s" % ("_alt" if verw else ""), n=512, grau=0.8, dunkel=0.75,
                             rost_von="rusty_metal_02" if verw else None, rost=r * 0.8, rost_fein=3, rost_ton=0.65),
                schwarz=PH.mat("blue_metal_plate", 2.5, name="ls_bunker_warn_schwarz", tint=(30, 30, 28), ruhig=0.6, n=256, metal=0.0, flach=0.4),
                gummi=PH.farbe("ls_bunker_dichtung", (22, 22, 22), rough=0.85))


def platte(B, mat, x0, x1, y0, y1, z, s, dellen, rad=0.0):
    """Sichtblech als Raster (5 cm) mit Beulen: dellen = [(x, y, r, tiefe)], s = Normalenrichtung z; rad > 0: Ecken gerundet (Schott)."""
    st = 0.08 if dellen else (0.1 if rad > 0 else 10.0)                              # 8 cm (BB1 17.12. LOD0, Beulen r >= 8 cm). ebenes Blech: ein Viereck (Budget 2 GB, BB1 16.12.)
    xs = np.linspace(x0, x1, max(2, int((x1 - x0) / st)) + 1); ys = np.linspace(y0, y1, max(2, int((y1 - y0) / st)) + 1)
    if not dellen and rad == 0: xs, ys = np.array([x0, x1]), np.array([y0, y1])
    P, UV = [], []
    for y in ys:
        row, ru = [], []
        for x in xs:
            xx, yy = x, y
            if rad > 0:          # Punkte in den Ecken auf den Viertelkreis ziehen
                cx = min(max(x, x0 + rad), x1 - rad); cy = min(max(y, y0 + rad), y1 - rad); dx, dy = x - cx, y - cy; d = math.hypot(dx, dy)
                if d > rad: xx, yy = cx + dx / d * rad, cy + dy / d * rad
            dz = sum(-t * max(0.0, 1 - math.hypot(xx - a, yy - b) / r) ** 2 for (a, b, r, t) in dellen)
            row.append((xx, yy, z + s * dz)); ru.append((xx * mat.uv * s, -yy * mat.uv))
        P.append(row); UV.append(ru)
    B.gitter(mat, P, UV, hint=np.array([0, 0, s * 1.0]))


def fluegel(B, m, bw, H, sg, v, bauart, zust, rng, hs=1):
    """Fluegel lokal: Bandachse x = 0 (Bandseite), Fluegel nach sg*x, y 0..H, z -BD/2..BD/2 (Mitte)."""
    xa, xb = (0.0, bw) if sg > 0 else (-bw, 0.0)
    schott = bauart.startswith("schott"); rad = 0.18 if schott else 0.0
    nd = {"heil": 0, "verwittert": 0, "beschaedigt": 3, "zerstoert": 6}[zust]
    dellen = DELLEN_FN(zust, rng, xa, xb, H) if DELLEN_FN else [(rng.uniform(xa + 0.15, xb - 0.15), rng.uniform(0.3, H - 0.3), rng.uniform(0.1, 0.25), rng.uniform(0.015, 0.04)) for _ in range(nd)]
    # Kern (Kasten) + Sichtbleche aussen/innen
    if not schott:
        B.box(m["lack"], xa, xb, 0.0, H, -BD / 2 + 0.006, BD / 2 - 0.006, ch=0.01, col=False)
    else:
        for s in (1, -1): platte(B, m["lack"], xa, xb, 0.0, H, s * (BD / 2 - 0.006), s, [], rad)
        n = 24                                                                       # Rand des Schotts (gerundet)
        pts = []
        for (cx, cy, a0) in ((xb - rad, H - rad, 0), (xa + rad, H - rad, 90), (xa + rad, rad, 180), (xb - rad, rad, 270)):
            for k in range(n // 4 + 1):
                a = math.radians(a0 + 90 * k / (n // 4)); pts.append((cx + rad * math.cos(a), cy + rad * math.sin(a)))
        for i in range(len(pts)):
            p, q = pts[i], pts[(i + 1) % len(pts)]
            nrm = np.array([q[1] - p[1], -(q[0] - p[0]), 0.0])
            c = np.array([(xa + xb) / 2, H / 2, 0]);
            if np.dot(nrm, np.array([p[0], p[1], 0]) - c) < 0: nrm = -nrm
            B.quad(m["lack"], (p[0], p[1], -BD / 2 + 0.006), (q[0], q[1], -BD / 2 + 0.006), (q[0], q[1], BD / 2 - 0.006), (p[0], p[1], BD / 2 - 0.006), hint=nrm)
    for s in (1, -1):
        if not schott:
            platte(B, m["lack"], xa + 0.07, xb - 0.07, 0.07, H - 0.07, s * (BD / 2), s, dellen if s > 0 else dellen[:nd // 2])
            for (a, b, c, d) in ((xa, xb, 0.0, 0.07), (xa, xb, H - 0.07, H), (xa, xa + 0.07, 0.07, H - 0.07), (xb - 0.07, xb, 0.07, H - 0.07)):   # Randrahmen
                B.box(m["lack"] if v != "signal" else m["lack"], a, b, c, d, s * BD / 2 - (0.012 if s < 0 else 0), s * BD / 2 + (0.012 if s > 0 else 0), ch=0.004, col=False)
            # Aussteifung (Flachstahl) waagerecht in Drittelhoehe aussen
            if s > 0 and AUSSTEIFUNG:
                for yy in (H / 3, 2 * H / 3):
                    B.box(m["lack"], xa + 0.07, xb - 0.07, yy - 0.04, yy + 0.04, BD / 2, BD / 2 + 0.01, ch=0.003, col=False)
        else:
            platte(B, m["lack"], xa + 0.12, xb - 0.12, 0.12, H - 0.12, s * (BD / 2 + 0.002), s, dellen if s > 0 else [], 0.1)
    if v == "signal" and not schott:          # Warnstreifen schwarz auf dem Randrahmen unten aussen
        k = 0; x = xa
        while x < xb - 0.01:
            x1 = min(xb, x + 0.1)
            if k % 2 == 0: B.box(m["schwarz"], x, x1, 0.0, 0.07, BD / 2 + 0.012, BD / 2 + 0.013, ch=0.0, col=False)
            x = x1; k += 1
    # Baender (3 bzw. 2) an der Bandseite aussen
    nb = 3 if H > 1.5 else 2
    for y in (BAND_Y(H) if BAND_Y else [0.25 + (H - 0.5) * i / (nb - 1) for i in range(nb)]):
        B.tube(m["stahl"], (0.0, y - 0.09, hs * (BD / 2 + 0.022)), (0.0, y + 0.09, hs * (BD / 2 + 0.022)), 0.03, segs=14, col=False)
        B.box(m["stahl"], min(0.0, sg * 0.22), max(0.0, sg * 0.22), y - 0.05, y + 0.05, min(hs * BD / 2, hs * (BD / 2 + 0.02)), max(hs * BD / 2, hs * (BD / 2 + 0.02)), ch=0.003, col=False)
    # Verschluss: Vorreiber (Tuer/Tor) bzw. Handrad (Schott)
    xf = xb - 0.12 if sg > 0 else xa + 0.12
    if schott:
        cx = (xa + xb) / 2; cy = H / 2
        for s in (1, -1):
            z = s * (BD / 2 + 0.09); n = 20; R = 0.22
            for k in range(n):
                a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
                B.tube(m["stahl"], (cx + R * math.cos(a0), cy + R * math.sin(a0), z), (cx + R * math.cos(a1), cy + R * math.sin(a1), z), 0.018, segs=8, col=False)
            for k in range(3):
                a = 2 * math.pi * k / 3 + 0.3
                B.tube(m["stahl"], (cx, cy, z), (cx + R * math.cos(a), cy + R * math.sin(a), z), 0.014, segs=6, col=False)
            B.tube(m["stahl"], (cx, cy, s * BD / 2), (cx, cy, z), 0.035, segs=12, col=False)
    elif VORREIBER:
        for y in ([0.35, H - 0.35] if H < 2.5 else [0.35, H / 2, H - 0.35]) + ([1.0] if H > 1.5 else []):
            for s in (1, -1):
                z0 = s * (BD / 2 + 0.012); z1 = s * (BD / 2 + 0.05)
                B.tube(m["stahl"], (xf, y, z0), (xf, y, z1), 0.016, segs=10, col=False)
                B.tube(m["stahl"], (xf, y, z1), (xf - sg * 0.16, y + 0.03, z1), 0.012, segs=8, col=False)
    B.cols.append(("box", (xa, xb, 0.0, H, -BD / 2, BD / 2)))


TEXTUR_QUELLE = "cc0:blue_metal_plate (Lack) + metal_plate_02, Rost cc0:rusty_metal_02"   # p44 setzt fuer Remaster fab-angeglichen


def NAME_FN(bauart, v, lage, zust):
    return "ls_block_bunker_%s_%s_%s%s" % (bauart, v, lage, "" if zust == "heil" else "_" + zust)


def ZARGE_EXTRA(M, m, w, h, zc, auf, bauart, v):      # Haken fuer p44 (alter Look): Warnstreifen, Bandrollen an der Zarge
    pass


FLUEGEL = None


def baue(bauart, v, lage, zust, out):
    global FLUEGEL
    FLUEGEL = FLUEGEL or fluegel
    w, h, nf = BAUARTEN[bauart]; zc = LAGEN[lage]
    nm = NAME_FN(bauart, v, lage, zust)
    rng = np.random.default_rng(zlib.crc32(repr((bauart, v, lage, zust)).encode()))
    m = mats(v, zust); M = Mesh()
    schott = bauart.startswith("schott"); sw = 0.25 if schott else 0.0          # Schott: hohe Schwelle
    for (a, b, c, d) in ((-w / 2, -w / 2 + ZW, 0.0, h - ZW), (w / 2 - ZW, w / 2, 0.0, h - ZW), (-w / 2, w / 2, h - ZW, h)) + (((-w / 2, w / 2, 0.0, sw),) if schott else ()):
        M.box(m["stahl"], a, b, c, d, zc - ZT / 2, zc + ZT / 2, ch=0.006, col=False)
        M.cols.append(("box", (a, b, c, d, zc - ZT / 2, zc + ZT / 2)))
    auf = 1 if lage == "vorn" else -1                                               # vorn -> nach aussen, sonst nach innen
    ZARGE_EXTRA(M, m, w, h, zc, auf, bauart, v)
    zf = zc + auf * (ZT / 2 - BD / 2 - 0.01)                                         # Fluegel am Anschlag auf der Aufschlagseite
    H = h - ZW - sw - 0.01; y0 = sw + 0.005
    za = zf - auf * (BD / 2 + 0.004)                                                 # Anschlag (Flachstahl 40x8) hinter dem Fluegel: kein Lichtspalt
    xi0, xi1, yi0, yi1 = -w / 2 + ZW, w / 2 - ZW, sw, h - ZW
    for (a, b, c, d) in ((xi0, xi0 + 0.04, yi0, yi1), (xi1 - 0.04, xi1, yi0, yi1), (xi0, xi1, yi1 - 0.04, yi1)) + (((xi0, xi1, yi0, yi0 + 0.04),) if schott else ()):
        M.box(m["stahl"], a, b, c, d, za - 0.004, za + 0.004, ch=0.001, col=False)
    if schott:                                                                       # Eckbleche: gerundete Lichtoeffnung
        for (cx, cy) in ((xi0, yi0), (xi1, yi0), (xi0, yi1), (xi1, yi1)):
            M.box(m["stahl"], min(cx, cx + (0.2 if cx < 0 else -0.2)), max(cx, cx + (0.2 if cx < 0 else -0.2)), min(cy, cy + (0.2 if cy < h / 2 else -0.2)),
                  max(cy, cy + (0.2 if cy < h / 2 else -0.2)), za - 0.004, za + 0.004, ch=0.001, col=False)
    lw = w - 2 * ZW - 0.012
    fl = [("blatt", -w / 2 + ZW + 0.004, +1, lw if nf == 1 else lw / 2 - 0.002)] + ([("blatt2", w / 2 - ZW - 0.004, -1, lw / 2 - 0.002)] if nf == 2 else [])
    extras = dict(block_masse=[w, h, 1], braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, lage=lage, zustand=zust, variante=v, bauart=bauart, oeffnung_licht=[round(lw - 0.15, 3), round(H, 3)],
                  aufschlag="aussen" if auf > 0 else "innen", quellen=["Poly Haven CC0: blue_metal_plate (Lack), metal_plate_02, rusty_metal_02"], textur_quelle=TEXTUR_QUELLE)
    Bs = []
    for (n_, xh, sg, bw) in fl:
        B = Mesh(); FLUEGEL(B, m, bw, H, sg, v, bauart, zust, rng, hs=auf)
        B.xform(({}, 0), None, (0.0, 0.0, -auf * (BD / 2 + 0.022)))                 # Drehpunkt = Bandachse vor der Aufschlagseite
        Bs.append((n_, B, xh, sg, bw))
    if zust == "zerstoert":
        raum = 0.47 + abs(zc)
        for i, (n_, B, xh, sg, bw) in enumerate(Bs):
            last = i == len(Bs) - 1
            oa = -auf * sg * min(math.radians(rng.uniform(*ZERST_AUF)), math.asin(min(0.95, (raum - 0.1) / bw))) if last else 0.0
            sack = math.radians(rng.uniform(*ZERST_SACK)) * sg if last else 0.0
            Ry = np.array([[math.cos(oa), 0, math.sin(oa)], [0, 1, 0], [-math.sin(oa), 0, math.cos(oa)]])
            Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])
            mk = ({}, 0); B.xform(mk, Ry @ Rz, (xh, y0, zf + auf * (BD / 2 + 0.022)))
            P_ = np.array([p for d in B.prims.values() for p in d["P"]])
            B.xform(mk, None, (min(0.0, w / 2 - 0.01 - P_[:, 0].max()) + max(0.0, -w / 2 + 0.01 - P_[:, 0].min()), max(0.0, -P_[:, 1].min()),
                               min(0.0, 0.49 - P_[:, 2].max()) + max(0.0, -0.49 - P_[:, 2].min())))
            for k, d in B.prims.items():
                if k in M.prims:
                    o = len(M.prims[k]["P"])
                    for key in ("P", "N", "T", "C", "S"): M.prims[k].setdefault(key, []).extend(d.get(key, []))
                    M.prims[k]["I"].extend([i_ + o for i_ in d["I"]])
                else: M.prims[k] = d
            P_ = np.array([p for d in B.prims.values() for p in d["P"]]); lo_, hi_ = P_.min(0), P_.max(0)   # Kollision = Huelle des verkanteten Fluegels (BB1 1812b: nicht tiefer als das Modell)
            M.cols.append(("box", (float(lo_[0]), float(hi_[0]), float(lo_[1]), float(hi_[1]), float(lo_[2]), float(hi_[2]))))
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[], zustand_info="oberes Band abgesprengt, Fluegel abgesackt und verkantet, Beulen"))
    T = 3.0 if w > 1 else 2.0; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    kan_o, kan_c, parts, pt = [], [], {}, {}
    for (n_, B, xh, sg, bw) in Bs:
        ang = [auf * sg * -math.radians(100) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
        q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
        kan_o.append(dict(node=n_, path="rotation", values=q)); kan_c.append(dict(node=n_, path="rotation", values=q[::-1]))
        parts[n_] = B; pt[n_] = [xh, y0, zf + auf * (BD / 2 + 0.022)]
    anims = [dict(name="open", kanaele=kan_o, times=[k * T for k in ks]), dict(name="close", kanaele=kan_c, times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=parts, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    bs = _arg(2, list(BAUARTEN)); vs = _arg(3, list(VARIANTEN)); ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE); log = []
    for b in bs:
        for v in vs:
            for l in ls:
                for z in zs:
                    r = baue(b, v, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p43_log.json"), "w"), indent=1)
