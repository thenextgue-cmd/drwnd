using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>
    /// Перенос Animation Blueprint: те же переменные, тот же расчёт.
    /// Назначишь Animator, значения уйдут в его параметры с такими же именами. Подойдёт телу игрока и врагам.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class LocomotionState : MonoBehaviour
    {
        /// <summary>В блюпринте порог 3 см/с.</summary>
        private const float MoveThreshold = 0.03f;

        private static readonly int GroundSpeedId = Animator.StringToHash("GroundSpeed");
        private static readonly int DirectionId = Animator.StringToHash("Direction");
        private static readonly int DirectionYawId = Animator.StringToHash("DirectionYaw");
        private static readonly int DirectionPitchId = Animator.StringToHash("DirectionPitch");
        private static readonly int ShouldMoveId = Animator.StringToHash("ShouldMove");
        private static readonly int IsFallingId = Animator.StringToHash("IsFalling");
        private static readonly int IsAimingId = Animator.StringToHash("IsAiming");
        private static readonly int IsReloadingId = Animator.StringToHash("IsReloading");
        private static readonly int ShootId = Animator.StringToHash("Shoot");

        public PlayerRig player;
        [Tooltip("Необязательно. Нужны параметры с именами из блюпринта.")]
        public Animator animator;

        public float GroundSpeed { get; private set; }
        public bool ShouldMove { get; private set; }
        public bool IsFalling { get; private set; }
        /// <summary>Куда идёт относительно взгляда: 0 вперёд, 90 вправо, -90 влево.</summary>
        public float Direction { get; private set; }
        public float DirectionYaw { get; private set; }
        public float DirectionPitch { get; private set; }

        private void OnEnable() => player.weapon.Fired += OnFired;
        private void OnDisable() => player.weapon.Fired -= OnFired;

        private void OnFired()
        {
            if (animator != null) animator.SetTrigger(ShootId);
        }

        private void Update()
        {
            PlayerMotor motor = player.motor;
            GroundSpeed = motor.PlanarSpeed;
            ShouldMove = GroundSpeed > MoveThreshold && motor.HasMoveInput;
            IsFalling = !motor.IsGrounded && !motor.MovementLocked;
            Direction = CalculateDirection(motor.Velocity, transform.forward);
            Vector3 aim = player.viewCamera.transform.forward;
            DirectionYaw = Mathf.Clamp(CalculateDirection(aim, transform.forward), -90f, 90f);
            DirectionPitch = Mathf.Clamp(motor.Pitch, -90f, 90f);
            if (animator != null) Write();
        }

        private void Write()
        {
            animator.SetFloat(GroundSpeedId, GroundSpeed);
            animator.SetFloat(DirectionId, Direction);
            animator.SetFloat(DirectionYawId, DirectionYaw);
            animator.SetFloat(DirectionPitchId, DirectionPitch);
            animator.SetBool(ShouldMoveId, ShouldMove);
            animator.SetBool(IsFallingId, IsFalling);
            animator.SetBool(IsAimingId, player.input.AimHeld);
            animator.SetBool(IsReloadingId, player.weapon.IsReloading);
        }

        /// <summary>Аналог CalculateDirection из AnimInstance: угол по горизонтали, от -180 до 180.</summary>
        public static float CalculateDirection(Vector3 velocity, Vector3 forward)
        {
            velocity.y = 0f;
            forward.y = 0f;
            if (velocity.sqrMagnitude < 0.0001f || forward.sqrMagnitude < 0.0001f) return 0f;
            return Mathf.DeltaAngle(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg,
                Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg);
        }
    }
}
