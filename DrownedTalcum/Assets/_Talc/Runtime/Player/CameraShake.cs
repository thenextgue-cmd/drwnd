using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Тряска камеры. В блюпринтах это PlayWorldCameraShake при попадании пули и удара.</summary>
    public class CameraShake : MonoBehaviour
    {
        [Tooltip("Градусов при силе 1.")] public float angle = 0.9f;
        public float frequency = 24f;
        public float recovery = 9f;

        private float strength;

        public void Kick(float amount) => strength = Mathf.Min(3f, strength + amount);

        private void LateUpdate()
        {
            strength = Mathf.Lerp(strength, 0f, 1f - Mathf.Exp(-recovery * Time.deltaTime));
            float t = Time.time * frequency;
            transform.localRotation = Quaternion.Euler(
                (Mathf.PerlinNoise(t, 0f) - 0.5f) * 2f * angle * strength,
                (Mathf.PerlinNoise(0f, t) - 0.5f) * 2f * angle * strength,
                (Mathf.PerlinNoise(t, t) - 0.5f) * 2f * angle * strength);
        }
    }
}
