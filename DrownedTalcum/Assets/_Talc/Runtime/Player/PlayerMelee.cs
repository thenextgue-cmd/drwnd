using System;
using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>
    /// Ближний бой на V: левой, пистолетом, наотмашь. Перенос Punch System.
    /// Motion Warping заменён коротким рывком к цели, флаг PlayerHittedBot? заменён одним попаданием на удар.
    /// </summary>
    public class PlayerMelee : MonoBehaviour
    {
        public PlayerRig player;

        public float[] damage = { 20f, 25f, 45f };
        public float strikeTime = 0.36f;
        [Range(0f, 1f)] public float hitMoment = 0.35f;
        public float range = 1.9f;
        public float radius = 0.3f;

        [Header("Рывок к цели")]
        public float lungeRange = 3f;
        public float lungeStop = 1.2f;
        public float lungeSpeed = 9f;

        public float shake = 1.2f;

        private readonly ComboCounter combo = new ComboCounter();
        private readonly RaycastHit[] hits = new RaycastHit[8];
        private float startTime;
        private bool landed;

        /// <summary>0 = левой, 1 = пистолетом, 2 = наотмашь.</summary>
        public int Strike { get; private set; }
        public bool IsStriking { get; private set; }
        public float Progress => IsStriking ? Mathf.Clamp01((Time.time - startTime) / strikeTime) : 0f;

        public event Action<HitResult> HitLanded;

        private void Update()
        {
            if (IsStriking)
            {
                UpdateStrike();
                return;
            }
            bool busy = player.weapon.IsReloading || player.traversal.State != TraversalState.None;
            if (!busy && player.input.MeleePressed) TryStrike();
        }

        private void TryStrike()
        {
            int next = combo.TryStrike(Time.time);
            if (next < 0) return;
            Strike = next;
            IsStriking = true;
            landed = false;
            startTime = Time.time;
        }

        private void UpdateStrike()
        {
            if (Progress < hitMoment) Lunge();
            else if (!landed)
            {
                landed = true;
                Land();
            }
            if (Progress >= 1f) IsStriking = false;
        }

        private void Lunge()
        {
            if (!FindTarget(lungeRange, out RaycastHit hit, out _)) return;
            Vector3 toTarget = hit.point - transform.position;
            toTarget.y = 0f;
            float gap = toTarget.magnitude - lungeStop;
            if (gap <= 0f) return;
            player.motor.Push(toTarget.normalized * Mathf.Min(gap, lungeSpeed * Time.deltaTime));
        }

        private void Land()
        {
            if (!FindTarget(range, out RaycastHit hit, out IDamageable target)) return;
            Vector3 direction = player.viewCamera.transform.forward;
            HitResult result = target.TakeDamage(damage[Strike], hit.point, direction);
            if (result == HitResult.None) return;
            player.shake.Kick(shake * (Strike == 2 ? 1.6f : 1f));
            HitLanded?.Invoke(result);
        }

        private bool FindTarget(float distance, out RaycastHit best, out IDamageable target)
        {
            best = default;
            target = null;
            Transform view = player.viewCamera.transform;
            int count = Physics.SphereCastNonAlloc(view.position, radius, view.forward, hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider.transform.IsChildOf(transform) || hit.distance >= nearest) continue;
                // Нулевая дистанция: сфера началась внутри коллайдера, точки попадания у Unity нет.
                if (hit.distance <= 0f) hit.point = hit.collider.ClosestPointOnBounds(view.position);
                nearest = hit.distance;
                best = hit;
                target = hit.collider.GetComponentInParent<IDamageable>();
            }
            return target != null && target.IsAlive;
        }
    }
}
