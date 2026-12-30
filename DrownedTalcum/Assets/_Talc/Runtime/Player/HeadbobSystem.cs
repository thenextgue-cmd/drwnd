using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Покачивание камеры при ходьбе. FpsMovement ссылался на HeadbobSystem, но самого файла в архиве не было.</summary>
    public class HeadbobSystem : MonoBehaviour
    {
        public PlayerMotor motor;
        public bool enableHeadBob = true;
        [Range(0f, 0.1f)] public float amountX = 0.012f;
        [Range(0f, 0.1f)] public float amountY = 0.02f;
        [Tooltip("Фаза шага на метр пути.")]
        public float perMeter = 3.2f;
        public float landingDip = 0.012f;

        private float phase;
        private float weight;
        private float dip;
        private float fallSpeed;
        private bool wasGrounded = true;

        private void LateUpdate()
        {
            bool grounded = motor.IsGrounded || motor.MovementLocked;
            if (grounded && !wasGrounded) dip = Mathf.Min(0.18f, fallSpeed * landingDip);
            if (!grounded) fallSpeed = Mathf.Max(0f, -motor.Velocity.y);
            wasGrounded = grounded;
            dip = Mathf.Lerp(dip, 0f, 1f - Mathf.Exp(-9f * Time.deltaTime));

            float speed = enableHeadBob && motor.IsGrounded && !motor.MovementLocked ? motor.PlanarSpeed : 0f;
            phase = Mathf.Repeat(phase + speed * perMeter * Time.deltaTime, Mathf.PI * 2f);
            weight = Mathf.Lerp(weight, Mathf.Clamp01(speed / motor.walkSpeed), 1f - Mathf.Exp(-8f * Time.deltaTime));
            transform.localPosition = new Vector3(
                Mathf.Sin(phase) * amountX * weight,
                -Mathf.Abs(Mathf.Cos(phase)) * amountY * weight - dip,
                0f);
        }
    }
}
