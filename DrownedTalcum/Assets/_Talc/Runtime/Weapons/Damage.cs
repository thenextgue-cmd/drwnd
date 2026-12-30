using UnityEngine;

namespace DrownedTalcum
{
    public enum HitResult { None, Hit, Kill }

    public interface IDamageable
    {
        HitResult TakeDamage(float amount, Vector3 point, Vector3 direction);
    }

}
