"""P85 Kanaldeckel alt (Remaster, Block-Bauer 2, 18.12.; Master v19 Kap. 04c/04d, S23).
Original ls_block_kanaldeckel_1x1 = Poly Haven CC0-Scan water_manhole_cover (D 0,69 m, 6,8 cm), lose auf dem Boden, statisch, ohne Rahmen.
Remaster: genau dieser Scan (Netz + 2K-Texturen aus der alten GLB, CC0) als Deckel, dazu Gussrahmen/Betonkranz/Schacht aus p38,
Lagen wie p38 (vorn 1,0 / mitte 0,5 / hinten 0,04 Oberkante), Zustaende heil/verwittert/beschaedigt/zerstoert, Deckel klappt nach OBEN (Lord 16.12. 15:25).
IDs: alte ID ls_block_kanaldeckel_1x1 (= hinten heil, liegt auf dem Boden wie alt), neu ls_block_kanaldeckel_1x1_<lage>[_zustand].
Aufruf: python p85_kanaldeckel_alt.py <ausgabe> [lagen] [zustaende] <alte_glb>"""
import os, sys, io, json, struct, zlib
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
import p38_schachtdeckel as P38
import phmat as PH
from glbbau import Mat

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p85"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ALT = os.environ.get("LS_ALT_GLB", "/tmp/ls_block_kanaldeckel_1x1.glb")
R_SCAN = 0.3458
P38.VARIANTEN["kanal_scan"] = ("r", round(2 * (R_SCAN + P38.RF + 0.004), 3))


def _lese_alt():
    b = open(ALT, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n])
    bl = struct.unpack("<I", b[20 + n:24 + n])[0]; bin_ = b[28 + n:28 + n + bl]
    def acc(i):
        a = j["accessors"][i]; bv = j["bufferViews"][a["bufferView"]]; o = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
        k = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]; dt = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[a["componentType"]]
        return np.frombuffer(bin_, dt, a["count"] * k, o).reshape(-1, k) if k > 1 else np.frombuffer(bin_, dt, a["count"], o)
    pr = j["meshes"][1]["primitives"][0]
    P, UV, I = acc(pr["attributes"]["POSITION"]), acc(pr["attributes"]["TEXCOORD_0"]), acc(pr["indices"])
    bilder = {}
    for k, slot in (("nor", 0), ("alb", 1), ("arm", 2)):
        im = j["images"][j["textures"][slot]["source"]]; bv = j["bufferViews"][im["bufferView"]]
        bilder[k] = bin_[bv.get("byteOffset", 0):bv.get("byteOffset", 0) + bv["byteLength"]]
    return P.copy(), UV.copy(), I.copy(), bilder


_A = None
def alt():
    global _A
    if _A is None: _A = _lese_alt()
    return _A


_M = {}
def scan_mat(zust):
    """Scan-Albedo 1:1 (heil), verwittert+: Schmutz in den Vertiefungen (aus AO), dunkler/stumpfer, Rosthof am Rand und an den Rippen."""
    if zust in _M: return _M[zust]
    from PIL import Image, ImageFilter
    P, UV, I, bl = alt()
    if zust == "heil":
        g = Mat("ls_kd_scan", "x", custom=(bl["alb"], bl["nor"], bl["arm"]), metal=1.0, rough=1.0, uv=1.0); g.noatlas = True; _M[zust] = g; return g
    st = {"verwittert": 1.0, "beschaedigt": 1.15, "zerstoert": 1.4}[zust]; rng = np.random.default_rng(zlib.crc32(("kd" + zust).encode()))
    A = np.asarray(Image.open(io.BytesIO(bl["alb"])).convert("RGB"), np.float32); R = np.asarray(Image.open(io.BytesIO(bl["arm"])).convert("RGB"), np.float32).copy()
    Hh, W = A.shape[:2]
    ao = R[..., 0:1] / 255
    def rausch(c):
        return np.asarray(Image.fromarray((rng.random((c, c)) * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32)[..., None] / 255
    n1, n2 = rausch(6), rausch(40)
    schmutz = np.clip((1 - ao) * 2.2, 0, 1) * (0.5 + 0.4 * st) * (0.6 + 0.6 * n1)                       # Dreck in Rillen/Schrift
    A = A * (1 - schmutz) + np.array((52, 46, 38), np.float32) * schmutz
    rost = np.clip((n1 * 0.6 + n2 * 0.4 - (0.62 - 0.08 * st)) * 4, 0, 1) * 0.55
    A = A * (1 - rost) + np.array((86, 56, 38), np.float32) * (A.mean(2, keepdims=True) / 90) * rost
    A = A * (1.0 - 0.06 * st)
    R[..., 1] = np.clip(R[..., 1] + 30 * st * (0.5 + 0.5 * n1[..., 0]), 0, 255); R[..., 2] = R[..., 2] * (1 - 0.6 * rost[..., 0])
    def jb(a):
        b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(b, "JPEG", quality=90); return b.getvalue()
    g = Mat("ls_kd_scan_" + zust, "x", custom=(jb(A), bl["nor"], jb(R)), metal=1.0, rough=1.0, uv=1.0); g.noatlas = True
    _M[zust] = g
    return g


_deckel_alt = P38.deckel
def deckel(D, m, v, form, L, zust, rng):
    if v != "kanal_scan": return _deckel_alt(D, m, v, form, L, zust, rng)
    P, UV, I, _ = alt(); mat = scan_mat(zust)
    top = P[:, 1].max(); Q = P - np.array([0.0, top, 0.0])               # Oberkante y = 0 (liegt buendig im Falz)
    for t in I.reshape(-1, 3):
        a, b_, c = Q[t[0]], Q[t[1]], Q[t[2]]
        D.tri(mat, a, b_, c, uvs=[tuple(UV[t[0]]), tuple(UV[t[1]]), tuple(UV[t[2]])])
    h = L / 2 - P38.RF - 0.004
    D.cols.append(("box", (-h, h, -0.05, 0.0, -h, h)))
P38.deckel = deckel


def baue(lage, zust, out, alte_id=False):
    r = P38.baue("kanal_scan", lage, zust, out)
    alt_nm = "ls_block_schachtdeckel_kanal_scan_1x1_%s%s" % (lage, "" if zust == "heil" else "_" + zust)
    neu = "ls_block_kanaldeckel_1x1" if alte_id else "ls_block_kanaldeckel_1x1_%s%s" % (lage, "" if zust == "heil" else "_" + zust)
    src = os.path.join(out, alt_nm + ".glb"); dst = os.path.join(out, neu + ".glb")
    b = open(src, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n]); rest = b[20 + n:]
    for nd in j["nodes"]:
        if "name" in nd: nd["name"] = nd["name"].replace(alt_nm, neu)
    for ms in j.get("meshes", []):
        if "name" in ms: ms["name"] = ms["name"].replace(alt_nm, neu)
    for sc in j.get("scenes", []):
        if "name" in sc: sc["name"] = sc["name"].replace(alt_nm, neu)
    for nd in j["nodes"]:
        ex = nd.get("extras")
        if isinstance(ex, dict) and "variante" in ex:
            ex.update(familie="kanaldeckel_alt", textur_quelle="cc0:water_manhole_cover (Poly Haven Scan, aus alter GLB)",
                      quellen=["Poly Haven CC0: water_manhole_cover, rusty_metal_02, rust_coarse_01, concrete"])
            if alte_id: ex.update(remaster_von_alt=True, alt_masse_m=[0.692, 0.068, 0.692])
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * ((4 - len(js) % 4) % 4)
    total = 12 + 8 + len(js) + len(rest)
    open(dst, "wb").write(struct.pack("<III", 0x46546C67, 2, total) + struct.pack("<II", len(js), 0x4E4F534A) + js + rest)
    os.remove(src)
    return neu


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for l in _arg(2, list(P38.LAGEN)):
        for z in _arg(3, P38.ZUSTAENDE):
            print(baue(l, z, OUT), flush=True)
    if not (len(sys.argv) > 2 and sys.argv[2]):
        print(baue("hinten", "heil", OUT, alte_id=True))
