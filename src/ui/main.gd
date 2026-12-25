extends Control

func _on_play_button_button_down() -> void:
	var err := get_tree().change_scene_to_file("res://scenes/world_selector.tscn")
	if err != OK:
		push_error("Failed to change scene: %s" % err)

func _on_quit_button_button_down() -> void:
	get_tree().quit()
