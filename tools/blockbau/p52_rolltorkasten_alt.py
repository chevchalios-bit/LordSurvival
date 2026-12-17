"""P52 Rolltorkasten im ALTEN Look, aufgewertet (Audit A7, BB1 16.12. 19:44; Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10";
Skill ls-block-remaster; Master v19 Kap. 04d / S23 Tankstelle). Vorlage alt_referenz/ls_block_rolltor_kasten_4x1_mitte.jpg.
Merkmalliste Original (block_katalog/tore_bb2/MERKMALE_rolltorkasten.md): langer Blechkasten B (w+0,22) x H 0,62 x T 0,375, Unterkante 0,40;
dunkles Navy-Anthrazit fleckig; obere Abdeckung mit Kante und blankem verzinktem Streifen vorn oben; Falz-/Stossfuge im oberen Viertel;
Schraubenkoepfe in der Front; seitliche Kopfplatten; Rostflecken (alt orange Rauschflecken -> jetzt Scan-Rost wie Rolltor p51).
IDs (alt, Masse bleiben): ls_block_rolltor_kasten_<w>x1 (= mitte heil) und ..._<mitte|vorn|hinten>[_zustand]. Statisch."""
import os, sys, json, zlib, math
import numpy as np
import phmat as PH
from glbbau import Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p52"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
BREITEN = [3, 4, 5, 7]
LAGEN = ["mitte", "vorn", "hinten"]
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
KF = 2.2                     # Kachel Frontblech in m (Originalwolken seltener/groesser)
T = 0.375; Y0, Y1 = 0.0, 0.62   # direkt auf der Torkante (BB1 17.12.: alt Unterkante 0,40 liess 0,40 m Luecke zum Rolltor)
ZC = {"mitte": 0.0275, "vorn": 0.5 - 0.005 - T / 2, "hinten": -0.5 + 0.005 + T / 2}   # mitte wie alt (z -0,16..0,215)


def mats(zust, w=4):
    r = {"heil": 0.34, "verwittert": 0.5, "beschaedigt": 0.55, "zerstoert": 0.7}[zust]
    # Originaltexturen (CC0, Welle 16) GENAU weiterverwendet (Lord 16.12. 20:04): Frontblech = ls_stahl_verzinkt = stahl_verzinkt_rostadern
    # (die orange-braunen Flecken SIND diese Textur), Korpus/Kopfplatten = ls_stahl_anthrazit = alu_profil_anthrazit_pulverlack. Kachel 1 m wie alt.
    extra = {"heil": 0.0, "verwittert": 0.25, "beschaedigt": 0.35, "zerstoert": 0.5}[zust]   # Zustandsrost als feiner Schleier, KEINE gestempelten Flecken (Pruefstelle 17.12.)
    rk = dict(rost_von="rusty_metal_02", rost=extra, rost_fein=2, rost_ton=0.6) if extra else {}
    return dict(blech=PH.mat("stahl_verzinkt_rostadern_hq", KF, name="ls_kasten_alt_front_%s" % zust, n=2048, saat=w, flach=0.15, dunkel=1.15, **rk),   # Originalwolken bleiben (Charakter), Kachel 2,2 m: seltener und groesser; Lage je Block per saat
                kopf=PH.mat("alu_profil_anthrazit_pulverlack_hq", 1.0, name="ls_kasten_alt_korpus_%s" % zust, n=2048, saat=w + 7, flach=0.35, dunkel=1.2, grau=0.6, **rk),
                zink=PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_kasten_alt_zink", n=512, grau=1.0, dunkel=1.5),
                schraube=PH.farbe("ls_kasten_alt_schraube", (40, 40, 40), rough=0.5, metal=1.0),
                innen=PH.farbe("ls_kasten_alt_innen", (22, 22, 22), rough=0.9))


def baue(w, lage, zust, out, grund=False):
    nm = "ls_block_rolltor_kasten_%dx1" % w if grund else "ls_block_rolltor_kasten_%dx1_%s%s" % (w, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((w, lage, zust)).encode()))
    m = mats(zust, w); M = Mesh(); zc = ZC[lage]; z0, z1 = zc - T / 2, zc + T / 2; B = w / 2 - 0.004              # im Raster (alt 0,11 je Seite ueber die Zelle, Vorabpruefung Regel a)
    s = 1 if lage != "hinten" else -1              # Sichtseite (vorn = +z; hinten-Lage zeigt nach -z in den Raum davor)
    zf, zb = (z1, z0) if s > 0 else (z0, z1)
    yf = Y1 - 0.15                                 # Falz: oberes Viertel
    kaputt = zust == "zerstoert"; delle = zust in ("beschaedigt", "zerstoert")
    # Korpus: Rueckwand, Boden, Deckel (leicht nach vorn geneigt), Front in zwei Feldern (unteres Feld mit Delle/Abriss)
    M.box(m["kopf"], -B + 0.02, B - 0.02, Y0, Y1 - 0.02, min(zb, zb - s * 0.0), max(zb, zb + s * 0.012), ch=0.002)
    M.box(m["kopf"], -B + 0.02, B - 0.02, Y0, Y0 + 0.012, z0 + 0.01, z1 - 0.01, ch=0.002)
    M.box(m["kopf"], -B, B, Y1 - 0.025, Y1, z0, z1, ch=0.004)                                                # Deckel bis ueber die Kopfplatten (kein Spalt)
    M.box(m["zink"], -B + 0.02, B - 0.02, Y1 - 0.03, Y1 + 0.0, min(zf, zf - s * 0.02), max(zf, zf - s * 0.02) + 0.0, ch=0.003)  # verzinkter Abkantstreifen oben vorn
    M.box(m["blech"], -B + 0.02, B - 0.02, yf + 0.004, Y1 - 0.03, min(zf, zf - s * 0.012), max(zf, zf - s * 0.012), ch=0.002)   # oberes Feld
    M.box(m["zink"], -B + 0.02, B - 0.02, yf - 0.004, yf + 0.004, min(zf, zf + s * 0.003), max(zf, zf + s * 0.003) - 0.0, ch=0.0, col=False)  # Falz
    # unteres Frontfeld: Gitter mit Delle (beschaedigt) bzw. abgerissen und heruntergebogen (zerstoert, bleibt in der Zelle)
    nu, nv = max(8, int(w * 6)), 8
    xr0, xr1 = B * 0.5, B * 0.78                                                                # zerstoert: Frontfeld dazwischen herausgerissen (Loch, BB1 17.12. "5x1 zeigt keinen Schaden")
    xs = np.linspace(-B + 0.02, B - 0.02 if not kaputt else xr0, nu); ys = np.linspace(Y0 + 0.012, yf - 0.004, nv)
    beulen = [] if not delle else [(rng.uniform(-B * 0.6, B * 0.3), rng.uniform(Y0 + 0.1, yf - 0.1), rng.uniform(0.12, 0.3), rng.uniform(0.02, 0.035))
                                   for _ in range(1 if not kaputt else 3)]
    if kaputt: beulen.append((rng.uniform(-B * 0.3, 0.0), Y0 + 0.22, 0.4, 0.06))              # eingedrueckte Front
    uoff = float(rng.uniform(0, 2.2)); P = []; UV = []                                 # Wolkenlage je Block verschieden
    for y in ys:
        row = []; ru = []
        for x in xs:
            d = 0.0; aus = 0.0                                                                   # d: Delle nach innen, aus: aufgebogen nach aussen
            for (bx, by, br, bt) in beulen:
                d += bt * math.exp(-((x - bx) ** 2 + (y - by) ** 2) / (2 * br * br))
            if kaputt and x > B * 0.3:                                                        # Rissrand nach aussen gebogen, Unterkante gezackt
                f = (x - B * 0.3) / (xr0 - B * 0.3); aus = 0.08 * f * f * (1 - (y - Y0) / (yf - Y0)) + 0.01 * math.sin(y * 57 + x * 13)
            xx = x
            if kaputt and abs(x - xr0) < 1e-6:                                                 # gezackte Risskante
                xx = xr0 - 0.07 * abs(math.sin(y * 31 + 1.3)) - 0.04 * abs(math.sin(y * 73)); aus += 0.03
            row.append((xx, y, zf - s * 0.012 - s * d + s * aus))
            ru.append(((x + uoff) / KF, y / KF))   # gitter nimmt UV roh: Kachelmass selbst anwenden
        P.append(row); UV.append(ru)
    M.gitter(m["blech"], P, UV, hint=np.array((0, 0, float(s))))
    if kaputt:                                                                                 # abgerissener Rest am rechten Ende: nach aussen aufgebogen, haengt nur oben am Falz
        xs2 = np.linspace(xr1, B - 0.02, 6); P2 = []; U2 = []
        for y in ys:
            t = 1 - (y - Y0) / (yf - Y0); row = []; ru = []
            for x in xs2:
                xx = x + (0.06 * abs(math.sin(y * 29 + 0.7)) + 0.03 * abs(math.sin(y * 67)) if abs(x - xr1) < 1e-6 else 0.0)   # gezackte Risskante
                row.append((xx, y + 0.04 * t * t, zf - s * 0.012 + s * (0.16 * t * t + 0.03 * t * math.sin(x * 21 + y * 9)))); ru.append(((xx + uoff) / KF, y / KF))
            P2.append(row); U2.append(ru)
        M.gitter(m["blech"], P2, U2, hint=np.array((0, 0, float(s))))
        # Lochraender (Pruefstelle 17.12.): oben eingerissener Blechlappen, unten Restblech nach innen gedrueckt, beide gezackt
        xs3 = np.linspace(xr0 - 0.04, xr1 + 0.04, 14)
        for oben in (True, False):
            P3 = []; U3 = []
            for k in range(4):
                t = k / 3.0; row = []; ru = []
                for i, x in enumerate(xs3):
                    jag = 0.05 + 0.05 * abs(math.sin(x * 37 + (1.1 if oben else 2.3))) + 0.03 * abs(math.sin(x * 91))
                    if oben: y = yf - 0.004 - jag * t; z = zf - s * 0.012 + s * 0.04 * t * t
                    else: y = Y0 + 0.012 + jag * t; z = zf - s * 0.012 - s * 0.07 * t ** 1.5
                    row.append((x, y, z)); ru.append(((x + uoff) / KF, y / KF))
                P3.append(row if oben else row); U3.append(ru)
            if oben: P3 = P3[::-1]; U3 = U3[::-1]
            M.gitter(m["blech"], P3, U3, hint=np.array((0, 0, float(s))))
        M.box(m["innen"], xr0, xr1, Y0 + 0.012, yf - 0.004, min(zb, zb + s * 0.014), max(zb, zb + s * 0.014), ch=0.0, col=False)   # dunkles Kasteninneres im Loch
    M.cols.append(("box", (-B + 0.02, B - 0.02, Y0, yf, min(zf, zf - s * 0.012), max(zf, zf - s * 0.012))))
    # Kopfplatten (seitlich, etwas groesser) + Konsolenwinkel
    for sx in (-1, 1):
        mk = M.mark()
        M.box(m["kopf"], sx * B - (0.02 if sx > 0 else 0), sx * B + (0.0 if sx > 0 else 0.02), Y0 - 0.005, Y1 + 0.004, z0, z1, ch=0.004)
        if kaputt and sx > 0:                                                                    # Kopfplatte am Rissende verbogen: oben abgerissen, nach vorn verdreht
            a = math.radians(14); R = np.array([[math.cos(a), 0, math.sin(a) * s], [0, 1, 0], [-math.sin(a) * s, 0, math.cos(a)]])
            piv = np.array((B, Y0, zb)); M.xform(mk, R, piv - R @ piv)
        M.box(m["zink"], sx * (B - 0.06) - 0.025, sx * (B - 0.06) + 0.025, Y0 - 0.005, Y0 + 0.006, zc - 0.12, zc + 0.12, ch=0.002, col=False)
    # Schraubenkoepfe in der Front (Raster 0,5 m, zwei Reihen) + Revisionsdeckel mittig
    for x in np.arange(-B + 0.12, B - 0.08, 0.5):
        for y in (Y0 + 0.04, yf + 0.06):
            if kaputt and x > B * 0.3 and y < yf: continue
            M.tube(m["schraube"], (x, y, zf - s * 0.012), (x, y, zf + s * 0.002), 0.008, segs=8, col=False)
    if w >= 5:                                                                                  # Revisionsdeckel nur bei langen Kaesten, klein und flach
        xr = -B * 0.55
        M.box(m["blech"], xr - 0.12, xr + 0.12, Y0 + 0.1, Y0 + 0.24, min(zf, zf + s * 0.002), max(zf, zf + s * 0.002), ch=0.001, col=False)
        for (x, y) in ((xr - 0.1, Y0 + 0.12), (xr + 0.1, Y0 + 0.12), (xr - 0.1, Y0 + 0.22), (xr + 0.1, Y0 + 0.22)):
            M.tube(m["schraube"], (x, y, zf + s * 0.002), (x, y, zf + s * 0.005), 0.005, segs=6, col=False)
    if kaputt:                                                                                 # Wickelwelle sichtbar hinter dem Riss
        M.tube(m["innen"], (B * 0.2, Y0 + 0.28, zc), (B - 0.03, Y0 + 0.28, zc), 0.07, segs=16, col=False)
    M.einpassen((-B, 0.0, -0.5), (B, 1.0 + 0.03, 0.5), rand=0.004)
    extras = dict(funktion="statisch", block_masse=[w, 1, 1], lage=lage, zustand=zust, variante="alt", remaster_von_alt=True,
                  alt_masse_m=[round(w + 0.22, 2), 0.62, T], passt_zu="ls_block_rolltor_%dx*" % w, braucht_strom=False, strom_fallback="keiner", verbrauch_w=0,
                  strom_info="Antrieb im Kasten, Strom/Kurbel zaehlen beim Rolltor-Block",
                  textur_quelle="cc0:stahl_verzinkt_rostadern+alu_profil_anthrazit_pulverlack (Original Welle 16, _hq = 2K-Fassung mit CC0-Feinkorn metal_plate_02), Zustandsrost cc0:rusty_metal_02",
                  quellen=["CC0 Originalsets gebaeude_texturen_pbr (alu_profil_anthrazit_pulverlack, stahl_verzinkt_rostadern)", "Poly Haven CC0: rusty_metal_02"])
    os.environ["LS_COLNAME"] = "-colonly"
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    for w in [int(x) for x in _arg(2, [str(b) for b in BREITEN])]:
        for l in _arg(3, LAGEN):
            for z in _arg(4, ZUSTAENDE):
                r = baue(w, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        log.append(baue(w, "mitte", "heil", OUT, grund=True))
    json.dump(log, open(os.path.join(OUT, "p52_log.json"), "w"), indent=1)
