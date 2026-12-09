extends Node3D
# v2.1-Arme mit 7DtD-Clips (Ansicht R1), ROT/privat. Env P21_CLIPS="ego_7d_keule_ruhe:0.0;..." P21_OUT, P21_FOV(55)
var cam: Camera3D
func _ready():
	get_window().size = Vector2i(1600, 900)
	var sky := Sky.new(); var sm := ProceduralSkyMaterial.new()
	sm.sky_top_color = Color(0.32,0.46,0.68); sm.sky_horizon_color = Color(0.68,0.72,0.76); sm.ground_horizon_color = Color(0.45,0.43,0.40); sm.ground_bottom_color = Color(0.2,0.19,0.17); sky.sky_material = sm
	var env := Environment.new(); env.background_mode = Environment.BG_SKY; env.sky = sky; env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.reflected_light_source = Environment.REFLECTION_SOURCE_SKY; env.tonemap_mode = Environment.TONE_MAPPER_AGX; env.ssao_enabled = true
	var we := WorldEnvironment.new(); we.environment = env; add_child(we)
	var sun := DirectionalLight3D.new(); sun.shadow_enabled = true; sun.light_energy = 1.5; sun.light_color = Color(1,0.95,0.88); sun.rotation_degrees = Vector3(-40,140,0); add_child(sun)
	var g := MeshInstance3D.new(); var pm := PlaneMesh.new(); pm.size = Vector2(80,80); g.mesh = pm
	var gm := StandardMaterial3D.new(); gm.albedo_color = Color(0.34,0.36,0.26); gm.roughness = 0.95; g.material_override = gm; add_child(g)
	var wm := StandardMaterial3D.new(); wm.albedo_color = Color(0.55,0.52,0.48); wm.roughness = 0.9
	for ps in [[Vector3(0,1.5,-6),Vector3(10,3,0.4)],[Vector3(-5,1.5,-2),Vector3(0.4,3,8)],[Vector3(3,0.5,-2),Vector3(1,1,1)],[Vector3(-2,0.6,2),Vector3(1.2,1.2,1.2)]]:
		var b := MeshInstance3D.new(); var bm := BoxMesh.new(); bm.size = ps[1]; b.mesh = bm; b.position = ps[0]; b.material_override = wm; add_child(b)
	cam = Camera3D.new(); cam.fov = float(OS.get_environment("P21_FOV")) if OS.get_environment("P21_FOV") != "" else 55.0; cam.near = 0.01; cam.position = Vector3(0,1.66,0); add_child(cam); cam.current = true
	if OS.get_environment("P21_PITCH") != "": cam.rotation.x = deg_to_rad(float(OS.get_environment("P21_PITCH")))
	var arme: Node3D = load(OS.get_environment("P21_GLB") if OS.get_environment("P21_GLB") != "" else "res://_probe7/v21a.glb").instantiate(); cam.add_child(arme)
	arme.transform = Transform3D(Basis(Vector3.UP, PI), Vector3(0, -1.67605, 0.14002).rotated(Vector3.UP, PI) * -1.0 * -1.0)
	arme.position = -(Basis(Vector3.UP, PI) * Vector3(0, 1.67605, 0.14002))
	var vmv := OS.get_environment("P21_VM").split(",")
	if vmv.size() == 3: arme.position += Vector3(float(vmv[0]), float(vmv[1]), float(vmv[2]))
	var ap: AnimationPlayer = arme.find_child("AnimationPlayer", true, false)
	if OS.get_environment("P21_DRAHT") == "1": RenderingServer.set_debug_generate_wireframes(true); get_viewport().debug_draw = Viewport.DEBUG_DRAW_WIREFRAME
	if OS.get_environment("P21_GLATT") == "1":
		var hm := StandardMaterial3D.new(); hm.albedo_color = Color(0.75,0.8,0.9); hm.roughness = 0.7
		for mi in arme.find_children("*", "MeshInstance3D", true, false): mi.material_override = hm
	var sk: Skeleton3D = arme.find_children("*", "Skeleton3D", true, false)[0]
	var gr = JSON.parse_string(FileAccess.get_file_as_string("res://_probe7/griff21.json"))
	var mods := {"ego_7d_keule": ["res://assets/waffen/platzhalter/keule.glb", 0.0], "ego_7d_axt": [OS.get_environment("P21_AXT") if OS.get_environment("P21_AXT") != "" else "res://assets/waffen/platzhalter/axt.glb", -0.14], "ego_7d_hammer": ["res://assets/waffen/platzhalter/vorschlaghammer.glb", -0.12], "ego_7d_vorschlaghammer": ["res://assets/waffen/platzhalter/vorschlaghammer.glb", -0.12]}
	var out := OS.get_environment("P21_OUT")
	await get_tree().process_frame
	for spec in OS.get_environment("P21_CLIPS").split(";"):
		var cn := spec.split(":")[0]; var ts := spec.split(":")[1].split(",")
		var key := cn.substr(0, cn.rfind("_"))
		var att := BoneAttachment3D.new(); att.bone_name = "hand_r"; sk.add_child(att)
		var f = gr[key]
		var y := Vector3(f["finger"][0], f["finger"][1], f["finger"][2]).normalized()
		var z := -Vector3(f["achse"][0], f["achse"][1], f["achse"][2]); z = (z - y * z.dot(y)).normalized()
		var bas := Basis(y.cross(z), y, z)
		var w: Node3D = load(mods[key][0]).instantiate(); att.add_child(w)
		w.transform = Transform3D(bas, Vector3(f["mitte"][0], f["mitte"][1], f["mitte"][2]) + y * mods[key][1])
		ap.play(cn); ap.pause()
		for t in ts:
			ap.seek(float(t), true)
			for i in 8: await get_tree().process_frame
			RenderingServer.force_draw()
			get_viewport().get_texture().get_image().save_png("%s/%s_%s.png" % [out, cn, t])
			var hp: Vector3 = sk.global_transform * sk.get_bone_global_pose(sk.find_bone("hand_r")).origin
			var obs := Camera3D.new(); obs.fov = 40.0; obs.near = 0.02; add_child(obs)
			var ziel := hp
			if OS.get_environment("P21_SEITE_L") != "":
				var hl: Vector3 = sk.global_transform * sk.get_bone_global_pose(sk.find_bone("hand_l")).origin
				ziel = (hp + hl) * 0.5
			obs.global_position = cam.global_transform * (cam.to_local(ziel) + Vector3(0.55, 0.15, -0.15) * (1.8 if OS.get_environment("P21_SEITE_L") != "" else (0.3 if OS.get_environment("P21_NAH") != "" else 1.0))); obs.look_at(ziel, Vector3.UP)
			if OS.get_environment("P21_ZOOM") != "":
				obs.global_position = cam.global_position; obs.fov = float(OS.get_environment("P21_ZOOM")); obs.look_at(hp + cam.global_transform.basis * Vector3(-0.03, -0.035, 0), Vector3.UP); obs.current = true
			for i in 6: await get_tree().process_frame
			RenderingServer.force_draw()
			get_viewport().get_texture().get_image().save_png("%s/%s_%s_seite.png" % [out, cn, t])
			cam.current = true; obs.queue_free()
			var bg: Transform3D = sk.global_transform * sk.get_bone_global_pose(sk.find_bone("hand_r"))
			print("P21 ", cn, " ", t, " hand ", cam.to_local(hp), " faust ", cam.to_local(bg * Vector3(f["mitte"][0], f["mitte"][1], f["mitte"][2])), " achse ", cam.global_basis.inverse() * (bg.basis * y))
		att.queue_free()
	get_tree().quit()
