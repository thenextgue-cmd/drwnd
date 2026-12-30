using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Показывает модель детали, пока её модификатор стоит на оружии.</summary>
    public class WeaponPart : MonoBehaviour
    {
        public ModifierStack stack;
        public ModifierData data;
        public GameObject visual;

        private void OnEnable()
        {
            stack.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => stack.Changed -= Refresh;
        private void Refresh() => visual.SetActive(stack.Has(data));
    }
}
