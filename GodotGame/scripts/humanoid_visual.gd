extends Node3D

const MODEL_PATH := "res://models/realistic-male-character-animated.glb"
var hostile := false
var animation_player: AnimationPlayer
var current_animation: StringName = &""
var fallback_left_arm: Node3D
var fallback_right_arm: Node3D
var fallback_left_leg: Node3D
var fallback_right_leg: Node3D
var fallback_time := 0.0
var fallback_moving := false

func _ready() -> void:
	if ResourceLoader.exists(MODEL_PATH):
		var packed := load(MODEL_PATH) as PackedScene
		if packed != null:
			var model := packed.instantiate()
			if model is Node3D:
				model.scale = Vector3.ONE * 0.94
				add_child(model)
				animation_player = _find_animation_player(model)
				if animation_player != null:
					play_motion(&"idle-subtle")
					return
	_build_fallback_humanoid()

func _find_animation_player(root: Node) -> AnimationPlayer:
	if root is AnimationPlayer:
		return root as AnimationPlayer
	for child in root.get_children():
		var found := _find_animation_player(child)
		if found != null:
			return found
	return null

func play_motion(animation: StringName, speed_scale: float = 1.0) -> void:
	if animation_player == null:
		fallback_moving = animation != &"idle-subtle"
		return
	if animation_player.has_animation(animation):
		var clip := animation_player.get_animation(animation)
		if animation == &"jump-2":
			clip.loop_mode = Animation.LOOP_NONE
		else:
			clip.loop_mode = Animation.LOOP_LINEAR
		if current_animation != animation:
			current_animation = animation
			animation_player.play(animation, 0.16)
		animation_player.speed_scale = speed_scale

func _process(delta: float) -> void:
	if animation_player != null:
		return
	fallback_time += delta
	var swing := sin(fallback_time * 8.0) * 0.42
	if not fallback_moving:
		swing = sin(fallback_time * 1.7) * 0.025
	if fallback_left_arm != null:
		fallback_left_arm.rotation.x = swing
		fallback_right_arm.rotation.x = -swing
		fallback_left_leg.rotation.x = -swing
		fallback_right_leg.rotation.x = swing

func _build_fallback_humanoid() -> void:
	var jacket := _material(Color(0.25, 0.31, 0.27))
	var trousers := _material(Color(0.20, 0.23, 0.21))
	var skin := _material(Color(0.48, 0.35, 0.27))
	var boots := _material(Color(0.12, 0.11, 0.09))
	if hostile:
		jacket.albedo_color = Color(0.34, 0.29, 0.22)
	_make_capsule(Vector3(0, 1.18, 0), 0.27, 0.78, jacket)
	_make_capsule(Vector3(0, 1.64, 0), 0.145, 0.30, skin)
	_make_capsule(Vector3(0, 0.78, 0), 0.18, 0.26, trousers)
	fallback_left_arm = _make_limb_pivot(Vector3(-0.32, 1.43, 0), 0.105, 0.64, jacket)
	fallback_right_arm = _make_limb_pivot(Vector3(0.32, 1.43, 0), 0.105, 0.64, jacket)
	fallback_left_leg = _make_limb_pivot(Vector3(-0.15, 0.76, 0), 0.13, 0.78, trousers)
	fallback_right_leg = _make_limb_pivot(Vector3(0.15, 0.76, 0), 0.13, 0.78, trousers)
	_make_box(Vector3(-0.15, 0.13, -0.07), Vector3(0.25, 0.18, 0.40), boots)
	_make_box(Vector3(0.15, 0.13, -0.07), Vector3(0.25, 0.18, 0.40), boots)
	_make_box(Vector3(0, 1.12, 0.31), Vector3(0.46, 0.52, 0.22), trousers)

func _material(color: Color) -> StandardMaterial3D:
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.roughness = 0.88
	return material

func _make_capsule(
	pos: Vector3, radius: float, height: float, material: Material
) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	var mesh := CapsuleMesh.new()
	mesh.radius = radius
	mesh.height = height
	node.mesh = mesh
	node.position = pos
	node.material_override = material
	add_child(node)
	return node

func _make_limb_pivot(pos: Vector3, radius: float, height: float, material: Material) -> Node3D:
	var pivot := Node3D.new()
	pivot.position = pos
	add_child(pivot)
	var limb := MeshInstance3D.new()
	var mesh := CapsuleMesh.new()
	mesh.radius = radius
	mesh.height = height
	limb.mesh = mesh
	limb.position.y = -height * 0.42
	limb.material_override = material
	pivot.add_child(limb)
	return pivot

func _make_box(pos: Vector3, size: Vector3, material: Material) -> void:
	var node := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	node.mesh = mesh
	node.position = pos
	node.material_override = material
	add_child(node)
