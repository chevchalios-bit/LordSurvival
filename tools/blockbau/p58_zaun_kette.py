"""BB2 p58 Maschendrahtzaun aus dem CC0-Scan-Bausatz Poly Haven "modular_chainlink_fence" (Master v19 Kap. 04d; Lord 17.12.: echte Scans
statt Eigenbau). Bausatz ist im 1-m-Raster (Pfosten je 1 m/2 m, Hoehe 2,52 m) -> hoch (x3, Originalhoehe) und normal (x2, y * 0,79).
Pfosten/Rahmen = Scan-Netze mit Originaltexturen; Geflecht = Rechteck-Gitter mit Scan-Textur + Alpha (wire_alpha), Dichte bleibt beim
Strecken erhalten. Rahmen werden stueckweise gestreckt (Enden starr), damit runde Rohre rund bleiben.
Formen: gerade_1xH, gerade_2xH, ende_1xH (Abschlusspfosten), ecke_1xH (Arm -x bis Ecke bei x = z = z_lage, Arm -z ab der Ecke), tor_2xH
(Gehtuer animiert, Knoten "blatt", Clips open/close, Ruhelage zu). Lagen mitte/vorn/hinten (z 0 / +0,44 / -0,44).
Zustaende: heil, verwittert (Rost/Schmutz auf Pfosten und Draht), beschaedigt (Geflecht eingedrueckt, Loch unten), zerstoert (Geflecht
aufgerissen und durchgesackt, Pfosten schief zur Zellmitte, bleibt in der Zelle).
IDs: ls_block_zaun_draht_kette_<form>_<w>x<h>_<lage>[_zustand]
Aufruf: python3 tools/blockbau/p58_zaun_kette.py <ausgabe> [formen] [hoehen] [lagen] [zustaende]"""
import os, sys, io, json, math, zlib
import numpy as np
from PIL import Image, ImageFilter
sys.path.insert(0, os.path.dirname(__file__))
os.environ.setdefault("LS_COLNAME", "-colonly")
from glbbau import Mesh, Mat, write_glb
import phmat as PH

KIT = os.path.join(os.path.dirname(__file__), "..", "..", "quellen_cloud", "polyhaven_sperren_17-12", "modular_chainlink_fence")
OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p58"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
FORMEN = {"gerade_1": 1, "gerade_2": 2, "ende_1": 1, "ecke_1": 1, "tor_2": 2}
HOEHEN = {"2": 0.79, "3": 1.0}
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
PR = 0.075                                                                     # Pfostenradius (Bausatz 150 mm)

# ---------------------------------------------------------------- Bausatz lesen
G = json.load(open(os.path.join(KIT, "modular_chainlink_fence_2k.gltf"))); BIN = open(os.path.join(KIT, "modular_chainlink_fence.bin"), "rb").read()


def _acc(i):
    a = G["accessors"][i]; bv = G["bufferViews"][a["bufferView"]]; n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    dt = {5126: np.float32, 5123: np.uint16, 5125: np.uint32}[a["componentType"]]
    arr = np.frombuffer(BIN, dt, a["count"] * n, bv.get("byteOffset", 0) + a.get("byteOffset", 0))
    return (arr.reshape(-1, n) if n > 1 else arr).astype(np.float64 if dt == np.float32 else np.int64)


def teil(name):
    """Primitiven eines Bausatz-Knotens in Knoten-Koordinaten: [(mat, P, N, UV, I)]; Geflecht-UVs mit KHR_texture_transform."""
    nd = [n for n in G["nodes"] if n.get("name") == name][0]; out = []
    for p in G["meshes"][nd["mesh"]]["primitives"]:
        mat = G["materials"][p["material"]]; uv = _acc(p["attributes"]["TEXCOORD_0"]).copy()
        tt = mat.get("pbrMetallicRoughness", {}).get("baseColorTexture", {}).get("extensions", {}).get("KHR_texture_transform")
        if tt:
            s = tt.get("scale", [1, 1]); r = tt.get("rotation", 0.0); o = tt.get("offset", [0, 0])
            u, v = uv[:, 0] * s[0], uv[:, 1] * s[1]; c, sn = math.cos(r), math.sin(r)
            uv = np.stack([c * u + sn * v + o[0], -sn * u + c * v + o[1]], 1)
        out.append(("wire" if "wire" in mat["name"] else "posts", _acc(p["attributes"]["POSITION"]), _acc(p["attributes"]["NORMAL"]), uv, _acc(p["indices"])))
    return out


# ---------------------------------------------------------------- Materialien (Scan-Texturen, Zustaende per Bildbearbeitung)
_MC = {}


def _jpg(a, q=88):
    b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(b, "JPEG", quality=q); return b.getvalue()


def _png(a):
    b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").save(b, "PNG"); return b.getvalue()


def _rausch(rng, cells, n):
    r = rng.random(cells).astype(np.float32)
    return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), np.float32) / 255


def mats(zust):
    if zust in _MC: return _MC[zust]
    st = {"heil": 0.0, "verwittert": 1.0, "beschaedigt": 1.2, "zerstoert": 1.5}[zust]
    rng = np.random.default_rng(zlib.crc32(zust.encode())); T = os.path.join(KIT, "textures")
    rost = np.asarray(Image.open(os.path.join(PH.ROOT, "rusty_metal_02_diff_2k.jpg")).convert("RGB").resize((1024, 1024)), np.float32) \
        if os.path.exists(os.path.join(PH.ROOT, "rusty_metal_02_diff_2k.jpg")) else None
    def lade(n, size=1024):
        return np.asarray(Image.open(os.path.join(T, n)).convert("RGB").resize((size, size), Image.LANCZOS), np.float32)
    pd, pn, pa = lade("modular_chainlink_fence_posts_diff_2k.jpg", 2048), lade("modular_chainlink_fence_posts_nor_gl_2k.jpg", 2048), lade("modular_chainlink_fence_posts_arm_2k.jpg", 1024)
    wd, wn, wa = lade("modular_chainlink_fence_wire_diff_2k.jpg"), lade("modular_chainlink_fence_wire_nor_gl_2k.jpg"), lade("modular_chainlink_fence_wire_arm_2k.jpg", 512)
    al = np.asarray(Image.open(os.path.join(T, "modular_chainlink_fence_wire_alpha_2k.png")).convert("L").resize((1024, 1024), Image.LANCZOS), np.float32)
    if st > 0 and rost is not None:
        # Pfosten: Zink matt + Rostflecken (grosse weiche Masken), Schmutz; Draht: Rostton nach Maske
        m = np.clip((_rausch(rng, (10, 10), 2048) - (0.62 - 0.08 * st)) * 4, 0, 1)[..., None] * (0.35 + 0.25 * st)
        rr = np.asarray(Image.fromarray(rost.astype(np.uint8)).resize((2048, 2048)), np.float32)
        pd = pd * (1 - 0.12 * st) * (1 - m) + rr * m
        pa[..., 1] = np.clip(pa[..., 1] + 30 * st, 0, 255)
        mw = np.clip((_rausch(rng, (8, 8), 1024) - (0.5 - 0.15 * st)) * 3, 0, 1)[..., None] * (0.5 + 0.25 * st)
        wd = wd * (1 - 0.15 * st) * (1 - mw) + rost * mw * 0.8
        wa[..., 1] = np.clip(wa[..., 1] + 30 * st, 0, 255)
    pf = Mat("ls_kette_pfosten_%s" % zust, "x", custom=(_jpg(pd), _jpg(pn, 92), _jpg(pa)), metal=1.0, rough=1.0); pf.noatlas = True
    al = np.asarray(Image.fromarray(al.astype(np.uint8)).filter(ImageFilter.MaxFilter(3)), np.float32)   # Draht etwas dicker: Deckung bleibt in kleinen Mips (BB1: 20 m fast unsichtbar)
    dr = Mat("ls_kette_geflecht_%s" % zust, "x", custom=(_png(np.dstack([wd, al])), _jpg(wn, 92), _jpg(wa)), metal=1.0, rough=1.0, alpha="mask", double=True)
    dr.noatlas = True; dr.cutoff = 0.3; dr.extras = {"alpha_ferne": "alpha_to_coverage"}
    _MC[zust] = {"posts": pf, "wire": dr}
    return _MC[zust]


# ---------------------------------------------------------------- Bausteine
def strecken(x, a0, a1, b0, b1, starr=0.09):
    """Stueckweise: Enden (starr) verschieben, Mitte linear strecken (Rohre bleiben rund)."""
    x = np.asarray(x, float); out = np.empty_like(x)
    lo = x < a0 + starr; hi = x > a1 - starr; mid = ~(lo | hi)
    out[lo] = x[lo] - a0 + b0; out[hi] = x[hi] - a1 + b1
    k = ((b1 - starr) - (b0 + starr)) / max((a1 - starr) - (a0 + starr), 1e-6)
    out[mid] = (b0 + starr) + (x[mid] - (a0 + starr)) * k
    return out


def einfuegen(M, mat, P, N, UV, I, R=None, t=(0, 0, 0)):
    d = M._p(mat); o = len(d["P"]); M._bid += 1
    if R is not None: P = P @ R.T; N = N @ R.T
    P = P + np.asarray(t)
    d.setdefault("C", []).extend([M._bid] * len(P)); d.setdefault("S", []).extend([None] * len(P))
    d["P"].extend(map(tuple, P)); d["N"].extend(map(tuple, N)); d["T"].extend(map(tuple, UV)); d["I"].extend((np.asarray(I).ravel() + o).tolist())


def ry(a):
    c, s = math.cos(a), math.sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


def pfosten(M, m, art, x, z, ys, kipp=None):
    """Pfosten (Bausatz-Knoten art) mit Fuss bei (x, 0, z); kipp = (Achse-Rotation) fuer zerstoert."""
    for (mn, P, N, UV, I) in teil(art):
        P = P * np.array([1, ys, 1]); Nn = N / np.array([1, ys, 1]); Nn /= np.linalg.norm(Nn, axis=1, keepdims=True)
        einfuegen(M, m[mn], P, Nn, UV, I, R=kipp, t=(x, 0, z))
    M.cols.append(("box", (x - PR, x + PR, 0.0, 2.52 * ys, z - PR, z + PR)))


def feld(M, m, x0, x1, ys, zust, rng, R=np.eye(3), t=np.zeros(3), quelle="modular_chainlink_fence_double", col=True):
    """Zaunfeld zwischen Pfostenoberflaeche x0 und x1 (lokal entlang +x, z = 0): Rahmen aus dem Scan (gestreckt), Geflecht als Gitter."""
    teile = teil(quelle); off = 2.0 if "double" in quelle else 1.0                  # Feld im Bausatz rechts vom Pfosten bei 0 bis Pfosten bei off
    src0, src1 = 0.0 + PR - 0.03, off - PR + 0.03
    for (mn, P, N, UV, I) in teile:
        if mn == "posts":
            Q = P.copy(); Q[:, 0] = strecken(Q[:, 0] + off, src0, src1, x0 - 0.03, x1 + 0.03); Q[:, 1] *= ys
            Nn = N / np.array([1, ys, 1]); Nn /= np.linalg.norm(Nn, axis=1, keepdims=True)
            einfuegen(M, m["posts"], Q, Nn, UV, I, R=R, t=t)
        else:
            # Affine UV-Abbildung (x, y) -> (u, v) aus dem Scan, Geflecht als Gitter neu (Dichte bleibt)
            A = np.c_[P[:, 0] + off, P[:, 1], np.ones(len(P))]; cu, *_ = np.linalg.lstsq(A, UV, rcond=None)
            zw = float(P[:, 2].mean()); wx0, wx1 = x0 + (P[:, 0].min() + off - src0) - 0.03 + 0.0, x1 - (src1 - (P[:, 0].max() + off)) + 0.03
            wy0, wy1 = P[:, 1].min() * ys, P[:, 1].max() * ys
            nx = max(2, int((wx1 - wx0) / 0.08)); ny = max(2, int((wy1 - wy0) / 0.08))
            X, Y = np.meshgrid(np.linspace(wx0, wx1, nx + 1), np.linspace(wy0, wy1, ny + 1))
            Z = np.full_like(X, zw)
            loch = np.zeros((ny, nx), bool)
            if zust == "verwittert":                                             # Geflecht leicht durchgehangen/ausgebeult (alt, gespannt nachgelassen)
                Z -= 0.035 * np.sin(np.pi * np.clip((X - wx0) / (wx1 - wx0), 0, 1)) * np.sin(np.pi * np.clip((Y - wy0) / (wy1 - wy0), 0, 1))
            if zust in ("beschaedigt", "zerstoert"):
                st = 1.0 if zust == "beschaedigt" else 1.8
                cx, cy = rng.uniform(wx0 + 0.25, wx1 - 0.25) if wx1 - wx0 > 0.6 else (wx0 + wx1) / 2, rng.uniform(0.6, 1.3) * ys
                sg_ = float(rng.choice([-1, 1]) if zust == "beschaedigt" else 1)
                Z -= 0.17 * st * np.exp(-((X - cx) ** 2 + (Y - cy) ** 2) / (2 * (0.4 * st) ** 2)) * sg_          # deutliche Delle (angefahren/eingetreten)
                bx_ = rng.uniform(wx0 + 0.2, wx1 - 0.2) if wx1 - wx0 > 0.5 else (wx0 + wx1) / 2           # unten aufgebogen (durchgekrochen)
                f_ = np.exp(-((X - bx_) / 0.28) ** 2) * np.clip(1 - (Y - wy0) / 0.45, 0, 1) ** 2
                Z += 0.2 * f_ * -sg_; Y = Y + 0.08 * f_
                if zust == "zerstoert":                                         # oben durchgesackt, vom oberen Rahmen geloest
                    Y = Y - 0.35 * ys * np.clip((Y - wy0) / (wy1 - wy0), 0, 1) ** 2 * np.sin(np.pi * np.clip((X - wx0) / (wx1 - wx0), 0, 1))
                    Z -= 0.12 * np.clip((Y - wy0) / (wy1 - wy0), 0, 1) ** 2
                hx, hy = rng.uniform(wx0 + 0.15, wx1 - 0.15) if wx1 - wx0 > 0.4 else (wx0 + wx1) / 2, rng.uniform(0.1, 0.5) * ys
                xc, yc = (X[:-1, :-1] + X[1:, 1:]) / 2, (Y[:-1, :-1] + Y[1:, 1:]) / 2
                rad = (0.22 if zust == "beschaedigt" else 0.34)
                loch = ((xc - hx) / rad) ** 2 + ((yc - hy) / (rad * 1.3)) ** 2 < 1 + 0.3 * rng.random(loch.shape)
            Pg = np.c_[X.ravel(), Y.ravel(), Z.ravel()]
            Ug = np.c_[X.ravel(), Y.ravel(), np.ones(X.size)] @ cu
            Ng = np.tile([0.0, 0.0, 1.0], (len(Pg), 1))
            idx = []
            for j in range(ny):
                for i in range(nx):
                    if loch[j, i]: continue
                    a = j * (nx + 1) + i; idx += [a, a + 1, a + nx + 2, a, a + nx + 2, a + nx + 1]
            einfuegen(M, m["wire"], Pg, Ng, Ug, idx, R=R, t=t)
            if col:
                c0 = R @ np.array([wx0, 0.0, -0.025]) + t; c1 = R @ np.array([wx1, wy1, 0.025]) + t
                lo, hi = np.minimum(c0, c1), np.maximum(c0, c1)
                M.cols.append(("box", (lo[0], hi[0], 0.0, hi[1], lo[2], hi[2])))


# ---------------------------------------------------------------- Bloecke
def baue(form, h, lage, zust, out):
    w = FORMEN[form]; ys = HOEHEN[h]; zl = LAGEN[lage]; art = form.split("_")[0]
    nm = "ls_block_zaun_draht_kette_%s_%dx%s_%s%s" % (art, w, h, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(nm.encode())); m = mats(zust); M = Mesh()
    x0 = -w / 2 + PR                                                            # Pfosten am -x-Rand, Feld bis zum naechsten Pfosten (Nachbarzelle)
    kipp = None
    if zust == "zerstoert":                                                     # Pfosten schief zur Zellmitte (bleibt in der Zelle)
        kipp = np.array([[1, 0, 0], [0, math.cos(-0.12 * np.sign(zl or 1)), -math.sin(-0.12 * np.sign(zl or 1))], [0, math.sin(-0.12 * np.sign(zl or 1)), math.cos(-0.12 * np.sign(zl or 1))]]) if lage != "mitte" else \
            np.array([[1, 0, 0], [0, math.cos(0.08), -math.sin(0.08)], [0, math.sin(0.08), math.cos(0.08)]])
    extras = dict(funktion="statisch", form=art, lage=lage, zustand=zust, variante="kette_verzinkt", familie="zaun_draht_kette",
                  block_masse=[w, int(h), 1], textur_quelle="cc0:modular_chainlink_fence (Poly Haven Scan-Bausatz)",
                  quellen=["Poly Haven CC0: modular_chainlink_fence, rusty_metal_02"], braucht_strom=False, strom_fallback="keiner", verbrauch_w=0)
    if art == "gerade":
        pfosten(M, m, "modular_chainlink_fence_post", x0, zl, ys, kipp)
        feld(M, m, x0 + PR, w / 2, ys, zust, rng, t=np.array([0, 0, zl]), quelle="modular_chainlink_fence_double" if w == 2 else "modular_chainlink_fence")
    elif art == "ende":
        pfosten(M, m, "modular_chainlink_fence_end_01", x0, zl, ys, kipp)
    elif art == "ecke":
        if zl - x0 > 0.3:                                                      # Arm -x: Pfosten am Zellrand + Feld bis zum Eckpfosten
            pfosten(M, m, "modular_chainlink_fence_post", x0, zl, ys, kipp)
            feld(M, m, x0 + PR, zl - PR, ys, zust, rng, t=np.array([0, 0, zl]), quelle="modular_chainlink_fence")
        pfosten(M, m, "modular_chainlink_fence_start_01_corner_01", zl, zl, ys)
        R90 = ry(math.pi / 2)                                                   # lokal +x -> Welt -z
        feld(M, m, PR, zl + 0.5, ys, zust, rng, R=R90, t=np.array([zl, 0, zl]), quelle="modular_chainlink_fence")
    elif art == "tor":
        pfosten(M, m, "modular_chainlink_fence_post", x0, zl, ys, kipp if zust == "zerstoert" else None)
        for nn in ("modular_chainlink_fence_door_frame", "modular_chainlink_fence_door_latch"):
            nd = [n for n in G["nodes"] if n.get("name") == nn][0]; tr = np.array(nd.get("translation", [0, 0, 0]))
            for (mn, P, N, UV, I) in teil(nn):
                if mn == "wire":                                               # Oberlicht-Geflecht: als Gitter mit Alpha
                    pass
                Q = P + tr * np.array([0, 1, 0]); Q = Q * np.array([1, ys, 1]); Q[:, 0] += x0 + (tr[0] if nn.endswith("latch") else 0)
                Nn = N / np.array([1, ys, 1]); Nn /= np.linalg.norm(Nn, axis=1, keepdims=True)
                einfuegen(M, m[mn], Q, Nn, UV, I, t=(0, 0, zl))
        M.cols.append(("box", (x0 + 1.9, x0 + 1.95, 0.0, 2.4 * ys, zl - 0.05, zl + 0.05)))
        # Gehtuer als Teil "blatt": Band bei Bausatz-x 0,549
        nd = [n for n in G["nodes"] if n.get("name") == "modular_chainlink_fence_door_gate"][0]; tg = np.array(nd["translation"])
        B = Mesh(); hx = x0 + tg[0]
        for (mn, P, N, UV, I) in teil("modular_chainlink_fence_door_gate"):
            Q = P.copy(); Q[:, 1] = (Q[:, 1] + tg[1]) * ys
            Nn = N / np.array([1, ys, 1]); Nn /= np.linalg.norm(Nn, axis=1, keepdims=True)
            einfuegen(B, m[mn], Q, Nn, UV, I)
        B.cols.append(("box", (0.0, 0.93, 0.13 * ys, 1.95 * ys, -0.03, 0.03)))
        auf = 1 if lage == "vorn" else -1
        if zust == "zerstoert":                                                 # Tuer aus dem oberen Band gerissen, verkantet halb offen, in der Zelle
            oa = -auf * math.radians(rng.uniform(20, 30)); Rb = ry(oa) @ np.array([[math.cos(-0.06), -math.sin(-0.06), 0], [math.sin(-0.06), math.cos(-0.06), 0], [0, 0, 1]])
            for k, d in B.prims.items():
                Pq = np.asarray(d["P"]) @ Rb.T; Nq = np.asarray(d["N"]) @ Rb.T
                einfuegen(M, k, Pq, Nq, np.asarray(d["T"]), d["I"], t=(hx, 0.0, zl))
            M.einpassen((-w / 2, -0.02, -0.5), (w / 2, 3.0, 0.5), rand=0.003)
            return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[]))
        M.einpassen((-w / 2, -0.02, -0.5), (w / 2, 3.0, 0.5), rand=0.003)
        T = 1.2; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
        ang = [auf * -math.pi / 2 * (1 - math.cos(math.pi * k)) / 2 for k in ks]
        q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
        anims = [dict(name="open", node="blatt", path="rotation", times=[k * T for k in ks], values=q),
                 dict(name="close", node="blatt", path="rotation", times=[k * T for k in ks], values=q[::-1])]
        os.environ["LS_COLNAME"] = "-col"
        r = write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [hx, 0.0, zl]}, anims=anims,
                      extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, aufschlag="aussen" if auf > 0 else "innen"))
        os.environ["LS_COLNAME"] = "-colonly"
        return r
    M.einpassen((-w / 2, -0.02, -0.5), (w / 2, 3.0, 0.5), rand=0.003)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for h in _arg(3, list(HOEHEN)):
            for l in _arg(4, list(LAGEN)):
                for z in _arg(5, ZUSTAENDE):
                    r = baue(f, h, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
