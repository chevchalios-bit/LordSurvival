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


def felge(B, alu, dunkel, c):
    """Alufelge 17" (r 0,215) mit 5 Speichen, Nabe, Radbolzen; Achse y, Sichtseite -y."""
    x, y, z = c
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.215, depth=0.15, location=(x, y, z), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object; o.data.materials.append(dunkel); B.obs.append(o)                      # Felgenbett (innen dunkel)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.205, minor_radius=0.012, location=(x, y - 0.07, z), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object; o.data.materials.append(alu); B.obs.append(o)                         # Felgenhorn
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.055, depth=0.05, location=(x, y - 0.06, z), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object; o.data.materials.append(alu); B.obs.append(o)                         # Nabe
    for k in range(5):
        a = k * 2 * math.pi / 5 + 0.3
        stab(B, alu, (x + 0.05 * math.cos(a), y - 0.065, z + 0.05 * math.sin(a)), (x + 0.20 * math.cos(a), y - 0.07, z + 0.20 * math.sin(a)), 0.045)
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.009, depth=0.02, location=(x + 0.035 * math.cos(a + 0.6), y - 0.09, z + 0.035 * math.sin(a + 0.6)), rotation=(math.pi / 2, 0, 0))
        o = bpy.context.object; o.data.materials.append(alu); B.obs.append(o)                     # Radbolzen


def regal():
    WB.reset(); B = WB.Bau(NAME)
    blau = WB.mat_lack("enzianblau"); zn = WB.mat_einfach("stahl_verzinkt", (0.56, 0.57, 0.58), 0.42, 1.0)
    dk = WB.mat_einfach("innen_dunkel", (0.04, 0.04, 0.045), 0.8, 0.0)
    alu = WB.mat_einfach("alu_felge", (0.74, 0.75, 0.77), 0.28, 1.0); felgen_innen = WB.mat_einfach("stahl_felgenbett", (0.30, 0.30, 0.31), 0.5, 1.0)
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
    # Oben: 7 Reifen stehend in Reihe (Achse x), leicht unregelmaessig
    import random
    r = random.Random(48)
    for k in range(7):
        x = -0.75 + k * 0.25 + r.uniform(-0.015, 0.015)
        K.ph_modell(B, "old_tyre", 0.62, (x, r.uniform(-0.03, 0.03), 1.05 + 0.025), drehung=math.pi / 2 + r.uniform(-0.05, 0.05))
    # Unten: 3 Kompletraeder (Reifen + Alufelge), Sichtseite vorn, leicht gegen die Rueckwand gelehnt
    for k, x in enumerate((-0.605, 0.0, 0.605)):   # 0,60 m Raddurchmesser, 5 mm Luft zwischen den Raedern
        K.ph_modell(B, "old_tyre", 0.60, (x, -0.02, 0.21))
        felge(B, alu, felgen_innen, (x, -0.02, 0.21 + 0.30))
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
