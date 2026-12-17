# Platzhalter-Aussehen je Zombie-Art (Lord 17.12. „mach den besten Platzhalter“), Schritt 1 von 2:
# schreibt je Körper die Ruhehaltung des LOD0-Netzes (Ecken, UV, Dreiecke) und die Albedo als PNG in einen Arbeitsordner.
# Schritt 2: python3 tools/zombies/aussehen_masken.py <Arbeitsordner> game/assets/zombies  (Teile-Masken *_teile.png)
# Aufruf: godot --headless --path game -s ../tools/zombies/aussehen_export.gd -- <Arbeitsordner>
extends SceneTree

func _init():
	var out: String = OS.get_cmdline_user_args()[0]
	DirAccess.make_dir_recursive_absolute(out)
	var d := "res://assets/zombies/"
	for f in DirAccess.get_files_at(d):
		if not f.ends_with("_lod0.res"): continue
		var n := f.trim_suffix("_lod0.res")
		var a := (load(d + f) as Mesh).surface_get_arrays(0)
		var v: PackedVector3Array = a[Mesh.ARRAY_VERTEX]
		var uv: PackedVector2Array = a[Mesh.ARRAY_TEX_UV]
		var idx: PackedInt32Array = a[Mesh.ARRAY_INDEX]
		var fa := FileAccess.open(out.path_join(n + "_netz.bin"), FileAccess.WRITE)
		fa.store_32(v.size()); fa.store_32(idx.size())
		for i in v.size():
			fa.store_float(v[i].x); fa.store_float(v[i].y); fa.store_float(v[i].z); fa.store_float(uv[i].x); fa.store_float(uv[i].y)
		for i in idx: fa.store_32(i)
		fa.close()
		var img: Image = (load(d + n + "_albedo.res") as Image).duplicate()
		if img.is_compressed(): img.decompress()
		img.clear_mipmaps()
		img.save_png(out.path_join(n + "_albedo.png"))
		print("EXPORT ", n, " ", v.size(), " Ecken")
	quit(0)
