"""P25 Fensterfamilie als EIGENE Bloecke im 1-m-Raster (Lord 16.12. 08:23/08:24): der Fensterblock ist die Oeffnung. Er misst genau w x h ganze
Bloecke, der Blendrahmen sitzt an den Zellkanten, im Fensterblock ist KEIN Mauerwerk. Laibung = Stirnseiten der Nachbar-Wandbloecke, der Sturz ist
ein eigener Block (ls_block_sturz_<w>x1, Grenadierschicht unten; Material vom Nachbarblock ueber den Slot `ls_laibung*`).
Sohlbank aussen (bis 5 cm vor der Wandflaeche) und Fensterbank innen liegen im unteren Rand der Zelle.
IDs: ls_block_fenster_<holz|pvc>_<bauart>_<w>x<h>[_<lage>][_<zustand>]; Lagen ohne Suffix (bisherige Ebene), _mitte, _vorn, _hinten.
Aufruf: python p25_fenster_block.py <ausgabeordner> [alt,mitte,vorn,hinten]"""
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
    m.name = "ls_laibung_innen" + ("_alt" if verw else ""); m.uv2y = -6.0; m.noatlas = True; m.laibung = False; m.sturz = False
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


YB = 0.045      # Unterkante Blendrahmen: darunter liegen Sohlbank und Fensterbank


def baenke(m, w, zoff, stein):
    """Fensterbank innen (Kunststein, gefast) und Sohlbank aussen (Kunststein bei Holz, Alu-Blech mit Abkantung sonst), beide genau zellbreit."""
    B = copy.copy(C.mat("Concrete034", 1.0, "heil", (214, 208, 196), name="ls_fensterbank_innen", strength=0.4)); B.name = "ls_fensterbank_innen"; B.noatlas = True
    zf0, zf1 = zoff - 0.07, zoff + 0.065
    x0, x1 = -w / 2, w / 2
    m.box(B, x0, x1, YB - 0.032, YB, max(-0.52, min(zf0 - 0.04, -0.47)), zf0 + 0.01, ch=0.005, col=False)
    if stein:                                   # Holzfenster: Rollschicht im Material der Nachbarwand (Klinker hochkant, Beton Schalung)
        S = laibung(False, sturz=True)
        m.box(S, x0, x1, 0.0, YB, zf1 - 0.01, 0.55, ch=0.004, col=False)
    else:
        A = copy.copy(C.flach((104, 108, 112), "ls_sohlbank_alu", 0.4)); A.noatlas = True
        m.box(A, x0, x1, YB - 0.012, YB, zf1 - 0.01, 0.55, ch=0.002, col=False)
        m.box(A, x0, x1, 0.0, YB, 0.538, 0.55, ch=0.002, col=False)


def teilung(m, material, w, h, zust, zoff, sprossen):
    """Grosse Fenster: Pfosten an jeder Blockgrenze, Riegel ab 2 Bloecken Hoehe, wahlweise Sprossen je Feld."""
    R = F.mats(material, zust, seed=3)["RAHMEN"]
    z0, z1 = zoff - 0.05, zoff + 0.065
    ys = [YB + 0.05, h - 0.05]
    for k in range(1, w):
        x = -w / 2 + k
        m.box(R, x - 0.035, x + 0.035, ys[0], ys[1], z0, z1, ch=0.004, col=False)
    if w == 1 and h >= 3:                                    # Treppenhaus: Riegel an jeder Blockgrenze
        for k in range(1, h):
            m.box(R, -w / 2 + 0.05, w / 2 - 0.05, k - 0.035, k + 0.035, z0, z1 - 0.004, ch=0.004, col=False)
        if sprossen: m.box(R, -0.011, 0.011, ys[0], ys[1], zoff - 0.004, zoff + 0.022, ch=0.002, col=False)
        return
    if h >= 2:
        ym = h - 0.62
        m.box(R, -w / 2 + 0.05, w / 2 - 0.05, ym - 0.033, ym + 0.033, z0, z1 - 0.004, ch=0.004, col=False)
    if sprossen:
        oben = h - 0.62 if h >= 2 else ys[1]
        for k in range(w):
            x = -w / 2 + k + 0.5
            m.box(R, x - 0.011, x + 0.011, ys[0], ys[1], zoff - 0.004, zoff + 0.022, ch=0.002, col=False)
        y = ys[0] + (oben - ys[0]) / 2
        m.box(R, -w / 2 + 0.05, w / 2 - 0.05, y - 0.011, y + 0.011, zoff - 0.004, zoff + 0.022, ch=0.002, col=False)


def futter(m, w, h, zoff, verw):
    """Innenfutter 12 mm an Seiten und Sturz von der Rahmenebene bis zur Innenflaeche: deckt die Stirnseiten der Nachbarbloecke ab,
    die Trennung Aussenmaterial/Innenmaterial liegt damit genau an der Rahmenebene."""
    z1 = zoff - 0.07
    if z1 < -0.48: return
    P = innenputz(verw); d = 0.012
    m.box(P, -w / 2, -w / 2 + d, YB, h, -0.5, z1, ch=0.0, col=False)
    m.box(P, w / 2 - d, w / 2, YB, h, -0.5, z1, ch=0.0, col=False)
    m.box(P, -w / 2 + d, w / 2 - d, h - d, h, -0.5, z1, ch=0.0, col=False)


def bauen(material, stil, w, zust, lage="alt", h=1):
    zoff = LAGEN[lage]
    geo = (-w / 2, w / 2, YB, float(h))                                     # Rahmen fuellt die Zelle
    name, wm, blatts, part_t, anims, extras = F.bauen(material, "glas" if stil.startswith("band") else stil, w, zust, geo=geo, zoff=zoff, tag="%s_%s_%dx%d_%s" % (material, stil, w, h, zust),
                                                      sill_z=(0.09, min(0.2, 0.54 - zoff)))
    name = "ls_block_fenster_%s_%s_%dx%d%s%s" % (material, stil, w, h, "" if lage == "alt" else "_" + lage, "" if zust == "heil" else "_" + zust)
    m = Mesh()
    WD.merge(m, wm)
    if stil in ("band", "band_sprossen") and zust != "ausgerissen": teilung(m, material, w, h, zust, zoff, stil == "band_sprossen")
    if zust != "ausgerissen": baenke(m, w, zoff, material == "holz")
    futter(m, w, h, zoff, zust != "heil")
    extras = dict(extras, art="fenster", lage=lage, raster=[w, h], breite_m=w, hoehe_m=h)
    return name, m, blatts, part_t, anims, extras


def sturz(w, verw):
    """Sturzblock w x 1 x 1: Mauerkoerper mit Grenadierschicht (0,25 m) unten, aussen Laibungs-Slot (Nachbar-Wandmaterial), innen Innenputz."""
    m = Mesh(); L = laibung(verw); LS = laibung(verw, sturz=True); PL = innenputz(verw)
    m.box(L, -w / 2, w / 2, 0.0, 1.0, 0.0, 0.49, ch=0.0)
    m.box(L, -w / 2, w / 2, 0.25, 1.0, 0.49, 0.5, ch=0.0)
    m.box(PL, -w / 2, w / 2, 0.0, 1.0, -0.5, 0.0, ch=0.0)
    m.box(LS, -w / 2, w / 2, 0.0, 0.25, 0.49, 0.5, ch=0.0)
    return "ls_block_sturz_%dx1%s" % (w, "_verwittert" if verw else ""), m


GROESSEN = {(1, 1): ("einfluegel", "sprossen", "oberlicht", "fest"), (2, 1): ("zweifluegel", "zweifluegel_sprossen", "schiebe", "fest"),
            (1, 2): ("einfluegel", "sprossen", "oberlicht", "fest"), (2, 2): ("zweifluegel", "zweifluegel_sprossen", "fest"),
            (3, 1): ("band", "band_sprossen"), (1, 3): ("band", "band_sprossen"), (3, 2): ("band", "band_sprossen"), (3, 3): ("band", "band_sprossen"), (4, 3): ("band", "band_sprossen")}


def schreiben(material, stil, w, zust, lage="alt", h=1):
    name, m, blatts, part_t, anims, extras = bauen(material, stil, w, zust, lage, h)
    os.environ["LS_COLNAME"] = "-col" if blatts else "-colonly"
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m, parts=blatts or None, part_t=part_t or None, anims=anims or None, extras=extras)
    os.environ["LS_COLNAME"] = "-colonly"; return r


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); n = 0
    for (w, h), stile in GROESSEN.items():
        for mat in ("holz", "pvc"):
            for st in stile:
                for z in F.ZUSTAENDE:
                    for lg in (LAGEN_AUS if LAGEN_AUS else ("alt",)):
                        if lg == "alt" and (h > 1 or w > 2): continue                                   # neue Groessen nur mit Einbaulage
                        if lg != "alt" and z not in ("heil", "gesprungen", "zerbrochen"): continue      # Einbaulagen: 3 Zustaende (Repo-Groesse)
                        r = schreiben(mat, st, w, z, lg, h); n += 1
    print(n, "Fenster")
    for w in range(1, 6):
        for verw in (False, True):
            name, m = sturz(w, verw); os.environ["LS_COLNAME"] = "-colonly"
            write_glb(os.path.join(OUT, name + ".glb"), name, m, extras=dict(art="sturz", breite_m=w, hoehe_m=1, raster=[w, 1]))
    print(10, "Stuerze")
