using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Пулевые отверстия по кругу и искры. Новых объектов во время стрельбы не создаёт.</summary>
    public class ImpactMarks
    {
        private const int SparksPerHit = 9;
        /// <summary>Как LifeSpan у декали в блюпринте.</summary>
        private const float LifeTime = 10f;

        private readonly GameObject root;
        private readonly Transform[] marks;
        private readonly float[] hideAt;
        private readonly ParticleSystem sparks;
        private int next;

        public ImpactMarks(Material hole, Material spark, int count)
        {
            root = new GameObject("ImpactMarks");
            marks = new Transform[count];
            hideAt = new float[count];
            for (int i = 0; i < count; i++)
            {
                GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(mark.GetComponent<Collider>());
                var renderer = mark.GetComponent<Renderer>();
                renderer.sharedMaterial = hole;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mark.transform.SetParent(root.transform);
                mark.SetActive(false);
                marks[i] = mark.transform;
            }
            sparks = CreateSparks(spark);
        }

        public void Place(RaycastHit hit)
        {
            Transform mark = marks[next];
            hideAt[next] = Time.time + LifeTime;
            next = (next + 1) % marks.Length;
            // Отверстие могло исчезнуть вместе с предметом, на котором висело.
            if (mark == null) return;
            // Лицо квада смотрит против его forward, поэтому forward направлен в стену.
            mark.SetPositionAndRotation(hit.point + hit.normal * 0.003f,
                Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            mark.localScale = Vector3.one * Random.Range(0.07f, 0.1f);
            // Дырка едет вместе с тем, во что попали (мишень падает).
            mark.SetParent(IsUniform(hit.transform.lossyScale) ? hit.transform : root.transform, true);
            mark.gameObject.SetActive(true);

            sparks.transform.SetPositionAndRotation(hit.point + hit.normal * 0.02f, Quaternion.LookRotation(hit.normal));
            sparks.Emit(SparksPerHit);
        }

        public void Tick()
        {
            for (int i = 0; i < marks.Length; i++)
                if (marks[i] != null && marks[i].gameObject.activeSelf && Time.time >= hideAt[i])
                    marks[i].gameObject.SetActive(false);
        }

        public void Dispose()
        {
            foreach (Transform mark in marks)
                if (mark != null) Object.Destroy(mark.gameObject);
            if (root != null) Object.Destroy(root);
        }

        private static bool IsUniform(Vector3 scale)
        {
            return Mathf.Approximately(scale.x, scale.y) && Mathf.Approximately(scale.y, scale.z);
        }

        private ParticleSystem CreateSparks(Material material)
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(root.transform);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f);
            main.startColor = new Color(1f, 0.75f, 0.4f);
            main.gravityModifier = 1f;
            main.maxParticles = 200;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.01f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.03f;
            renderer.lengthScale = 1.5f;
            return system;
        }
    }
}
