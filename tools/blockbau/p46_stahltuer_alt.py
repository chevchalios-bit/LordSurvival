"""P46 Stahltueren im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster;
Master v19 Kap. 04d). Vorlagen: alt_referenz/ls_block_stahltuer_industrie_1x2_mitte.jpg, ls_block_stahltuer_lager_1x2_mitte.jpg.
- industrie: grau lackiertes Stahlblatt mit starkem Flugrost, Drahtglas-Fenster oben, Trittblech unten, Drueckergarnitur mit Langschild,
  Obentuerschliesser, anthrazit Zarge. Alt 1,01 x 2,0 x 0,19.
- lager: dunkelblau-anthrazit Blatt mit grossen Rostflecken, Knauf, schwere Zarge, Betonstufe davor. Alt 1,2 x 2,1 x 0,55 (ragte aus
  der Zelle) -> jetzt im Blockraster 1 x 2 (Blockraster-Regel Lord 16.12. 08:23/08:25), Stufe in der Zelle.
Gleiche IDs, CC0 (Poly Haven), Lagen _mitte/_vorn/_hinten, Zustaende heil/verwittert/beschaedigt/zerstoert; lager zusaetzlich _offen
(statisch offen, wie alt). Knotenvertrag: Wurzel + -col, Fluegel "blatt" dreht um die Bandachse (y), Clips open/close, Ruhelage zu."""
import os, sys, math, json, zlib
import numpy as np
import p44_bunker_alt as A
import phmat as PH
from glbbau import Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p46"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ARTEN = ["industrie", "lager"]
LAGEN = {"mitte": 0.0, "vorn": 0.36, "hinten": -0.36}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ZB, ZT = 0.06, 0.12           # Zargenbreite, Zargentiefe
FT = 0.05                     # Blattdicke
H = 2.0


def mats(art, zust):
    verw = zust != "heil"; r = {"heil": 0.45, "verwittert": 0.65, "beschaedigt": 0.7, "zerstoert": 0.85}[zust]   # auch heil benutzt (Lord 18:35)
    m = dict(dunkel=PH.mat("metal_plate_02", 2.0, name="ls_stt_zarge%s" % ("_alt" if verw else ""), n=512, grau=0.7, dunkel=0.45,
                           rost_von="rusty_metal_02", rost=0.25 + 0.2 * verw, rost_fein=3, rost_ton=0.6),
             stahl=PH.mat("metal_plate_02", 2.0, name="ls_stt_beschlag", n=256, grau=0.8, dunkel=0.85),
             gummi=PH.farbe("ls_stt_dichtung", (22, 22, 22), rough=0.85),
             glas=PH.farbe("ls_stt_drahtglas", (38, 46, 48), rough=0.12, metal=0.0),
             beton=PH.mat("concrete", 4.0, name="ls_stt_stufe%s" % ("_alt" if verw else ""), n=1024, metal=0.0, dunkel=1.05 if not verw else 0.9))
    m["niet"] = m["stahl"]
    if art == "industrie":       # grau, feiner Flugrost wie alt (viele kleine rote Punkte)
        m["blatt"] = PH.mat("blue_metal_plate", 2.5, name="ls_stt_ind_%s" % zust, tint=(150, 158, 160), grau=0.55, dunkel=0.8, n=1024, metal=0.0,
                            rough_add=0.3, rost_von="rusty_metal_02", rost=r * 1.4, rost_fein=6, rost_ton=0.6)
        m["tritt"] = PH.mat("metal_plate_02", 2.0, name="ls_stt_tritt", n=512, grau=0.6, dunkel=0.95, rost_von="rusty_metal_02", rost=0.2, rost_fein=4, rost_ton=0.6)
    else:                        # Lords Texturregel 20:04: Original-CC0 des alten Blocks (ls_stahl_verzinkt = stahl_verzinkt_rostadern, 2K-Fassung),
        # Zarge ls_stahl_anthrazit, Stufe ls_beton (aus altem GLB); metallisch wie alt (spiegelt den Himmel = blau mit Rostwolken im Spiel)
        fl = {"heil": 0.0, "verwittert": 0.1, "beschaedigt": 0.16, "zerstoert": 0.24}[zust]
        ro = dict(rost_von="rusty_metal_02", rost=0.45, rost_flecken=fl, saat=13, rost_farbe=(0.8, 0.58, 0.44), rost_ton=0.5) if verw else {}
        m["blatt"] = PH.mat("stahl_verzinkt_rostadern_hq", 1.0, name="ls_stt_lager_%s" % zust, n=1024, metal=1.0, dunkel=0.72, rough_add=0.05 * verw, **ro)
        m["dunkel"] = PH.mat("ls_stahl_anthrazit", 1.0, name="ls_stt_lager_zarge%s" % ("_alt" if verw else ""), n=512, metal=1.0, ausschnitt=(0.2, 0.2, 0.8, 0.8),
                             **(dict(rost_von="rusty_metal_02", rost=0.25, rost_fein=2, rost_ton=0.5) if verw else {}))
        m["beton"] = PH.mat("ls_beton", 1.0, name="ls_stt_lager_stufe%s" % ("_alt" if verw else ""), n=1024, metal=0.0, dunkel=1.0 if not verw else 0.88)
        m["stahl"] = m["niet"] = PH.mat("ls_chrom_matt", 1.0, name="ls_stt_lager_beschlag", n=256, metal=1.0)
        m["tritt"] = m["dunkel"]
    return m


def zarge(M, m, zf, art):
    zv, zh = zf + ZT / 2, zf - ZT / 2
    for x0, x1 in ((-0.5, -0.5 + ZB), (0.5 - ZB, 0.5)):
        M.box(m["dunkel"], x0, x1, 0.0, H, zh, zv, ch=0.006)
    M.box(m["dunkel"], -0.5, 0.5, H - ZB, H, zh, zv, ch=0.006)
    M.box(m["gummi"], -0.5 + ZB, 0.5 - ZB, H - ZB - 0.008, H - ZB, zf - 0.01, zf + 0.01, ch=0.0, col=False)
    for x in (-0.5 + ZB, 0.5 - ZB - 0.008): M.box(m["gummi"], x, x + 0.008, 0.02, H - ZB, zf - 0.01, zf + 0.01, ch=0.0, col=False)
    if art == "lager":           # Betonstufe vor der Tuer (in der Zelle) + Schwelle
        M.box(m["beton"], -0.5, 0.5, 0.0, 0.16, zv, min(0.5, zv + 0.3), ch=0.012)
        M.box(m["dunkel"], -0.5 + ZB, 0.5 - ZB, 0.0, 0.02, zh, zv, ch=0.003)
    else:
        M.box(m["stahl"], -0.5 + ZB, 0.5 - ZB, 0.0, 0.012, zh, zv, ch=0.002)


def blatt(m, art, zust, rng):
    """Fluegel lokal zur Bandachse (x=0 = Band links, Blatt bis +bw, z=0 = Blattmitte)."""
    B = Mesh(); bw = 1.0 - 2 * ZB - 0.008; y0, y1 = 0.015, H - ZB - 0.006
    zf_ = FT / 2
    gx0, gx1, gy0, gy1 = bw / 2 - 0.13, bw / 2 + 0.13, 1.32, 1.72
    if art == "industrie":      # Blatt mit Ausschnitt fuer das Fenster
        for (a, b, c, d) in ((0.004, bw, y0, gy0), (0.004, bw, gy1, y1), (0.004, gx0, gy0, gy1), (gx1, bw, gy0, gy1)):
            B.box(m["blatt"], a, b, c, d, -FT / 2, FT / 2, ch=0.0, col=False)       # ohne Fase: keine Fugenlinie zwischen den Teilen
    else:
        B.box(m["blatt"], 0.004, bw, y0, y1, -FT / 2, FT / 2, ch=0.004, col=False)
    if art == "industrie":
        # Drahtglasfenster oben (Rahmen + Glas mit Drahtgitter)
        B.box(m["glas"], gx0, gx1, gy0, gy1, -0.004, 0.004, ch=0.0, col=False)
        for (a, b, c, d) in ((gx0 - 0.03, gx1 + 0.03, gy0 - 0.03, gy0), (gx0 - 0.03, gx1 + 0.03, gy1, gy1 + 0.03), (gx0 - 0.03, gx0, gy0, gy1), (gx1, gx1 + 0.03, gy0, gy1)):
            for sz in (1, -1): B.box(m["blatt"], a, b, c, d, sz * zf_, sz * (zf_ + 0.012), ch=0.003, col=False)
        for k in range(1, 9): B.box(m["stahl"], gx0, gx1, gy0 + k * (gy1 - gy0) / 9 - 0.001, gy0 + k * (gy1 - gy0) / 9 + 0.001, 0.0045, 0.0055, ch=0.0, col=False)
        for k in range(1, 6): B.box(m["stahl"], gx0 + k * (gx1 - gx0) / 6 - 0.001, gx0 + k * (gx1 - gx0) / 6 + 0.001, gy0, gy1, 0.0045, 0.0055, ch=0.0, col=False)
        B.box(m["tritt"], 0.03, bw - 0.03, 0.03, 0.28, zf_, zf_ + 0.003, ch=0.001, col=False)                     # Trittblech
        for x in np.linspace(0.06, bw - 0.06, 6): A.niet(B, m, x, 0.055, zf_ + 0.003, 1, r=0.007); A.niet(B, m, x, 0.255, zf_ + 0.003, 1, r=0.007)
        # Drueckergarnitur mit Langschild (beidseitig)
        for sz in (1, -1):
            B.box(m["stahl"], bw - 0.11, bw - 0.07, 0.92, 1.18, sz * zf_, sz * (zf_ + 0.008), ch=0.003, col=False)
            B.tube(m["stahl"], (bw - 0.09, 1.08, sz * (zf_ + 0.008)), (bw - 0.09, 1.08, sz * (zf_ + 0.06)), 0.01, segs=10, col=False)
            B.tube(m["stahl"], (bw - 0.09, 1.08, sz * (zf_ + 0.06)), (bw - 0.24, 1.08, sz * (zf_ + 0.06)), 0.01, segs=10, col=False)
        # Obentuerschliesser (Gehaeuse auf dem Blatt, Arm zur Zarge)
        B.box(m["stahl"], 0.08, 0.36, H - ZB - 0.12, H - ZB - 0.06, zf_, zf_ + 0.045, ch=0.006, col=False)
        B.box(m["stahl"], 0.33, 0.56, H - ZB - 0.07, H - ZB - 0.055, zf_ + 0.03, zf_ + 0.045, ch=0.002, col=False)
    else:
        for sz in (1, -1):        # Knauf/Kurzschild (wie alt)
            B.box(m["stahl"], bw - 0.1, bw - 0.06, 0.98, 1.16, sz * zf_, sz * (zf_ + 0.008), ch=0.003, col=False)
            B.box(m["stahl"], bw - 0.12, bw - 0.04, 1.04, 1.1, sz * (zf_ + 0.008), sz * (zf_ + 0.045), ch=0.008, col=False)
        for y in (0.3, 1.0, 1.7):   # aufgesetzte Sicken (Stahlzarge-Tuer)
            B.box(m["blatt"], 0.05, bw - 0.05, y - 0.015, y + 0.015, zf_, zf_ + 0.006, ch=0.003, col=False)
    for y in (0.25, H - 0.35):       # Baender
        B.tube(m["stahl"], (-0.006, y, 0.0), (-0.006, y + 0.13, 0.0), 0.014, segs=10, col=False)
    if zust in ("beschaedigt", "zerstoert"):
        for _ in range(2 if zust == "beschaedigt" else 5):
            cx, cy = rng.uniform(0.15, bw - 0.15), rng.uniform(0.3, 1.8); r = rng.uniform(0.04, 0.08)
            B.tube(m["dunkel"], (cx, cy, zf_ - 0.002), (cx, cy, zf_ + 0.004), r, segs=12, col=False)
    B.cols.append(("box", (0.0, bw, y0, y1, -FT / 2, FT / 2)))
    return B, bw


def name(art, lage, zust, offen=False, grund=False):
    base = "ls_block_stahltuer_%s_1x2" % art
    if grund: return base + ("_offen" if offen else "")
    return "%s_%s%s%s" % (base, lage, "" if zust == "heil" else "_" + zust, "_offen" if offen else "")


def merge(M, B):
    for k_, d in B.prims.items():
        if k_ in M.prims:
            o = len(M.prims[k_]["P"])
            for key in ("P", "N", "T", "C", "S"): M.prims[k_].setdefault(key, []).extend(d.get(key, []))
            M.prims[k_]["I"].extend([i + o for i in d["I"]])
        else: M.prims[k_] = d
    M.cols.extend(B.cols)


def baue(art, lage, zust, out, offen=False, grund=False):
    zf = LAGEN[lage]; nm = name(art, lage, zust, offen, grund)
    rng = np.random.default_rng(zlib.crc32(repr((art, lage, zust, offen)).encode()))
    m = mats(art, zust); M = Mesh(); zarge(M, m, zf, art)
    B, bw = blatt(m, art, zust, rng)
    xb = -0.5 + ZB + 0.004                      # Bandachse an der Zarge innen
    zfl = zf + (0.0 if lage == "mitte" else (-0.02 if lage == "vorn" else 0.02))
    auf = 1 if lage != "vorn" else -1          # Aufschlag nach aussen (+z); vorn buendig -> nach innen, damit das Blatt nicht aus der Zelle schwenkt
    extras = dict(block_masse=[1, 2, 1], lage=lage, zustand=zust, variante=art, bauart="stahltuer_1x2", remaster_von_alt=True,
                  oeffnung_licht=[round(bw - 0.01, 3), round(H - ZB - 0.02, 3)], aufschlag="aussen" if auf > 0 else "innen",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0,
                  quellen=["Poly Haven CC0: blue_metal_plate, metal_plate_02, rusty_metal_02, concrete"],
                  textur_quelle=("cc0:stahl_verzinkt_rostadern_hq+ls_stahl_anthrazit+ls_beton+ls_chrom_matt (Original aus altem GLB), Rost cc0:rusty_metal_02" if art == "lager"
                                 else "fab-angeglichen:blue_metal_plate (Original mat_fluegel_lack_* lokal, grau mit feinem Flugrost), Rost cc0:rusty_metal_02"))
    if art == "lager": extras["alt_masse_m"] = [1.2, 2.1, 0.55]
    if zust == "zerstoert" or offen:
        mk = ({}, 0)
        if offen:
            frei = 0.5 - auf * zfl - FT / 2 - 0.01                    # so weit offen, wie die Zelle erlaubt (hinten/vorn ~75 Grad, mitte angelehnt)
            a = auf * min(math.radians(92), math.asin(min(1.0, frei / bw))); R = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
            B.xform(mk, R, (xb, 0.0, zfl)); info = "offen %d Grad (statisch, wie alt; so weit die Zelle erlaubt)" % round(abs(math.degrees(a)))
        else:       # oberes Band ausgerissen: Blatt kippt um das untere Band nach innen, haengt verkantet in der Zarge
            a = math.radians(rng.uniform(5, 9)); R = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1.0]])
            yaw = auf * math.radians(rng.uniform(10, 18)); Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
            B.xform(mk, Ry @ R, (xb, -0.01, zfl)); info = "oberes Band ausgerissen, Blatt abgesackt und verkantet"
        merge(M, B); M.einpassen((-0.5, 0.0, -0.5), (0.5, 2.0, 0.5), rand=0.0 if offen else 0.01)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[], zustand_info=info,
                         **({"ruhelage": "offen"} if offen else {})))
    os.environ["LS_COLNAME"] = "-col"
    T = 1.2; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [auf * math.radians(100) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xb, 0.0, zfl]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    for a in _arg(2, ARTEN):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(a, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
            if a == "lager":
                r = baue(a, l, "heil", OUT, offen=True); log.append(r); print(r["name"])
        log.append(baue(a, "mitte", "heil", OUT, grund=True))
        if a == "lager": log.append(baue(a, "mitte", "heil", OUT, offen=True, grund=True))
    json.dump(log, open(os.path.join(OUT, "p46_log.json"), "w"), indent=1)
