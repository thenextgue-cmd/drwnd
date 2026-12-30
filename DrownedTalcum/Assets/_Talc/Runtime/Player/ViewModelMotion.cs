using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>
    /// Живость рук: отставание за взглядом, шаг, прицеливание, отдача, отвод у стены.
    /// Висит на держателе под камерой. Модель рук внутри можно менять, скрипт её не знает.
    /// </summary>
    public class ViewModelMotion : MonoBehaviour
    {
        [Header("Ссылки")]
        public PlayerInputReader input;
        public PlayerMotor motor;
        public Weapon weapon;
        public Camera viewCamera;

        [Header("Положение")]
        public Vector3 hipPosition = new Vector3(0.13f, -0.135f, 0.37f);
        [Tooltip("Насколько далеко от глаз целик при прицеливании.")]
        public float aimEyeDistance = 0.32f;
        public float aimSharpness = 14f;

        [Header("Отставание за взглядом")]
        public float swayAngle = 0.025f;
        public float swayMaxAngle = 6f;
        public float swayShift = 0.00012f;
        public float swayMaxShift = 0.025f;
        public float swaySharpness = 9f;

        [Header("Шаг")]
        public float bobAmount = 0.008f;
        [Tooltip("Фаза шага на метр пути.")]
        public float bobPerMeter = 3.2f;
        public Vector3 sprintOffset = new Vector3(-0.02f, -0.05f, -0.04f);
        public Vector3 sprintAngles = new Vector3(18f, -22f, 0f);

        [Header("Отдача")]
        public float kickBack = 0.035f;
        public float kickAngle = 7f;
        public float kickRecovery = 13f;

        [Header("Стена")]
        public float wallDistance = 0.65f;
        public float wallRetract = 0.22f;

        [Header("Угол обзора")]
        public float baseFov = 70f;
        public float aimFov = 52f;
        public float sprintFov = 76f;

        private Vector2 swayAngles;
        private Vector2 swayOffset;
        private float bobPhase;
        private float bobWeight;
        private float sprintBlend;
        private float kick;
        private float wall;

        /// <summary>0 = от бедра, 1 = прицел у глаза.</summary>
        public float AimBlend { get; private set; }

        private void OnEnable() => weapon.Fired += OnFired;
        private void OnDisable() => weapon.Fired -= OnFired;

        private void OnFired() => kick = Mathf.Min(kick + weapon.RecoilScale, 1.6f);

        private void LateUpdate()
        {
            bool aiming = input.AimHeld && !weapon.IsReloading;
            AimBlend = Mathf.Lerp(AimBlend, aiming ? 1f : 0f, Damp(aimSharpness));
            sprintBlend = Mathf.Lerp(sprintBlend, motor.IsSprinting && !weapon.IsReloading ? 1f : 0f, Damp(9f));
            kick = Mathf.Lerp(kick, 0f, Damp(kickRecovery));
            float steady = Mathf.Lerp(1f, 0.2f, AimBlend);

            UpdateSway(steady);
            Vector3 bob = UpdateBob(steady);
            UpdateWall();

            Vector3 position = Vector3.Lerp(hipPosition, GetAimPosition(), AimBlend);
            position += sprintOffset * sprintBlend + bob;
            position += new Vector3(swayOffset.x, swayOffset.y, 0f);
            position.z -= kick * kickBack * Mathf.Lerp(1f, 0.6f, AimBlend) + wall * wallRetract;

            Vector3 angles = sprintAngles * sprintBlend;
            angles.x += swayAngles.y - kick * kickAngle * Mathf.Lerp(1f, 0.25f, AimBlend) + wall * 25f;
            angles.y += swayAngles.x;
            angles.z += swayAngles.x * 0.6f;

            transform.localPosition = position;
            transform.localRotation = Quaternion.Euler(angles);
            UpdateFov();
        }

        /// <summary>Считается от точки прицела на оружии, поэтому переживёт смену модели.</summary>
        private Vector3 GetAimPosition()
        {
            Vector3 sight = transform.InverseTransformPoint(weapon.sightPoint.position);
            return new Vector3(-sight.x, -sight.y, aimEyeDistance - sight.z);
        }

        private void UpdateSway(float steady)
        {
            Vector2 rate = motor.LookRate;
            Vector2 angleTarget = new Vector2(
                Mathf.Clamp(-rate.x * swayAngle, -swayMaxAngle, swayMaxAngle),
                Mathf.Clamp(rate.y * swayAngle, -swayMaxAngle, swayMaxAngle)) * steady;
            Vector2 shiftTarget = new Vector2(
                Mathf.Clamp(-rate.x * swayShift, -swayMaxShift, swayMaxShift),
                Mathf.Clamp(-rate.y * swayShift, -swayMaxShift, swayMaxShift)) * steady;
            float t = Damp(swaySharpness);
            swayAngles = Vector2.Lerp(swayAngles, angleTarget, t);
            swayOffset = Vector2.Lerp(swayOffset, shiftTarget, t);
        }

        private Vector3 UpdateBob(float steady)
        {
            float speed = motor.IsGrounded ? motor.PlanarSpeed : 0f;
            bobPhase = Mathf.Repeat(bobPhase + speed * bobPerMeter * Time.deltaTime, Mathf.PI * 2f);
            bobWeight = Mathf.Lerp(bobWeight, Mathf.Clamp01(speed / motor.walkSpeed), Damp(8f));
            float amount = bobAmount * bobWeight * steady * Mathf.Lerp(1f, 1.8f, sprintBlend);
            return new Vector3(Mathf.Sin(bobPhase) * amount, -Mathf.Abs(Mathf.Cos(bobPhase)) * amount, 0f);
        }

        private void UpdateWall()
        {
            Transform view = viewCamera.transform;
            float target = 0f;
            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, wallDistance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                target = 1f - Mathf.Clamp01((hit.distance - 0.3f) / Mathf.Max(0.01f, wallDistance - 0.3f));
            wall = Mathf.Lerp(wall, target, Damp(12f));
        }

        private void UpdateFov()
        {
            float target = Mathf.Lerp(Mathf.Lerp(baseFov, sprintFov, sprintBlend), aimFov, AimBlend);
            viewCamera.fieldOfView = target;
        }

        private static float Damp(float sharpness) => 1f - Mathf.Exp(-sharpness * Time.deltaTime);
    }
}
