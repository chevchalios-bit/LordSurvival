"""P83 Remaster Tor-Handkurbel (alte IDs ls_block_tor_handkurbel_{gross,klein}[_verbogen]_1x1, Original p15_kurbel.py / Git 276c12ff),
Block-Bauer 2, 18.12.; Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Merkmale Original: blaugrau lackierte Wandplatte mit 4 rostigen Bolzen, Getriebekasten, Lagerbuchse, rostiger Kurbelarm mit Griff parallel
zur Welle und Endscheibe, separater Haltegriff links (zweite Hand); gross zusaetzlich Zahnrad oben links und seitliche Flanschleisten;
verbogen = Arm 14 Grad abgeknickt, Getriebe 2 cm versetzt. Mittelpunkt 1,10 m, Griffkreis 0,25 m, Clip crank_turn (Rolltore nutzen die IDs).
Neu: echtes Zahnrad-Profil, Sechskantbolzen mit Scheibe, runder Haltebuegel mit Fuessen an der Wand (alt schwebte er), Schmierfett an der
Welle, Warnaufkleber "HANDBETRIEB", CC0-Lack (metal_plate_02, Ton gemessen am alten Bild), Rost/Laeufer je Zustand; neu _verwittert.
Aufruf: python3 p83_handkurbel_alt.py <ausgabe>"""
import os, sys, math, zlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
os.environ["LS_COLNAME"] = "-col"
from glbbau import Mat, Mesh, write_glb
import phmat as PH
from p77_jva_sicherheitstuer_alt import jp

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p83"
H = 1.10; R = 0.25
LACK = (70, 80, 92)            # Messwert altes Bild (blaugrau), im Licht gerendert ~95/105/118


def rz(a): c, s = math.cos(a), math.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


_M = {}
def mats(zust):
    if zust in _M: return _M[zust]
    st = {"heil": 0, "verwittert": 1, "verbogen": 2}[zust]
    m = dict(
        lack=PH.mat("metal_plate_02", 0.35, name="ls_hk_lack_%d" % st, tint=LACK, metal=0.15, rough=0.62, flach=0.6, ruhig=0.7, ausschnitt=(0.52, 0.18, 0.66, 0.42), rough_add=0.08 * st,
                    rost_von="rusty_metal_02", rost=(0.04, 0.16, 0.26)[st], rost_flecken=(0.03, 0.12, 0.2)[st], saat=11 + st,
                    rost_farbe=(0.30, 0.20, 0.15)),
        rost=PH.mat("rusty_metal_02", 0.4, name="ls_hk_rost_%d" % st, tint=(88, 66, 52), metal=0.5, rough=0.8, dunkel=(1.0, 1.05, 1.1)[st]),   # dunkelbraun, kein Ocker
        stahl=PH.mat("metal_plate_02", 0.3, name="ls_hk_stahl_%d" % st, tint=(108, 110, 112), metal=1.0, rough=0.42 + 0.08 * st, flach=0.7, ruhig=0.8, ausschnitt=(0.52, 0.18, 0.66, 0.42),
                     rost_von="rusty_metal_02", rost=(0.0, 0.12, 0.22)[st], rost_flecken=(0.0, 0.1, 0.18)[st], saat=21 + st),
        fett=PH.farbe("ls_hk_fett_%d" % st, (24, 21, 16), 0.22 + 0.1 * st, 0.0),
        schild=schild_mat(st))
    _M[zust] = m
    return m


def schild_mat(st):
    """Warnaufkleber gelb 'HANDBETRIEB' mit Drehpfeil (eigene Zeichnung), je Zustand verblasst, Ecken abgeloest, Kratzer."""
    W, Hh = 512, 256; rng = np.random.default_rng(83 + st)
    im = Image.new("RGB", (W, Hh), (228, 186, 38)); d = ImageDraw.Draw(im)
    d.rectangle((6, 6, W - 7, Hh - 7), outline=(20, 20, 20), width=8)
    d.arc((24, 40, 200, 216), 200, 500, fill=(20, 20, 20), width=16)
    d.polygon([(178, 92), (214, 136), (150, 140)], fill=(20, 20, 20))
    try:
        from PIL import ImageFont
        f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 46)
    except Exception:
        f = None
    d.text((226, 70), "HAND-", fill=(20, 20, 20), font=f); d.text((226, 128), "BETRIEB", fill=(20, 20, 20), font=f)
    a = np.asarray(im, np.float32)
    k = (0.06, 0.22, 0.34)[st]                                                     # Ausbleichen + Schmutz
    a = a * (1 - k) + np.array([180, 170, 140]) * k
    n = np.asarray(Image.fromarray((rng.random((16, 32)) * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32)[..., None] / 255
    a = a * (0.86 + 0.14 * n) * (1 - 0.1 * st)
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    for _ in range(4 + 8 * st):                                                    # Kratzer
        x, y = rng.uniform(0, W), rng.uniform(0, Hh); L = rng.uniform(20, 90); ang = rng.uniform(-0.4, 0.4)
        d.line((x, y, x + L * math.cos(ang), y + L * math.sin(ang)), fill=(150, 140, 118), width=int(rng.integers(1, 3)))
    if st:                                                                         # abgeloeste Ecke (helle Kleberflaeche)
        d.polygon([(W - 1, Hh - 1), (W - 1 - 60 * st, Hh - 1), (W - 1, Hh - 1 - 45 * st)], fill=(150, 146, 136))
    nm = Image.new("RGB", (8, 8), (128, 128, 255)); orm = Image.new("RGB", (8, 8), (255, 150, 0))
    m = Mat("ls_hk_schild_%d" % st, "x", custom=(jp(im), jp(nm), jp(orm)), metal=1.0, rough=1.0); m.noatlas = True
    return m


def sweep(M, mat, pts, r, ref=(1, 0, 0), nv=12):
    """Rundprofil entlang einer 3D-Kurve (ohne Segmentkerben); ref steht senkrecht zur Kurvenebene."""
    pts = np.asarray(pts, float); T = np.gradient(pts, axis=0); T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9)
    ref = np.asarray(ref, float); P = []; UV = []
    for j in range(nv + 1):
        b = 2 * math.pi * j / nv; row = []
        for p, t in zip(pts, T):
            B = np.cross(t, ref); B /= max(np.linalg.norm(B), 1e-9); N = np.cross(B, t)
            row.append(p + r * (math.cos(b) * N + math.sin(b) * B))
        P.append(row); UV.append([(k / max(len(pts) - 1, 1) * 0.4, j / nv * 0.08) for k in range(len(pts))])
    M.gitter(mat, P, UV)


def zahnrad(M, mat, cx, cy, z0, z1, r_fuss, r_kopf, n):
    """Stirnrad als extrudiertes Profil (Trapezzaehne), Deckel als Faecher."""
    pts = []
    for k in range(n):
        a0 = 2 * math.pi * k / n; s = 2 * math.pi / n
        for (f, r) in ((0.0, r_fuss), (0.18, r_kopf), (0.5, r_kopf), (0.68, r_fuss)):
            a = a0 + f * s; pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    pts.append(pts[0])
    for (a, b) in zip(pts, pts[1:]):
        M.tri(mat, (a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), hint=np.array([a[0] - cx, a[1] - cy, 0]), uvs=[(0, 0), (0.02, 0), (0.02, 0.02)])
        M.tri(mat, (a[0], a[1], z0), (b[0], b[1], z1), (a[0], a[1], z1), hint=np.array([a[0] - cx, a[1] - cy, 0]), uvs=[(0, 0), (0.02, 0.02), (0, 0.02)])
        uv = lambda p: ((p[0] - cx) * 2 + 0.5, (p[1] - cy) * 2 + 0.5)
        M.tri(mat, (cx, cy, z1), (a[0], a[1], z1), (b[0], b[1], z1), hint=np.array([0, 0, 1.0]), uvs=[uv((cx, cy)), uv(a), uv(b)])


def bolzen(M, m, x, y, z):
    M.tube(m["stahl"], (x, y, z), (x, y, z + 0.003), 0.017, segs=16, col=False)                       # Scheibe
    M.tube(m["rost"], (x, y, z + 0.003), (x, y, z + 0.013), 0.012, segs=6, col=False)                   # Sechskant
    M.tube(m["rost"], (x, y, z + 0.013), (x, y, z + 0.02), 0.006, segs=8, col=False)                    # Gewindeende


def kurbel(name, gross, zust, out):
    verbogen = zust == "verbogen"; m = mats(zust); M = Mesh(); pv = Mesh(); rng = np.random.default_rng(zlib.crc32(name.encode()))
    pw, ph, gx, gz = (0.24, 0.50, 0.19, 0.16) if gross else (0.17, 0.40, 0.12, 0.09)
    zt = 0.19 if gross else 0.165; ox = 0.02 if verbogen else 0.0
    M.box(m["lack"], -pw, pw, H - ph / 2, H + ph / 2, 0.0, 0.03, ch=0.008)                                # Wandplatte
    for sx in (-1, 1):
        for sy in (-1, 1): bolzen(M, m, sx * (pw - 0.035), H + sy * (ph / 2 - 0.035), 0.03)
    M.box(m["lack"], -gx + ox, gx + ox, H - gx * 0.95, H + gx * 0.95, 0.03, 0.03 + gz, ch=0.014)            # Getriebekasten
    M.box(m["lack"], -gx + ox - 0.006, gx + ox + 0.006, H - gx * 0.95 - 0.006, H + gx * 0.95 + 0.006, 0.03 + gz * 0.62, 0.03 + gz * 0.66, ch=0.002, col=False)   # Deckelfuge/Flansch
    for sx in (-1, 1):
        for sy in (-1, 1): M.tube(m["stahl"], (ox + sx * (gx - 0.02), H + sy * (gx * 0.95 - 0.02), 0.03 + gz), (ox + sx * (gx - 0.02), H + sy * (gx * 0.95 - 0.02), 0.03 + gz + 0.005), 0.007, segs=6, col=False)
    M.tube(m["lack"], (ox, H, 0.03 + gz), (ox, H, zt - 0.03), 0.05, segs=24, col=False)                    # Lagerbuchse
    M.tube(m["lack"], (ox, H, zt - 0.03), (ox, H, zt - 0.02), 0.05, r1=0.042, segs=24, col=False)          # Fase
    M.tube(m["fett"], (ox, H, zt - 0.02), (ox, H, zt - 0.017), 0.039, segs=24, col=False)                   # Schmierfett-Kragen
    M.tube(m["stahl"], (ox, H, zt - 0.02), (ox, H, zt), 0.032, segs=20, col=False)                        # Wellenstumpf
    # Warnaufkleber auf dem Getriebedeckel ueber der Buchse
    sy0, sy1 = (H + 0.075, H + 0.165) if gross else (H + 0.058, H + 0.1)
    sw = (sy1 - sy0) * 2; zf = 0.03 + gz + 0.0008
    M.tri(m["schild"], (ox - sw / 2, sy0, zf), (ox + sw / 2, sy0, zf), (ox + sw / 2, sy1, zf), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 1), (1, 0)])
    M.tri(m["schild"], (ox - sw / 2, sy0, zf), (ox + sw / 2, sy1, zf), (ox - sw / 2, sy1, zf), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 0), (0, 0)])
    if gross:
        zahnrad(M, m["rost"], -0.12, H + 0.22, 0.04, 0.07, 0.095, 0.118, 16)                          # Zahnrad oben links
        M.tube(m["rost"], (-0.12, H + 0.22, 0.07), (-0.12, H + 0.22, 0.082), 0.024, segs=6, col=False)   # Mutter
        M.tube(m["stahl"], (-0.12, H + 0.22, 0.03), (-0.12, H + 0.22, 0.04), 0.03, segs=16, col=False)
        for sx in (-1, 1): M.box(m["lack"], sx * (pw - 0.03) - 0.012, sx * (pw - 0.03) + 0.012, H - ph / 2, H + ph / 2, 0.03, 0.12, ch=0.004, col=False)
    # Haltebuegel (zweite Hand): rund gebogen, mit zwei Fussplatten an der Wand (alt schwebte der Griff 3 cm vor der Wand)
    hx = -(gx + 0.1)
    bog = [(hx, H - 0.10, 0.008), (hx, H - 0.10, 0.09)]
    for a in np.linspace(0, math.pi / 2, 6)[1:]: bog.append((hx, H - 0.06 - 0.04 * math.cos(a), 0.09 + 0.04 * math.sin(a)))
    for a in np.linspace(math.pi / 2, math.pi, 6)[1:]: bog.append((hx, H + 0.06 - 0.04 * math.cos(a), 0.09 + 0.04 * math.sin(a)))
    bog.append((hx, H + 0.10, 0.008))
    feinb = []
    for p, q in zip(bog, bog[1:]):
        for t in np.linspace(0, 1, 4)[:-1]: feinb.append(tuple(np.asarray(p) * (1 - t) + np.asarray(q) * t))
    feinb.append(bog[-1])
    sweep(M, m["stahl"], feinb, 0.013, ref=(1, 0, 0))
    for yy in (H - 0.10, H + 0.10):
        M.box(m["lack"], hx - 0.03, hx + 0.03, yy - 0.03, yy + 0.03, 0.0, 0.008, ch=0.002, col=False)
        for sx in (-1, 1): M.tube(m["rost"], (hx + sx * 0.02, yy, 0.008), (hx + sx * 0.02, yy, 0.014), 0.005, segs=6, col=False)
    M.cols.append(("box", (-pw, pw, H - ph / 2, H + ph / 2, 0.0, 0.03 + gz)))
    # drehender Teil (Ursprung = Wellenmittelpunkt)
    pv.tube(m["stahl"], (0, 0, 0.0), (0, 0, 0.05), 0.04, segs=20, col=False)
    pv.tube(m["stahl"], (0, 0, 0.05), (0, 0, 0.056), 0.04, r1=0.03, segs=20, col=False)
    pv.tube(m["rost"], (0, 0, 0.056), (0, 0, 0.062), 0.012, segs=6, col=False)                           # Sicherungsmutter
    mk = pv.mark()
    L = 0.17 if verbogen else R + 0.015
    sweep(pv, m["rost"], [(x, 0.0, 0.026) for x in np.linspace(0.02, L, 6)], 0.014, ref=(0, 0, 1), nv=10)   # Arm (Rundstahl)
    pv.tube(m["rost"], (0.0, 0, 0.012), (0.0, 0, 0.04), 0.022, segs=14, col=False)                        # Nabe des Arms
    gp = np.array([R, 0.0, 0.08])
    def griff(xg):
        pv.tube(m["rost"], (xg, 0, 0.012), (xg, 0, 0.026), 0.016, segs=12, col=False)
        pv.tube(m["stahl"], (xg, 0, 0.026), (xg, 0, 0.14), 0.016, segs=14, col=False)                     # Griffhuelse, blankgegriffen
        pv.tube(m["stahl"], (xg, 0, 0.14), (xg, 0, 0.15), 0.022, r1=0.018, segs=14, col=False)            # Endscheibe
    if verbogen:
        mk2 = pv.mark()
        sweep(pv, m["rost"], [(x, 0.0, 0.026) for x in np.linspace(0.15, 0.27, 4)], 0.014, ref=(0, 0, 1), nv=10)
        griff(0.255)
        ang = math.radians(14); p = np.array([0.15, 0, 0]); Rm = rz(ang); pv.xform(mk2, Rm, tuple(p - Rm @ p))
        gp = Rm @ (np.array([0.255, 0, 0.08]) - p) + p
    else:
        griff(R)
    kw = []; n = 8
    for i in range(n + 1):
        a = -2 * math.pi * i / n; kw.append([0, 0, math.sin(a / 2), math.cos(a / 2)])
    empties = [dict(name="ls_crank_grip", parent="ls_crank_pivot", t=[round(float(v), 4) for v in gp], extras=dict(griff_radius_m=R, griff_laenge_m=0.12, griff_dicke_m=0.032)),
               dict(name="ls_crank_hold", parent=name, t=[hx, H, 0.13], extras=dict(art="zweite_hand"))]
    anims = [dict(name="crank_turn", node="ls_crank_pivot", path="rotation", times=[i / n for i in range(n + 1)], values=kw)]
    extras = dict(art="tor_handkurbel", wellen_achse="+Z", mittelpunkt_hoehe_m=H, griff_radius_m=R, drehrichtung_auf="uhrzeigersinn",
                  zustand={"heil": "intakt", "verwittert": "verwittert", "verbogen": "verbogen"}[zust], clip="crank_turn", clip_dauer_s=1.0,
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, funktion="animiert", clips=["crank_turn"], anbauteil=True,
                  remaster_von_alt=True, textur_quelle="cc0:polyhaven metal_plate_02 + rusty_metal_02 (Original: eigene Schmutztextur)",
                  quellen=["Poly Haven CC0 metal_plate_02, rusty_metal_02"])
    r = write_glb(os.path.join(out, name + ".glb"), name, M, parts={"ls_crank_pivot": pv}, part_t={"ls_crank_pivot": (ox, H, zt)}, anims=anims, empties=empties, extras=extras)
    print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for g in (False, True):
        gn = "gross" if g else "klein"
        kurbel("ls_block_tor_handkurbel_%s_1x1" % gn, g, "heil", OUT)
        kurbel("ls_block_tor_handkurbel_%s_verbogen_1x1" % gn, g, "verbogen", OUT)
        kurbel("ls_block_tor_handkurbel_%s_1x1_verwittert" % gn, g, "verwittert", OUT)
