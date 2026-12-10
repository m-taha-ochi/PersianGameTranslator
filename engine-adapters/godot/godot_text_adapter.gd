extends SceneTree
# Run with: godot --headless --script godot_text_adapter.gd -- <project-root> <output.tsv>
# Finds translation calls in GDScript source; does not rewrite project files.

func _initialize() -> void:
    var args := OS.get_cmdline_user_args()
    if args.size() != 2:
        push_error("usage: godot_text_adapter <project-root> <output.tsv>")
        quit(2)
        return
    var root := args[0]
    var output := FileAccess.open(args[1], FileAccess.WRITE)
    if output == null:
        quit(3)
        return
    output.store_line("file\tline\tkey")
    var files := _collect(root)
    var pattern := RegEx.new()
    pattern.compile('(?:tr|tr_n)\\s*\\(\\s*"((?:[^"\\\\]|\\\\.)*)"')
    for path in files:
        var source := FileAccess.get_file_as_string(path)
        var lines := source.split("\n")
        for index in lines.size():
            var found := pattern.search(lines[index])
            if found:
                output.store_line("%s\t%d\t%s" % [path.replace(root, ""), index + 1, found.get_string(1)])
    output.close()
    quit(0)

func _collect(root: String) -> Array[String]:
    var result: Array[String] = []
    var dir := DirAccess.open(root)
    if dir == null:
        return result
    dir.list_dir_begin()
    var name := dir.get_next()
    while name != "":
        if name != "." and name != ".." and name != ".godot":
            var full := root.path_join(name)
            if dir.current_is_dir():
                result.append_array(_collect(full))
            elif name.ends_with(".gd"):
                result.append(full)
        name = dir.get_next()
    dir.list_dir_end()
    return result
