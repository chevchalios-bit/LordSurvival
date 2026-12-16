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
LAGEN_AUS = sys.argv[2].split(",") if len(sys.argv) > 2 else None
ZOFF = 0.17


LAGEN = {"alt": 0.17, "mitte": 0.0, "vorn": 0.40, "hinten": -0.42}       # Rahmenebene (z-Verschiebung); "alt" = bisherige Lage ohne Suffix (Lord 16.12.: alte IDs bleiben)


def laibung(verw, sturz=False):
    m = copy.copy(C.mat("Plaster001", 1.0, "verwittert" if verw else "heil", tint=(206, 200, 188), name="ls_laibung_putz" + ("_alt" if verw else "") + ("_sturz" if sturz else ""), strength=0.5))
    m.name = "ls_laibung_putz" + ("_alt" if verw else "") + ("_sturz" if sturz else ""); m.laibung = True; m.noatlas = True; m.sturz = sturz
    return m


def innenputz(verw):
    m = copy.copy(C.mat("Plaster001", 2.0, "heil", tint=(236, 234, 228) if not verw else (222, 216, 204), name="ls_innenputz_fenster" + ("_alt" if verw else ""), strength=0.35))
    m.name = "ls_laibung_innen" + ("_alt" if verw else ""); m.uv2y = -3.0; m.noatlas = True; m.laibung = False; m.sturz = False
    return m


def rumpf(m, L, LS, PL, w, h, gx, y0, y1, zsplit, e=0.005):
    """Wandrumpf des Fensterblocks: aussen (z >= zsplit) Laibungs-Slot (Nachbar-Wandmaterial), innen (z < zsplit) Innenputz
    (Lord/Koordinator 16.12.: Innenseite uebernimmt das Material der Innenwand, nicht den Ziegelverband). Sturz-Grenadierschicht nur aussen."""
    x0, x1, yb, yt = -gx - e, gx + e, y0 - e, y1 + e
    for (z0, z1, M_) in ((zsplit, 0.5, L), (-0.5, zsplit, PL)):
        top_z1 = min(z1, 0.49)
        m.box(M_, -w / 2, x0, 0.0, h, z0, z1, ch=0.0)
        m.box(M_, x1, w / 2, 0.0, h, z0, z1, ch=0.0)
        m.box(M_, x0, x1, 0.0, yb, z0, z1, ch=0.0)
        m.box(M_, x0, x1, yt, h, z0, top_z1, ch=0.0)
    m.box(LS, -w / 2, w / 2, h - 0.25, h, 0.49, 0.5, ch=0.0)


def sohlbank(m, L, hx0, hx1, y0, z_von, z_bis):
    """Sohlbank vorstehend mit Tropfkante: oberer Stein 4,5 cm, darunter schmalerer Absatz 3 cm (Schattenfuge)."""
    m.box(L, hx0 - 0.04, hx1 + 0.04, y0 - 0.045, y0 + 0.012, z_von, z_bis, ch=0.004, col=False)
    m.box(L, hx0 - 0.03, hx1 + 0.03, y0 - 0.075, y0 - 0.045, z_von, z_bis - 0.025, ch=0.002, col=False)


def bauen(material, stil, w, zust, lage="alt"):
    zoff = LAGEN[lage]
    gx = w / 2 - 0.25                                     # Oeffnungskante auf dem Raster; 25 cm Auflager = 1 Stein ueber die Oeffnung hinaus (Sturz)
    geo = (-gx, gx, 1.0 / 6, 0.75)                        # Unterkante 2 Lagen, Oberkante 9 Lagen, darueber 0,25 m Sturz (3 Lagen)
    name, wm, blatts, part_t, anims, extras = F.bauen(material, stil, w, zust, geo=geo, zoff=zoff)
    if lage != "alt":
        name = name.replace("_%dx1" % w, "_%dx1_%s" % (w, lage), 1) if zust == "heil" else name.replace("_%dx1_" % w, "_%dx1_%s_" % (w, lage), 1)
    m = Mesh(); L = laibung(zust != "heil"); LS = laibung(zust != "heil", sturz=True); e = 0.005
    hx0, hx1, hy0, hy1 = -gx - e, gx + e, geo[2] - e, geo[3] + e
    zf0, zf1 = zoff - 0.05, zoff + 0.075                  # Rahmentiefe
    PL = innenputz(zust != "heil")
    rumpf(m, L, LS, PL, w, 1.0, gx, geo[2], geo[3], zoff)
    if lage in ("alt", "mitte", "hinten"): sohlbank(m, L, hx0, hx1, hy0, min(zf1 - 0.02, 0.44) if lage != "hinten" else zf1 - 0.01, 0.55)           # aussen
    if lage == "vorn": sohlbank(m, L, hx0, hx1, hy0, 0.44, 0.55)                    # vorn bündig: nur kleiner Ueberstand aussen
    if lage in ("alt", "mitte", "vorn"): m.box(PL, hx0, hx1, hy0, hy0 + 0.03, -0.6, zf0 + 0.02, ch=0.004, col=False)         # innere Fensterbank (Innenputz)
    WD.merge(m, wm)
    extras = dict(extras, art="fenster", lage=lage, laibung_slot="ls_laibung", wandmaterial="vom Lader (Nachbarblock), ersatzweise Putz", breite_m=w, hoehe_m=1.0)
    return name, m, blatts, part_t, anims, extras


def schreiben(material, stil, w, zust, lage="alt"):
    name, m, blatts, part_t, anims, extras = bauen(material, stil, w, zust, lage)
    os.environ["LS_COLNAME"] = "-col" if blatts else "-colonly"
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m, parts=blatts or None, part_t=part_t or None, anims=anims or None, extras=extras)
    os.environ["LS_COLNAME"] = "-colonly"; return r


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); n = 0
    for w in (1, 2):
        for mat in ("holz", "pvc"):
            for st in F.STILE[w]:
                for z in F.ZUSTAENDE:
                    for lg in (LAGEN_AUS if LAGEN_AUS else ("alt",)):
                        if lg != "alt" and z not in ("heil", "gesprungen", "zerbrochen"): continue      # Einbaulagen: 3 Zustaende (Repo-Groesse)
                        r = schreiben(mat, st, w, z, lg); n += 1
                        print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e3), "KB", flush=True)
    print(n, "Fenster")
