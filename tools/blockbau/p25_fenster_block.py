"""P25 Fensterfamilie als EIGENE Bloecke (Lord 15.12.: Fenster/Tueren/Tore nie Wandbloecke mit Oeffnung), Koordinator 16.12.:
unabhaengig vom Wandmaterial, Laibung als ein Slot `ls_laibung*`, den der Lader (WandsetStein.LaibungBelegen) beim Platzieren mit dem Material des
Nachbar-Wandblocks belegt (Klinker-Atlas mit Welt-Steinwahl, Stahlbeton-Schalung); ohne Nachbar bleibt Putz.
Block 1 m dick (z -0,5..0,5), Oeffnung 0,14 m Rand, Blendrahmen 6,5 cm bei z = 0,17 (ca. 1/3 der Wanddicke von aussen), Fensterbank aussen/innen im Laibungs-Slot.
IDs: ls_block_fenster_<holz|pvc>_<bauart>_<w>x1[_<zustand>]; 1x1: einfluegel, sprossen, oberlicht, fest; 2x1: zweifluegel, zweifluegel_sprossen, schiebe, fest.
Aufruf: python p25_fenster_block.py <ausgabeordner>"""
import os, sys, copy
import p22_fenster as F
import p24_fenster_wand as WD
import cc0mat as C
from glbbau import Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else r"E:\LordSurvival\_arbeit\wsb1"
ZOFF = 0.17


def laibung(verw):
    m = copy.copy(C.mat("Plaster001", 1.0, "verwittert" if verw else "heil", tint=(206, 200, 188), name="ls_laibung_putz" + ("_alt" if verw else ""), strength=0.5))
    m.laibung = True; m.noatlas = True
    return m


def bauen(material, stil, w, zust):
    import zlib
    geo = (-(w / 2 - 0.14), (w / 2 - 0.14), 0.165, 0.835)
    name, wm, blatts, part_t, anims, extras = F.bauen(material, stil, w, zust, geo=geo, zoff=ZOFF)
    m = Mesh(); L = laibung(zust != "heil")
    hx0, hx1, hy0, hy1 = -(w / 2 - 0.14) - 0.005, (w / 2 - 0.14) + 0.005, 0.16, 0.84
    m.box(L, -w / 2, hx0, 0.0, 1.0, -0.5, 0.5, ch=0.0)
    m.box(L, hx1, w / 2, 0.0, 1.0, -0.5, 0.5, ch=0.0)
    m.box(L, hx0, hx1, 0.0, hy0, -0.5, 0.5, ch=0.0)
    m.box(L, hx0, hx1, hy1, 1.0, -0.5, 0.5, ch=0.0)
    m.box(L, hx0 - 0.04, hx1 + 0.04, hy0 - 0.045, hy0, 0.44, 0.545, ch=0.004, col=False)          # Fensterbank aussen
    m.box(L, hx0, hx1, hy0, hy0 + 0.03, -0.6, 0.08, ch=0.004, col=False)                          # Fensterbank innen
    WD.merge(m, wm)
    extras = dict(extras, art="fenster", laibung_slot="ls_laibung", wandmaterial="vom Lader (Nachbarblock), ersatzweise Putz", breite_m=w, hoehe_m=1.0)
    return name, m, blatts, part_t, anims, extras


def schreiben(material, stil, w, zust):
    name, m, blatts, part_t, anims, extras = bauen(material, stil, w, zust)
    os.environ["LS_COLNAME"] = "-col" if blatts else "-colonly"
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m, parts=blatts or None, part_t=part_t or None, anims=anims or None, extras=extras)
    os.environ["LS_COLNAME"] = "-colonly"; return r


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); n = 0
    for w in (1, 2):
        for mat in ("holz", "pvc"):
            for st in F.STILE[w]:
                for z in F.ZUSTAENDE:
                    r = schreiben(mat, st, w, z); n += 1
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e3), "KB", flush=True)
    print(n, "Fenster")
