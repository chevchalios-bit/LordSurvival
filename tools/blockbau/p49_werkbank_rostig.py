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
B_, T_, H_ = 0.99, 0.72, 0.83   # Original 1,04 x 0,75 (Platte ~1,4:1), in der Zelle


def bein(B, mat, x, y, sx, sy, z1):
    """Breites Trapez-Blechbein wie im Original (Pruefstelle 16.12.): Vorderflaeche oben 0,13 m, unten 0,04 m breit,
    Aussenkante senkrecht, Innenkante schraeg; Tiefe 0,05 -> 0,03 m (gekantetes Blech), kleine Fusslasche."""
    bm = bmesh.new()
    def ring(z, bx, by):
        # Aussenecke fest bei (x, y), Bein waechst nach innen (-sx, -sy)
        return [bm.verts.new((x + px, y + py, z)) for px, py in ((0, 0), (-sx * bx, 0), (-sx * bx, -sy * by), (0, -sy * by))]
    u = ring(0.0, 0.04, 0.03); o = ring(z1, 0.13, 0.05)
    for f in ((0, 1, 2, 3), (4, 5, 6, 7)): bm.faces.new([(u + o)[i] for i in f])
    for i in range(4):
        j = (i + 1) % 4; bm.faces.new([u[i], u[j], o[j], o[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) > 0.1], offset=0.003, segments=2, affect="EDGES")
    uv = bm.loops.layers.uv.new("UVMap")
    for fc in bm.faces:
        ax = max(range(3), key=lambda i: abs(fc.normal[i]))
        for l in fc.loops:
            c = l.vert.co; l[uv].uv = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][ax]
    me = bpy.data.meshes.new("bein"); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o_ = bpy.data.objects.new("bein", me); bpy.context.scene.collection.objects.link(o_); B.obs.append(o_)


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


def plattenuv(o):
    """Lackflaeche oben bekommt eigene UV 0..1 ueber die ganze Platte (Pruefstelle v5: Abplatzer-Cluster an Vorderkante/Ecke,
    Oelzonen an festen Stellen -> Textur ist plattenbezogen, nicht gekachelt). v=0 = Vorderkante (-y)."""
    me = o.data; uv = me.uv_layers[0].data if me.uv_layers else me.uv_layers.new().data
    for pg in me.polygons:
        for li in pg.loop_indices:
            c = o.matrix_world @ me.vertices[me.loops[li].vertex_index].co
            uv[li].uv = ((c.x + B_ / 2) / B_, (c.y + T_ / 2) / T_)


def verformen(B, schaden, seed):
    """beschaedigt: Delle in der Platte, ein Bein leicht verbogen; zerstoert: Platte durchgebogen, Bein vorn rechts eingeknickt,
    Bank kippt auf diese Ecke (bleibt in der Zelle). Pruefstelle 17.12. v5."""
    import random
    r = random.Random(seed)
    for o in B.obs:
        if o.type != "MESH": continue
        ws = [o.matrix_world @ v.co for v in o.data.vertices]
        platte = min(w.z for w in ws) > H_ - 0.04
        bein_vr = max(w.x for w in ws) > 0.2 and min(w.y for w in ws) < -0.15 and min(w.z for w in ws) < 0.40
        if not (platte or bein_vr): continue   # nur verformte Teile unterteilen (sonst 15-18 MB je GLB)
        bm = bmesh.new(); bm.from_mesh(o.data)
        lang = [e for e in bm.edges if e.calc_length() > 0.08]   # nur lange Kanten teilen, Fasen bleiben
        bmesh.ops.subdivide_edges(bm, edges=lang, cuts=12 if platte else 8, use_grid_fill=True)
        for v in bm.verts:
            w = o.matrix_world @ v.co
            if w.z > H_ - 0.04:   # Platte
                if schaden == 1:
                    d2 = (w.x - 0.20) ** 2 + (w.y + 0.10) ** 2; w.z -= 0.028 * math.exp(-d2 / 0.012)   # BB1-Spielbild 17.12.: Schaden deutlicher
                    w.z -= 0.035 * max(0.0, (w.x - 0.18) / 0.32) * max(0.0, (-w.y - 0.08) / 0.28)   # Ecke vorn rechts heruntergebogen
                else:
                    w.z -= 0.035 * math.exp(-(w.x ** 2) / 0.09 - (w.y ** 2) / 0.12)
            bx, by = B_ / 2 - 0.035, T_ / 2 - 0.035
            if w.z < H_ - 0.03 and w.x > 0.2 and w.y < -0.15:   # Bein vorn rechts
                t = 1 - w.z / (H_ - 0.03)
                if schaden == 1:
                    w.x += 0.07 * t * t
                else:   # eingeknickt bei z ~0,35: unterer Teil nach aussen, Bein kuerzer
                    k = max(0.0, (0.40 - w.z) / 0.40)
                    w.x -= 0.05 * k; w.y += 0.02 * k   # Knick nach innen (bleibt in der Zelle)
            v.co = o.matrix_world.inverted() @ w
        bm.to_mesh(o.data); bm.free()
    if schaden == 2:   # Knick: Bein vorn rechts 10 cm kuerzer -> ganze Bank kippt um die Diagonale (vorn links - hinten rechts)
        for o in B.obs:
            if o.type != "MESH": continue
            for v in o.data.vertices:
                w = o.matrix_world @ v.co
                if w.x > 0.2 and w.y < -0.15 and w.z < 0.40:
                    w.z = w.z + 0.06 * (1 - w.z / 0.40)   # Fuss 6 cm hoch (eingeknickt), stetig bis z 0,40
                v.co = o.matrix_world.inverted() @ w
        from mathutils import Matrix
        a = Vector((-(B_ / 2 - 0.035), -(T_ / 2 - 0.035), 0)); b = Vector((B_ / 2 - 0.035, T_ / 2 - 0.035, 0))
        ach = (b - a).normalized(); fuss = Vector((B_ / 2 - 0.035, -(T_ / 2 - 0.035), 0))
        abst = (fuss - a - ach * (fuss - a).dot(ach)).length
        M = Matrix.Translation(a) @ Matrix.Rotation(math.atan(0.06 / abst), 4, ach) @ Matrix.Translation(-a)
        for o in B.obs:
            if o.type == "MESH": o.data.transform(o.matrix_world.inverted() @ M @ o.matrix_world)
        # wieder mittig in die Zelle schieben (Kippen verschiebt die Platte zur kurzen Ecke)
        ws = [o.matrix_world @ v.co for o in B.obs if o.type == "MESH" for v in o.data.vertices]
        mx = (min(w.x for w in ws) + max(w.x for w in ws)) / 2; my = (min(w.y for w in ws) + max(w.y for w in ws)) / 2
        for o in B.obs:
            if o.type == "MESH": o.data.transform(o.matrix_world.inverted() @ Matrix.Translation((-mx, -my, 0)) @ o.matrix_world)


def bank(schaden=0):
    """Merkmale Original (alt_referenz, 16.12. 18:44 abgehakt): dicke Platte mit Ueberstand ringsum, tiefe Zarge,
    vier stark verjuengte Vierkantbeine (oben breit, unten schmal) mit kleinen Fusslaschen, keine Streben/Schublade; Platte rot lackiert,
    abgeplatzt (creme Grundierung), Beine grau verwittert (Original-Nahbild docs/qs/bilder_veredelung/nah/werkbank_rostig_1x1.jpg)."""
    WB.reset(); B = WB.Bau(NAME)
    # Texturquelle (HERKUNFT.md BB1 16.12.): Original Fab -> CC0 rusty_metal_02, angeglichen per p49_texturen.py.
    # Das "weisse" alte Spielbild war ein Importfehler (Albedo t2 fehlte), echter Look: rote Platte, graue Beine.
    st = mat_scan("stahl_grau_verwittert", "wb_bein_grau", 0.2)   # BB1 1812b: Beine spiegelten Himmel blau -> lackierter Graustahl
    pl = mat_scan("lack_platte_rot_abgeplatzt", "wb_platte_rot", 0.15)
    naht = WB.mat_einfach("stahl_schweissnaht", (0.20, 0.19, 0.18), 0.7, 1.0)
    ue = 0.035                                                                                  # Plattenueberstand
    pd = 0.03                                                                                   # Platte 30 mm, liegt direkt auf den Beinen (keine Zarge)
    kt = mat_scan("stahl_kante_abgegriffen", "wb_kante_hell", 0.7)   # Pruefstelle v6: Plattenkante hell abgegriffen
    B.box(kt, -B_ / 2, B_ / 2, -T_ / 2, T_ / 2, H_ - pd, H_ - 0.002, fase=0.005)
    o = B.box(pl, -B_ / 2 + 0.004, B_ / 2 - 0.004, -T_ / 2 + 0.004, T_ / 2 - 0.004, H_ - 0.004, H_, fase=0.002)   # Lackflaeche oben
    plattenuv(o)
    bx, by = B_ / 2 - ue, T_ / 2 - ue
    for sx in (-1, 1):
        for sy in (-1, 1):
            bein(B, st, sx * bx, sy * by, sx, sy, H_ - pd)
            B.box(st, sx * bx - (0.05 if sx > 0 else -0.01), sx * bx + (0.01 if sx > 0 else 0.05), sy * by - 0.02 * (sy > 0) - 0.02, sy * by + 0.02 * (sy < 0) + 0.0, 0.0, 0.005, fase=0.0015)   # Fusslasche
    zt = H_ - pd - 0.035
    # Bohrungen in der Platte (Schraubstock frueher)
    for x in (-B_ / 2 + 0.06, -B_ / 2 + 0.16):
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.007, depth=0.002, location=(x, -T_ / 2 + 0.06, H_ + 0.0005))
        c = bpy.context.object; c.data.materials.append(naht); B.obs.append(c)
    if schaden: verformen(B, schaden, 7 + schaden)
    root = bpy.data.objects.new(NAME, None); bpy.context.scene.collection.objects.link(root)
    teile = WB.BW.knoten_bilden(B.obs, NAME, root, fest_name=NAME + "_korpus")
    WB.BW.animieren(teile, NAME)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * B_, v.co.y * T_, (v.co.z + 0.5) * H_))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(NAME + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    sfx = {0: "", 1: "_bauschaden1", 2: "_bauschaden2"}[schaden]
    p = os.path.join(WB.AUS, NAME + sfx + ".glb"); WB.BW.export_gltf(p, export_image_format="AUTO")
    print("FERTIG", NAME + sfx, [B_, H_, T_])
    if not schaden: json.dump({NAME: {"pfad": p, "masse_m": [B_, H_, T_], "zustand": "heil"}}, open(os.path.join(WB.AUS, "werkbank_rostig_ergebnis.json"), "w"), indent=1)


if __name__ == "__main__":
    for sch in (0, 1, 2): bank(sch)
