"""P48 (Block-Bauer 3): Reifenregal im ALTEN Look aufgewertet (Lord 16.12. 17:36; Skill ls-block-remaster; Planer Prio A
Massprufung-Ausstattung Werkstatt). Gleiche ID ls_block_kfz_reifenregal_2x2; alt 2,06 x 2,01 x 0,90 m ragte 6 cm aus 2 Zellen
-> 1,98 x 1,99 x 0,90 (Raster vor Altmass, Lord 08:25).
Vorbild alter Block (docs/qs/alt_referenz_bb3/): Palettenregal-Rahmen blau (RAL 5010) mit Lochung und Diagonalen, verzinkte
Traversen, oben 7 PKW-Reifen stehend in Reihe, unten 3 Kompletraeder mit Alufelge nach vorn, weisse Etiketten "225/45 R17".
Quellen: Reifen Poly Haven old_tyre (CC0), Rest Eigenbau (p32-Baukasten). Container offen (Lager, Lord 18:47).
Charakter (Lord 18:35): Etiketten verblasst/handbeschriftet, Kreidezeichen, Kabelbinder, Schrauben an den Traversen.
Aufruf: python p48_reifenregal.py -- <aus> <texordner>"""
import bpy, bmesh, os, sys, json, math
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB
import p44_kfz_werkbank as K

NAME = "ls_block_kfz_reifenregal_2x2"
B_, T_, H_ = 1.98, 0.90, 1.99
XR = B_ / 2 - 0.04          # Rahmenmitte x
YF, YB = -T_ / 2 + 0.04, T_ / 2 - 0.04


def stab(B, mat, a, b, s):
    """Rundstab/Strebe beliebiger Richtung (Durchmesser s)."""
    a, b = Vector(a), Vector(b); d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=s / 2, depth=d.length, location=(a + b) / 2)
    o = bpy.context.object; o.rotation_mode = "QUATERNION"; o.rotation_quaternion = d.to_track_quat("Z", "Y")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    o.data.materials.append(mat); B.obs.append(o); return o


def _speiche(B, mat, c, wi, r0, r1, b0, b1, t, y0, y1):
    """Verjuengte Speiche von Radius r0 (Nabe, Breite b0, Tiefe y0) bis r1 (Felgenhorn, Breite b1, Tiefe y1), Dicke t."""
    x, y, z = c; ca, sa = math.cos(wi), math.sin(wi)
    bm = bmesh.new(); vs = []
    for r, bb, yy in ((r0, b0, y0), (r1, b1, y1)):
        for q in (-1, 1):
            for d in (0, t):
                u = bb / 2 * q   # quer zur Speiche
                vs.append(bm.verts.new((x + r * ca - u * sa, y + yy + d, z + r * sa + u * ca)))
    for f in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)):
        bm.faces.new([vs[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.004, segments=2, affect="EDGES")
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x * 2, l.vert.co.z * 2)
    me = bpy.data.meshes.new("speiche"); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new("speiche", me); bpy.context.scene.collection.objects.link(o); B.obs.append(o)


def felge(B, alu, dunkel, c, dreh=0.0):
    """Alufelge 17 Zoll nach Foto-Vorbild (gaengige Serienfelge): 5 Speichen; Felgenbett als offenes Rohr (man sieht
    zwischen den Speichen hindurch), Felgenhorn vorn, Speichen verjuengt und zur Nabe hin eingezogen (konkav),
    Nabe mit 5 Radbolzen auf Lochkreis 112, Nabenkappe, Ventil. Achse y, Sichtseite -y (Front)."""
    x, y, z = c
    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=0.200, depth=0.17, end_fill_type="NOTHING", location=(x, y + 0.01, z), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object; o.data.materials.append(dunkel)
    md = o.modifiers.new("dicke", "SOLIDIFY"); md.thickness = 0.006; bpy.ops.object.modifier_apply(modifier="dicke"); B.obs.append(o)   # Felgenbett hohl
    bpy.ops.mesh.primitive_torus_add(major_radius=0.204, minor_radius=0.009, major_segments=48, minor_segments=8, location=(x, y - 0.075, z), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object; o.data.materials.append(alu); B.obs.append(o)                                                         # Felgenhorn
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.198, depth=0.012, end_fill_type="NOTHING", location=(x, y - 0.066, z), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object; o.data.materials.append(alu)
    md = o.modifiers.new("dicke", "SOLIDIFY"); md.thickness = 0.01; bpy.ops.object.modifier_apply(modifier="dicke"); B.obs.append(o)   # Hornring (Sichtflaeche)
    for k in range(5):   # 5 breite Speichen, zur Nabe eingezogen, mit aufgesetztem Grat (Profil wie Gussfelge)
        wi = dreh + k * 2 * math.pi / 5
        _speiche(B, alu, (x, y, z), wi, 0.060, 0.197, 0.058, 0.044, 0.032, -0.042, -0.074)
        _speiche(B, alu, (x, y, z), wi, 0.070, 0.190, 0.018, 0.012, 0.010, -0.050, -0.080)
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.070, depth=0.035, location=(x, y - 0.035, z), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object; o.data.materials.append(alu); B.obs.append(o)                                                         # Nabe (eingezogen)
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.030, depth=0.012, location=(x, y - 0.056, z), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object; o.data.materials.append(dunkel); B.obs.append(o)                                                      # Nabenkappe
    for k in range(5):
        a = dreh + k * 2 * math.pi / 5 + math.pi / 5
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.0095, depth=0.022, location=(x + 0.056 * math.cos(a), y - 0.058, z + 0.056 * math.sin(a)), rotation=(math.pi / 2, 0, 0))
        o = bpy.context.object; o.data.materials.append(B.bolzen); B.obs.append(o)                                              # Radbolzen 17er
    a = dreh + 0.6
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.005, depth=0.035, location=(x + 0.185 * math.cos(a), y - 0.08, z + 0.185 * math.sin(a)), rotation=(math.pi / 2 - 0.4, 0, 0))
    o = bpy.context.object; o.data.materials.append(B.ventil); B.obs.append(o)                                                    # Ventil


def regal():
    WB.reset(); B = WB.Bau(NAME)
    blau = WB.mat_lack("enzianblau"); zn = WB.mat_einfach("stahl_verzinkt", (0.56, 0.57, 0.58), 0.42, 1.0)
    dk = WB.mat_einfach("innen_dunkel", (0.04, 0.04, 0.045), 0.8, 0.0)
    alu = WB.mat_einfach("alu_felge_silber", (0.52, 0.53, 0.55), 0.24, 1.0); felgen_innen = WB.mat_einfach("alu_felgenbett_bremsstaub", (0.16, 0.15, 0.14), 0.6, 1.0)
    B.bolzen = WB.mat_einfach("stahl_radbolzen", (0.55, 0.55, 0.57), 0.3, 1.0); B.ventil = WB.mat_einfach("gummi_ventil", (0.02, 0.02, 0.02), 0.6, 0.0)
    kabel = WB.mat_einfach("kunststoff_kabelbinder", (0.02, 0.02, 0.02), 0.5, 0.0)
    kreide = WB.mat_einfach("kunststoff_kreide_gelb", (0.75, 0.62, 0.20), 0.9, 0.0)
    # Rahmen: je Seite 2 Steher 80 x 60 mit Lochung, Fussplatten, Querriegel + Diagonalen
    for sx in (-1, 1):
        x = sx * XR
        for y in (YF, YB):
            B.box(blau, x - 0.03, x + 0.03, y - 0.04, y + 0.04, 0.0, H_, fase=0.003)
            B.box(zn, x - 0.05, x + 0.05, y - 0.06, y + 0.06, 0.0, 0.006, fase=0.002)              # Fussplatte
            for k in range(30):                                                                  # Lochung vorn/hinten
                z = 0.12 + k * 0.06
                yy = y - 0.0402 if y < 0 else y + 0.0392
                B.box(dk, x - 0.008, x + 0.008, yy, yy + 0.001, z, z + 0.03, fase=0.0)
        for z in (0.08, 0.60, 1.20, 1.85):
            B.box(blau, x - 0.012, x + 0.012, YF + 0.04, YB - 0.04, z - 0.012, z + 0.012, fase=0.002)
        for z0, z1 in ((0.08, 0.60), (0.60, 1.20), (1.20, 1.85)):
            stab(B, blau, (x, YF + 0.04, z0), (x, YB - 0.04, z1), 0.025)
    # Traversen (verzinkt, Stufenprofil 100 x 50) vorn/hinten auf 2 Ebenen + Auflagerohre fuer die Reifen
    for z in (0.20, 1.05):
        for y in (YF, YB):
            B.box(zn, -XR + 0.03, XR - 0.03, y - 0.025, y + 0.025, z - 0.10, z, fase=0.003)
            for sx in (-1, 1):   # Einhaengehaken + Sicherungsschraube
                B.box(zn, sx * (XR - 0.06) - 0.03, sx * (XR - 0.06) + 0.03, y - 0.03, y + 0.03, z - 0.12, z + 0.01, fase=0.002)
                bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.007, depth=0.012, location=(sx * (XR - 0.06), y - 0.034, z - 0.05), rotation=(math.pi / 2, 0, 0))
                o = bpy.context.object; o.data.materials.append(zn); B.obs.append(o)
        for y in (-0.12, 0.12):
            stab(B, zn, (-XR + 0.03, y, z + 0.01), (XR - 0.03, y, z + 0.01), 0.034)
    # Oben (BB1 18:01 "mehr Charakter"): 5 Reifen stehend in verschiedenen Groessen/Drehlagen, rechts 3 liegend gestapelt
    import random
    r = random.Random(48)
    for k, dm in enumerate((0.64, 0.60, 0.66, 0.58, 0.62)):
        x = -0.78 + k * 0.215 + r.uniform(-0.012, 0.012)
        K.ph_modell(B, "old_tyre", dm, (x, r.uniform(-0.04, 0.04), 1.05 + 0.025), drehung=math.pi / 2 + r.uniform(-0.09, 0.09))
        o = B.obs[-1]; c = Vector((x, 0, 1.075 + dm / 2))   # um die eigene Achse drehen -> anderes Profilbild je Reifen
        o.data.transform(__import__("mathutils").Matrix.Translation(c) @ __import__("mathutils").Matrix.Rotation(r.uniform(0, 6.28), 4, "X") @ __import__("mathutils").Matrix.Translation(-c))
    for k in range(3):   # liegender Stapel, leicht versetzt
        bpy.ops.object.select_all(action="DESELECT")
        K.ph_modell(B, "old_tyre", 0.60, (0.0, 0.0, 0.0))
        o = B.obs[-1]; M = __import__("mathutils").Matrix
        o.data.transform(M.Translation((0.55 + r.uniform(-0.02, 0.02), r.uniform(-0.02, 0.02), 1.075 + 0.085 + k * 0.172)) @ M.Rotation(r.uniform(0, 6.28), 4, "Z") @ M.Rotation(math.pi / 2, 4, "X") @ M.Translation((0, 0, -0.30)))
    # Unten: 3 Kompletraeder (Reifen + Alufelge), Sichtseite vorn, leicht gegen die Rueckwand gelehnt
    for k, x in enumerate((-0.605, 0.0, 0.605)):   # 0,60 m Raddurchmesser, 5 mm Luft zwischen den Raedern
        K.ph_modell(B, "old_tyre", 0.60, (x, -0.02, 0.21))
        felge(B, alu, felgen_innen, (x, -0.02, 0.21 + 0.30), dreh=k * 0.7)
    # Oelfleck unter dem Regal (abgetropft), Gummiabrieb-Streifen auf den Auflagerohren
    oel = WB.mat_einfach("matte_oelfleck", (0.012, 0.011, 0.010), 0.15, 0.0)
    bm = bmesh.new(); rr = random.Random(7); pts = []
    for k in range(24):
        a = k / 24 * 2 * math.pi; rad = 0.22 + rr.uniform(-0.06, 0.07); pts.append(bm.verts.new((0.25 + rad * 1.4 * math.cos(a), -0.05 + rad * math.sin(a), 0.002)))
    bm.faces.new(pts); uv = bm.loops.layers.uv.new("UVMap")
    me = bpy.data.meshes.new("oel"); bm.to_mesh(me); bm.free(); me.materials.append(oel)
    o = bpy.data.objects.new("oel", me); bpy.context.scene.collection.objects.link(o); B.obs.append(o)
    abr = WB.mat_einfach("matte_gummiabrieb", (0.03, 0.03, 0.03), 0.8, 0.0)
    for x in (-0.6, -0.2, 0.3):
        B.box(abr, x - 0.06, x + 0.06, -0.12 - 0.018, -0.12 + 0.018, 1.05 + 0.0265, 1.05 + 0.0275, fase=0.0)
    # Etiketten an den Traversen (handbeschriftet, verblasst) + Kreidezeichen + Kabelbinder
    for i, (x, z, txt) in enumerate(((-0.55, 1.0, "225/45 R17\nSommer"), (0.55, 1.0, "205/55 R16\nWinter"), (0.0, 0.15, "Kd. Rabe\nAbholung Fr"))):
        B.box(K.aufkleber_mat(f"reifen_etikett_{i}", txt, (232, 230, 220), (25, 25, 60)), x - 0.10, x + 0.10, YF - 0.026, YF - 0.025, z - 0.04, z + 0.0, fase=0.0)
        K.flaeche_uv(B.obs[-1], 0, 2)
    for x in (-0.48, 0.27):
        B.box(kreide, x - 0.03, x + 0.03, YF - 0.0255, YF - 0.025, 0.955, 0.962, fase=0.0)               # Kreidestrich
    for sx in (-1, 1):
        stab(B, kabel, (sx * XR - 0.04, YF - 0.035, 1.40), (sx * XR + 0.04, YF - 0.035, 1.40), 0.006)       # Kabelbinder am Steher
    root = bpy.data.objects.new(NAME, None); bpy.context.scene.collection.objects.link(root)
    WB.BW.knoten_bilden(B.obs, NAME, root, fest_name=NAME + "_korpus")
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * B_, v.co.y * T_, (v.co.z + 0.5) * H_))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(NAME + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(WB.AUS, NAME + ".glb"); WB.BW.export_gltf(p, export_image_format="AUTO")
    vs = [o.matrix_world @ v.co for o in bpy.data.objects if o.type == "MESH" and "col" not in o.name for v in o.data.vertices]
    masse = [round(max(v.x for v in vs) - min(v.x for v in vs), 3), round(max(v.z for v in vs) - min(v.z for v in vs), 3), round(max(v.y for v in vs) - min(v.y for v in vs), 3)]
    print("FERTIG", NAME, masse)
    json.dump({NAME: {"pfad": p, "masse_m": masse, "zustand": "heil"}}, open(os.path.join(WB.AUS, "reifenregal_ergebnis.json"), "w"), indent=1)


if __name__ == "__main__":
    regal()
