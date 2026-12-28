extends CharacterBody3D

var game: Node
var target: Node3D
var attack_cooldown := 0.0
var character_visual: Node3D
var animation_name: StringName = &""

func _ready() -> void:
	var collision := CollisionShape3D.new()
	var shape := CapsuleShape3D.new()
	shape.radius = 0.34
	shape.height = 1.8
	collision.shape = shape
	collision.position.y = 0.9
	add_child(collision)
	character_visual = Node3D.new()
	character_visual.name = "HumanoidVisual"
	character_visual.set_script(load("res://scripts/humanoid_visual.gd"))
	character_visual.set("hostile", true)
	add_child(character_visual)

func _set_animation(animation: StringName) -> void:
	if character_visual != null and animation_name != animation:
		animation_name = animation
		character_visual.call("play_motion", animation, 0.92)

func _physics_process(delta: float) -> void:
	attack_cooldown = maxf(0.0, attack_cooldown - delta)
	if not is_instance_valid(target):
		_set_animation(&"idle-subtle")
		return
	var distance := global_position.distance_to(target.global_position)
	if distance > 34.0:
		velocity.x = move_toward(velocity.x, 0.0, 5.0 * delta)
		velocity.z = move_toward(velocity.z, 0.0, 5.0 * delta)
		if not is_on_floor():
			velocity.y -= 22.0 * delta
		move_and_slide()
		_set_animation(&"idle-subtle")
		return
	var direction := target.global_position - global_position
	direction.y = 0.0
	if direction.length() > 0.1:
		direction = direction.normalized()
		velocity.x = move_toward(velocity.x, direction.x * 2.0, 5.0 * delta)
		velocity.z = move_toward(velocity.z, direction.z * 2.0, 5.0 * delta)
		var look_target := Vector3(
			target.global_position.x, global_position.y, target.global_position.z
		)
		look_at(look_target, Vector3.UP)
	else:
		velocity.x = move_toward(velocity.x, 0.0, 5.0 * delta)
		velocity.z = move_toward(velocity.z, 0.0, 5.0 * delta)
	if not is_on_floor():
		velocity.y -= 22.0 * delta
	move_and_slide()
	_set_animation(&"walk" if Vector2(velocity.x, velocity.z).length() > 0.3 else &"idle-subtle")
	if distance < 1.55 and attack_cooldown <= 0.0 and game and target == game.local_player:
		game.take_damage(7.0)
		attack_cooldown = 1.2
