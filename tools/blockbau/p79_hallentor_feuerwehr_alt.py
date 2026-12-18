"""P79 Remaster alte Feuerwehr-Sektionaltore (alte IDs ls_block_hallentor_feuerwehr_<4x4|5x4>[_verklemmt]), Block-Bauer 2, 18.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_hallentor_feuerwehr_4x4.jpg / _5x4.jpg (Merkmale: block_katalog/tore_bb2/MERKMALE_hallentor_feuerwehr.md):
  dunkelrotes Stahl-Sektionaltor (Originaltextur ls_stahl_feuerrot mit Rostwolken), 8 Sektionen mit hellen verzinkten Fugenleisten,
  je Sektion feine gepraegte Laengssicken, ein Sichtfenster (anthrazit gerahmt) mittig, anthrazit Zarge (ls_stahl_anthrazit) mit
  Schrauben, Dichtung unten, Handkurbel (ls_crank_mount, Motor 400 W, ohne Strom Kurbel).
Alt 4,4/5,4 x 4,12 (ragte aus dem Raster) -> jetzt im Raster 4x4 / 5x4 (Lord-Regel Blockraster 16.12. 08:23), Zarge innen.
Texturen: Originale aus dem alten GLB (CC0-Sets Welle 14/15): ls_stahl_feuerrot, ls_stahl_anthrazit, ls_stahl_verzinkt (=stahl_verzinkt_rostadern), ls_dichtung.
Funktion wie Rolltor-Vertrag: "panzer" (sichtbar, ohne Kollision) skaliert in den Sturzkasten, "blatt" (Unterleiste + Kollision) faehrt hoch.
Zustaende: heil, verwittert (Rostwolken staerker, Laeufer an den Fugen, Schmutz unten), beschaedigt (Anprall-Beule mit Knick, Fenster
  gesprungen, Fugenleiste abgerissen), zerstoert (Tor schief verklemmt, eine Seite tiefer, Beulen, Fenster raus) - in der Zelle.
_verklemmt (alte ID): statisch ca. 40 % offen, schief in den Schienen."""
import os, sys, math, json, zlib
import numpy as np
import phmat as PH
import p44_bunker_alt as A
from glbbau import Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p79"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
GROESSEN = [(4, 4), (5, 4)]
LAGEN = {"mitte": 0.0, "vorn": 0.3, "hinten": -0.3}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ZB, ZT, KH, KT = 0.15, 0.3, 0.38, 0.46      # Zargenbreite/-tiefe, Sturzkasten Hoehe/Tiefe
NS = 8                                     # Sektionen
ZUST_GLAS = {"heil": "heil", "verwittert": "verwittert", "beschaedigt": "beschaedigt", "zerstoert": "zerstoert"}
TQ = "cc0:ls_stahl_feuerrot+ls_stahl_anthrazit+ls_stahl_verzinkt(=stahl_verzinkt_rostadern)+ls_dichtung (Original aus altem GLB, Welle 14/15)"


def mats(zust):
    v = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}[zust]
    return dict(v=v,
        rot=PH.mat("ls_stahl_feuerrot", 1.0, name="ls_hfw_rot2_%d" % v, n=1024, metal=0.55, dunkel=(1.35, 1.12, 1.0)[v],
                   **(dict(rost_von="rusty_metal_02", rost=(0.0, 0.48, 0.62)[v], rost_fein=2, rost_ton=0.5, rost_farbe=(0.32, 0.22, 0.17),
                           saat=31) if v else {})),
        anthrazit=PH.mat("ls_stahl_anthrazit", 1.0, name="ls_hfw_zarge_%d" % min(v, 1), n=512, metal=0.8, ausschnitt=(0.2, 0.2, 0.8, 0.8),
                         **(dict(rost_von="rusty_metal_02", rost=0.25, rost_fein=2, rost_ton=0.5, rost_farbe=(0.32, 0.22, 0.17)) if v else {})),
        zink=PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_hfw_zink_%d" % min(v, 1), tint=(150, 152, 150), n=512, metal=1.0,
                    **(dict(rost_von="rusty_metal_02", rost=0.3, rost_fein=2, rost_ton=0.5, rost_farbe=(0.32, 0.22, 0.17)) if v else {})),
        dichtung=PH.mat("ls_dichtung", 1.0, name="ls_hfw_dichtung", n=256, metal=0.0),
        glas=PH.farbe("ls_hfw_glas_%d" % min(v, 1), ((52, 60, 66), (70, 74, 72))[min(v, 1)], rough=(0.08, 0.3)[min(v, 1)], metal=0.0),
        laeufer=PH.farbe("ls_hfw_laeufer", (64, 40, 30), rough=0.9, metal=0.1),
        niet=PH.farbe("ls_hfw_schraube", (70, 72, 74), rough=0.5, metal=0.6),
        schwarz=PH.farbe("ls_hfw_innen", (14, 14, 14), rough=0.9))


def panzer(B, m, w, hp, zust, rng, delle):
    """Torflaeche lokal: y 0 = Oberkante (Wickelkante), nach unten bis -hp; x -w/2..w/2; z 0 = Mitte (Dicke 0,045)."""
    bi = w - 2 * ZB - 0.01; sh = hp / NS; zv = 0.0225
    fx, fy0, fy1 = 0.45, -sh * 3 - sh * 0.78, -sh * 3 - sh * 0.22          # Fenster in Sektion 4 (von oben)
    def front(xa, xb, ya, yb):
        nx = max(2, int((xb - xa) / 0.08) + 1); ny = max(2, int((yb - ya) / 0.06) + 1)
        P_ = []; U_ = []
        for y in np.linspace(yb, ya, ny):
            P_.append([(x, y, zv + delle(x, y)) for x in np.linspace(xa, xb, nx)]); U_.append([(x + 3.0, -y) for x in np.linspace(xa, xb, nx)])
        B.gitter(m["rot"], P_, U_, hint=np.array([0, 0, 1.0]))
    for (xa, xb, ya, yb) in ((-bi / 2, bi / 2, fy1, 0.0), (-bi / 2, bi / 2, -hp, fy0), (-bi / 2, -fx, fy0, fy1), (fx, bi / 2, fy0, fy1)):
        front(xa, xb, ya, yb)
        B.box(m["rot"], xa, xb, ya, yb, -zv, -zv + 0.004, ch=0.0, col=False)               # Rueckseite
    for (a, b) in ((-bi / 2, -bi / 2 + 0.004), (bi / 2 - 0.004, bi / 2)): B.box(m["anthrazit"], a, b, -hp, 0.0, -zv, zv, ch=0.0, col=False)
    kaputt_f = zust in ("zerstoert",)
    zw = zv + delle(0, (fy0 + fy1) / 2)
    for (xa_, xb_, ya_, yb_) in ((-fx - 0.035, fx + 0.035, fy0 - 0.035, fy0), (-fx - 0.035, fx + 0.035, fy1, fy1 + 0.035), (-fx - 0.035, -fx, fy0, fy1), (fx, fx + 0.035, fy0, fy1)):
        B.box(m["anthrazit"], xa_, xb_, ya_, yb_, zw - 0.002, zw + 0.012, ch=0.004, col=False)     # Fensterrahmen (Ring)
        B.box(m["anthrazit"], xa_, xb_, ya_, yb_, -zv - 0.004, -zv + 0.004, ch=0.002, col=False)
    for (xa_, xb_, ya_, yb_) in ((-fx, fx, fy0 - 0.003, fy0), (-fx, fx, fy1, fy1 + 0.003), (-fx - 0.003, -fx, fy0, fy1), (fx, fx + 0.003, fy0, fy1)):
        B.box(m["anthrazit"], xa_, xb_, ya_, yb_, -zv, zw, ch=0.0, col=False)                       # Laibung
    B.box(m["schwarz"], -fx, fx, fy0, fy1, zv + delle(0, (fy0 + fy1) / 2) + 0.0105, zv + delle(0, (fy0 + fy1) / 2) + 0.0125, ch=0.0, col=False) if False else None
    import p60_holztuer_alt as P60
    zg = ZUST_GLAS[zust]
    P60.scheibe(B, P60.glas_mat(zg, web=False, ton=((20, 24, 26), 0.9)), -fx, fx, fy0, fy1, zw - 0.006, zg, rng)
    if False:
        if zust == "beschaedigt":                                                          # Sprung im Glas: dunkle Risslinien als duenne Leisten
            for k in range(4):
                a = rng.uniform(0, math.pi); L = rng.uniform(0.15, 0.35); cx = rng.uniform(-0.15, 0.15); cy = (fy0 + fy1) / 2
                B.box(m["schwarz"], cx, cx + L * math.cos(a) * 0.9 + 0.002, cy, cy + 0.0015, 0.0045, 0.005, ch=0.0, col=False) if abs(math.cos(a)) > 0.3 else None
    # Fugenleisten (verzinkt) zwischen den Sektionen + gepraegte Sicken
    for i in range(1, NS):
        y = -i * sh
        if zust == "beschaedigt" and i == 6:                                                # abgerissen: haengt halb
            B.box(m["zink"], -bi / 2 + 0.02, 0.4, y - 0.012, y + 0.012, zv + delle(0, y), zv + delle(0, y) + 0.008, ch=0.002, col=False)
            mk = B.mark(); B.box(m["zink"], 0.0, bi / 2 - 0.4, -0.012, 0.012, 0.0, 0.008, ch=0.002, col=False)
            w_ = math.radians(-9); R = np.array([[math.cos(w_), -math.sin(w_), 0], [math.sin(w_), math.cos(w_), 0], [0, 0, 1.0]])
            B.xform(mk, R, (0.4, y, zv + 0.002)); continue
        for (xa, xb) in ((-bi / 2 + 0.02, -0.0), (0.0, bi / 2 - 0.02)):
            xs = np.linspace(xa, xb, 9)
            for a, b in zip(xs[:-1], xs[1:]):
                xm = (a + b) / 2; z = zv + delle(xm, y)
                B.box(m["zink"], a, b, y - 0.012, y + 0.012, z, z + 0.007, ch=0.002, col=False)
    for i in range(NS):
        for f in (0.33, 0.67):
            y = -i * sh - f * sh
            for (xa, xb) in ((-bi / 2 + 0.08, -0.06), (0.06, bi / 2 - 0.08)):
                if (fy0 - 0.05 < y < fy1 + 0.05) and xb > -fx - 0.05 and xa < fx + 0.05:
                    for (a2, b2) in ((xa, -fx - 0.06), (fx + 0.06, xb)):
                        if b2 - a2 > 0.1: _sicke(B, m, a2, b2, y, zv, delle)
                    continue
                _sicke(B, m, xa, xb, y, zv, delle)
    for x in np.linspace(-bi / 2 + 0.05, bi / 2 - 0.05, int(w)):                            # Rollenhalter an den Fugen (Seite)
        pass
    for i in range(1, NS):
        for xs_ in (-bi / 2 + 0.03, bi / 2 - 0.03):
            A.kalotte(B, m["niet"], xs_, -i * sh, zv + 0.007 + delle(xs_, -i * sh), 0.006, 1)


def _sicke(B, m, xa, xb, y, zv, delle):
    xs = np.linspace(xa, xb, max(2, int((xb - xa) / 0.25) + 1))
    for a, b in zip(xs[:-1], xs[1:]):
        z = zv + delle((a + b) / 2, y)
        B.box(m["rot"], a, b, y - 0.006, y + 0.006, z - 0.001, z + 0.0025, ch=0.0015, col=False)


def endleiste(B, m, w, hp):
    bi = w - 2 * ZB - 0.01
    B.box(m["anthrazit"], -bi / 2, bi / 2, -hp, -hp + 0.05, -0.03, 0.03, ch=0.004, col=False)
    B.box(m["dichtung"], -bi / 2 + 0.01, bi / 2 - 0.01, -hp - 0.02, -hp, -0.018, 0.018, ch=0.004, col=False)
    for x in np.linspace(-bi / 2 + 0.1, bi / 2 - 0.1, 6): A.kalotte(B, m["niet"], x, -hp + 0.025, 0.03, 0.006, 1)
    B.tube(m["zink"], (-0.12, -hp + 0.09, 0.03), (0.12, -hp + 0.09, 0.03), 0.012, segs=10, caps=True, col=False)    # Zuggriff
    for x in (-0.12, 0.12): B.tube(m["zink"], (x, -hp + 0.09, 0.0225), (x, -hp + 0.09, 0.03), 0.009, segs=8, caps=True, col=False)


def zarge(M, m, w, h, zf, zc):
    zv, zh = zf + ZT / 2, zf - ZT / 2
    for s in (-1, 1):
        x0, x1 = (-w / 2, -w / 2 + ZB) if s < 0 else (w / 2 - ZB, w / 2)
        M.box(m["anthrazit"], x0, x1, 0.0, h - KH, zh, zv, ch=0.008)
        for y in np.arange(0.25, h - KH - 0.1, 0.45):
            for sz, z in ((1, zv), (-1, zh)): A.kalotte(M, m["niet"], (x0 + x1) / 2, y, z, 0.007, sz)
        M.box(m["schwarz"], x0 + (0.02 if s < 0 else 0.0), x1 - (0.0 if s < 0 else 0.02), 0.02, h - KH, zc - 0.03, zc + 0.03, ch=0.0, col=False) if False else None
    kz0, kz1 = max(-0.5, zf - KT / 2), min(0.5, zf + KT / 2)
    M.box(m["anthrazit"], -w / 2, w / 2, h - KH, h, kz0, kz1, ch=0.01)                    # Sturzkasten
    for x in np.linspace(-w / 2 + 0.2, w / 2 - 0.2, int(w * 2)):
        A.kalotte(M, m["niet"], x, h - 0.05, kz1, 0.007, 1); A.kalotte(M, m["niet"], x, h - KH + 0.05, kz1, 0.007, 1)
    M.box(m["zink"], -w / 2 + ZB, w / 2 - ZB, 0.0, 0.012, zh + 0.03, zv - 0.03, ch=0.002)    # Bodenschiene


def name(w, h, lage=None, zust="heil", grund=False, verklemmt=False):
    base = "ls_block_hallentor_feuerwehr_%dx%d" % (w, h)
    if grund: return base + ("_verklemmt" if verklemmt else "")
    return "%s_%s%s" % (base, lage, "" if zust == "heil" else "_" + zust)


def baue(w, h, lage, zust, out, grund=False, verklemmt=False):
    zf = LAGEN[lage]; nm = name(w, h, lage, zust, grund, verklemmt)
    rng = np.random.default_rng(zlib.crc32(repr(("p79", w, h, lage, zust, verklemmt)).encode()))
    m = mats(zust); M = Mesh(); zarge(M, m, w, h, zf, zf)
    ytop = h - KH; hp = ytop - 0.02
    beulen = []
    if zust in ("beschaedigt", "zerstoert"):
        for _ in range(1 if zust == "beschaedigt" else 3):
            beulen.append((rng.uniform(-w / 2 + 0.8, w / 2 - 0.8), -hp + rng.uniform(0.5, 1.4), rng.uniform(0.5, 0.8), rng.uniform(0.35, 0.55), rng.uniform(0.06, 0.1), rng.uniform(0, math.pi)))
    def delle(x, y):
        z = 0.0
        for (cx, cy, rx, ry, t, a) in beulen:
            d = math.hypot((x - cx) / rx, (y - cy) / ry)
            lx = (x - cx) * math.cos(a) + (y - cy) * math.sin(a); ly = -(x - cx) * math.sin(a) + (y - cy) * math.cos(a)
            z -= t * max(0.0, 1 - d) ** 1.5 + 0.02 * max(0.0, 1 - abs(ly) / 0.04) * max(0.0, 1 - abs(lx) / (rx * 0.9))
        return max(z, -0.12)
    pz = Mesh(); panzer(pz, m, w, hp, zust, rng, delle)
    bl = Mesh(); endleiste(bl, m, w, hp)
    bi = w - 2 * ZB - 0.01
    bl.cols.append(("box", (-bi / 2, bi / 2, -hp, 0.0, -0.03, 0.03)))
    kd = dict(umdrehungen_gesamt=int(round(hp * 3.5)), kurbel_sekunden_pro_umdrehung=1.86, drehrichtung_auf="uhrzeigersinn", wellen_achse="+Z",
              mittelpunkt_hoehe_m=1.1, griff_radius_m=0.25, modell="ls_block_tor_handkurbel_gross_1x1")
    zk = max(-0.49, min(0.49, zf - 0.2))
    empties = [dict(name="ls_crank_mount", parent=nm, t=(round(w / 2 - ZB / 2, 3), 1.1, round(zk, 3)), extras=dict(art="handkurbel"))]
    extras = dict(block_masse=[w, h, 1], lage=lage, zustand=zust, variante="feuerwehr", bauart="sektionaltor_%dx%d" % (w, h), remaster_von_alt=True,
                  alt_masse_m=[w + 0.4, 4.12, 0.34], oeffnung_licht=[round(bi, 3), round(ytop - 0.02, 3)], textur_quelle=TQ,
                  braucht_strom=True, strom_fallback="handkurbel", verbrauch_w=400, kurbel=kd,
                  quellen=["CC0 ls_stahl_feuerrot/ls_stahl_anthrazit/ls_stahl_verzinkt/ls_dichtung aus altem GLB (Welle 14/15), Poly Haven CC0 rusty_metal_02"])
    if zust == "zerstoert" or verklemmt:
        auf = 0.42 if verklemmt else 0.18
        s_ = 1 - auf
        for d in pz.prims.values():                                                        # Panzer teilweise eingezogen (wie Wickeln), schief
            P = np.array(d["P"]); P[:, 1] *= s_; d["P"] = [tuple(p) for p in P]
        bl.xform(({}, 0), None, (0, hp * auf, 0))
        tilt = math.radians(1.6 if verklemmt else 2.6) * (1 if rng.random() < 0.5 else -1)
        R = np.array([[math.cos(tilt), -math.sin(tilt), 0], [math.sin(tilt), math.cos(tilt), 0], [0, 0, 1.0]])
        for B_ in (pz, bl): B_.xform(({}, 0), R, (0, ytop, zf))
        bl.cols[:] = []
        M.cols.append(("box", (-bi / 2, bi / 2, ytop - hp * s_ - 0.05, ytop, zf - 0.03, zf + 0.03)))
        from p46_stahltuer_alt import merge
        merge(M, pz); merge(M, bl)
        M.einpassen((-w / 2, 0.0, -0.5), (w / 2, h, 0.5), rand=0.01)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, empties=empties, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info=("verklemmt ca. 40 % offen, schief in den Schienen" if verklemmt else "Tor schief verklemmt, Beulen, Fenster raus"),
                         **({"variante_alt": "verklemmt"} if verklemmt else {})))
    os.environ["LS_COLNAME"] = "-col"
    T = 3.2 if w <= 4 else 3.8; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    sc = [(1, max(0.025, 1 - k), 1) for k in ks]
    hub = [(0.0, ytop + k * hp, zf) for k in ks]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="translation", values=hub), dict(node="panzer", path="scale", values=sc)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="translation", values=hub[::-1]), dict(node="panzer", path="scale", values=sc[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"panzer": pz, "blatt": bl}, part_t={"panzer": [0.0, ytop, zf], "blatt": [0.0, ytop, zf]},
                     anims=anims, empties=empties, extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="sektional_hoch"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    gs = [tuple(map(int, g.split("x"))) for g in _arg(2, ["%dx%d" % g for g in GROESSEN])]
    for (w, h) in gs:
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(w, h, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        log.append(baue(w, h, "mitte", "heil", OUT, grund=True))
        log.append(baue(w, h, "mitte", "heil", OUT, grund=True, verklemmt=True))
    json.dump(log, open(os.path.join(OUT, "p79_log.json"), "w"), indent=1)
