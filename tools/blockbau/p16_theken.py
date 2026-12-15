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
_orig_fertig = p7.fertig
def fertig(name, m, **kw):
    """Detail nachziehen: Schraubenreihen an den Fuellungs-/Plattenkanten, Typenschild, Fusskratzer. Bbox aus den Dreiecken."""
    pts = np.array([p for d in m.prims.values() for p in d["P"]]); lo, hi = pts.min(0), pts.max(0)
    ztop = hi[2] - (0.0 if "ecke" in name else 0.0)
    h = 1.0
    for st, d in p7.STILE.items():
        if st in name: h = d["hoehe"]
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
    _orig_fertig(name, m, **kw)
p7.fertig = fertig
RAHMEN = {"baeckerei_glas": "rahmen_weiss", "apotheke_hv": "holz_hell", "bank_panzerglas": "rahmen_stahl", "metzger_vitrine": "edel", "kasse": "holz", "annahme": "rahmen_stahl"}
def bauen(zust, suf):
    p7.STILE.clear(); p7.STILE.update(stile(zust)); sat = satz(zust)
    for stil in p7.STILE:
        p7.HOLZ = p7.PUTZ_G = sat[RAHMEN[stil]]
        for f in ("gerade", "ecke", "ende", "klappe"):
            p7.theke(f"ls_block_theke_{stil}_{f}_1x1{suf}", stil, f)
        if zust == "heil":
            p7.theke(f"ls_block_theke_{stil}_gerade_1x1_zerbrochen", stil, "gerade", "zerbrochen")
            p7.theke(f"ls_block_theke_{stil}_klappe_1x1_offen", stil, "klappe", "zerbrochen")
        else:
            p7.theke(f"ls_block_theke_{stil}_gerade_1x1_zerbrochen{suf}", stil, "gerade", "zerbrochen")
if __name__ == "__main__":
    bauen("heil", ""); bauen("verwittert", "_verwittert")
    print(len(p7.log), "Bloecke")
