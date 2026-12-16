"""P31 (Block-Bauer 3): Leuchten aus Poly Haven (CC0) nach Lords Lampenregel 15.12.:
durchsichtiger, leicht verschmutzter Schirm (Alpha-Blend, Godot kennt KHR_materials_transmission nicht),
Birne sichtbar, Licht kommt vom Marker ls_light (Spiel schaltet es mit Strom), keine fest eingebrannte Emission.
Zustaende: heil, verwittert, zerbrochen (Glas bis auf Scherben weg), zerstoert (Rost, Glas weg, schief).
Master v19 S21 (Block-/Prefab-Format), Lampenregel Lord 15.12. 10:04.
Aufruf: python p31_leuchten.py <auftrag.json>  (Felder wie p30 + "glas": ["glass"], "schmutz": "<grauwert-scan.jpg>")"""
import bpy, bmesh, sys, os, json, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p30_zustaende as P
from mathutils import Vector

STUFEN = {"heil": ("heil", 0.0, 0.0), "verwittert": ("verwittert", 0.0, 0.25), "zerbrochen": ("verwittert", 0.85, 0.3), "zerstoert": ("beschaedigt", 1.0, 0.5)}


def schmutzglas_bild(scan, staerke, gr=1024):
    """RGBA-Bild aus echtem Graustufen-Scan: klar mit Staub/Schlieren, Alpha 0,12..0,6."""
    import numpy as np
    from PIL import Image
    m = np.asarray(Image.open(scan).convert("L").resize((gr, gr)), np.float32) / 255.0
    m = np.clip((m - m.mean()) * 1.8 + 0.5, 0, 1) ** 1.6
    m = np.clip(m * (0.30 + staerke), 0, 1)
    klar = np.array([0.93, 0.94, 0.92]); staub = np.array([0.48, 0.42, 0.34])
    rgb = klar[None, None] * (1 - m[..., None]) + staub[None, None] * m[..., None]
    a = 0.05 + 0.50 * m
    im = bpy.data.images.new(f"glas_schmutz_{int(staerke*100)}", gr, gr, alpha=True)
    px = np.dstack([rgb, a])[::-1].astype(np.float32)
    im.pixels[:] = px.ravel()
    im.alpha_mode = "STRAIGHT"
    return im


def glas_einrichten(ob, glasnamen, scan, staerke):
    img = schmutzglas_bild(scan, staerke)
    for slot in ob.material_slots:
        mt = slot.material
        if not any(g in mt.name.lower() for g in glasnamen): continue
        nt = mt.node_tree; N = nt.nodes; L = nt.links
        b = next(n for n in N if n.type == "BSDF_PRINCIPLED")
        for n in [n for n in N if n.type not in ("BSDF_PRINCIPLED", "OUTPUT_MATERIAL")]: N.remove(n)
        t = N.new("ShaderNodeTexImage"); t.image = img
        L.new(t.outputs["Color"], b.inputs["Base Color"]); L.new(t.outputs["Alpha"], b.inputs["Alpha"])
        b.inputs["Transmission Weight"].default_value = 0.0; b.inputs["Metallic"].default_value = 0.0
        b.inputs["Roughness"].default_value = 0.18
        b.inputs["Emission Strength"].default_value = 0.0
        mt.surface_render_method = "BLENDED"; mt.use_backface_culling = False


def emission_aus(ob):
    for slot in ob.material_slots:
        for n in slot.material.node_tree.nodes:
            if n.type == "BSDF_PRINCIPLED":
                for l in list(n.inputs["Emission Color"].links): slot.material.node_tree.links.remove(l)
                n.inputs["Emission Strength"].default_value = 0.0


def glas_mitte(ob, glasnamen, birne=("bulb", "light")):
    idx = [i for i, s in enumerate(ob.material_slots) if any(g in s.material.name.lower() for g in birne + tuple(glasnamen))]
    ps = [p for p in ob.data.polygons if p.material_index in idx]
    if not ps:
        vs = [v.co for v in ob.data.vertices]
        return Vector((0, 0, min(v.z for v in vs) + 0.1))
    return sum((p.center for p in ps), Vector()) / len(ps)


def glas_brechen(ob, glasnamen, anteil, seed):
    if anteil <= 0: return
    rnd = random.Random(seed)
    idx = {i for i, s in enumerate(ob.material_slots) if any(g in s.material.name.lower() for g in glasnamen)}
    bm = bmesh.new(); bm.from_mesh(ob.data)
    gl = [f for f in bm.faces if f.material_index in idx]
    if not gl: bm.free(); return
    # zusammenhaengende Scherben: Keime waehlen, Flaechen nach Abstand zum naechsten Keim behalten
    keime = [rnd.choice(gl).calc_center_median() for _ in range(5)]
    groesse = max(ob.dimensions) * (0.12 if anteil < 1 else 0.05)
    weg = [f for f in gl if min((f.calc_center_median() - k).length for k in keime) > groesse * (1.0 if rnd.random() > 0.1 else 0.5)]
    if anteil < 1:
        weg = weg[: int(len(gl) * anteil)]
    bmesh.ops.delete(bm, geom=weg, context="FACES")
    bm.to_mesh(ob.data); bm.free()


def main(auftrag):
    a = json.load(open(auftrag)); os.makedirs(a["aus"], exist_ok=True)
    glas = a.get("glas", ["glass"]); erg = {}
    for i, z in enumerate(a.get("zustaende", list(STUFEN))):
        basis, bruch, schmutz = STUFEN[z]
        P.reset(); ob = P.laden(a["quelle"], a.get("drehung_z", 0), a.get("knoten"))
        P.dezimieren(ob, a.get("ziel_dreiecke", 20000)); P.bilder_verkleinern(ob, a.get("tex", 1024))
        emission_aus(ob)
        seed = a.get("seed", 5) + i * 11
        # Verwitterung nur auf Nicht-Glas-Materialien (Glas wird danach ersetzt)
        P.verwittern(ob, basis, a["rost"], a.get("tex", 1024), seed, ob.dimensions.z) if basis != "heil" else None
        glas_einrichten(ob, glas, a["schmutz"], schmutz)
        mitte = glas_mitte(ob, glas)
        glas_brechen(ob, glas, bruch, seed)
        if z == "zerstoert":
            ob.rotation_euler = (math.radians(random.Random(seed).uniform(12, 20)), 0, 0)
            bpy.context.view_layer.objects.active = ob; ob.select_set(True); bpy.ops.object.transform_apply(rotation=True)
            mitte = ob.matrix_world @ mitte
        bid = a["id"] + ("" if z == "heil" else "_" + z)
        root = bpy.data.objects.new(bid, None); bpy.context.scene.collection.objects.link(root)
        mk = bpy.data.objects.new("ls_light", None); bpy.context.scene.collection.objects.link(mk); mk.location = mitte; mk.parent = root
        # Export ueber p30 (haengt Netz + Kollision an eigene Wurzel) -> hier selbst exportieren, damit ls_light mitkommt
        ob.name = bid + "_mesh"; ob.parent = root
        co = P.kollision(ob, bid); co.parent = root
        bpy.ops.object.select_all(action="DESELECT")
        for o in (root, ob, co, mk): o.select_set(True)
        pfad = os.path.join(a["aus"], bid + ".glb")
        bpy.ops.export_scene.gltf(filepath=pfad, export_format="GLB", use_selection=True, export_image_format="AUTO",
                                  export_jpeg_quality=90, export_apply=True, export_yup=True)
        vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
        masse = [round(max(v.x for v in vs) - min(v.x for v in vs), 3), round(max(v.z for v in vs) - min(v.z for v in vs), 3), round(max(v.y for v in vs) - min(v.y for v in vs), 3)]
        lz = {"heil": "intakt", "verwittert": "intakt", "zerbrochen": "flackernd", "zerstoert": "aus"}[z]
        erg[bid] = {"pfad": pfad, "masse_m": masse, "zustand": z, "braucht_strom": True,
                    "licht": dict(a["licht"], hoehe_rel=round(mitte.z / max(ob.dimensions.z, 1e-3), 2)), "licht_zustand": lz}
        print("FERTIG", bid, masse)
    json.dump(erg, open(os.path.join(a["aus"], a["id"] + "_ergebnis.json"), "w"), indent=1)


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    main(argv[0])
