using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Анимация пистолета без клипов: затвор, магазин, левая рука при перезарядке.</summary>
    public class PistolAnimator : MonoBehaviour
    {
        public Weapon weapon;
        public Transform slide;
        public Transform magazine;
        public Transform leftHand;

        public float slideTravel = 0.035f;
        public float slideReturn = 22f;
        public Vector3 magazineDrop = new Vector3(0f, -0.26f, -0.09f);
        public Vector3 handDrop = new Vector3(-0.04f, -0.26f, -0.1f);
        public Vector3 reloadAngles = new Vector3(-12f, 0f, 14f);

        private Vector3 slideHome, magazineHome, handHome;
        private Quaternion home;
        private float slideBack;

        private void Awake()
        {
            slideHome = slide.localPosition;
            magazineHome = magazine.localPosition;
            handHome = leftHand.localPosition;
            home = transform.localRotation;
        }

        private void OnEnable() => weapon.Fired += OnFired;
        private void OnDisable() => weapon.Fired -= OnFired;
        private void OnFired() => slideBack = 1f;

        private void LateUpdate()
        {
            float p = weapon.ReloadProgress;
            // Рука уходит вниз с магазином, возвращается с новым, затвор щёлкает в конце.
            float drop = Smooth(0.08f, 0.35f, p) - Smooth(0.45f, 0.75f, p);
            float tilt = Smooth(0f, 0.15f, p) - Smooth(0.8f, 1f, p);
            float rack = Smooth(0.78f, 0.86f, p) - Smooth(0.88f, 0.94f, p);

            // Пустой магазин: затвор стоит сзади.
            bool locked = weapon.Ammo == 0 && p < 0.9f;
            slideBack = locked ? 1f : Mathf.Lerp(slideBack, 0f, 1f - Mathf.Exp(-slideReturn * Time.deltaTime));

            slide.localPosition = slideHome + Vector3.back * (slideTravel * Mathf.Max(slideBack, rack));
            magazine.localPosition = magazineHome + magazineDrop * drop;
            leftHand.localPosition = handHome + handDrop * drop;
            transform.localRotation = home * Quaternion.Euler(reloadAngles * tilt);
        }

        private static float Smooth(float from, float to, float value)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
        }
    }
}
