using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Вспышка цвета при попадании. В блюпринте это HitEffectStart и HitEffectEnd с подменой материала.</summary>
    public class HitFlash : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public Color color = new Color(4f, 1.4f, 1f);
        public float duration = 0.09f;

        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private float endTime;
        private bool active;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        public void Play()
        {
            endTime = Time.time + duration;
            active = true;
            block.SetColor(BaseColor, color);
            foreach (Renderer item in renderers) item.SetPropertyBlock(block);
        }

        private void Update()
        {
            if (!active || Time.time < endTime) return;
            active = false;
            foreach (Renderer item in renderers) item.SetPropertyBlock(null);
        }
    }
}
