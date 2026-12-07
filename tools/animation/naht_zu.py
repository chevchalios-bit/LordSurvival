"""Nach dem glTF-Import in Blender aufrufen, BEVOR eine Pose gebacken/exportiert wird:
glTF trennt Vertices an UV-Nähten. Blender berechnet beim Verformen die Normalen dann je Seite getrennt -> sichtbare
Schattierungskante entlang jeder UV-Naht (z. B. Zickzack am Handgelenk) in gebackenen Vorschauen. Im Spiel (Godot-Skinning
der gespeicherten Normalen) tritt sie nicht auf. Fix: gleichliegende Vertices zusammenführen (UVs bleiben je Ecke).
    import sys; sys.path.insert(0, '<ordner>'); from naht_zu import naht_zu; naht_zu()"""
import bpy, bmesh
def naht_zu(namen=('spieler_Koerper', 'spieler_LOD1'), dist=1e-5):
    for on in namen:
        o = bpy.data.objects.get(on)
        if o is None or o.type != 'MESH': continue
        me = o.data; n0 = len(me.vertices)
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=dist); bm.to_mesh(me); bm.free()
        for p in me.polygons: p.use_smooth = True
        print('NAHT_ZU', on, n0, '->', len(me.vertices))
