extends Node3D
# 7DtD-Ego-Arme 1:1 (ROT, nur privat) – Probe. Env: P7_CLIPS="FP_Club_Hold:0,1.0;..." P7_WAFFE (Clip-Präfix->Modell) P7_FOV P7_OUT
var cam: Camera3D
var sun: DirectionalLight3D
func _ready():
	get_window().size = Vector2i(1600, 900)
	var sky := Sky.new(); var sm := ProceduralSkyMaterial.new()
	sm.sky_top_color = Color(0.32,0.46,0.68); sm.sky_horizon_color = Color(0.68,0.72,0.76); sm.ground_horizon_color = Color(0.45,0.43,0.40); sm.ground_bottom_color = Color(0.2,0.19,0.17); sky.sky_material = sm
	var env := Environment.new(); env.background_mode = Environment.BG_SKY; env.sky = sky; env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.reflected_light_source = Environment.REFLECTION_SOURCE_SKY; env.tonemap_mode = Environment.TONE_MAPPER_AGX; env.ssao_enabled = true
	var we := WorldEnvironment.new(); we.environment = env; add_child(we)
	sun = DirectionalLight3D.new(); sun.shadow_enabled = true; sun.light_energy = 1.5; sun.light_color = Color(1,0.95,0.88); sun.rotation_degrees = Vector3(-40,140,0); add_child(sun)
	var g := MeshInstance3D.new(); var pm := PlaneMesh.new(); pm.size = Vector2(80,80); g.mesh = pm
	var gm := StandardMaterial3D.new(); gm.albedo_color = Color(0.34,0.36,0.26); gm.roughness = 0.95; g.material_override = gm; add_child(g)
	var wm := StandardMaterial3D.new(); wm.albedo_color = Color(0.55,0.52,0.48); wm.roughness = 0.9
	for ps in [[Vector3(0,1.5,-6),Vector3(10,3,0.4)],[Vector3(-5,1.5,-2),Vector3(0.4,3,8)],[Vector3(3,0.5,-2),Vector3(1,1,1)],[Vector3(-2,0.6,2),Vector3(1.2,1.2,1.2)]]:
		var b := MeshInstance3D.new(); var bm := BoxMesh.new(); bm.size = ps[1]; b.mesh = bm; b.position = ps[0]; b.material_override = wm; add_child(b)
	cam = Camera3D.new(); cam.fov = float(OS.get_environment("P7_FOV")) if OS.get_environment("P7_FOV") != "" else 55.0; cam.near = 0.01; cam.position = Vector3(0,1.66,0); add_child(cam); cam.current = true
	var arme: Node3D = load(OS.get_environment("P7_GLB") if OS.get_environment("P7_GLB") != "" else "res://_probe7/arme7.glb").instantiate(); cam.add_child(arme)
	var ap: AnimationPlayer = arme.find_child("AnimationPlayer", true, false)
	var sk: Skeleton3D = arme.find_child("*", true, false) as Skeleton3D
	for n in arme.find_children("*", "Skeleton3D", true, false): sk = n
	var mods := {"FP_Club": ["res://assets/waffen/platzhalter/keule.glb", 0.0], "FP_Bat": ["res://assets/waffen/platzhalter/keule.glb", 0.0], "FP_Axe": ["res://_probe7/axt_rund.glb", -0.14], "FP_SledgeHammer": ["res://assets/waffen/platzhalter/vorschlaghammer.glb", -0.12], "FP_Machete": ["res://assets/waffen/platzhalter/machete.glb", 0.0], "FP_PipeBaton": ["res://assets/waffen/platzhalter/rohr.glb", 0.0], "FP_Wrench": ["res://assets/waffen/platzhalter/rohr.glb", 0.0], "FP_Unarmed": ["res://_probe7/leer.tscn", 0.0]}
	var out := OS.get_environment("P7_OUT")
	await get_tree().process_frame
	for spec in OS.get_environment("P7_CLIPS").split(";"):
		var cn := spec.split(":")[0]; var ts := spec.split(":")[1].split(",")
		var anker: Node3D = arme.find_child("Waffe7R", true, false); var att := Node3D.new(); anker.add_child(att)
		var key := cn.substr(0, cn.rfind("_"))
		var mp: String = OS.get_environment("P7_MODELL") if OS.get_environment("P7_MODELL") != "" else mods[key][0]
		var w: Node3D = load(mp).instantiate(); att.add_child(w)
		w.transform = Transform3D(Basis.IDENTITY, Vector3(0, float(OS.get_environment("P7_VERSATZ")) if OS.get_environment("P7_VERSATZ") != "" else mods[key][1], 0))
		ap.play(cn); ap.pause()
		for t in ts:
			ap.seek(float(t), true)
			for i in 8: await get_tree().process_frame
			RenderingServer.force_draw()
			var img := get_viewport().get_texture().get_image(); img.save_png("%s/%s_%s.png" % [out, cn, t])
			var hp: Vector3 = sk.global_transform * sk.get_bone_global_pose(sk.find_bone("RightHand")).origin
			var obs := Camera3D.new(); obs.fov = 40.0; obs.near = 0.02; add_child(obs)
			obs.global_position = cam.global_transform * (cam.to_local(hp) + Vector3(0.55, 0.15, -0.15)); obs.look_at(hp, Vector3.UP); obs.current = true
			for i in 6: await get_tree().process_frame
			RenderingServer.force_draw()
			get_viewport().get_texture().get_image().save_png("%s/%s_%s_seite.png" % [out, cn, t])
			cam.current = true; obs.queue_free()
			print("P7 ", cn, " ", t, " anker ", cam.to_local(anker.global_position), " z ", (cam.global_basis.inverse()*anker.global_basis.z).normalized(), " par ", anker.get_parent().name, " hand ", cam.to_local(sk.global_transform * sk.get_bone_global_pose(sk.find_bone("RightHand")).origin))
		att.queue_free()
	get_tree().quit()
