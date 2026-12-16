"""P49 (Block-Bauer 3): Werkbank rostig im ALTEN Look aufgewertet (Lord 16.12. 17:36, Skill ls-block-remaster).
Gleiche ID ls_block_werkbank_rostig_1x1; alt 1,04 x 0,83 x 0,75 m ragte 4 cm aus der Zelle -> 0,98 x 0,83 x 0,74.
Vorbild alter Block (docs/qs/alt_referenz_bb3/): Stahltisch mit dicker Platte, Zarge und vier nach unten verjuengten
Vierkantbeinen (alter Werkstatt-/Schmiedetisch). Ausfuehrung: Platte 8 mm Stahlblech auf Winkelrahmen, Beine aus
Blech gekantet (verjuengt 60 -> 35 mm), Zarge mit Schublade (Container, Lord 18:47), Fussplatten, Schweissnaehte, Schrauben.
Material: Stahl/Lack aus dem p32-Baukasten, Alterung p30 (heil = gebraucht, Lord 18:35).
Aufruf: python p49_werkbank_rostig.py -- <aus> <texordner>"""
import bpy, bmesh, os, sys, json, math
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB

NAME = "ls_block_werkbank_rostig_1x1"
B_, T_, H_ = 0.98, 0.74, 0.83


def bein(B, mat, x, y, oben=0.06, unten=0.035, z1=H_ - 0.06):
    """Verjuengtes Vierkantbein (Blech gekantet), Fussplatte."""
    bm = bmesh.new()
    vs = [bm.verts.new((x + sx * s / 2, y + sy * s / 2, z)) for z, s in ((0.012, unten), (z1, oben)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for f in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)): bm.faces.new([vs[i] for i in f])
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) > 0.1], offset=0.004, segments=2, affect="EDGES")
    uv = bm.loops.layers.uv.new("UVMap")
    for fc in bm.faces:
        ax = max(range(3), key=lambda i: abs(fc.normal[i]))
        for l in fc.loops:
            c = l.vert.co; l[uv].uv = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][ax]
    me = bpy.data.meshes.new("bein"); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new("bein", me); bpy.context.scene.collection.objects.link(o); B.obs.append(o)
    B.box(mat, x - 0.04, x + 0.04, y - 0.04, y + 0.04, 0.0, 0.012, fase=0.002)


def bank():
    WB.reset(); B = WB.Bau(NAME)
    st = WB.mat_lack("anthrazit"); pl = WB.mat_einfach("stahl_platte_blank", (0.36, 0.36, 0.37), 0.55, 1.0)
    naht = WB.mat_einfach("stahl_schweissnaht", (0.20, 0.19, 0.18), 0.7, 1.0); alu = WB.mat_einfach("stahl_griff", (0.5, 0.5, 0.52), 0.4, 1.0)
    B.box(pl, -B_ / 2, B_ / 2, -T_ / 2, T_ / 2, H_ - 0.03, H_, fase=0.004)                       # Platte 30 mm (Blech auf Rahmen)
    for sx in (-1, 1):
        for sy in (-1, 1):
            bein(B, st, sx * (B_ / 2 - 0.05), sy * (T_ / 2 - 0.05))
            B.box(naht, sx * (B_ / 2 - 0.05) - 0.032, sx * (B_ / 2 - 0.05) + 0.032, sy * (T_ / 2 - 0.05) - 0.032, sy * (T_ / 2 - 0.05) + 0.032, H_ - 0.068, H_ - 0.06, fase=0.002)
    # Zarge (Winkel 40 x 4) ringsum, hinten/seitlich geschlossen
    for y in (-T_ / 2 + 0.03, T_ / 2 - 0.03):
        B.box(st, -B_ / 2 + 0.03, B_ / 2 - 0.03, y - 0.004, y + 0.004, H_ - 0.15, H_ - 0.03, fase=0.002)
    for x in (-B_ / 2 + 0.03, B_ / 2 - 0.03):
        B.box(st, x - 0.004, x + 0.004, -T_ / 2 + 0.03, T_ / 2 - 0.03, H_ - 0.15, H_ - 0.03, fase=0.002)
    # Fussstreben vorn/hinten + seitlich (alter Look: unten offen, nur Streben)
    for y in (-T_ / 2 + 0.05, T_ / 2 - 0.05):
        B.box(st, -B_ / 2 + 0.07, B_ / 2 - 0.07, y - 0.012, y + 0.012, 0.14, 0.17, fase=0.002)
    # Schublade in der Zarge (Container), Front mit Griffmulde
    n = "schublade_1"; y0 = -T_ / 2 + 0.026
    B.box(st, -0.30, 0.30, y0 - 0.012, y0, H_ - 0.145, H_ - 0.035, fase=0.003, name=n)
    B.box(alu, -0.09, 0.09, y0 - 0.032, y0 - 0.012, H_ - 0.10, H_ - 0.085, fase=0.004, name=n)
    for (a, b, c, d, e, f) in ((-0.29, 0.29, y0, y0 + 0.55, H_ - 0.14, H_ - 0.136), (-0.29, -0.286, y0, y0 + 0.55, H_ - 0.14, H_ - 0.05),
                               (0.286, 0.29, y0, y0 + 0.55, H_ - 0.14, H_ - 0.05), (-0.29, 0.29, y0 + 0.546, y0 + 0.55, H_ - 0.14, H_ - 0.05)):
        B.box(st, a, b, c, d, e, f, fase=0.0, name=n)
    # Schrauben auf der Platte (Senkkopf), Schraubstock-Bohrungen
    for x in (-B_ / 2 + 0.03, B_ / 2 - 0.03):
        for y in (-T_ / 2 + 0.03, 0.0, T_ / 2 - 0.03):
            bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.007, depth=0.002, location=(x, y, H_ + 0.0005))
            c = bpy.context.object; c.data.materials.append(naht); B.obs.append(c)
    root = bpy.data.objects.new(NAME, None); bpy.context.scene.collection.objects.link(root)
    teile = WB.BW.knoten_bilden(B.obs, NAME, root, fest_name=NAME + "_korpus")
    WB.BW.animieren(teile, NAME)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * B_, v.co.y * T_, (v.co.z + 0.5) * H_))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(NAME + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(WB.AUS, NAME + ".glb"); WB.BW.export_gltf(p, export_image_format="AUTO")
    print("FERTIG", NAME, [B_, H_, T_])
    json.dump({NAME: {"pfad": p, "masse_m": [B_, H_, T_], "zustand": "heil"}}, open(os.path.join(WB.AUS, "werkbank_rostig_ergebnis.json"), "w"), indent=1)


if __name__ == "__main__":
    bank()
