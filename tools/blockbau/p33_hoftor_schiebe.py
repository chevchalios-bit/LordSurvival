"""P33 Hof-Schiebetor (freitragend) als eigener Block im Blockraster (Block-Bauer 2, 16.12.; Planer WSx-33 Hoftor Schiebe 4x2,
Werkstatt-/Tankstellenhof; Master v19 Kap. 04c/04d, S23). Der Block ist die Toroeffnung (w x 2 Zellen): Fangpfosten rechts, Fuehrungspfosten
mit Rollenbock links, Torfluegel aus Vierkantrohr-Rahmen mit Fuellung. Freitragend = keine Bodenschiene in der Durchfahrt; beim Oeffnen faehrt
der Fluegel nach -x hinter den anschliessenden Zaun (Nachbarzellen links muessen frei oder Zaun sein: extras.fahrweg_x).
Knoten (Spielvertrag): Wurzel <id> + "<id>-col" (Pfosten, Rollenbock), "blatt" + "blatt-col" (Fluegel, VERSCHIEBUNG, keine Skalierung),
Clips open/close, Ruhelage zu. _zerstoert: Fluegel aus dem Fangpfosten gedrueckt, schief auf dem Boden, statisch.
Varianten: matte_gruen / matte_anthrazit / matte_verzinkt (Doppelstabmatte 6/5/6 mm, Raster 50x200), wellblech (Sichtschutz, Scan),
blech_trapez (dichte Trapezblechfuellung, Scan). Groessen 3x2, 4x2, 5x2, 6x2. Lagen mitte/vorn/hinten (Pfostenachse z).
IDs: ls_block_hoftor_schiebe_<variante>_<w>x2_<lage>[_zustand]
Aufruf: python p33_hoftor_schiebe.py <ausgabe> [varianten] [groessen] [lagen] [zustaende]"""
import os, sys, math, json, copy
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p33"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

GROESSEN = [3, 4, 5, 6]
LAGEN = {"mitte": 0.0, "vorn": 0.42, "hinten": -0.42}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
VARIANTEN = {"matte_gruen": ("matte", (40, 66, 46)), "matte_anthrazit": ("matte", (52, 56, 60)), "matte_verzinkt": ("matte", None),
             "wellblech": ("welle", None), "blech_trapez": ("trapez", (70, 76, 82))}
H = 2.0; PF = 0.10          # Pfosten 100x100
RA = 0.06                   # Rahmenrohr 60x60
Y0 = 0.06                   # Bodenfreiheit Fluegel


def mats(v, zust):
    verw = zust != "heil"; art, tint = VARIANTEN[v]
    r = 0.2 if zust == "verwittert" else 0.38
    if tint is not None:       # Pulverbeschichtung: Dielektrikum
        lack = PH.mat("blue_metal_plate", 2.5, name="ls_hoftor_lack_%s%s" % (v, "_alt" if verw else ""), tint=tint, ruhig=0.6 if not verw else 0.2, n=512, metal=0.0,
                      rough_add=0.2, rost_von="rusty_metal_02" if verw else None, rost=r, rost_fein=4, rost_ton=0.6)
    else:                      # feuerverzinkt
        lack = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_hoftor_zink%s" % ("_alt" if verw else ""), n=512, tint=(150, 152, 150), metal=1.0, ruhig=0.55 if not verw else 0.15, dunkel=1.0 if not verw else 0.85,
                      rost_von="rusty_metal_02" if verw else None, rost=r *  0.3, rost_fein=4, rost_ton=0.6)
    m = dict(lack=lack, art=art,
             zink=PH.mat("metal_plate_02", 2.0, name="ls_hoftor_rollenbock", n=256, grau=0.85, dunkel=0.9),
             beton=PH.mat("../polyhaven_beton_16-12/concrete", 1.5, name="ls_hoftor_fundament", n=256),
             rolle=PH.farbe("ls_rolle_kunststoff", (28, 28, 28), rough=0.7),
             gelb=PH.farbe("ls_warn_gelb", (200, 160, 30), rough=0.5))
    if art == "welle":
        m["fuell"] = PH.mat("rusty_corrugated_iron" if verw else "corrugated_iron_02", 2.0 if verw else 2.7, name="ls_hoftor_welle%s" % ("_alt" if verw else ""), n=1024)
    elif art == "trapez":
        m["fuell"] = PH.mat("container_side", 2.4, name="ls_hoftor_trapez%s" % ("_alt" if verw else ""), tint=tint, n=1024, metal=0.0, rough_add=0.15,
                            rost_von="rusty_metal_02" if verw else None, rost=r, rost_fein=3, rost_ton=0.6)
    else:
        m["fuell"] = lack
    return m


_SCH = {}
def schild_einfahrt(zust):
    """Blechschild 400 x 300 mm 'Einfahrt freihalten' (selbst gezeichnet, gealtert wie p32)."""
    if zust in _SCH: return _SCH[zust]
    import zlib
    from PIL import Image, ImageDraw, ImageFont
    import p32_tuer_stahl as T
    W, Hh = 600, 450
    im = Image.new("RGB", (W, Hh), (238, 238, 232)); d = ImageDraw.Draw(im)
    d.rectangle((10, 10, W - 11, Hh - 11), outline=(196, 30, 30), width=22)
    f1 = ImageFont.truetype(T.FONT, 88); f2 = ImageFont.truetype(T.FONT_N, 30)
    for t, f, y in (("Einfahrt", f1, 50), ("freihalten!", f1, 150)):
        bb = d.textbbox((0, 0), t, font=f); d.text(((W - (bb[2] - bb[0])) // 2 - bb[0], y), t, font=f, fill=(26, 26, 26))
    for i, t in enumerate(("Widerrechtlich abgestellte Fahrzeuge", "werden kostenpflichtig abgeschleppt")):
        bb = d.textbbox((0, 0), t, font=f2); d.text(((W - (bb[2] - bb[0])) // 2 - bb[0], 290 + i * 42), t, font=f2, fill=(40, 40, 40))
    for (sx, sy) in ((40, 40), (W - 40, 40), (40, Hh - 40), (W - 40, Hh - 40)):
        d.ellipse((sx - 9, sy - 9, sx + 9, sy + 9), fill=(150, 150, 146), outline=(60, 60, 60), width=3)
    a = T._alterung(np.asarray(im), np.random.default_rng(zlib.crc32(("einf" + zust).encode())), zust, 22, innen=False)
    _SCH[zust] = T._tex_mat("ls_hoftor_schild_einfahrt_%s" % zust, a, rough=0.4)
    return _SCH[zust]


def fluegel(B, m, L, zust, rng):
    """Fluegel lokal: x 0..L (rechtes Ende = Schliesskante bei x = L), y Y0..H-0.02, z um 0."""
    yt = H - 0.03; yb = Y0
    dz = lambda x, y: 0.0; schnitt = lambda x, y: False
    if zust in ("beschaedigt", "zerstoert"):       # Anfahrschaden: Fuellung eingedrueckt (Stossfaenger-Hoehe), Draehte gerissen
        cx = L * rng.uniform(0.25, 0.75); cy = rng.uniform(0.55, 0.85); rx, ry = rng.uniform(0.45, 0.7), rng.uniform(0.3, 0.45)
        tief = 0.11 if zust == "beschaedigt" else 0.18
        def dz(x, y):
            r = math.hypot((x - cx) / rx, (y - cy) / ry); return -tief * max(0.0, 1 - r) ** 1.6
        dz.bereich = (cx - rx, cx + rx, cy - ry, cy + ry)       # nur hier fein unterteilen (Dateigroesse)
        risse = {round(k, 3) for k in rng.uniform(0, 1, 40)}
        def schnitt(x, y):
            r = math.hypot((x - cx) / rx, (y - cy) / ry); return r < 0.45 and ((x * 37.0 + y * 3.0) % 1.0) < 0.55
    # Laufprofil unten (freitragend, 0,14 hoch) + Rahmen
    B.box(m["lack"], 0, L, yb, yb + 0.14, -0.045, 0.045, ch=0.004, col=False)
    for (a, b, c, e) in ((0, L, yt - RA, yt), (0, RA, yb + 0.14, yt - RA), (L - RA, L, yb + 0.14, yt - RA), (L * 0.5 - RA / 2, L * 0.5 + RA / 2, yb + 0.14, yt - RA)):
        B.box(m["lack"], a, b, c, e, -RA / 2, RA / 2, ch=0.004, col=False)
    B.cols.append(("box", (0.0, L, yb, yt, -0.05, 0.05)))
    fy0, fy1 = yb + 0.14, yt - RA
    felder = [(RA, L * 0.5 - RA / 2), (L * 0.5 + RA / 2, L - RA)]
    if m["art"] == "matte":         # Doppelstabmatte 6/5/6: senkrechte 5 mm im Raster 50, waagerechte Doppelstaebe 6 mm alle 200
        for (a, b) in felder:
            n = int((b - a) / 0.05)
            ny_ = max(1, int((fy1 - fy0) / 0.1)) if zust in ("beschaedigt", "zerstoert") else 1
            for k in range(n + 1):
                x = a + (b - a) * k / n
                br = getattr(dz, "bereich", None)
                if br and br[0] <= x <= br[1]: ys = np.unique(np.concatenate(([fy0, fy1], np.linspace(max(fy0, br[2]), min(fy1, br[3]), 9))))
                else: ys = np.array([fy0, fy1])
                for j in range(len(ys) - 1):
                    ym = (ys[j] + ys[j + 1]) / 2
                    if schnitt(x, ym): continue
                    B.tube(m["lack"], (x, ys[j], dz(x, ys[j])), (x, ys[j + 1], dz(x, ys[j + 1])), 0.0025, segs=5, caps=False, col=False)
            yy = fy0 + 0.05
            while yy < fy1 - 0.03:
                br = getattr(dz, "bereich", None)
                if br and br[2] <= yy <= br[3] and br[1] > a and br[0] < b: xs_ = np.unique(np.concatenate(([a, b], np.linspace(max(a, br[0]), min(b, br[1]), 9))))
                else: xs_ = np.array([a, b])
                for s in (1, -1):
                    for j in range(len(xs_) - 1):
                        if schnitt((xs_[j] + xs_[j + 1]) / 2, yy + 0.013): continue
                        B.tube(m["lack"], (xs_[j], yy, s * 0.0055 + dz(xs_[j], yy)), (xs_[j + 1], yy, s * 0.0055 + dz(xs_[j + 1], yy)), 0.003, segs=5, caps=False, col=False)
                yy += 0.2
    else:                            # Blechfuellung vorn und hinten (Sichtschutz), Wellen senkrecht
        amp = 0.009 if m["art"] == "welle" else 0.02; per = 0.0762 if m["art"] == "welle" else 0.2
        for (a, b) in felder:
            br = getattr(dz, "bereich", None)
            if m["art"] == "welle": prof = lambda x: amp * math.sin(2 * math.pi * x / per)
            else: prof = lambda x: amp * (1.0 if ((x / per) % 1.0) < 0.35 else -1.0) * 0.5 + amp * 0.5
            baender = [(a, b, False)]          # nur im Dellenbereich viele Zeilen (Dateigroesse), sonst 2 Zeilen je Band
            if br and br[1] > a and br[0] < b:
                q0, q1 = max(a, br[0]), min(b, br[1]); baender = [(a, q0, False), (q0, q1, True), (q1, b, False)]
            for (ba, bb, dicht) in baender:
                if bb - ba < 0.01: continue
                nu = max(2, int((bb - ba) / per * 8)); xs = np.linspace(ba, bb, nu + 1)
                ys = np.unique(np.concatenate(([fy0, fy1], np.linspace(max(fy0, br[2]), min(fy1, br[3]), 14)))) if dicht else np.array([fy0, fy1])
                for s in (1, -1):
                    P = [[(x, y, s * (0.012 + prof(x)) + dz(x, y)) for x in xs] for y in ys]
                    UV = [[(x * m["fuell"].uv * s, -y * m["fuell"].uv) for x in xs] for y in ys]
                    B.gitter(m["fuell"], P, UV, hint=np.array([0, 0, s * 1.0]))
    # Hinweisschild "Einfahrt freihalten" aussen auf dem linken Feld (Blechtafel mit Schild, folgt grob der Delle)
    sx0, sx1, sy0, sy1 = L * 0.25 - 0.2, L * 0.25 + 0.2, 1.12, 1.42
    zs = 0.034 + dz(L * 0.25, 1.27)
    B.box(m["zink"], sx0 - 0.005, sx1 + 0.005, sy0 - 0.005, sy1 + 0.005, zs - 0.003, zs, ch=0.001, col=False)
    sm = schild_einfahrt(zust)
    B.tri(sm, (sx0, sy0, zs + 0.0006), (sx1, sy0, zs + 0.0006), (sx1, sy1, zs + 0.0006), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 1), (1, 0)])
    B.tri(sm, (sx0, sy0, zs + 0.0006), (sx1, sy1, zs + 0.0006), (sx0, sy1, zs + 0.0006), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 0), (0, 0)])
    for yh in (sy0 + 0.04, sy1 - 0.04):                                     # Halteschellen am Rahmen/Riegel
        B.box(m["zink"], sx0 - 0.03, sx0 + 0.02, yh - 0.012, yh + 0.012, zs - 0.03, zs + 0.004, ch=0.002, col=False)
        B.box(m["zink"], sx1 - 0.02, sx1 + 0.03, yh - 0.012, yh + 0.012, zs - 0.03, zs + 0.004, ch=0.002, col=False)
    # Schliessbolzen / Griff an der Schliesskante, Warnmarkierung
    B.box(m["zink"], L - 0.02, L + 0.03, 1.0, 1.08, -0.02, 0.02, ch=0.004, col=False)
    for s in (1, -1):
        B.tube(m["zink"], (L - 0.25, 1.05, s * 0.03), (L - 0.25, 1.05, s * 0.07), 0.01, segs=8, col=False)
        B.tube(m["zink"], (L - 0.25, 1.05, s * 0.07), (L - 0.45, 1.05, s * 0.07), 0.01, segs=8, col=False)
        B.box(m["gelb"], L - RA, L, yb, yb + 0.14, s * 0.045, s * 0.046, ch=0.0, col=False)


def baue(v, w, lage, zust, out):
    zc = LAGEN[lage]
    nm = "ls_block_hoftor_schiebe_%s_%dx2_%s%s" % (v, w, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(w * 31 + len(v) * 7 + len(lage) + len(zust))
    m = mats(v, zust); R = Mesh(); B = Mesh()
    xl, xr = -w / 2, w / 2
    # Fangpfosten rechts, Fuehrungspfosten links (beide auf Beton-Fussplatte), Rollenbock links unten
    for x0 in (xr - PF, xl):
        R.box(m["lack"], x0, x0 + PF, 0.0, H, zc - PF / 2, zc + PF / 2, ch=0.004)
        R.box(m["lack"], x0 - 0.002, x0 + PF + 0.002, H - 0.004, H + 0.004, zc - PF / 2 - 0.002, zc + PF / 2 + 0.002, ch=0.002, col=False)   # Kappe
        R.box(m["beton"], x0 - 0.06, x0 + PF + 0.06, -0.01, 0.025, zc - 0.11, zc + 0.11, ch=0.008, col=False)
    R.box(m["zink"], xr - PF - 0.05, xr - PF, 0.9, 1.2, zc - 0.06, zc + 0.06, ch=0.004, col=False)                 # Fangtasche
    for xx in (xl + PF + 0.05, xl + PF + 0.55):                                                                  # Rollenboecke
        R.box(m["zink"], xx - 0.08, xx + 0.08, 0.0, Y0 + 0.02, zc - 0.11, zc + 0.11, ch=0.004)
        for s in (1, -1):
            R.tube(m["rolle"], (xx - 0.05, Y0 + 0.035, zc + s * 0.058), (xx - 0.05, Y0 + 0.035, zc + s * 0.07), 0.03, segs=12, col=False)
            R.tube(m["rolle"], (xx + 0.05, Y0 + 0.035, zc + s * 0.058), (xx + 0.05, Y0 + 0.035, zc + s * 0.07), 0.03, segs=12, col=False)
    for s in (1, -1):                                                                                             # obere Fuehrungsrollen am Pfosten
        R.tube(m["rolle"], (xl + PF + 0.02, H - 0.25, zc + s * 0.045), (xl + PF + 0.02, H - 0.08, zc + s * 0.045), 0.022, segs=12, col=False)
    L = w - 2 * PF - 0.02
    fluegel(B, m, L, zust, rng)
    x0b = xl + PF + 0.01
    extras = dict(block_masse=[w, 2, 1], lage=lage, zustand=zust, variante=v, bauart="freitragend", oeffnung_licht=[round(L, 3), round(H - Y0, 3)],
                  fahrweg_x=round(-L, 3), hinweis="Fluegel faehrt beim Oeffnen um fahrweg_x nach -x in die Nachbarzellen (Zaun/frei)",
                  quellen=["Poly Haven CC0: blue_metal_plate, metal_plate_02, corrugated_iron_02, rusty_corrugated_iron, container_side, rusty_metal_02, concrete"])
    if zust in ("beschaedigt", "zerstoert"):     # Fuellung eingedrueckt: Fluegel leicht verwunden (Schliessende vorgedrueckt)
        k = 0.07 if zust == "beschaedigt" else 0.14
        for d in B.prims.values():
            P = np.array(d["P"]); P[:, 2] += k * (P[:, 0] / L) ** 2 * np.sin(np.pi * np.clip((P[:, 1] - Y0) / (H - Y0), 0, 1)); d["P"] = [tuple(p) for p in P]
    if zust == "zerstoert":
        # angefahren: Fluegel aus Fangtasche und Rollenbock gedrueckt, Schliessende abgesackt und liegt auf, nach innen verdreht und angelehnt
        sack = math.radians(rng.uniform(4.5, 7.0)); yaw0 = math.radians(rng.uniform(8, 14)); lean0 = math.radians(rng.uniform(5, 9))
        sg = 1.0 if zc >= 0 else -1.0                                       # zur Zellmitte hin verdrehen/anlehnen
        B0 = copy.deepcopy(B)
        for f in (1.0, 0.8, 0.65, 0.5, 0.4, 0.3, 0.22, 0.15, 0.1, 0.05):      # Neigung so weit zuruecknehmen, dass alles in der Zelle bleibt (Lord 14:07)
            B = copy.deepcopy(B0); yaw, lean = sg * yaw0 * f, sg * lean0 * f
            Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])
            Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])     # Schliessende nach innen
            Rx = np.array([[1, 0, 0], [0, math.cos(-lean), -math.sin(-lean)], [0, math.sin(-lean), math.cos(-lean)]])
            mk = ({}, 0); B.xform(mk, Rx @ Ry @ Rz, (x0b + 0.15, 0.0, zc))
            lo = min(p[1] for d in B.prims.values() for p in d["P"]); B.xform(mk, None, (0, -lo, 0))
            zs_ = [p[2] for d in B.prims.values() for p in d["P"]]
            if min(zs_) >= -0.5 + 0.012 and max(zs_) <= 0.5 - 0.012: break
        for k_, d in B.prims.items():
            if k_ in R.prims:
                o = len(R.prims[k_]["P"])
                for key in ("P", "N", "T", "C", "S"): R.prims[k_].setdefault(key, []).extend(d.get(key, []))
                R.prims[k_]["I"].extend([i + o for i in d["I"]])
            else: R.prims[k_] = d
        R.cols.extend(B.cols)
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[]))
    T = 2.5 + 0.4 * w
    ks = [0.0, 0.15, 0.5, 0.85, 1.0]
    sm = [(1 - math.cos(math.pi * k)) / 2 for k in ks]
    vals = [(x0b - L * s, 0.0, zc) for s in sm]
    anims = [dict(name="open", node="blatt", path="translation", times=[k * T for k in ks], values=vals),
             dict(name="close", node="blatt", path="translation", times=[k * T for k in ks], values=vals[::-1])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts={"blatt": B}, part_t={"blatt": [x0b, 0.0, zc]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, braucht_strom=False, strom_fallback="keiner", verbrauch_w=0))


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); gs = [int(g.split("x")[0]) for g in _arg(3, ["%dx2" % g for g in GROESSEN])]; ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE)
    log = []
    for v in vs:
        for w in gs:
            for l in ls:
                for z in zs:
                    r = baue(v, w, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p33_log.json"), "w"), indent=1)
