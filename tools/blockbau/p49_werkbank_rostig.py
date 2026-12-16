"""P49 (Block-Bauer 3): Werkbank rostig im ALTEN Look aufgewertet (Lord 16.12. 17:36, Skill ls-block-remaster).
Gleiche ID ls_block_werkbank_rostig_1x1; alt 1,04 x 0,83 x 0,75 m ragte 4 cm aus der Zelle -> 0,98 x 0,83 x 0,74.
Vorbild alter Block (docs/qs/alt_referenz_bb3/): Stahltisch mit dicker Platte, Zarge und vier nach unten verjuengten
Vierkantbeinen (alter Werkstatt-/Schmiedetisch). Ausfuehrung: Platte 8 mm Stahlblech auf Winkelrahmen, Beine aus
Blech gekantet (verjuengt 60 -> 35 mm), Zarge, Schweissnaehte, Schrauben; Lord 18:44: Original genau nachbauen, keine Zusaetze (Schublade/Streben entfernt).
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
    vs = [bm.verts.new((x + sx * s / 2, y + sy * s / 2, z)) for z, s in ((0.0, unten), (z1, oben)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for f in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)): bm.faces.new([vs[i] for i in f])
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) > 0.1], offset=0.004, segments=2, affect="EDGES")
    uv = bm.loops.layers.uv.new("UVMap")
    for fc in bm.faces:
        ax = max(range(3), key=lambda i: abs(fc.normal[i]))
        for l in fc.loops:
            c = l.vert.co; l[uv].uv = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][ax]
    me = bpy.data.meshes.new("bein"); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new("bein", me); bpy.context.scene.collection.objects.link(o); B.obs.append(o)


def mat_scan(nm, ordner, metall=0.85):
    """Poly-Haven-Scan (CC0) als Material: diff, rough/arm, nor; UV in Metern (1 Kachel = 1 m)."""
    m = bpy.data.materials.get(nm)
    if m: return m
    T = f"{WB.TEX}/{ordner}"
    m = bpy.data.materials.new(nm); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = WB.bild(f"{T}/diff.jpg"); L.new(t.outputs[0], b.inputs["Base Color"])
    r = N.new("ShaderNodeTexImage"); r.image = WB.bild(f"{T}/rough.jpg", True); L.new(r.outputs[0], b.inputs["Roughness"])
    if os.path.exists(f"{T}/metal.jpg"):
        mm = N.new("ShaderNodeTexImage"); mm.image = WB.bild(f"{T}/metal.jpg", True); L.new(mm.outputs[0], b.inputs["Metallic"])
    else:
        b.inputs["Metallic"].default_value = metall
    n = N.new("ShaderNodeTexImage"); n.image = WB.bild(f"{T}/nor.jpg", True); nmp = N.new("ShaderNodeNormalMap"); L.new(n.outputs[0], nmp.inputs["Color"]); L.new(nmp.outputs[0], b.inputs["Normal"])
    return m


def bank():
    """Merkmale Original (alt_referenz, 16.12. 18:44 abgehakt): dicke Platte mit Ueberstand ringsum, tiefe Zarge,
    vier stark verjuengte Vierkantbeine (oben breit, unten schmal) mit kleinen Fusslaschen, keine Streben/Schublade; Platte rot lackiert,
    abgeplatzt (creme Grundierung), Beine grau verwittert (Original-Nahbild docs/qs/bilder_veredelung/nah/werkbank_rostig_1x1.jpg)."""
    WB.reset(); B = WB.Bau(NAME)
    # Texturquelle (HERKUNFT.md BB1 16.12.): Original Fab -> CC0 rusty_metal_02, angeglichen per p49_texturen.py.
    # Das "weisse" alte Spielbild war ein Importfehler (Albedo t2 fehlte), echter Look: rote Platte, graue Beine.
    st = mat_scan("stahl_grau_verwittert", "wb_bein_grau", 0.55)
    pl = mat_scan("lack_platte_rot_abgeplatzt", "wb_platte_rot", 0.15)
    naht = WB.mat_einfach("stahl_schweissnaht", (0.20, 0.19, 0.18), 0.7, 1.0)
    ue = 0.03                                                                                   # Plattenueberstand
    B.box(st, -B_ / 2, B_ / 2, -T_ / 2, T_ / 2, H_ - 0.045, H_ - 0.002, fase=0.006)              # Platte 45 mm, Kante grau
    B.box(pl, -B_ / 2 + 0.004, B_ / 2 - 0.004, -T_ / 2 + 0.004, T_ / 2 - 0.004, H_ - 0.004, H_, fase=0.002)   # Lackflaeche oben
    bx, by = B_ / 2 - ue - 0.04, T_ / 2 - ue - 0.04
    for sx in (-1, 1):
        for sy in (-1, 1):
            bein(B, st, sx * bx, sy * by, oben=0.08, unten=0.03, z1=H_ - 0.045)
            B.box(st, sx * bx - 0.03 + sx * 0.012, sx * bx + 0.03 + sx * 0.012, sy * by - 0.022, sy * by + 0.022, 0.0, 0.005, fase=0.0015)   # Fusslasche (Original)
            B.box(naht, sx * bx - 0.042, sx * bx + 0.042, sy * by - 0.042, sy * by + 0.042, H_ - 0.052, H_ - 0.045, fase=0.002)
    # Zarge 110 mm, zwischen den Beinen, 6 mm Blech
    zt = H_ - 0.045 - 0.11
    for y in (-by, by):
        B.box(st, -bx + 0.04, bx - 0.04, y - 0.003, y + 0.003, zt, H_ - 0.045, fase=0.002)
    for x in (-bx, bx):
        B.box(st, x - 0.003, x + 0.003, -by + 0.04, by - 0.04, zt, H_ - 0.045, fase=0.002)
    # Sechskantschrauben der Platte (Zarge vorn), Schraubstock-Bohrungen in der Platte
    for x in (-0.3, 0.0, 0.3):
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.008, depth=0.006, location=(x, -by - 0.006, zt + 0.055), rotation=(math.pi / 2, 0, 0))
        c = bpy.context.object; c.data.materials.append(naht); B.obs.append(c)
    for x in (-B_ / 2 + 0.06, -B_ / 2 + 0.16):
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.007, depth=0.002, location=(x, -T_ / 2 + 0.06, H_ + 0.0005))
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
