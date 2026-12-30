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

        [Header("Ближний бой: сдвиг и поворот на пике удара")]
        public Vector3 jabHand = new Vector3(-0.02f, 0.02f, 0.24f);
        public Vector3 jabRecoil = new Vector3(0.05f, -0.03f, -0.05f);
        [Tooltip("Куда уходит левая рука, пока бьёт правая.")]
        public Vector3 handAway = new Vector3(-0.12f, -0.4f, -0.3f);
        public Vector3 whipMove = new Vector3(-0.12f, 0.06f, 0.22f);
        public Vector3 whipAngles = new Vector3(-8f, -48f, 26f);
        public Vector3 backhandMove = new Vector3(-0.02f, 0.05f, 0.2f);
        public Vector3 backhandAngles = new Vector3(-10f, 34f, -34f);

        private Vector3 rootHome;
        private Vector3 slideHome, magazineHome, handHome;
        private Quaternion home;
        private float slideBack;

        private void Awake()
        {
            slideHome = slide.localPosition;
            magazineHome = magazine.localPosition;
            handHome = leftHand.localPosition;
            home = transform.localRotation;
            rootHome = transform.localPosition;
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
            Vector3 hand = handDrop * drop;
            Vector3 move = Vector3.zero;
            Vector3 angles = reloadAngles * tilt;
            AddStrike(ref hand, ref move, ref angles);

            leftHand.localPosition = handHome + hand;
            transform.localPosition = rootHome + move;
            transform.localRotation = home * Quaternion.Euler(angles);
        }

        private void AddStrike(ref Vector3 hand, ref Vector3 move, ref Vector3 angles)
        {
            PlayerMelee melee = weapon.player.melee;
            if (!melee.IsStriking) return;
            float p = melee.Progress;
            // Быстрый выпад к моменту попадания, потом возврат.
            float strike = Smooth(0f, melee.hitMoment, p) - Smooth(melee.hitMoment + 0.1f, 1f, p);
            switch (melee.Strike)
            {
                case 0:
                    hand += jabHand * strike;
                    move += jabRecoil * strike;
                    break;
                case 1:
                    hand += handAway * strike;
                    move += whipMove * strike;
                    angles += whipAngles * strike;
                    break;
                default:
                    // Наотмашь: сначала замах в сторону второго удара, затем обратно.
                    hand += handAway * Smooth(0f, 0.18f, p) * (1f - Smooth(0.6f, 1f, p));
                    float windUp = Smooth(0f, 0.18f, p) - Smooth(0.18f, melee.hitMoment, p);
                    move += backhandMove * strike + whipMove * (0.5f * windUp);
                    angles += backhandAngles * strike + whipAngles * (0.6f * windUp);
                    break;
            }
        }

        private static float Smooth(float from, float to, float value)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
        }
    }
}
