using UnityEngine;

namespace DrownedTalcum
{
    public class AmmoCrate : MonoBehaviour, IInteractable
    {
        [Min(1)] public int amount = 24;

        public string GetPrompt(PlayerRig player)
        {
            return player.weapon.Reserve >= player.weapon.Data.maxReserve
                ? "Патронов под завязку"
                : "Патроны +" + amount;
        }

        public void Interact(PlayerRig player) => player.weapon.AddReserve(amount);
    }
}
