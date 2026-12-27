using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class WastelandEnemy : NetworkBehaviour
{
    public NetworkVariable<int> Health = new(70);
    CharacterController motor;
    float attackTimer;

    void Awake() { motor = GetComponent<CharacterController>(); }

    void Update()
    {
        if (!IsServer || Health.Value <= 0) return;
        NetworkPlayer target = null;
        float best = 18f;
        foreach (var p in FindObjectsByType<NetworkPlayer>(FindObjectsSortMode.None))
        {
            if (p.Health.Value <= 0) continue;
            float d = Vector3.Distance(transform.position, p.transform.position);
            if (d < best) { best = d; target = p; }
        }
        if (!target) return;
        Vector3 delta = target.transform.position - transform.position;
        delta.y = 0;
        if (delta.sqrMagnitude > 2.1f)
        {
            Vector3 dir = delta.normalized;
            motor.Move(dir * 2.15f * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 5f * Time.deltaTime);
        }
        else
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f) { attackTimer = 1.2f; target.TakeDamage(8); }
        }
    }

    public void Damage(int amount)
    {
        if (!IsServer || Health.Value <= 0) return;
        Health.Value = Mathf.Max(0, Health.Value - amount);
        if (Health.Value == 0) GetComponent<NetworkObject>().Despawn(true);
    }
}