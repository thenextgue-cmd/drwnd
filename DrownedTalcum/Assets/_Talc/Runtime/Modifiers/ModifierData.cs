using UnityEngine;

namespace DrownedTalcum
{
    public enum ModifierTarget { Weapon = 0, Player = 1 }

    /// <summary>Описание модификатора: деталь оружия или эффект на игроке.</summary>
    [CreateAssetMenu(menuName = "Тальк/Модификатор", fileName = "Modifier")]
    public class ModifierData : ScriptableObject
    {
        public string title = "Модификатор";
        public ModifierTarget target = ModifierTarget.Weapon;

        [Tooltip("Секунды. 0 = действует, пока не снимут.")]
        [Min(0f)] public float duration;

        [Tooltip("Сколько талька попадает в тело при применении.")]
        [Min(0f)] public float talcDose;

        public StatChange[] changes = new StatChange[0];
    }
}
