using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Базовые числа оружия. Новый ствол = новый такой файл плюс модель.</summary>
    [CreateAssetMenu(menuName = "Тальк/Оружие", fileName = "Weapon")]
    public class WeaponData : ScriptableObject
    {
        public string title = "Пистолет";
        public bool automatic;
        [Tooltip("Как в блюпринте автора: стрелять можно только с зажатым прицелом.")]
        public bool fireOnlyWhenAiming;
        public float damage = 25f;
        public float headMultiplier = 2f;
        [Tooltip("Выстрелов в минуту.")] public float fireRate = 380f;
        public float magazineSize = 8f;
        public int startReserve = 40;
        public int maxReserve = 80;
        [Tooltip("Секунды.")] public float reloadTime = 1.6f;
        [Tooltip("Разброс от бедра, градусов от центра.")] public float spread = 1.6f;
        [Tooltip("Доля разброса при прицеливании.")] [Range(0f, 1f)] public float aimSpread = 0.12f;
        [Tooltip("Подброс камеры, градусов.")] public float recoil = 1.8f;
        public float range = 80f;
    }
}
