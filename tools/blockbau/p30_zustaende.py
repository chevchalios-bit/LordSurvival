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
from mathutils import Vector, Matrix

STUFE = {  # Rostanteil, Schmutz, Delle (m), Neigung (Grad)
    "heil": (0.0, 0.0, 0.0, 0.0),
    "verwittert": (0.30, 0.40, 0.0, 0.0),
    "beschaedigt": (0.58, 0.60, 0.012, 2.5),
    "zerstoert": (0.88, 0.85, 0.030, 6.0),
    "umgekippt": (0.58, 0.60, 0.012, 0.0),
}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 4
    sc.render.bake.margin = 6


def laden(pfad, drehung_z):
    bpy.ops.import_scene.gltf(filepath=pfad)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH" and "col" not in o.name.lower()]
    for o in [o for o in bpy.context.scene.objects if o.type == "MESH" and "col" in o.name.lower()]:
        bpy.data.objects.remove(o)
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    for o in meshes:  # Eltern loesen, Welt-Transform behalten
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    if len(meshes) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    for o in list(bpy.context.scene.objects):
        if o != ob:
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


def verwittern(ob, stufe, rost_ordner, gr, seed, hoehe):
    """Backt Rost/Schmutz in neue Albedo- und ARM-Bilder je Material (Emissions-Bake, Cycles)."""
    rost, schmutz = STUFE[stufe][0], STUFE[stufe][1]
    if rost <= 0: return
    sc = bpy.context.scene
    for slot in ob.material_slots:
        alt = slot.material
        mt = alt.copy(); mt.name = f"{alt.name}_{stufe}"; slot.material = mt
        nt, bsdf, img_a, img_r, nrm = _quellen(mt)
        if img_a is None:
            continue
        L = nt.links; N = nt.nodes
        # Masken: grobe Flecken (Objektraum, Seed), Hohlraum-AO, Kanten (Pointiness), Bodenzone
        tc = N.new("ShaderNodeTexCoord"); mp = N.new("ShaderNodeMapping"); mp.inputs["Location"].default_value = (seed * 3.1, seed * 1.7, seed * 0.9)
        L.new(tc.outputs["Object"], mp.inputs["Vector"])
        nz = N.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 4.5; nz.inputs["Detail"].default_value = 12; nz.inputs["Roughness"].default_value = 0.62
        L.new(mp.outputs["Vector"], nz.inputs["Vector"])
        ao = N.new("ShaderNodeAmbientOcclusion"); ao.samples = 8; ao.inputs["Distance"].default_value = 0.06
        geo = N.new("ShaderNodeNewGeometry")
        # Fleckmaske: Rauschen + Hohlraum + Kante, ueber Rampe hart geschnitten
        add = N.new("ShaderNodeMath"); add.operation = "ADD"
        inv_ao = N.new("ShaderNodeMath"); inv_ao.operation = "SUBTRACT"; inv_ao.inputs[0].default_value = 1.0
        L.new(ao.outputs["AO"], inv_ao.inputs[1])
        kante = N.new("ShaderNodeMath"); kante.operation = "MULTIPLY_ADD"; kante.inputs[1].default_value = 2.2; kante.inputs[2].default_value = -1.05
        L.new(geo.outputs["Pointiness"], kante.inputs[0])
        k2 = N.new("ShaderNodeMath"); k2.operation = "ADD"; L.new(inv_ao.outputs[0], k2.inputs[0]); L.new(kante.outputs[0], k2.inputs[1])
        L.new(nz.outputs["Fac"], add.inputs[0]); L.new(k2.outputs[0], add.inputs[1])
        hell = N.new("ShaderNodeRGBToBW"); L.new(img_a.outputs["Color"], hell.inputs[0])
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
        dmx = N.new("ShaderNodeMath"); dmx.operation = "MAXIMUM"; L.new(bz.outputs[0], dmx.inputs[0]); L.new(oben.outputs[0], dmx.inputs[1])
        # Schmutz bricht ueber zweites Rauschen auf (keine glatten Verlaeufe)
        nz2 = N.new("ShaderNodeTexNoise"); nz2.inputs["Scale"].default_value = 18; nz2.inputs["Detail"].default_value = 8
        L.new(mp.outputs["Vector"], nz2.inputs["Vector"])
        dm = N.new("ShaderNodeMath"); dm.operation = "MULTIPLY"; L.new(dmx.outputs[0], dm.inputs[0]); L.new(nz2.outputs["Fac"], dm.inputs[1])
        dm2 = N.new("ShaderNodeMath"); dm2.operation = "MULTIPLY"; dm2.inputs[1].default_value = 1.6; dm2.use_clamp = True; L.new(dm.outputs[0], dm2.inputs[0])
        # Rost aus Scan, Box-Projektion im Objektraum (Weltmass 1 Kachel = 0,5 m)
        rt = _rost_tex(nt, rost_ordner, "diff.jpg", 2.0)
        rr = _rost_tex(nt, rost_ordner, "rough.jpg", 2.0, farbe=False)
        mixc = N.new("ShaderNodeMix"); mixc.data_type = "RGBA"; mixc.blend_type = "MIX"
        L.new(rp.outputs["Color"], mixc.inputs["Factor"]); L.new(img_a.outputs["Color"], mixc.inputs[6]); L.new(rt.outputs["Color"], mixc.inputs[7])
        dirt = N.new("ShaderNodeMix"); dirt.data_type = "RGBA"; dirt.blend_type = "MULTIPLY"
        dirt.inputs[7].default_value = (0.42, 0.36, 0.29, 1.0)
        L.new(dm2.outputs[0], dirt.inputs["Factor"]); L.new(mixc.outputs[2], dirt.inputs[6])
        # ARM: R=AO (Original), G=Rauheit (Rost rau), B=Metall (Rost nicht metallisch)
        if img_r is not None:
            sp = N.new("ShaderNodeSeparateColor"); L.new(img_r.outputs["Color"], sp.inputs[0])
            ao_o, ro_o, me_o = sp.outputs[0], sp.outputs[1], sp.outputs[2]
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
        ziel_a = N.new("ShaderNodeTexImage"); ziel_a.image = _bild(f"{ob.name}_{mt.name}_alb", gr)
        ziel_r = N.new("ShaderNodeTexImage"); ziel_r.image = _bild(f"{ob.name}_{mt.name}_arm", gr, farbe=False)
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
    # Material wieder auf PBR schalten, gebackene Bilder einhaengen
    for slot in ob.material_slots:
        mt = slot.material
        if "_bake" not in mt: continue
        za, zr, mixc, dirt, comb, em, bsdf, out = mt["_bake"]; N = mt.node_tree.nodes; L = mt.node_tree.links
        B = N[bsdf]; L.new(B.outputs[0], N[out].inputs["Surface"])
        for n in [n for n in N if n.type not in ("BSDF_PRINCIPLED", "OUTPUT_MATERIAL", "NORMAL_MAP") and n.name not in (za, zr)
                  and not (n.type == "TEX_IMAGE" and n.outputs["Color"].is_linked and any(l.to_node.type == "NORMAL_MAP" for l in n.outputs["Color"].links))]:
            N.remove(n)
        L.new(N[za].outputs["Color"], B.inputs["Base Color"])
        sp = N.new("ShaderNodeSeparateColor"); L.new(N[zr].outputs["Color"], sp.inputs[0])
        L.new(sp.outputs[1], B.inputs["Roughness"]); L.new(sp.outputs[2], B.inputs["Metallic"])
        gs = N.new("ShaderNodeGroup") if False else None
        del mt["_bake"]


def dellen(ob, staerke, seed):
    """Keine Flaechen-Verschiebung (duenne Teile wie Kabel wuerden aufgeblasen); zerstoert = Verbiegen um die Hochachse."""
    if staerke < 0.02: return
    rnd = random.Random(seed)
    m = ob.modifiers.new("biegen", "SIMPLE_DEFORM"); m.deform_method = "BEND"; m.deform_axis = "X" if rnd.random() < 0.5 else "Y"
    m.angle = math.radians(rnd.uniform(10, 16)) * rnd.choice((1, -1))
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier=m.name)
    # gestaucht/eingedrueckt: Verjuengung zu einer Seite (wie getreten/ueberfahren)
    t = ob.modifiers.new("stauchen", "SIMPLE_DEFORM"); t.deform_method = "TAPER"; t.deform_axis = rnd.choice(("X", "Y")); t.factor = rnd.uniform(0.12, 0.2) * rnd.choice((1, -1))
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
            t.location.z -= z0; t.location.x += rnd.uniform(-0.25, 0.25); t.location.y += rnd.uniform(-0.25, 0.25)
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
    m = co.modifiers.new("d", "DECIMATE"); m.ratio = min(1.0, 180 / max(1, len(me.polygons)))
    bpy.context.view_layer.objects.active = co; bpy.ops.object.modifier_apply(modifier=m.name)
    return co


def exportieren(ob, block_id, aus):
    root = bpy.data.objects.new(block_id, None); bpy.context.scene.collection.objects.link(root)
    ob.name = block_id + "_mesh"; ob.parent = root
    co = kollision(ob, block_id); co.parent = root
    bpy.ops.object.select_all(action="DESELECT")
    for o in (root, ob, co): o.select_set(True)
    pfad = os.path.join(aus, block_id + ".glb")
    bpy.ops.export_scene.gltf(filepath=pfad, export_format="GLB", use_selection=True, export_image_format="JPEG",
                              export_jpeg_quality=90, export_apply=True, export_yup=True)
    vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
    masse = [max(v.x for v in vs) - min(v.x for v in vs), max(v.z for v in vs) - min(v.z for v in vs), max(v.y for v in vs) - min(v.y for v in vs)]
    for o in (root, co): bpy.data.objects.remove(o)
    return pfad, [round(x, 3) for x in masse]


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
        ob = laden(a["quelle"], a.get("drehung_z", 0))
        dezimieren(ob, a.get("ziel_dreiecke", 20000))
        bilder_verkleinern(ob, a.get("tex", 2048))
        farbvariante(ob, a.get("farbe"))
        hoehe = ob.dimensions.z
        seed = a.get("seed", 7) + i * 13
        verwittern(ob, z, a["rost"], a.get("tex", 2048) if z != "heil" else 0, seed, hoehe)
        dellen(ob, STUFE[z][2], seed)
        ob = teile_abbrechen(ob, {"beschaedigt": 0.15, "zerstoert": 0.45, "umgekippt": 0.10}.get(z, 0), {"zerstoert": 0.30}.get(z, 0), seed)
        neigen(ob, STUFE[z][3], seed, umkippen=(z == "umgekippt"))
        bid = a["id"] + ("" if z == "heil" else "_" + z)
        pfad, masse = exportieren(ob, bid, a["aus"])
        ergebnis[bid] = {"pfad": pfad, "masse_m": masse, "zustand": z}
        print("FERTIG", bid, masse)
    json.dump(ergebnis, open(os.path.join(a["aus"], a["id"] + "_ergebnis.json"), "w"), indent=1)


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    main(argv[0])
