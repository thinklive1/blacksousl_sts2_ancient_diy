extends SceneTree

func _initialize() -> void:
	var source := OS.get_cmdline_user_args()[0]
	for lang in ["eng", "zhs"]:
		var relative := "bs_ancient/localization/%s/" % lang
		var files := DirAccess.get_files_at(source.path_join(relative))
		if not files.has("relics.json"):
			quit(1)
			return
		for file in files:
			if file.ends_with(".json"):
				var packed := FileAccess.get_sha256("res://" + relative + file)
				if packed.is_empty() or packed != FileAccess.get_sha256(source.path_join(relative + file)):
					push_error("Missing or stale packed file: " + relative + file)
					quit(1)
					return
	quit(0)
