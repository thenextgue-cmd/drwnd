using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>
    /// HUD только показывает, ничего не решает.
    /// Безумия здесь нет намеренно: по канону это внутренняя шкала, игрок её не видит.
    /// </summary>
    public class HudView : MonoBehaviour
    {
        public PlayerRig player;

        [Header("Шкалы")]
        public RectTransform healthFill;
        public RectTransform heatFill;
        public RectTransform doseFill;
        public RectTransform awakeFill;
        public RectTransform limitMark;
        public UnityEngine.UI.Text stateText;

        [Header("Оружие")]
        public UnityEngine.UI.Text ammoText;
        public UnityEngine.UI.Text weaponText;
        public UnityEngine.UI.Text modifiersText;

        [Header("Центр")]
        public RectTransform[] crosshair = new RectTransform[4];
        public CanvasGroup crosshairGroup;
        public CanvasGroup hitMarker;
        public UnityEngine.UI.Graphic[] hitMarkerLines = new UnityEngine.UI.Graphic[0];
        public UnityEngine.UI.Text promptText;
        public UnityEngine.UI.Graphic damageOverlay;
        public RectTransform lockMarker;

        public Color hitColor = Color.white;
        public Color killColor = new Color(0.9f, 0.2f, 0.15f);

        private static readonly Vector2[] Directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        private readonly StringBuilder builder = new StringBuilder();
        private Canvas canvas;
        private float damageFlash;

        private void Awake() => canvas = GetComponent<Canvas>();

        private void OnEnable()
        {
            if (player == null)
            {
                Debug.LogError("HudView: не назначен игрок (поле Player).", this);
                enabled = false;
                return;
            }
            player.weapon.HitLanded += OnHit;
            player.vitals.Damaged += OnDamaged;
            player.melee.HitLanded += OnMeleeHit;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.weapon.HitLanded -= OnHit;
            player.vitals.Damaged -= OnDamaged;
            player.melee.HitLanded -= OnMeleeHit;
        }

        private void OnHit(HitResult result, bool head)
        {
            hitMarker.alpha = 1f;
            hitMarker.transform.localScale = Vector3.one * (head ? 1.4f : 1f);
            Color color = result == HitResult.Kill ? killColor : hitColor;
            foreach (UnityEngine.UI.Graphic line in hitMarkerLines) line.color = color;
        }

        private void OnMeleeHit(HitResult result) => OnHit(result, false);

        private void OnDamaged() => damageFlash = 0.35f;

        private void LateUpdate()
        {
            UpdateVitals();
            UpdateWeapon();
            UpdateCenter();
        }

        private void UpdateVitals()
        {
            PlayerVitals v = player.vitals;
            SetFill(healthFill, v.Health / v.maxHealth);
            SetFill(heatFill, v.Heat / v.maxHeat);
            SetFill(doseFill, v.Dose / v.maxDose);
            SetFill(awakeFill, v.AwakeDose / v.maxDose);
            float limit = Mathf.Clamp01(v.talcLimit / v.maxDose);
            limitMark.anchorMin = new Vector2(limit, 0f);
            limitMark.anchorMax = new Vector2(limit, 1f);

            SetText(stateText, v.IsOverdosed ? "ПЕРЕДОЗ" : v.IsFreezing ? "ЗАМЕРЗАЕШЬ" : v.IsWarm ? "тепло" : "");

            damageFlash = Mathf.MoveTowards(damageFlash, 0f, Time.deltaTime);
            float drain = v.IsOverdosed || v.IsFreezing ? 0.12f + 0.06f * Mathf.Sin(Time.time * 5f) : 0f;
            Color overlay = damageOverlay.color;
            overlay.a = Mathf.Max(damageFlash, drain);
            damageOverlay.color = overlay;
        }

        private void UpdateWeapon()
        {
            Weapon w = player.weapon;
            SetText(ammoText, w.IsHolstered ? "" : w.IsReloading ? "..." : w.Ammo + " / " + w.Reserve);
            SetText(weaponText, w.Data.title);

            builder.Clear();
            Append(w.modifiers.Entries);
            Append(player.modifiers.Entries);
            SetText(modifiersText, builder.ToString());
        }

        private void Append(IReadOnlyList<ModifierStack.Entry> entries)
        {
            foreach (ModifierStack.Entry entry in entries)
            {
                builder.Append(entry.data.title);
                if (entry.Timed) builder.Append("  ").Append(Mathf.CeilToInt(entry.timeLeft)).Append(" с");
                builder.Append('\n');
            }
        }

        private void UpdateCenter()
        {
            // Просвет прицела равен настоящему разбросу, а не нарисован на глаз.
            float half = player.viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float pixels = Mathf.Tan(player.weapon.CurrentSpread * Mathf.Deg2Rad) / Mathf.Tan(half) * Screen.height * 0.5f;
            float gap = Mathf.Max(4f, pixels / canvas.scaleFactor);
            for (int i = 0; i < crosshair.Length; i++) crosshair[i].anchoredPosition = Directions[i] * gap;

            bool hidden = player.motor.IsSprinting || player.weapon.IsReloading || player.weapon.IsLowered;
            crosshairGroup.alpha = hidden ? 0f : 1f - player.viewModel.AimBlend;
            hitMarker.alpha = Mathf.MoveTowards(hitMarker.alpha, 0f, Time.deltaTime * 5f);
            SetText(promptText, player.interactor.HasTarget ? player.interactor.Prompt : player.traversal.Hint);
            UpdateLockMarker();
        }

        private void UpdateLockMarker()
        {
            bool visible = player.targetLock.IsLocked;
            Vector3 screen = visible ? player.viewCamera.WorldToScreenPoint(player.targetLock.Point) : Vector3.back;
            visible &= screen.z > 0f;
            if (lockMarker.gameObject.activeSelf != visible) lockMarker.gameObject.SetActive(visible);
            // Canvas в режиме Overlay: мировая позиция элемента равна пикселям экрана.
            if (visible) lockMarker.position = new Vector3(screen.x, screen.y, 0f);
        }

        private static void SetFill(RectTransform fill, float value)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        }

        private static void SetText(UnityEngine.UI.Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}
