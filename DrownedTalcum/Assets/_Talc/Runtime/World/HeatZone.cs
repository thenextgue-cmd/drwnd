using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Тёплое место. Греет игрока и будит тальк у него в теле.</summary>
    [RequireComponent(typeof(Collider))]
    public class HeatZone : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out PlayerVitals vitals)) vitals.EnterHeat(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out PlayerVitals vitals)) vitals.ExitHeat(this);
        }
    }
}
