using UnityEngine;

namespace DrownedTalcum
{
    public enum HitResult { None, Hit, Kill }

    public interface IDamageable
    {
        bool IsAlive { get; }
        /// <summary>Куда смотрит захват цели.</summary>
        Vector3 LockPoint { get; }
        HitResult TakeDamage(float amount, Vector3 point, Vector3 direction);
    }
}
