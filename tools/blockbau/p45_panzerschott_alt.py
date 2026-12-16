"""P45 Bunker-Panzerschott 2x2 im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10";
Remaster-Skill ls-block-remaster; Master v19 Kap. 04d). Vorlage: alt_referenz/ls_block_bunker_panzerschott_2x2.jpg (B 2,0 x H 2,0 x T 0,6):
schwerer dunkler Sturzkasten mit Laufschiene und Laufwagen oben, zwei helle (grau-weisse, rostige) Schiebefluegel mit Fuellungen,
Nietrand und Griffstangen, links/rechts oliv lackierte, genietete Panzerplatten (Taschen, in die die Fluegel beim Oeffnen fahren),
dunkle Schwelle. Gleiche ID wie alt, CC0 (Poly Haven), alle Lagen und Zustaende.
Oeffnen: blatt / blatt2 VERSCHIEBEN nach aussen hinter die Panzerplatten (bleibt in der Zelle, kein Schwenkraum).
IDs: ls_block_bunker_panzerschott_2x2 (= mitte, heil) und ls_block_bunker_panzerschott_2x2_<mitte|vorn|hinten>[_zustand]."""
import os, sys, math, json, zlib
import numpy as np
import p44_bunker_alt as A          # setzt die Haken in p43, liefert mats/niet/nietreihe/schild
import phmat as PH
from glbbau import Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p45"
ID = "ls_block_bunker_panzerschott_2x2"
B_, H_, T_ = 2.0, 2.0, 0.6
LAGEN = {"mitte": 0.0, "vorn": 0.19, "hinten": -0.19}        # Tiefe 0,6 -> +-0,19 bleibt in der Zelle
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
XO = 0.6            # halbe lichte Oeffnung
YS = 1.70           # Unterkante Sturzkasten
FL_B = 0.62         # Fluegelbreite (10 cm Ueberdeckung in der Mitte / an den Platten)


def mats(zust):
    m = A.mats("oliv", zust); verw = zust != "heil"
    r = {"heil": 0.35, "verwittert": 0.55, "beschaedigt": 0.6, "zerstoert": 0.75}[zust]
    # Fluegel: hell grau-weisser Lack mit Rostpunkten wie alt (Scan blue_metal_plate entsaettigt + rusty_metal_02 fein)
    m["hell"] = PH.mat("blue_metal_plate", 2.5, name="ls_panzerschott_hell_%s" % zust, tint=(150, 160, 162), grau=0.4, dunkel=0.78, ruhig=0.0, n=1024,
                       metal=0.0, rough_add=0.25, rost_von="rusty_metal_02", rost=r * 1.3, rost_fein=4, rost_ton=0.7)
    return m


def nieten_feld(M, m, x0, x1, y0, y1, z, s, ax=0.16, ay=0.16):
    for x in np.arange(x0, x1 + 1e-6, ax):
        for y in np.arange(y0, y1 + 1e-6, ay): A.niet(M, m, x, y, z, s, r=0.016)


def rahmen(M, m, zf):
    """Feste Teile: Sturzkasten, Schwelle, Panzerplatten links/rechts, Rueckwand-Zarge."""
    zv, zh = zf + T_ / 2, zf - T_ / 2
    M.box(m["dunkel"], -B_ / 2, B_ / 2, YS, H_, zh, zv, ch=0.015)                                   # Sturzkasten
    M.box(m["dunkel"], -B_ / 2 - 0.0, B_ / 2, H_ - 0.03, H_, zv - 0.01, zv + 0.0, ch=0.004, col=False)
    for x in np.arange(-0.9, 0.91, 0.2): A.niet(M, m, x, YS + 0.05, zv, 1, r=0.014); A.niet(M, m, x, H_ - 0.06, zv, 1, r=0.014)
    # Laufschiene vorn unter dem Kasten + Laufwagen/Haenger in der Mitte (wie alt)
    M.box(m["stahl"], -B_ / 2 + 0.05, B_ / 2 - 0.05, YS - 0.06, YS, zf + 0.06, zf + 0.14, ch=0.006)
    M.box(m["dunkel"], -0.22, 0.22, YS + 0.02, YS + 0.2, zv, zv + 0.0, ch=0.004, col=False)
    M.box(m["dunkel"], -0.18, 0.18, YS + 0.06, YS + 0.18, zv - 0.06, zv - 0.0, ch=0.006, col=False)
    M.tube(m["stahl"], (-0.15, YS + 0.12, zv - 0.03), (0.15, YS + 0.12, zv - 0.03), 0.025, segs=12, col=False)
    M.box(m["dunkel"], -B_ / 2, B_ / 2, 0.0, 0.06, zh, zv, ch=0.01)                                  # Schwelle
    M.box(m["gelb"], -XO, XO, 0.06, 0.068, zv - 0.06, zv, ch=0.002, col=False)                       # Trittkante gelb, abgetreten
    # Panzerplatten (Taschen): vorn oliv genietet, dahinter Hohlraum fuer den Fluegel, hinten Rueckwand
    for sg in (-1, 1):
        xa, xb = sorted((sg * XO, sg * B_ / 2))
        M.box(m["lack"], xa, xb, 0.06, YS, zv - 0.05, zv, ch=0.008)                                  # Vorderplatte
        M.box(m["dunkel"], xa, xb, 0.06, YS, zh, zh + 0.06, ch=0.008)                                # Rueckplatte
        M.box(m["dunkel"], sg * B_ / 2 - (0.05 if sg > 0 else 0), sg * B_ / 2 + (0.05 if sg < 0 else 0), 0.06, YS, zh, zv, ch=0.008)   # Stirn aussen
        nieten_feld(M, m, xa + 0.05, xb - 0.05, 0.14, YS - 0.06, zv, 1, ax=(xb - xa - 0.1) / 2, ay=0.18)
        M.box(m["dunkel"], sg * XO - 0.03, sg * XO + 0.03, 0.06, YS, zv - 0.04, zv + 0.012, ch=0.006, col=False)   # Anschlagleiste
    # innere Laibung hinten (Licht dicht): dunkle Zargenleiste hinter den Fluegeln
    M.box(m["dunkel"], -XO - 0.04, XO + 0.04, YS - 0.05, YS, zh + 0.06, zf + 0.06, ch=0.004, col=False)


def fluegel(m, sg, zust, rng):
    """Schiebefluegel, lokal um seinen Drehpunkt (Mitte unten der Fluegel-Ebene). sg = -1 links, +1 rechts."""
    F = Mesh(); xa, xb = (-FL_B, 0.0) if sg < 0 else (0.0, FL_B); ft = 0.07
    F.box(m["hell"], xa, xb, 0.075, YS - 0.07, -ft / 2, ft / 2, ch=0.008)
    for (y0, y1) in ((0.2, 0.86), (0.98, YS - 0.2)):                                                 # Fuellungen (Rahmen + vertiefte Platte)
        for (x0, x1) in ((xa + 0.08, (xa + xb) / 2 - 0.02), ((xa + xb) / 2 + 0.02, xb - 0.08)):
            for (a, b, c, d) in ((x0, x1, y0, y0 + 0.035), (x0, x1, y1 - 0.035, y1), (x0, x0 + 0.035, y0, y1), (x1 - 0.035, x1, y0, y1)):
                F.box(m["hell"], a, b, c, d, ft / 2, ft / 2 + 0.014, ch=0.004, col=False)
    xr = xb - 0.03 if sg < 0 else xa + 0.03                                                          # Stossleiste in der Mitte
    F.box(m["dunkel"], min(xr, xr - sg * 0.05), max(xr, xr - sg * 0.05), 0.075, YS - 0.07, ft / 2, ft / 2 + 0.02, ch=0.004, col=False)
    for y in np.arange(0.12, YS - 0.1, 0.16):
        A.niet(F, m, xa + 0.035, y, ft / 2, 1, r=0.014); A.niet(F, m, xb - 0.035, y, ft / 2, 1, r=0.014)
    for x in np.linspace(xa + 0.1, xb - 0.1, 4):
        A.niet(F, m, x, 0.11, ft / 2, 1, r=0.014); A.niet(F, m, x, YS - 0.11, ft / 2, 1, r=0.014)
    for yg in (0.92,):                                                                               # Griffstange + Riegel (wie alt)
        xg0, xg1 = (xa + 0.12, xb - 0.12)
        F.tube(m["dunkel"], (xg0, yg, ft / 2 + 0.07), (xg1, yg, ft / 2 + 0.07), 0.016, segs=10, col=False)
        for xg in (xg0 + 0.03, xg1 - 0.03): F.box(m["dunkel"], xg - 0.02, xg + 0.02, yg - 0.03, yg + 0.03, ft / 2, ft / 2 + 0.07, ch=0.004, col=False)
    xh = (xa + xb) / 2                                                                               # Laufrolle oben (Haenger)
    F.box(m["dunkel"], xh - 0.08, xh + 0.08, YS - 0.07, YS - 0.03, -0.02, 0.02, ch=0.004, col=False)
    F.box(m["dunkel"], (xa if sg > 0 else xb - 0.05), (xa + 0.05 if sg > 0 else xb), 0.075, YS - 0.07, -ft / 2 - 0.012, -ft / 2, ch=0.003, col=False)
    if zust in ("beschaedigt", "zerstoert"):                                                         # Einschlaege/Dellen = flache Kalotten aus dunklem Blech
        for _ in range(3 if zust == "beschaedigt" else 6):
            cx, cy = rng.uniform(xa + 0.12, xb - 0.12), rng.uniform(0.3, YS - 0.3); r = rng.uniform(0.03, 0.06)
            F.tube(m["dunkel"], (cx, cy, ft / 2 + 0.001), (cx, cy, ft / 2 + 0.006), r, segs=12, col=False)
    F.cols.append(("box", (xa, xb, 0.075, YS - 0.07, -ft / 2, ft / 2)))
    return F


def baue(lage, zust, out, grund=False):
    zf = LAGEN[lage]; nm = ID if grund else "%s_%s%s" % (ID, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((lage, zust)).encode()))
    m = mats(zust); M = Mesh(); rahmen(M, m, zf)
    zfl = zf + 0.10                                    # Fluegelebene hinter den Panzerplatten (vorn bei zv-0,05)
    L, R = fluegel(m, -1, zust, rng), fluegel(m, 1, zust, rng)
    pt = {"blatt": [0.0, 0.0, zfl], "blatt2": [0.0, 0.0, zfl]}
    extras = dict(block_masse=[2, 2, 1], lage=lage, zustand=zust, variante="oliv_hell", bauart="panzerschott_2x2", remaster_von_alt=True,
                  alt_masse_m=[2.0, 2.0, 0.6], oeffnung_licht=[round(2 * XO, 3), round(YS - 0.068, 3)], aufschlag="schiebend",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, schwenkraum_m=0.0,
                  quellen=["Poly Haven CC0: green_metal_rust, blue_metal_plate, metal_plate_02, rusty_metal_02"],
                  textur_quelle="fab-angeglichen:green_metal_rust+blue_metal_plate (Original mat_rahmen_*/mat_rahmen_panzer_oliv nur lokal, Lizenz offen; Ton am alten Spielbild), Rost cc0:rusty_metal_02")
    if zust == "zerstoert":          # linker Fluegel aus der Schiene gesprungen: unten nach innen gerutscht, oben verkantet; rechter halb offen
        mk = ({}, 0); a = math.radians(rng.uniform(4, 7))
        L.xform(mk, np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1.0]]), (-0.15, -0.02, 0.0))
        mk = ({}, 0); R.xform(mk, None, (0.32, 0.0, 0.0))
        for B, t in ((L, pt["blatt"]), (R, pt["blatt2"])):
            mk = ({}, 0); B.xform(mk, None, t)
            for k_, d in B.prims.items():
                if k_ in M.prims:
                    o = len(M.prims[k_]["P"])
                    for key in ("P", "N", "T", "C", "S"): M.prims[k_].setdefault(key, []).extend(d.get(key, []))
                    M.prims[k_]["I"].extend([i + o for i in d["I"]])
                else: M.prims[k_] = d
            M.cols.extend(B.cols)
        M.einpassen((-1.0, 0.0, -0.5), (1.0, 2.0, 0.5))
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="linker Fluegel aus der Laufschiene gesprungen und verkantet, rechter halb offen festgefahren"))
    os.environ["LS_COLNAME"] = "-col"
    T = 2.4; ks = [0.0, 0.25, 0.5, 0.75, 1.0]; weg = FL_B - 0.02
    def kan(n, sg, rev):
        v = [(sg * weg * (1 - math.cos(math.pi * k)) / 2 + 0.0, 0.0, zfl) for k in ks]
        return dict(node=n, path="translation", values=v[::-1] if rev else v)
    anims = [dict(name="open", times=[k * T for k in ks], kanaele=[kan("blatt", -1, False), kan("blatt2", 1, False)]),
             dict(name="close", times=[k * T for k in ks], kanaele=[kan("blatt", -1, True), kan("blatt2", 1, True)])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": L, "blatt2": R}, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="schieben", fahrweg_x=round(weg, 3)))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    ls = A._arg(2, list(LAGEN)); zs = A._arg(3, ZUSTAENDE)
    for l in ls:
        for z in zs:
            r = baue(l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    r = baue("mitte", "heil", OUT, grund=True); log.append(r); print(r["name"])
    json.dump(log, open(os.path.join(OUT, "p45_log.json"), "w"), indent=1)
