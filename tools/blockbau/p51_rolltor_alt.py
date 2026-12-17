"""P51 Rolltore im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster;
BB1-Reihenfolge Punkt 5 "rostige Rolltore"; Master v19 Kap. 04d). Vorlage alt_referenz/ls_block_rolltor_<3x3|4x3|5x4|7x4>_mitte.jpg:
dunkler, fast schwarz-blauer Lamellenpanzer mit grossen Rostflecken, dunkle Fuehrungsschienen. Bauweise/Animation/Kurbel aus p30
(Haken NAME_FN), Panzer-Material hier: worn_shutter (Poly Haven CC0) navy getoent + grossflaechiger Rost auch im heilen Zustand (Lord 18:35).
IDs: ls_block_rolltor_<w>x<h> (= mitte heil, alte Grund-ID) und ls_block_rolltor_<w>x<h>_<mitte|vorn|hinten>[_zustand]; alte Sonderformen
_ausgerissen = zerstoert (gleiche Geometrie), _halboffen bleibt vorerst alt."""
import os, sys, json, shutil
import p30_rolltor as R
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p51"
GROESSEN = [(3, 3), (4, 3), (5, 4), (7, 4)]
R.VARIANTEN["altnavy"] = dict(scan="worn_shutter", kachel=1.37, n=29, tint=(34, 40, 56), alt="worn_shutter", alt_kachel=1.37, alt_n=29, bauch=0.007, dicke=0.0012, fenster=0)
_mats0 = R.mats


def laeufer_set():
    """Abgeleitete Sets aus der Originaltextur ls_rolltor_lamelle (Pruefstelle 17.12. nach Engine-Bild):
    ls_rolltor_lamelle_g = Original + schmale Glanzkante an jeder Lamellenkante (ALT zeigt helle waagrechte Fugenlinien);
    ls_rolltor_lamelle_laeufer2 = dazu weiche, unregelmaessig lange Rostlaeufer NUR unter einzelnen Fugen
    (v1 = viele duenne Striche -> im Spiel pixeliger Barcode)."""
    import numpy as np, zlib
    from PIL import Image, ImageFilter
    d = PH.ROOT_ALT; fg = os.path.join(d, "ls_rolltor_lamelle_g_%s_2k.jpg"); fl = os.path.join(d, "ls_rolltor_lamelle_laeufer2_%s_2k.jpg")
    if os.path.exists(fg % "diff") and os.path.exists(fl % "diff"): return
    al, nm, arm = PH.lade("ls_rolltor_lamelle")
    a = np.asarray(al, np.float32).copy(); H, W = a.shape[:2]; o = np.asarray(arm, np.float32).copy()
    n = 29; ph = PH.lamellen_phase("worn_shutter", n); rng = np.random.default_rng(zlib.crc32(b"laeufer2"))
    ys = np.arange(H)[:, None].astype(np.float32); xs = np.arange(W)[None, :].astype(np.float32)
    kante = np.zeros((H, 1), np.float32)
    for i in range(n):
        r0 = ((-(i / n + ph)) % 1.0) * H
        dy = (ys - r0 - 2.5 + H / 2) % H - H / 2
        kante = np.maximum(kante, np.exp(-dy ** 2 / (2 * 1.1 ** 2)))
    ag = a * (1 + 0.28 * kante[..., None]); og = o.copy(); og[..., 1] = og[..., 1] * (1 - 0.45 * kante)
    Image.fromarray(np.clip(ag, 0, 255).astype(np.uint8)).save(fg % "diff", quality=92)
    Image.fromarray(np.clip(og, 0, 255).astype(np.uint8)).save(fg % "arm", quality=92); nm.save(fg % "nor_gl", quality=92)
    st = np.zeros((H, W), np.float32)
    for i in range(n):
        if rng.random() < 0.5: continue                                           # nicht jede Fuge laeuft
        r0 = ((-(i / n + ph)) % 1.0) * H
        for _ in range(int(rng.integers(1, 3))):
            xc = rng.uniform(0, W); bw = rng.uniform(6.0, 12.0); L = rng.uniform(2.0, 6.0) * H / n   # lange senkrechte Laeufer, nicht Punkte
            dy = (ys - r0) % H
            dx = np.minimum(np.abs(xs - xc), W - np.abs(xs - xc))
            br = bw * (1 + 0.8 * np.clip(dy / L, 0, 1))                              # nach unten breiter und blasser
            st += np.exp(-dx ** 2 / (2 * br ** 2)) * np.clip(1 - dy / L, 0, 1) ** 1.6 * (dy < L) * rng.uniform(0.75, 1.0)
    st = np.asarray(Image.fromarray((np.clip(st, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5)), np.float32) / 255
    al2 = ag * (1 - 0.92 * st[..., None]) + np.array((150, 82, 38), np.float32) * 0.92 * st[..., None]   # Pruefstelle 17.12.: doppelt so kraeftig, heller als Grund
    Image.fromarray(np.clip(al2, 0, 255).astype(np.uint8)).save(fl % "diff", quality=92)
    o2 = og.copy(); o2[..., 1] = np.clip(o2[..., 1] + 60 * st, 0, 255); o2[..., 2] = o2[..., 2] * (1 - 0.6 * st)
    Image.fromarray(o2.astype(np.uint8)).save(fl % "arm", quality=92); nm.save(fl % "nor_gl", quality=92)


def mats(v, zust):
    if zust == "halboffen": zust = "verwittert"        # alte Sonderform: klemmt halb offen, Optik verwittert
    m = _mats0(v, zust)
    if v != "altnavy": return m
    # Lords Texturregel 20:04: Original-CC0 weiterverwenden. ls_rolltor_lamelle = aus dem alten GLB extrahiert (stahl_verzinkt_rostadern
    # getoent, mit den Original-Rostflecken), Schienen/Blende = ls_stahl_anthrazit, Endleiste = stahl_verzinkt_rostadern. Mehr Rost nur je Zustand dazu.
    fl = {"heil": 0.0, "verwittert": 0.12, "beschaedigt": 0.2, "zerstoert": 0.3}[zust]
    rr = {"heil": 0.0, "verwittert": 0.25, "beschaedigt": 0.35, "zerstoert": 0.5}[zust]
    ro = dict(rost_von="rusty_metal_02", rost=rr * 0.3, rost_fein=2, rost_ton=0.5) if zust != "heil" else {}   # keine gestempelten Flecken: Laeufer kommen aus dem Set
    laeufer_set(); pz = "ls_rolltor_lamelle_g" if zust == "heil" else "ls_rolltor_lamelle_laeufer2"
    m["panzer"] = PH.mat(pz, 1.37, name="ls_rolltor_alt_panzer_%s" % zust, n=1024, metal=1.0, rough_add=0.0 if zust == "heil" else 0.1,
                         dunkel=1.08, grau=0.0, **ro)   # Pruefstelle 17.12.: hoechstens 10 % heller, Wolken bleiben   # Originalwolken bleiben   # verwittert: stumpfer, ausgeblichen
    m["unten"] = [PH.mat(pz, 1.37, name="ls_rolltor_alt_panzer_%s_u%d" % (zust, k), n=512, metal=1.0, dunkel=d_,
                         rost_von="rusty_metal_02", rost=min(1.0, rr + r_), rost_fein=1, rost_ton=0.45) for k, (d_, r_) in enumerate(((0.7, 0.3), (0.8, 0.2), (0.9, 0.1)))]
    ro2 = dict(rost_von="rusty_metal_02", rost=rr * 0.6, rost_fein=2, rost_ton=0.5) if zust != "heil" else {}   # Blende/Schiene: nur Rostschleier, keine Flecken
    m["blende"] = PH.mat("ls_stahl_anthrazit", 1.0, name="ls_rolltor_alt_blende_%s" % zust, n=512, metal=1.0, ausschnitt=(0.2, 0.2, 0.8, 0.8), **ro2) if zust == "heil" else \
        PH.mat("ls_stahl_anthrazit", 1.0, name="ls_rolltor_alt_blende_%s" % zust, n=512, metal=0.6, dunkel=1.3, grau=0.5, rough_add=0.45, ausschnitt=(0.2, 0.2, 0.8, 0.8), **ro2)   # ohne die hellen Punkte der Kachelraender   # stumpf, ausgeblichen
    m["schiene"] = PH.mat("ls_stahl_anthrazit", 1.0, name="ls_rolltor_alt_schiene_%s" % zust, n=256, metal=1.0, ausschnitt=(0.2, 0.2, 0.8, 0.8), **ro2)
    m["alu"] = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_rolltor_alt_endleiste_%s" % zust, n=256, metal=0.7, dunkel=0.6, rough_add=0.3)   # matt: spiegelt keinen hellen Boden
    return m


R.mats = mats
R.EXTRAS_ADD = dict(remaster_von_alt=True, textur_quelle="cc0:ls_rolltor_lamelle (Original aus altem GLB = stahl_verzinkt_rostadern getoent) + cc0:ls_stahl_anthrazit + cc0:stahl_verzinkt_rostadern, Rost cc0:rusty_metal_02")

_baue0 = R.baue
def _baue(v, w, h, lage, zust, out):
    import zlib
    R.UOFF = (zlib.crc32(("%dx%d_%s_%s" % (w, h, lage, zust)).encode()) % 1000) / 1000.0 * 1.37   # Wolkenversatz je Block (Pruefstelle 17.12.)
    return _baue0(v, w, h, lage, zust, out)
R.baue = _baue

R.NAME_FN = lambda v, w, h, lage, zust: "ls_block_rolltor_%dx%d_%s%s" % (w, h, lage, "" if zust == "heil" else "_" + zust)

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    gs = [tuple(map(int, g.split("x"))) for g in R._arg(2, ["%dx%d" % g for g in GROESSEN])] if len(sys.argv) > 2 else GROESSEN
    for (w, h) in gs:
        for l in R.LAGEN:
            for z in R.ZUSTAENDE:
                r = R.baue("altnavy", w, h, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        R.NAME_FN, alt = (lambda v, w, h, lage, zust: "ls_block_rolltor_%dx%d" % (w, h)), R.NAME_FN
        log.append(R.baue("altnavy", w, h, "mitte", "heil", OUT)); R.NAME_FN = alt
        if (w, h) == (4, 3):          # alte Sonderform _halboffen (Tankstelle): klemmt halb offen, je Lage + alte Grund-ID
            for l in R.LAGEN:
                log.append(R.baue("altnavy", 4, 3, l, "halboffen", OUT))
            R.NAME_FN, alt = (lambda v, w, h, lage, zust: "ls_block_rolltor_4x3_halboffen"), R.NAME_FN
            log.append(R.baue("altnavy", 4, 3, "mitte", "halboffen", OUT)); R.NAME_FN = alt
        if (w, h) == (4, 3):          # alte Sonderform _ausgerissen = zerstoert
            for l in ("", "_mitte", "_vorn", "_hinten"):
                src = os.path.join(OUT, "ls_block_rolltor_4x3_%s_zerstoert.glb" % (l[1:] or "mitte"))
                R.NAME_FN, alt = (lambda v, w, h, lage, zust, l=l: "ls_block_rolltor_4x3%s_ausgerissen" % l), R.NAME_FN
                log.append(R.baue("altnavy", 4, 3, l[1:] or "mitte", "zerstoert", OUT)); R.NAME_FN = alt
    json.dump(log, open(os.path.join(OUT, "p51_log.json"), "w"), indent=1)
