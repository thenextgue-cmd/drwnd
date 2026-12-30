using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Звуки-заглушки из шума. Заменить на записи, когда появятся.</summary>
    public static class ProceduralAudio
    {
        private const int Rate = 44100;

        public static AudioClip Shot()
        {
            var random = new System.Random(1);
            float low = 0f;
            return Build("Shot", 0.35f, t =>
            {
                float noise = (float)random.NextDouble() * 2f - 1f;
                low = Mathf.Lerp(low, noise, 0.12f);
                float crack = noise * Mathf.Exp(-t * 90f);
                float body = low * 2.2f * Mathf.Exp(-t * 16f);
                float thump = Mathf.Sin(2f * Mathf.PI * 75f * t) * Mathf.Exp(-t * 24f);
                return (crack * 0.6f + body + thump * 0.6f) * 0.55f;
            });
        }

        public static AudioClip Click()
        {
            var random = new System.Random(2);
            return Build("Click", 0.06f, t =>
                ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 160f) * 0.5f);
        }

        private static AudioClip Build(string name, float seconds, System.Func<float, float> sample)
        {
            var data = new float[Mathf.CeilToInt(seconds * Rate)];
            for (int i = 0; i < data.Length; i++)
                data[i] = Mathf.Clamp(sample(i / (float)Rate), -1f, 1f);
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
