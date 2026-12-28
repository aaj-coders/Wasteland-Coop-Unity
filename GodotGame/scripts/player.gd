extends CharacterBody3D

var is_local_player := true
var game: Node
var camera_pivot: Node3D
var camera: Camera3D
var yaw := 0.0
var pitch := -0.12
var target_position := Vector3.ZERO
var target_yaw := 0.0
var look_touch_id := -1
var camera_first_person := false
var sync_timer := 0.0
var character_visual: Node3D
var animation_name: StringName = &""

func _ready() -> void:
	target_position = global_position
	var collision := CollisionShape3D.new()
	var capsule_shape := CapsuleShape3D.new()
	capsule_shape.radius = 0.34
	capsule_shape.height = 1.8
	collision.shape = capsule_shape
	collision.position.y = 0.9
	add_child(collision)

	character_visual = Node3D.new()
	character_visual.name = "HumanoidVisual"
	character_visual.set_script(load("res://scripts/humanoid_visual.gd"))
	character_visual.set("hostile", false)
	add_child(character_visual)

	camera_pivot = Node3D.new()
	camera_pivot.position.y = 1.48
	add_child(camera_pivot)
	camera = Camera3D.new()
	camera.position = Vector3(0, 0.52, 4.8)
	camera.rotation.x = deg_to_rad(-8.0)
	camera.near = 0.05
	camera.far = 95.0
	camera.current = is_local_player
	camera_pivot.add_child(camera)

func _physics_process(delta: float) -> void:
	if not is_local_player:
		return
	var input_vector := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var move_basis := camera_pivot.global_transform.basis
	var direction := move_basis.x * input_vector.x - move_basis.z * input_vector.y
	direction.y = 0.0
	direction = direction.normalized()
	var speed := 7.0 if Input.is_action_pressed("sprint") else 4.4
	if Input.is_action_pressed("sprint") and input_vector.length() > 0.1:
		game.stamina = maxf(0.0, game.stamina - 22.0 * delta)
		if game.stamina <= 0.0:
			speed = 4.4
	else:
		game.stamina = minf(100.0, game.stamina + 14.0 * delta)
	velocity.x = move_toward(velocity.x, direction.x * speed, 20.0 * delta)
	velocity.z = move_toward(velocity.z, direction.z * speed, 20.0 * delta)
	if not is_on_floor():
		velocity.y -= 22.0 * delta
	elif Input.is_action_just_pressed("jump"):
		velocity.y = 7.0
	move_and_slide()
	camera_pivot.rotation = Vector3(pitch, 0.0, 0.0)
	rotation.y = yaw
	_update_character_animation(Vector2(velocity.x, velocity.z).length())
	sync_timer += delta
	if sync_timer >= 0.08:
		sync_timer = 0.0
		if game and multiplayer.multiplayer_peer:
			game.send_player_state(multiplayer.get_unique_id(), global_position, rotation.y)
	if game and game.extraction:
		game._process_extraction()

func _update_character_animation(horizontal_speed: float) -> void:
	if character_visual == null:
		return
	var desired: StringName = &"idle-subtle"
	if not is_on_floor():
		desired = &"jump-2"
	elif horizontal_speed > 6.0:
		desired = &"sprint"
	elif horizontal_speed > 0.45:
		desired = &"walk"
	if desired != animation_name:
		animation_name = desired
		character_visual.call("play_motion", desired, 1.0)

func _unhandled_input(event: InputEvent) -> void:
	if not is_local_player:
		return
	if event is InputEventScreenTouch:
		if event.pressed and event.position.x > get_viewport().get_visible_rect().size.x * 0.42:
			look_touch_id = event.index
		elif not event.pressed and event.index == look_touch_id:
			look_touch_id = -1
	elif event is InputEventScreenDrag and event.index == look_touch_id:
		yaw -= event.relative.x * 0.0045
		pitch = clampf(pitch - event.relative.y * 0.0035, -0.85, 0.42)
	elif event is InputEventMouseMotion and Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT):
		yaw -= event.relative.x * 0.004
		pitch = clampf(pitch - event.relative.y * 0.003, -0.85, 0.42)

func try_interact() -> void:
	if not is_local_player or not camera:
		return
	var origin := camera.global_position
	var end := origin - camera.global_transform.basis.z * 5.0
	var query := PhysicsRayQueryParameters3D.create(origin, end)
	query.collide_with_areas = true
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	if hit and hit.collider is Node and hit.collider.is_in_group("loot"):
		game.collect_loot(hit.collider)
	elif game and game.extraction and game.loot_count >= 5:
		game.check_extraction()

func set_remote_target(pos: Vector3, new_yaw: float) -> void:
	target_position = pos
	target_yaw = new_yaw

func _process(delta: float) -> void:
	if not is_local_player:
		var previous_position := global_position
		global_position = global_position.lerp(target_position, minf(1.0, delta * 12.0))
		rotation.y = lerp_angle(rotation.y, target_yaw, minf(1.0, delta * 12.0))
		var remote_speed := previous_position.distance_to(global_position) / maxf(delta, 0.001)
		_update_character_animation(remote_speed)

func toggle_camera() -> void:
	camera_first_person = not camera_first_person
	if camera_first_person:
		camera.position = Vector3(0, 0.1, 0.08)
		camera.rotation.x = deg_to_rad(-2.0)
		character_visual.scale = Vector3.ZERO
	else:
		camera.position = Vector3(0, 0.52, 4.8)
		camera.rotation.x = deg_to_rad(-8.0)
		character_visual.scale = Vector3.ONE
