using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Мишень: падает назад от стрелка (лицом стоит к нему), через пару секунд встаёт.</summary>
    public class TargetDummy : MonoBehaviour, IDamageable
    {
        public Transform pivot;
        public HitFlash flash;
        public float maxHealth = 100f;
        public float respawnDelay = 2f;
        public float fallSharpness = 10f;

        private float health;
        private float standAt;

        public bool IsAlive => health > 0f;
        public Vector3 LockPoint => transform.position + Vector3.up * 1.25f;

        private void Awake() => health = maxHealth;

        public HitResult TakeDamage(float amount, Vector3 point, Vector3 direction)
        {
            if (health <= 0f) return HitResult.None;
            health -= amount;
            if (flash != null) flash.Play();
            if (health > 0f) return HitResult.Hit;
            standAt = Time.time + respawnDelay;
            return HitResult.Kill;
        }

        private void Update()
        {
            if (health <= 0f && Time.time >= standAt) health = maxHealth;
            Quaternion target = Quaternion.Euler(health > 0f ? 0f : -86f, 0f, 0f);
            pivot.localRotation = Quaternion.Slerp(pivot.localRotation, target,
                1f - Mathf.Exp(-fallSharpness * Time.deltaTime));
        }
    }
}
