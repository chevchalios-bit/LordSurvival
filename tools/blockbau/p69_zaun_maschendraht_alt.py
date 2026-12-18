"""P69 Remaster Garten-Maschendrahtzaun 1 m (alte IDs ls_block_zaun_maschendraht_{gerade,ende,ecke}_1x1), Block-Bauer 2, 17.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_zaun_maschendraht_*_1x1.jpg (alt 1,00 x 0,98 x 0,17): duenner verzinkter Rundpfosten (fleckig hell) mit
gruener Kunststoffkappe auf rundem Betonfuss, Geflecht ~0,05-0,97 m, drei Spanndraehte (unten, Mitte, oben), Ende/Ecke mit Diagonalstrebe
auf eigenem kleinen Betonfuss. Geflecht, Zink, Beton, Gras und Zustaende wie p68 (gemeinsame Materialien).
Zustaende heil, verwittert, beschaedigt (Geflecht eingedrueckt, unten aufgebogen), zerstoert (schief zur Zellmitte, abgesackt, in der Zelle).
IDs: <id> (Grundform = mitte heil) und <id>_<mitte|vorn|hinten>[_zustand]
Aufruf: python p69_zaun_maschendraht_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math
import numpy as np
os.environ["LS_COLNAME"] = "-colonly"
from glbbau import Mesh, write_glb
import phmat as PH
import p68_zaun_industrie_alt as P68

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p69"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = {"gerade": "ls_block_zaun_maschendraht_gerade_1x1", "ende": "ls_block_zaun_maschendraht_ende_1x1", "ecke": "ls_block_zaun_maschendraht_ecke_1x1"}
LAGEN = {"mitte": 0.0, "vorn": 0.46, "hinten": -0.46}
ZUSTAENDE = P68.ZUSTAENDE
A = dict(rp=0.022, hp=0.955, gy=(0.06, 0.95), rohr=False, strebe=False, fuss=(0.085, 0.08), span=(0.06, 0.5, 0.95), binde=(0.06, 0.95))   # Geflecht endet glatt am oberen Spanndraht
_K = {}


_M = {}
def mats(zust):
    """P68-Saetze, aber eigenes Garten-Geflecht (alt: duenner dunkler schiefergrauer Draht ~60/65/75, verschwindet fast vor dem Hintergrund)
    und heller Betonklotz; Spanndraehte hell wie alt."""
    st = P68.ST[zust]
    if st not in _M:
        m = dict(P68.mats(zust))
        T = os.path.join(P68.P58.KIT, "textures"); rng = np.random.default_rng(91 + st)
        from PIL import Image
        def lade(n, size=1024):
            return np.asarray(Image.open(os.path.join(T, n)).convert("RGB").resize((size, size), Image.LANCZOS), np.float32)
        wd, wn, wa = lade("modular_chainlink_fence_wire_diff_2k.jpg"), lade("modular_chainlink_fence_wire_nor_gl_2k.jpg"), lade("modular_chainlink_fence_wire_arm_2k.jpg", 512)
        # BB1 1812b (Note 4): Draht zu duenn fuer Alpha bei FXAA, auf 20 m unsichtbar, nah "loser Schleier" -> Draht ~1,4x breiter (9er-Filter wirkte nah wie Streckmetall) (Maske bei 2K
        # gedehnt), Farbe der Drahtflaeche mitgedehnt (sonst dunkle Raender), Ton heller (verzinkt-grau statt schiefer), damit er vor Gras steht
        from PIL import ImageFilter
        al2 = Image.open(os.path.join(T, "modular_chainlink_fence_wire_alpha_2k.png")).convert("L").filter(ImageFilter.MaxFilter(5))
        al = np.asarray(al2.resize((1024, 1024), Image.LANCZOS), np.float32)
        lumi = Image.fromarray(np.asarray(Image.open(os.path.join(T, "modular_chainlink_fence_wire_diff_2k.jpg")).convert("L"))).filter(ImageFilter.MaxFilter(5))
        lum = np.asarray(lumi.resize((1024, 1024), Image.LANCZOS), np.float32)[..., None]; lum = lum / max(1.0, float(np.median(lum[al > 128])))
        # BB1 1812d (Note 5: 12 m dunkle Rauten, 20 m unsichtbar): Farbe der durchsichtigen Texel = Drahtfarbe (sonst ziehen die Mips das Grau
        # Richtung schwarz), Ton heller verzinkt, Metall 0,55 (Fern-Shader nimmt nur die Faktoren: Metall 1 + rau 1 wirkte vor Gras dunkel)
        ton = np.array(((122, 128, 132), (108, 110, 108), (94, 86, 76))[st], np.float32)
        lum = np.where(al[..., None] > 40, lum, 1.0); col = ton * np.clip(lum, 0.6, 1.4) ** 0.6
        if st:
            f = P68.P58._rausch(rng, (14, 14), 1024)[..., None]; mk = np.clip((f - 0.55) * 4, 0, 1) * 0.5
            col = col * (1 - mk) + np.array((58, 44, 36)) * mk
        wa = wa.copy(); wa[..., 1] = np.clip(wa[..., 1] + 40, 0, 255); wa[..., 2] = np.clip(wa[..., 2] * 0.7, 0, 255)
        w = P68.Mat("ls_zmd_geflecht_%d" % st, "x", custom=(P68.P58._png(np.dstack([col, al])), P68.P58._jpg(wn, 92), P68.P58._jpg(wa)), metal=0.55, rough=0.8, alpha="mask", double=True)
        w.noatlas = True; w.cutoff = 0.4; w.extras = {"alpha_ferne": "alpha_to_coverage"}
        m["wire"] = w
        m["stahl"] = PH.farbe("ls_zmd_spann_%d" % st, ((178, 182, 184), (150, 150, 146), (130, 124, 116))[st], 0.45 + 0.15 * st, 0.85)
        m["beton_hell"] = PH.mat("concrete", 1.0, name="ls_zmd_betonklotz" + ["", "_alt", "_kaputt"][st], n=512, metal=0.0, grau=0.85, dunkel=(1.12, 1.0, 0.92)[st])
        _M[st] = m
    return _M[st]


def kappe_mat(st):
    if st not in _K: _K[st] = PH.farbe("ls_zmd_kappe_%d" % st, ((30, 76, 46), (40, 70, 50), (52, 70, 56))[st], 0.45 + 0.15 * st, 0.0)
    return _K[st]


def pfosten(M, m, x, z, rng):
    st = m["st"]; rp = A["rp"]; hp = A["hp"]
    M.tube(m["zink"], (x, 0.0, z), (x, hp, z), rp, segs=12, caps=False, col=False)
    M.tube(kappe_mat(st), (x, hp, z), (x, hp + 0.022, z), rp + 0.004, r1=rp * 0.7, segs=12, caps=True, col=False)        # Kunststoffkappe
    fr, fh = A["fuss"]; M.box(m["beton_hell"], x - fr, x + fr, -0.01, fh, z - fr, z + fr, ch=0.012, col=False)              # heller Betonklotz wie alt (~17 x 8 cm)
    if st:                                                                                                               # Rost am Kappenrand, Gruenbelag am Klotz
        M.tube(m["rost"], (x, hp - 0.012, z), (x, hp, z), rp + 0.0008, segs=12, caps=False, col=False)
        for (nx_, nz_) in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if rng.random() < 0.75:
                hh = rng.uniform(0.025, 0.06) * (1 + 0.3 * st); w_ = rng.uniform(0.06, 0.15)
                cx_ = x + nx_ * (fr + 0.0008); cz_ = z + nz_ * (fr + 0.0008); ox = rng.uniform(-fr + w_ / 2, fr - w_ / 2)
                if nx_: M.box(m["moos"], cx_ - 0.0005, cx_ + 0.0005, 0.0, hh, z + ox - w_ / 2, z + ox + w_ / 2, ch=0.0, col=False)
                else: M.box(m["moos"], x + ox - w_ / 2, x + ox + w_ / 2, 0.0, hh, cz_ - 0.0005, cz_ + 0.0005, ch=0.0, col=False)
    for y in A["span"]:                                                                                                  # Spanndrahthalter
        M.tube(m["stahl"], (x, y - 0.006, z), (x, y + 0.006, z), rp + 0.003, segs=10, caps=False, col=False)
    if st:
        for _ in range(2 + st):
            aa = rng.uniform(0, 2 * math.pi); M.tube(m["moos"], (x + math.cos(aa) * fr * 0.8, fh * 0.3, z + math.sin(aa) * fr * 0.8),
                                                    (x + math.cos(aa) * fr * 0.75, fh * 0.95, z + math.sin(aa) * fr * 0.75), 0.011, segs=5, col=False)
    for _ in range(2 + st):
        cx = float(np.clip(x + rng.choice([-1, 1]) * rng.uniform(fr, fr + 0.05), -0.46, 0.46)); cz = float(np.clip(z + rng.uniform(-0.05, 0.05), -0.46, 0.46))
        for _k in range(int(rng.integers(4, 8))):
            aa = rng.uniform(0, 2 * math.pi); hh = rng.uniform(0.06, 0.16); w = 0.006
            M.tri(m["gras"], (cx + math.cos(aa) * w, 0, cz + math.sin(aa) * w), (cx - math.cos(aa) * w, 0, cz - math.sin(aa) * w),
                  (cx + math.cos(aa + 1.6) * hh * 0.35, hh, cz + math.sin(aa + 1.6) * hh * 0.35), hint=np.array([math.cos(aa + 1.6), 0, math.sin(aa + 1.6)]))


def strebe(M, m, x, sgn, z=0.0, L=0.38):
    """Diagonalstrebe vom Pfosten (y 0,7) zum Boden in Feldrichtung sgn, eigener kleiner Betonfuss."""
    xe = x + sgn * L
    M.tube(m["zink"], (x + sgn * 0.02, 0.7, z), (xe, 0.045, z), 0.013, segs=8, col=False)
    M.tube(m["beton"], (xe, -0.01, z), (xe, 0.045, z), 0.045, r1=0.038, segs=10, caps=True, col=False)


def baue(form, lage, zust, out, grund=False):
    from p46_stahltuer_alt import merge
    idb = FORMEN[form]; zf = LAGEN[lage]
    nm = idb if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p69", form, lage, zust)).encode()))
    m = mats(zust); M = Mesh(); rp = A["rp"]
    zp = zf - (rp + 0.008) * (1 if zf > 0 else 0) + (rp + 0.008) * (1 if zf < 0 else 0)
    F = Mesh()
    if form == "gerade":
        xp = 0.0; P68.feld(F, m, A, -0.5, 0.5, zust, rng, {})
    elif form == "ende":
        xp = 0.5 - A["fuss"][0] - 0.005; P68.feld(F, m, A, -0.5, xp, zust, rng, {}); strebe(F, m, xp, -1)
    else:
        xp = zp; c = zp
        P68.feld(F, m, A, -0.5, c, zust, rng, {}); strebe(F, m, c, -1, L=min(0.38, c + 0.42))
        G = Mesh(); P68.feld(G, m, A, -c, 0.5, zust, rng, dict(sicht=False)); strebe(G, m, -c, 1, L=min(0.38, c + 0.42))
        G.xform(({}, 0), np.array([[0, 0, 1.0], [0, 1, 0], [-1.0, 0, 0]]), (c, 0, 0)); merge(M, G)
    F.xform(({}, 0), None, (0, 0, zp)); merge(M, F); pfosten(M, m, xp, zp, rng)
    if form != "ecke": M.cols.append(("box", (-0.5, 0.5, 0.0, 0.98, zp - rp, zp + rp + 0.01)))
    else: M.cols.append(("box", (-0.5, zp + rp, 0.0, 0.98, zp - rp, zp + rp + 0.01))); M.cols.append(("box", (zp - rp, zp + rp + 0.01, 0.0, 0.98, -0.5, zp + rp)))
    extras = dict(funktion="statisch", form=form, lage=lage, zustand=zust, block_masse=[1, 1, 1], remaster_von_alt=True,
                  alt_masse_m={"gerade": [1.0, 0.98, 0.17], "ende": [1.0, 0.98, 0.136], "ecke": [0.585, 0.98, 0.585]}[form],
                  textur_quelle="cc0:modular_chainlink_fence (Geflecht), fab-angeglichen:stahl_verzinkt_rostadern (Zink wie mat_verzinkt, Ton aus altem Spielbild), cc0:concrete",
                  quellen=["Poly Haven CC0 modular_chainlink_fence, concrete, rusty_metal_02; CC0 stahl_verzinkt_rostadern"])
    if zust == "zerstoert":
        s = 1 if zf < -0.01 else (-1 if zf > 0.01 else (1 if rng.random() < 0.5 else -1))
        ang = 0.0 if form == "ecke" else min(math.radians(rng.uniform(10, 14)), math.asin(min(0.95, (0.42 + abs(zf)) / 1.05)))
        Rx = np.array([[1, 0, 0], [0, math.cos(ang), -s * math.sin(ang)], [0, s * math.sin(ang), math.cos(ang)]])
        mk = ({k: 0 for k in M.prims}, 0); M.xform(mk, None, (0, 0, -zp)); M.xform(mk, Rx, (0, 0, zp))
        lo, hi = P68.bounds(M); M.xform(mk, None, (0, max(0.0, -lo[1]), 0))
        if form != "ecke": M.cols[:] = [("box", (-0.5, 0.5, 0.0, 0.85, -0.5, 0.5))]
        extras["zustand_info"] = "Pfosten schief zur Zellmitte, Geflecht abgesackt und aufgerissen"
    M.einpassen((-0.5, -0.012, -0.5), (0.5, 0.995, 0.5), rand=-0.005)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            print(baue(f, "mitte", "heil", OUT, grund=True)["name"])
