using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Стенд: деталь ставится и снимается, эффект применяется каждый раз.</summary>
    public class ModifierPickup : MonoBehaviour, IInteractable
    {
        public ModifierData data;

        public string GetPrompt(PlayerRig player)
        {
            if (data.target == ModifierTarget.Player) return "Принять: " + data.title;
            return (player.StackFor(data).Has(data) ? "Снять: " : "Поставить: ") + data.title;
        }

        public void Interact(PlayerRig player)
        {
            ModifierStack stack = player.StackFor(data);
            if (data.target == ModifierTarget.Weapon && stack.Has(data))
            {
                stack.Remove(data);
                return;
            }
            stack.Apply(data);
            if (data.talcDose > 0f) player.vitals.AddDose(data.talcDose);
        }
    }
}
