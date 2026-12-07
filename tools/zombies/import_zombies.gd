# Wandelt die Test-Zombies des Asset-Threads (lordsurvival/assets/zombies) in spielfertige Godot-Ressourcen um.
# Aufruf (Godot-Editor-Binary, ohne Fenster):
#   godot --headless --path game -s ../tools/zombies/import_zombies.gd -- <Quellordner> <Zielordner res://...>
# Je Variante: <name>_lod0.res / _lod1.res (ArrayMesh ohne Knochen: Ecke, Normale, Tangente, UV, UV2 = VAT-Spalte),
# <name>_lod?_vpos.res (Image RGBH, Positionen), _vnrm.res (Image RG8, Normale oktaedrisch), 15 Bilder/s,
# <name>_albedo.res (BC3/DXT5 mit Mipmaps), _normal.res (BC5), _rough.res (BC4), dazu zombies.json mit Clips und Laufgeschwindigkeit.
extends SceneTree

const FPS_OUT := 15.0

func _init():
	var args := OS.get_cmdline_user_args()
	var src: String = args[0]
	var dst: String = args[1]
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(dst))
	var names := []
	for f in DirAccess.get_files_at(src):
		if f.ends_with(".glb"): names.append(f.get_basename())
	names.sort()
	var index := {"fps": FPS_OUT, "variants": []}
	for n in names:
		var v := convert_variant(src, dst, n)
		if v.is_empty(): quit(1); return
		index["variants"].append(v)
		print("ZOMBIE ", n, " ", JSON.stringify(v["speeds"]))
	var fa := FileAccess.open(dst.path_join("zombies.json"), FileAccess.WRITE)
	fa.store_string(JSON.stringify(index, " "))
	fa.close()
	quit(0)

func find_mesh(node: Node, suffix: String) -> MeshInstance3D:
	if node is MeshInstance3D and node.name.ends_with(suffix): return node
	for c in node.get_children():
		var r := find_mesh(c, suffix)
		if r != null: return r
	return null

func convert_variant(src: String, dst: String, n: String) -> Dictionary:
	var doc := GLTFDocument.new()
	var st := GLTFState.new()
	if doc.append_from_file(src.path_join(n + ".glb"), st) != OK: printerr("GLB ", n); return {}
	var root := doc.generate_scene(st)
	var out := {"name": n}
	var speeds := {}
	for lod in [0, 1]:
		var mi := find_mesh(root, "_LOD%d" % lod)
		if mi == null: printerr("LOD fehlt ", n, lod); return {}
		var meta: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(src.path_join("%s_LOD%d_vat.json" % [n, lod])))
		var verts: int = int(meta["vertices"])
		# Bänder (Format wie AAB): Breite W = ceil(Punkte / Bänder), Zeile = Bild × Bänder + Band; ohne "bands" 1 Band, W = Punkte
		var bands: int = int(meta.get("bands", 1))
		var vw: int = int(meta.get("width", verts))
		var mesh: Mesh = mi.mesh
		var arrays := mesh.surface_get_arrays(0)
		var a := []
		a.resize(Mesh.ARRAY_MAX)
		for k in [Mesh.ARRAY_VERTEX, Mesh.ARRAY_NORMAL, Mesh.ARRAY_TANGENT, Mesh.ARRAY_TEX_UV, Mesh.ARRAY_TEX_UV2, Mesh.ARRAY_INDEX]:
			a[k] = arrays[k]
		# VFX-Gore: Bereichsnummer je Ecke in COLOR (r = Bereich/255, 16+ Kappe, 32+ Stumpf-Kopie; g/b Schnittsaum, a Stoff/Relief),
		# gelesen von shaders/vfx_gore.gdshaderinc. Ohne COLOR liefert Godot 1,0 → Bereich 255 = nie ausgeblendet.
		if arrays[Mesh.ARRAY_COLOR] != null and (arrays[Mesh.ARRAY_COLOR] as PackedColorArray).size() > 0: a[Mesh.ARRAY_COLOR] = arrays[Mesh.ARRAY_COLOR]
		# UV2-Prüfung: Spalte muss eindeutig sein (kein Genauigkeitsverlust)
		var uv2: PackedVector2Array = a[Mesh.ARRAY_TEX_UV2]
		var worst := 0.0
		for u in uv2:
			var c := u.x * vw
			worst = max(worst, abs(c - (floor(c) + 0.5)))
		var am := ArrayMesh.new()
		am.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a, [], {}, 0)
		ResourceSaver.save(am, dst.path_join("%s_lod%d.res" % [n, lod]), ResourceSaver.FLAG_COMPRESS)
		# VAT auf 15 Bilder/s ausdünnen
		var pos := Image.load_from_file(src.path_join("%s_LOD%d_vat_pos.exr" % [n, lod]))
		var nrm := Image.load_from_file(src.path_join("%s_LOD%d_vat_nrm.exr" % [n, lod]))
		if pos == null or nrm == null: printerr("VAT ", n); return {}
		var step := int(round(float(meta["fps"]) / FPS_OUT))
		var rows := 0
		var clips := []
		for c in meta["animations"]: rows += int(ceil(float(c["frames"]) / step))
		var w := pos.get_width()
		var pd := PackedByteArray(); pd.resize(w * rows * bands * 6)
		var nd := PackedByteArray(); nd.resize(w * rows * bands * 2)
		var r := 0
		for c in meta["animations"]:
			var fr := int(ceil(float(c["frames"]) / step))
			var spd := 0.0
			if lod == 1: spd = clip_speed(pos, int(c["row"]), int(c["frames"]), float(meta["fps"]), w, bands)
			clips.append({"name": c["name"], "row": r, "frames": fr, "loop": c["loop"], "speed": spd})
			if lod == 1: speeds[c["name"]] = snappedf(spd, 0.01)
			for f in fr:
				for b in bands:
					var srcRow: int = (int(c["row"]) + min(f * step, int(c["frames"]) - 1)) * bands + b
					for x in w:
						var p := pos.get_pixel(x, srcRow)
						var q := nrm.get_pixel(x, srcRow)
						var o := (((r + f) * bands + b) * w + x)
						pd.encode_half(o * 6, p.r); pd.encode_half(o * 6 + 2, p.g); pd.encode_half(o * 6 + 4, p.b)
						var e := oct(Vector3(q.r, q.g, q.b).normalized())
						nd[o * 2] = clampi(int(round((e.x * 0.5 + 0.5) * 255.0)), 0, 255)
						nd[o * 2 + 1] = clampi(int(round((e.y * 0.5 + 0.5) * 255.0)), 0, 255)
			r += fr
		ResourceSaver.save(Image.create_from_data(w, rows * bands, false, Image.FORMAT_RGBH, pd), dst.path_join("%s_lod%d_vpos.res" % [n, lod]), ResourceSaver.FLAG_COMPRESS)
		ResourceSaver.save(Image.create_from_data(w, rows * bands, false, Image.FORMAT_RG8, nd), dst.path_join("%s_lod%d_vnrm.res" % [n, lod]), ResourceSaver.FLAG_COMPRESS)
		if lod == 1:
			var hi := -1e9
			for b in bands:
				for x in range(0, w, 2): hi = max(hi, pos.get_pixel(x, int(meta["animations"][0]["row"]) * bands + b).g)
			out["height"] = snappedf(hi, 0.01)
		out["lod%d" % lod] = {"vertices": verts, "width": vw, "bands": bands, "rows": rows * bands, "tris": a[Mesh.ARRAY_INDEX].size() / 3, "uv2_error": snappedf(worst, 0.001), "clips": clips}
	out["speeds"] = speeds
	# Texturen: GPU-komprimiert mit Mipmaps
	var alb := Image.load_from_file(src.path_join(n + "_albedo.png"))
	alb.generate_mipmaps(); alb.compress(Image.COMPRESS_S3TC, Image.COMPRESS_SOURCE_SRGB)
	ResourceSaver.save(alb, dst.path_join(n + "_albedo.res"))
	var nor := Image.load_from_file(src.path_join(n + "_normal.png"))
	nor.resize(1024, 1024, Image.INTERPOLATE_LANCZOS); nor.generate_mipmaps(); nor.compress(Image.COMPRESS_S3TC, Image.COMPRESS_SOURCE_NORMAL)
	ResourceSaver.save(nor, dst.path_join(n + "_normal.res"))
	var rou := Image.load_from_file(src.path_join(n + "_roughness.png"))
	rou.resize(512, 512, Image.INTERPOLATE_LANCZOS); rou.convert(Image.FORMAT_L8); rou.generate_mipmaps(); rou.compress(Image.COMPRESS_S3TC, Image.COMPRESS_SOURCE_GENERIC)
	ResourceSaver.save(rou, dst.path_join(n + "_rough.res"))
	root.free()
	return out

# Laufgeschwindigkeit eines Clips: Standfuß (tiefste Ecken) gleitet in der Animation mit Laufgeschwindigkeit nach hinten.
func clip_speed(pos: Image, row0: int, frames: int, fps: float, w: int, bands: int = 1) -> float:
	var sum := 0.0
	var cnt := 0
	for f in frames - 1:
		var lo := 1e9
		for b in bands:
			for x in range(0, w, 3): lo = min(lo, pos.get_pixel(x, (row0 + f) * bands + b).g)
		var dz := 0.0
		var k := 0
		for b in bands:
			for x in range(0, w, 3):
				var p := pos.get_pixel(x, (row0 + f) * bands + b)
				if p.g < lo + 0.03:
					dz += pos.get_pixel(x, (row0 + f + 1) * bands + b).b - p.b
					k += 1
		if k > 0:
			sum += -dz / k * fps
			cnt += 1
	return abs(sum / max(cnt, 1))

# Oktaeder-Kodierung der Normale (2 Kanäle)
func oct(n: Vector3) -> Vector2:
	var s: float = absf(n.x) + absf(n.y) + absf(n.z)
	var p: Vector2 = Vector2(n.x, n.z) / s
	if n.y < 0.0:
		p = Vector2((1.0 - absf(p.y)) * (1.0 if p.x >= 0.0 else -1.0), (1.0 - absf(p.x)) * (1.0 if p.y >= 0.0 else -1.0))
	return p
