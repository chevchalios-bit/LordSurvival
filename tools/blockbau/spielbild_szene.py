"""Erzeugt game/scenes/vorschau/klinker_naht.tscn: Spielbild-Szene mit 3x3-Wand (Aussenecke, Innenecke, Giebel, Krone) aus den echten Klinker-GLBs.
Aufruf danach: godot ... res://assets/materials/spiel_vorschau.tscn -- --inhalt res://scenes/vorschau/klinker_naht.tscn --figur ... """
import math, os, sys
out = sys.argv[1] if len(sys.argv) > 1 else "game/scenes/vorschau/klinker_naht.tscn"
os.makedirs(os.path.dirname(out), exist_ok=True)
P = "res://assets/neue_bloecke/ls_block_wandset_klinker_%s_1x1.glb"
ids = {}; nodes = []
def put(form, x, y, z, rot=0, var=""):
    fid = form + var
    if fid not in ids: ids[fid] = len(ids) + 1
    c, s = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    nodes.append(f'[node name="b{len(nodes)}" parent="." instance=ExtResource("{ids[fid]}")]\ntransform = Transform3D({c:.5f}, 0, {s:.5f}, 0, 1, 0, {-s:.5f}, 0, {c:.5f}, {x}, {y}, {z})\n')
# A: Wand nach +z, Aussenecke bei x=0, Seitenwand nach hinten (-z)
for j in range(3):
    put("voll", -2, j, 0, 0, "_v2" if j == 1 else ""); put("voll", -1, j, 0, 0, "_v3" if j == 0 else "")
    put("ecke", 0, j, 0)
    for k in (1, 2): put("voll", 0, j, -k, 90, "_v4" if (j + k) % 2 else "")
for x in (-2, -1): put("krone", x, 3, 0)
put("krone_ecke", 0, 3, 0)
for k in (1, 2): put("krone", 0, 3, -k, 90)
# B: Innenecke: Wand E (+z) ab x=7, Wand F (+x-Flaeche) bei x=6 Richtung Betrachter
for j in range(3):
    for x in (6, 7, 8, 9): put("voll", x, j, 0, 0, "_v2" if (x + j) % 2 else "")      # Eckzelle (6,0) geschlossen: kein Spalt in der Innenecke
    for k in (1, 2): put("voll", 6, j, k, 90, "_v3" if (k + j) % 2 else "")
    put("stirn", 6, j, 3, 90)                                                         # freies Wandende mit echtem Verband
for x in (6, 7, 8, 9): put("krone", x, 3, 0)
for k in (1, 2): put("krone", 6, 3, k, 90)
put("krone_ecke", 6, 3, 3, 90)          # Wandende oben: Kronenstein mit Verband auf beiden Seiten
# C: Giebel
for j in range(3):
    for x in (13, 14): put("voll", x, j, 0)
put("giebel_rechts", 13, 3, 0); put("giebel_links", 14, 3, 0)
with open(out, "w", encoding="utf-8") as f:
    f.write(f'[gd_scene load_steps={len(ids)+1} format=3]\n\n')
    for fid, i in ids.items():
        form = fid.split("_v")[0] if "_v" in fid and fid[-3:-1] == "_v" else fid
        var = fid[len(form):]
        f.write(f'[ext_resource type="PackedScene" path="{P % (form + var)}" id="{i}"]\n')
    f.write('\n[node name="KlinkerNaht" type="Node3D"]\n\n')
    f.write("\n".join(nodes))
print(len(nodes), "Bloecke", len(ids), "Arten")
