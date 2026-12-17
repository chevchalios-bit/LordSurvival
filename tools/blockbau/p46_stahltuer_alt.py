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
from glbbau import Mesh, write_glb, Mat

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
        m["blatt"] = PH.mat("blue_metal_plate", 2.5, name="ls_stt_ind_%s" % zust, tint=(150, 164, 172), grau=0.55, dunkel=0.85, n=1024, metal=0.0,
                            rough_add=0.3, rost_von="rusty_metal_02", rost={"heil": 0.28, "verwittert": 0.45, "beschaedigt": 0.55, "zerstoert": 0.7}[zust],
                            rost_fein=8, rost_ton=0.7, rost_farbe=(0.85, 0.5, 0.45))   # Original: blassgrau-blau mit feinen ROTEN Sprenkeln in Gruppen, heil sparsam (Pruefstelle 17.12.)
        m["tritt"] = PH.mat("metal_plate_02", 2.0, name="ls_stt_tritt", n=512, grau=0.6, dunkel=0.95, rost_von="rusty_metal_02", rost=0.2, rost_fein=4, rost_ton=0.6)
    else:                        # Lords Texturregel 20:04: Original-CC0 des alten Blocks (ls_stahl_verzinkt = stahl_verzinkt_rostadern, 2K-Fassung),
        # Zarge ls_stahl_anthrazit, Stufe ls_beton (aus altem GLB); metallisch wie alt (spiegelt den Himmel = blau mit Rostwolken im Spiel)
        fl = {"heil": 0.0, "verwittert": 0.1, "beschaedigt": 0.16, "zerstoert": 0.24}[zust]
        ro = dict(rost_von="rusty_metal_02", rost=0.45, rost_flecken=fl, saat=13, rost_farbe=(0.8, 0.58, 0.44), rost_ton=0.5) if verw else {}
        m["blatt"] = PH.mat("stahl_verzinkt_rostadern_hq", 1.0, name="ls_stt_lager_%s" % zust, n=1024, metal=0.6, dunkel=1.2, rough_add=0.05 * verw, **ro)
        m["dunkel"] = PH.mat("ls_stahl_anthrazit", 1.0, name="ls_stt_lager_zarge%s" % ("_alt" if verw else ""), n=512, metal=1.0 if not verw else 0.7, ausschnitt=(0.2, 0.2, 0.8, 0.8),
                             **(dict(rost_von="rusty_metal_02", rost=0.3, rost_fein=2, rost_ton=0.5, dunkel=1.5, grau=0.4, rough_add=0.3) if verw else {}))   # verwittert: ausgeblichen
        m["beton"] = PH.mat("concrete_wall_006", 2.0, name="ls_stt_lager_stufe%s" % ("_alt" if verw else ""), n=1024, metal=0.0, tint=(168, 140, 98), dunkel=0.85 if not verw else 0.74)   # beige wie alt, etwas gedeckter (BB1: "heller Sandstein")
        m["blank"] = PH.mat("ls_chrom_matt", 1.0, name="ls_stt_lager_griff_abgegriffen", n=256, metal=1.0, dunkel=1.6, rough_add=-0.25)
        m["dreck"] = PH.mat("rusty_metal_02", 0.6, name="ls_stt_lager_dreck", n=256, metal=0.0, tint=(52, 46, 36), dunkel=0.5, rough_add=0.3)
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
        # beige Betonstufe bleibt (Merkmal Original, Pruefstelle 17.12.), aber nur zwischen den Zargenpfosten, niedriger und kuerzer:
        # BB1 17.12.: volle Zellbreite ragte in Nachbar-Wandoeffnungen
        M.box(m["beton"], -0.5 + ZB, 0.5 - ZB, 0.0, 0.12, zv, min(0.5, zv + 0.2), ch=0.012)
        M.box(m["dreck"], -0.5 + ZB, 0.5 - ZB, 0.12, 0.1205, zv, min(0.5, zv + 0.06), ch=0.0, col=False)        # Schmutz an der Kante zur Tuer
        M.box(m["dunkel"], -0.5 + ZB, 0.5 - ZB, 0.0, 0.02, zh, zv, ch=0.003)
    else:
        M.box(m["stahl"], -0.5 + ZB, 0.5 - ZB, 0.0, 0.012, zh, zv, ch=0.002)


_BT = {}
def dellen_liste(zust, rng, bw):
    """Unregelmaessige Dellen (Lagertuer): je Delle 2-3 verschobene Ellipsen + Knickfalte."""
    n = {"heil": 0, "verwittert": 0, "beschaedigt": 2, "zerstoert": 4}[zust]; out = []
    for _ in range(n):
        cx, cy = rng.uniform(0.18, bw - 0.18), rng.uniform(0.35, 1.75); tiefe = rng.uniform(0.02, 0.035)
        teile = [(cx + rng.uniform(-0.05, 0.05), cy + rng.uniform(-0.05, 0.05), rng.uniform(0.08, 0.16), rng.uniform(0.06, 0.12), rng.uniform(0.5, 1.0)) for _ in range(3)]
        out.append((tiefe, teile, rng.uniform(0, math.pi), cx, cy))
    return out


def delle_z(x, y, dl):
    z = 0.0
    for (t, teile, wk, cx, cy) in dl:
        f = sum(g * math.exp(-((x - a) / rx) ** 2 - ((y - b) / ry) ** 2) for (a, b, rx, ry, g) in teile)
        lx = (x - cx) * math.cos(wk) + (y - cy) * math.sin(wk); ly = -(x - cx) * math.sin(wk) + (y - cy) * math.cos(wk)
        knick = max(0.0, 1 - abs(ly) / 0.012) * max(0.0, 1 - abs(lx) / 0.14)
        z -= t * math.tanh(f * 0.8) + 0.006 * knick
    return z


def blatt_textur(zust, bw, y0, y1, dl, saat):
    """Eigene Textur der Lagertuer-Vorderseite (UV 0..1 ueber das Blatt): Originalset stahl_verzinkt_rostadern (2K), feine
    Blech-Fugenlinien weich ausgeblendet (Pruefstelle 21:03 'Raster'), je Zustand Rostlaeufer von Baendern/Griff, Schmutzsaum unten,
    ausgeblichen, Lackabplatzer an den Dellenraendern."""
    key = (zust, round(bw, 3), saat)
    if key in _BT: return _BT[key]
    from PIL import Image, ImageFilter
    rng = np.random.default_rng(zlib.crc32(repr(key).encode()))
    al, nm, arm = PH.lade("stahl_verzinkt_rostadern")                              # nahtlose 1024er Originalkachel (die _hq-Fassung hat Randnaehte)
    W, H = 1024, 2048; pw = al.size[0]                                           # 1 Kachel = 1 m
    def zuschnitt(im, glatt):
        ox, oy = int(rng.uniform(0, 1) * pw), int(rng.uniform(0, 1) * pw)
        t = Image.new(im.mode, (pw * 2, pw * 3)); [t.paste(im, (i * pw, j * pw)) for i in range(2) for j in range(3)]
        c = t.crop((ox % pw, oy % pw, ox % pw + int(bw * pw), oy % pw + int((y1 - y0) * pw))).resize((W, H), Image.LANCZOS)
        return c.filter(ImageFilter.GaussianBlur(glatt)) if glatt else c
    rng0 = rng.bit_generator.state
    scharf = np.asarray(zuschnitt(al, 0).filter(ImageFilter.UnsharpMask(4, 140, 2)), np.float32); rng.bit_generator.state = rng0
    # Grund (Blech) weich ohne Fugenlinien und ohne grossflaechige Helligkeitsfelder; Rostflecken scharf und gezackt aus dem Original
    # (Pruefstelle 21:11: Flecken klar umrissen, kein heller Rechteckbereich)
    grund = np.asarray(Image.fromarray(scharf.astype(np.uint8)).filter(ImageFilter.GaussianBlur(3)), np.float32)
    lf = np.asarray(Image.fromarray(grund.astype(np.uint8)).filter(ImageFilter.GaussianBlur(140)), np.float32)
    grund = np.clip(grund / np.maximum(lf, 1) * lf.mean((0, 1)), 0, 255)
    d = scharf[..., 0] - scharf[..., 2]
    d = np.asarray(Image.fromarray(np.clip(d * 3 + 128, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)), np.float32)
    zack = np.asarray(Image.fromarray((rng.random((H // 12, W // 12)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    hz = 55 if zust == "heil" else 0                                                  # heil: nur kleine Restflecken (BB1 17.12. "grosse orange Flecken schon heil")
    rm = np.clip((d - 128 - 3 * 10 - hz + 60 * (zack - 0.5)) / 8, 0, 1)               # scharfe, gezackte Rostflecken (Original-Lage)
    rost = np.asarray(Image.open(os.path.join(PH.ROOT, "rusty_metal_02_diff_2k.jpg")).convert("RGB").crop((0, 0, 1024, 1024)).resize((W, W)), np.float32)
    rost = np.concatenate([rost, rost[::-1]], 0)[:H]
    rl = rost.mean(2, keepdims=True); rl = rl / max(float(rl.mean()), 1)
    farbe = np.asarray(Image.fromarray(scharf.astype(np.uint8)).filter(ImageFilter.GaussianBlur(6)), np.float32)
    farbe = farbe * 0.4 + np.array((150, 78, 38), np.float32) * 0.6
    rostbild = np.clip(farbe * rl, 0, 255)
    grund = np.where(rm[..., None] > 0, grund, grund)
    gl = grund.mean(2, keepdims=True); grund = gl * np.array((0.84, 0.92, 1.06), np.float32)    # Blechgrund ohne Orangeschleier
    a = grund * (1 - rm[..., None]) * 1.0 + rostbild * rm[..., None] * 0.85   # BB1 17.12.: im Spiel 2,2x dunkler als ALT (gemessen 13/17/28 zu 35/39/49)
    rand_h = np.asarray(Image.fromarray((rm * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255
    o = np.asarray(zuschnitt(arm, 3.5), np.float32).copy()
    fein = np.asarray(Image.open(os.path.join(PH.ROOT, "metal_plate_02_diff_2k.jpg")).convert("L").crop((0, 0, W, H // 2)).resize((W, H)), np.float32)
    hp = fein - np.asarray(Image.fromarray(fein.astype(np.uint8)).filter(ImageFilter.GaussianBlur(5)), np.float32); hp /= max(hp.std(), 1e-3)
    a = a * (1 + 0.07 * hp[..., None])
    verw = zust != "heil"; st = {"heil": 0.0, "verwittert": 1.0, "beschaedigt": 1.2, "zerstoert": 1.5}[zust]
    ys = np.arange(H)[:, None] / H; xs = np.arange(W)[None, :] / W
    if verw:
        a = a * 0.85 + np.array((120, 122, 124), np.float32) * 0.15 * st                    # ausgeblichen
        dreck = np.clip((ys - 0.88) / 0.12, 0, 1) ** 1.4 * (0.55 + 0.45 * np.sin(xs * 37 + 2) ** 2)
        a = a * (1 - 0.6 * dreck[..., None]) + np.array((48, 42, 34), np.float32) * 0.6 * dreck[..., None]   # Schmutzsaum unten
        lauf = np.zeros((H, W), np.float32)
        quellen = [(0.02, 1 - (0.32 - y0) / (y1 - y0)), (0.02, 1 - (H_ - 0.28 - y0) / (y1 - y0)), ((bw - 0.09) / bw, 1 - (1.04 - y0) / (y1 - y0))]
        for (qx, qy) in quellen:                                                           # Rostlaeufer von Baendern und Griff
            for _ in range(int(3 * st) + 1):
                xc = (qx + rng.uniform(-0.03, 0.03)) * W; bwp = rng.uniform(3, 8); L = rng.uniform(0.08, 0.2) * H
                dy = ys * H - qy * H
                lauf += np.exp(-((xs * W - xc - 4 * np.sin(ys * 40)) ** 2) / (2 * bwp ** 2)) * np.clip(1 - dy / L, 0, 1) * (dy > 0)
        lauf = np.clip(lauf, 0, 1)[..., None]
        a = a * (1 - 0.8 * lauf) + np.array((100, 54, 26), np.float32) * 0.8 * lauf
        o[..., 1] = np.clip(o[..., 1] + 50 * lauf[..., 0], 0, 255)
    for (t, teile, wk, cx, cy) in dl:                                                     # Lack ab am Dellenrand, Rost im Grund
        u, v = cx / bw * W, (1 - (cy - y0) / (y1 - y0)) * H
        r = np.hypot((xs * W - u) / (0.1 / bw * W), (ys * H - v) / (0.08 / (y1 - y0) * H))
        ring = np.exp(-((r - 1.0 - 0.25 * np.sin(np.arctan2(ys * H - v, xs * W - u) * 5 + cx * 10)) / 0.08) ** 2) * (np.sin(np.arctan2(ys * H - v, xs * W - u) * 9 + cx * 7) > 0.1)
        grund = np.exp(-(r / 0.6) ** 2)
        a = a * (1 - 0.45 * ring[..., None]) + np.array((104, 104, 100), np.float32) * 0.45 * ring[..., None]
        a = a * (1 + 0.12 * grund[..., None])   # Beulengrund etwas heller (Lack gedehnt), kein dunkler Fleck
    rng.bit_generator.state = rng0
    n_ = zuschnitt(nm, 0)
    mt = Mat("ls_stt_lager_front_%s_%d" % (zust, saat), "x", custom=(PH._jpg(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), W),
             PH._jpg(Image.fromarray(np.full((H, W, 3), (128, 128, 255), np.uint8)) if False else Image.fromarray(np.clip(np.stack([128 + 6 * hp, 128 - 6 * np.roll(hp, 1, 0), np.full_like(hp, 250)], 2), 0, 255).astype(np.uint8)), W, 88),   # nur Feinkorn, keine Blechfugen
             PH._jpg(Image.fromarray(o.astype(np.uint8)), 512)), metal=0.6, rough=1.0, uv=1.0)
    mt.noatlas = True; _BT[key] = mt
    return mt


H_ = 2.0


def knick(B, bw, tief, rng):
    """Verformt alle Netze des Blatts: freie untere Ecke (Schlossseite) eingedrueckt, Knickfalte schraeg nach oben; Normalen grob mitgedreht."""
    kx, ky = bw * rng.uniform(0.55, 0.7), rng.uniform(0.7, 1.0)
    for d in B.prims.values():
        P = np.array(d["P"], np.float64)
        if not len(P): continue
        u = np.clip((P[:, 0] - kx) / (bw - kx + 1e-6), 0, 1); v = np.clip(1 - P[:, 1] / ky, 0, 1)
        f = (u * v) ** 1.3; f = f + 0.25 * np.exp(-(((P[:, 0] - kx) * 0.7 + (P[:, 1] - ky * 0.6) * 0.7) / 0.05) ** 2) * (P[:, 1] < ky)
        dz = -tief * f
        g = -tief * 1.3 * (u * v) ** 0.3 / max(bw - kx, 0.1)          # Neigung fuer die Normalen
        P[:, 2] += dz; d["P"] = [tuple(p) for p in P]
        N = np.array(d["N"], np.float64); N[:, 0] -= g * np.abs(N[:, 2]) * 0.5; N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9
        d["N"] = [tuple(n) for n in N]


def blatt(m, art, zust, rng):
    """Fluegel lokal zur Bandachse (x=0 = Band links, Blatt bis +bw, z=0 = Blattmitte)."""
    B = Mesh(); bw = 1.0 - 2 * ZB - 0.008; y0, y1 = 0.015, H - ZB - 0.006
    zf_ = FT / 2
    gx0, gx1, gy0, gy1 = bw / 2 - 0.13, bw / 2 + 0.13, 1.32, 1.72
    if art == "industrie":      # Blatt mit Ausschnitt fuer das Fenster
        for (a, b, c, d) in ((0.004, bw, y0, gy0), (0.004, bw, gy1, y1), (0.004, gx0, gy0, gy1), (gx1, bw, gy0, gy1)):
            B.box(m["blatt"], a, b, c, d, -FT / 2, FT / 2, ch=0.0, col=False)       # ohne Fase: keine Fugenlinie zwischen den Teilen
    else:                        # Rueckseite/Kanten als Kasten, Vorderseite eigenes Raster mit eigener Textur und echten Dellen
        dl = dellen_liste(zust, rng, bw)
        B.box(m["blatt"], 0.004, bw, y0, y1, -FT / 2, FT / 2 - 0.045, ch=0.003, col=False)
        xs_ = [0.004, 0.004] + list(np.linspace(0.006, bw - 0.002, 44)) + [bw, bw]
        ys_ = [y0, y0] + list(np.linspace(y0 + 0.002, y1 - 0.002, 90)) + [y1, y1]
        P_ = []; UV_ = []
        for j, yy in enumerate(ys_):
            rp = []; ru = []
            for i, xx in enumerate(xs_):
                rand = i in (0, len(xs_) - 1) or j in (0, len(ys_) - 1)
                z = FT / 2 - 0.045 if rand else FT / 2 + delle_z(xx, yy, dl)
                rp.append((xx, yy, z)); ru.append(((xx - 0.004) / (bw - 0.004), 1 - (yy - y0) / (y1 - y0)))
            P_.append(rp); UV_.append(ru)
        B.gitter(blatt_textur(zust, bw, y0, y1, dl, int(rng.integers(0, 3))), P_, UV_, hint=np.array([0, 0, 1.0]))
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
        for sz in (1, -1):        # schlanker Druecker mit Langschild (alt: kleiner flacher Druecker), matter Chrom, Griffmitte abgegriffen
            B.box(m["stahl"], bw - 0.105, bw - 0.073, 0.93, 1.17, sz * zf_, sz * (zf_ + 0.006), ch=0.003, col=False)
            B.tube(m["stahl"], (bw - 0.089, 1.08, sz * (zf_ + 0.006)), (bw - 0.089, 1.08, sz * (zf_ + 0.05)), 0.009, segs=10, col=False)
            B.tube(m["stahl"], (bw - 0.089, 1.08, sz * (zf_ + 0.05)), (bw - 0.2, 1.075, sz * (zf_ + 0.053)), 0.0085, segs=10, col=False)
            B.tube(m["blank"], (bw - 0.18, 1.0755, sz * (zf_ + 0.053)), (bw - 0.13, 1.077, sz * (zf_ + 0.0525)), 0.0088, segs=10, col=False)
            B.tube(m["gummi"], (bw - 0.089, 1.0, sz * (zf_ + 0.006)), (bw - 0.089, 1.0, sz * (zf_ + 0.008)), 0.007, segs=8, col=False)   # Schliesszylinder
    for y in (0.25, H - 0.35):       # Baender
        B.tube(m["stahl"], (-0.006, y, 0.0), (-0.006, y + 0.13, 0.0), 0.014, segs=10, col=False)
    if zust in ("beschaedigt", "zerstoert"):     # statt runder Lochscheiben (BB1 17.12. "kuenstlich"): Blatt verbogen, freie Ecke unten eingetreten
        knick(B, bw, 0.035 if zust == "beschaedigt" else 0.075, rng)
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
            a = math.radians(rng.uniform(1.5, 3.0)); R = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1.0]])
            yaw = auf * math.radians(rng.uniform(14, 22)); Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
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
