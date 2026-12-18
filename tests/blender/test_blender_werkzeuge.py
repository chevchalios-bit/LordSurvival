"""Test der Blender-Werkzeuge (verdeckte_flaechen, mass_vergleich). Aufruf: python3 -I tests/blender/test_blender_werkzeuge.py
Braucht das pip-Paket bpy (oder blender -b -P). Beendet mit Code 1 bei Fehler."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "tools", "blender"))
import bpy, bmesh
import verdeckte_flaechen as V
import mass_vergleich as M

def kisten(name, boxen):
    bm = bmesh.new()
    for (cx, cy, cz, sx, sy, sz) in boxen:
        bmesh.ops.create_cube(bm, size=1.0, matrix=__import__("mathutils").Matrix.LocRotScale(
            (cx, cy, cz), None, (sx, sy, sz)))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

fehler = []
# 1) Platte (komplett versenkt) in großem Block: ihre 6 Flächen sind verdeckt, der Block bleibt (6)
o = kisten("a", [(0, 0, 0, 2, 2, 2), (0, 0, 0, 0.5, 0.5, 0.5)])
n = V.entfernen(o)
if n != 6 or len(o.data.polygons) != 6: fehler.append(f"versenkt: {n} gelöscht, {len(o.data.polygons)} übrig")
# 2) Teilweise ragend: nichts wird gelöscht außer ganz verdeckten Flächen (Ragkiste behält ihre 5 sichtbaren)
o = kisten("b", [(0, 0, 0, 2, 2, 2), (0, 0, 1, 0.5, 0.5, 1.0)])
V.entfernen(o)
# große Kiste 6 + ragende Kiste: Unterseite (z=-0.. liegt innen) und untere Hälfte der Seiten bleiben wegen Teilverdeckung -> exakt 6+5 = 11
if len(o.data.polygons) != 11: fehler.append(f"ragend: {len(o.data.polygons)} Flächen statt 11")
# 3) zwei sich nur berührende Blöcke (Wand an Wand): die beiden gemeinsamen Innenflächen entfallen (6+6-2 = 10), die 10 Außenflächen bleiben
o = kisten("c", [(0, 0, 0, 1, 1, 1), (1, 0, 0, 1, 1, 1)])
V.entfernen(o)
if len(o.data.polygons) != 10: fehler.append(f"berührend: {len(o.data.polygons)} statt 10")
# 4) Teil mit Loch: Stab durch einen Block gesteckt, Blockflächen mit dem Stab-Ende innen bleiben, Stabenden außen bleiben
o = kisten("d", [(0, 0, 0, 2, 2, 2), (0, 0, 0, 0.3, 0.3, 4)])
V.entfernen(o)
if len(o.data.polygons) < 6 + 2 + 4: fehler.append(f"Stab: nur {len(o.data.polygons)} Flächen (Enden/Block fehlen)")
# 5) Maßvergleich
e = kisten("E", [(0, 0, 1, 1, 1, 2)]); r = kisten("R", [(5, 0, 1, 1.2, 1, 2)])
if M.masse("E")[:3] != (1.0, 1.0, 2.0): fehler.append(f"Maße {M.masse('E')}")
if M.vergleich("E", "R", [0.5, 1.0], ausgabe=lambda s: None) != [0.5, 1.0]: fehler.append("Abweichung nicht erkannt")
if M.vergleich("E", "E", [0.5, 1.0], ausgabe=lambda s: None): fehler.append("falscher Alarm")
print("OK" if not fehler else "FEHLER: " + "; ".join(fehler)); sys.exit(1 if fehler else 0)

