extends Node3D

const PORT := 7777
const MAX_PLAYERS := 8
const MODEL_DIR := "res://models/"
const CHUNK_SIZE := 56.0
const CHUNK_RADIUS := 1
var world_root: Node3D
var ui_layer: CanvasLayer
var menu_panel: PanelContainer
var hud: Control
var stats_label: Label
var objective_label: Label
var status_label: Label
var join_ip: LineEdit
var local_player: CharacterBody3D
var players: Dictionary = {}
var enemies: Array[Node3D] = []
var loot_count := 0
var hunger := 100.0
var thirst := 100.0
var health := 100.0
var stamina := 100.0
var elapsed := 0.0
var game_active := false
var peer: ENetMultiplayerPeer
var extraction: Node3D
var rng := RandomNumberGenerator.new()
var loaded_chunks: Dictionary = {}
var stream_timer := 0.0
var model_cache: Dictionary = {}

func _ready() -> void:
	rng.randomize()
	_setup_input()
	_build_environment()
	_build_world()
	_build_ui()
	_show_menu()
	multiplayer.peer_connected.connect(_on_peer_connected)
	multiplayer.peer_disconnected.connect(_on_peer_disconnected)
	multiplayer.connected_to_server.connect(_on_connected_to_server)
	multiplayer.connection_failed.connect(_on_connection_failed)
	multiplayer.server_disconnected.connect(_on_server_disconnected)

func _process(delta: float) -> void:
	stream_timer += delta
	if stream_timer >= 0.6:
		stream_timer = 0.0
		_update_world_streaming()
	if not game_active:
		return
	elapsed += delta
	if int(elapsed) % 3 == 0 and fmod(elapsed, 1.0) < delta:
		hunger = maxf(0.0, hunger - 0.12)
		thirst = maxf(0.0, thirst - 0.22)
		if hunger <= 0.0 or thirst <= 0.0:
			health = maxf(0.0, health - 1.0)
		if local_player:
			_send_player_state()
		_update_hud()
	if health <= 0.0:
		_game_over()

func _setup_input() -> void:
	var bindings := {
		"move_forward": KEY_W, "move_back": KEY_S,
		"move_left": KEY_A, "move_right": KEY_D,
		"jump": KEY_SPACE, "sprint": KEY_SHIFT,
		"interact": KEY_E
	}
	for action in bindings:
		if not InputMap.has_action(action):
			InputMap.add_action(action)
		var key_event := InputEventKey.new()
		key_event.physical_keycode = bindings[action]
		InputMap.action_add_event(action, key_event)

func _build_environment() -> void:
	var env_node := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color(0.12, 0.22, 0.29)
	sky_mat.sky_horizon_color = Color(0.73, 0.59, 0.40)
	sky_mat.ground_bottom_color = Color(0.11, 0.12, 0.10)
	sky_mat.ground_horizon_color = Color(0.42, 0.36, 0.27)
	sky.sky_material = sky_mat
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = 0.72
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	env.fog_enabled = true
	env.fog_light_color = Color(0.48, 0.43, 0.34)
	env.fog_density = 0.0044
	env_node.environment = env
	add_child(env_node)

	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48.0, -32.0, 0.0)
	sun.light_energy = 1.25
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 24.0
	add_child(sun)

func _mat(color: Color, roughness := 0.9, metallic := 0.0) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = color
	m.roughness = roughness
	m.metallic = metallic
	return m


func _make_ground_material() -> StandardMaterial3D:
	var material := StandardMaterial3D.new()
	material.albedo_color = Color.WHITE
	material.albedo_texture = load("res://textures/Ground012_1K-JPG_Color.jpg") as Texture2D
	material.normal_enabled = true
	material.normal_texture = load("res://textures/Ground012_1K-JPG_NormalGL.jpg") as Texture2D
	material.normal_scale = 0.72
	material.roughness = 1.0
	material.roughness_texture = load("res://textures/Ground012_1K-JPG_Roughness.jpg") as Texture2D
	material.ao_enabled = true
	material.ao_texture = load("res://textures/Ground012_1K-JPG_AmbientOcclusion.jpg") as Texture2D
	material.ao_light_affect = 0.55
	material.uv1_scale = Vector3(70.0, 70.0, 1.0)
	return material

func _build_world() -> void:
	world_root = Node3D.new()
	world_root.name = "World"
	add_child(world_root)

	var ground := MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(320, 320)
	plane.subdivide_width = 4
	plane.subdivide_depth = 4
	ground.mesh = plane
	ground.position.y = -0.22
	ground.material_override = _make_ground_material()
	world_root.add_child(ground)

	var ground_body := StaticBody3D.new()
	var ground_shape := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = Vector3(320, 0.5, 320)
	ground_shape.shape = box
	ground_shape.position.y = -0.25
	ground_body.add_child(ground_shape)
	world_root.add_child(ground_body)

	_add_road(Vector3(0, -0.08, -28), Vector3(15, 0.18, 190))
	_add_road(Vector3(0, -0.07, -65), Vector3(100, 0.16, 12))
	_add_road(Vector3(45, -0.06, -10), Vector3(10, 0.14, 100))
	_add_road_markings()

	_add_model("building-sample-house-a.glb", Vector3(-23, 0, -42), 1.6, 0.2)
	_add_model("building-sample-tower-a.glb", Vector3(29, 0, -66), 1.9, -0.4)
	_add_model("tent-detailedclosed.glb", Vector3(-10, 0, -12), 1.8, 0.6)
	_add_model("garbage-truck.glb", Vector3(12, 0, -35), 1.7, 1.2)
	_add_model("sedan.glb", Vector3(-9, 0, -61), 1.7, -0.3)
	_add_model("van.glb", Vector3(43, 0, -23), 1.6, 2.0)
	_add_model("workbench.glb", Vector3(-27, 0, -44), 1.4, 0.0)

	# Expanded abandoned settlement: recognizable landmarks and salvage points.
	_add_model("building-sample-house-a.glb", Vector3(66, 0, -43), 1.85, -0.7)
	_add_model("building-sample-house-a.glb", Vector3(-69, 0, -91), 1.55, 1.1)
	_add_model("building-sample-tower-a.glb", Vector3(78, 0, -119), 1.65, 0.8)
	_add_model("tent-detailedclosed.glb", Vector3(36, 0, -96), 1.45, -0.5)
	_add_model("van.glb", Vector3(-53, 0, -25), 1.45, 0.4)
	_add_model("sedan.glb", Vector3(57, 0, -75), 1.45, 2.2)
	_add_model("fence-simple.glb", Vector3(-39, 0, -45), 1.8, 0.0)
	_add_model("fence-simple.glb", Vector3(-48, 0, -45), 1.8, 0.0)
	_add_model("fence-simple.glb", Vector3(58, 0, -48), 1.8, PI)
	_add_model("barrel.glb", Vector3(-30, 0, -40), 1.0, 0.3)
	_add_model("barrel.glb", Vector3(-32, 0, -41.5), 0.9, 1.2)
	_add_model("barrel.glb", Vector3(15, 0, -38), 1.0, -0.6)
	_add_model("barrel.glb", Vector3(17, 0, -38), 0.85, 0.8)


	for i in range(9):
		var p := Vector3(rng.randf_range(-48, 48), 0, rng.randf_range(-92, 24))
		_add_loot_crate(p, i)

	_add_enemy(Vector3(-18, 0.1, -24))
	_add_enemy(Vector3(18, 0.1, -32))

	extraction = _make_extraction(Vector3(0, 0, -112))
	world_root.add_child(extraction)
	_update_world_streaming()

func _update_world_streaming() -> void:
	if not is_instance_valid(world_root):
		return
	var focus := Vector3.ZERO
	if is_instance_valid(local_player):
		focus = local_player.global_position
	var center_x := int(floor(focus.x / CHUNK_SIZE))
	var center_z := int(floor(focus.z / CHUNK_SIZE))
	var desired: Dictionary = {}
	for x in range(center_x - CHUNK_RADIUS, center_x + CHUNK_RADIUS + 1):
		for z in range(center_z - CHUNK_RADIUS, center_z + CHUNK_RADIUS + 1):
			if absf(float(x) * CHUNK_SIZE) > 160.0 or absf(float(z) * CHUNK_SIZE) > 160.0:
				continue
			var coord := Vector2i(x, z)
			desired[coord] = true
			if not loaded_chunks.has(coord):
				_load_world_chunk(coord)
	for coord in loaded_chunks.keys():
		if not desired.has(coord):
			var old_chunk: Node3D = loaded_chunks[coord]
			if is_instance_valid(old_chunk):
				old_chunk.queue_free()
			loaded_chunks.erase(coord)

func _load_world_chunk(coord: Vector2i) -> void:
	var chunk := Node3D.new()
	chunk.name = "WorldChunk_%d_%d" % [coord.x, coord.y]
	world_root.add_child(chunk)
	loaded_chunks[coord] = chunk
	var chunk_rng := RandomNumberGenerator.new()
	chunk_rng.seed = abs(hash(coord)) + 1
	for i in range(3):
		var x := float(coord.x) * CHUNK_SIZE + chunk_rng.randf_range(-CHUNK_SIZE * 0.5, CHUNK_SIZE * 0.5)
		var z := float(coord.y) * CHUNK_SIZE + chunk_rng.randf_range(-CHUNK_SIZE * 0.5, CHUNK_SIZE * 0.5)
		if absf(x) > 156.0 or absf(z) > 156.0:
			continue
		if Vector2(x, z).length() < 19.0 or (absf(x) < 12.0 and z < 12.0 and z > -120.0):
			continue
		var tree_name := "tree-pinedefaulta.glb" if i % 3 != 0 else "tree-oak.glb"
		var tree_scale := chunk_rng.randf_range(0.78, 1.28)
		var tree_yaw := chunk_rng.randf_range(-PI, PI)
		_add_model(tree_name, Vector3(x, 0.0, z), tree_scale, tree_yaw, chunk)
	for i in range(1):
		var x := float(coord.x) * CHUNK_SIZE + chunk_rng.randf_range(-CHUNK_SIZE * 0.5, CHUNK_SIZE * 0.5)
		var z := float(coord.y) * CHUNK_SIZE + chunk_rng.randf_range(-CHUNK_SIZE * 0.5, CHUNK_SIZE * 0.5)
		if absf(x) > 156.0 or absf(z) > 156.0 or Vector2(x, z).length() < 13.0:
			continue
		var rock_name := "rock-largea.glb" if i % 2 == 0 else "rock-largec.glb"
		var rock_scale := chunk_rng.randf_range(0.55, 1.45)
		var rock_yaw := chunk_rng.randf_range(-PI, PI)
		_add_model(rock_name, Vector3(x, 0.0, z), rock_scale, rock_yaw, chunk)

func _add_road_markings() -> void:
	# Faded center dashes make the main asphalt route easier to read while exploring.
	for i in range(12):
		var dash := MeshInstance3D.new()
		var dash_mesh := BoxMesh.new()
		dash_mesh.size = Vector3(0.22, 0.025, 3.2)
		dash.mesh = dash_mesh
		dash.position = Vector3(0.0, 0.025, -15.0 - float(i) * 8.0)
		dash.material_override = _mat(Color(0.62, 0.52, 0.34), 0.95)
		world_root.add_child(dash)

func _add_road(pos: Vector3, size: Vector3) -> void:
	var mesh := MeshInstance3D.new()
	var b := BoxMesh.new()
	b.size = size
	mesh.mesh = b
	mesh.position = pos
	mesh.material_override = _mat(Color(0.19, 0.19, 0.17))
	world_root.add_child(mesh)

func _add_model(
	file_name: String, pos: Vector3, scale_value: float, yaw: float, parent: Node3D = null
) -> void:
	var path := MODEL_DIR + file_name
	var target_parent: Node3D = parent if parent != null else world_root
	if not model_cache.has(file_name):
		if ResourceLoader.exists(path):
			var loaded_resource: Resource = load(path)
			model_cache[file_name] = loaded_resource if loaded_resource is PackedScene else null
		else:
			model_cache[file_name] = null
	var packed: PackedScene = model_cache.get(file_name) as PackedScene
	if packed != null:
		var instance := packed.instantiate()
		if instance is Node3D:
			instance.position = pos
			instance.rotation.y = yaw
			instance.scale = Vector3.ONE * scale_value
			for item in instance.find_children("*", "GeometryInstance3D", true, false):
				var geometry := item as GeometryInstance3D
				geometry.visibility_range_end = 46.0
			target_parent.add_child(instance)
			return
	_add_fallback_prop(pos, scale_value, file_name, target_parent)

func _add_fallback_prop(
	pos: Vector3, scale_value: float, _kind: String, parent: Node3D = null
) -> void:
	var node := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = Vector3(2.5, 2.5, 2.5) * scale_value
	node.mesh = mesh
	node.position = pos + Vector3(0, 1.1 * scale_value, 0)
	node.material_override = _mat(Color(0.30, 0.31, 0.28))
	if parent != null:
		parent.add_child(node)
	else:
		world_root.add_child(node)

func _add_loot_crate(pos: Vector3, index: int) -> void:
	var body := StaticBody3D.new()
	body.name = "SupplyCrate_%02d" % index
	body.position = pos + Vector3(0, 0.55, 0)
	body.add_to_group("loot")
	body.set_meta("loot_kind", index % 3)
	var chest_visual_added := false
	var chest_path := MODEL_DIR + "chest.glb"
	if ResourceLoader.exists(chest_path):
		var chest_scene := load(chest_path) as PackedScene
		if chest_scene != null:
			var chest_instance := chest_scene.instantiate()
			if chest_instance is Node3D:
				chest_instance.position = Vector3(0.0, -0.48, 0.0)
				chest_instance.scale = Vector3.ONE * 0.88
				body.add_child(chest_instance)
				chest_visual_added = true
	if not chest_visual_added:
		var mesh := MeshInstance3D.new()
		var cube := BoxMesh.new()
		cube.size = Vector3(1.15, 1.05, 1.0)
		mesh.mesh = cube
		mesh.material_override = _mat(Color(0.39, 0.25, 0.13))
		body.add_child(mesh)
		var lid := MeshInstance3D.new()
		var lid_mesh := BoxMesh.new()
		lid_mesh.size = Vector3(1.2, 0.13, 1.05)
		lid.mesh = lid_mesh
		lid.position.y = 0.57
		lid.material_override = _mat(Color(0.58, 0.40, 0.21))
		body.add_child(lid)
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(1.25, 1.2, 1.1)
	collision.shape = shape
	body.add_child(collision)
	world_root.add_child(body)

func _add_enemy(pos: Vector3) -> void:
	var enemy := CharacterBody3D.new()
	enemy.name = "Wanderer"
	enemy.set_script(load("res://scripts/enemy.gd"))
	enemy.game = self
	enemy.position = pos
	world_root.add_child(enemy)
	enemies.append(enemy)

func _make_extraction(pos: Vector3) -> Node3D:
	var root := Node3D.new()
	root.name = "ExtractionBeacon"
	root.position = pos
	var pole := MeshInstance3D.new()
	var cylinder := CylinderMesh.new()
	cylinder.top_radius = 0.22
	cylinder.bottom_radius = 0.32
	cylinder.height = 3.5
	pole.mesh = cylinder
	pole.position.y = 1.75
	pole.material_override = _mat(Color(0.29, 0.32, 0.28), 0.4, 0.5)
	root.add_child(pole)
	var beacon := MeshInstance3D.new()
	var sphere := SphereMesh.new()
	sphere.radius = 0.6
	sphere.height = 1.2
	beacon.mesh = sphere
	beacon.position.y = 3.8
	var glow := _mat(Color(1.0, 0.67, 0.18), 0.3, 0.0)
	glow.emission_enabled = true
	glow.emission = Color(1.0, 0.45, 0.08)
	glow.emission_energy_multiplier = 1.5
	beacon.material_override = glow
	root.add_child(beacon)
	return root

func _build_ui() -> void:
	ui_layer = CanvasLayer.new()
	add_child(ui_layer)
	var root := Control.new()
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	ui_layer.add_child(root)

	menu_panel = PanelContainer.new()
	menu_panel.anchor_left = 0.5
	menu_panel.anchor_top = 0.5
	menu_panel.anchor_right = 0.5
	menu_panel.anchor_bottom = 0.5
	menu_panel.offset_left = -205
	menu_panel.offset_top = -225
	menu_panel.offset_right = 205
	menu_panel.offset_bottom = 225
	var panel_style := StyleBoxFlat.new()
	panel_style.bg_color = Color(0.055, 0.075, 0.07, 0.96)
	panel_style.border_color = Color(0.62, 0.49, 0.29)
	panel_style.set_border_width_all(2)
	panel_style.set_corner_radius_all(16)
	panel_style.content_margin_left = 22
	panel_style.content_margin_right = 22
	panel_style.content_margin_top = 20
	panel_style.content_margin_bottom = 20
	menu_panel.add_theme_stylebox_override("panel", panel_style)
	root.add_child(menu_panel)

	var menu := VBoxContainer.new()
	menu.add_theme_constant_override("separation", 10)
	menu_panel.add_child(menu)
	var title := Label.new()
	title.text = "W A S T E L A N D"
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	title.add_theme_font_size_override("font_size", 29)
	title.add_theme_color_override("font_color", Color(0.91, 0.78, 0.55))
	menu.add_child(title)
	var subtitle := Label.new()
	subtitle.text = "CO-OP SURVIVAL  •  EXPLORE  •  EXTRACT"
	subtitle.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	subtitle.add_theme_font_size_override("font_size", 11)
	subtitle.add_theme_color_override("font_color", Color(0.70, 0.73, 0.66))
	menu.add_child(subtitle)
	var offline := _make_button("PLAY SOLO", menu)
	offline.pressed.connect(start_offline)
	var host := _make_button("HOST LAN GAME", menu)
	host.pressed.connect(start_host)
	join_ip = LineEdit.new()
	join_ip.placeholder_text = "Host local IP (e.g. 192.168.1.5)"
	join_ip.text = "192.168.1.5"
	menu.add_child(join_ip)
	var join := _make_button("JOIN LAN GAME", menu)
	join.pressed.connect(start_join)
	status_label = Label.new()
	status_label.text = "Explore the abandoned valley. Find 5 supply crates."
	status_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	status_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	status_label.add_theme_color_override("font_color", Color(0.79, 0.80, 0.72))
	menu.add_child(status_label)

	hud = Control.new()
	hud.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	hud.visible = false
	root.add_child(hud)

	stats_label = Label.new()
	stats_label.position = Vector2(18, 14)
	stats_label.add_theme_font_size_override("font_size", 17)
	stats_label.add_theme_color_override("font_color", Color(0.95, 0.91, 0.79))
	hud.add_child(stats_label)

	objective_label = Label.new()
	objective_label.anchor_left = 0.5
	objective_label.anchor_right = 0.5
	objective_label.offset_left = -160
	objective_label.offset_right = 160
	objective_label.offset_top = 14
	objective_label.offset_bottom = 48
	objective_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	objective_label.add_theme_font_size_override("font_size", 16)
	objective_label.add_theme_color_override("font_color", Color(1.0, 0.83, 0.50))
	hud.add_child(objective_label)

	_add_hold_button(hud, "▲", Vector2(92, -166), "move_forward")
	_add_hold_button(hud, "▼", Vector2(92, -78), "move_back")
	_add_hold_button(hud, "◀", Vector2(8, -122), "move_left")
	_add_hold_button(hud, "▶", Vector2(176, -122), "move_right")
	_add_hold_button(hud, "SPRINT", Vector2(-170, -116), "sprint", true)
	_add_hold_button(hud, "JUMP", Vector2(-170, -66), "jump", true)
	var interact := _make_hud_button(hud, "SEARCH", Vector2(-170, -174))
	interact.pressed.connect(_interact)
	var view := _make_hud_button(hud, "VIEW", Vector2(-92, -66))
	view.pressed.connect(_toggle_view)

func _make_button(text_value: String, parent: Control) -> Button:
	var b := Button.new()
	b.text = text_value
	b.custom_minimum_size = Vector2(0, 42)
	b.add_theme_font_size_override("font_size", 16)
	parent.add_child(b)
	return b

func _make_hud_button(parent: Control, text_value: String, bottom_right_offset: Vector2) -> Button:
	var b := Button.new()
	b.text = text_value
	b.custom_minimum_size = Vector2(78, 48)
	b.anchor_left = 1.0
	b.anchor_top = 1.0
	b.anchor_right = 1.0
	b.anchor_bottom = 1.0
	b.offset_left = bottom_right_offset.x
	b.offset_top = bottom_right_offset.y
	b.offset_right = bottom_right_offset.x + 78
	b.offset_bottom = bottom_right_offset.y + 48
	b.add_theme_font_size_override("font_size", 13)
	parent.add_child(b)
	return b

func _add_hold_button(
	parent: Control, text_value: String, offset: Vector2, action: String, right_side := false
) -> void:
	var b := Button.new()
	b.text = text_value
	b.custom_minimum_size = Vector2(76, 52)
	if right_side:
		b.anchor_left = 1.0
		b.anchor_right = 1.0
		b.offset_left = offset.x
		b.offset_right = offset.x + 76
	else:
		b.anchor_left = 0.0
		b.anchor_right = 0.0
		b.offset_left = offset.x
		b.offset_right = offset.x + 76
	b.anchor_top = 1.0
	b.anchor_bottom = 1.0
	b.offset_top = offset.y
	b.offset_bottom = offset.y + 52
	b.add_theme_font_size_override("font_size", 14)
	parent.add_child(b)
	b.button_down.connect(func(): Input.action_press(action))
	b.button_up.connect(func(): Input.action_release(action))
	b.tree_exiting.connect(func(): Input.action_release(action))

func _show_menu() -> void:
	menu_panel.visible = true
	hud.visible = false
	game_active = false

func _start_game(networked: bool) -> void:
	menu_panel.visible = false
	hud.visible = true
	game_active = true
	hunger = 100.0
	thirst = 100.0
	health = 100.0
	stamina = 100.0
	loot_count = 0
	elapsed = 0.0
	_update_hud()
	if not networked:
		_spawn_player(1, true)

func start_offline() -> void:
	if multiplayer.multiplayer_peer:
		multiplayer.multiplayer_peer.close()
		multiplayer.multiplayer_peer = null
	players.clear()
	_start_game(false)
	status_label.text = "Solo expedition started."

func start_host() -> void:
	peer = ENetMultiplayerPeer.new()
	var err := peer.create_server(PORT, MAX_PLAYERS)
	if err != OK:
		status_label.text = "Could not host. Try Solo or check network."
		return
	multiplayer.multiplayer_peer = peer
	players.clear()
	_start_game(true)
	_spawn_player(multiplayer.get_unique_id(), true)
	status_label.text = "LAN host ready • Port 7777 • Share your local IP."

func start_join() -> void:
	var address := join_ip.text.strip_edges()
	if address.is_empty():
		status_label.text = "Enter the host device's local IP."
		return
	peer = ENetMultiplayerPeer.new()
	var err := peer.create_client(address, PORT)
	if err != OK:
		status_label.text = "Could not connect. Check the host IP."
		return
	multiplayer.multiplayer_peer = peer
	players.clear()
	_start_game(true)
	status_label.text = "Connecting to " + address + "..."

func _on_connected_to_server() -> void:
	status_label.text = "Connected to host. Stay on the same Wi-Fi network."

func _on_connection_failed() -> void:
	status_label.text = "Connection failed. Check IP and Wi-Fi, then retry."

func _on_server_disconnected() -> void:
	status_label.text = "Host disconnected."
	_show_menu()

func _on_peer_connected(id: int) -> void:
	if not multiplayer.is_server():
		return
	for existing_id in players.keys():
		rpc_id(id, "spawn_network_player", int(existing_id))
	rpc("spawn_network_player", id)

func _on_peer_disconnected(id: int) -> void:
	if players.has(id):
		players[id].queue_free()
		players.erase(id)

@rpc("authority", "call_local", "reliable")
func spawn_network_player(id: int) -> void:
	if players.has(id):
		return
	_spawn_player(id, id == multiplayer.get_unique_id())

func _spawn_player(id: int, is_local: bool) -> void:
	var p := CharacterBody3D.new()
	p.name = "Player_%d" % id
	p.set_script(load("res://scripts/player.gd"))
	p.is_local_player = is_local
	p.game = self
	p.position = Vector3(0, 0.15, 2) if id == 1 else Vector3(float((id % 3) * 3), 0.15, float(-id * 2))
	p.set_multiplayer_authority(id)
	world_root.add_child(p)
	players[id] = p
	if is_local:
		local_player = p
		_update_world_streaming()
	for enemy in enemies:
		if is_local:
			enemy.target = p

func send_player_state(id: int, pos: Vector3, yaw: float) -> void:
	if not multiplayer.multiplayer_peer:
		return
	if multiplayer.multiplayer_peer.get_connection_status() != MultiplayerPeer.CONNECTION_CONNECTED:
		return
	if multiplayer.is_server():
		rpc("apply_player_state", id, pos, yaw)
	else:
		rpc_id(1, "relay_player_state", id, pos, yaw)

@rpc("any_peer", "call_remote", "unreliable_ordered")
func relay_player_state(id: int, pos: Vector3, yaw: float) -> void:
	if multiplayer.is_server():
		rpc("apply_player_state", id, pos, yaw)

@rpc("authority", "call_local", "unreliable_ordered")
func apply_player_state(id: int, pos: Vector3, yaw: float) -> void:
	if players.has(id) and id != multiplayer.get_unique_id():
		players[id].set_remote_target(pos, yaw)

func _send_player_state() -> void:
	if local_player and multiplayer.multiplayer_peer:
		var player_position := local_player.global_position
		var player_yaw := local_player.rotation.y
		send_player_state(multiplayer.get_unique_id(), player_position, player_yaw)

func _interact() -> void:
	if local_player:
		local_player.try_interact()

func collect_loot(crate: Node3D) -> void:
	if not is_instance_valid(crate):
		return
	var kind := int(crate.get_meta("loot_kind", 0))
	if kind == 0:
		hunger = minf(100.0, hunger + 28.0)
	elif kind == 1:
		thirst = minf(100.0, thirst + 32.0)
	else:
		health = minf(100.0, health + 24.0)
	loot_count += 1
	crate.queue_free()
	_update_hud()
	if loot_count >= 5:
		status_label.text = "Supplies secured. Reach the extraction beacon!"
		objective_label.text = "RETURN TO THE BEACON"

func take_damage(amount: float) -> void:
	health = maxf(0.0, health - amount)
	_update_hud()

func _update_hud() -> void:
	if not stats_label:
		return
	stats_label.text = "HEALTH  %03d   FOOD  %03d   WATER  %03d" % [
		int(health), int(hunger), int(thirst)
	]
	objective_label.text = "SUPPLIES  %d / 5     •     FIND THE BEACON" % mini(loot_count, 5)

func _toggle_view() -> void:
	if local_player:
		local_player.toggle_camera()

func _game_over() -> void:
	game_active = false
	menu_panel.visible = true
	status_label.text = "Expedition ended. Start again and manage food, water and distance."

func check_extraction() -> void:
	if local_player and loot_count >= 5:
		var distance_to_beacon := local_player.global_position.distance_to(extraction.global_position)
		if distance_to_beacon >= 5.0:
			return
		game_active = false
		menu_panel.visible = true
		status_label.text = "EXTRACTION SUCCESSFUL • You survived the wasteland."

func _process_extraction() -> void:
	if game_active:
		check_extraction()
