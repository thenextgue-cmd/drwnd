using System;
using System.Collections.Generic;
using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>
    /// Жизнь, тепло, доза талька.
    /// Закон мира «тепло спасает и убивает»: холод усыпляет тальк в теле, тепло его будит.
    /// Числа черновые, крутятся в админ-меню.
    /// </summary>
    public class PlayerVitals : MonoBehaviour, IDamageable
    {
        public float maxHealth = 100f;
        public float maxHeat = 100f;

        [Header("Тепло")]
        public float heatLossPerSecond = 0.8f;
        public float heatGainPerSecond = 12f;
        public float freezeDamagePerSecond = 3f;

        [Header("Тальк")]
        [Tooltip("Личный предел. Проснувшаяся доза выше предела убивает.")]
        public float talcLimit = 60f;
        public float maxDose = 100f;
        public float doseDecayPerSecond = 0.7f;
        public float overdoseDamagePerSecond = 8f;

        [HideInInspector] public bool invulnerable;

        private readonly HashSet<HeatZone> heatZones = new HashSet<HeatZone>();

        public float Health { get; private set; }
        public float Heat { get; private set; }
        public float Dose { get; private set; }
        public float AwakeDose => CalculateAwakeDose(Dose, Heat, maxHeat);
        public bool IsAlive => Health > 0f;
        public Vector3 LockPoint => transform.position + Vector3.up * 1.2f;
        public bool IsWarm => heatZones.Count > 0;
        public bool IsOverdosed => AwakeDose > talcLimit;
        public bool IsFreezing => Heat <= 0f;

        public event Action Damaged;
        public event Action Died;

        public static float CalculateAwakeDose(float dose, float heat, float maxHeat)
        {
            return maxHeat > 0f ? dose * Mathf.Clamp01(heat / maxHeat) : 0f;
        }

        private void Awake() => ResetVitals();

        public void ResetVitals()
        {
            Health = maxHealth;
            Heat = maxHeat * 0.6f;
            Dose = 0f;
        }

        public void AddDose(float amount) => Dose = Mathf.Clamp(Dose + amount, 0f, maxDose);
        public void EnterHeat(HeatZone zone) => heatZones.Add(zone);
        public void ExitHeat(HeatZone zone) => heatZones.Remove(zone);

        public HitResult TakeDamage(float amount, Vector3 point, Vector3 direction)
        {
            if (Health <= 0f || amount <= 0f || invulnerable) return HitResult.None;
            Lose(amount);
            Damaged?.Invoke();
            return Health <= 0f ? HitResult.Kill : HitResult.Hit;
        }

        private void Update()
        {
            if (Health <= 0f) return;

            float heatChange = IsWarm ? heatGainPerSecond : -heatLossPerSecond;
            Heat = Mathf.Clamp(Heat + heatChange * Time.deltaTime, 0f, maxHeat);
            Dose = Mathf.Max(0f, Dose - doseDecayPerSecond * Time.deltaTime);

            if (invulnerable) return;
            float drain = 0f;
            if (IsFreezing) drain += freezeDamagePerSecond;
            if (IsOverdosed) drain += overdoseDamagePerSecond;
            if (drain > 0f) Lose(drain * Time.deltaTime);
        }

        private void Lose(float amount)
        {
            Health = Mathf.Max(0f, Health - amount);
            if (Health <= 0f) Died?.Invoke();
        }
    }
}
