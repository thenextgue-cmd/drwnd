using UnityEngine;

namespace DrownedTalcum
{
    public enum TraversalState { None, Slide, Roll, Climb, Vault }

    /// <summary>
    /// Подкат, перекат, лазанье по стене и перелезание. Перенос из Advanced Punch System (Slide, Roll, Climb System, Vault System).
    /// Функций StartClimbing и Vault в присланном блюпринте нет, есть только их вызовы: их содержимое написано заново.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class PlayerTraversal : MonoBehaviour
    {
        public PlayerRig player;

        [Header("Подкат: Alt на бегу, держать")]
        public float slideStartSpeed = 8.5f;
        public float slideFriction = 5.5f;
        public float slideEndSpeed = 2.5f;

        [Header("Перекат: Alt шагом")]
        public float rollDistance = 3f;
        public float rollTime = 0.45f;
        public float rollTilt = 14f;
        public float rollCooldown = 0.35f;

        [Header("Лазанье: E у стены")]
        public float climbSpeed = 1.8f;
        public float climbReach = 0.8f;
        public float wallGap = 0.12f;

        [Header("Перелезание: F")]
        public float vaultReach = 1.1f;
        public float vaultMinHeight = 0.35f;
        public float vaultMaxHeight = 1.5f;
        public float vaultTime = 0.5f;

        private Vector3 direction;
        private float speed;
        private float timer;
        private float nextRollTime;
        private Vector3 wallNormal;
        private Vector3 vaultFrom;
        private Vector3 vaultTo;

        public TraversalState State { get; private set; }
        /// <summary>Руки заняты, оружие опущено.</summary>
        public bool HandsBusy => State == TraversalState.Climb || State == TraversalState.Vault;
        public string Hint { get; private set; } = "";

        private void OnDisable() => Finish(Vector3.zero);

        private void Update()
        {
            switch (State)
            {
                case TraversalState.Slide: UpdateSlide(); break;
                case TraversalState.Roll: UpdateRoll(); break;
                case TraversalState.Climb: UpdateClimb(); break;
                case TraversalState.Vault: UpdateVault(); break;
                default: UpdateIdle(); break;
            }
        }

        /// <summary>Смерть и возрождение: бросить всё, что делал.</summary>
        public void Cancel() => Finish(Vector3.zero);

        private void UpdateIdle()
        {
            PlayerInputReader input = player.input;
            bool canVault = FindLedge(vaultReach, vaultMinHeight, vaultMaxHeight, out Vector3 ledge);
            bool canClimb = !canVault && !player.interactor.HasTarget && FindWall(transform.forward, climbReach, out _);
            Hint = canVault ? "[F] Перелезть" : canClimb ? "[E] Лезть" : "";

            if (canVault && input.VaultPressed) StartVault(ledge);
            else if (canClimb && input.InteractPressed) StartClimb();
            else if (input.DodgePressed && player.motor.IsGrounded) StartDodge();
        }

        private void StartDodge()
        {
            if (player.motor.IsSprinting)
            {
                direction = transform.forward;
                speed = slideStartSpeed;
                Begin(TraversalState.Slide);
                player.motor.ForceCrouch = true;
                return;
            }
            if (Time.time < nextRollTime) return;
            Vector2 move = player.input.Move;
            Vector3 wanted = transform.right * move.x + transform.forward * move.y;
            direction = wanted.sqrMagnitude > 0.01f ? wanted.normalized : -transform.forward;
            Begin(TraversalState.Roll);
            player.motor.ForceCrouch = true;
            float side = Vector3.Dot(direction, transform.right);
            player.motor.WantedRoll = -rollTilt * (Mathf.Abs(side) > 0.3f ? Mathf.Sign(side) : 0.5f);
        }

        private void UpdateSlide()
        {
            speed -= slideFriction * Time.deltaTime;
            player.motor.Push((direction * speed + Vector3.down * 4f) * Time.deltaTime);
            // Как в блюпринте: отпустил Alt или потерял землю, подкат кончился.
            if (!player.input.DodgeHeld || !player.motor.IsGrounded || speed <= slideEndSpeed)
                Finish(direction * Mathf.Max(speed, 0f));
        }

        private void UpdateRoll()
        {
            float before = RollCurve(timer / rollTime);
            timer += Time.deltaTime;
            float after = RollCurve(timer / rollTime);
            player.motor.Push(direction * ((after - before) * rollDistance) + Vector3.down * (4f * Time.deltaTime));
            if (timer < rollTime) return;
            nextRollTime = Time.time + rollCooldown;
            Finish(direction * 2f);
        }

        private static float RollCurve(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        private void StartClimb()
        {
            if (!FindWall(transform.forward, climbReach, out RaycastHit hit)) return;
            wallNormal = Flat(hit.normal);
            Begin(TraversalState.Climb);
        }

        private void UpdateClimb()
        {
            PlayerInputReader input = player.input;
            if (input.JumpPressed)
            {
                Finish(wallNormal * 3f + Vector3.up * 4f);
                return;
            }
            if (input.InteractPressed)
            {
                Finish(Vector3.zero);
                return;
            }

            Vector2 move = input.Move;
            if (!FindWall(-wallNormal, climbReach + 0.3f, out RaycastHit hit))
            {
                // Стена кончилась на уровне груди: вылезаем наверх (ClimbWallFront).
                if (move.y > 0f && FindLedge(climbReach + 0.4f, -0.2f, 1.9f, out Vector3 ledge)) StartVault(ledge);
                else Finish(Vector3.zero);
                return;
            }

            wallNormal = Flat(hit.normal);
            Vector3 right = Vector3.Cross(wallNormal, Vector3.up);
            Vector3 velocity = (Vector3.up * move.y + right * move.x) * climbSpeed;
            float gap = hit.distance - player.motor.Radius - wallGap;
            velocity -= wallNormal * Mathf.Clamp(gap * 10f, -2f, 2f);
            player.motor.Push(velocity * Time.deltaTime);
            if (move.y < 0f && player.motor.IsGrounded) Finish(Vector3.zero);
        }

        private void StartVault(Vector3 ledge)
        {
            vaultFrom = transform.position;
            vaultTo = ledge;
            Begin(TraversalState.Vault);
        }

        private void UpdateVault()
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / vaultTime);
            // Сначала вверх, потом вперёд, иначе тело проходит сквозь угол.
            float rise = Mathf.SmoothStep(0f, 1f, t * 1.7f);
            float forward = Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.7f);
            Vector3 position = Vector3.Lerp(vaultFrom, vaultTo, forward);
            position.y = Mathf.Lerp(vaultFrom.y, vaultTo.y, rise);
            player.motor.Warp(position);
            if (t >= 1f) Finish(Flat(vaultTo - vaultFrom) * 2f);
        }

        private void Begin(TraversalState state)
        {
            State = state;
            timer = 0f;
            Hint = "";
            player.motor.MovementLocked = true;
        }

        private void Finish(Vector3 velocity)
        {
            if (State == TraversalState.None) return;
            State = TraversalState.None;
            player.motor.MovementLocked = false;
            player.motor.ForceCrouch = false;
            player.motor.WantedRoll = 0f;
            player.motor.SetVelocity(velocity);
        }

        /// <summary>Отвесная стена на уровне груди.</summary>
        private bool FindWall(Vector3 forward, float reach, out RaycastHit hit)
        {
            Vector3 origin = transform.position + Vector3.up * 1.2f;
            return Cast(origin, forward, reach, out hit)
                   && Mathf.Abs(hit.normal.y) < 0.3f
                   && hit.collider.GetComponentInParent<NoClimb>() == null
                   && hit.collider.GetComponentInParent<IDamageable>() == null;
        }

        /// <summary>Верх препятствия перед игроком, где можно встать.</summary>
        private bool FindLedge(float reach, float minHeight, float maxHeight, out Vector3 ledge)
        {
            ledge = default;
            Vector3 feet = transform.position;
            Vector3 forward = State == TraversalState.Climb ? -wallNormal : transform.forward;

            // Ищем переднюю грань на нескольких высотах: низкий ящик и высокий бортик.
            float distance = -1f;
            Collider obstacle = null;
            for (float height = 0.25f; height <= 1.2f; height += 0.3f)
            {
                if (!Cast(feet + Vector3.up * height, forward, reach, out RaycastHit front)) continue;
                if (Mathf.Abs(front.normal.y) > 0.3f) continue;
                distance = front.distance;
                obstacle = front.collider;
                break;
            }
            if (obstacle == null) return false;
            if (obstacle.GetComponentInParent<NoClimb>() != null) return false;
            if (obstacle.GetComponentInParent<IDamageable>() != null) return false;

            Vector3 above = feet + forward * (distance + player.motor.Radius + 0.05f) + Vector3.up * (maxHeight + 0.5f);
            if (!Cast(above, Vector3.down, maxHeight - minHeight + 0.5f, out RaycastHit top))
            {
                // Тонкий бортик: проверяем его верх у самой грани, приземляемся за ним.
                above = feet + forward * (distance + 0.05f) + Vector3.up * (maxHeight + 0.5f);
                if (!Cast(above, Vector3.down, maxHeight - minHeight + 0.5f, out top)) return false;
            }
            if (top.normal.y < 0.7f) return false;
            ledge = top.point + Vector3.up * 0.03f;
            return player.motor.FitsAt(ledge);
        }

        private static bool Cast(Vector3 origin, Vector3 direction, float distance, out RaycastHit hit)
        {
            return Physics.Raycast(origin, direction, out hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private static Vector3 Flat(Vector3 value)
        {
            value.y = 0f;
            return value.normalized;
        }
    }
}
