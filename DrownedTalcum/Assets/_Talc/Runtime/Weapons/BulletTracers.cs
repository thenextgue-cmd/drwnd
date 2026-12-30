using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Летящий след пули от дула до точки попадания. В блюпринте вместо него создавался BP_PistolBullet.</summary>
    public class BulletTracers
    {
        private const float Speed = 160f;
        private const float Length = 2.2f;

        private class Tracer
        {
            public LineRenderer line;
            public Vector3 from, to;
            public float travelled = -1f;
        }

        private readonly GameObject root;
        private readonly Tracer[] tracers;
        private int next;

        public BulletTracers(Material material, int count)
        {
            root = new GameObject("BulletTracers");
            tracers = new Tracer[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Tracer");
                go.transform.SetParent(root.transform);
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.positionCount = 2;
                line.startWidth = 0.004f;
                line.endWidth = 0.014f;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.enabled = false;
                tracers[i] = new Tracer { line = line };
            }
        }

        public void Fire(Vector3 from, Vector3 to)
        {
            Tracer tracer = tracers[next];
            next = (next + 1) % tracers.Length;
            tracer.from = from;
            tracer.to = to;
            tracer.travelled = 0f;
        }

        public void Tick(float deltaTime)
        {
            foreach (Tracer tracer in tracers)
            {
                if (tracer.travelled < 0f) continue;
                float distance = Vector3.Distance(tracer.from, tracer.to);
                tracer.travelled += Speed * deltaTime;
                float tail = Mathf.Max(0f, tracer.travelled - Length);
                if (tail >= distance)
                {
                    tracer.travelled = -1f;
                    tracer.line.enabled = false;
                    continue;
                }
                Vector3 direction = (tracer.to - tracer.from) / Mathf.Max(0.001f, distance);
                tracer.line.SetPosition(0, tracer.from + direction * tail);
                tracer.line.SetPosition(1, tracer.from + direction * Mathf.Min(distance, tracer.travelled));
                tracer.line.enabled = true;
            }
        }

        public void Dispose()
        {
            if (root != null) Object.Destroy(root);
        }
    }
}
