using UnityEngine;

namespace DrownedTalcum
{
    public interface IInteractable
    {
        string GetPrompt(PlayerRig player);
        void Interact(PlayerRig player);
    }

    /// <summary>Луч из камеры: на что смотрим и что можно использовать.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public PlayerRig player;
        public float distance = 2.5f;

        public string Prompt { get; private set; } = "";
        public bool HasTarget { get; private set; }

        private void Update()
        {
            IInteractable target = null;
            Transform view = player.viewCamera.transform;
            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                target = hit.collider.GetComponentInParent<IInteractable>();

            HasTarget = target != null;
            bool busy = player.traversal.State != TraversalState.None;
            if (HasTarget && !busy && player.input.InteractPressed) target.Interact(player);
            Prompt = HasTarget && !busy ? "[E] " + target.GetPrompt(player) : "";
        }
    }
}
