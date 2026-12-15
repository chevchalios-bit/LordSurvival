"""Entfernt verdeckte Flächen aus einem Modell, das aus vielen geschlossenen Einzelteilen besteht (Blöcke, Möbel, Vordächer).
Eine Fläche gilt als verdeckt, wenn Mittelpunkt und die zum Mittelpunkt gezogenen Ecken (85 %) alle im Volumen eines
ANDEREN losen Teils liegen (Strahlentest, ungerade Trefferzahl = innen). Nur teilweise verdeckte Flächen bleiben.
Nur für die Export-Pipeline (Blender), nie im Spiel – Python ist langsam.
Idee: Ansatz aus arthur-pedro/blender-object-bundle (MIT, buried.py), hier neu geschrieben. Siehe docs/LIZENZEN.md.
Aufruf in Blender: import verdeckte_flaechen as V; V.entfernen(obj)  → Anzahl gelöschter Flächen."""
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

STRAHL = Vector((0.31, 0.27, 0.91)).normalized()   # schräg, nie entlang einer Boxkante
MAX_ECKEN = 4000                                   # größere Teile werden nicht als „Deckel“ benutzt (Zeit)


def _teile(bm):
    gesehen, teile = set(), []
    for f0 in bm.faces:
        if f0 in gesehen:
            continue
        stapel, fs = [f0], []
        while stapel:
            f = stapel.pop()
            if f in gesehen:
                continue
            gesehen.add(f)
            fs.append(f)
            for e in f.edges:
                stapel += [g for g in e.link_faces if g not in gesehen]
        teile.append(fs)
    return teile


def _innen(bvh, p):
    n, o = 0, p.copy()
    for _ in range(64):
        t = bvh.ray_cast(o, STRAHL, 100.0)
        if t[0] is None:
            break
        n += 1
        o = t[0] + STRAHL * 1e-4
    return n % 2 == 1


def entfernen(obj, abstand=0.004):
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    teile = _teile(bm)
    info, besitzer = [], {}
    for k, fs in enumerate(teile):
        vs = list({v for f in fs for v in f.verts})
        idx = {v: i for i, v in enumerate(vs)}
        bvh = BVHTree.FromPolygons([v.co[:] for v in vs], [[idx[v] for v in f.verts] for f in fs]) \
            if len(vs) < MAX_ECKEN else None
        lo = Vector([min(v.co[i] for v in vs) for i in range(3)])
        hi = Vector([max(v.co[i] for v in vs) for i in range(3)])
        info.append((bvh, lo, hi))
        for f in fs:
            besitzer[f] = k
    tot = []
    for f in bm.faces:
        c = f.calc_center_median()
        pts = [c] + [c.lerp(v.co, 0.85) for v in f.verts]
        pts = [p + f.normal * abstand for p in pts]
        kand = [k for k, (b, lo, hi) in enumerate(info) if k != besitzer[f] and b is not None
                and all(lo[i] - 1e-3 <= c[i] <= hi[i] + 1e-3 for i in range(3))]
        if kand and all(any(_innen(info[k][0], p) for k in kand
                            if all(info[k][1][i] <= p[i] <= info[k][2][i] for i in range(3))) for p in pts):
            tot.append(f)
    bmesh.ops.delete(bm, geom=tot, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(me)
    bm.free()
    me.update()
    return len(tot)
