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
            var player = other.GetComponent<NetworkPlayer>();
            player.Scrap.Value += 5;
            player.Hunger.Value = Mathf.Min(100f, player.Hunger.Value + 18f);
            player.Thirst.Value = Mathf.Min(100f, player.Thirst.Value + 18f);
            GetComponent<NetworkObject>().Despawn(true);
        }
    }
}