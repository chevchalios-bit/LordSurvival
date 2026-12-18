"""P82 Remaster Rolltor Scan (Laden-Rollladen) - alte ID ls_block_rolltor_scan_1x1, Block-Bauer 2, 18.12.; Lord 16.12. 17:36 "alte Bloecke
behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Original: Poly Haven CC0 "Rollershutter Door" (veredelung_cfg2.json src polyhaven_cc0/rollershutter_door), der alte Block enthielt BEIDE
Knoten (normal + graffiti, 2 m auseinander -> Index 3,08 m breit). Remaster: Geometrie und Textur des CC0-Originals 1:1 (Lord 16.12. 20:04:
CC0-Original weiterverwenden), aufgeteilt in Kasten/Schienen (fest), Panzer (wickelt sich per Skalierung y in den Kasten) und Endleiste mit
Schlossknoepfen + Kollision ("blatt", faehrt hoch) nach Knotenvertrag Rolltor; Breite auf die Zelle (0,995 m).
Varianten: normal (ls_block_rolltor_scan_1x1...) und graffiti (ls_block_rolltor_scan_graffiti_1x1...), beide aus dem Original.
Zustaende: heil (Original), verwittert (Lack vergilbt, Schmutzfahnen unter dem Kasten, Spritzschmutz unten, kleine Delle), beschaedigt
(Beulen mit Knick, Endleiste verbogen), zerstoert (statisch: Einschlag, unten rechts aus der Schiene gerissen, bleibt in der Zelle).
Handbetrieb (Ladenrollladen mit Schloss): braucht_strom=false.
IDs: alt ls_block_rolltor_scan_1x1 (nur Grundform); neu ls_block_rolltor_scan_1x3_<lage>[_zustand], ls_block_rolltor_scan_1x3_<lage>_<zustand>, ls_block_rolltor_scan_graffiti_1x3[_<lage>[_zustand]]
Aufruf: python p82_rolltor_scan_alt.py <ausgabe> [varianten] [lagen] [zustaende]"""
import zlib, io, os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from PIL import Image, ImageDraw, ImageFilter
from glbbau import Mesh, Mat, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p82"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
Q = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "quellen_cloud", "polyhaven_rollershutter_18-12")
VARIANTEN = {"normal": ("ls_block_rolltor_scan_1x3", 0), "graffiti": ("ls_block_rolltor_scan_graffiti_1x3", 1)}   # neue IDs nach Rasterregel (BB1 18.12.)
ALT_ID = "ls_block_rolltor_scan_1x1"   # alte ID bleibt (nur Grundform = mitte heil), Ausnahme Raster [1,3,1]
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
LAGEN = ["mitte", "vorn", "hinten"]
SX = 0.995 / 1.08                  # Originalbreite 1,08 -> Zelle
YTOP = 2.1                         # Unterkante Kasten = Wickelkante
YE = 0.047                         # Endleiste oben
ZF = 0.013                         # Panzer Vorderseite (Original)
LOCH = (0.02, 0.5, 0.343, 0.636)   # zerstoert: Lamellenband rechts ausgehaengt (x0, x1, y0, y1 in Welt, x vor Skalierung * SX)


def lade_original(mesh_i):
    g = json.load(open(os.path.join(Q, "rollershutter_door_2k.gltf"))); b = open(os.path.join(Q, "rollershutter_door.bin"), "rb").read()
    def acc(i):
        a = g["accessors"][i]; bv = g["bufferViews"][a["bufferView"]]; n = {"VEC3": 3, "VEC2": 2, "SCALAR": 1}[a["type"]]
        dt = {5126: np.float32, 5123: np.uint16, 5125: np.uint32}[a["componentType"]]
        r = np.frombuffer(b, dt, a["count"] * n, bv.get("byteOffset", 0) + a.get("byteOffset", 0)); return (r.reshape(-1, n) if n > 1 else r).astype(float)
    p = g["meshes"][mesh_i]["primitives"][0]
    P = acc(p["attributes"]["POSITION"]); P[:, 0] *= SX
    return P, acc(p["attributes"]["NORMAL"]), acc(p["attributes"]["TEXCOORD_0"]), acc(p["indices"]).astype(int).reshape(-1, 3)


_MC = {}
def material(var, zust):
    """Originaltextur (CC0) je Zustand leicht gealtert: weisser Lack vergilbt/vergraut, Rauheit steigt."""
    key = (var, zust)
    if key in _MC: return _MC[key]
    st = ZUSTAENDE.index(zust)
    al = Image.open(os.path.join(Q, "textures", "rollershutter_door_%s_2k.jpg" % ("graffiti_diff" if var == "graffiti" else "diff"))).convert("RGB")
    nm = open(os.path.join(Q, "textures", "rollershutter_door_nor_gl_2k.jpg"), "rb").read()
    arm = Image.open(os.path.join(Q, "textures", "rollershutter_door_arm_2k.jpg")).convert("RGB")
    A = np.asarray(al, np.float32); O = np.asarray(arm, np.float32).copy()
    lum = A.mean(2, keepdims=True); sat = (A.max(2) - A.min(2))[..., None] / np.maximum(lum, 1)
    A = np.where(sat < 0.14, lum + (A - lum) * 0.35, A)                          # Pruefstelle: Kasten rosa -> weissgrau, Graffiti bleibt bunt
    if var == "graffiti" and st:                                                 # Graffiti verblasst / abgerieben
        pl = np.asarray(Image.open(os.path.join(Q, "textures", "rollershutter_door_diff_2k.jpg")).convert("RGB"), np.float32)
        pl = pl.mean(2, keepdims=True) + (pl - pl.mean(2, keepdims=True)) * 0.35
        fl = np.asarray(Image.fromarray((np.random.default_rng(st).random((24, 24)) * 255).astype(np.uint8)).resize(al.size, Image.BICUBIC), np.float32)[..., None] / 255
        k = np.clip((0.42, 0.5, 0.6)[st - 1] + 0.35 * (fl - 0.5), 0, 1)
        A = A * (1 - k) + pl * k
    if st:
        f = np.array(((1, 1, 1), (0.92, 0.9, 0.84), (0.9, 0.88, 0.81), (0.84, 0.81, 0.74))[st], np.float32)
        A = A * f; O[..., 1] = np.clip(O[..., 1] + 18 * st, 0, 255)
    def jb(arr):
        b = io.BytesIO(); Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).save(b, "JPEG", quality=90); return b.getvalue()
    m = Mat("ls_rsd_%s_%s" % (var, zust), "x", custom=(jb(A), nm, jb(O)), metal=1.0, rough=1.0, uv=1.0); m.noatlas = True
    _MC[key] = m
    return m


_BM = {}
def blende_mat(zust):
    """Sturzblende: Blech im Weissgrau des Kastens (gemessen an der Originaltextur), je Zustand vergilbt und mit Rostflecken."""
    st = ZUSTAENDE.index(zust)
    if st not in _BM:
        f = ((1, 1, 1), (0.92, 0.9, 0.84), (0.9, 0.88, 0.81), (0.84, 0.81, 0.74))[st]
        _BM[st] = PH.mat("metal_plate_02", 1.0, name="ls_rsd_blende_%d" % st, tint=tuple(int(c * k) for c, k in zip((196, 194, 190), f)), metal=0.0,
                         rough_add=0.1 * st, rost_von="rusty_metal_02" if st else None, rost=(0, 0.1, 0.18, 0.3)[st], rost_flecken=(0, 0.12, 0.2, 0.3)[st], saat=st, flach=0.85, ruhig=0.8)   # Pruefstelle: glattes Blech, kein Fliesenraster
    return _BM[st]


_OV = {}
def auflage(zust, rng):
    """Alpha-Aufleger Panzer-Vorderseite (UV 0..1 ueber x -0,5..0,5, y YE..YTOP): Schmutzfahnen unter dem Kasten, Spritzschmutz unten,
    Kratzer; richtiges Alpha-'over' (Lehre p80)."""
    if zust in _OV: return _OV[zust]
    st = ZUSTAENDE.index(zust); W, H = 512, 1024
    rgb = np.zeros((H, W, 3), np.float32); a = np.zeros((H, W), np.float32)
    def ueber(c, al):
        nonlocal rgb, a
        na = al + a * (1 - al); rgb = (c * al[..., None] + rgb * (a * (1 - al))[..., None]) / np.maximum(na, 1e-4)[..., None]; a = na
    def rr(cy, cx):
        return np.asarray(Image.fromarray((rng.random((cy, cx)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    ys = (np.arange(H)[:, None] / H) * np.ones((1, W))                          # 0 oben (Kasten) .. 1 unten
    wolke = rr(8, 4) * 0.6 + rr(40, 20) * 0.4
    fuss = np.clip((ys - (0.86 - 0.05 * st)) / 0.14 + 0.5 * (wolke - 0.5), 0, 1)   # Spritzschmutz unten
    ueber(np.broadcast_to(np.array((96, 88, 72), np.float32), rgb.shape), fuss * (0.12, 0.4, 0.45, 0.6)[st])
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    nest = [0.03, 0.97, rng.uniform(0.3, 0.42), rng.uniform(0.58, 0.7)]          # Haeufung an Schienen und Kastenfugen
    for _ in range((3, 12, 14, 18)[st]):                                          # Schmutzfahnen vom Kasten (Regenwasser), unregelmaessig
        if rng.random() < 0.65: u = (rng.choice(nest) + rng.normal(0, 0.035)) * W
        else: u = rng.uniform(0.05, 0.95) * W
        L = rng.lognormal(math.log(0.12 + 0.07 * st), 0.6) * H; w0 = rng.uniform(4, 26); du = 0.0; al0 = rng.uniform(0.4, 1.0)
        for k in range(16):
            t, t1 = k / 16, (k + 1) / 16
            if rng.random() < 0.08: du += rng.normal(0, 1.5); continue          # Unterbrechung
            wa, wb = w0 * (1 - 0.75 * t) * rng.uniform(0.8, 1.2), w0 * (1 - 0.75 * t1); du1 = du + rng.normal(0, 1.2)
            d.polygon([(u + du - wa / 2, L * t), (u + du + wa / 2, L * t), (u + du1 + wb / 2, L * t1), (u + du1 - wb / 2, L * t1)],
                      fill=(88, 80, 66, int((50, 120, 130, 150)[st] * al0 * (1 - t) ** 1.1))); du = du1
    for _ in range((4, 12, 24, 30)[st]):                                          # Kratzer/Schrammen (hellgrau, quer)
        x, y = rng.uniform(0, W), rng.uniform(0.3, 0.95) * H; l = rng.uniform(15, 60); an = rng.normal(0, 0.25)
        d.line([(x, y), (x + l * math.cos(an), y + l * math.sin(an))], fill=(150, 146, 140, int(rng.uniform(70, 140))), width=1)
    la = np.asarray(lay, np.float32); a0 = la[..., 3:] / 255
    pm = np.asarray(Image.fromarray(np.clip(la[..., :3] * a0, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.5)), np.float32)
    am = np.asarray(Image.fromarray(la[..., 3].astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.5)), np.float32) / 255
    ueber(np.clip(pm / np.maximum(am[..., None], 1e-3), 0, 255), am)
    if zust == "zerstoert":                                                       # ausgehaengte Lamellen: kein Aufleger im Loch
        u0, u1 = (LOCH[0] / SX + 0.5) * W, W; v0, v1 = (YTOP - LOCH[3]) / (YTOP - YE) * H, (YTOP - LOCH[2]) / (YTOP - YE) * H
        a[int(v0):int(v1) + 1, int(u0):] = 0
    img = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(a * 255, 0, 255)]).astype(np.uint8), "RGBA"); b0 = io.BytesIO(); img.save(b0, "PNG")
    def jp(im):
        b = io.BytesIO(); im.save(b, "JPEG", quality=90); return b.getvalue()
    m = Mat("ls_rsd_auflage_%s" % zust, "x", custom=(b0.getvalue(), jp(Image.new("RGB", (8, 8), (128, 128, 255))), jp(Image.new("RGB", (8, 8), (255, 225, 0)))),
            metal=1.0, rough=1.0, alpha=1.0, uv=1.0)
    m.fit = True; m.noatlas = True; _OV[zust] = m
    return m


def dellenfeld(zust, rng):
    """Verformung dz(x, y) der Panzerflaeche (Welt, Original-z); negativ = eingedrueckt (zur Wand)."""
    if zust == "heil": return None
    if zust == "verwittert":
        cx, cy = rng.uniform(-0.25, 0.25), rng.uniform(0.35, 0.6)
        return lambda x, y: -0.012 * np.exp(-((x - cx) / 0.16) ** 2 - ((y - cy) / 0.1) ** 2)
    if zust == "beschaedigt":
        B = [(rng.uniform(-0.3, 0.3), rng.uniform(0.5, 1.5), rng.uniform(0.15, 0.24), rng.uniform(0.12, 0.18), rng.uniform(0.045, 0.065), rng.uniform(0.3, 1.2)) for _ in range(3)]
        def f(x, y):
            z = 0.0
            for (cx, cy, rx, ry, t, an) in B:
                dd = np.sqrt(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2)
                lx = (x - cx) * math.cos(an) + (y - cy) * math.sin(an); ly = -(x - cx) * math.sin(an) + (y - cy) * math.cos(an)
                z = z - t * np.clip(1 - dd, 0, 1) ** 1.4 - 0.3 * t * np.clip(1 - np.abs(ly) / 0.025, 0, 1) * np.clip(1 - np.abs(lx) / (1.3 * rx), 0, 1)
            return z + 0.06 * np.clip(1 - y / 0.3, 0, 1) * np.clip((x - 0.05) / 0.4, 0, 1) ** 1.5   # Endleiste rechts verbogen
        return f
    cx, cy = rng.uniform(-0.15, 0.05), rng.uniform(0.7, 1.1)                      # zerstoert: grosser Einschlag + unten rechts aus der Schiene
    def f(x, y):
        dd = np.sqrt(((x - cx) / 0.42) ** 2 + ((y - cy) / 0.36) ** 2)
        kegel = -0.11 * np.clip(1 - dd, 0, 1) ** 1.3
        knick = -0.035 * np.clip(1 - np.abs(y - cy - 0.25 * (x - cx)) / 0.03, 0, 1) * np.clip(1 - np.abs(x - cx) / 0.5, 0, 1)
        raus = 0.24 * np.clip((x + 0.05) / 0.5, 0, 1) ** 1.5 * np.clip(1 - y / 0.7, 0, 1) ** 1.4
        return kegel + knick + raus
    return f


def baue(var, lage, zust, out, grund=False):
    idb, mi = VARIANTEN[var]
    nm = (ALT_ID if var == "normal" else idb) if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)   # alte ID nur die nackte Grundform (BB1 18.12.)
    rng = np.random.default_rng(zlib.crc32(repr(("p82", var, lage, zust)).encode()))
    P, N, T, I = lade_original(mi)
    zoff = {"mitte": -0.149, "vorn": 0.495 - 0.2995, "hinten": -0.495 + 0.0011}[lage]
    mat = material(var, zust); D = dellenfeld(zust, np.random.default_rng(zlib.crc32(repr(("p82d", zust)).encode())))
    statisch = zust == "zerstoert"
    root, pz, bl = Mesh(), Mesh(), Mesh()
    ty = (0.0, YTOP, zoff)                                       # Knotenposition Panzer/Blatt (Wickelkante)
    def dz(x, y): return 0.0 if D is None else float(D(x, y))
    baender = {}
    for t in I:
        p = P[t]; n = N[t[0]]; uv = [tuple(T[k]) for k in t]
        if p[:, 1].min() >= YTOP - 0.001 or np.all(p[:, 0] >= 0.489 * SX) or np.all(p[:, 0] <= -0.489 * SX):   # Schiene = alle Ecken auf einer Seite
            ziel, off, verf = root, (0, 0, zoff), False                             # Kasten, Fuehrungsschienen (bleiben gerade)
        elif p[:, 1].max() <= YE + 0.0005 or (p[:, 2].max() > 0.03 and p[:, 1].max() < 0.05):
            ziel, off, verf = (root if statisch else bl), ((0, 0, zoff) if statisch else (0, -YTOP, 0)), True   # Endleiste + Schlossknoepfe
        else:
            if abs(n[2]) > 0.9 and np.ptp(p[:, 1]) > 0.1:                         # Lamellenband vorn/hinten -> fein neu vernetzen (Dellen)
                baender.setdefault(int(np.sign(n[2])), []).append(t)               # Paare (gemeinsame Diagonale) -> Rechteck
                continue
            ziel, off, verf = (root if statisch else pz), ((0, 0, zoff) if statisch else (0, -YTOP, 0)), True
        q = [np.array((v[0], v[1], v[2] + (dz(v[0], v[1]) if verf else 0.0))) + off for v in p]
        ziel.tri(mat, q[0], q[1], q[2], hint=tuple(n), uvs=uv)
    rechtecke = []
    for sg, ts in baender.items():
        frei = list(range(len(ts)))
        while frei:
            i = frei.pop(0); a_ = set(ts[i].tolist()); j = next((j for j in frei if len(a_ & set(ts[j].tolist())) == 2), None)
            vs = a_ | (set(ts[j].tolist()) if j is not None else set())
            if j is not None: frei.remove(j)
            if len(vs) != 4:
                for tt in ([ts[i]] + ([ts[j]] if j is not None else [])):
                    q = [np.array((P[v][0], P[v][1] - (0 if statisch else YTOP), P[v][2] + dz(P[v][0], P[v][1]) + (zoff if statisch else 0.0))) for v in tt]
                    (root if statisch else pz).tri(mat, q[0], q[1], q[2], hint=(0, 0, sg), uvs=[tuple(T[v]) for v in tt])
                continue
            rechtecke.append((float(P[list(vs)[0]][2]), sg, {(round(P[v][0], 5), round(P[v][1], 5)): tuple(T[v]) for v in vs}))
    for (z, sg, ec) in rechtecke:                                                   # Baender als Raster, UV bilinear aus den Ecken
        xs = sorted({e[0] for e in ec}); x0, x1 = xs[0], xs[-1]; ys_ = sorted({e[1] for e in ec}); y0, y1 = ys_[0], ys_[-1]
        def uvc(x, y):
            return np.array(min(ec.items(), key=lambda kv: (kv[0][0] - x) ** 2 + (kv[0][1] - y) ** 2)[1])
        u00, u10, u01, u11 = uvc(x0, y0), uvc(x1, y0), uvc(x0, y1), uvc(x1, y1)
        nx, ny = (24, 8) if D is not None else (2, 2)
        xe = x1
        if zust == "zerstoert" and abs(y0 - LOCH[2]) < 0.01:                     # Loch: rechter Teil des Bandes fehlt, haengt schief davor
            xe = LOCH[0] * SX; xa_ = xe
            for (zz, g_) in ((z, 0.0),):
                PP2, UV2 = [], []
                for j in range(ny + 1):
                    b_ = j / ny; y = y0 + (y1 - y0) * b_; rp, ru = [], []
                    for i in range(nx + 1):
                        x = xa_ + (x1 - xa_) * i / nx; a_ = (x - x0) / (x1 - x0)
                        an = math.radians(-13); px, py = x - x1, y - y1        # um die obere rechte Ecke (haengt am letzten Haken)
                        rx_, ry_ = x1 + px * math.cos(an) - py * math.sin(an), y1 + px * math.sin(an) + py * math.cos(an)
                        rp.append((rx_, ry_, zz + 0.07 + 0.06 * (1 - i / nx) + zoff)); ru.append(tuple(u00 * (1 - a_) * (1 - b_) + u10 * a_ * (1 - b_) + u01 * (1 - a_) * b_ + u11 * a_ * b_))
                    PP2.append(rp); UV2.append(ru)
                root.gitter(mat, PP2, UV2, hint=np.array([0, 0, sg], float))
        PP, UV = [], []
        for j in range(ny + 1):
            b_ = j / ny; y = y0 + (y1 - y0) * b_; rowp, rowu = [], []
            for i in range(nx + 1):
                x = x0 + (xe - x0) * i / nx; a_ = (x - x0) / (x1 - x0)
                rowp.append((x, y - (0 if statisch else YTOP), z + dz(x, y) + (zoff if statisch else 0.0)))
                rowu.append(tuple(u00 * (1 - a_) * (1 - b_) + u10 * a_ * (1 - b_) + u01 * (1 - a_) * b_ + u11 * a_ * b_))
            PP.append(rowp); UV.append(rowu)
        (root if statisch else pz).gitter(mat, PP, UV, hint=np.array([0, 0, sg], float))
    # Aufleger vorn (folgt den Dellen, 0,8 mm vor dem Panzer)
    ov = auflage(zust, np.random.default_rng(zlib.crc32(("p82ov" + zust).encode())))
    nx, ny = (24, 40) if D is not None else (2, 2); PP, UV = [], []
    for j in range(ny + 1):
        y = YTOP - (YTOP - YE) * j / ny; rowp, rowu = [], []
        for i in range(nx + 1):
            x = (-0.5 + i / nx) * SX
            rowp.append((x, y - (0 if statisch else YTOP), ZF + 0.0008 + dz(x, y) + (zoff if statisch else 0.0))); rowu.append((i / nx, j / ny))
        PP.append(rowp); UV.append(rowu)
    (root if statisch else pz).gitter(ov, PP, UV, hint=np.array([0, 0, 1.0]))
    if not grund:                                                # Pruefstelle 18.12.: 1x3 schliesst oben buendig -> Sturzblende 2,4..3,0 m (alte nackte ID bleibt 2,4 m)
        bm = blende_mat(zust); x0, x1 = -0.54 * SX, 0.54 * SX
        root.box(bm, x0, x1, 2.4, 3.0, zoff + 0.006, zoff + 0.293, ch=0.004, col=False)       # Blende 6 mm hinter der Kastenfront = Schattenfuge
        root.box(bm, x0, x1, 2.4, 2.418, zoff - 0.004, zoff + 0.299, ch=0.003, col=False)      # Abschlussprofil auf dem Kasten
        root.cols.append(("box", (x0, x1, 2.4, 3.0, zoff, zoff + 0.299)))
    # Kollision: Kasten + Schienen fest, Blatt (ganze Hoehe) faehrt hoch
    root.cols.append(("box", (-0.54 * SX, 0.54 * SX, YTOP, 2.4, zoff, zoff + 0.299)))
    for sg in (-1, 1):
        root.cols.append(("box", tuple(sorted((sg * 0.5 * SX, sg * 0.54 * SX))) + (0.0, YTOP, zoff, zoff + 0.044)))
    extras = dict(block_masse=[1, 3, 1], lage=lage, zustand=zust, variante=var, remaster_von_alt=True, alt_masse_m=[3.08, 2.4, 0.3],
                  alt_hinweis="alter Block enthielt beide Varianten nebeneinander (3,08 m); Remaster je Variante eine Zelle",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, oeffnung_licht=[round(1.0 * SX, 3), round(YTOP - 0.0, 3)],
                  textur_quelle="cc0:polyhaven rollershutter_door (Originaltextur und -geometrie des alten Blocks)",
                  quellen=["Poly Haven CC0: Rollershutter Door (Autor MP)"])
    if statisch:
        root.einpassen((-0.5, 0.0, -0.5), (0.5, 3.0, 0.5), rand=0.0)
        root.cols.append(("box", (-0.5 * SX, 0.5 * SX, 0.0, YTOP, zoff - 0.13, zoff + 0.2)))
        os.environ["LS_COLNAME"] = "-colonly"                                     # statisch: Kollision ohne sichtbares Netz
        r = write_glb(os.path.join(out, nm + ".glb"), nm, root, extras=dict(extras, funktion="statisch", clips=[],
                      zustand_info="Einschlag mit Knick, unten rechts aus der Schiene gerissen, Endleiste verbogen (bleibt in der Zelle)"))
        os.environ["LS_COLNAME"] = "-col"; return r
    bl.cols.append(("box", (-0.5 * SX + 0.01, 0.5 * SX - 0.01, -YTOP, 0.0, -0.005, 0.03)))
    h_zu = YTOP - YE; T_ = 2.0; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    sc = [(1, max(0.03, 1 - k), 1) for k in ks]; hub = [(0.0, YTOP + k * h_zu, zoff) for k in ks]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="translation", values=hub), dict(node="panzer", path="scale", values=sc)], times=[k * T_ for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="translation", values=hub[::-1]), dict(node="panzer", path="scale", values=sc[::-1])], times=[k * T_ for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, root, parts={"panzer": pz, "blatt": bl}, part_t={"panzer": list(ty), "blatt": list(ty)}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T_, oeffnet="rollen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for v in _arg(2, list(VARIANTEN)):
        for l in _arg(3, LAGEN):
            for z in _arg(4, ZUSTAENDE):
                r = baue(v, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            r = baue(v, "mitte", "heil", OUT, grund=True); print(r["name"])
