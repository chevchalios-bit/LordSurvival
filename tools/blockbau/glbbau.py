"""Block-Bauer-Bibliothek (reines Python + numpy + PIL, ohne Blender): Geometrie -> GLB mit eingebetteten PBR-Texturen und -col-Kollision.
Regeln (Master v19 S19/S21/S23): 1 Einheit = 1 m, Ursprung unten Mitte (y=0), Front/aussen = +Z, Wand bei z=0, keine Emission, IDs ls_block_*.
Texturen: PBR-Sets aus _neue_bloecke (CC0-Quellen), 1K, Albedo/Normal als JPEG, ORM als JPEG (R=AO, G=Rauheit, B=Metall)."""
import json, struct, io, os, math
import numpy as np
from PIL import Image

TEX_QUELLEN = [r"I:\LordSurvival\_neue_bloecke\welle14_fassade_vordach_markise\texturen", r"I:\LordSurvival\_neue_bloecke\gebaeude_texturen_pbr"]
TEX_CACHE = r"I:\LordSurvival\_neue_bloecke\welle15_p1_vordach_stuetzen\texturen_1k"
_img_cache = {}

def _find_set(name):
    for q in TEX_QUELLEN:
        d = os.path.join(q, name)
        if os.path.isdir(d): return d
    raise FileNotFoundError(name)

def _jpeg(im, q=88):
    b = io.BytesIO(); im.convert("RGB").save(b, "JPEG", quality=q, optimize=True); return b.getvalue()

def material_set(setname, tint=None, size=1024, tag=""):
    """Gibt (albedo_jpg, normal_jpg, orm_jpg) als Bytes zurueck; tint = (r,g,b) Multiplikator fuer Farbvarianten."""
    key = (setname, tint, size, tag)
    if key in _img_cache: return _img_cache[key]
    d = _find_set(setname)
    def ld(k):
        p = os.path.join(d, f"{setname}_{k}.png")
        return Image.open(p).convert("RGB").resize((size, size), Image.LANCZOS)
    a = ld("albedo")
    if tint:
        arr = np.asarray(a, np.float32) / 255.0
        lum = arr.mean(axis=2, keepdims=True)
        t = np.array(tint, np.float32)
        arr = np.clip(arr * 0.35 + (lum * t) * 0.65 + (arr * t) * 0.0, 0, 1) if tag == "farbe" else np.clip(arr * t, 0, 1)
        a = Image.fromarray((arr * 255).astype(np.uint8))
    n = ld("normal")
    ao = np.asarray(ld("ao").convert("L")); ro = np.asarray(ld("roughness").convert("L")); me = np.asarray(ld("metallic").convert("L"))
    orm = Image.fromarray(np.dstack([ao, ro, me]))
    r = (_jpeg(a), _jpeg(n, 92), _jpeg(orm, 90))
    _img_cache[key] = r
    return r

class Mat:
    def __init__(self, name, setname, tint=None, tag="", metal=1.0, rough=1.0, alpha=None, uv=1.0, double=False, custom=None):
        self.fit = False; self.custom = custom   # (albedo_jpg, normal_jpg, orm_jpg) fuer selbst erzeugte Texturen (Schilder)
        self.name, self.setname, self.tint, self.tag, self.metal, self.rough, self.alpha, self.uv, self.double = name, setname, tint, tag, metal, rough, alpha, uv, double

class Mesh:
    def __init__(self): self.prims = {}; self.cols = []; self._bid = 0; self._inbox = False; self._stone = None   # prims: Mat -> dict; _stone = (k, Lage) des Steins, der gerade gebaut wird (Shader waehlt den Stein nach Weltposition)
    def _p(self, mat):
        return self.prims.setdefault(mat, dict(P=[], N=[], T=[], I=[], C=[], S=[]))
    def tri(self, mat, a, b, c, hint=None, uvs=None):
        a, b, c = map(np.asarray, (a, b, c)); n = np.cross(b - a, c - a); l = np.linalg.norm(n)
        if l < 1e-12: return
        n = n / l
        if hint is not None and np.dot(n, hint) < 0: b, c = c, b; n = -n; uvs = None if uvs is None else [uvs[0], uvs[2], uvs[1]]
        self._add(mat, [a, b, c], [n] * 3, uvs or [self._uv(mat, p, n) for p in (a, b, c)])
    def _uv(self, mat, p, n):
        if getattr(mat, "fit", False) and getattr(self, "_fit", None) is not None:
            lo, hi = self._fit; ax = int(np.argmax(np.abs(n)))
            u_ax, v_ax = [(2, 1), (0, 1), (0, 1)][ax]
            u = (p[u_ax] - lo[u_ax]) / max(hi[u_ax] - lo[u_ax], 1e-6); v = 1 - (p[v_ax] - lo[v_ax]) / max(hi[v_ax] - lo[v_ax], 1e-6)
            if (ax == 0 and n[0] > 0) or (ax == 2 and n[2] < 0): u = 1 - u
            return (float(u), float(v))
        ax = int(np.argmax(np.abs(n))); u, v = [(p[2], p[1]), (p[0], p[2]), (p[0], p[1])][ax]      # x-Flaechen: u entlang Tiefe, v Hoehe -> Lagen waagerecht (Bild-QS 15.12.)
        if getattr(mat, "brick", False) and getattr(self, "_inbox", False) and getattr(self, "_fit", None) is not None:      # Einzelziegel: UV 0..1 ueber den eigenen Stein (Laenge 0,24, Hoehe 0,0733), Teilstuecke zeigen den passenden Ausschnitt
            lo = self._fit[0]; hz = (2, 0, 0)[ax] if ax != 1 else 0     # horizontale Achse der Flaeche
            u0 = getattr(self, "_u0", 0.0) if ax != 0 else 0.0       # Grenzstein: Teilstueck zeigt den passenden Ausschnitt des ganzen Steins
            if ax == 1: return (float(p[0] - lo[0]) / 0.24 + u0, float(p[2] - lo[2]) / 0.0733)
            return (float(p[hz] - lo[hz]) / 0.24 + u0, float(1.0 - (p[1] - lo[1]) / 0.0733))
        return (float(u) * mat.uv * getattr(mat, "uxs", 1.0), float(-v) * (getattr(mat, "uvv", None) or mat.uv))
    def _add(self, mat, ps, ns, uvs):
        d = self._p(mat); i = len(d["P"])
        if not self._inbox: self._bid += 1
        d.setdefault("C", []).extend([self._bid] * len(ps)); d.setdefault("S", []).extend([self._stone] * len(ps))
        d["P"].extend([tuple(map(float, p)) for p in ps]); d["N"].extend([tuple(map(float, n)) for n in ns]); d["T"].extend(uvs)
        for k in range(1, len(ps) - 1): d["I"].extend([i, i + k, i + k + 1])
    def gitter(self, mat, P, UV, hint=None):
        """Flaechenraster mit geteilten Eckpunkten (P: [nv][nu][3], UV: [nv][nu][2]) und glatten Normalen (Block-Bauer 2, 16.12.):
        ein Viertel der Punkte gegenueber Einzelvierecken, weiche Lamellen-/Sickenprofile. hint: Normalen zeigen in diese Richtung."""
        P = np.asarray(P, float); UV = np.asarray(UV, float); nv, nu = P.shape[:2]
        du = np.gradient(P, axis=1); dv = np.gradient(P, axis=0)
        N = np.cross(du, dv); l = np.linalg.norm(N, axis=2, keepdims=True); N = N / np.maximum(l, 1e-12)
        flip = hint is not None and float(np.sum(N[..., 0] * hint[0] + N[..., 1] * hint[1] + N[..., 2] * hint[2])) < 0
        if flip: N = -N
        d = self._p(mat); i0 = len(d["P"]); self._bid += 1
        d["P"].extend([tuple(map(float, p)) for p in P.reshape(-1, 3)]); d["N"].extend([tuple(map(float, n)) for n in N.reshape(-1, 3)])
        d["T"].extend([tuple(map(float, t)) for t in UV.reshape(-1, 2)]); d["C"].extend([self._bid] * (nu * nv)); d["S"].extend([self._stone] * (nu * nv))
        for j in range(nv - 1):
            for i in range(nu - 1):
                a, b, c, e = i0 + j * nu + i, i0 + j * nu + i + 1, i0 + (j + 1) * nu + i + 1, i0 + (j + 1) * nu + i
                d["I"].extend([a, c, b, a, e, c] if flip else [a, b, c, a, c, e])
    def poly(self, mat, pts, hint=None):
        pts = [np.asarray(p, float) for p in pts]
        for k in range(1, len(pts) - 1): self.tri(mat, pts[0], pts[k], pts[k + 1], hint)
    def quad(self, mat, a, b, c, d, hint=None):
        a, b, c, d = map(np.asarray, (a, b, c, d)); n = np.cross(b - a, c - a); l = np.linalg.norm(n)
        if l < 1e-12: n = np.cross(c - a, d - a); l = np.linalg.norm(n)
        if l < 1e-12: return
        n = n / l
        if hint is not None and np.dot(n, hint) < 0: a, b, c, d = d, c, b, a; n = -n
        self._add(mat, [a, b, c, d], [n] * 4, [self._uv(mat, p, n) for p in (a, b, c, d)])
    def box(self, *a, **k):
        self._bid += 1; self._inbox = True
        try: return self._box(*a, **k)
        finally: self._inbox = False
    def _box(self, mat, x0, x1, y0, y1, z0, z1, ch=0.006, col=True):
        """Quader mit Fase ch (m)."""
        lo = np.array([x0, y0, z0], float); hi = np.array([x1, y1, z1], float); bnd = [lo, hi]; self._fit = (lo, hi)
        c = min(ch, (hi - lo).min() / 2.5)
        if c < 0.0025: c = 0.0          # Fase unter 2,5 mm ist ab 1 m nicht zu sehen: schlichter Quader (12 statt 44 Dreiecke, Budget 2 GB)
        def face_pts(a, s):   # inset-Rechteck der Flaeche (Achse a, Seite s)
            o = [k for k in range(3) if k != a]; pts = []
            for (iu, iv) in ((0, 0), (1, 0), (1, 1), (0, 1)):
                p = np.zeros(3); p[a] = bnd[s][a]
                p[o[0]] = bnd[iu][o[0]] + (c if iu == 0 else -c); p[o[1]] = bnd[iv][o[1]] + (c if iv == 0 else -c); pts.append(p)
            return pts
        for a in range(3):
            for s in (0, 1):
                h = np.zeros(3); h[a] = 1 if s else -1
                self.quad(mat, *face_pts(a, s), hint=h) if c > 0 else None
        if c <= 0:
            for a in range(3):
                for s in (0, 1):
                    o = [k for k in range(3) if k != a]; pts = []
                    for (iu, iv) in ((0, 0), (1, 0), (1, 1), (0, 1)):
                        p = np.zeros(3); p[a] = bnd[s][a]; p[o[0]] = bnd[iu][o[0]]; p[o[1]] = bnd[iv][o[1]]; pts.append(p)
                    h = np.zeros(3); h[a] = 1 if s else -1; self.quad(mat, *pts, hint=h)
        else:
            sg = lambda s: 1 if s else -1
            for a in range(3):
                for b in range(a + 1, 3):
                    cc = 3 - a - b
                    for sa in (0, 1):
                        for sb in (0, 1):
                            ends = []
                            for e in (0, 1):
                                pa = np.zeros(3); pa[a] = bnd[sa][a]; pa[b] = bnd[sb][b] - sg(sb) * c; pa[cc] = bnd[e][cc] + (c if e == 0 else -c)
                                pb = np.zeros(3); pb[b] = bnd[sb][b]; pb[a] = bnd[sa][a] - sg(sa) * c; pb[cc] = pa[cc]
                                ends.append((pa, pb))
                            h = np.zeros(3); h[a] = sg(sa); h[b] = sg(sb)
                            self.quad(mat, ends[0][0], ends[1][0], ends[1][1], ends[0][1], hint=h)
            for sa in (0, 1):
                for sb in (0, 1):
                    for sc in (0, 1):
                        pts = []
                        for k in range(3):
                            p = np.zeros(3)
                            for m in range(3):
                                s_m = (sa, sb, sc)[m]
                                p[m] = bnd[s_m][m] if m == k else bnd[s_m][m] - sg(s_m) * c
                            pts.append(p)
                        self.tri(mat, *pts, hint=np.array([sg(sa), sg(sb), sg(sc)], float))
        if col: self.cols.append(("box", (x0, x1, y0, y1, z0, z1)))
    def prism_y(self, mat, pts_xz, y0, y1, ch=0.0, col=True):
        """Extrusion eines konvexen Polygons in der XZ-Ebene (z. B. Winkel, Schrägen) von y0 bis y1."""
        pts = [np.array([x, 0, z]) for x, z in pts_xz]
        top = [p + np.array([0, y1, 0]) for p in pts]; bot = [p + np.array([0, y0, 0]) for p in pts]
        self.poly(mat, top, hint=np.array([0, 1, 0.])); self.poly(mat, bot, hint=np.array([0, -1, 0.]))
        n = len(pts); cen = sum(pts) / n
        for i in range(n):
            j = (i + 1) % n; mid = (pts[i] + pts[j]) / 2 - cen
            self.quad(mat, bot[i], bot[j], top[j], top[i], hint=np.array([mid[0], 0, mid[2]]))
        if col:
            xs = [p[0] for p in pts]; zs = [p[2] for p in pts]; self.cols.append(("box", (min(xs), max(xs), y0, y1, min(zs), max(zs))))
    def tube(self, mat, p0, p1, r, segs=12, caps=True, col=True, r1=None):
        p0 = np.asarray(p0, float); p1 = np.asarray(p1, float); d = p1 - p0; L = np.linalg.norm(d); d = d / L
        t = np.array([0, 1, 0.]) if abs(d[1]) < 0.9 else np.array([1, 0, 0.]); u = np.cross(d, t); u /= np.linalg.norm(u); v = np.cross(d, u)
        r1 = r if r1 is None else r1
        ring0 = [p0 + r * (math.cos(2 * math.pi * k / segs) * u + math.sin(2 * math.pi * k / segs) * v) for k in range(segs + 1)]
        ring1 = [p1 + r1 * (math.cos(2 * math.pi * k / segs) * u + math.sin(2 * math.pi * k / segs) * v) for k in range(segs + 1)]
        # Mantel mit geteilten Ringpunkten (Budget 2 GB, BB2 16.12.: halbe Punktzahl gegenueber Einzelvierecken, gleiche Normalen/UVs)
        dd_ = self._p(mat); i0 = len(dd_["P"])
        if not self._inbox: self._bid += 1
        ns = [(ring0[k] - p0) / r for k in range(segs + 1)]
        for ring, vv in ((ring0, 0.0), (ring1, L * mat.uv)):
            dd_["P"].extend([tuple(map(float, q)) for q in ring]); dd_["N"].extend([tuple(map(float, n)) for n in ns])
            dd_["T"].extend([(k / segs * 2 * math.pi * r * mat.uv, vv) for k in range(segs + 1)])
        dd_.setdefault("C", []).extend([self._bid] * (2 * segs + 2)); dd_.setdefault("S", []).extend([self._stone] * (2 * segs + 2))
        a0, a1 = i0, i0 + segs + 1
        for k in range(segs):
            dd_["I"].extend([a0 + k, a0 + k + 1, a1 + k + 1, a0 + k, a1 + k + 1, a1 + k])
        if caps:
            for pc, ring, dd in ((p0, ring0, -d), (p1, ring1, d)):
                j0 = len(dd_["P"]); pts = [pc] + ring[:segs]
                dd_["P"].extend([tuple(map(float, q)) for q in pts]); dd_["N"].extend([tuple(map(float, dd))] * (segs + 1))
                dd_["T"].extend([(float(np.dot(q, u)) * mat.uv, float(np.dot(q, v)) * mat.uv) for q in pts])
                dd_["C"].extend([self._bid] * (segs + 1)); dd_["S"].extend([self._stone] * (segs + 1))
                for k in range(segs):
                    a, b = j0 + 1 + k, j0 + 1 + (k + 1) % segs
                    n_ = np.cross(np.asarray(pts[1 + k]) - pc, np.asarray(pts[1 + (k + 1) % segs]) - pc)
                    dd_["I"].extend([j0, a, b] if np.dot(n_, dd) >= 0 else [j0, b, a])
        if col:
            pad = r * np.sqrt(np.clip(1 - d * d, 0, 1)); lo = np.minimum(p0, p1) - pad; hi = np.maximum(p0, p1) + pad; self.cols.append(("box", (lo[0], hi[0], lo[1], hi[1], lo[2], hi[2])))
    def mark(self):
        return ({m: len(d["P"]) for m, d in self.prims.items()}, len(self.cols))
    def einpassen(self, lo, hi, rand=0.01):
        """Haelt das Netz in der Zelle (Vorabpruefung: Ueberstand <= 0,02 m): je Achse wird nur die Seite, die ueber lo/hi hinausragt,
        zur Zellmitte hin gestaucht (affin, Mitte bleibt). Fuer schiefe/verbogene Zustaende (zerstoert), deren Neigung sonst aus der Zelle ragt.
        Kollisionsquader werden auf die Zelle geklemmt. Normalen werden mit der inversen Transponierten nachgefuehrt."""
        lo = np.asarray(lo, float) + rand; hi = np.asarray(hi, float) - rand; c = (lo + hi) / 2
        alle = [d for d in self.prims.values() if d["P"]]
        if not alle: return
        P = np.concatenate([np.asarray(d["P"], float) for d in alle]); mn, mx = P.min(0), P.max(0)
        kn = np.where(mn < lo, (c - lo) / np.maximum(c - mn, 1e-9), 1.0); kp = np.where(mx > hi, (hi - c) / np.maximum(mx - c, 1e-9), 1.0)
        if np.all(kn == 1) and np.all(kp == 1): return
        for d in alle:
            Q = np.asarray(d["P"], float); k = np.where(Q < c, kn, kp); d["P"] = [tuple(x) for x in c + (Q - c) * k]
            N = np.asarray(d["N"], float) / k; N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9); d["N"] = [tuple(x) for x in N]
        self.cols = [(t, (max(b[0], lo[0]), min(b[1], hi[0]), max(b[2], lo[1]), min(b[3], hi[1]), max(b[4], lo[2]), min(b[5], hi[2])))
                     if t == "box" else (t, b) for (t, b) in self.cols]
    def xform(self, mk, R=None, t=(0, 0, 0)):
        """Wendet Rotation R (3x3) und Verschiebung t auf alles an, was nach mark() entstand (inkl. Kollisionsquader als Huellquader)."""
        R = np.eye(3) if R is None else np.asarray(R, float); t = np.asarray(t, float)
        for m, d in self.prims.items():
            i0 = mk[0].get(m, 0)
            if i0 >= len(d["P"]): continue
            P = np.array(d["P"][i0:]); N = np.array(d["N"][i0:])
            d["P"][i0:] = [tuple(x) for x in (P @ R.T + t)]; d["N"][i0:] = [tuple(x) for x in (N @ R.T)]
        for k in range(mk[1], len(self.cols)):
            _, (x0, x1, y0, y1, z0, z1) = self.cols[k]
            cs = np.array([(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]) @ R.T + t
            lo, hi = cs.min(0), cs.max(0); self.cols[k] = ("box", (lo[0], hi[0], lo[1], hi[1], lo[2], hi[2]))
    def auf_boden(self):
        """Verschiebt alles so, dass die tiefste Stelle bei y = 0 liegt (Ursprung unten)."""
        ys = [p[1] for d in self.prims.values() for p in d["P"]]
        if not ys: return
        dy = -min(ys); mk = ({m: 0 for m in self.prims}, 0)
        self.xform(mk, None, (0, dy, 0))
    def sheet(self, mat, x0, x1, yz0, yz1, pitch=0.076, amp=0.0095, nx_per=8, nl=3, thick=0.0012, dmg=None):
        """Wellblech-Tafel: Sinus-Sicken quer zur Laenge; yz0/yz1 = (y,z)-Punkte der Kante an Wand und vorne. dmg(x,t)->(dy,dz) Verformung."""
        nxs = max(2, int(round((x1 - x0) / pitch * nx_per)))
        xs = np.linspace(x0, x1, nxs + 1); ts = np.linspace(0, 1, nl + 1)
        a = np.array(yz0, float); b = np.array(yz1, float); d = b - a; L = np.linalg.norm(d); d /= L
        up = np.array([d[1], -d[0]])   # senkrecht zur Neigung, y-Anteil positiv
        if up[0] < 0: up = -up
        def vert(x, t, off):
            h = amp * math.sin(2 * math.pi * x / pitch)
            base = a + d * (t * L) + up * (h + off)
            dy = dz = 0.0
            if dmg: dy, dz = dmg(x, t)
            return np.array([x, base[0] + dy, base[1] + dz])
        def norm_at(x, t, sgn):
            dh = amp * 2 * math.pi / pitch * math.cos(2 * math.pi * x / pitch)
            tx = np.array([1, dh * up[0], dh * up[1]]); tl = np.array([0, d[0], d[1]]); n = np.cross(tx, tl)
            n /= np.linalg.norm(n)
            if n[1] < 0: n = -n
            return n * sgn
        for off, sgn in ((0.0, 1), (-thick, -1)):
            for i in range(nxs):
                for j in range(nl):
                    ps = [vert(xs[i], ts[j], off), vert(xs[i + 1], ts[j], off), vert(xs[i + 1], ts[j + 1], off), vert(xs[i], ts[j + 1], off)]
                    ns = [norm_at(xs[i], ts[j], sgn), norm_at(xs[i + 1], ts[j], sgn), norm_at(xs[i + 1], ts[j + 1], sgn), norm_at(xs[i], ts[j + 1], sgn)]
                    uvs = [(xs[i] * mat.uv, ts[j] * L * mat.uv), (xs[i + 1] * mat.uv, ts[j] * L * mat.uv), (xs[i + 1] * mat.uv, ts[j + 1] * L * mat.uv), (xs[i] * mat.uv, ts[j + 1] * L * mat.uv)]
                    gn = np.cross(ps[1] - ps[0], ps[2] - ps[0])
                    if np.dot(gn, ns[0]) < 0: ps, ns, uvs = ps[::-1], ns[::-1], uvs[::-1]
                    self._add(mat, ps, ns, uvs)
        ylo = min(a[0], b[0]) - amp - thick; yhi = max(a[0], b[0]) + amp; zlo = min(a[1], b[1]); zhi = max(a[1], b[1])
        self.cols.append(("box", (x0, x1, ylo, yhi, zlo, zhi)))

def _pad(b, f=b"\0"):
    while len(b) % 4: b += f
    return b


# ---------------------------------------------------------------- Texturatlas (Leistung: je Block <= 7 Surfaces, Koordinator 16.12.)
# modus None = alte Einzelmaterialien; "sammeln" = nur Materialien erfassen; "nutzen" = je Zustand EIN Atlas, alle Seiten-Slots teilen ihn.
ATLAS = {"modus": None, "reg": {}, "fertig": {}, "var": False}      # var: Kachelzellen je Variante (_v2.._v4) verschoben/gespiegelt, damit gleiche Blöcke nebeneinander nicht kopiert wirken
_SP, _TP = 4, 8      # Polster (Pixel) um Steinzellen / Kachelzellen gegen Mip-Bluten
def _akey(name): return "verw" if name.endswith(("_verwittert", "_beschaedigt", "_zerstoert", "_ausgerissen")) else "heil"

def _fenster(n, rand=0.06, breite=0.14):
    """Gewichtsfenster: 0 am Kachelrand (Breite 'rand'), weicher Anstieg ueber 'breite', Plateau 1 in der Mitte."""
    t = np.minimum(np.arange(n) + 0.5, n - np.arange(n) - 0.5) / n
    s = np.clip((t - rand) / breite, 0, 1); s = s * s * (3 - 2 * s)
    return np.minimum.outer(s, s)


def _ton(a, seed):
    """Beton: periodische (kachelbare) Tonmodulation des Albedos: weiche Wolken +-9 % und senkrechte Wasser-/Laufspuren +-4 %, damit grosse Flaechen nicht gleichfoermig/wiederholt wirken."""
    r = np.random.default_rng(1000 + seed); n = 256; y, x = np.mgrid[0:n, 0:n] / n * 2 * np.pi
    f = np.zeros((n, n))
    for _ in range(6): f += np.sin(int(r.integers(1, 4)) * x + int(r.integers(-3, 4)) * y + r.random() * 6.28) * r.random()
    f /= max(np.abs(f).max(), 1e-6); s = np.zeros(n)
    xs = np.arange(n) / n * 2 * np.pi
    for k in range(4, 14): s += np.sin(k * xs + r.random() * 6.28) * r.random() / k
    s /= max(np.abs(s).max(), 1e-6); streak = s[None, :] * (0.5 + 0.5 * np.sin(y * 1 + r.random() * 6.28))
    g = 1.0 + 0.09 * f + 0.04 * streak
    return np.clip(a.astype(np.float32) * g[..., None], 0, 255).astype(np.uint8)


def _atlas_bauen(key):
    if key in ATLAS["fertig"]: return ATLAS["fertig"][key]
    mats = sorted(ATLAS["reg"][key].values(), key=lambda m: (not getattr(m, "brick", False), getattr(m, "grp", "normal") == "dunkel", m.name))
    W = 2048; st = [m for m in mats if getattr(m, "brick", False)]; tl = [m for m in mats if not getattr(m, "brick", False)]
    cs = (256 + 2 * _SP, 80 + 2 * _SP); ct = (256 + 2 * _TP, 256 + 2 * _TP)
    NV = 4 if ATLAS["var"] else 1
    ns = W // cs[0]; nt = W // ct[0]; rs = -(-len(st) // ns); rt = -(-len(tl) * NV // nt)
    H = (rs * cs[1] + rt * ct[1] + 3) // 4 * 4
    A = np.full((H, W, 3), 128, np.uint8); Nn = np.zeros((H, W, 3), np.uint8); Nn[..., 0] = 128; Nn[..., 1] = 128; Nn[..., 2] = 255
    O = np.zeros((H, W, 3), np.uint8); O[..., 0] = 255; O[..., 1] = 200
    rects = {}
    def tex(m):
        a, n, o = m.custom if m.custom else material_set(m.setname, m.tint, tag=m.tag)
        return [Image.open(io.BytesIO(b)).convert("RGB") for b in (a, n, o)]
    def paste(arrs, x, y, w, h, pad, mode):
        for dst, im in zip((A, Nn, O), arrs):
            p = np.pad(np.asarray(im), ((pad, pad), (pad, pad), (0, 0)), mode=mode); dst[y:y + h + 2 * pad, x:x + w + 2 * pad] = p
    for i, m in enumerate(st):
        x = (i % ns) * cs[0]; y = (i // ns) * cs[1]; rects[m.name] = ("brick", x, y)
        paste([im.resize((256, 80), Image.LANCZOS) for im in tex(m)], x, y, 256, 80, _SP, "edge")
    y0 = rs * cs[1]
    for i, m in enumerate(tl):
        k = (1.0 / m.uv) if getattr(m, "uv", 0) else 1.0; base = []
        for im in tex(m):
            w_, h_ = im.size
            if k < 0.999:
                n_ = max(1, int(round(1.0 / k))); t = im.resize((256 // n_, 256 // n_), Image.LANCZOS); full = Image.new("RGB", (256, 256))
                for a_ in range(n_):
                    for b_ in range(n_): full.paste(t, (a_ * (256 // n_), b_ * (256 // n_)))
                base.append(full)
            else: base.append(im.crop((0, 0, int(w_ / k), int(h_ / k))).resize((256, 256), Image.LANCZOS))
        for v in range(NV):
            idx = i * NV + v; x = (idx % nt) * ct[0]; y = y0 + (idx // nt) * ct[1]; rects[(m.name, v) if NV > 1 else m.name] = ("tile", x, y)
            arrs = []
            for bi, im in enumerate(base):      # Variante: zyklische Verschiebung (bleibt kachelbar) und Spiegelung
                b0_ = np.asarray(im)
                if NV > 1 and bi == 0: b0_ = _ton(b0_, i * 7)       # Grundkachel mit Tonwolken/Laufspuren (kachelbar), fuer alle Varianten gleich
                a = np.roll(b0_, (v * 83 % 256, v * 151 % 256), axis=(0, 1))
                if v == 2: a = a[:, ::-1]
                if v == 3: a = a[::-1, :]
                if NV > 1 and v > 0:      # Variante nur im Inneren der Kachel: Rand = Grundkachel -> alle Varianten gehen an jeder Blockgrenze nahtlos ineinander (Lord 15.12. 21:21)
                    w_ = _fenster(256, 0.025, 0.09)
                    a = (b0_.astype(np.float32) * (1 - w_[..., None]) + a.astype(np.float32) * w_[..., None]).round().clip(0, 255).astype(np.uint8)
                elif NV > 1: a = b0_
                arrs.append(Image.fromarray(np.ascontiguousarray(a)))
            paste(arrs, x, y, 256, 256, _TP, "wrap")
    am = Mat("ls_wandset_atlas_%s_n%dd%d_v%dy%d" % (key, len(st), sum(1 for m in st if getattr(m, "grp", "normal") == "dunkel"), NV, rs * cs[1]), "atlas", custom=(_jpeg(Image.fromarray(A), 90), _jpeg(Image.fromarray(Nn), 92), _jpeg(Image.fromarray(O), 90)), metal=1.0, rough=1.0)
    r = dict(mat=am, rects=rects, W=W, H=H); ATLAS["fertig"][key] = r
    print("Atlas", key, W, H, len(st), "Steine", len(tl), "Kachelzellen", flush=True); return r

def _atlas_uv(atl, mat, Pa, Na, Ta, var=0):
    r = atl["rects"].get((mat.name, var if ATLAS["var"] else 0) if ATLAS["var"] else mat.name)
    if r is None: return Ta, False
    W, H = atl["W"], atl["H"]; kind, x0, y0 = r
    if kind == "brick":
        u = np.clip(Ta[:, 0], 0, 1); v = np.clip(Ta[:, 1], 0, 1)
        return np.stack([(x0 + _SP + u * 256) / W, (y0 + _SP + v * 80) / H], 1).astype(np.float32), True
    ax = np.argmax(np.abs(Na), axis=1); u = np.where(ax == 0, Pa[:, 2], Pa[:, 0]) + 0.5; v = np.where(ax == 1, Pa[:, 2] + 0.5, 1.0 - Pa[:, 1])
    u = np.clip(u, 0, 1); v = np.clip(v, 0, 1)
    return np.stack([(x0 + _TP + u * 256) / W, (y0 + _TP + v * 256) / H], 1).astype(np.float32), True

SEITEN = [False]   # Lord 15.12. 21:21: je Blockseite eigener Material-Slot (seite_px/nx/py/ny/pz/nz, bruch)
_BRUCH_MATS = ("ls_ziegelwand", "ls_innenputz", "ls_unterkonstr", "ls_pfette", "ls_innenblech")


EXTERN_TEX = {"dir": os.environ.get("LS_TEXDIR") or None}   # gesetzt: Texturen als Dateien in diesem Ordner statt eingebettet


def write_glb(path, name, mesh, extra_col=None, parts=None, anims=None, part_t=None, empties=None, extras=None):
    """Schreibt GLB: Wurzelknoten 'name' mit Kind 'name_mesh' (alle Materialien) und 'name-col' (konvexe Quader als Kollision)."""
    ATL = None
    if ATLAS["modus"]:
        key = _akey(name); allm = [m for ms in [mesh] + list((parts or {}).values()) for m in ms.prims if not getattr(m, "noatlas", False)]
        if ATLAS["modus"] == "sammeln":
            ATLAS["reg"].setdefault(key, {}).update({m.name: m for m in allm}); return dict(name=name, dreiecke=0, bytes=0)
        ATL = _atlas_bauen(key)
    buf = bytearray(); views = []; accs = []; images = []; textures = []; materials = []; prims = []
    def add_view(data, target=None):
        while len(buf) % 4: buf.append(0)
        off = len(buf); buf.extend(data); v = dict(buffer=0, byteOffset=off, byteLength=len(data))
        if target: v["target"] = target
        views.append(v); return len(views) - 1
    def add_acc(arr, typ, comp, minmax=True):
        arr = np.asarray(arr)
        v = add_view(arr.tobytes(), 34963 if typ == "SCALAR" else 34962)
        a = dict(bufferView=v, componentType=comp, count=int(arr.shape[0]) if typ == "SCALAR" else int(arr.shape[0]), type=typ)
        if minmax and typ != "SCALAR": a["min"] = [float(x) for x in arr.min(axis=0)]; a["max"] = [float(x) for x in arr.max(axis=0)]
        accs.append(a); return len(accs) - 1
    img_idx = {}
    def add_tex(data, key):
        key = key.rsplit("_", 1)[-1] + __import__("hashlib").md5(data).hexdigest()       # gleiche Bilddaten nur einmal einbetten (z. B. gleiche Normalkarte in mehreren Materialien)
        if key in img_idx: return img_idx[key]
        mime = "image/png" if data[:4] == b"\x89PNG" else "image/jpeg"
        if EXTERN_TEX["dir"]:    # gemeinsamer Texturordner: jedes Bild einmal auf Platte, GLBs verweisen per uri (Godot laedt es als geteilte Ressource)
            fn = __import__("hashlib").md5(data).hexdigest()[:16] + (".png" if mime == "image/png" else ".jpg"); fp = os.path.join(EXTERN_TEX["dir"], fn)
            if not os.path.exists(fp):
                os.makedirs(EXTERN_TEX["dir"], exist_ok=True); open(fp, "wb").write(data)
            images.append(dict(uri=os.path.relpath(fp, os.path.dirname(os.path.abspath(path))).replace(os.sep, "/"), name=fn.split(".")[0]))
        else:
            v = add_view(data); images.append(dict(bufferView=v, mimeType=mime, name="t" + __import__("hashlib").md5(key.encode()).hexdigest()[:8] + key.rsplit("_", 1)[-1][:1]))
        textures.append(dict(source=len(images) - 1, sampler=0))
        img_idx[key] = len(textures) - 1; return img_idx[key]
    def build_prims(ms):
        out = []
        items = []
        if not SEITEN[0]: items = [(mat, None, d) for mat, d in ms.prims.items()]
        else:
            acc = {}; first_brick = next((mt for mt in ms.prims if mt.name.startswith("ls_klinker")), None)
            for mat, d in ms.prims.items():
                Pa = np.array(d["P"], np.float32); Na = np.array(d["N"], np.float32); Ta = np.array(d["T"], np.float32); Ia = np.array(d["I"], np.uint32).reshape(-1, 3)
                at_mat = None
                if ATL is not None:
                    Ta, ok_ = _atlas_uv(ATL, mat, Pa, Na, Ta, 1 if "_v2" in name else 2 if "_v3" in name else 3 if "_v4" in name else 0)
                    if ok_: at_mat = ATL["mat"]
                ax_ = np.argmax(np.abs(Na[Ia[:, 0]]), axis=1); sg = Na[Ia[:, 0], ax_] > 0
                for k, tri in enumerate(Ia):
                    sd = ("p" if sg[k] else "n") + "xyz"[ax_[k]]
                    if mat.name.startswith(_BRUCH_MATS): sd = "bruch"
                    if getattr(mat, "noatlas", False): sd = None      # Einbauteile (Fensterrahmen, Glas): ein Slot je Material, keine Seitenteilung
                    stone = sd == "px" and float(Pa[tri][:, 0].min()) >= 0.494 and float(np.linalg.norm(np.cross(Pa[tri[1]] - Pa[tri[0]], Pa[tri[2]] - Pa[tri[0]])) / 2) > 0.0025      # Sichtflaeche eines Steins an der Eck-Stirnseite behaelt den eigenen Steinmix (Bild-QS 15.12. 22:04)
                    mt = first_brick if (mat.name.startswith("ls_klinker") and sd != "pz" and not stone and first_brick is not None) else mat   # Ziegelkanten teilen sich je Seite einen Slot (Drawcalls)
                    if at_mat is not None: mt = at_mat
                    D_ = acc.setdefault((mt, sd), dict(P=[], N=[], T=[], I=[], C=[], S=[]))
                    o = len(D_["P"]); D_["P"].extend(Pa[tri].tolist()); D_["N"].extend(Na[tri].tolist()); D_["T"].extend(Ta[tri].tolist()); D_["I"].extend([o, o + 1, o + 2]); D_["C"].extend([d["C"][int(tri[0])]] * 3 if d.get("C") else [0] * 3); D_["S"].extend([d["S"][int(tri[0])] if d.get("S") and d["S"][int(tri[0])] is not None else ((-2, -2) if (at_mat is not None and ATLAS["var"]) else ((-2, -3) if (at_mat is not None and mat.name.startswith("ls_innenputz")) else None))] * 3)
            items = [(mt, sd, d) for (mt, sd), d in acc.items()]
        for mat, sd, d in items:
            P = np.array(d["P"], np.float32); N = np.array(d["N"], np.float32); T = np.array(d["T"], np.float32); I = np.array(d["I"], np.uint32)
            mk_ = (mat, sd)
            if mk_ in mat_idx: mi_i = mat_idx[mk_]
            else:
                a, n, o = mat.custom if mat.custom else material_set(mat.setname, mat.tint, tag=mat.tag)
                tid = f"{mat.name}_{mat.setname}_{mat.tint}_{mat.tag}"
                mi = dict(name=mat.name + ("" if sd is None else ".seite_" + sd), doubleSided=True if mat.double else False, pbrMetallicRoughness=dict(baseColorTexture=dict(index=add_tex(a, tid + "_albedo")), metallicFactor=mat.metal, roughnessFactor=mat.rough,
                          metallicRoughnessTexture=dict(index=add_tex(o, tid + "_orm"))), normalTexture=dict(index=add_tex(n, tid + "_normal")), occlusionTexture=dict(index=add_tex(o, tid + "_orm")))
                if mat.alpha == "mask": mi["alphaMode"] = "MASK"; mi["alphaCutoff"] = getattr(mat, "cutoff", 0.5)          # Drahtgeflecht: Albedo-PNG mit Alphakanal (Block-Bauer 2, 16.12.)
                elif mat.alpha is not None: mi["alphaMode"] = "BLEND"; mi["pbrMetallicRoughness"]["baseColorFactor"] = [1, 1, 1, mat.alpha]
                if getattr(mat, "extras", None): mi["extras"] = mat.extras
                materials.append(mi); mi_i = mat_idx[mk_] = len(materials) - 1
            at_ = dict(POSITION=add_acc(P, "VEC3", 5126), NORMAL=add_acc(N, "VEC3", 5126, False), TEXCOORD_0=add_acc(T, "VEC2", 5126, False))
            if ATL is not None and d.get("S") and len(d["S"]) == len(P) and any(s_ is not None for s_ in d["S"]):
                t1 = np.array([(s_[0] + 2.0, float(s_[1])) if s_ is not None else (0.0, -1.0) for s_ in d["S"]], np.float32)
                at_["TEXCOORD_1"] = add_acc(t1, "VEC2", 5126, False)      # UV2 = (Stein k + 2, Lage): der Spiel-Shader waehlt den Stein nach Weltposition (Koordinator 16.12.)
            elif getattr(mat, "uv2y", None) is not None:
                t1 = np.zeros((len(P), 2), np.float32); t1[:, 1] = mat.uv2y
                at_["TEXCOORD_1"] = add_acc(t1, "VEC2", 5126, False)      # Innenseite: Rueckseiten-Putz wie die Nachbarwand (UV2.y = -3)
            elif getattr(mat, "laibung", False):
                t1 = np.zeros((len(P), 2), np.float32); t1[:, 1] = -5.0 if getattr(mat, "sturz", False) else -4.0
                at_["TEXCOORD_1"] = add_acc(t1, "VEC2", 5126, False)      # UV2 = (0, -4): Laibungs-Slot, der Lader belegt ihn mit dem Material des Nachbar-Wandblocks
            elif os.environ.get("LS_ZELLEN") and d.get("C") and len(d["C"]) == len(P):
                t1 = np.zeros((len(P), 2), np.float32); t1[:, 0] = np.array(d["C"], np.float32)
                at_["TEXCOORD_1"] = add_acc(t1, "VEC2", 5126, False)      # Teil-ID (Einzelziegel/Kernzelle) fuer den Hybrid-Bruch in Blender
            out.append(dict(attributes=at_,
                            indices=(add_acc(np.asarray(I).astype(np.uint16), "SCALAR", 5123) if len(P) < 65535 else add_acc(I, "SCALAR", 5125)), material=mi_i, mode=4))   # 16-Bit-Indizes wo moeglich (-8 % Dateigroesse)
        return out
    _vp = [np.asarray(d["P"], float) for d in mesh.prims.values() if len(d["P"])]
    for pn_, pm_ in (parts or {}).items():
        _t = np.asarray((part_t or {}).get(pn_, [0, 0, 0]), float); _vp += [np.asarray(d["P"], float) + _t for d in pm_.prims.values() if len(d["P"])]
    _vp = np.vstack(_vp) if _vp else None
    VLO, VHI = (_vp.min(0) - 0.005, _vp.max(0) + 0.005) if _vp is not None else (None, None)
    def col_mesh(ms, nm, extra=None, t=(0, 0, 0)):
        cP, cI = [], []
        for kind, (x0, x1, y0, y1, z0, z1) in ms.cols + (extra or []):
            if VLO is not None and not os.environ.get("LS_COL_FREI"):   # Kollision nie groesser als das sichtbare Modell (BB1-Lauf 1812b: Masse = Modell inkl. Kollision)
                x0, x1 = max(x0, VLO[0] - t[0]), min(x1, VHI[0] - t[0]); y0, y1 = max(y0, VLO[1] - t[1]), min(y1, VHI[1] - t[1]); z0, z1 = max(z0, VLO[2] - t[2]), min(z1, VHI[2] - t[2])
                if x1 <= x0 or y1 <= y0 or z1 <= z0: continue
            base = len(cP)
            cP.extend([(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)])
            for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
                cI.extend([base + f[0], base + f[1], base + f[2], base + f[0], base + f[2], base + f[3]])
        if not cP: return None
        return dict(name=nm, primitives=[dict(attributes=dict(POSITION=add_acc(np.array(cP, np.float32), "VEC3", 5126)), indices=add_acc(np.array(cI, np.uint32), "SCALAR", 5125), mode=4)])
    mat_idx = {}
    prims = build_prims(mesh)
    meshes = [dict(name=name + "_mesh", primitives=prims)]
    nodes = [dict(name=name, children=[1])]; nodes.append(dict(name=name + "_mesh", mesh=0))
    COLN = os.environ.get("LS_COLNAME", "-colonly")      # Godot: -col laesst das Kollisionsnetz sichtbar (weisse Quader im Spiel), -colonly entfernt das Netz
    cm = col_mesh(mesh, name + COLN, extra_col)
    if cm: meshes.append(cm); nodes[0]["children"].append(len(nodes)); nodes.append(dict(name=name + COLN, mesh=len(meshes) - 1))
    for pn, pm in (parts or {}).items():
        meshes.append(dict(name=pn + "_mesh", primitives=build_prims(pm))); pi = len(nodes)
        nodes[0]["children"].append(pi); nodes.append(dict(name=pn, children=[pi + 1], translation=list((part_t or {}).get(pn, [0, 0, 0])))); nodes.append(dict(name=pn + "_mesh", mesh=len(meshes) - 1))
        pc = col_mesh(pm, pn + COLN, t=list((part_t or {}).get(pn, [0, 0, 0])))
        if pc: meshes.append(pc); nodes[pi]["children"].append(len(nodes)); nodes.append(dict(name=pn + COLN, mesh=len(meshes) - 1))
    animations = []
    for an in (anims or []):
        kanaele = an.get("kanaele") or [dict(node=an["node"], path=an.get("path", "translation"), values=an["values"])]   # mehrere Knoten in einem Clip (z. B. Rolltor: blatt + panzer)
        tin = add_acc(np.array(an["times"], np.float32).reshape(-1, 1)[:, 0], "SCALAR", 5126, False)
        accs[tin]["min"] = [float(min(an["times"]))]; accs[tin]["max"] = [float(max(an["times"]))]
        views[accs[tin]["bufferView"]].pop("target", None)
        samplers, channels = [], []
        for ka in kanaele:
            ni = [i for i, n in enumerate(nodes) if n["name"] == ka["node"]][0]
            pth = ka.get("path", "translation")
            tout = add_acc(np.array(ka["values"], np.float32), "VEC4" if pth == "rotation" else "VEC3", 5126, False); views[accs[tout]["bufferView"]].pop("target", None)
            samplers.append(dict(input=tin, output=tout, interpolation="LINEAR")); channels.append(dict(sampler=len(samplers) - 1, target=dict(node=ni, path=pth)))
        animations.append(dict(name=an["name"], samplers=samplers, channels=channels))
    for em in (empties or []):          # leere Knoten (Marker/Griffpunkte) mit Metadaten, Kind von em['parent']
        pi_ = [i for i, n in enumerate(nodes) if n["name"] == em["parent"]][0]
        nodes.append(dict(name=em["name"], translation=list(em["t"]), **({"extras": em["extras"]} if em.get("extras") else {})))
        nodes[pi_].setdefault("children", []).append(len(nodes) - 1)
    if anims and not (extras or {}).get("schwenkraum_m") and (extras or {}).get("schwenkraum_m") != 0:
        # Vorabpruefung (BB1 16.12.): jeder animierte Block nennt seinen Schwenkraum. Drehende Teile: groesster waagrechter Abstand
        # eines Punktes vom Drehpunkt (Teilnetz liegt lokal zum Drehpunkt); nur verschobene/skalierte Teile bleiben in der Zelle = 0.
        r = 0.0
        for an in anims:
            for ka in (an.get("kanaele") or [dict(node=an.get("node"), path=an.get("path", "translation"))]):
                pm = (parts or {}).get(ka.get("node"))
                if pm is None or ka.get("path") != "rotation": continue
                for d in pm.prims.values():
                    if d["P"]:
                        q = np.asarray(d["P"], np.float32); r = max(r, float(np.sqrt(q[:, 0] ** 2 + q[:, 2] ** 2).max()))
        extras = dict(extras or {}, schwenkraum_m=round(r, 3))
    if SEITEN[0]: extras = dict(extras or {}, seiten=["seite_px", "seite_nx", "seite_py", "seite_ny", "seite_pz", "seite_nz", "seite_bruch"], uv_dichte="1 UV = 1 m (Schnitt/Kante), Ziegel/Bretter je Teil")
    if extras: nodes[0]["extras"] = extras
    g = dict(asset=dict(version="2.0", generator="LordSurvival Block-Bauer (glbbau.py)"), scene=0, scenes=[dict(nodes=[0])], nodes=nodes, meshes=meshes, materials=materials,
             textures=textures, images=images, samplers=[dict(magFilter=9729, minFilter=9987, wrapS=10497, wrapT=10497)], accessors=accs, bufferViews=views, buffers=[dict(byteLength=len(buf))])
    if animations: g["animations"] = animations
    js = _pad(json.dumps(g, separators=(",", ":")).encode(), b" "); bn = _pad(bytes(buf))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(bn))); f.write(struct.pack("<II", len(js), 0x4E4F534A)); f.write(js)
        f.write(struct.pack("<II", len(bn), 0x004E4942)); f.write(bn)
    tris = sum(len(d["I"]) // 3 for d in mesh.prims.values())
    return dict(name=name, dreiecke=tris, bytes=os.path.getsize(path))
