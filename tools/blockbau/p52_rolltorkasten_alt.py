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
T = 0.375; Y0, Y1 = 0.40, 1.02
ZC = {"mitte": 0.0275, "vorn": 0.5 - 0.005 - T / 2, "hinten": -0.5 + 0.005 + T / 2}   # mitte wie alt (z -0,16..0,215)


def mats(zust):
    r = {"heil": 0.34, "verwittert": 0.5, "beschaedigt": 0.55, "zerstoert": 0.7}[zust]
    # Originaltextur (CC0, Welle 16: ls_stahl_anthrazit = alu_profil_anthrazit_pulverlack) genau weiterverwendet (Lord 16.12. 20:04);
    # die orangen Rauschflecken des alten Spiels -> Scan-Rost (rusty_metal_02) als grosse Flecken
    return dict(blech=PH.mat("alu_profil_anthrazit_pulverlack", 2.0, name="ls_kasten_alt_blech_%s" % zust, n=1024, rost_von="rusty_metal_02", rost=1.0, rost_fein=1, rost_ton=0.8, rost_flecken=r * 0.4, saat=w, rost_farbe=(1.0, 0.72, 0.5)),
                kopf=PH.mat("alu_profil_anthrazit_pulverlack", 1.0, name="ls_kasten_alt_kopf_%s" % zust, n=512, dunkel=0.9, rost_von="rusty_metal_02", rost=1.0, rost_fein=1, rost_ton=0.75, rost_flecken=r * 0.4, saat=w + 7, rost_farbe=(1.0, 0.72, 0.5)),
                zink=PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_kasten_alt_zink%s" % ("" if zust == "heil" else "_alt"), n=512),
                schraube=PH.farbe("ls_kasten_alt_schraube", (40, 40, 40), rough=0.5, metal=1.0),
                innen=PH.farbe("ls_kasten_alt_innen", (22, 22, 22), rough=0.9))


def baue(w, lage, zust, out, grund=False):
    nm = "ls_block_rolltor_kasten_%dx1" % w if grund else "ls_block_rolltor_kasten_%dx1_%s%s" % (w, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((w, lage, zust)).encode()))
    m = mats(zust); M = Mesh(); zc = ZC[lage]; z0, z1 = zc - T / 2, zc + T / 2; B = w / 2 - 0.004              # im Raster (alt 0,11 je Seite ueber die Zelle, Vorabpruefung Regel a)
    s = 1 if lage != "hinten" else -1              # Sichtseite (vorn = +z; hinten-Lage zeigt nach -z in den Raum davor)
    zf, zb = (z1, z0) if s > 0 else (z0, z1)
    yf = Y1 - 0.15                                 # Falz: oberes Viertel
    kaputt = zust == "zerstoert"; delle = zust in ("beschaedigt", "zerstoert")
    # Korpus: Rueckwand, Boden, Deckel (leicht nach vorn geneigt), Front in zwei Feldern (unteres Feld mit Delle/Abriss)
    M.box(m["kopf"], -B + 0.02, B - 0.02, Y0, Y1 - 0.02, min(zb, zb - s * 0.0), max(zb, zb + s * 0.012), ch=0.002)
    M.box(m["blech"], -B + 0.02, B - 0.02, Y0, Y0 + 0.012, z0 + 0.01, z1 - 0.01, ch=0.002)
    M.box(m["blech"], -B + 0.02, B - 0.02, Y1 - 0.025, Y1, z0, z1, ch=0.004)                                  # Deckel
    M.box(m["zink"], -B + 0.02, B - 0.02, Y1 - 0.03, Y1 + 0.0, min(zf, zf - s * 0.02), max(zf, zf - s * 0.02) + 0.0, ch=0.003)  # verzinkter Abkantstreifen oben vorn
    M.box(m["blech"], -B + 0.02, B - 0.02, yf + 0.004, Y1 - 0.03, min(zf, zf - s * 0.012), max(zf, zf - s * 0.012), ch=0.002)   # oberes Feld
    M.box(m["zink"], -B + 0.02, B - 0.02, yf - 0.004, yf + 0.004, min(zf, zf + s * 0.003), max(zf, zf + s * 0.003) - 0.0, ch=0.0, col=False)  # Falz
    # unteres Frontfeld: Gitter mit Delle (beschaedigt) bzw. abgerissen und heruntergebogen (zerstoert, bleibt in der Zelle)
    nu, nv = max(8, int(w * 6)), 8
    xs = np.linspace(-B + 0.02, B - 0.02, nu); ys = np.linspace(Y0 + 0.012, yf - 0.004, nv)
    dx, dr = rng.uniform(-B * 0.5, B * 0.5), rng.uniform(0.25, 0.45)
    P = []; UV = []
    for y in ys:
        row = []; ru = []
        for x in xs:
            d = 0.0; aus = 0.0                                                                   # d: Delle nach innen, aus: aufgebogen nach aussen
            if delle: d = (0.035 if kaputt else 0.022) * math.exp(-((x - dx) ** 2 + (y - (Y0 + 0.2)) ** 2) / (2 * dr * dr))
            if kaputt and x > B * 0.35:                                                       # rechtes Ende aufgerissen, Unterkante nach aussen gebogen
                f = (x - B * 0.35) / (B * 0.65); aus = 0.16 * f * f * (1 - (y - Y0) / (yf - Y0))
            row.append((x, y, zf - s * 0.012 - s * d + s * aus))
            ru.append((x, y))
        P.append(row); UV.append(ru)
    M.gitter(m["blech"], P, UV, hint=np.array((0, 0, float(s))))
    M.cols.append(("box", (-B + 0.02, B - 0.02, Y0, yf, min(zf, zf - s * 0.012), max(zf, zf - s * 0.012))))
    # Kopfplatten (seitlich, etwas groesser) + Konsolenwinkel
    for sx in (-1, 1):
        M.box(m["kopf"], sx * B - (0.02 if sx > 0 else 0), sx * B + (0.0 if sx > 0 else 0.02), Y0 - 0.005, Y1 + 0.004, z0, z1, ch=0.004)
        M.box(m["zink"], sx * (B - 0.06) - 0.025, sx * (B - 0.06) + 0.025, Y0 - 0.005, Y0 + 0.006, zc - 0.12, zc + 0.12, ch=0.002, col=False)
    # Schraubenkoepfe in der Front (Raster 0,5 m, zwei Reihen) + Revisionsdeckel mittig
    for x in np.arange(-B + 0.12, B - 0.08, 0.5):
        for y in (Y0 + 0.04, yf + 0.06):
            if kaputt and x > B * 0.35 and y < yf: continue
            M.tube(m["schraube"], (x, y, zf - s * 0.012), (x, y, zf + s * 0.002), 0.008, segs=8, col=False)
    M.box(m["kopf"], -0.18, 0.18, Y0 + 0.08, Y0 + 0.3, min(zf, zf + s * 0.004), max(zf, zf + s * 0.004), ch=0.002, col=False)
    for (x, y) in ((-0.16, Y0 + 0.1), (0.16, Y0 + 0.1), (-0.16, Y0 + 0.28), (0.16, Y0 + 0.28)):
        M.tube(m["schraube"], (x, y, zf + s * 0.004), (x, y, zf + s * 0.008), 0.006, segs=6, col=False)
    if kaputt:                                                                                 # Wickelwelle sichtbar hinter dem Riss
        M.tube(m["innen"], (B * 0.2, Y0 + 0.28, zc), (B - 0.03, Y0 + 0.28, zc), 0.07, segs=16, col=False)
    M.einpassen((-B, 0.0, -0.5), (B, 1.0 + 0.03, 0.5), rand=0.004)
    extras = dict(funktion="statisch", block_masse=[w, 1, 1], lage=lage, zustand=zust, variante="alt", remaster_von_alt=True,
                  alt_masse_m=[round(w + 0.22, 2), 0.62, T], passt_zu="ls_block_rolltor_%dx*" % w, braucht_strom=False, strom_fallback="keiner", verbrauch_w=0,
                  strom_info="Antrieb im Kasten, Strom/Kurbel zaehlen beim Rolltor-Block",
                  textur_quelle="cc0:alu_profil_anthrazit_pulverlack+stahl_verzinkt_rostadern (Original), Rost cc0:rusty_metal_02",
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
