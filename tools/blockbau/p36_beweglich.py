"""P36 (Block-Bauer 3): bewegliche Teile von Behaeltern (Lord 16.12. 11:36: alle Schraenke, Kisten, Kommoden, Theken = Container
zum Lagern/Beute; Tueren/Schubladen/Faecher beweglich nach der Knotenregel wie bei den Tueren).

Knotenregel (Spiel-Thread, Interactables.CreateAnimated): Ruhelage = zu; Clips "open" und "close" im GLB; Rahmen-Kollision "<id>-colonly"
(statisch, Kasten ueber den geschlossenen Behaelter). Bewegliche Knoten heissen tuer_<n> bzw. schublade_<n>, Drehpunkt = Knotenursprung.
Bewegung wird aus der Form abgeleitet (Blender-Koordinaten, Front = -Y):
- schublade_*: Auszug nach vorn um 80 % der Tiefe (max 0,45 m), 0,5 s
- tuer_* stehend: Drehung um die Hochachse an der Kante gegenueber dem Griff (am weitesten vorstehende Geometrie), 100 Grad nach aussen, 0,8 s
- tuer_* liegend: Klappe hochklappen um die Laengskante (hinten), 95 Grad; Schiebedeckel (SCHIEBEN) seitlich
Nutzung:  knoten_bilden(obs, name, root) im Baukasten; animieren(root, teile) vor dem Export; export_gltf(...) exportiert Clips.
Zustaende (p30_zustaende): laden() legt Vertexgruppen je Knoten an, trennen(ob) holt die Knoten nach dem Altern wieder heraus."""
import math
import bpy
from mathutils import Vector

PRAEFIX = ("tuer_", "schublade_", "hub_")   # hub_: Hebebuehnen-Schlitten mit Armen (senkrecht)
SCHIEBEN = ("eistruhe",)   # Glasschiebedeckel: seitlich
KLAPPE_UNTEN = ("elektroherd", "backofen")   # Backofentuer: Anschlag unten, klappt nach vorn herunter


def basis(name):
    return name.split(".")[0]


def ist_beweglich(name):
    return basis(name).startswith(PRAEFIX)


def knoten_bilden(obs, name, root, fest_name=None):
    """Objekte nach Grundnamen zusammenfuehren: alle tuer_n/schublade_n je ein Knoten, Rest ein Netz <fest_name>."""
    gruppen = {}
    for o in obs:
        if o.name not in bpy.data.objects: continue
        key = basis(o.name) if ist_beweglich(o.name) else "_fest"
        gruppen.setdefault(key, []).append(o)
    teile = []
    for key, g in gruppen.items():
        bpy.ops.object.select_all(action="DESELECT")
        for o in g: o.select_set(True)
        bpy.context.view_layer.objects.active = g[0]
        if len(g) > 1: bpy.ops.object.join()
        ob = bpy.context.view_layer.objects.active
        ob.name = (fest_name or name + "_mesh") if key == "_fest" else key
        ob.parent = root
        if key != "_fest": teile.append(ob)
    return teile


def _welt_verts(ob):
    return [ob.matrix_world @ v.co for v in ob.data.vertices]


def _ursprung(ob, p):
    """Objektursprung auf Weltpunkt p setzen, Geometrie bleibt stehen."""
    mw = ob.matrix_world.copy(); off = mw.inverted() @ p
    ob.data.transform(__import__("mathutils").Matrix.Translation(-off))
    ob.matrix_world = mw @ __import__("mathutils").Matrix.Translation(off)


def bewegung(ob, block_id):
    """(art, pivot, ziel) art: 'schub' (ziel = Versatz) oder 'dreh' (ziel = (achse, winkel))."""
    vs = _welt_verts(ob)
    lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    d = hi - lo; mitte = (lo + hi) / 2
    n = basis(ob.name)
    if n.startswith("hub_"):   # Hebebuehne: Schlitten + Arme fahren 1,80 m hoch (Arbeitshoehe unter dem Fahrzeug), 4 s
        return "schub", mitte, Vector((0, 0, 1.80)), 4.0
    if n.startswith("schublade_"):
        richtung = 1 if mitte.y > 0.05 else -1   # Schublade auf der Rueckseite (Theke, Personalseite +y) faehrt nach hinten
        return "schub", mitte, Vector((0, richtung * min(0.8 * d.y, 0.45), 0)), 0.5
    if any(s in block_id for s in SCHIEBEN):
        return "schub", mitte, Vector((0.42 if n.endswith("_1") else -0.0, 0, 0)), 0.6
    if n.startswith("tuer_") and any(k in block_id for k in KLAPPE_UNTEN):   # Backofen: um die Unterkante nach vorn, 88 Grad
        return "dreh", Vector((mitte.x, hi.y, lo.z)), ("X", math.radians(88)), 0.7
    if n.startswith("tuer_") and "karton" in block_id and d.z < 0.25 * max(d.x, d.y):   # Kartonklappe: an der Aussenkante, nach aussen umlegen
        if abs(mitte.x) >= abs(mitte.y):
            s = 1 if mitte.x > 0 else -1
            return "dreh", Vector((hi.x if s > 0 else lo.x, mitte.y, hi.z)), ("Y", math.radians(200 * s)), 0.6
        s = 1 if mitte.y > 0 else -1
        return "dreh", Vector((mitte.x, hi.y if s > 0 else lo.y, hi.z)), ("X", math.radians(-200 * s)), 0.6
    if d.z < 0.25 * max(d.x, d.y):   # liegende Klappe: hinten anschlagen, hochklappen
        return "dreh", Vector((mitte.x, hi.y, hi.z)), ("X", math.radians(-95)), 0.8
    # stehende Tuer: Griff = am weitesten vorstehende Geometrie (kleinstes y)
    vorn = [v for v in vs if v.y < lo.y + 0.004]
    gx = sum(v.x for v in vorn) / len(vorn)
    griff_rechts = gx > mitte.x + 0.05 * d.x
    griff_links = gx < mitte.x - 0.05 * d.x
    if not (griff_rechts or griff_links):   # kein Griff erkennbar: Anschlag an der Aussenkante (weiter weg von der Blockmitte)
        griff_rechts = abs(lo.x) >= abs(hi.x)
    if griff_rechts:   # Anschlag links, Tuer schwenkt nach vorn (-y)
        return "dreh", Vector((lo.x, lo.y, mitte.z)), ("Z", math.radians(-100)), 0.8
    return "dreh", Vector((hi.x, lo.y, mitte.z)), ("Z", math.radians(100)), 0.8


def _clip(ob, spur, schluessel):
    """Action mit Schluesseln [(zeit_s, wert)] fuer location/rotation als NLA-Spur <spur>."""
    fps = bpy.context.scene.render.fps
    ad = ob.animation_data or ob.animation_data_create()
    act = bpy.data.actions.new(f"{ob.name}_{spur}")
    ad.action = act
    for t, (loc, rot) in schluessel:
        ob.location = loc; ob.rotation_euler = rot
        f = 1 + round(t * fps)   # ganze Bilder: Clip endet exakt auf dem Endwert (BB1-Test 16.12.: Herd schloss nicht ganz)
        ob.keyframe_insert("location", frame=f); ob.keyframe_insert("rotation_euler", frame=f)
    ad.action = None
    tr = ad.nla_tracks.new(); tr.name = spur
    tr.strips.new(spur, 1, act)
    return act


def animieren(teile, block_id):
    """Clips open/close fuer alle beweglichen Knoten (gleiche Spurnamen werden beim Export zu je einer glTF-Animation)."""
    info = {}
    for ob in teile:
        art, piv, ziel, dauer = bewegung(ob, block_id)
        _ursprung(ob, piv)
        ob.rotation_mode = "XYZ"
        l0 = ob.location.copy(); r0 = ob.rotation_euler.copy()
        if art == "schub":
            l1 = l0 + ziel; r1 = r0.copy()
        else:
            l1 = l0.copy(); r1 = r0.copy(); r1["XYZ".index(ziel[0])] += ziel[1]
        _clip(ob, "close", [(0, (l1, r1)), (dauer, (l0, r0))])
        _clip(ob, "open", [(0, (l0, r0)), (dauer, (l1, r1))])   # zuletzt = oberste Spur: Bild 1 zeigt die Ruhelage (zu)
        ob.location = l0; ob.rotation_euler = r0
        info[ob.name] = {"art": art, "dauer_s": dauer}
    return info


def gruppen_markieren(objs):
    """Vor dem Zusammenfuegen (Zustaende): je beweglichem Knoten eine Vertexgruppe gleichen Namens."""
    for o in objs:
        if ist_beweglich(o.name):
            g = o.vertex_groups.new(name=basis(o.name)); g.add(list(range(len(o.data.vertices))), 1.0, "REPLACE")


def trennen(ob):
    """Nach dem Altern: Vertexgruppen tuer_n/schublade_n wieder als eigene Objekte herausloesen."""
    teile = []
    for g in [g.name for g in ob.vertex_groups if ist_beweglich(g.name)]:
        vg = ob.vertex_groups.get(g)
        if vg is None: continue
        bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="DESELECT")
        ob.vertex_groups.active_index = vg.index; bpy.ops.object.vertex_group_select()
        bpy.ops.mesh.separate(type="SELECTED"); bpy.ops.object.mode_set(mode="OBJECT")
        neu = [o for o in bpy.context.selected_objects if o != ob]
        if not neu: continue
        t = neu[0]; t.name = g
        for v in list(t.vertex_groups): t.vertex_groups.remove(v)
        if len(t.data.vertices) < 8: bpy.data.objects.remove(t); continue   # abgebrochen
        teile.append(t)
    for v in list(ob.vertex_groups): ob.vertex_groups.remove(v)
    return teile


def export_gltf(pfad, **kw):
    bpy.ops.export_scene.gltf(filepath=pfad, export_format="GLB", use_selection=True, export_yup=True,
                              export_animations=True, export_animation_mode="NLA_TRACKS", export_force_sampling=True,
                              export_def_bones=False, **kw)
