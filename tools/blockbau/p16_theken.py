#!/usr/bin/env python3
"""P16 Theken Nachbau (AAA-Selbsttor): gleiche IDs wie P7, aber neue PBR-Texturen (pbr_tex.py: Fliese mit Fugen/Rissen, Klinker, Holzplanken, Sichtbeton,
Edelstahl, Terrazzo), Schrauben, Typenschild, Kantenschutz; Zustaende heil / verwittert / zerbrochen. Aufruf: python p16_theken.py [ausgabeordner]"""
import sys, os, json
import numpy as np
from glbbau import Mat, Mesh
import p7_familien as p7
import pbr_tex as T
OUT = next((a for a in sys.argv[1:] if os.sep in a or "/" in a), r"I:\LordSurvival\_neue_bloecke\welle32_theken\glb")
p7.OUT = OUT; os.makedirs(OUT, exist_ok=True)
def mat(name, tex, tint=None, **kw): return Mat(name, name, custom=tex, metal=kw.get("metal", 1.0), rough=1.0, double=kw.get("double", False))
def satz(zust):
    v = zust == "verwittert"; s = 40 if v else 0
    return dict(
        fliese_beige=mat("ls_fliese_beige_" + zust, T.fliesen((196, 182, 144) if v else (222, 214, 190), seed=11 + s, schmutz=0.9 if v else 0.35, risse=0.9 if v else 0.2)),
        fliese_weiss=mat("ls_fliese_weiss_" + zust, T.fliesen((196, 200, 188) if v else (232, 234, 232), seed=12 + s, fuge=(105, 110, 100), schmutz=0.95 if v else 0.3, risse=1.0 if v else 0.15)),
        klinker=mat("ls_klinker_" + zust, T.klinker(seed=13 + s, schmutz=0.95 if v else 0.35)),
        holz=mat("ls_holz_" + zust, T.holz((66, 40, 24) if v else (92, 56, 32), seed=14 + s, abrieb=0.95 if v else 0.35)),
        rahmen_weiss=mat('ls_lack_creme_' + zust, T.lackblech((200, 196, 176) if not v else (168, 160, 128), seed=21 + s, wear=0.95 if v else 0.3, rost=0.8 if v else 0.1, metal=0.2)),
        rahmen_stahl=mat('ls_stahl_dunkel_' + zust, T.lackblech((52, 56, 60), seed=22 + s, wear=0.95 if v else 0.4, rost=0.95 if v else 0.3)),
        holz_hell=mat("ls_holz_hell_" + zust, T.holz((150, 108, 66), seed=15 + s, planken=4, abrieb=0.95 if v else 0.3)),
        beton=mat("ls_beton_" + zust, T.beton((112, 108, 100) if v else (140, 138, 132), seed=16 + s, rost=0.9 if v else 0.35)),
        blech=mat("ls_blech_grau_" + zust, T.lackblech((84, 96, 108), seed=17 + s, wear=0.95 if v else 0.35, rost=0.95 if v else 0.25)),
        edel=mat("ls_edelstahl_" + zust, T.edelstahl(seed=18 + s, schmutz=0.9 if v else 0.3)),
        terrazzo=mat("ls_terrazzo_" + zust, T.terrazzo(seed=19 + s)),
        marmor=mat("ls_marmor_" + zust, T.terrazzo((205, 202, 196), seed=20 + s)))
def stile(z):
    s = satz(z)
    return {"baeckerei_glas": dict(korpus=s["fliese_beige"], platte=s["terrazzo"], aufsatz="glas", hoehe=1.1),
            "apotheke_hv": dict(korpus=s["holz"], platte=s["marmor"], aufsatz="glas_niedrig", hoehe=1.0),
            "bank_panzerglas": dict(korpus=s["blech"], platte=s["holz_hell"], aufsatz="panzer", hoehe=1.05),
            "metzger_vitrine": dict(korpus=s["fliese_weiss"], platte=s["edel"], aufsatz="glas", hoehe=1.05),
            "kasse": dict(korpus=s["klinker"], platte=s["holz"], aufsatz="keiner", hoehe=1.0),
            "annahme": dict(korpus=s["beton"], platte=s["edel"], aufsatz="keiner", hoehe=1.1)}
SCHR = Mat("ls_schraube_blank", "stahl", custom=T.edelstahl(seed=77, schmutz=0.6), metal=1.0, rough=1.0)

import p2_ausstattung as p2
PREIS = Mat("ls_preisschild", "preis", custom=p2.flach_textur((236, 230, 196), ("1,20",), (30, 30, 30), (60, 60, 60), W=256, H=128, verwittert=True, seed=3), metal=0.0, rough=1.0)
SCHWARZ = Mat("ls_innenraum_dunkel", "innen", custom=p2.flach_textur((22, 22, 24), (), (0, 0, 0), None, W=64, H=64, verwittert=True, seed=5), metal=0.0, rough=1.0)
DMG = {"mode": None}
def _details(name, m, lo, hi, h):
    """Tuerspalt, Scharniere, Preisschilder, Kassenschublade, Abtropfblech; Beschaedigung als Geometrie (fehlende Tuer, Dellen, abgebrochene Ecke)."""
    sty = next((k for k in p7.STILE if k in name), None)
    if sty is None or "klappe" in name or "ecke" in name: return
    T0 = 0.7; zf = T0 + 0.02
    # Tuerspalt (dunkler Streifen in der Mitte) und Scharniere an den Aussenkanten der Tueren
    m.box(SCHWARZ, -0.012, 0.012, 0.2, h - 0.12, T0 + 0.012, T0 + 0.022, ch=0.0, col=False)
    for x, d in ((-0.43, 1), (0.43, -1)):
        for y in (0.28, h - 0.2):
            m.tube(SCHR, (x, y - 0.035, zf + 0.004), (x, y + 0.035, zf + 0.004), 0.009, segs=8, col=False)
            m.box(SCHR, x - 0.006 * d, x + 0.02 * d, y - 0.022, y + 0.022, zf, zf + 0.003, ch=0.001, col=False)
    # Preisschildhalter an der Plattenvorderkante (zwei schraege Schilder)
    for x, a in ((-0.3, 0.12), (0.18, -0.1)):
        mk = m.mark(); m.box(PREIS, -0.045, 0.045, 0.0, 0.05, 0.0, 0.004, ch=0.0005, col=False); m.xform(mk, p2.rot_x(-0.35), (x, h + 0.005, T0 + 0.07))
    if sty == "kasse":   # Kassenschublade oben (herausgezogen ein Stueck) mit Griff
        m.box(SCHR, -0.4, 0.4, h - 0.27, h - 0.215, T0 + 0.02, T0 + 0.04, ch=0.003, col=False)
        m.tube(SCHR, (-0.1, h - 0.243, T0 + 0.06), (0.1, h - 0.243, T0 + 0.06), 0.008, segs=8, col=False)
        for gx in (-0.1, 0.1): m.tube(SCHR, (gx, h - 0.243, T0 + 0.04), (gx, h - 0.243, T0 + 0.06), 0.006, segs=6, col=False)
    if sty in ("metzger_vitrine", "baeckerei_glas"):   # Abtropfblech mit Rillen auf der Platte
        m.box(SCHR, -0.42, 0.42, h + 0.001, h + 0.012, 0.15, 0.55, ch=0.003, col=False)
        for z in np.arange(0.18, 0.54, 0.05): m.box(SCHR, -0.4, 0.4, h + 0.012, h + 0.017, z, z + 0.012, ch=0.001, col=False)
    if sty == "apotheke_hv":   # Glasablage unten am Korpus (Handverkauf)
        m.box(SCHR, -0.44, 0.44, h - 0.16, h - 0.15, T0 + 0.02, T0 + 0.1, ch=0.002, col=False)
    if DMG["mode"] == "beschaedigt":
        m.box(SCHWARZ, -0.45, -0.02, 0.17, h - 0.15, zf - 0.005, zf + 0.012, ch=0.0, col=False)    # linke Tuer fehlt, Innenraum dunkel
        m.box(SCHR, -0.44, 0.44, 0.45, 0.47, 0.1, T0, ch=0.002, col=False)                          # Einlegeboden sichtbar
        mk = m.mark(); m.box(p7.HOLZ, 0.0, 0.40, 0.0, h - 0.3, 0.0, 0.022, ch=0.003, col=False)    # rechte Tuer haengt schief an einem Scharnier
        m.xform(mk, p2.rot_z(0.2), (-0.43 + 0.86, 0.2 + 0.4, zf + 0.03)) if False else m.xform(mk, p2.rot_y(-0.5), (0.44, 0.2, zf + 0.02))
        for x, y, w in ((0.2, 0.7, 0.12), (0.32, 0.35, 0.09)):                                       # Dellen als gekippte flache Schalen
            mk = m.mark(); m.box(SCHWARZ, -w / 2, w / 2, 0.0, w * 0.7, 0.0, 0.006, ch=0.002, col=False); m.xform(mk, p2.rot_x(0.25), (x, y, zf + 0.025))
        m.box(SCHWARZ, hi[0] - 0.12, hi[0] + 0.01, h - 0.16, h, T0 - 0.02, T0 + 0.08, ch=0.003, col=False)   # abgebrochene Ecke der Platte (Bruchfleck)
_orig_fertig = p7.fertig
def fertig(name, m, **kw):
    """Detail nachziehen: Schraubenreihen an den Fuellungs-/Plattenkanten, Typenschild, Fusskratzer. Bbox aus den Dreiecken."""
    pts = np.array([p for d in m.prims.values() for p in d["P"]]); lo, hi = pts.min(0), pts.max(0)
    ztop = hi[2] - (0.0 if "ecke" in name else 0.0)
    h = 1.0
    for st, d in p7.STILE.items():
        if st in name: h = d["hoehe"]
    if "klappe" in name: _orig_fertig(name, m, **kw); return
    # Schraubenkoepfe (Halbkugel ~ kurze Rohre) entlang der Sockel-/Rahmenkante an der Vorderseite
    z0 = 0.72
    for x in np.arange(lo[0] + 0.07, hi[0] - 0.05, 0.12)[:9]:
        for y in (0.16, h - 0.1):
            m.tube(SCHR, (x, y, z0 + 0.018), (x, y, z0 + 0.026), 0.006, segs=6, col=False)
    # Typenschild (Messing-Optik) rechts unten, Gravur durch Fasen angedeutet
    m.box(SCHR, hi[0] - 0.19, hi[0] - 0.05, 0.22, 0.27, z0 + 0.018, z0 + 0.021, ch=0.001, col=False)
    for dx in (0.01, 0.13):
        m.tube(SCHR, (hi[0] - 0.19 + dx, 0.245, z0 + 0.021), (hi[0] - 0.19 + dx, 0.245, z0 + 0.025), 0.004, segs=6, col=False)
    # Kratzer-/Trittleiste (Edelstahl) am Fuss
    m.box(SCHR, lo[0] + 0.02, hi[0] - 0.02, 0.1, 0.125, 0.69, 0.715, ch=0.002, col=False)
    _details(name, m, lo, hi, h)
    _orig_fertig(name, m, **kw)
p7.fertig = fertig
RAHMEN = {"baeckerei_glas": "rahmen_weiss", "apotheke_hv": "holz_hell", "bank_panzerglas": "rahmen_stahl", "metzger_vitrine": "edel", "kasse": "holz", "annahme": "rahmen_stahl"}
def bauen(zust, suf):
    p7.STILE.clear(); p7.STILE.update(stile(zust)); sat = satz(zust)
    for stil in p7.STILE:
        p7.HOLZ = p7.PUTZ_G = sat[RAHMEN[stil]]
        for f in ("gerade", "ecke", "ende", "klappe"):
            p7.theke(f"ls_block_theke_{stil}_{f}_1x1{suf}", stil, f)
        DMG["mode"] = "beschaedigt"; p7.theke(f"ls_block_theke_{stil}_gerade_1x1_beschaedigt{suf}", stil, "gerade"); DMG["mode"] = None
        if zust == "heil":
            p7.theke(f"ls_block_theke_{stil}_gerade_1x1_zerbrochen", stil, "gerade", "zerbrochen")
            p7.theke(f"ls_block_theke_{stil}_klappe_1x1_offen", stil, "klappe", "zerbrochen")
        else:
            p7.theke(f"ls_block_theke_{stil}_gerade_1x1_zerbrochen{suf}", stil, "gerade", "zerbrochen")
if __name__ == "__main__":
    bauen("heil", ""); bauen("verwittert", "_verwittert")
    print(len(p7.log), "Bloecke")
