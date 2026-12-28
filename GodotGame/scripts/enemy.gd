extends CharacterBody3D

var game: Node
var target: Node3D
var attack_cooldown := 0.0

func _physics_process(delta: float) -> void:
	attack_cooldown = maxf(0.0, attack_cooldown - delta)
	if not is_instance_valid(target):
		return
	var distance := global_position.distance_to(target.global_position)
	if distance > 34.0:
		return
	var direction := target.global_position - global_position
	direction.y = 0.0
	if direction.length() > 0.1:
		direction = direction.normalized()
		velocity.x = move_toward(velocity.x, direction.x * 2.0, 5.0 * delta)
		velocity.z = move_toward(velocity.z, direction.z * 2.0, 5.0 * delta)
		look_at(Vector3(target.global_position.x, global_position.y, target.global_position.z), Vector3.UP)
	else:
		velocity.x = move_toward(velocity.x, 0.0, 5.0 * delta)
		velocity.z = move_toward(velocity.z, 0.0, 5.0 * delta)
	if not is_on_floor():
		velocity.y -= 22.0 * delta
	move_and_slide()
	if distance < 1.55 and attack_cooldown <= 0.0 and game and target == game.local_player:
		game.take_damage(7.0)
		attack_cooldown = 1.2
