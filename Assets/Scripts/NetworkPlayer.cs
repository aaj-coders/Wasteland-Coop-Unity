using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class NetworkPlayer : NetworkBehaviour
{
    public NetworkVariable<int> Health = new(100);
    public NetworkVariable<float> Hunger = new(100f);
    public NetworkVariable<float> Thirst = new(100f);
    public NetworkVariable<int> Scrap = new(0);
    float survivalClock;
    CharacterController motor;
    Transform camPivot;
    Camera playerCamera;
    float yaw, pitch = 12f;
    bool firstPerson;
    float attackCooldown;

    public override void OnNetworkSpawn()
    {
        motor = GetComponent<CharacterController>();
        var previewCamera = GameObject.Find("World Preview Camera");
        if (previewCamera != null) Destroy(previewCamera);
        if (!IsOwner) return;
        var cam = new GameObject("Local Player Camera");
        playerCamera = cam.AddComponent<Camera>();
        cam.tag = "MainCamera";
        camPivot = cam.transform;
        yaw = transform.eulerAngles.y;
        playerCamera.fieldOfView = 68f;
    }

    void Update()
    {
        if (!IsSpawned) return;
        if (IsServer && Health.Value > 0)
        {
            survivalClock += Time.deltaTime;
            if (survivalClock >= 1f)
            {
                survivalClock = 0f;
                Hunger.Value = Mathf.Max(0f, Hunger.Value - .045f);
                Thirst.Value = Mathf.Max(0f, Thirst.Value - .075f);
                if (Hunger.Value <= 0f || Thirst.Value <= 0f)
                    Health.Value = Mathf.Max(0, Health.Value - 1);
            }
        }
        if (!IsOwner || Health.Value <= 0) return;
        float h = Input.GetAxisRaw("Horizontal") + WastelandBootstrap.MoveInput.x;
        float v = Input.GetAxisRaw("Vertical") + WastelandBootstrap.MoveInput.y;
        Vector2 move = Vector2.ClampMagnitude(new Vector2(h, v), 1f);
        Vector2 lookDelta = WastelandBootstrap.LookInput;
        yaw += Input.GetAxis("Mouse X") * 2.4f + lookDelta.x;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2f - lookDelta.y, -25f, 55f);
        WastelandBootstrap.LookInput = Vector2.zero;
        Vector3 forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        Vector3 velocity = (forward * move.y + right * move.x) * 5.2f;
        if (!motor.isGrounded) velocity.y -= 18f * Time.deltaTime;
        else velocity.y = -1f;
        motor.Move(velocity * Time.deltaTime);
        if (move.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), 12f * Time.deltaTime);
        if (Input.GetKeyDown(KeyCode.C) || WastelandBootstrap.ToggleView)
        {
            firstPerson = !firstPerson;
            WastelandBootstrap.ToggleView = false;
        }
        attackCooldown -= Time.deltaTime;
        if ((Input.GetMouseButtonDown(0) || WastelandBootstrap.AttackPressed) && attackCooldown <= 0f)
        {
            attackCooldown = .55f;
            WastelandBootstrap.AttackPressed = false;
            Vector3 aim = playerCamera ? playerCamera.transform.forward : transform.forward;
            AttackServerRpc(aim);
        }
        UpdateCamera();
    }

    void LateUpdate() { if (IsOwner && playerCamera) UpdateCamera(); }

    void UpdateCamera()
    {
        if (!camPivot) return;
        Vector3 target = transform.position + Vector3.up * (firstPerson ? 1.55f : 1.45f);
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        camPivot.position = target - rotation * Vector3.forward * (firstPerson ? 0.05f : 4.2f);
        camPivot.rotation = rotation;
    }

    [ServerRpc]
    void AttackServerRpc(Vector3 direction)
    {
        if (Health.Value <= 0 || direction.sqrMagnitude < .01f) return;
        Vector3 origin = transform.position + Vector3.up * 1.4f;
        RaycastHit hit;
        if (Physics.Raycast(origin, direction.normalized, out hit, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var enemy = hit.collider.GetComponentInParent<WastelandEnemy>();
            if (enemy != null) enemy.Damage(35);
        }
    }

    [ServerRpc]
    public void ConsumeFoodServerRpc()
    {
        if (Health.Value <= 0) return;
        Hunger.Value = Mathf.Min(100f, Hunger.Value + 32f);
        Thirst.Value = Mathf.Min(100f, Thirst.Value + 8f);
    }

    public void TakeDamage(int amount)
    {
        if (IsServer) Health.Value = Mathf.Max(0, Health.Value - amount);
    }

    public override void OnNetworkDespawn()
    {
        if (playerCamera) Destroy(playerCamera.gameObject);
    }
}