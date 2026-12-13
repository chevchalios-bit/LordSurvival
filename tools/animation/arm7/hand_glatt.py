"""v2.1-Handnetz: Dellen/Spitzen in der Handfläche glätten (Bild-QS P1 'Hautzacken'). In Blender auf ein Mesh-Objekt anwenden: glaette(obj)."""
import bmesh
from mathutils import Vector
def glaette(o, grenze=0.12, anteil=0.7, runden=2, gruppen=('hand_r', 'hand_l')):
    me = o.data; n_ges = 0
    gis = [o.vertex_groups[g].index for g in gruppen if g in o.vertex_groups]
    hv = set(v.index for v in me.vertices if any(g.group in gis and g.weight > 0.3 for g in v.groups))
    for _ in range(runden):
        bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bm.normal_update()
        # Positionsgleiche Nahtpunkte gemeinsam bewegen
        neu = {}
        for v in bm.verts:
            if v.index not in hv or v.is_boundary: continue
            nb = [e.other_vert(v) for e in v.link_edges]
            c = sum((x.co for x in nb), Vector()) / len(nb); ml = sum(e.calc_length() for e in v.link_edges) / len(nb)
            if abs((v.co - c).dot(v.normal)) / ml > grenze: neu[v.index] = v.co.lerp(c, anteil)
        for i, co in neu.items(): me.vertices[i].co = co
        n_ges += len(neu); bm.free()
    return n_ges
