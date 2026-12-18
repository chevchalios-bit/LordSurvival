"""BB2 p59 Schmiedeeisen-Tore aus dem CC0-Scan Poly Haven "large_iron_gate" (Master v19 Kap. 04d; Lord 17.12.: echte Scans statt Eigenbau).
Scan = zwei Fluegel (je 1,43 m, H 2,92 m, Ringfries oben, Spitzstaebe in der Mitte), Staebe im Raster p = 0,1525 m.
Breite je Form durch Einfuegen/Entfernen ganzer Stabfelder (Ringe bleiben rund), Rest per leichter Skalierung; Hoehe 0,949 (2,77 m).
Pfosten 0,10 m Vierkant mit Pyramidenkappe, Textur aus dem Scan-Rahmenholm (gleiche Farbe/Rost).
Formen: pforte_1x3 (Gehtor), einzel_2x3, doppel_3x3, doppel_4x3, doppel_5x3. Farben: schwarz (Scan), gruen (alter Parktor-Lack, Rost bleibt).
Lagen mitte/vorn/hinten (z 0 / +0,44 / -0,44). Zustaende heil (Scan = gebraucht), verwittert (mehr Rost), beschaedigt (Delle, verbogener
Stab, Fluegel leicht abgesackt), zerstoert (statisch: Fluegel aus dem oberen Band gerissen, abgesackt, verkantet einen Spalt offen,
Staebe herausgebrochen, Delle; bleibt in der Zelle).
Knoten: Wurzel <id> + "<id>-col", Fluegel "blatt"/"blatt-col" (+ "blatt2"), Clips open/close, Ruhelage zu.
IDs: ls_block_tor_eisen_<form>_<farbe>_<w>x3_<lage>[_zustand]
Aufruf: python3 tools/blockbau/p59_eisentor_scan.py <ausgabe> [formen] [farben] [lagen] [zustaende]"""
import os, sys, io, json, math, zlib
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
os.environ.setdefault("LS_COLNAME", "-colonly")
from glbbau import Mesh, Mat, write_glb
import phmat as PH

KIT = os.path.join(os.path.dirname(__file__), "..", "..", "quellen_cloud", "polyhaven_sperren_17-12", "large_iron_gate")
OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p59"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
FORMEN = {"pforte_1": 1, "einzel_2": 2, "doppel_3": 3, "doppel_4": 4, "doppel_5": 5}
FARBEN = ["schwarz", "gruen"]
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
PER = 0.1525          # Stabraster im Scan
PIN = 1.475           # Bandachse im Scan (Abstand Mitte -> Band)
SY = 0.949            # Hoehenfaktor (2,92 -> 2,77 m)
PB = 0.10             # Pfostenbreite
CUT = 0.60            # Feldgrenze (Fluegel-x, Mittelseite); kleine Teile werden nach ihrer Mitte zugeordnet

G = json.load(open(os.path.join(KIT, "large_iron_gate_2k.gltf"))); BIN = open(os.path.join(KIT, "large_iron_gate.bin"), "rb").read()


def _acc(i):
    a = G["accessors"][i]; bv = G["bufferViews"][a["bufferView"]]; n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    dt = {5126: np.float32, 5123: np.uint16, 5125: np.uint32}[a["componentType"]]
    arr = np.frombuffer(BIN, dt, a["count"] * n, bv.get("byteOffset", 0) + a.get("byteOffset", 0))
    return (arr.reshape(-1, n) if n > 1 else arr).astype(np.float64 if dt == np.float32 else np.int64)


def netz(name):
    nd = [n for n in G["nodes"] if n.get("name") == name][0]; p = G["meshes"][nd["mesh"]]["primitives"][0]
    return dict(P=_acc(p["attributes"]["POSITION"]), N=_acc(p["attributes"]["NORMAL"]), T=_acc(p["attributes"]["TEXCOORD_0"]), I=_acc(p["indices"]).reshape(-1, 3))


def kopie(n): return {k: v.copy() for k, v in n.items()}


def kompakt(n):
    u, inv = np.unique(n["I"].ravel(), return_inverse=True)
    return dict(P=n["P"][u], N=n["N"][u], T=n["T"][u], I=inv.reshape(-1, 3))


# ---------------------------------------------------------------- Breite umbauen (ganze Stabfelder einfuegen/entfernen)
def bauteile(n):
    """Zusammenhaengende Teile (Staebe, Ringe, Knoten, Holme) ueber verschweisste Positionen: Teil-Nr. je Dreieck."""
    key = np.round(n["P"] * 1e4).astype(np.int64); _, wid = np.unique(key, axis=0, return_inverse=True); wid = wid.ravel()
    par = np.arange(wid.max() + 1)
    def f(x):
        while par[x] != x: par[x] = par[par[x]]; x = par[x]
        return x
    for a, b, c in wid[n["I"]]:
        ra, rb, rc = f(a), f(b), f(c)
        par[rb] = ra; par[f(rc)] = ra
    return np.array([f(x) for x in wid[n["I"][:, 0]]])


def umbauen(n, k, sg):
    """Breite in ganzen Stabfeldern aendern. Kleine Teile (Stab, Ring, Knoten, Schnoerkel < 0,6 m breit) werden als Ganzes verschoben, kopiert
    (k > 0: Teile mit Mitte im Feld [CUT-PER, CUT] k-mal) oder entfernt (k < 0); lange Holme/Bogen werden punktweise gestreckt.
    sg = +1 rechter Fluegel (Band bei +x), -1 linker."""
    n = kopie(n)
    if k == 0: return n
    X = n["P"][:, 0] * sg; tri = n["I"]; tid = bauteile(n); d = k * PER
    teile = {}
    for t, i in enumerate(tid): teile.setdefault(i, []).append(t)
    Xs = X.copy(); keep = np.ones(len(tri), bool); neuP, neuN, neuT, neuI = [], [], [], []; o = len(X)
    for i, ts in teile.items():
        ts = np.array(ts); vs = np.unique(tri[ts]); x0, x1 = X[vs].min(), X[vs].max(); c = (x0 + x1) / 2
        if x1 - x0 > 0.6:                                                      # langer Holm/Bogen: punktweise (Schnoerkel bleiben starr)
            if k > 0: Xs[vs] = np.where(X[vs] > CUT, X[vs] + d, X[vs])
            else: Xs[vs] = np.where(X[vs] <= CUT, X[vs], np.where(X[vs] < CUT - d, CUT, X[vs] + d))
            continue
        if k < 0 and CUT < c <= CUT - d: keep[ts] = False; continue
        if c > CUT: Xs[vs] = X[vs] + d
        if k > 0 and CUT - PER < c <= CUT:
            for j in range(1, k + 1):
                m = -np.ones(len(X), np.int64); m[vs] = np.arange(len(vs)) + o; o += len(vs)
                Q = n["P"][vs].copy(); Q[:, 0] = (X[vs] + j * PER) * sg
                neuP.append(Q); neuN.append(n["N"][vs]); neuT.append(n["T"][vs]); neuI.append(m[tri[ts]])
    n["P"] = np.concatenate([np.c_[Xs * sg, n["P"][:, 1:]]] + neuP); n["N"] = np.concatenate([n["N"]] + neuN)
    n["T"] = np.concatenate([n["T"]] + neuT); n["I"] = np.concatenate([tri[keep]] + neuI)
    return kompakt(n)


def unterteilen(n, pruef, maxlen=0.13):
    """Dreiecke, fuer die pruef(Schwerpunkte) wahr ist, so lange an der laengsten Kante teilen, bis alle Kanten < maxlen (fuer Biegungen)."""
    P = list(map(tuple, n["P"])); N = list(map(tuple, n["N"])); T = list(map(tuple, n["T"])); cache = {}
    fertig = []; offen = [tuple(t) for t in n["I"]]
    sel = pruef(n["P"][n["I"]].mean(1)); offen_sel = [t for t, s in zip(offen, sel) if s]; fertig = [t for t, s in zip(offen, sel) if not s]
    def mid(a, b):
        key = (min(a, b), max(a, b))
        if key not in cache:
            P.append(tuple((np.array(P[a]) + P[b]) / 2)); nn = np.array(N[a]) + N[b]; N.append(tuple(nn / (np.linalg.norm(nn) + 1e-9)))
            T.append(tuple((np.array(T[a]) + T[b]) / 2)); cache[key] = len(P) - 1
        return cache[key]
    while offen_sel:
        t = offen_sel.pop(); a, b, c = t; pa, pb, pc = (np.array(P[i]) for i in t)
        ls = [np.linalg.norm(pa - pb), np.linalg.norm(pb - pc), np.linalg.norm(pc - pa)]; e = int(np.argmax(ls))
        if ls[e] < maxlen: fertig.append(t); continue
        if e == 0: m = mid(a, b); offen_sel += [(a, m, c), (m, b, c)]
        elif e == 1: m = mid(b, c); offen_sel += [(a, b, m), (a, m, c)]
        else: m = mid(c, a); offen_sel += [(a, b, m), (m, b, c)]
    return dict(P=np.array(P), N=np.array(N), T=np.array(T), I=np.array(fertig, np.int64))


# ---------------------------------------------------------------- Materialien
_MC = {}


def _jpg(a, q=88):
    b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(b, "JPEG", quality=q); return b.getvalue()


def _rausch(rng, cells, n):
    r = rng.random(cells).astype(np.float32)
    return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), np.float32) / 255


def mat(farbe, zust):
    key = (farbe, zust)
    if key in _MC: return _MC[key]
    T = os.path.join(KIT, "textures"); rng = np.random.default_rng(zlib.crc32(("%s_%s" % key).encode()))
    lade = lambda f, s=2048: np.asarray(Image.open(os.path.join(T, f)).convert("RGB").resize((s, s), Image.LANCZOS), np.float32)
    d, nn, a = lade("large_iron_gate_diff_2k.jpg"), lade("large_iron_gate_nor_gl_2k.jpg"), lade("large_iron_gate_arm_2k.jpg", 1024)
    rostig = np.clip(((d[..., 0] - d[..., 2]) / (d.mean(-1) + 8.0) - 0.18) * 3.0, 0, 1)            # Rostanteil im Scan (orange-braun)
    if farbe == "gruen":                                    # alter Parktor-Lack: Eisen-Schwarz -> Tannengruen, Rost bleibt sichtbar
        L = d.mean(-1, keepdims=True); lack = np.array([38.0, 62.0, 44.0]) * np.clip(L / 42.0, 0.55, 1.6) ** 0.8
        d = lack * (1 - rostig[..., None] * 0.85) + d * rostig[..., None] * 0.85
        a[..., 1] = np.clip(a[..., 1] * 0.82, 0, 255)       # Lack etwas glatter
    st = {"heil": 0.0, "verwittert": 0.9, "beschaedigt": 1.3, "zerstoert": 1.6}[zust]
    rp = os.path.join(PH.ROOT, "rusty_metal_02_diff_2k.jpg")
    if st > 0 and os.path.exists(rp):
        ro = np.asarray(Image.open(rp).convert("RGB").resize((2048, 2048)), np.float32) * np.array([0.6, 0.47, 0.4])   # dunkelbraun statt ocker (Pruefstelle: kein Orange-Rost)
        # BB1 1812b: Zustaende auf 10 m kaum zu unterscheiden -> Rost grossflaechiger, Grundton je Stufe brauner/matter
        m = np.clip((_rausch(rng, (14, 14), 2048) - (0.52 - 0.1 * st)) * 3.0, 0, 1) * (0.6 + 0.25 * st)
        m = np.maximum(m, np.clip(rostig * (0.6 + 0.4 * st), 0, 1))                           # vorhandener Rost breitet sich aus
        m = np.clip(m + 0.12 * st * _rausch(rng, (40, 40), 2048), 0, 1)                         # feine Rostpunkte ueberall
        film = np.array([64.0, 46.0, 34.0]); k = 0.16 * st                                       # brauner Oxidfilm ueber dem Lack
        d = (d * (1 - k) + film * k) * (1 - 0.08 * st)
        d = d * (1 - m[..., None]) + ro * m[..., None]
        a[..., 1] = np.clip(a[..., 1] + 30 * st, 0, 255); a[..., 2] = np.clip(a[..., 2] * (1 - 0.25 * min(st, 1.2)), 0, 255)
    M = Mat("ls_eisentor_%s_%s" % key, "x", custom=(_jpg(d), _jpg(nn, 92), _jpg(a)), metal=1.0, rough=1.0); M.noatlas = True
    _MC[key] = M
    return M


# ---------------------------------------------------------------- Bauteile
def einfuegen(M, mt, n, R=None, t=(0, 0, 0)):
    P, N = n["P"], n["N"]
    if R is not None: P = P @ R.T; N = N @ R.T
    P = P + np.asarray(t, float); d = M._p(mt); o = len(d["P"]); M._bid += 1
    d.setdefault("C", []).extend([M._bid] * len(P)); d.setdefault("S", []).extend([None] * len(P))
    d["P"].extend(map(tuple, P)); d["N"].extend(map(tuple, N)); d["T"].extend(map(tuple, n["T"])); d["I"].extend((n["I"].ravel() + o).tolist())


def skalieren(n, sx, sy, dx=0.0):
    n = kopie(n); s = np.array([sx, sy, sy]); n["P"] = n["P"] * s; n["P"][:, 0] += dx
    nn = n["N"] / s; n["N"] = nn / (np.linalg.norm(nn, axis=1, keepdims=True) + 1e-9); return n


def pfosten(M, mt, xc, zc, h):
    """Vierkantpfosten 0,10 m mit Kappe; Textur = Scan-Rahmenholm (u 0,114..0,162, v 0,40..0,99), laengs gestreckt."""
    u0, u1, v0, v1 = 0.114, 0.162, 0.40, 0.994; r = PB / 2
    P, T, Nn, I = [], [], [], []
    def quad(ps, nrm, uv):
        o = len(P); P.extend(ps); Nn.extend([nrm] * 4); T.extend(uv); I.extend([o, o + 1, o + 2, o, o + 2, o + 3])
    fl = [((1, 0, 0), [(r, 0, -r), (r, 0, r), (r, h, r), (r, h, -r)]), ((-1, 0, 0), [(-r, 0, r), (-r, 0, -r), (-r, h, -r), (-r, h, r)]),
          ((0, 0, 1), [(r, 0, r), (-r, 0, r), (-r, h, r), (r, h, r)]), ((0, 0, -1), [(-r, 0, -r), (r, 0, -r), (r, h, -r), (-r, h, -r)])]
    for i, (nrm, ps) in enumerate(fl):
        ua, ub = u0 + (u1 - u0) * (i % 2) * 0.5, u0 + (u1 - u0) * ((i % 2) * 0.5 + 0.5)
        vv = v0 + (v1 - v0) * min(1.0, h / 1.2)
        quad(ps, nrm, [(ua, v0), (ub, v0), (ub, vv), (ua, vv)])
    # Kragen + Pyramidenkappe
    rk, hk, hs = r + 0.012, 0.035, 0.09
    for (nrm, ps) in [((1, 0, 0), [(rk, h, -rk), (rk, h, rk), (rk, h + hk, rk), (rk, h + hk, -rk)]), ((-1, 0, 0), [(-rk, h, rk), (-rk, h, -rk), (-rk, h + hk, -rk), (-rk, h + hk, rk)]),
                      ((0, 0, 1), [(rk, h, rk), (-rk, h, rk), (-rk, h + hk, rk), (rk, h + hk, rk)]), ((0, 0, -1), [(-rk, h, -rk), (rk, h, -rk), (rk, h + hk, -rk), (-rk, h + hk, -rk)]),
                      ((0, -1, 0), [(-rk, h, -rk), (rk, h, -rk), (rk, h, rk), (-rk, h, rk)])]:
        quad(ps, nrm, [(u0, 0.5), (u1, 0.5), (u1, 0.53), (u0, 0.53)])
    top = (0, h + hk + hs, 0); ec = [(rk, -rk), (rk, rk), (-rk, rk), (-rk, -rk)]
    for i in range(4):
        (x0, z0), (x1, z1) = ec[i], ec[(i + 1) % 4]; nrm = np.cross(np.array([x1 - x0, 0, z1 - z0]), np.array([0 - x0, hs, 0 - z0])); nrm = tuple(nrm / np.linalg.norm(nrm))
        o = len(P); P.extend([(x0, h + hk, z0), (x1, h + hk, z1), top]); Nn.extend([nrm] * 3); T.extend([(u0, 0.6), (u1, 0.6), ((u0 + u1) / 2, 0.64)]); I.extend([o, o + 2, o + 1])
    n = dict(P=np.array(P, float), N=np.array(Nn, float), T=np.array(T, float), I=np.array(I, np.int64).reshape(-1, 3))
    # Wicklung pruefen (Normale nach aussen)
    tri = n["P"][n["I"]]; fn = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); ok = (fn * n["N"][n["I"][:, 0]]).sum(1) >= 0
    n["I"][~ok] = n["I"][~ok][:, ::-1]
    einfuegen(M, mt, n, t=(xc, 0, zc)); M.cols.append(("box", (xc - r, xc + r, 0.0, h + hk, zc - r, zc + r)))


RD, LD, BO, HI = netz("large_iron_gate_right_door"), netz("large_iron_gate_left_door"), netz("large_iron_gate_bolt"), netz("large_iron_gate")


def fluegel(sg, k, sx, mit_riegel):
    """Fluegel in Bandkoordinaten (Bandachse bei x = 0, Fluegel zur Mitte hin in -sg-Richtung)."""
    src = RD if sg > 0 else LD
    n = umbauen(src, k, sg); pin = PIN + k * PER
    if mit_riegel: n = verbinden(n, umbauen(BO, 0, sg))
    hb = HI; hv = hb["I"]; sel = np.all(hb["P"][hv][:, :, 0] * sg > 0, axis=1)                            # Bandlasche dieser Seite
    h = dict(P=hb["P"].copy(), N=hb["N"], T=hb["T"], I=hv[sel]); h["P"][:, 0] += sg * k * PER; h = kompakt(h)
    n = skalieren(n, sx, SY, dx=-sg * pin * sx); h = skalieren(h, sx, SY, dx=-sg * pin * sx)
    return n, h


def verbinden(a, b):
    return dict(P=np.concatenate([a["P"], b["P"]]), N=np.concatenate([a["N"], b["N"]]), T=np.concatenate([a["T"], b["T"]]), I=np.concatenate([a["I"], b["I"] + len(a["P"])]))


def delle(n, rng, cx, cy, A, sx, sy=0.35):
    n = unterteilen(n, lambda c: ((c[:, 0] - cx) / (2.0 * sx)) ** 2 + ((c[:, 1] - cy) / (2.0 * sy)) ** 2 < 1)
    w = np.exp(-((n["P"][:, 0] - cx) ** 2 / (2 * sx ** 2) + (n["P"][:, 1] - cy) ** 2 / (2 * sy ** 2)))
    n["P"][:, 2] += A * w; return n


def staebe_raus(n, xs, y0=0.25, y1=1.78):
    tri = n["P"][n["I"]]; weg = np.zeros(len(tri), bool)
    for x in xs: weg |= np.all((np.abs(tri[:, :, 0] - x) < 0.028) & (tri[:, :, 1] > y0) & (tri[:, :, 1] < y1), axis=1)
    n = dict(n); n["I"] = n["I"][~weg]; return kompakt(n)


def stabmitten(n, sg):
    """x-Mitten der Staebe im fertigen Fluegel (Bandkoordinaten) bei y ~1,2."""
    tri = n["P"][n["I"]]; lo, hi = tri.min(1), tri.max(1); s = (lo[:, 1] < 1.2) & (hi[:, 1] > 1.2) & (hi[:, 0] - lo[:, 0] < 0.05)
    xs = np.sort((lo[s, 0] + hi[s, 0]) / 2); cl = []
    for x in xs:
        if cl and x - cl[-1][-1] < 0.012: cl[-1].append(x)
        else: cl.append([x])
    m = [float(np.mean(c)) for c in cl]; return m[2:-2] if len(m) > 5 else m


# ---------------------------------------------------------------- Bloecke
def baue(form, farbe, lage, zust, out):
    w = FORMEN[form]; art = form.split("_")[0]; zl = LAGEN[lage]
    nm = "ls_block_tor_eisen_%s_%s_%dx3_%s%s" % (art, farbe, w, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(nm.encode())); mt = mat(farbe, zust); M = Mesh()
    zp = max(-0.5 + PB / 2, min(0.5 - PB / 2, zl))
    pfosten(M, mt, -w / 2 + PB / 2, zp, 2.82); pfosten(M, mt, w / 2 - PB / 2, zp, 2.82)
    if art == "doppel":
        side = w / 2 - PB; k = int(round((side / SY - PIN) / PER)); sx = side / (PIN + k * PER)
        fl = [("blatt", +1, side, True), ("blatt2", -1, -side, False)]
    else:
        side = w - 2 * PB - 0.015; k = int(round((side / SY - PIN) / PER)); sx = side / (PIN + k * PER)
        fl = [("blatt", +1, w / 2 - PB, True)]
    auf = 1 if lage == "vorn" else -1
    extras = dict(block_masse=[w, 3, 1], lage=lage, zustand=zust, variante="eisen_%s" % farbe, form=art, familie="tor_eisen",
                  oeffnung_licht=[round(w - 2 * PB, 3), round(2.92 * SY, 3)], aufschlag="aussen" if auf > 0 else "innen",
                  textur_quelle="cc0:large_iron_gate (Poly Haven Scan)", quellen=["Poly Haven CC0: large_iron_gate, rusty_metal_02"],
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0)
    teile = []
    for (kn, sg, xb, riegel) in fl:
        n, h = fluegel(sg, k, sx, riegel)
        einfuegen(M, mt, h, t=(xb, 0, zp))                                     # Bandlaschen fest am Pfosten
        if zust in ("beschaedigt", "zerstoert"):
            L = abs(n["P"][:, 0]).max(); A = (0.09 if zust == "beschaedigt" else 0.12) * float(rng.choice([-1, 1]))
            if kn == "blatt" or zust == "zerstoert":
                n = delle(n, rng, -sg * rng.uniform(0.3, 0.7) * L, rng.uniform(0.7, 1.4), A, 0.22)
            xs = stabmitten(n, sg)
            if xs:
                xb_ = xs[int(rng.integers(len(xs)))]                             # ein Stab verbogen
                n = unterteilen(n, lambda c: (np.abs(c[:, 0] - xb_) < 0.03) & (c[:, 1] > 0.2) & (c[:, 1] < 2.0))
                s = np.abs(n["P"][:, 0] - xb_) < 0.03; yy = np.clip((n["P"][:, 1] - 0.22) / 1.7, 0, 1)
                n["P"][s, 0] += 0.022 * np.sin(np.pi * yy[s]) * float(rng.choice([-1, 1])); n["P"][s, 2] += (0.08 if zust == "beschaedigt" else 0.12) * np.sin(np.pi * yy[s])
            if zust == "zerstoert" and len(xs) > 3:                             # BB1 1812d (Note 5, 10 m wie beschaedigt): mehr Luecken, auch im Standfluegel
                k_ = 4 if kn == "blatt" else 2; i0 = int(rng.integers(1, max(2, len(xs) - k_))); n = staebe_raus(n, xs[i0:i0 + k_])
        B = Mesh(); einfuegen(B, mt, n)
        lo, hi = n["P"].min(0), n["P"].max(0)
        B.cols.append(("box", (lo[0], hi[0], 0.02, 2.75, -0.03, 0.03)))
        teile.append((kn, B, xb, sg))
    if zust == "zerstoert":                    # Fluegel "blatt" aus dem oberen Band gerissen, abgesackt, einen Spalt offen verkantet
        R = M
        for (kn, B, xb, sg) in teile:
            mk = ({}, 0)
            if kn == "blatt":
                raum = 0.47 + abs(zp); Lf = side
                oa = -auf * sg * min(math.radians(rng.uniform(9, 15)), math.asin(min(0.95, (raum - 0.06) / Lf)))
                sack = math.radians(rng.uniform(5.5, 7.0)) * sg                   # deutlich abgesackt (Ecke schleift am Boden), auf 10 m lesbar
            else: oa, sack = -auf * sg * math.radians(3.0), math.radians(1.6) * sg   # Standfluegel verzogen

            Ry = np.array([[math.cos(oa), 0, math.sin(oa)], [0, 1, 0], [-math.sin(oa), 0, math.cos(oa)]])
            Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])
            B.xform(mk, Ry @ Rz, (xb, 0.0, zp))
            P_ = np.array([p for d in B.prims.values() for p in d["P"]])
            B.xform(mk, None, (min(0.0, w / 2 - PB - 0.005 - P_[:, 0].max()) + max(0.0, -w / 2 + PB + 0.005 - P_[:, 0].min()), max(0.0, -P_[:, 1].min()),
                               min(0.0, 0.495 - P_[:, 2].max()) + max(0.0, -0.495 - P_[:, 2].min())))
            for kk, d in B.prims.items():
                if kk in R.prims:
                    o = len(R.prims[kk]["P"])
                    for key in ("P", "N", "T", "C", "S"): R.prims[kk].setdefault(key, []).extend(d.get(key, []))
                    R.prims[kk]["I"].extend([i + o for i in d["I"]])
                else: R.prims[kk] = d
            R.cols.extend(B.cols)
        R.einpassen((-w / 2, -0.02, -0.5), (w / 2, 3.0, 0.5), rand=0.003)
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="Fluegel aus dem oberen Band gerissen, abgesackt und verkantet, Staebe herausgebrochen, Delle"))
    M.einpassen((-w / 2, -0.02, -0.5), (w / 2, 3.0, 0.5), rand=0.003)
    T = 2.2; ks = [0.0, 0.25, 0.5, 0.75, 1.0]; kan_o, kan_c, parts, pt = [], [], {}, {}
    for (kn, B, xb, sg) in teile:
        ang = [auf * sg * -math.radians(92) * (1 - math.cos(math.pi * kk)) / 2 for kk in ks]
        q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
        kan_o.append(dict(node=kn, path="rotation", values=q)); kan_c.append(dict(node=kn, path="rotation", values=q[::-1]))
        parts[kn] = B; pt[kn] = [xb, 0.0, zp]
    anims = [dict(name="open", kanaele=kan_o, times=[kk * T for kk in ks]), dict(name="close", kanaele=kan_c, times=[kk * T for kk in ks])]
    os.environ["LS_COLNAME"] = "-col"
    r = write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=parts, part_t=pt, anims=anims,
                  extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))
    os.environ["LS_COLNAME"] = "-colonly"
    return r


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for fa in _arg(3, FARBEN):
            for l in _arg(4, list(LAGEN)):
                for z in _arg(5, ZUSTAENDE):
                    r = baue(f, fa, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
