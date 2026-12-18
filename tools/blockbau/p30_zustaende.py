"""P30 (Block-Bauer 3): Zustands- und Farbvarianten fuer Props aus Poly Haven (CC0) und andere Einzelmodelle.

Master v19 S19/S21/S23 (Block-/POI-Format: Ursprung unten Mitte, Front +Z, 1 Einheit = 1 m).
Lord-Regeln 15./16.12.: je Familie Zustaende heil / verwittert / beschaedigt / zerstoert (+ umgekippt),
Verfall leicht/mittel/stark, keine Rauschwolken-Texturen: Rost und Schmutz kommen aus echten CC0-Scans
(Poly Haven rust_coarse_01, rusty_metal_02) und werden ueber eine Maske (Hohlraum-AO, Kanten, Bodenzone,
grobe Flecken im Objektraum) in die eigene Albedo/ARM-Textur des Modells gebacken.

Aufruf (Blender 5.x als Modul oder blender -b -P):
  python p30_zustaende.py <auftrag.json>
auftrag.json: {"quelle": "<gltf/glb>", "id": "ls_block_...", "aus": "<ordner>", "drehung_z": 0,
               "ziel_dreiecke": 20000, "tex": 2048, "rost": "<ordner mit diff/rough.jpg>",
               "zustaende": ["heil","verwittert","beschaedigt","zerstoert","umgekippt"],
               "farbe": null | [h_verschiebung, s_faktor, v_faktor], "metall_lack": true}
"""
import bpy, bmesh, sys, os, json, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p36_beweglich as BW
from mathutils import Vector, Matrix

OPT = {}   # Auftragsoptionen fuer verwittern (kante: "pointiness" | "bevel")
STUFE = {  # Rostanteil, Schmutz, Delle (m), Neigung (Grad)
    "heil": (0.0, 0.0, 0.0, 0.0),
    "gebraucht": (0.24, 0.45, 0.0, 0.0),    # Lord 16.12. 18:35: auch "heil" sieht benutzt aus (Kanten, Schmutz), nie fabrikneu
    "werkstatt": (0.42, 0.80, 0.0, 0.0),     # heil, aber im Werkstattbetrieb: Kantenabrieb, Schmutz, Staub (Pruefstelle 16.12.)
    "rostig": (0.62, 0.55, 0.0, 0.0),        # Bloecke, die schon im Namen rostig sind (heil_stufe)
    "verwittert": (0.30, 0.40, 0.0, 0.0),
    "beschaedigt": (0.56, 0.60, 0.012, 2.5),
    "zerstoert": (0.74, 0.85, 0.030, 6.0),   # BB1-Befund 16.12.: Rost fleckig an Kanten/Hohlraeumen, nicht flaechig
    "umgekippt": (0.58, 0.60, 0.012, 0.0),
}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 4
    sc.render.bake.margin = 6


KOLL, KOLL_QUELLE = [], [False]


def ruhelage(aktionen=None):
    """Behaelter mit Clips: der Import setzt die erste Animation (close beginnt offen) -> Clip open bei Bild 1 = zu, dann Animation weg."""
    offen = [a for a in (aktionen if aktionen is not None else bpy.data.actions) if a.name.startswith("open")]
    for o in bpy.context.scene.objects:
        ad = o.animation_data
        if not ad or (aktionen is not None and ad.action not in aktionen and not any(s.action in aktionen for t in ad.nla_tracks for s in t.strips)): continue
        for tr in ad.nla_tracks: tr.mute = True
        if offen:
            ad.action = offen[0]
            try:
                if ad.action_slot is None:
                    ad.action_slot = [sl for sl in offen[0].slots if o.name in sl.name_display][0]
            except Exception:
                pass
    bpy.context.scene.frame_set(1)
    for o in bpy.context.scene.objects:
        if o.animation_data:
            mw = o.matrix_world.copy(); o.animation_data_clear(); o.matrix_world = mw


def laden(pfad, drehung_z, knoten=None):
    """knoten: nur diese Netz-Knoten behalten (Poly-Haven-Baukaesten mit mehreren Varianten nebeneinander)."""
    bpy.ops.import_scene.gltf(filepath=pfad)
    ruhelage()
    if knoten:
        for o in [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.split(".")[0] not in knoten]:
            bpy.data.objects.remove(o)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH" and "col" not in o.name.lower()]
    meshes = [o for o in meshes if not o.name.startswith("kq_")]
    KOLL.clear()
    for o in [o for o in bpy.context.scene.objects if o.type == "MESH" and "col" in o.name.lower()]:
        if KOLL_QUELLE[0]:   # Kollision aus dem heilen Modell uebernehmen (Hebebuehne: nur Saeulen, Arme ueberfahrbar)
            mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw; o.name = "kq_" + o.name; KOLL.append(o)
        else:
            bpy.data.objects.remove(o)
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    BW.gruppen_markieren(meshes)   # Behaelter: tuer_n/schublade_n ueberleben das Zusammenfuegen als Vertexgruppen
    for o in meshes:  # Eltern loesen, Welt-Transform behalten
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    if len(meshes) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    for o in list(bpy.context.scene.objects):
        if o != ob and o not in KOLL:
            bpy.data.objects.remove(o)
    ob.rotation_mode = "XYZ"   # glTF-Import setzt Quaternion, sonst wirkt rotation_euler nicht
    ob.rotation_euler[2] += math.radians(drehung_z)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    boden(ob)
    ob.name = "modell"
    return ob


def boden(ob):
    """Ursprung unten Mitte (Blender: Z oben, Front -Y = glTF +Z)."""
    vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
    lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    d = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    ob.data.transform(Matrix.Translation(-d)); ob.matrix_world = Matrix.Identity(4)
    return hi - lo


def dezimieren(ob, ziel):
    n = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    if n > ziel:
        m = ob.modifiers.new("dez", "DECIMATE"); m.ratio = ziel / n
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier=m.name)


def _bild(name, gr, farbe=True):
    im = bpy.data.images.new(name, gr, gr, alpha=False)
    if not farbe:
        im.colorspace_settings.name = "Non-Color"
    return im


def _quellen(mt):
    """Findet Albedo-Bild, ARM-Bild und Normalen-Knoten eines glTF-Import-Materials."""
    nt = mt.node_tree; bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    def von(sock):
        if not sock.is_linked: return None
        n = sock.links[0].from_node
        while n.type not in ("TEX_IMAGE",) and n.inputs and any(i.is_linked for i in n.inputs):
            n = next(i for i in n.inputs if i.is_linked).links[0].from_node
        return n if n.type == "TEX_IMAGE" else None
    return nt, bsdf, von(bsdf.inputs["Base Color"]), von(bsdf.inputs["Roughness"]), bsdf.inputs["Normal"]


def _rost_tex(nt, ordner, datei, skala, farbe=True):
    tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (skala, skala, skala)
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(ordner, datei), check_existing=True)
    if not farbe: t.image.colorspace_settings.name = "Non-Color"
    t.projection = "BOX"; t.projection_blend = 0.25
    nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
    return t


def _uv_kachelt(ob):
    """Eigenbau mit Weltmass-UVs (Kacheln ueber 0..1 hinaus): Backen braucht eine eigene, ueberlappungsfreie UV."""
    uv = ob.data.uv_layers.active
    if uv is None: return False
    import numpy as np
    a = np.empty(len(uv.data) * 2, dtype=np.float32); uv.data.foreach_get("uv", a)
    return bool(len(a)) and (a.min() < -0.02 or a.max() > 1.02)


def _bake_uv(ob):
    orig = ob.data.uv_layers.active.name
    uvb = ob.data.uv_layers.new(name="bake"); ob.data.uv_layers.active = uvb
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.004)
    if OPT.get("uv_je_material") and len(ob.material_slots) > 1:
        # Pruefstelle 16.12. (Saeule pixelig): jedes Material hat ein eigenes Bild, Smart Project packt aber alle Materialien
        # in ein 0..1 -> jedes Bild war zu ~70 % leer. Inseln je Material neu packen, damit jedes Bild voll genutzt wird.
        ts = bpy.context.scene.tool_settings; ts.use_uv_select_sync = True   # ohne UV-Editor: Netzauswahl = UV-Auswahl
        for i in range(len(ob.material_slots)):
            bpy.ops.mesh.select_all(action="DESELECT"); ob.active_material_index = i
            bpy.ops.object.material_slot_select()
            r = bpy.ops.uv.pack_islands(margin=0.004, rotate=True)
            print("UV je Material", i, ob.material_slots[i].name, r)
        bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.object.mode_set(mode="OBJECT")
    ob.data.uv_layers["bake"].active_render = True   # nach Edit-Modus neu holen: alte RNA-Referenz ist frei (Malloc/strdup-Absturz 17.12.)
    return orig


def _quellen_auf_uv(nt, orig):
    """Vorhandene Bildknoten lesen weiter die Original-UV, auch wenn die Back-UV aktiv ist."""
    for n in list(nt.nodes):
        if n.type == "TEX_IMAGE" and not n.inputs["Vector"].is_linked:
            u = nt.nodes.new("ShaderNodeUVMap"); u.uv_map = orig; nt.links.new(u.outputs["UV"], n.inputs["Vector"])
        if n.type == "NORMAL_MAP":
            n.uv_map = orig


def _uv_zusammen(ob, orig, gebacken):
    """Eine UV fuer Godot: gebackene Materialien nutzen die Back-UV, ungebackene (Glas, Lochwand) behalten ihre Original-UV."""
    me = ob.data; uo = me.uv_layers[orig]; ub = me.uv_layers["bake"]
    for f in me.polygons:
        if f.material_index not in gebacken:
            for li in f.loop_indices: ub.data[li].uv = uo.data[li].uv
    me.uv_layers.remove(uo); ub = me.uv_layers["bake"]; ub.name = "UVMap"; me.uv_layers.active = ub; ub.active_render = True


def verwittern(ob, stufe, rost_ordner, gr, seed, hoehe):
    """Backt Rost/Schmutz in neue Albedo- und ARM-Bilder je Material (Emissions-Bake, Cycles)."""
    rost, schmutz = STUFE[stufe][0], STUFE[stufe][1]
    if rost <= 0: return
    rost = min(OPT.get("rost_max", 0.95), rost + OPT.get("rost_extra", {}).get(stufe, 0.0))          # Auftrag: Stufen deutlicher trennen (Pruefstelle 16.12.)
    schmutz = min(1.0, schmutz + OPT.get("schmutz_extra", {}).get(stufe, 0.0))
    bleich = OPT.get("bleichen", {}).get(stufe, 0.0)                              # Lack ausbleichen (UV/Sonne), 0..1
    sc = bpy.context.scene
    kachel = _uv_kachelt(ob) or bool(OPT.get("uv_je_material"))   # eigene Back-UV je Material (Pruefstelle: Texeldichte)
    orig = _bake_uv(ob) if kachel else None
    gebacken = set()
    for si, slot in enumerate(ob.material_slots):
        alt = slot.material
        mt = alt.copy(); mt.name = f"{alt.name}_{stufe}"; slot.material = mt
        nt, bsdf, img_a, img_r, nrm = _quellen(mt)
        if img_a is None and OPT.get("einfarbig_altern") and not bsdf.inputs["Base Color"].is_linked and not bsdf.inputs["Alpha"].is_linked \
                and "glas" not in alt.name.lower() and not alt.name.lower().startswith("schild_") and not any(k in alt.name.lower() for k in OPT.get("ohne", ())):
            # Eigenbau-Material ohne Bild (mat_einfach): Grundfarbe als kleines Bild einhaengen, damit Kanten/Schmutz/Rost mitgebacken werden
            c = bsdf.inputs["Base Color"].default_value
            im = bpy.data.images.new(f"_einfarbig_{mt.name}", 4, 4); im.pixels[:] = [c[0], c[1], c[2], 1.0] * 16
            img_a = nt.nodes.new("ShaderNodeTexImage"); img_a.image = im; nt.links.new(img_a.outputs["Color"], bsdf.inputs["Base Color"])
        if img_a is None or bsdf.inputs["Alpha"].is_linked or "glas" in alt.name.lower() or alt.name.lower().startswith("schild_") \
                or any(k in alt.name.lower() for k in OPT.get("ohne", ())):   # Auftrag "ohne": Scans, die schon alt sind (Reifen), behalten Original-Aufloesung
            # schild_*: Zustandstextur kommt fertig vom Bauskript (p38: Risse, Bruch, fehlende Ziffern), nicht ueberbacken
            # Glas/Lochwand (Alpha) bleibt unveraendert: Backen schreibt ins aktive Bild jedes Materials -> Platzhalterbild aktiv setzen
            dn = nt.nodes.new("ShaderNodeTexImage"); dn.image = _bild(f"_platzhalter_{mt.name}", 8)
            for n in nt.nodes: n.select = False
            nt.nodes.active = dn; dn.select = True; mt["_platzhalter"] = dn.name
            continue
        L = nt.links; N = nt.nodes
        gebacken.add(si)
        if bleich > 0 and OPT.get("bleich_farbe") and OPT.get("bleich_nur", "lack_") in alt.name.lower():
            # Pruefstelle 16.12.: HSV im Linearraum hellt dunkles Rot rosa/orange auf -> stattdessen zur gemessenen Verblassfarbe mischen
            hs = N.new("ShaderNodeMix"); hs.data_type = "RGBA"; hs.blend_type = "MIX"; hs.inputs["Factor"].default_value = bleich
            L.new(img_a.outputs["Color"], hs.inputs[6]); hs.inputs[7].default_value = tuple(OPT["bleich_farbe"]) + (1.0,)
            basis_out = hs.outputs[2]
        elif bleich > 0 and not OPT.get("bleich_farbe"):   # ausgeblichene Basis (alt): entsaettigt, Richtung Orange-Braun
            hs = N.new("ShaderNodeHueSaturation"); hs.inputs["Saturation"].default_value = 1.0 - 0.08 * bleich; hs.inputs["Value"].default_value = 1.0 - 0.12 * bleich; hs.inputs["Hue"].default_value = 0.5 + 0.05 * bleich   # Pruefstelle 16.12.: Rot verblasst ins Braune, nicht ins Rosa
            L.new(img_a.outputs["Color"], hs.inputs["Color"])
            basis_out = hs.outputs["Color"]
        else:
            basis_out = img_a.outputs["Color"]
        if kachel:
            _quellen_auf_uv(nt, orig)
            zn = N.new("ShaderNodeTexImage"); zn.image = _bild(f"{ob.name}_{mt.name}_nrm", gr, farbe=False); mt["_bake_n"] = zn.name
        # Masken: grobe Flecken (Objektraum, Seed), Hohlraum-AO, Kanten (Pointiness), Bodenzone
        tc = N.new("ShaderNodeTexCoord"); mp = N.new("ShaderNodeMapping"); mp.inputs["Location"].default_value = (seed * 3.1, seed * 1.7, seed * 0.9)
        L.new(tc.outputs["Object"], mp.inputs["Vector"])
        nz = N.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 9.0; nz.inputs["Detail"].default_value = 12; nz.inputs["Roughness"].default_value = 0.62
        L.new(mp.outputs["Vector"], nz.inputs["Vector"])
        ao = N.new("ShaderNodeAmbientOcclusion"); ao.samples = 8; ao.inputs["Distance"].default_value = 0.06
        geo = N.new("ShaderNodeNewGeometry")
        # Fleckmaske: Rauschen + Hohlraum + Kante, ueber Rampe hart geschnitten
        add = N.new("ShaderNodeMath"); add.operation = "ADD"
        inv_ao = N.new("ShaderNodeMath"); inv_ao.operation = "SUBTRACT"; inv_ao.inputs[0].default_value = 1.0
        L.new(ao.outputs["AO"], inv_ao.inputs[1])
        kante = N.new("ShaderNodeMath"); kante.operation = "MULTIPLY_ADD"; kante.inputs[1].default_value = 2.8; kante.inputs[2].default_value = -1.32
        if OPT.get("kante") == "bevel":   # Scans mit grossen Flaechen aus wenigen Punkten: Pointiness verschmiert ueber die ganze Flaeche
            bv = N.new("ShaderNodeBevel"); bv.samples = 8; bv.inputs["Radius"].default_value = OPT.get("kante_radius", 0.012)
            dp = N.new("ShaderNodeVectorMath"); dp.operation = "DOT_PRODUCT"; L.new(bv.outputs["Normal"], dp.inputs[0]); L.new(geo.outputs["Normal"], dp.inputs[1])
            kv = N.new("ShaderNodeMath"); kv.operation = "MULTIPLY_ADD"; kv.inputs[1].default_value = -6.0; kv.inputs[2].default_value = 6.0 + 0.47
            L.new(dp.outputs["Value"], kv.inputs[0]); L.new(kv.outputs[0], kante.inputs[0])   # (1-dot)*6 + 0,47 -> flach 0,47 = wie Pointiness 0,5
        else:
            L.new(geo.outputs["Pointiness"], kante.inputs[0])
        # Spielbefund BB1 16.12. (Kuehlschrank weisse Inseln): Hohlraum-AO nur halb gewichtet, sonst liegt die Maske auf ganzen Flaechen
        aoh = N.new("ShaderNodeMath"); aoh.operation = "MULTIPLY"; aoh.inputs[1].default_value = 0.5; L.new(inv_ao.outputs[0], aoh.inputs[0])
        k2 = N.new("ShaderNodeMath"); k2.operation = "ADD"; L.new(aoh.outputs[0], k2.inputs[0]); L.new(kante.outputs[0], k2.inputs[1])
        nzw = N.new("ShaderNodeMath"); nzw.operation = "MULTIPLY"; nzw.inputs[1].default_value = (lambda w: w.get(stufe, 0.45) if isinstance(w, dict) else w)(OPT.get("rausch_gewicht", 0.45))   # Rauschen nur Aufbruch, Kanten/Hohlraeume fuehren
        L.new(nz.outputs["Fac"], nzw.inputs[0]); L.new(nzw.outputs[0], add.inputs[0]); L.new(k2.outputs[0], add.inputs[1])
        if OPT.get("rand_fein"):   # Pruefstelle 16.12.: Abplatzer mit ausgefransten Raendern (feines Rauschen auf die Schwelle)
            nzf = N.new("ShaderNodeTexNoise"); nzf.inputs["Scale"].default_value = 70.0; nzf.inputs["Detail"].default_value = 6; nzf.inputs["Roughness"].default_value = 0.7
            L.new(mp.outputs["Vector"], nzf.inputs["Vector"])
            nff = N.new("ShaderNodeMath"); nff.operation = "MULTIPLY_ADD"; nff.inputs[1].default_value = OPT["rand_fein"]; nff.inputs[2].default_value = -0.5 * OPT["rand_fein"]
            L.new(nzf.outputs["Fac"], nff.inputs[0])
            add2 = N.new("ShaderNodeMath"); add2.operation = "ADD"; L.new(nff.outputs[0], add2.inputs[0]); L.new(add.outputs[0], add2.inputs[1]); add = add2
        if OPT.get("rost_fuss"):   # BB1 1812b: Rost geht vom Fuss aus (Verlauf nach oben) statt Fleckenkachel
            sfz = N.new("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], sfz.inputs[0])
            fz = N.new("ShaderNodeMapRange"); fz.inputs["From Min"].default_value = 0.0; fz.inputs["From Max"].default_value = max(0.12, hoehe * 0.40)
            fz.inputs["To Min"].default_value = (lambda w: w.get(stufe, 0.0) if isinstance(w, dict) else w)(OPT["rost_fuss"]); fz.inputs["To Max"].default_value = 0.0
            L.new(sfz.outputs["Z"], fz.inputs["Value"])
            add3 = N.new("ShaderNodeMath"); add3.operation = "ADD"; L.new(fz.outputs[0], add3.inputs[0]); L.new(add.outputs[0], add3.inputs[1]); add = add3
        hell = N.new("ShaderNodeRGBToBW"); L.new(img_a.outputs["Color"], hell.inputs[0])
        if OPT.get("hell_max"):   # dunkles Signalrot hat Luminanz ~0,05 und galt halb als Gummi -> hellsten Kanal nehmen
            spc = N.new("ShaderNodeSeparateColor"); L.new(img_a.outputs["Color"], spc.inputs[0])
            m1 = N.new("ShaderNodeMath"); m1.operation = "MAXIMUM"; L.new(spc.outputs[0], m1.inputs[0]); L.new(spc.outputs[1], m1.inputs[1])
            m2 = N.new("ShaderNodeMath"); m2.operation = "MAXIMUM"; L.new(m1.outputs[0], m2.inputs[0]); L.new(spc.outputs[2], m2.inputs[1])
            hell = m2
        gummi = N.new("ShaderNodeMapRange"); gummi.inputs["From Min"].default_value = 0.025; gummi.inputs["From Max"].default_value = 0.07
        L.new(hell.outputs[0], gummi.inputs["Value"])
        addg = N.new("ShaderNodeMath"); addg.operation = "MULTIPLY"; L.new(add.outputs[0], addg.inputs[0]); L.new(gummi.outputs[0], addg.inputs[1])
        rp = N.new("ShaderNodeValToRGB"); L.new(addg.outputs[0], rp.inputs["Fac"])
        rp.color_ramp.elements[0].position = 1.15 - rost * 0.75; rp.color_ramp.elements[1].position = rp.color_ramp.elements[0].position + 0.10
        # Bodenzone: Schmutz/Staub von unten (Spritzwasser) und Staub oben auf Flaechen (Normal Z)
        sep = N.new("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], sep.inputs[0])
        bz = N.new("ShaderNodeMapRange"); bz.inputs["From Min"].default_value = 0.0; bz.inputs["From Max"].default_value = max(0.15, hoehe * 0.22)
        bz.inputs["To Min"].default_value = schmutz; bz.inputs["To Max"].default_value = 0.0
        L.new(sep.outputs["Z"], bz.inputs["Value"])
        sn = N.new("ShaderNodeSeparateXYZ"); L.new(geo.outputs["Normal"], sn.inputs[0])
        oben = N.new("ShaderNodeMapRange"); oben.inputs["From Min"].default_value = 0.6; oben.inputs["From Max"].default_value = 1.0
        oben.inputs["To Min"].default_value = 0.0; oben.inputs["To Max"].default_value = schmutz * 0.7
        L.new(sn.outputs["Z"], oben.inputs["Value"])
        dmx0 = N.new("ShaderNodeMath"); dmx0.operation = "MAXIMUM"; L.new(bz.outputs[0], dmx0.inputs[0]); L.new(oben.outputs[0], dmx0.inputs[1])
        hohl = N.new("ShaderNodeMath"); hohl.operation = "MULTIPLY"; hohl.inputs[1].default_value = schmutz * 1.4; L.new(inv_ao.outputs[0], hohl.inputs[0])   # Schmutz in Vertiefungen
        dmx = N.new("ShaderNodeMath"); dmx.operation = "MAXIMUM"; L.new(dmx0.outputs[0], dmx.inputs[0]); L.new(hohl.outputs[0], dmx.inputs[1])
        # Schmutz bricht ueber zweites Rauschen auf (keine glatten Verlaeufe)
        nz2 = N.new("ShaderNodeTexNoise"); nz2.inputs["Scale"].default_value = 18; nz2.inputs["Detail"].default_value = 8
        L.new(mp.outputs["Vector"], nz2.inputs["Vector"])
        dm = N.new("ShaderNodeMath"); dm.operation = "MULTIPLY"; L.new(dmx.outputs[0], dm.inputs[0]); L.new(nz2.outputs["Fac"], dm.inputs[1])
        dm2 = N.new("ShaderNodeMath"); dm2.operation = "MULTIPLY"; dm2.inputs[1].default_value = 1.6; dm2.use_clamp = True; L.new(dm.outputs[0], dm2.inputs[0])
        # Rost aus Scan, Box-Projektion im Objektraum (Weltmass 1 Kachel = 0,5 m)
        rt = _rost_tex(nt, rost_ordner, "diff.jpg", 2.0)
        rr = _rost_tex(nt, rost_ordner, "rough.jpg", 2.0, farbe=False)
        mixc = N.new("ShaderNodeMix"); mixc.data_type = "RGBA"; mixc.blend_type = "MIX"
        L.new(rp.outputs["Color"], mixc.inputs["Factor"]); L.new(basis_out, mixc.inputs[6])
        rostbar = not any(k in alt.name.lower() for k in ("holz", "wood", "plywood", "multiplex", "buche", "eiche", "dekor", "laminat", "kunststoff", "plastic", "gummi", "rubber", "tyre", "tire", "reifen", "matte", "schild_", "beton", "akzent", "verbund"))
        if rostbar:
            # Rost dunkelbraun statt orange; davor abgeplatzter Lack mit grauer Grundierung (breiterer Rand um den Rost)
            rd = N.new("ShaderNodeMix"); rd.data_type = "RGBA"; rd.blend_type = "MULTIPLY"; rd.inputs["Factor"].default_value = 1.0
            L.new(rt.outputs["Color"], rd.inputs[6]); rd.inputs[7].default_value = (*OPT.get("rost_ton", (0.42, 0.31, 0.24)), 1.0)   # dunkelbraun (BB1: Lagerwagen zu orange)
            L.new(rd.outputs[2], mixc.inputs[7])
            rp2 = N.new("ShaderNodeValToRGB"); L.new(addg.outputs[0], rp2.inputs["Fac"])
            rp2.color_ramp.elements[0].position = max(0.0, rp.color_ramp.elements[0].position - OPT.get("grundierung_band", 0.025)); rp2.color_ramp.elements[1].position = rp2.color_ramp.elements[0].position + 0.02
            prim = N.new("ShaderNodeMix"); prim.data_type = "RGBA"; prim.blend_type = "MIX"
            blank_metall = any(k in alt.name.lower() for k in ("stahl", "guss", "chrom", "zink", "verzinkt", "alu", "messing", "blank"))
            if blank_metall: prim.inputs["Factor"].default_value = 0.0   # Pruefstelle 16.12.: keine helle Grundierung auf blankem Stahl/Guss
            else: L.new(rp2.outputs["Color"], prim.inputs["Factor"])
            L.new(basis_out, prim.inputs[6]); prim.inputs[7].default_value = tuple(OPT.get("grundierung", (0.05, 0.045, 0.04))) + (1.0,)   # Grundierung dunkelgrau (linear; 0,13 wirkte im Spiel weiss-fleckig)
            L.new(prim.outputs[2], mixc.inputs[6])
        else:   # Holz/Kunststoff rosten nicht: vergraut, nachgedunkelt, ausgeblichen statt Rost
            alt_f = N.new("ShaderNodeMix"); alt_f.data_type = "RGBA"; alt_f.blend_type = "MULTIPLY"; alt_f.inputs["Factor"].default_value = 1.0
            L.new(basis_out, alt_f.inputs[6]); alt_f.inputs[7].default_value = (0.62, 0.58, 0.54, 1.0)
            grau = N.new("ShaderNodeHueSaturation"); grau.inputs["Saturation"].default_value = 0.55
            L.new(alt_f.outputs[2], grau.inputs["Color"]); L.new(grau.outputs["Color"], mixc.inputs[7])
        dirt = N.new("ShaderNodeMix"); dirt.data_type = "RGBA"; dirt.blend_type = "MULTIPLY"
        dirt.inputs[7].default_value = (0.42, 0.36, 0.29, 1.0)
        L.new(dm2.outputs[0], dirt.inputs["Factor"]); L.new(mixc.outputs[2], dirt.inputs[6])
        # ARM: R=AO (Original), G=Rauheit (Rost rau), B=Metall (Rost nicht metallisch)
        if img_r is not None:
            sp = N.new("ShaderNodeSeparateColor"); L.new(img_r.outputs["Color"], sp.inputs[0])
            ao_o, ro_o, me_o = sp.outputs[0], sp.outputs[1], sp.outputs[2]
            # 18.12. (BB1 1812b: Werkbank-Beine blau = Himmel gespiegelt): Metall/Rauheit so nehmen, wie sie am BSDF ankommen
            # (glTF-Import multipliert Kanal B mit metallicFactor); roher Kanal B machte Lack/Graustahl ~0,75 metallisch.
            for nm_, ziel in (("Metallic", "me"), ("Roughness", "ro")):
                si = bsdf.inputs[nm_]
                if si.is_linked:
                    if ziel == "me": me_o = si.links[0].from_socket
                    else: ro_o = si.links[0].from_socket
                elif ziel == "me":
                    v3 = N.new("ShaderNodeValue"); v3.outputs[0].default_value = si.default_value; me_o = v3.outputs[0]
        else:
            v = N.new("ShaderNodeValue"); v.outputs[0].default_value = 1.0; ao_o = v.outputs[0]
            v2 = N.new("ShaderNodeValue"); v2.outputs[0].default_value = bsdf.inputs["Roughness"].default_value; ro_o = v2.outputs[0]
            v3 = N.new("ShaderNodeValue"); v3.outputs[0].default_value = bsdf.inputs["Metallic"].default_value; me_o = v3.outputs[0]
        rmix = N.new("ShaderNodeMix"); rmix.data_type = "FLOAT"; L.new(rp.outputs["Color"], rmix.inputs["Factor"]); L.new(ro_o, rmix.inputs[2]); L.new(rr.outputs["Color"], rmix.inputs[3])
        rmx2 = N.new("ShaderNodeMath"); rmx2.operation = "MAXIMUM"; L.new(rmix.outputs[0], rmx2.inputs[0]); L.new(dm2.outputs[0], rmx2.inputs[1])
        mmix = N.new("ShaderNodeMix"); mmix.data_type = "FLOAT"; L.new(rp.outputs["Color"], mmix.inputs["Factor"]); L.new(me_o, mmix.inputs[2]); mmix.inputs[3].default_value = 0.0
        comb = N.new("ShaderNodeCombineColor"); L.new(ao_o, comb.inputs[0]); L.new(rmx2.outputs[0], comb.inputs[1]); L.new(mmix.outputs[0], comb.inputs[2])
        out = next(n for n in N if n.type == "OUTPUT_MATERIAL")
        em = N.new("ShaderNodeEmission")
        grm = gr // 2 if img_a.image and img_a.image.name.startswith("_einfarbig_") else gr   # Eigenbau-Einfarbmaterial: halbe Aufloesung reicht
        ziel_a = N.new("ShaderNodeTexImage"); ziel_a.image = _bild(f"{ob.name}_{mt.name}_alb", grm)
        ziel_r = N.new("ShaderNodeTexImage"); ziel_r.image = _bild(f"{ob.name}_{mt.name}_arm", grm, farbe=False)
        mt["_bake"] = (ziel_a.name, ziel_r.name, mixc.name, dirt.name, comb.name, em.name, bsdf.name, out.name)
    # zwei Bake-Durchgaenge ueber alle Materialien
    for pas in (0, 1):
        for slot in ob.material_slots:
            mt = slot.material
            if "_bake" not in mt: continue
            za, zr, mixc, dirt, comb, em, bsdf, out = mt["_bake"]; N = mt.node_tree.nodes; L = mt.node_tree.links
            quelle = N[dirt].outputs[2] if pas == 0 else N[comb].outputs[0]
            L.new(quelle, N[em].inputs["Color"]); L.new(N[em].outputs[0], N[out].inputs["Surface"])
            for n in N: n.select = False
            N.active = N[za if pas == 0 else zr]; N.active.select = True
        bpy.context.view_layer.objects.active = ob; ob.select_set(True)
        bpy.ops.object.bake(type="EMIT", use_clear=True, margin=6)
    if kachel:   # Normalen (inkl. Normal-Map der Kachel) in die Back-UV
        for slot in ob.material_slots:
            mt = slot.material
            if "_bake_n" not in mt: continue
            za, zr, mixc, dirt, comb, em, bsdf, out = mt["_bake"]; N = mt.node_tree.nodes
            mt.node_tree.links.new(N[bsdf].outputs[0], N[out].inputs["Surface"])
            for n in N: n.select = False
            N.active = N[mt["_bake_n"]]; N.active.select = True
        bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT", use_clear=True, margin=6)
    # Material wieder auf PBR schalten, gebackene Bilder einhaengen
    for slot in ob.material_slots:
        mt = slot.material
        if "_bake" not in mt: continue
        za, zr, mixc, dirt, comb, em, bsdf, out = mt["_bake"]; N = mt.node_tree.nodes; L = mt.node_tree.links
        B = N[bsdf]; L.new(B.outputs[0], N[out].inputs["Surface"])
        for n in [n for n in N if n.type not in ("BSDF_PRINCIPLED", "OUTPUT_MATERIAL", "NORMAL_MAP") and n.name not in (za, zr, mt.get("_bake_n"))
                  and not (n.type == "TEX_IMAGE" and n.outputs["Color"].is_linked and any(l.to_node.type == "NORMAL_MAP" for l in n.outputs["Color"].links))]:
            N.remove(n)
        L.new(N[za].outputs["Color"], B.inputs["Base Color"])
        sp = N.new("ShaderNodeSeparateColor"); L.new(N[zr].outputs["Color"], sp.inputs[0])
        L.new(sp.outputs[1], B.inputs["Roughness"]); L.new(sp.outputs[2], B.inputs["Metallic"])
        if "_bake_n" in mt:
            zn = mt["_bake_n"]
            for n in [n for n in N if n.type in ("NORMAL_MAP", "TEX_IMAGE") and n.name not in (za, zr, zn)]: N.remove(n)
            nm = N.new("ShaderNodeNormalMap"); nm.uv_map = "UVMap" if not kachel else "bake"
            L.new(N[zn].outputs["Color"], nm.inputs["Color"]); L.new(nm.outputs["Normal"], B.inputs["Normal"])
            del mt["_bake_n"]
        del mt["_bake"]
    for slot in ob.material_slots:
        mt = slot.material
        if "_platzhalter" in mt:
            n = mt.node_tree.nodes.get(mt["_platzhalter"])
            if n: bpy.data.images.remove(n.image); mt.node_tree.nodes.remove(n)
            del mt["_platzhalter"]
    if kachel:
        _uv_zusammen(ob, orig, gebacken)
        for slot in ob.material_slots:
            for n in slot.material.node_tree.nodes:
                if n.type == "NORMAL_MAP" and n.uv_map == "bake": n.uv_map = "UVMap"


def dellen(ob, staerke, seed, faktor=1.0):
    """Keine Flaechen-Verschiebung (duenne Teile wie Kabel wuerden aufgeblasen); zerstoert = Verbiegen um die Hochachse."""
    if staerke < 0.02: return
    rnd = random.Random(seed)
    m = ob.modifiers.new("biegen", "SIMPLE_DEFORM"); m.deform_method = "BEND"; m.deform_axis = "X" if rnd.random() < 0.5 else "Y"
    m.angle = math.radians(rnd.uniform(10, 16)) * rnd.choice((1, -1)) * faktor   # Moebel (Theke/Regal/Kuehlschrank) faktor < 1: Korpus bricht eher, als dass er sich biegt
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier=m.name)
    # gestaucht/eingedrueckt: Verjuengung zu einer Seite (wie getreten/ueberfahren)
    t = ob.modifiers.new("stauchen", "SIMPLE_DEFORM"); t.deform_method = "TAPER"; t.deform_axis = rnd.choice(("X", "Y")); t.factor = rnd.uniform(0.12, 0.2) * rnd.choice((1, -1)) * faktor
    bpy.ops.object.modifier_apply(modifier=t.name)
    ob.scale = (1, 1, rnd.uniform(0.9, 0.95)); bpy.ops.object.transform_apply(scale=True)


def teile_abbrechen(ob, weg, fallen, seed):
    """Lose Kleinteile (Griffe, Hebel, Deckel) entfernen oder abgebrochen auf den Boden legen.
    Nur Teile < 12 % der Gesamtgroesse; der Hauptkoerper bleibt."""
    if weg <= 0 and fallen <= 0: return ob
    rnd = random.Random(seed)
    bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.separate(type="LOOSE"); bpy.ops.object.mode_set(mode="OBJECT")
    teile = [o for o in bpy.context.selected_objects]
    gross = max(ob.dimensions)
    behalten = []
    if len(teile) > 400:   # sehr viele Einzelteile (Schrauben): nur die 400 groessten betrachten, Rest bleibt
        teile.sort(key=lambda o: -len(o.data.vertices))
    for k, t in enumerate(teile):
        if k >= 400 or max(t.dimensions) > 0.12 * gross * 2.5 or len(teile) < 3:
            behalten.append(t); continue
        r = rnd.random()
        if r < weg:
            bpy.data.objects.remove(t); continue
        if r < weg + fallen:
            t.rotation_mode = "XYZ"
            mw = t.matrix_world.copy()
            vs = [mw @ v.co for v in t.data.vertices]
            z0 = min(v.z for v in vs)
            t.location.z -= z0; t.location.x += rnd.uniform(-0.12, 0.12); t.location.y += rnd.uniform(-0.12, 0.12)
        behalten.append(t)
    bpy.ops.object.select_all(action="DESELECT")
    for t in behalten: t.select_set(True)
    bpy.context.view_layer.objects.active = behalten[0]
    if len(behalten) > 1: bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = "modell"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob


def neigen(ob, grad, seed, umkippen=False):
    rnd = random.Random(seed)
    if umkippen:
        ob.rotation_euler = (math.radians(90 * rnd.choice((1, -1))), 0, math.radians(rnd.uniform(-12, 12)))
    elif grad > 0:
        ob.rotation_euler = (math.radians(rnd.uniform(-grad, grad)), math.radians(rnd.uniform(-grad, grad)), math.radians(rnd.uniform(-4, 4)))
    else:
        return
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    boden(ob)


def farbvariante(ob, farbe):
    """Lackfarbe tauschen: Hue/Sat/Val auf die Albedo (nur Pixel mit Saettigung > 0,18 = Lack, Metall/Gummi bleiben)."""
    if not farbe: return
    import numpy as np, colorsys
    for slot in ob.material_slots:
        mt = slot.material.copy(); slot.material = mt
        nt, bsdf, img_a, _, _ = _quellen(mt)
        if img_a is None: continue
        im = img_a.image.copy(); w, h = im.size
        px = np.array(im.pixels[:], dtype=np.float32).reshape(-1, 4)
        rgb = px[:, :3]; mx = rgb.max(1); mn = rgb.min(1); sat = np.where(mx > 1e-4, (mx - mn) / np.maximum(mx, 1e-4), 0)
        # Hue-Drehung als Matrix im YIQ-Raum, nur auf lackierte Pixel
        th = math.radians(farbe[0]); c, s = math.cos(th), math.sin(th)
        T = np.array([[0.299, 0.587, 0.114], [0.596, -0.274, -0.322], [0.211, -0.523, 0.312]], np.float32)
        R = np.array([[1, 0, 0], [0, c, -s], [0, s, c]], np.float32) @ np.diag([farbe[2], farbe[1], farbe[1]]).astype(np.float32)
        M = np.linalg.inv(T) @ R @ T
        neu = np.clip(rgb @ M.T, 0, 1)
        w8 = np.clip((sat - 0.12) / 0.12, 0, 1)[:, None]
        px[:, :3] = rgb * (1 - w8) + neu * w8
        im.pixels[:] = px.ravel(); img_a.image = im


def kollision(ob, name):
    me = ob.data.copy(); bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.convex_hull(bm, input=bm.verts)
    bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-convcolonly", me); bpy.context.scene.collection.objects.link(co)
    co.data.materials.clear()
    co.matrix_world = ob.matrix_world.copy()   # Huelle in Objektkoordinaten -> gleiche Lage wie das Netz (Wucht v5: Huelle lag 13 cm versetzt)
    m = co.modifiers.new("d", "DECIMATE"); m.ratio = min(1.0, 180 / max(1, len(me.polygons)))
    bpy.context.view_layer.objects.active = co; bpy.ops.object.modifier_apply(modifier=m.name)
    return co


def exportieren(ob, block_id, aus, beweglich=True):
    """beweglich: Tueren/Schubladen wieder als Knoten mit Clips open/close (Knotenregel); zerstoert/umgekippt bleiben starr."""
    root = bpy.data.objects.new(block_id, None); bpy.context.scene.collection.objects.link(root)
    vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
    masse = [max(v.x for v in vs) - min(v.x for v in vs), max(v.z for v in vs) - min(v.z for v in vs), max(v.y for v in vs) - min(v.y for v in vs)]
    if KOLL:
        for i, k in enumerate(KOLL):
            k.name = f"{block_id}_{i}-colonly"; mw = k.matrix_world.copy(); k.parent = root; k.matrix_world = mw
        co = KOLL[0]; extra = KOLL[1:]
    else:
        co = kollision(ob, block_id); co.parent = root; extra = []
    teile = BW.trennen(ob) if beweglich else []
    if not beweglich:
        for v in list(ob.vertex_groups): ob.vertex_groups.remove(v)
    ob.name = block_id + "_mesh"; ob.parent = root
    for t in teile: t.parent = root
    info = BW.animieren(teile, block_id) if teile else {}
    bpy.ops.object.select_all(action="DESELECT")
    for o in [root, ob, co] + teile + extra: o.select_set(True)
    pfad = os.path.join(aus, block_id + ".glb")
    BW.export_gltf(pfad, export_image_format="AUTO", export_apply=True)   # AUTO: Alpha (Glas/Lochwand) bleibt; JPEG erst in p30_verkleinern
    for o in [root, co] + teile + extra: bpy.data.objects.remove(o)
    KOLL.clear()
    return pfad, [round(x, 3) for x in masse], sorted(info)


def massstab(ob, skala, zellen):
    """skala: Quelle in anderer Einheit (Poly Haven steel_frame_shelves_01 = Dezimeter); zellen [B,H,T]: heiler Block passt
    gleichmaessig verkleinert in ganze Zellen (Blockraster, z. B. Regal 2,14 m -> 2 Bloecke)."""
    f = skala
    if zellen:
        d = (ob.dimensions.x * skala, ob.dimensions.z * skala, ob.dimensions.y * skala)
        f *= min(1.0, *[z / max(x, 1e-6) for z, x in zip(zellen, d)])
    if abs(f - 1.0) > 1e-4:
        ob.scale = (f, f, f); bpy.context.view_layer.objects.active = ob; bpy.ops.object.transform_apply(scale=True); boden(ob)


def raster_halten(ob, fp):
    """Zustaende bleiben in den Zellen des heilen Blocks (Blockraster): Ueberstand durch Neigen/Verbiegen/Fallteile wird
    auf die Zellen fp=(x,y,z) in Metern zurueckskaliert, Mitte unten bleibt."""
    sx = fp[0] / ob.dimensions.x if ob.dimensions.x > fp[0] + 0.005 else 1.0
    sy = fp[1] / ob.dimensions.y if ob.dimensions.y > fp[1] + 0.005 else 1.0
    sz = fp[2] / ob.dimensions.z if len(fp) > 2 and ob.dimensions.z > fp[2] + 0.005 else 1.0
    if sx < 1 or sy < 1 or sz < 1:
        ob.scale = (sx, sy, sz); bpy.context.view_layer.objects.active = ob; bpy.ops.object.transform_apply(scale=True); boden(ob)


def bilder_verkleinern(ob, gr):
    for slot in ob.material_slots:
        for n in slot.material.node_tree.nodes:
            if n.type == "TEX_IMAGE" and n.image and max(n.image.size) > gr:
                n.image.scale(gr, gr)


def main(auftrag):
    a = json.load(open(auftrag))
    os.makedirs(a["aus"], exist_ok=True)
    ergebnis = {}
    for i, z in enumerate(a.get("zustaende", ["heil", "verwittert", "beschaedigt", "zerstoert"])):
        reset()
        KOLL_QUELLE[0] = bool(a.get("kollision_quelle")); OPT["kante"] = a.get("kante", "pointiness"); [OPT.__setitem__(k, a[k]) if k in a else OPT.pop(k, None) for k in ("kante_radius", "rausch_gewicht", "rand_fein", "grundierung", "grundierung_band", "bleich_farbe", "bleich_nur", "hell_max", "rost_max", "uv_je_material", "rost_ton")]; OPT["ohne"] = tuple(a.get("ohne", ()))
        OPT["rost_extra"] = a.get("rost_extra", {}); OPT["schmutz_extra"] = a.get("schmutz_extra", {}); OPT["bleichen"] = a.get("bleichen", {}); OPT["einfarbig_altern"] = a.get("einfarbig_altern", False)
        ob = laden(a["quelle"], a.get("drehung_z", 0), a.get("knoten"))
        massstab(ob, a.get("skala", 1.0), a.get("zellen"))
        dezimieren(ob, a.get("ziel_dreiecke", 20000))
        bilder_verkleinern(ob, a.get("tex", 2048))
        farbvariante(ob, a.get("farbe"))
        hoehe = ob.dimensions.z
        fp = [max(1.0, math.ceil(d - 0.03)) for d in (ob.dimensions.x, ob.dimensions.y, ob.dimensions.z)]   # Zellen des heilen Blocks
        seed = a.get("seed", 7) + i * 13
        if z == "heil" and a.get("heil_stufe"):
            verwittern(ob, a["heil_stufe"], a["rost"], a.get("tex", 2048), seed, hoehe)
        elif z == "heil" and a.get("heil_gebraucht"):
            verwittern(ob, "gebraucht", a["rost"], a.get("tex", 2048), seed, hoehe)
        else:
            verwittern(ob, z, a["rost"], a.get("tex", 2048) if z != "heil" else 0, seed, hoehe)
        dellen(ob, STUFE[z][2], seed, a.get("dellen", 1.0))
        fa = a.get("abbrechen", 1.0)   # 0 = keine Teile abbrechen (runde Kanten zerfallen sonst in Einzelstuecke)
        ob = teile_abbrechen(ob, {"beschaedigt": 0.15, "zerstoert": 0.45, "umgekippt": 0.10}.get(z, 0) * fa, {"zerstoert": 0.30}.get(z, 0) * fa, seed)
        neigen(ob, STUFE[z][3] * a.get("neigen", 1.0), seed, umkippen=(z == "umgekippt"))
        if z != "umgekippt": raster_halten(ob, fp)
        if a.get("z_versatz"):   # haengende Bloecke (Deckenleuchten): Unterkante wie im heilen Block, nicht auf den Zellboden
            ob.data.transform(Matrix.Translation((0, 0, a["z_versatz"])))
        bid = a["id"] + ("" if z == "heil" else "_" + z)
        pfad, masse, knoten = exportieren(ob, bid, a["aus"], beweglich=z in ("heil", "verwittert", "beschaedigt"))
        ergebnis[bid] = {"pfad": pfad, "masse_m": masse, "zustand": z}
        if knoten: ergebnis[bid]["beweglich"] = knoten
        print("FERTIG", bid, masse)
    json.dump(ergebnis, open(os.path.join(a["aus"], a.get("ergebnis_name", a["id"] + "_ergebnis.json")), "w"), indent=1)


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    main(argv[0])
