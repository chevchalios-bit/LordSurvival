"""P89 Glasfassade Showroom 3x4 alt (Remaster, Block-Bauer 2, 18.12.; Master v19 Kap. 04c/04d, Autohaus S19/S21).
Merkmalliste Original (p11_kirche_depot_autohaus.glasfassade, ls_block_glasfassade_showroom_gerade_3x4 / _tuer_3x4 / _gerade_3x4_zerbrochen):
- Form: Pfosten-Riegel-Fassade 3 x 4, Betonsockel 0,35 hoch ueber die ganze Breite, 4 Pfosten, Riegel auf 0,35 / 1,2 / 2,2 / 3,2 / oben,
  3 x 4 Glasfelder; Tuerform: Mittelfeld unten als dunkle Glastuer 1,1 x 2,35 mit zwei senkrechten Stossgriffen (Chrom).
- Farbe: Profile dunkel anthrazit, Glas klar gruenlich, Sockel heller Beton.
- Funktion alt: Tuer statisch (geschlossen, nicht begehbar). _zerbrochen: mittleres Feld ab 1 m ohne Glas.
Remaster: gleiche Bauart/Look, Raster 3,0 breit (alt 3,08), Profile Original-CC0 alu_profil_anthrazit_pulverlack (aus p37), Sockel Original-CC0
ls_beton; Tuer jetzt ECHTE zweifluegelige Drehtuer (blatt/blatt2, Clips open/close) mit Stossgriffen wie alt, Kaempfer auf 2,35 (Oberlicht).
Glasspuren (Fingerabdruecke, Staub, Tropfen) aus p37, Zustaende heil/verwittert/beschaedigt (Sprungrisse, Sockel angefahren)/zerstoert
(Scheiben zerbrochen bis auf Scherben, Tuerfluegel verkantet, bleibt in der Zelle).
IDs: Tuer ls_block_glasfassade_showroom_tuer_3x4 (= mitte heil, alt) und _tuer_3x4_<mitte|vorn|hinten>[_zustand];
gerade ls_block_glasfassade_showroom_gerade_3x4 (heil) + _gerade_3x4_zerbrochen (alt) + _gerade_3x4_<verwittert|beschaedigt|zerstoert>.
Aufruf: python p89_glasfassade_alt.py <ausgabe>"""
import os, sys, math, zlib
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb
import phmat as PH
import p37_glastuer_alu as G
from p37_glastuer_alu import FT, GD

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p89"
LAGEN = {"mitte": 0.0, "vorn": 0.39, "hinten": -0.39}
ZUST = ["heil", "verwittert", "beschaedigt", "zerstoert"]
B, H = 3.0, 4.0
SO = 0.35                     # Sockelhoehe
PB = 0.04                     # Pfosten halbe Ansicht
TB = 0.55                     # Tuerpfosten-Achse (Oeffnung +-0,51)
KA = 2.35                     # Kaempfer ueber der Tuer
RIEGEL = (SO, 1.2, KA, 3.2, H - 0.08)


def mats(zust):
    m = G.mats("anthrazit", zust)
    st = ZUST.index(zust)
    m["beton"] = PH.mat("ls_beton", 1.0, name="ls_gf_sockel_%d" % min(st, 2), n=1024, metal=0.0, dunkel=1.0 - 0.05 * st, rough_add=0.05 * st,
                        **(dict(rost_von="rusty_metal_02", rost=0.08 * st, rost_fein=3, rost_ton=0.5) if st else {}))
    m["dunkel"] = PH.farbe("ls_gf_dunkel", (18, 18, 18), rough=0.9)
    return m


def scheibe(M, m, x0, x1, y0, y1, zc, zust, rng, kaputt=False):
    for (a, b, c, e) in ((x0, x1, y0, y0 + 0.012), (x0, x1, y1 - 0.012, y1), (x0, x0 + 0.012, y0, y1), (x1 - 0.012, x1, y0, y1)):
        M.box(m["gummi"], a, b, c, e, zc - GD / 2 - 0.004, zc + GD / 2 + 0.004, ch=0.0, col=False)
    if kaputt:
        G.scherben(M, m, x0, x1, y0, y1, zc, rng); return
    M.box(m["glas"], x0, x1, y0, y1, zc - GD / 2, zc + GD / 2, ch=0.0, col=False)
    for s_ in (1, -1): G._quad_uv(M, m["schmutz"], x0 + 0.003, x1 - 0.003, y0 + 0.003, y1 - 0.003, zc + s_ * (GD / 2 + 0.0007), s_)
    if zust == "beschaedigt" and rng.random() < 0.35 and y1 - y0 > 0.6: G.risse(M, m, x0, x1, y0, y1, zc, rng)


def fassade(M, m, zc, zust, rng, tuer):
    x0, x1 = -B / 2, B / 2
    sx = [(-TB - PB, TB + PB)] if tuer else []
    # Sockel (bei Tuer unterbrochen) mit Anfahrschaden ab beschaedigt
    if tuer:
        M.box(m["beton"], x0, -TB - PB, 0.0, SO, zc - 0.1, zc + 0.1, ch=0.01); M.box(m["beton"], TB + PB, x1, 0.0, SO, zc - 0.1, zc + 0.1, ch=0.01)
        M.box(m["edel"], -TB + PB, TB - PB, 0.0, 0.006, zc - 0.1, zc + 0.1, ch=0.001, col=False)                    # Schwelle
    else:
        M.box(m["beton"], x0, x1, 0.0, SO, zc - 0.1, zc + 0.1, ch=0.01)
    if zust in ("beschaedigt", "zerstoert"):                       # Kante abgeschlagen (dunkle Bruchstelle vorn)
        bx = rng.uniform(0.9, 1.3) * rng.choice([-1, 1])
        M.box(m["dunkel"], bx - 0.09, bx + 0.09, SO - 0.06, SO + 0.001, zc + 0.098, zc + 0.101, ch=0.0, col=False)
    # Pfosten
    pf = [x0 + PB, x1 - PB] + ([-TB, TB] if tuer else [x0 + B / 3, x0 + 2 * B / 3])
    for x in pf:
        y_ = 0.0 if (tuer and abs(x) == TB) else SO
        M.box(m["profil"], x - PB, x + PB, y_, H, zc - 0.06, zc + 0.08, ch=0.004)
    # Riegel je Feld (zwischen den Pfosten)
    pf_s = sorted(pf)
    for i in range(len(pf_s) - 1):
        a, b = pf_s[i] + PB, pf_s[i + 1] - PB; mitte_tuer = tuer and abs((a + b) / 2) < 0.1
        for y in RIEGEL:
            if mitte_tuer and y in (SO, 1.2): continue
            M.box(m["profil"], a, b, y, y + 0.08, zc - 0.05, zc + 0.07, ch=0.004, col=False)
        ys = [y for y in RIEGEL if not (mitte_tuer and y in (SO, 1.2))]
        for k in range(len(ys) - 1):
            ya, yb = ys[k] + 0.08, ys[k + 1]
            kaputt = zust == "zerstoert" and rng.random() < 0.55
            if not tuer and zust == "zerbrochen_alt" and i == 1 and ya > 1.0: kaputt = True
            scheibe(M, m, a, b, ya, yb, zc, "heil" if zust == "zerbrochen_alt" else zust, rng, kaputt=kaputt)
    M.cols.append(("box", (x0, x1, 0.0, H, zc - 0.1, zc + 0.1)))


def baue(nm, lage, zust, out, tuer):
    zc = LAGEN[lage]; rng = np.random.default_rng(zlib.crc32(nm.encode()))
    m = mats("heil" if zust == "zerbrochen_alt" else zust); M = Mesh(); fassade(M, m, zc, zust, rng, tuer)
    alt = nm in ("ls_block_glasfassade_showroom_tuer_3x4", "ls_block_glasfassade_showroom_gerade_3x4", "ls_block_glasfassade_showroom_gerade_3x4_zerbrochen") or nm.endswith(("_mitte", "_vorn", "_hinten"))
    ex = dict(block_masse=[3, 4, 1], lage=lage, zustand="zerstoert" if zust == "zerbrochen_alt" else zust, variante="showroom", familie="glasfassade_alt",
              bauart="glasfassade_tuer_3x4" if tuer else "glasfassade_3x4", remaster_von_alt=True, braucht_strom=False, strom_fallback="keiner", verbrauch_w=0,
              textur_quelle="cc0:alu_profil_anthrazit_pulverlack+ls_beton (Original aus alten GLB)",
              quellen=["alt_texturen_cc0 alu_profil_anthrazit_pulverlack, ls_beton; Glasspuren selbst gezeichnet (p37)"])
    if alt: ex["alt_masse_m"] = [3.08, 4.0, 0.22 if tuer else 0.2]
    if not tuer or zust == "zerbrochen_alt":
        os.environ["LS_COLNAME"] = "-colonly"
        r = write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(ex, funktion="statisch", clips=[]))
        os.environ["LS_COLNAME"] = "-col"; return r
    y0, y1 = 0.008, KA - 0.004
    bw = (2 * (TB - PB) - 0.012) / 2
    fl = []
    mt = dict(m)                                                   # Merkmal alt: dunkle (getoente) Glastuer
    mt["glas"] = PH.farbe("ls_gf_glas_dunkel%s" % ("_alt" if zust != "heil" else ""), (34, 38, 38) if zust == "heil" else (44, 46, 44), rough=0.06 if zust == "heil" else 0.25)
    mt["glas"].alpha = 0.78; mt["glas"].double = True
    m = mt
    B1 = Mesh(); G.fluegel(B1, m, 0.0, bw, y0, y1, 0.0, zust, rng, griff_x=bw - 0.09); fl.append(("blatt", B1, -TB + PB + 0.004, 1))
    B2 = Mesh(); G.fluegel(B2, m, -bw, 0.0, y0, y1, 0.0, zust, rng, griff_x=-bw + 0.09); fl.append(("blatt2", B2, TB - PB - 0.004, -1))
    auf = 1 if lage == "vorn" else -1
    ex.update(oeffnung_licht=[round(2 * (TB - PB) - 0.012 - 2 * (FT + 0.06), 3), round(y1, 3)], aufschlag="aussen" if auf > 0 else "innen")
    if zust == "zerstoert":
        for (n_, B_, x_, sg) in fl:
            mk = ({}, 0); oa = -auf * sg * math.radians(rng.uniform(12, 24)); sack = math.radians(rng.uniform(1.5, 3.0)) * sg
            Ry = np.array([[math.cos(oa), 0, math.sin(oa)], [0, 1, 0], [-math.sin(oa), 0, math.cos(oa)]])
            Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])
            B_.xform(mk, Ry @ Rz, (x_, 0.0, zc)); G._klemme(B_, mk, B); G._merge(M, B_)
        os.environ["LS_COLNAME"] = "-colonly"
        r = write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(ex, funktion="statisch", clips=[], zustand_info="Scheiben zerbrochen, Fluegel abgesackt und verkantet"))
        os.environ["LS_COLNAME"] = "-col"; return r
    T = 1.2; ks = [0.0, 0.25, 0.5, 0.75, 1.0]; kan_o, kan_c, parts, pt = [], [], {}, {}
    for (n_, B_, x_, sg) in fl:
        ang = [auf * sg * -math.pi / 2 * (1 - math.cos(math.pi * k)) / 2 for k in ks]
        q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
        kan_o.append(dict(node=n_, path="rotation", values=q)); kan_c.append(dict(node=n_, path="rotation", values=q[::-1]))
        parts[n_] = B_; pt[n_] = [x_, 0.0, zc]
    anims = [dict(name="open", kanaele=kan_o, times=[k * T for k in ks]), dict(name="close", kanaele=kan_c, times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=parts, part_t=pt, anims=anims,
                     extras=dict(ex, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    nur = sys.argv[2].split(",") if len(sys.argv) > 2 else None
    T_ = "ls_block_glasfassade_showroom_tuer_3x4"; S_ = "ls_block_glasfassade_showroom_gerade_3x4"
    jobs = [(T_, "mitte", "heil", True), (S_, "mitte", "heil", False), (S_ + "_zerbrochen", "mitte", "zerbrochen_alt", False)]
    for z in ZUST[1:]: jobs.append((S_ + "_" + z, "mitte", z, False))
    for l in LAGEN:
        for z in ZUST: jobs.append((T_ + "_" + l + ("" if z == "heil" else "_" + z), l, z, True))
    for nm, l, z, t in jobs:
        if nur and nm not in nur: continue
        r = baue(nm, l, z, OUT, t); print(r["name"], r["dreiecke"], flush=True)
