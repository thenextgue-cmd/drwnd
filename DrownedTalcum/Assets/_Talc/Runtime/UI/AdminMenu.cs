using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace DrownedTalcum
{
    /// <summary>
    /// F1: ползунки прямо в игре. Только редактор и отладочная сборка.
    /// Файлы проекта не меняет: после выхода из Play всё как было.
    /// «Скопировать» кладёт числа в буфер обмена.
    /// </summary>
    public class AdminMenu : MonoBehaviour
    {
        public PlayerRig player;

        private class Dial
        {
            public string name;
            public float min, max, start;
            public bool whole;
            public Func<float> get;
            public Action<float> set;
            public UnityEngine.UI.Slider slider;
            public UnityEngine.UI.Text label;
        }

        private readonly List<Dial> dials = new List<Dial>();
        private Font font;
        private GameObject panel;
        private UnityEngine.UI.Text invulnerableLabel;

        private void Start()
        {
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildPanel();
            panel.SetActive(false);
        }

        private void Update()
        {
            if (player.input.AdminPressed) SetOpen(!panel.activeSelf);
        }

        // Из Punch System: проверочное замедление времени (клавиши 5 и 6 в блюпринте).
        private void OnDestroy() => Time.timeScale = 1f;

        private void SetOpen(bool open)
        {
            panel.SetActive(open);
            player.input.Blocked = open;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
            if (open) RefreshAll();
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private void AddMovementDials(Transform column)
        {
            PlayerMotor m = player.motor;
            Header(column, "ДВИЖЕНИЕ");
            AddDial(column, "Шаг, м/с", 1f, 8f, () => m.walkSpeed, v => m.walkSpeed = v);
            AddDial(column, "Бег, м/с", 2f, 12f, () => m.sprintSpeed, v => m.sprintSpeed = v);
            AddDial(column, "Разгон", 2f, 30f, () => m.acceleration, v => m.acceleration = v);
            AddDial(column, "Прыжок, м", 0.2f, 3f, () => m.jumpHeight, v => m.jumpHeight = v);
            AddDial(column, "Подкат, м/с", 3f, 16f, () => player.traversal.slideStartSpeed, v => player.traversal.slideStartSpeed = v);
            AddDial(column, "Перекат, м", 1f, 6f, () => player.traversal.rollDistance, v => player.traversal.rollDistance = v);
            AddDial(column, "Лазанье, м/с", 0.5f, 5f, () => player.traversal.climbSpeed, v => player.traversal.climbSpeed = v);
            AddDial(column, "Мышь", 0.02f, 0.4f, () => m.sensitivity, v => m.sensitivity = v);
        }

        private void AddVitalDials(Transform column)
        {
            PlayerVitals v = player.vitals;
            Header(column, "ТЕПЛО И ТАЛЬК");
            AddDial(column, "Остывание в сек", 0f, 10f, () => v.heatLossPerSecond, x => v.heatLossPerSecond = x);
            AddDial(column, "Нагрев в сек", 0f, 40f, () => v.heatGainPerSecond, x => v.heatGainPerSecond = x);
            AddDial(column, "Предел талька", 5f, 100f, () => v.talcLimit, x => v.talcLimit = x);
            AddDial(column, "Выход талька в сек", 0f, 5f, () => v.doseDecayPerSecond, x => v.doseDecayPerSecond = x);
            AddDial(column, "Урон передоза в сек", 0f, 40f, () => v.overdoseDamagePerSecond, x => v.overdoseDamagePerSecond = x);
        }

        private void AddWeaponDials(Transform column)
        {
            Weapon w = player.weapon;
            Header(column, "ОРУЖИЕ (база, без модификаторов)");
            AddDial(column, "Урон", 1f, 150f, () => w.Data.damage, v => w.Data.damage = v);
            AddDial(column, "Выстрелов в мин", 60f, 1200f, () => w.Data.fireRate, v => w.Data.fireRate = v);
            AddDial(column, "Магазин", 1f, 60f, () => w.Data.magazineSize, v => w.Data.magazineSize = v, true);
            AddDial(column, "Перезарядка, сек", 0.3f, 5f, () => w.Data.reloadTime, v => w.Data.reloadTime = v);
            AddDial(column, "Разброс, град", 0f, 8f, () => w.Data.spread, v => w.Data.spread = v);
            AddDial(column, "Отдача, град", 0f, 10f, () => w.Data.recoil, v => w.Data.recoil = v);
        }

        private void AddViewDials(Transform column)
        {
            ViewModelMotion a = player.viewModel;
            Header(column, "РУКИ И КАМЕРА");
            AddDial(column, "Руки: вправо", -0.1f, 0.4f, () => a.hipPosition.x, v => a.hipPosition.x = v);
            AddDial(column, "Руки: вверх", -0.4f, 0.1f, () => a.hipPosition.y, v => a.hipPosition.y = v);
            AddDial(column, "Руки: вперёд", 0.15f, 0.8f, () => a.hipPosition.z, v => a.hipPosition.z = v);
            AddDial(column, "Качание", 0f, 3f, () => a.swayScale, v => a.swayScale = v);
            AddDial(column, "Шаг рук", 0f, 0.04f, () => a.bobAmount, v => a.bobAmount = v);
            AddDial(column, "Толчок назад", 0f, 0.15f, () => a.kickBack, v => a.kickBack = v);
            AddDial(column, "Скорость времени", 0.1f, 1f, () => Time.timeScale, v => Time.timeScale = v);
            AddDial(column, "Угол обзора", 50f, 100f, () => a.baseFov, v => a.baseFov = v);
        }

        private void BuildPanel()
        {
            var canvasObject = new GameObject("AdminCanvas", typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            panel = new GameObject("Panel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            panel.transform.SetParent(canvasObject.transform, false);
            panel.GetComponent<UnityEngine.UI.Image>().color = new Color(0.05f, 0.06f, 0.07f, 0.92f);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(30f, 0f);
            rect.sizeDelta = new Vector2(1040f, 760f);

            Transform left = Column("Left", 20f);
            Transform right = Column("Right", 530f);
            AddMovementDials(left);
            AddVitalDials(left);
            AddWeaponDials(right);
            AddViewDials(right);

            AddButton("Сбросить", 20f, ResetAll);
            AddButton("Скопировать", 270f, CopyAll);
            AddButton("Патроны", 520f, () => player.weapon.AddReserve(player.weapon.Data.maxReserve));
            invulnerableLabel = AddButton("", 770f, ToggleInvulnerable);
            UpdateInvulnerableLabel();
        }

        private Transform Column(string name, float x)
        {
            var column = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup));
            column.transform.SetParent(panel.transform, false);
            var rect = (RectTransform)column.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -16f);
            rect.sizeDelta = new Vector2(490f, 660f);
            var layout = column.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return column.transform;
        }

        private void Header(Transform column, string text)
        {
            UnityEngine.UI.Text label = Label(column, text, 20, new Color(0.95f, 0.6f, 0.25f));
            label.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 38f;
            label.alignment = TextAnchor.LowerLeft;
        }

        private void AddDial(Transform column, string name, float min, float max,
            Func<float> get, Action<float> set, bool whole = false)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.LayoutElement));
            row.transform.SetParent(column, false);
            row.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 34f;

            UnityEngine.UI.Text label = Label(row.transform, name, 18, Color.white);
            Place(label.rectTransform, 0f, 0.56f);

            GameObject sliderObject = UnityEngine.UI.DefaultControls.CreateSlider(
                new UnityEngine.UI.DefaultControls.Resources());
            sliderObject.transform.SetParent(row.transform, false);
            Place((RectTransform)sliderObject.transform, 0.58f, 1f);
            var slider = sliderObject.GetComponent<UnityEngine.UI.Slider>();
            sliderObject.transform.Find("Background").GetComponent<UnityEngine.UI.Image>().color =
                new Color(0.25f, 0.27f, 0.3f);
            slider.fillRect.GetComponent<UnityEngine.UI.Image>().color = new Color(0.95f, 0.6f, 0.25f);

            var dial = new Dial
            {
                name = name, min = min, max = max, whole = whole, start = get(),
                get = get, set = set, slider = slider, label = label
            };
            // Иначе WASD и стрелки двигают выбранный ползунок.
            slider.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = whole;
            slider.SetValueWithoutNotify(get());
            slider.onValueChanged.AddListener(value =>
            {
                dial.set(value);
                UpdateLabel(dial);
            });
            dials.Add(dial);
            UpdateLabel(dial);
        }

        private UnityEngine.UI.Text AddButton(string text, float x, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject("Button", typeof(RectTransform), typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.Button));
            go.transform.SetParent(panel.transform, false);
            go.GetComponent<UnityEngine.UI.Image>().color = new Color(0.22f, 0.24f, 0.28f);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, 20f);
            rect.sizeDelta = new Vector2(240f, 48f);
            var button = go.GetComponent<UnityEngine.UI.Button>();
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(action);
            UnityEngine.UI.Text label = Label(go.transform, text, 20, Color.white);
            label.alignment = TextAnchor.MiddleCenter;
            Place(label.rectTransform, 0f, 1f);
            return label;
        }

        private UnityEngine.UI.Text Label(Transform parent, string text, int size, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<UnityEngine.UI.Text>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.text = text;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return label;
        }

        private static void Place(RectTransform rect, float from, float to)
        {
            rect.anchorMin = new Vector2(from, 0f);
            rect.anchorMax = new Vector2(to, 1f);
            rect.offsetMin = new Vector2(0f, 6f);
            rect.offsetMax = new Vector2(0f, -6f);
        }

        private static string Format(Dial dial)
        {
            string format = dial.whole ? "0" : dial.max <= 1f ? "0.000" : "0.00";
            return dial.get().ToString(format, CultureInfo.InvariantCulture);
        }

        private static void UpdateLabel(Dial dial) => dial.label.text = dial.name + ":  " + Format(dial);

        private void RefreshAll()
        {
            foreach (Dial dial in dials)
            {
                dial.slider.SetValueWithoutNotify(dial.get());
                UpdateLabel(dial);
            }
        }

        private void ResetAll()
        {
            foreach (Dial dial in dials) dial.set(dial.start);
            RefreshAll();
        }

        private void CopyAll()
        {
            var text = new StringBuilder();
            foreach (Dial dial in dials)
            {
                text.Append(dial.name).Append(" = ").Append(Format(dial));
                if (!Mathf.Approximately(dial.get(), dial.start)) text.Append("  (изменено)");
                text.Append('\n');
            }
            GUIUtility.systemCopyBuffer = text.ToString();
        }

        private void ToggleInvulnerable()
        {
            player.vitals.invulnerable = !player.vitals.invulnerable;
            UpdateInvulnerableLabel();
        }

        private void UpdateInvulnerableLabel()
        {
            invulnerableLabel.text = player.vitals.invulnerable ? "Бессмертие: да" : "Бессмертие: нет";
        }
    }
}
