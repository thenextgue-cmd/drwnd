using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>
    /// Держатель рук под камерой: прицеливание, шаг, отдача, отвод у стены.
    /// Качание за мышью делает MotionController (пакет Dynamic_Fps) на дочернем объекте,
    /// здесь только сила качания: при прицеливании и в меню она меньше.
    /// </summary>
    public class ViewModelMotion : MonoBehaviour
    {
        [Header("Ссылки")]
        public PlayerInputReader input;
        public PlayerMotor motor;
        public Weapon weapon;
        public Camera viewCamera;
        [Tooltip("Процедурная анимация рук из Dynamic_Fps.")]
        public MotionController sway;

        [Header("Положение")]
        public Vector3 hipPosition = new Vector3(0.13f, -0.135f, 0.33f);
        [Tooltip("Насколько далеко от глаз целик при прицеливании.")]
        public float aimEyeDistance = 0.28f;
        public float aimSharpness = 14f;

        [Header("Качание")]
        [Tooltip("Множитель к настройкам MotionController.")]
        public float swayScale = 1f;

        [Header("Шаг")]
        public float bobAmount = 0.008f;
        [Tooltip("Фаза шага на метр пути.")]
        public float bobPerMeter = 3.2f;
        public Vector3 sprintOffset = new Vector3(-0.02f, -0.05f, -0.04f);
        public Vector3 sprintAngles = new Vector3(18f, -22f, 0f);

        [Header("Руки опущены")]
        public Vector3 loweredOffset = new Vector3(0f, -0.38f, -0.08f);
        public float loweredAngle = 38f;

        [Header("Отдача")]
        public float kickBack = 0.035f;
        public float kickAngle = 7f;
        public float kickRecovery = 13f;

        [Header("Стена")]
        public float wallDistance = 0.65f;
        public float wallRetract = 0.22f;

        [Header("Угол обзора")]
        public float baseFov = 65f;
        public float aimFov = 48f;
        public float sprintFov = 71f;

        private Vector3 swayRotation;
        private Vector2 swayMove;
        private Vector3 sightOffset;
        private float bobPhase;
        private float bobWeight;
        private float sprintBlend;
        private float kick;
        private float wall;
        private float lowered;
        private float fall;

        /// <summary>0 = от бедра, 1 = прицел у глаза.</summary>
        public float AimBlend { get; private set; }

        private void Awake()
        {
            swayRotation = new Vector3(sway.rotationAmountX, sway.rotationAmountY, sway.rotationAmountZ);
            swayMove = new Vector2(sway.moveAmountX, sway.moveAmountY);
            // Берём точку прицела до начала качания, поэтому смена модели ничего не ломает.
            sightOffset = transform.InverseTransformPoint(weapon.sightPoint.position);
        }

        private void OnEnable() => weapon.Fired += OnFired;
        private void OnDisable() => weapon.Fired -= OnFired;

        private void OnFired() => kick = Mathf.Min(kick + weapon.RecoilScale, 1.6f);

        private void LateUpdate()
        {
            lowered = Mathf.Lerp(lowered, weapon.IsLowered ? 1f : 0f, Damp(11f));
            fall = Mathf.Lerp(fall, weapon.player.locomotion.IsFalling ? Mathf.Clamp(motor.Velocity.y, -9f, 5f) : 0f, Damp(8f));
            bool aiming = input.AimHeld && !weapon.IsReloading && !weapon.IsLowered && !weapon.player.melee.IsStriking;
            AimBlend = Mathf.Lerp(AimBlend, aiming ? 1f : 0f, Damp(aimSharpness));
            sprintBlend = Mathf.Lerp(sprintBlend, motor.IsSprinting && !weapon.IsReloading ? 1f : 0f, Damp(9f));
            kick = Mathf.Lerp(kick, 0f, Damp(kickRecovery));
            float steady = Mathf.Lerp(1f, 0.2f, AimBlend);

            ApplySway(input.Blocked ? 0f : steady * swayScale);
            Vector3 bob = UpdateBob(steady);
            UpdateWall();

            Vector3 position = Vector3.Lerp(hipPosition, GetAimPosition(), AimBlend);
            position += sprintOffset * sprintBlend + loweredOffset * lowered + bob;
            position.y -= fall * 0.006f * steady;
            position.z -= kick * kickBack * Mathf.Lerp(1f, 0.6f, AimBlend) + wall * wallRetract;

            Vector3 angles = sprintAngles * sprintBlend;
            angles.x += loweredAngle * lowered + fall * 0.7f * steady;
            angles.x += -kick * kickAngle * Mathf.Lerp(1f, 0.25f, AimBlend) + wall * 25f;

            transform.localPosition = position;
            transform.localRotation = Quaternion.Euler(angles);
            UpdateFov();
        }

        private Vector3 GetAimPosition()
        {
            return new Vector3(-sightOffset.x, -sightOffset.y, aimEyeDistance - sightOffset.z);
        }

        private void ApplySway(float strength)
        {
            sway.rotationAmountX = swayRotation.x * strength;
            sway.rotationAmountY = swayRotation.y * strength;
            sway.rotationAmountZ = swayRotation.z * strength;
            sway.moveAmountX = swayMove.x * strength;
            sway.moveAmountY = swayMove.y * strength;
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
