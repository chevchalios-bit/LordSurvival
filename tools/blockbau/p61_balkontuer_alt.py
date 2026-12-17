"""P61 alte Kunststoff-Balkontueren im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10";
Skill ls-block-remaster; Master v19 Kap. 04d). Vorlagen: block_katalog/tore_bb2/alt_referenz/holztueren/ls_block_balkontuer_*.jpg.

Original (welle_5, Fab-Saetze ls_r3_kunststoff_weiss/alu/stahl/gummi/glas/lack_anthrazit): weisses Kunststoffprofil mit grauen
Laufspuren und feinen Kratzern, breiter Blendrahmen, Fluegelrahmen mit Glasleiste und schwarzer Dichtung, gruenlich-graues Glas,
Edelstahl-Stangengriff mit runder Rosette, dunkle Alu-Bodenschwelle. balkontuer_glas_1x2 (alt 1,04 breit -> ins Raster 1,00) und
balkontuer_doppel_2x2 (alt 2,04 -> 2,00, zwei Fluegel, Griff am linken Fluegel zur Mitte).
Texturquelle: Fab -> nächster CC0-Scan angeglichen: pvc_profil_eben (aus Poly Haven weathered_pvc_tank, Rillen entfernt, QUELLEN.md),
Schwelle/Griff metal_plate_02, Glas eigen (p60.glas_mat mit gruenlichem Ton).

Gleiche IDs (ls_block_balkontuer_<glas_1x2|doppel_2x2>, _mitte/_vorn/_hinten), Zustaende als neue IDs ..._<lage>_<zustand>.
Knotenvertrag: Wurzel + -col, Fluegel "blatt" (+ "blatt2") drehen um die Bandachse (y), Clips open/close, Ruhelage zu; zerstoert statisch."""
import os, sys, math, zlib
import numpy as np
sys.path.insert(0, os.path.dirname(__file__))
import phmat as PH
from glbbau import Mesh, write_glb
import p60_holztuer_alt as P60

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p61"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ARTEN = {"glas_1x2": 1, "doppel_2x2": 2}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
LAGEN = {"mitte": 0.0, "vorn": 0.37, "hinten": -0.37}
H = 2.0
FW, FD = 0.068, 0.075          # Blendrahmen Ansicht / Bautiefe
SW, SD = 0.078, 0.07           # Fluegelrahmen Ansicht / Bautiefe
SCH = 0.025                    # Hoehe Bodenschwelle
GLAS_TON = ((64, 86, 84), 0.8)
QUELLE = dict(quellen=["Poly Haven CC0: weathered_pvc_tank (-> pvc_profil_eben), metal_plate_02"],
              textur_quelle="fab-angeglichen:pvc_profil_eben (aus cc0 weathered_pvc_tank, Original ls_r3_kunststoff_weiss Fab); "
                            "Schwelle/Griff fab-angeglichen:metal_plate_02 (Original ls_r3_alu/stahl/lack_anthrazit Fab), Glas eigen")


def mats(zust):
    st = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}[zust]; sfx = ["", "_alt", "_kaputt"][st]
    t = [(216, 214, 207), (206, 200, 184), (196, 189, 172)][st]
    return dict(
        pvc=PH.mat("pvc_profil_eben", 1.2, name="ls_bt_pvc" + sfx, n=1024, metal=0.0, tint=t, rough_add=0.08 * st),
        dicht=PH.farbe("ls_bt_dichtung", (24, 24, 24), rough=0.8),
        edel=PH.mat("metal_plate_02", 0.4, name="ls_bt_edelstahl" + sfx, n=256, metal=0.9, tint=(178 - 20 * st, 180 - 20 * st, 182 - 22 * st), flach=0.7, rough_add=0.05 * st),
        schwelle=PH.mat("metal_plate_02", 1.0, name="ls_bt_schwelle" + sfx, n=256, metal=0.8, tint=(62, 63, 64), flach=0.3, rough_add=0.1 * st),
        st=st)


def bx(B, mat, x0, x1, y0, y1, z0, z1, ch=0.004, col=False):
    B.box(mat, min(x0, x1), max(x0, x1), min(y0, y1), max(y0, y1), min(z0, z1), max(z0, z1), ch=ch, col=col)


def spuren_mat(zust):
    """Gebrauchsspuren Kunststoff (Bild in Blockkoordinaten 0..1 x 0..1, u = x/Breite, v = 0 oben): graue Laufspuren von oben,
    Schmutz am Fuss, Griffschmutz grau, feine dunkle Kratzer; verwittert gelber mit Algenhauch unten; Druckstellen ab beschaedigt."""
    key = ("bt_spur", zust)
    if key in P60._GLAS: return P60._GLAS[key]
    from PIL import Image, ImageDraw, ImageFilter
    import io
    from glbbau import Mat
    st = {"heil": 0.6, "verwittert": 1.0, "beschaedigt": 1.15, "zerstoert": 1.4}[zust]; rng = np.random.default_rng(zlib.crc32(("bt" + zust).encode()))
    W, Hh = 512, 1024; yy, xx = np.mgrid[0:Hh, 0:W].astype(np.float32); X = xx / W; Y = 1 - yy / Hh
    col = np.zeros((Hh, W, 3), np.float32); al = np.zeros((Hh, W), np.float32); rau = np.full((Hh, W), 0.85, np.float32)
    def rausch(cells):
        r = rng.random(cells).astype(np.float32)
        return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32) / 255
    def leg(a, c, r=None):
        nonlocal col, al, rau
        a = np.clip(a, 0, 1); na = al + a * (1 - al); col = (col * al[..., None] * (1 - a[..., None]) + np.array(c, np.float32) * a[..., None]) / np.maximum(na[..., None], 1e-4)
        if r is not None: rau = rau * (1 - a) + r * a
        al = na
    n1, n2 = rausch((6, 12)), rausch((60, 120))
    streif = np.tile(rng.random(70)[None, :], (Hh, 1)); streif = np.asarray(Image.fromarray((streif * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32) / 255
    leg(np.clip((streif - 0.62) * 2.6, 0, 1) * (0.5 + 0.5 * rausch((10, 40))) * (0.16 + 0.14 * st), (120, 118, 110), 0.9)          # Laufspuren
    leg(np.clip(1 - Y / 0.2, 0, 1) ** 1.4 * (0.2 + 0.2 * st) * (0.4 + 0.9 * n1), (96, 88, 74), 0.95)                                   # Fussschmutz
    if st >= 1.0:
        leg((0.08 + 0.06 * st) * (0.5 + 0.6 * n1), (190, 170, 110), 0.9)                                                               # Vergilbung
        leg(np.clip(1 - Y / 0.08, 0, 1) * 0.35 * st * np.clip((n2 - 0.35) * 2.5, 0, 1), (88, 100, 54), 0.95)                           # Algenhauch
    im = Image.fromarray(np.dstack([np.clip(col, 0, 255), al * 255]).astype(np.uint8), "RGBA"); d = ImageDraw.Draw(im)
    for _ in range(int(40 + 70 * st)):                                                                                                   # feine Kratzer
        x, y = rng.uniform(0, W), rng.uniform(0, Hh); a = rng.uniform(0, math.pi); L = rng.uniform(6, 40)
        d.line((x, y, x + math.cos(a) * L, y + math.sin(a) * L), fill=(110, 108, 100, int(rng.uniform(50, 120))), width=1)
    bio = io.BytesIO(); im.save(bio, "PNG")
    b0 = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(b0, "JPEG")
    orm = np.dstack([np.full_like(rau, 255), rau * 255, np.zeros_like(rau)]); b1 = io.BytesIO(); Image.fromarray(orm[::4, ::4].astype(np.uint8)).save(b1, "JPEG")
    g = Mat("ls_bt_spuren_%s" % zust, "x", custom=(bio.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0, alpha=1.0); g.noatlas = True
    P60._GLAS[key] = g
    return g


def spur(B, mat, xa, xb, ya, yb, z, uofs, ubr, vorn):
    """Spurenbild auf ein Sichtflaechen-Rechteck; u aus (x - uofs)/ubr, v aus der Hoehe (Blockhoehe H)."""
    uv = lambda x, y: (((x - uofs) / ubr) if vorn else (1 - (x - uofs) / ubr), 1 - y / H)
    h = np.array([0, 0, 1.0 if vorn else -1.0])
    B.tri(mat, (xa, ya, z), (xb, ya, z), (xb, yb, z), hint=h, uvs=[uv(xa, ya), uv(xb, ya), uv(xb, yb)])
    B.tri(mat, (xa, ya, z), (xb, yb, z), (xa, yb, z), hint=h, uvs=[uv(xa, ya), uv(xb, yb), uv(xa, yb)])


def rahmen(M, m, w, zc, auf, sp):
    """Blendrahmen (umlaufend, Sturz waagerecht mit Gehrung angedeutet), Bodenschwelle Alu nach aussen (-auf) mit Tropfkante."""
    x0, x1 = -w / 2, w / 2; z0, z1 = zc - FD / 2, zc + FD / 2
    for xa, xb in ((x0, x0 + FW), (x1 - FW, x1)):
        bx(M, m["pvc"], xa, xb, SCH, H - FW, z0, z1, ch=0.005, col=True)
    o = 0.73; mk = M.mark(); bx(M, m["pvc"], x0 + o, x1 + o, H - FW + o, H + o, z0, z1, ch=0.005, col=True); M.xform(mk, None, (-o, -o, 0.0))
    za, zb = sorted((zc + auf * FD / 2, zc - auf * (FD / 2 + 0.09)))
    bx(M, m["schwelle"], x0, x1, 0.0, SCH, za, zb, ch=0.003, col=True)
    zt = zc - auf * (FD / 2 + 0.09); bx(M, m["schwelle"], x0, x1, 0.0, SCH + 0.006, zt, zt + auf * 0.006, ch=0.0)              # Aufkantung aussen
    for s in (1, -1):                                                                                                          # Spuren innen/aussen
        zz = zc + s * (FD / 2 + 0.0012)
        for xa, xb in ((x0, x0 + FW), (x1 - FW, x1)): spur(M, sp, xa, xb, SCH, H - FW, zz, x0, w, s > 0)
        spur(M, sp, x0, x1, H - FW, H, zz, x0, w, s > 0)
    # Anschlagdichtung schwarz im Falz (sichtbarer Strich zwischen Rahmen und Fluegel)
    zd = zc + auf * (FD / 2 - 0.004)
    for xa in (x0 + FW, x1 - FW): bx(M, m["dicht"], xa - 0.003, xa + 0.003, SCH, H - FW, zd - 0.003, zd + 0.003, ch=0.0)
    bx(M, m["dicht"], x0 + FW, x1 - FW, H - FW - 0.003, H - FW + 0.003, zd - 0.003, zd + 0.003, ch=0.0)


def fluegel(m, bw, sg, zust, rng, auf, griff, sp, uofs, ubr, glas_zust, web):
    """Fluegel lokal: Bandachse x = 0, Fluegel nach sg*x, Drehpunkt in der Innenflaeche (z = 0), Profil nach -auf (in den Rahmen)."""
    B = Mesh(); p = m["pvc"]; X = lambda x: sg * x
    yb0, yb1 = SCH + 0.004, H - FW + 0.014; z0, z1 = sorted((0.0, -auf * SD))
    for xa, xb in ((0.0, SW), (bw - SW, bw)): bx(B, p, X(xa), X(xb), yb0, yb1, z0, z1, ch=0.006)
    o = 0.41; mk = B.mark(); bx(B, p, X(SW) + o, X(bw - SW) + o, yb1 - SW + o, yb1 + o, z0, z1, ch=0.006); B.xform(mk, None, (-o, -o, 0.0))
    o = 0.87; mk = B.mark(); bx(B, p, X(SW) + o, X(bw - SW) + o, yb0 + o, yb0 + SW + 0.03 + o, z0, z1, ch=0.006); B.xform(mk, None, (-o, -o, 0.0))
    gx0, gx1 = SW, bw - SW; gy0, gy1 = yb0 + SW + 0.03, yb1 - SW
    zg = -auf * SD / 2                                                         # Glasebene in Profilmitte
    gl = 0.02; zi = sorted((0.0, -auf * 0.022))                                # Glasleisten innen (Drehseite)
    for (a0, a1, c0, c1) in ((gx0, gx1, gy0, gy0 + gl), (gx0, gx1, gy1 - gl, gy1), (gx0, gx0 + gl, gy0, gy1), (gx1 - gl, gx1, gy0, gy1)):
        bx(B, p, X(a0), X(a1), c0, c1, zi[0], zi[1], ch=0.003)
    for zz in (zg + 0.006, zg - 0.006):                                         # schwarze Glasdichtung beidseitig
        for (a0, a1, c0, c1) in ((gx0 + gl - 0.004, gx1 - gl + 0.004, gy0 + gl - 0.004, gy0 + gl), (gx0 + gl - 0.004, gx1 - gl + 0.004, gy1 - gl, gy1 - gl + 0.004),
                                 (gx0 + gl - 0.004, gx0 + gl, gy0 + gl, gy1 - gl), (gx1 - gl, gx1 - gl + 0.004, gy0 + gl, gy1 - gl)):
            bx(B, m["dicht"], X(a0), X(a1), c0, c1, zz - 0.002, zz + 0.002, ch=0.0)
    xa, xb = sorted((X(gx0 + gl - 0.004), X(gx1 - gl + 0.004)))
    P60.scheibe(B, P60.glas_mat(glas_zust, web=web, ton=GLAS_TON), xa, xb, gy0 + gl - 0.004, gy1 - gl + 0.004, zg, glas_zust, rng)
    # Baender (weisse Bandkappen) an der Bandseite, Innenseite
    for yb_ in (yb0 + 0.22, (yb0 + yb1) / 2 + 0.2, yb1 - 0.2):
        B.tube(p, (X(-0.004), yb_ - 0.045, auf * 0.012), (X(-0.004), yb_ + 0.045, auf * 0.012), 0.011, segs=12, col=False)
        bx(B, p, X(-0.004), X(0.03), yb_ - 0.03, yb_ + 0.03, 0.0, auf * 0.006, ch=0.002)
    if griff:                                                                  # Edelstahl-Stangengriff mit Rosette, beidseitig
        xg = X(bw - SW / 2)
        for s, zf in ((auf, 0.0), (-auf, -auf * SD)):
            B.tube(m["edel"], (xg, 1.05, zf), (xg, 1.05, zf + s * 0.008), 0.026, segs=18, col=False)
            for yy in (0.93, 1.17): B.tube(m["edel"], (xg, yy, zf), (xg, yy, zf + s * 0.045), 0.008, segs=10, col=False)
            B.tube(m["edel"], (xg, 0.89, zf + s * 0.045), (xg, 1.21, zf + s * 0.045), 0.0115, segs=14, col=False)
    for s, zf in ((auf, 0.0), (-auf, -auf * SD)):                              # Spurenbild auf Fluegelflaechen
        zz = zf + s * 0.0012
        for (a0, a1, c0, c1) in ((0.0, SW, yb0, yb1), (bw - SW, bw, yb0, yb1), (SW, bw - SW, yb1 - SW, yb1), (SW, bw - SW, yb0, yb0 + SW + 0.03)):
            xa_, xb_ = sorted((X(a0), X(a1))); spur(B, sp, xa_, xb_, c0, c1, zz, uofs, ubr, s > 0)
    B.cols.append(("box", (min(0.0, X(bw)), max(0.0, X(bw)), yb0, yb1, z0, z1)))
    return B


def name(art, lage, zust, grund=False):
    base = "ls_block_balkontuer_%s" % art
    if grund: return base
    return "%s_%s%s" % (base, lage, "" if zust == "heil" else "_" + zust)


def baue(art, lage, zust, out, grund=False):
    nf = ARTEN[art]; w = float(nf); zc = LAGEN[lage]; nm = name(art, lage, zust, grund)
    rng = np.random.default_rng(zlib.crc32(repr((art, lage, zust)).encode()))
    m = mats(zust); M = Mesh(); auf = 1 if lage != "vorn" else -1; sp = spuren_mat(zust)
    rahmen(M, m, w, zc, auf, sp)
    ov = -0.002; lw = w - 2 * FW
    if nf == 1: fl = [("blatt", -w / 2 + FW - ov, +1, lw + 2 * ov, True)]
    else: fl = [("blatt", -w / 2 + FW - ov, +1, lw / 2 + ov - 0.002, True), ("blatt2", w / 2 - FW + ov, -1, lw / 2 + ov - 0.002, False)]
    zp = zc + auf * FD / 2                                                     # Drehpunkt: Innenflaeche Rahmen
    kaputt = {"heil": "heil", "verwittert": "verwittert", "beschaedigt": "beschaedigt", "zerstoert": "zerstoert"}[zust]
    Bs = []
    for i, (n_, xh, sg, bw, griff) in enumerate(fl):
        gz = kaputt if (zust != "beschaedigt" or i == 0) else "verwittert"
        Bs.append((n_, fluegel(m, bw, sg, zust, rng, auf, griff, sp, min(0.0, sg * bw), bw, gz, i == 0), xh, sg, bw))
    extras = dict(block_masse=[nf, 2, 1], lage=lage, zustand=zust, variante=art, bauart="balkontuer_%s" % art, remaster_von_alt=True,
                  alt_masse_m=[w + 0.04, 2.0, 0.204], oeffnung_licht=[round(lw - 0.03, 3), round(H - FW - SCH, 3)], aufschlag="innen",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, **QUELLE)
    if zust == "zerstoert":
        P60.scherben_boden(M, P60.glas_mat("zerstoert", ton=GLAS_TON), -w / 2 + 0.15, w / 2 - 0.15, *sorted((zc + auf * 0.08, zc + auf * 0.4)), rng)
        for (n_, B, xh, sg, bw) in Bs:                                         # oberes Band ausgerissen: Fluegel kippt um das untere Band, verkantet
            a = sg * math.radians(rng.uniform(3.0, 4.5)); R = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1.0]])
            yaw = -auf * sg * math.radians(rng.uniform(10, 16)); Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
            B.xform(({}, 0), Ry @ R, (xh, -0.004, zp)); P60.merge(M, B)
        M.einpassen((-w / 2, 0.0, -0.5), (w / 2, 2.0, 0.5), rand=0.01)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="oberes Band ausgerissen, Fluegel abgesackt und verkantet, Glas zerbrochen, Scherben am Boden"))
    os.environ["LS_COLNAME"] = "-col"
    T = 1.4; ks = [0.0, 0.25, 0.5, 0.75, 1.0]; ko, kc, parts, pt = [], [], {}, {}
    for (n_, B, xh, sg, bw) in Bs:
        ang = [-auf * sg * math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
        q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
        ko.append(dict(node=n_, path="rotation", values=q)); kc.append(dict(node=n_, path="rotation", values=q[::-1]))
        parts[n_] = B; pt[n_] = [xh, 0.0, zp]
    anims = [dict(name="open", kanaele=ko, times=[k * T for k in ks]), dict(name="close", kanaele=kc, times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=parts, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for a in _arg(2, list(ARTEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(a, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        r = baue(a, "mitte", "heil", OUT, grund=True); print(r["name"])
