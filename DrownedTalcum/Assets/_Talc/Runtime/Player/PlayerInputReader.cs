using UnityEngine;
using UnityEngine.InputSystem;

namespace DrownedTalcum
{
    /// <summary>Весь ввод игрока. Остальные скрипты клавиш не знают.</summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInputReader : MonoBehaviour
    {
        private InputAction move, look, jump, sprint, crouch, fire, aim, reload, interact, admin;

        /// <summary>Ставит админ-меню, когда открыто.</summary>
        public bool Blocked { get; set; }

        private bool Active => !Blocked && Cursor.lockState == CursorLockMode.Locked;

        public Vector2 Move => Active ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        public Vector2 Look => Active ? look.ReadValue<Vector2>() : Vector2.zero;
        public bool JumpPressed => Active && jump.WasPressedThisFrame();
        public bool SprintHeld => Active && sprint.IsPressed();
        public bool CrouchHeld => Active && crouch.IsPressed();
        public bool FirePressed => Active && fire.WasPressedThisFrame();
        public bool FireHeld => Active && fire.IsPressed();
        public bool AimHeld => Active && aim.IsPressed();
        public bool ReloadPressed => Active && reload.WasPressedThisFrame();
        public bool InteractPressed => Active && interact.WasPressedThisFrame();
        public bool AdminPressed => admin.WasPressedThisFrame();

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            look = new InputAction("Look", InputActionType.PassThrough, "<Mouse>/delta");
            jump = Button("Jump", "<Keyboard>/space");
            sprint = Button("Sprint", "<Keyboard>/leftShift");
            crouch = Button("Crouch", "<Keyboard>/leftCtrl");
            fire = Button("Fire", "<Mouse>/leftButton");
            aim = Button("Aim", "<Mouse>/rightButton");
            reload = Button("Reload", "<Keyboard>/r");
            interact = Button("Interact", "<Keyboard>/e");
            admin = Button("Admin", "<Keyboard>/f1");
        }

        private static InputAction Button(string name, string binding)
        {
            return new InputAction(name, InputActionType.Button, binding);
        }

        private InputAction[] All => new[] { move, look, jump, sprint, crouch, fire, aim, reload, interact, admin };

        private void OnEnable()
        {
            foreach (InputAction action in All) action.Enable();
        }

        private void OnDisable()
        {
            foreach (InputAction action in All) action.Disable();
        }

        private void OnDestroy()
        {
            foreach (InputAction action in All) action.Dispose();
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void LateUpdate()
        {
            // Esc в редакторе отпускает курсор. Клик по игре возвращает его. Этот клик не стреляет:
            // выстрел читается раньше, пока курсор ещё свободен.
            if (!Blocked && Cursor.lockState != CursorLockMode.Locked && fire.WasPressedThisFrame())
                Cursor.lockState = CursorLockMode.Locked;
        }
    }
}
