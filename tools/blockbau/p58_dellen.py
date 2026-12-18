"""Gemeinsame Geometrie-Dellen fuer Blech-Behaelter (Pruefstelle 18.12.: Stufen per echter Delle mit Lichtkante trennen).
Benutzt von p54 (Aktenschraenke) und p55 (Stahlkisten): Quelle _bauschaden0 (verwittert, eine flache Delle) und
_bauschaden1 (beschaedigt/zerstoert, 2-3 tiefe Dellen mit Knick). Verschiebt nur Punkte nahe der Vorderseite (y0) nach innen."""
import bmesh, math, random


def felder_wuerfeln(name, schaden, x0, x1, z0, z1, anzahl=None):
    rs = random.Random(name + "/" + str(schaden))
    n = anzahl if anzahl is not None else (1 if schaden == 1 else 2 + (1 if x1 - x0 > 1.2 else 0))
    f = []
    for _ in range(n):
        f.append((rs.uniform(x0 + 0.10, x1 - 0.10), rs.uniform(z0 + 0.05, z1 - 0.05),
                  0.012 if schaden == 1 else rs.uniform(0.022, 0.032), rs.uniform(0.06, 0.10), rs.uniform(0.05, 0.09)))
    return f


def tiefe(felder, schaden, x, z, grenze):
    t = 0.0
    for (cx, cz, dd, sx, sz) in felder:
        t += dd * math.exp(-((x - cx) / sx) ** 2 - ((z - cz) / sz) ** 2)
        if schaden >= 2:   # Knick quer durch die Delle
            t += 0.008 * math.exp(-((z - cz - 0.35 * (x - cx)) / 0.010) ** 2) * math.exp(-((x - cx) / (2.0 * sx)) ** 2)
    return min(t, grenze)


def eindruecken(obs, felder, schaden, y0, band, grenze, nur=None):
    """Alle Objekte (optional Filter nur(name)) mit Punkten vor y0+band: lange Kanten unterteilen, Punkte um tiefe() nach +y schieben."""
    for o in obs:
        if nur is not None and not nur(o.name.split(".")[0]): continue
        mw = o.matrix_world; bm = bmesh.new(); bm.from_mesh(o.data)
        if not any((mw @ v.co).y < y0 + band for v in bm.verts): bm.free(); continue
        lange = [e for e in bm.edges if e.calc_length() > 0.04]
        gross = o.dimensions.x > 0.2 and o.dimensions.z > 0.2
        if lange: bmesh.ops.subdivide_edges(bm, edges=lange, cuts=14 if gross else 8, use_grid_fill=True)
        for v in bm.verts:
            w = mw @ v.co
            if w.y < y0 + band: v.co.y += tiefe(felder, schaden, w.x, w.z, grenze)
        bm.to_mesh(o.data); bm.free(); o.data.update()
        for pl in o.data.polygons: pl.use_smooth = pl.normal.y < -0.5
