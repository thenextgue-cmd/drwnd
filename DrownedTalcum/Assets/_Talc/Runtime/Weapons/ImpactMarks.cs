using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Следы попаданий по кругу: новых объектов во время стрельбы не создаёт.</summary>
    public class ImpactMarks
    {
        private readonly GameObject root;
        private readonly Transform[] marks;
        private int next;

        public ImpactMarks(Material material, int count)
        {
            root = new GameObject("ImpactMarks");
            marks = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(mark.GetComponent<Collider>());
                mark.GetComponent<Renderer>().sharedMaterial = material;
                mark.transform.SetParent(root.transform);
                mark.transform.localScale = new Vector3(0.05f, 0.05f, 0.01f);
                mark.SetActive(false);
                marks[i] = mark.transform;
            }
        }

        public void Place(RaycastHit hit)
        {
            Transform mark = marks[next];
            next = (next + 1) % marks.Length;
            mark.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal)
                                                   * Quaternion.Euler(0f, 0f, Random.Range(0f, 90f)));
            mark.gameObject.SetActive(true);
        }

        public void Dispose()
        {
            if (root != null) Object.Destroy(root);
        }
    }
}
