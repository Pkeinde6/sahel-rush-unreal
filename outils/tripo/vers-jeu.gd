extends SceneTree
# GLB de Tripo -> maillage du jeu (versions allegees comprises) + images. godot --headless --path JEU --script vers-jeu.gd -- entree.glb nom hauteur_m quart_de_tours
func _init() -> void:
	var a := OS.get_cmdline_user_args()
	var d := GLTFDocument.new()
	var e := GLTFState.new()
	e.handle_binary_image = GLTFState.HANDLE_BINARY_EMBED_AS_UNCOMPRESSED
	if d.append_from_file(a[0], e) != OK:
		print("ILLISIBLE")
		quit(1)
		return
	var n := d.generate_scene(e)
	var k := float(a[2])
	var t := Transform3D(Basis(Vector3.UP, float(a[3]) * PI / 2.0).scaled(Vector3.ONE * k), Vector3.ZERO)
	var im := ImporterMesh.new()
	var mat: BaseMaterial3D
	for o: MeshInstance3D in n.find_children("*", "MeshInstance3D", true, false):
		var l := o.transform
		var p := o.get_parent()
		while p is Node3D:
			l = (p as Node3D).transform * l
			p = p.get_parent()
		for s in o.mesh.get_surface_count():
			var st := SurfaceTool.new()
			st.append_from(o.mesh, s, t * l)
			st.generate_tangents()
			mat = o.mesh.surface_get_material(s)
			im.add_surface(Mesh.PRIMITIVE_TRIANGLES, st.commit_to_arrays())
	im.generate_lods(60.0, 60.0, [])
	var m := im.get_mesh()
	var R := "res://modeles/tripo/" + a[1]
	ResourceSaver.save(m, R + ".res", ResourceSaver.FLAG_COMPRESS)
	for q: Array in [["", mat.albedo_texture, 0.9], ["_n", mat.normal_texture, 0.92], ["_r", mat.roughness_texture, 0.85]]:
		if q[1]:
			var i: Image = q[1].get_image()
			if i.is_compressed():
				i.decompress()
			i.convert(Image.FORMAT_RGB8)
			i.save_webp(ProjectSettings.globalize_path(R + q[0] + ".webp"), true, q[2])
	print("OK ", m.get_aabb(), " sommets ", m.surface_get_array_len(0), " triangles ", m.surface_get_array_index_len(0) / 3, " versions ", im.get_surface_lod_count(0))
	quit()
