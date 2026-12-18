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
import p60_holztuer_alt as P60
import spuren_bb2 as SP
from PIL import Image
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
    # v2 (Pruefstelle): Glas wie alt milchig-koernig grauweiss, nur gedaempft durchsichtig, Gruen nur an der Kante; Tuer fast deckend dunkel getoent
    m["fglas"] = {w: P60.glas_mat(zust, web=w, ton=((172, 176, 174), 0.8), milch=True, frei=True) for w in (False, True)}
    m["tglas"] = P60.glas_mat(zust, web=False, ton=((14, 17, 18), 0.95), frei=True)
    if st:                                                         # Kalkraender + Wasserlaeufer unter den Riegeln, Schmutz am Profilfuss
        rng = np.random.default_rng(zlib.crc32(("gf_lauf" + zust).encode()))
        im = Image.new("RGBA", (1024, 256), (0, 0, 0, 0))
        for _ in range(int(5 + 3 * st)):
            im = SP.laeufer(im, rng, rng.uniform(30, 994), 4, rng.uniform(90, 230), breite=(10, 22), farbe=(196, 194, 184), deckung=int(70 + 30 * st), wolke=False)
        for _ in range(int(2 + 2 * st)):
            im = SP.laeufer(im, rng, rng.uniform(30, 994), 4, rng.uniform(60, 160), breite=(8, 16), farbe=(74, 68, 56), deckung=int(60 + 30 * st), wolke=False)
        m["lauf"] = SP.aufleger_mat("ls_gf_lauf_%d" % st, im, orm=(255, 200, 0))
        im = Image.new("RGBA", (1024, 64), (0, 0, 0, 0)); a = np.zeros((64, 1024), np.float32)
        yy = np.linspace(0, 1, 64)[:, None]; n = np.asarray(Image.fromarray((rng.random((4, 40)) * 255).astype(np.uint8)).resize((1024, 64), Image.BICUBIC), np.float32) / 255
        a = np.clip(yy ** 1.6 * (0.5 + 0.7 * n) * (0.35 + 0.2 * st), 0, 0.85)
        col = np.zeros((64, 1024, 3), np.float32) + np.array([66, 58, 46])
        m["fuss"] = SP.aufleger_mat("ls_gf_fuss_%d" % st, Image.fromarray(np.dstack([col, a * 255]).astype(np.uint8), "RGBA"), orm=(255, 220, 0))
    return m


def scheibe(M, m, x0, x1, y0, y1, zc, zust, rng, kaputt=False, web=False):
    for (a, b, c, e) in ((x0, x1, y0, y0 + 0.012), (x0, x1, y1 - 0.012, y1), (x0, x0 + 0.012, y0, y1), (x1 - 0.012, x1, y0, y1)):
        M.box(m["gummi"], a, b, c, e, zc - GD / 2 - 0.004, zc + GD / 2 + 0.004, ch=0.0, col=False)
    g = m["fglas"][web]
    if kaputt: P60.scheibe(M, g, x0, x1, y0, y1, zc, "zerstoert", rng, rand=(0.9, 0.97)); return
    if zust == "beschaedigt" and rng.random() < 0.4 and y1 - y0 > 0.6: P60.scheibe(M, g, x0, x1, y0, y1, zc, "beschaedigt", rng); return
    P60.scheibe(M, g, x0, x1, y0, y1, zc, "heil", rng)


def tuerblatt(B, m, x0, x1, y0, y1, zust, rng, griff_x):
    """Merkmal alt: fast deckende, dunkel getoente Ganzglas-Tuer im schmalen Rahmen, zwei KURZE Chromgriffe (ca. 0,75 m, 1,0-1,75 m), kein heller Trittschutz."""
    FB2, FT2, z = 0.05, 0.05, 0.0
    for (a, b, c, e) in ((x0, x0 + FB2, y0, y1), (x1 - FB2, x1, y0, y1), (x0 + FB2, x1 - FB2, y1 - FB2, y1), (x0 + FB2, x1 - FB2, y0, y0 + 0.11)):
        B.box(m["profil"], a, b, c, e, z - FT2 / 2, z + FT2 / 2, ch=0.004, col=False)
    gx0, gx1, gy0, gy1 = x0 + FB2, x1 - FB2, y0 + 0.11, y1 - FB2
    for (a, b, c, e) in ((gx0, gx1, gy0, gy0 + 0.012), (gx0, gx1, gy1 - 0.012, gy1), (gx0, gx0 + 0.012, gy0, gy1), (gx1 - 0.012, gx1, gy0, gy1)):
        B.box(m["gummi"], a, b, c, e, z - GD / 2 - 0.004, z + GD / 2 + 0.004, ch=0.0, col=False)
    P60.scheibe(B, m["tglas"], gx0, gx1, gy0, gy1, z, zust, rng)
    if "fuss" in m: G._quad_uv(B, m["fuss"], x0 + FB2, x1 - FB2, y0, y0 + 0.11, z + FT2 / 2 + 0.0008, 1)
    for s in (1, -1):                                         # Stossgriff Chrom beidseitig, kurz wie alt
        zg = z + s * (FT2 / 2 + 0.04)
        B.tube(m["edel"], (griff_x, 1.0, zg), (griff_x, 1.75, zg), 0.011, segs=12, col=False)
        for yy in (1.08, 1.67):
            B.tube(m["edel"], (griff_x, yy, z + s * FT2 / 2), (griff_x, yy, zg), 0.008, segs=8, col=False)
    B.cols.append(("box", (x0, x1, y0, y1, z - FT2 / 2, z + FT2 / 2)))


def fassade(M, m, zc, zust, rng, tuer):
    x0, x1 = -B / 2, B / 2
    sx = [(-TB - PB, TB + PB)] if tuer else []
    # Sockel (bei Tuer unterbrochen) mit Anfahrschaden ab beschaedigt
    if tuer:
        M.box(m["beton"], x0, -TB - PB, 0.0, SO, zc - 0.1, zc + 0.1, ch=0.01); M.box(m["beton"], TB + PB, x1, 0.0, SO, zc - 0.1, zc + 0.1, ch=0.01)
        M.box(m["profil"], -TB + PB, TB - PB, 0.0, 0.006, zc - 0.1, zc + 0.1, ch=0.001, col=False)                  # Schwelle dunkel (kein heller Streifen)
    else:
        M.box(m["beton"], x0, x1, 0.0, SO, zc - 0.1, zc + 0.1, ch=0.01)
    if zust in ("beschaedigt", "zerstoert"):                       # Kante abgeschlagen (dunkle Bruchstelle vorn)
        bx = rng.uniform(0.9, 1.3) * rng.choice([-1, 1])
        M.box(m["dunkel"], bx - 0.09, bx + 0.09, SO - 0.06, SO + 0.001, zc + 0.098, zc + 0.101, ch=0.0, col=False)
    if zust == "zerstoert":                                          # Scherben am Boden, in der Zelle
        P60.scherben_boden(M, m["fglas"][False], -1.3, 1.3, max(-0.42, zc - 0.18), min(0.42, zc + 0.18), rng)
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
            web = (i == 0 and k == 1) or (not tuer and i == 2 and k == 0)          # Abwechslung: Spinnweb nur in einem Feld
            scheibe(M, m, a, b, ya, yb, zc, "heil" if zust == "zerbrochen_alt" else zust, rng, kaputt=kaputt, web=web)
            if "lauf" in m and yb - ya > 0.5 and not kaputt:                        # Kalk-/Wasserlaeufer unter dem Riegel, aussen
                G._quad_uv(M, m["lauf"], a + 0.01, b - 0.01, yb - min(0.5, (yb - ya) * 0.6), yb, zc + GD / 2 + 0.0015, 1)
        if (i == 2 and tuer) or (i == 0 and not tuer):                          # Abwechslung: ein Aufkleber (Zahlung/Video) nur in einem Feld
            if zust not in ("zerstoert",): G._quad_uv(M, m["zahlung"], a + 0.06, a + 0.26, 1.42, 1.52, zc + GD / 2 + 0.0012, 1)
        if "fuss" in m and not mitte_tuer:                                      # Schmutz am Profilfuss (Riegel ueber dem Sockel)
            G._quad_uv(M, m["fuss"], a, b, SO, SO + 0.08, zc + 0.0705, 1)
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
    B1 = Mesh(); tuerblatt(B1, m, 0.0, bw, y0, y1, zust, rng, griff_x=bw - 0.07); fl.append(("blatt", B1, -TB + PB + 0.004, 1))
    B2 = Mesh(); tuerblatt(B2, m, -bw, 0.0, y0, y1, zust, rng, griff_x=-bw + 0.07); fl.append(("blatt2", B2, TB - PB - 0.004, -1))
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
