using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Корень игрока: ссылки на его части и возрождение.</summary>
    public class PlayerRig : MonoBehaviour
    {
        public PlayerInputReader input;
        public PlayerMotor motor;
        public PlayerVitals vitals;
        public ModifierStack modifiers;
        public PlayerInteractor interactor;
        public Camera viewCamera;
        public ViewModelMotion viewModel;
        public Weapon weapon;
        public PlayerTraversal traversal;
        public PlayerMelee melee;
        public PlayerTargetLock targetLock;
        public CameraShake shake;
        public LocomotionState locomotion;

        [Tooltip("Ниже этой высоты игрок возрождается: выпал из уровня.")]
        public float killHeight = -20f;

        private Vector3 spawnPosition;
        private float spawnYaw;

        private void Awake()
        {
            spawnPosition = transform.position;
            spawnYaw = transform.eulerAngles.y;
        }

        private void OnEnable() => vitals.Died += Respawn;
        private void OnDisable() => vitals.Died -= Respawn;

        private void Update()
        {
            if (transform.position.y < killHeight) Respawn();
        }

        /// <summary>Деталь уходит на оружие, эффект на игрока.</summary>
        public ModifierStack StackFor(ModifierData data)
        {
            return data.target == ModifierTarget.Weapon ? weapon.modifiers : modifiers;
        }

        private void Respawn()
        {
            traversal.Cancel();
            modifiers.Clear();
            vitals.ResetVitals();
            motor.Teleport(spawnPosition, spawnYaw);
        }
    }
}
