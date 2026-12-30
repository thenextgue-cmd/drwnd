using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>
    /// Ходьба, бег, прыжок, присед, взгляд и отдача камеры.
    /// Переключатели и присед «зажать или нажать» перенесены из FpsMovement, скорости при захвате цели из Punch System.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Ссылки")]
        public PlayerInputReader input;
        public ModifierStack modifiers;
        public Transform head;

        [Header("Что включено")]
        public bool enableWalk = true;
        public bool enableJump = true;
        public bool enableSprint = true;
        public bool enableCrouch = true;
        public bool holdToCrouch = true;

        [Header("Движение")]
        public float walkSpeed = 3.55f;
        public float sprintSpeed = 6.5f;
        public float crouchSpeed = 2f;
        public float lockedWalkSpeed = 2.3f;
        public float lockedSprintSpeed = 5f;
        public float acceleration = 12f;
        public float airControl = 3f;
        public float jumpHeight = 1f;
        public float gravity = 20f;

        [Header("Рост")]
        public float standHeight = 1.8f;
        public float crouchHeight = 1.1f;
        public float eyeOffset = 0.15f;
        public float crouchSharpness = 12f;

        [Header("Взгляд")]
        [Tooltip("Градусов на пиксель движения мыши.")]
        public float sensitivity = 0.1f;
        public float maxPitch = 88f;
        public float recoilRecovery = 9f;

        private readonly Collider[] overlaps = new Collider[8];
        private CharacterController body;
        private Vector3 planarVelocity;
        private float verticalVelocity;
        private float yaw;
        private float pitch;
        private Vector2 recoil;
        private bool crouchToggled;
        private float lookRoll;

        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        /// <summary>Пока true, тело двигает PlayerTraversal: подкат, перекат, лазанье.</summary>
        public bool MovementLocked { get; set; }
        public bool ForceCrouch { get; set; }
        public bool TargetLocked { get; set; }
        /// <summary>Наклон головы вбок, градусов. Сглаживается.</summary>
        public float WantedRoll { get; set; }
        public Vector3 Velocity => planarVelocity + Vector3.up * verticalVelocity;
        public float Radius => body.radius;
        public bool HasMoveInput => input.Move.sqrMagnitude > 0.001f;
        public float Pitch => pitch;
        public float PlanarSpeed => planarVelocity.magnitude;
        /// <summary>Скорость поворота взгляда, градусов в секунду. x = вправо, y = вверх.</summary>
        public Vector2 LookRate { get; private set; }

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
        }

        private void Update()
        {
            UpdateLook();
            UpdateHeight();
            if (MovementLocked) IsSprinting = false;
            else UpdateMovement();
        }

        /// <summary>Сдвиг со столкновениями. Для подката, переката, лазанья и рывка в ударе.</summary>
        public void Push(Vector3 delta)
        {
            body.Move(delta);
            IsGrounded = body.isGrounded;
        }

        /// <summary>Перенос сквозь препятствие: только для перелезания.</summary>
        public void Warp(Vector3 position)
        {
            body.enabled = false;
            transform.position = position;
            body.enabled = true;
        }

        public void SetVelocity(Vector3 velocity)
        {
            planarVelocity = new Vector3(velocity.x, 0f, velocity.z);
            verticalVelocity = velocity.y;
        }

        /// <summary>Плавно доворачивает взгляд на точку, как RInterpTo в блюпринте.</summary>
        public void LookTowards(Vector3 point, float sharpness)
        {
            Vector3 direction = point - head.position;
            if (direction.sqrMagnitude < 0.01f) return;
            Vector3 angles = Quaternion.LookRotation(direction).eulerAngles;
            float t = Damp(sharpness);
            yaw = Mathf.LerpAngle(yaw, angles.y, t);
            pitch = Mathf.Clamp(Mathf.LerpAngle(pitch, -angles.x, t), -maxPitch, maxPitch);
        }

        /// <summary>Встанет ли тело в полный рост в этой точке.</summary>
        public bool FitsAt(Vector3 feet)
        {
            float radius = body.radius * 0.95f;
            Vector3 bottom = feet + Vector3.up * (radius + 0.05f);
            Vector3 top = feet + Vector3.up * (standHeight - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (overlaps[i] != body) return false;
            return true;
        }

        public void AddRecoil(float up, float side)
        {
            recoil += new Vector2(side, up);
        }

        public void Teleport(Vector3 position, float newYaw)
        {
            body.enabled = false;
            transform.position = position;
            body.enabled = true;
            yaw = newYaw;
            pitch = 0f;
            recoil = Vector2.zero;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            crouchToggled = false;
        }

        private void UpdateLook()
        {
            // Дельта мыши уже накоплена за кадр, умножать на deltaTime нельзя.
            Vector2 delta = input.Look * sensitivity;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch + delta.y, -maxPitch, maxPitch);
            LookRate = Time.deltaTime > 0f ? delta / Time.deltaTime : Vector2.zero;

            recoil = Vector2.Lerp(recoil, Vector2.zero, Damp(recoilRecovery));
            float finalPitch = Mathf.Clamp(pitch + recoil.y, -maxPitch, maxPitch);
            transform.rotation = Quaternion.Euler(0f, yaw + recoil.x, 0f);
            lookRoll = Mathf.Lerp(lookRoll, WantedRoll, Damp(10f));
            head.localRotation = Quaternion.Euler(-finalPitch, 0f, lookRoll);
        }

        private void UpdateHeight()
        {
            if (input.CrouchPressed) crouchToggled = !crouchToggled;
            if (holdToCrouch || input.JumpPressed || IsSprinting) crouchToggled = false;
            bool wanted = ForceCrouch || (enableCrouch && (holdToCrouch ? input.CrouchHeld : crouchToggled));
            IsCrouching = wanted || (IsCrouching && !CanStand());
            float target = IsCrouching ? crouchHeight : standHeight;
            body.height = Mathf.Lerp(body.height, target, Damp(crouchSharpness));
            body.center = Vector3.up * (body.height * 0.5f);
            head.localPosition = Vector3.up * (body.height - eyeOffset);
        }

        private bool CanStand()
        {
            float radius = body.radius * 0.95f;
            Vector3 origin = transform.position + Vector3.up * body.radius;
            float distance = standHeight - body.radius * 2f + 0.02f;
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void UpdateMovement()
        {
            Vector2 move = enableWalk ? input.Move : Vector2.zero;
            IsSprinting = enableSprint && input.SprintHeld && move.y > 0.1f && !IsCrouching && !input.AimHeld;

            float speed = IsCrouching ? crouchSpeed
                : IsSprinting ? (TargetLocked ? lockedSprintSpeed : sprintSpeed)
                : TargetLocked ? lockedWalkSpeed : walkSpeed;
            speed = StatMath.Evaluate(speed, StatId.MoveSpeed, modifiers.Changes);

            Vector3 wanted = (transform.right * move.x + transform.forward * move.y) * speed;
            planarVelocity = Vector3.Lerp(planarVelocity, wanted, Damp(IsGrounded ? acceleration : airControl));

            if (IsGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (enableJump && IsGrounded && !IsCrouching && input.JumpPressed)
            {
                float jump = StatMath.Evaluate(jumpHeight, StatId.JumpHeight, modifiers.Changes);
                verticalVelocity = Mathf.Sqrt(2f * gravity * jump);
            }
            verticalVelocity -= gravity * Time.deltaTime;

            CollisionFlags hit = body.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
            if ((hit & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
            IsGrounded = body.isGrounded;
        }

        /// <summary>Сглаживание, которое не зависит от частоты кадров.</summary>
        private static float Damp(float sharpness) => 1f - Mathf.Exp(-sharpness * Time.deltaTime);
    }
}
