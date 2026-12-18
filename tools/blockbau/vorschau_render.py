import bpy, sys, math, os
from mathutils import Vector
a = sys.argv[sys.argv.index("--")+1:]
glb, out, w, h = a[0], a[1], float(a[2]), float(a[3])
views = a[4].split(",") if len(a) > 4 else ["aussen"]
frac = float(os.environ.get("FRAC", "-1"))
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=glb)
for o in list(sc.objects):
    if o.type == "MESH" and o.name.lower().endswith(("-col", "-colonly")): o.hide_render = True
if frac >= 0:
    for o in sc.objects:
        if o.animation_data:
            for ac in bpy.data.actions:
                if ac.name.startswith("open"): o.animation_data.action = ac
    acs = [x for x in bpy.data.actions if x.name.startswith("open")]
    if acs:
        f0, f1 = acs[0].frame_range; sc.frame_set(int(f0 + frac * (f1 - f0)))
# Umgebung: Wand aus Sichtbeton links/rechts/oben (Nachbarbloecke), Boden
Q = "/home/user/lordsurvival/quellen_cloud/polyhaven_beton_16-12/"
def pbr(name, base, scale):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (scale, scale, scale)
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])
    def tex(f, col=True):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(Q + f); t.projection = "BOX"; t.projection_blend = 0.2
        if not col: t.image.colorspace_settings.name = "Non-Color"
        nt.links.new(mp.outputs["Vector"], t.inputs["Vector"]); return t
    d = tex(base + "_diff_2k.jpg"); nt.links.new(d.outputs["Color"], b.inputs["Base Color"])
    r = tex(base + "_arm_2k.jpg", False); sp = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(r.outputs["Color"], sp.inputs["Color"]); nt.links.new(sp.outputs["Green"], b.inputs["Roughness"])
    n = tex(base + "_nor_gl_2k.jpg", False); nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(n.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    return m
wand = pbr("wand", "concrete_wall_006", 0.4)
boden = pbr("boden", "concrete", 0.3)
def cube(x0, x1, y0, y1, z0, z1, mat):
    bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object
    o.scale = ((x1-x0), (z1-z0), (y1-y0)); o.location = ((x0+x1)/2, -(z0+z1)/2, (y0+y1)/2)  # gltf (x,y,z) -> blender (x,-z,y)
    bpy.ops.object.transform_apply(scale=True); o.data.materials.append(mat); return o
if not os.environ.get("NOWALL"): cube(-w/2-2, -w/2, 0, h+1, -0.5, 0.5, wand); cube(w/2, w/2+2, 0, h+1, -0.5, 0.5, wand); cube(-w/2, w/2, h, h+1, -0.5, 0.5, wand)
else: cube(-w/2-3, -w/2-2.6, 0, h+0.6, -3, 3, wand)
if os.environ.get("INNEN"):  # dunkler Innenraum hinter der Oeffnung (Garage), damit Durchblicke nicht hell wirken
    dk = bpy.data.materials.new("innen"); dk.use_nodes = True; dk.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.07, 0.065, 0.06, 1)
    D = float(os.environ.get("INNEN")) if os.environ.get("INNEN") not in ("1", "") else 5.0
    cube(-w/2+0.04, w/2-0.04, 0, h-0.04, -D-0.1, -D, dk); cube(-w/2+0.04, w/2-0.04, h-0.1, h-0.04, -D, -0.6, dk)     # Innenraum ganz innerhalb der Silhouette
    cube(-w/2+0.04, w/2-0.04, -0.03, 0.001, -D, -0.6, dk); cube(-w/2+0.04, -w/2+0.08, 0, h-0.04, -D, -0.6, dk); cube(w/2-0.08, w/2-0.04, 0, h-0.04, -D, -0.6, dk)
if os.environ.get("GRAS"):   # dunkler Gras-/Erdboden (Vergleich mit Original-Spielbild)
    boden = bpy.data.materials.new("gras"); boden.use_nodes = True; gt = boden.node_tree; gb = gt.nodes["Principled BSDF"]
    nz = gt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 14; nz.inputs["Detail"].default_value = 8
    cr = gt.nodes.new("ShaderNodeValToRGB"); cr.color_ramp.elements[0].color = (0.035, 0.045, 0.018, 1); cr.color_ramp.elements[1].color = (0.09, 0.1, 0.035, 1)
    gt.links.new(nz.outputs["Fac"], cr.inputs["Fac"]); gt.links.new(cr.outputs["Color"], gb.inputs["Base Color"]); gb.inputs["Roughness"].default_value = 0.95
    bm = gt.nodes.new("ShaderNodeBump"); bm.inputs["Strength"].default_value = 0.6; gt.links.new(nz.outputs["Fac"], bm.inputs["Height"]); gt.links.new(bm.outputs["Normal"], gb.inputs["Normal"])
cube(-w/2-3, w/2+3, -0.2, 0, -4, 4, boden)
# 1,80-m-Figur (Massstab)
bpy.ops.mesh.primitive_cylinder_add(radius=0.22, depth=1.8, location=tuple(float(v) for v in os.environ.get("FIGPOS", "%f,-1.2,0.9" % (w/2+0.6)).split(","))); fig = bpy.context.object
fm = bpy.data.materials.new("fig"); fm.diffuse_color = (0.8, 0.3, 0.1, 1); fm.use_nodes = True; fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.7, 0.25, 0.08, 1); fig.data.materials.append(fm)
w_ = bpy.data.worlds.new("w"); w_.use_nodes = True; bg = w_.node_tree.nodes["Background"]
sky = w_.node_tree.nodes.new("ShaderNodeTexSky")
try: sky.sky_type = "NISHITA"
except Exception: pass
w_.node_tree.links.new(sky.outputs["Color"], bg.inputs["Color"]); bg.inputs["Strength"].default_value = 0.35; sc.world = w_
sun = bpy.data.lights.new("s", "SUN"); sun.energy = 3.2; sun.angle = 0.02; so = bpy.data.objects.new("s", sun); sc.collection.objects.link(so); so.rotation_euler = (math.radians(52), 0, math.radians(28))
if os.environ.get("GRAS"):   # bedeckter Himmel: graues Umgebungslicht, weiche schwache Sonne
    w_.node_tree.links.remove(bg.inputs["Color"].links[0]); bg.inputs["Color"].default_value = (0.55, 0.58, 0.62, 1); bg.inputs["Strength"].default_value = 0.9
    sun.energy = 0.8; sun.angle = 0.5
if os.environ.get("STREIF"):  # Streiflicht: harte flache Sonne von der Seite (Beulen abnehmen), z. B. STREIF=78,0,75
    _w = [math.radians(float(v)) for v in os.environ["STREIF"].split(",")]; so.rotation_euler = tuple(_w); sun.energy = 3.0; sun.angle = 0.02
sc.render.engine = "CYCLES"; sc.cycles.samples = int(os.environ.get("SPP", "48")); sc.cycles.use_denoising = True
try: sc.cycles.denoiser = "OPENIMAGEDENOISE"
except Exception: pass
sc.render.resolution_x, sc.render.resolution_y = int(os.environ.get("RX", "1100")), int(os.environ.get("RY", "800"))
sc.view_settings.view_transform = "AgX" if "AgX" in [x.identifier for x in bpy.types.ColorManagedViewSettings.bl_rna.properties["view_transform"].enum_items] else "Filmic"
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 35
def look(pos, tgt):
    cam.location = Vector(pos); d = Vector(tgt) - cam.location; cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
V = {"streif": ((-w*0.9, -(w*0.6+1.0), 1.3), (-w*0.1, 0, 1.2)),
     "aussen": ((w*0.45, -(w*1.25+1.5), h*0.55), (0, 0, h*0.45)),
     "innen": ((-w*0.35, (w*1.0+1.2), h*0.5), (0, 0, h*0.6)),
     "nah": ((w*0.38, -1.3, 0.75), (w*0.5-0.3, 0, 0.55)),
     "kasten": ((w*0.25, 1.6, h-1.0), (w*0.35, 0, h-0.25)),
     "weit": ((0.9, -3.3, 1.25), (0, 0, 1.0)), "weit3": ((1.4, -5.0, 1.8), (0, 0, 1.4)), "innen3": ((-1.4, 5.0, 1.8), (0, 0, 1.4)),
     "schraeg": ((-1.8, -2.6, 1.6), (0.1, 0, 0.8)), "schraeg_innen": ((1.8, 2.6, 1.6), (-0.1, 0, 0.8)),
     "weit_innen": ((-0.9, 3.3, 1.25), (0, 0, 1.0)),
     "flaschen": ((0.5, -1.25, 0.9), (-0.1, 0, 0.3)),
     "luke": ((1.3, -1.6, 2.3), (0, 0, 0.8)), "luke_nah": ((-0.85, -1.2, 1.0), (0, 0, 0.42)), "luke_seite": ((1.7, 0.5, 0.8), (0, 0, 0.25)),
     "tuer_nah": ((-0.45, -1.05, 0.95), (0.08, 0, 1.12)), "weit4": ((1.9, -7.2, 2.4), (0, 0, 2.0)), "hf_nah": ((-0.6, -2.4, 1.6), (0.3, 0, 1.4)), "hf_fenster": ((0.35, -1.5, 2.25), (0.0, 0, 2.45)), "hf_kante": ((0.9, -1.9, 1.05), (1.4, 0, 0.7)), "fw_fenster": ((-0.15, -1.7, 2.1), (-0.5, 0, 2.35)), "fw_oben": ((0.75, -1.6, 2.2), (0.25, 0, 2.5)), "fw_mitte": ((0.2, -2.6, 1.3), (-0.2, 0, 1.2)), "jva_band": ((-0.05, -0.85, 1.95), (0.38, 0, 1.62)), "jva_mitte": ((-0.35, -1.5, 1.25), (0.02, 0, 0.95)), "dt_nah": ((0.05, -1.0, 0.95), (0.55, 0, 1.05)), "t32_nah": ((0.5, -1.1, 0.95), (0.85, 0, 0.75)), "t33_nah": ((0.35, -1.15, 1.45), (0.75, 0, 1.4)), "ps_nah": ((0.12, -0.95, 1.15), (0.45, 0, 1.05)), "ps_streif": ((0.2, -1.2, 1.1), (0.7, 0, 0.9)), "ps_schiene": ((0.05, -1.1, 1.25), (0.0, 0, 1.75)), "zaun_nah": ((-0.2, -1.0, 0.75), (0.25, 0, 0.55)),
     "boden_innen": ((0.75, 1.15, 0.85), (0.0, 0.2, 0.0)), "glas_nah": ((-0.15, -0.75, 1.65), (0.05, 0, 1.6)), "griff": ((0.05, -0.85, 1.2), (0.3, 0, 1.0)), "bt_glas": ((-0.25, -1.5, 1.15), (0.0, 0, 1.05)), "bt_glas_l": ((-0.7, -1.5, 1.15), (-0.45, 0, 1.05)), "boden_vorn": ((-0.7, -1.3, 0.9), (0.0, 0.2, 0.05)), "bt_mitte": ((0.35, -1.2, 1.2), (0.0, 0, 1.0)), "gt_nah": ((-1.25, -1.05, 1.25), (0.25, 0, 0.95)), "gt_front": ((0.0, -4.6, 1.2), (0, 0, 1.0)), "swt_front": ((1.4, -8.0, 1.7), (1.4, 0, 1.4)), "swt_schraeg": ((-3.2, -5.2, 1.8), (1.0, 0, 1.4)), "swt_nah": ((1.9, -1.6, 1.5), (0.6, 0, 1.2)), "swt_beule": ((-1.7, -1.9, 2.05), (0.3, 0, 1.9)), "zaun_fuss": ((0.5, -0.75, 0.5), (0.0, 0, 0.18)), "zaun_knoten": ((0.35, -0.75, 1.25), (0.0, 0, 1.05)), "hz_nah": ((0.45, -1.3, 0.85), (0.0, 0, 0.55)), "iz_nah": ((0.9, -1.5, 1.35), (0.0, 0, 1.0)), "iz_unten": ((0.55, -1.25, 0.65), (0.0, 0, 0.4)), "hz_boden": ((0.7, -1.35, 0.95), (0.0, 0.1, 0.3)), "hz_spitze": ((0.25, -0.6, 1.05), (0.05, 0, 0.85)), "hz_hinten": ((-0.8, 1.6, 1.0), (0.0, 0, 0.5)), "fern20": ((3.0, -20.0, 1.7), (0, 0, 1.0)), "zaun_front": ((0.6, -3.4, 1.3), (0, 0, 0.9)), "sk_front": ((-0.2, -5.0, 0.95), (-0.2, 0, 0.5)), "wb_eck": ((1.25, -1.45, 0.95), (0.62, 0, 0.42)), "wb_flick": ((-0.1, -1.95, 1.15), (-0.1, 0, 1.08)), "wb_delle": ((0.9, -2.3, 1.2), (0.1, 0, 1.0)), "sk_kopf": ((-0.9, -1.7, 1.2), (-1.55, 0, 0.62)), "gt3_front": ((0.0, -6.2, 1.6), (0, 0, 1.5)), "gt3_nah": ((-1.1, -1.3, 1.6), (0.3, 0, 1.2)), "gt3_unten": ((-0.9, -1.9, 1.1), (0.1, 0, 0.55)), "gt3_unten_r": ((1.0, -1.9, 1.1), (0.1, 0, 0.55)), "bz_front": ((0.3, -6.2, 1.5), (0, 0, 1.25)), "bz_schraeg": ((3.4, -4.6, 1.9), (0.2, 0, 1.15)), "bz_kopf": ((1.2, -1.6, 2.2), (0.35, 0, 1.95)), "bz_fuss": ((0.7, -1.6, 0.9), (0.2, 0, 0.45)), "bz_innen": ((2.6, 3.6, 1.8), (0.4, 0.3, 1.1)), "ez_draht": ((0.75, -1.25, 1.75), (0.12, 0, 1.45)), "ez_iso": ((0.35, -0.55, 1.5), (0.02, 0, 1.4)),
     "front": ((0, -(w*1.3+1.6), h*0.5), (0, 0, h*0.5))}
for vn in views:
    p, t = V[vn]; look(p, t)
    if vn in ("innen", "kasten", "weit_innen", "schraeg_innen", "boden_innen"): so.rotation_euler = (math.radians(55), 0, math.radians(200))
    if vn == "streif": so.rotation_euler = (math.radians(80), 0, math.radians(75))
    sc.render.filepath = out + "_" + vn + ".png"; bpy.ops.render.render(write_still=True)
