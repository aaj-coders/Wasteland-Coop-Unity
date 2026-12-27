using Unity.Netcode;
using UnityEngine;

public class LootCrate : NetworkBehaviour
{
    public NetworkVariable<int> Supplies = new(1);
    void OnTriggerEnter(Collider other)
    {
        if (!IsServer || Supplies.Value <= 0) return;
        if (other.GetComponent<NetworkPlayer>() != null)
        {
            Supplies.Value = 0;
            GetComponent<NetworkObject>().Despawn(true);
        }
    }
}