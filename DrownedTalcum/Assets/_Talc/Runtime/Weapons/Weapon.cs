using System;
using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Стрельба лучом из камеры, магазин, перезарядка.</summary>
    public class Weapon : MonoBehaviour
    {
        [Header("Ссылки")]
        public WeaponData source;
        public PlayerRig player;
        public ModifierStack modifiers;
        public Transform sightPoint;
        public GameObject muzzleFlash;
        public AudioSource audioSource;
        public Material impactMaterial;
        public Material sparkMaterial;

        private const float FlashTime = 0.04f;

        private AudioClip shotClip;
        private AudioClip clickClip;
        private ImpactMarks marks;
        private BulletTracers tracers;
        private float nextShotTime;
        private float reloadStart;
        private float flashUntil;

        /// <summary>Копия на время игры: админ-меню не портит файл оружия.</summary>
        public WeaponData Data { get; private set; }
        public int Ammo { get; private set; }
        public int Reserve { get; private set; }
        public bool IsReloading { get; private set; }
        /// <summary>Убран клавишей Q.</summary>
        public bool IsHolstered { get; private set; }
        /// <summary>Руки опущены: убран, лезем или перелезаем.</summary>
        public bool IsLowered => IsHolstered || player.traversal.HandsBusy;
        public float ReloadProgress => IsReloading
            ? Mathf.Clamp01((Time.time - reloadStart) / Mathf.Max(0.01f, Get(StatId.ReloadTime)))
            : 0f;
        public int MagazineSize => Mathf.Max(1, Mathf.RoundToInt(Get(StatId.MagazineSize)));
        public float RecoilScale => Data.recoil > 0f ? Get(StatId.Recoil) / Data.recoil : 0f;
        public float CurrentSpread =>
            Get(StatId.Spread) * Mathf.Lerp(1f, Data.aimSpread, player.viewModel.AimBlend)
                               * (1f + player.motor.PlanarSpeed * 0.12f);

        public event Action Fired;
        /// <summary>Результат и попадание в голову.</summary>
        public event Action<HitResult, bool> HitLanded;

        private void Awake()
        {
            ResetData();
            Ammo = MagazineSize;
            Reserve = Data.startReserve;
            shotClip = ProceduralAudio.Shot();
            clickClip = ProceduralAudio.Click();
            marks = new ImpactMarks(impactMaterial, sparkMaterial, 32);
            tracers = new BulletTracers(sparkMaterial, 6);
            muzzleFlash.SetActive(false);
        }

        private void OnEnable() => modifiers.Changed += OnModifiersChanged;

        private void OnDisable()
        {
            modifiers.Changed -= OnModifiersChanged;
            IsReloading = false;
        }

        private void OnDestroy()
        {
            marks.Dispose();
            tracers.Dispose();
            Destroy(Data);
            Destroy(shotClip);
            Destroy(clickClip);
        }

        private void ResetData()
        {
            if (Data != null) Destroy(Data);
            Data = Instantiate(source);
        }

        public float Get(StatId stat)
        {
            return StatMath.Evaluate(BaseValue(stat), stat, modifiers.Changes, player.modifiers.Changes);
        }

        public bool AddReserve(int amount)
        {
            if (Reserve >= Data.maxReserve) return false;
            Reserve = Mathf.Min(Data.maxReserve, Reserve + amount);
            return true;
        }

        /// <summary>Сколько патронов переходит из запаса в магазин.</summary>
        public static int CalculateReload(int ammo, int magazineSize, int reserve)
        {
            return Mathf.Clamp(magazineSize - ammo, 0, Mathf.Max(0, reserve));
        }

        private float BaseValue(StatId stat)
        {
            switch (stat)
            {
                case StatId.Damage: return Data.damage;
                case StatId.FireRate: return Data.fireRate;
                case StatId.MagazineSize: return Data.magazineSize;
                case StatId.ReloadTime: return Data.reloadTime;
                case StatId.Spread: return Data.spread;
                case StatId.Recoil: return Data.recoil;
                case StatId.Range: return Data.range;
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, "Это не параметр оружия");
            }
        }

        private void Update()
        {
            marks.Tick();
            tracers.Tick(Time.deltaTime);
            if (muzzleFlash.activeSelf && Time.time >= flashUntil) muzzleFlash.SetActive(false);

            if (player.input.HolsterPressed && !player.melee.IsStriking) IsHolstered = !IsHolstered;
            if (IsLowered) IsReloading = false;

            if (IsReloading)
            {
                if (ReloadProgress >= 1f) FinishReload();
                return;
            }

            if (IsLowered || player.melee.IsStriking) return;
            if (player.input.ReloadPressed) TryStartReload();
            else if (Data.automatic ? player.input.FireHeld : player.input.FirePressed) TryFire();
        }

        private void TryFire()
        {
            if (Time.time < nextShotTime || player.motor.IsSprinting) return;
            if (Data.fireOnlyWhenAiming && !player.input.AimHeld) return;
            if (Ammo <= 0)
            {
                nextShotTime = Time.time + 0.25f;
                audioSource.PlayOneShot(clickClip, 0.6f);
                TryStartReload();
                return;
            }

            Ammo--;
            nextShotTime = Time.time + 60f / Mathf.Max(1f, Get(StatId.FireRate));
            CastShot();

            float recoil = Get(StatId.Recoil) * Mathf.Lerp(1f, 0.7f, player.viewModel.AimBlend);
            player.motor.AddRecoil(recoil, UnityEngine.Random.Range(-0.35f, 0.35f) * recoil);
            muzzleFlash.transform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            muzzleFlash.SetActive(true);
            flashUntil = Time.time + FlashTime;
            audioSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            audioSource.PlayOneShot(shotClip);
            Fired?.Invoke();
        }

        private void CastShot()
        {
            Transform view = player.viewCamera.transform;
            Vector2 offset = UnityEngine.Random.insideUnitCircle * CurrentSpread;
            Vector3 direction = view.rotation * Quaternion.Euler(-offset.y, offset.x, 0f) * Vector3.forward;

            float range = Get(StatId.Range);
            bool landed = Physics.Raycast(view.position, direction, out RaycastHit hit, range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            tracers.Fire(muzzleFlash.transform.position, landed ? hit.point : view.position + direction * range);
            if (!landed) return;

            marks.Place(hit);
            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target == null) return;

            bool head = hit.collider.TryGetComponent(out HeadHitbox _);
            float damage = Get(StatId.Damage) * (head ? Data.headMultiplier : 1f);
            HitResult result = target.TakeDamage(damage, hit.point, direction);
            if (result == HitResult.None) return;
            player.shake.Kick(head ? 0.6f : 0.35f);
            HitLanded?.Invoke(result, head);
        }

        private void TryStartReload()
        {
            if (CalculateReload(Ammo, MagazineSize, Reserve) <= 0) return;
            IsReloading = true;
            reloadStart = Time.time;
        }

        private void FinishReload()
        {
            int moved = CalculateReload(Ammo, MagazineSize, Reserve);
            Ammo += moved;
            Reserve -= moved;
            IsReloading = false;
            audioSource.PlayOneShot(clickClip, 0.8f);
        }

        private void OnModifiersChanged()
        {
            // Сняли длинный магазин: лишние патроны возвращаются в запас, а не пропадают.
            int extra = Ammo - MagazineSize;
            if (extra <= 0) return;
            Ammo -= extra;
            Reserve += extra;
        }
    }
}
