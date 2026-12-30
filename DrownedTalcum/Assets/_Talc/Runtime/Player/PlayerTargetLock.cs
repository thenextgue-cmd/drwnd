using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>
    /// Захват цели на средней кнопке мыши, пока зажата. Перенос Target Lock и Camera Target Lock из Punch System:
    /// радиус 3.33 м, дальность 10 м, доводка взгляда со скоростью 5.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class PlayerTargetLock : MonoBehaviour
    {
        public PlayerRig player;
        public float distance = 10f;
        public float radius = 3.33f;
        public float turnSharpness = 5f;

        private readonly Collider[] found = new Collider[32];
        private IDamageable target;
        private bool wasHeld;

        public bool IsLocked => target != null;
        public Vector3 Point => target != null ? target.LockPoint : Vector3.zero;

        private void OnDisable() => Release();

        private void Update()
        {
            bool held = player.input.LockHeld;
            if (held && !wasHeld) target = Find();
            if (!held || (target != null && !target.IsAlive)) Release();
            wasHeld = held;

            player.motor.TargetLocked = IsLocked;
            if (IsLocked) player.motor.LookTowards(target.LockPoint, turnSharpness);
        }

        private void Release()
        {
            target = null;
            player.motor.TargetLocked = false;
        }

        private IDamageable Find()
        {
            Transform view = player.viewCamera.transform;
            int count = Physics.OverlapCapsuleNonAlloc(view.position, view.position + view.forward * distance, radius,
                found, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            IDamageable best = null;
            float bestAngle = 60f;
            for (int i = 0; i < count; i++)
            {
                if (found[i].transform.IsChildOf(transform)) continue;
                var candidate = found[i].GetComponentInParent<IDamageable>();
                if (candidate == null || !candidate.IsAlive) continue;
                Vector3 toTarget = candidate.LockPoint - view.position;
                float angle = Vector3.Angle(view.forward, toTarget);
                if (angle >= bestAngle || IsHidden(view.position, toTarget, candidate)) continue;
                bestAngle = angle;
                best = candidate;
            }
            return best;
        }

        private static bool IsHidden(Vector3 origin, Vector3 toTarget, IDamageable candidate)
        {
            return Physics.Raycast(origin, toTarget.normalized, out RaycastHit hit, toTarget.magnitude,
                       Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                   && hit.collider.GetComponentInParent<IDamageable>() != candidate;
        }
    }
}
