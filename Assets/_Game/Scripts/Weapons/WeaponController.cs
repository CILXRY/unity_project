using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 全自动 hitscan 步枪：射速、散布扩散与恢复、后坐力、弹匣装填、命中判定与全套反馈。
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        [Header("引用")]
        public Camera cam;
        public Transform muzzle;
        public GameObject muzzleFlash;
        public PlayerCameraRig rig;
        public WeaponView view;

        [Header("射击")]
        public float rpm = 620f;
        public float damage = 34f;
        public float range = 130f;

        [Header("弹匣")]
        public int magSize = 30;
        public float reloadTime = 1.6f;

        [Header("散布（度）")]
        [Tooltip("静止时基础散布半角")]
        public float baseSpread = 0.10f;
        [Tooltip("每发叠加的散布")]
        public float bloomPerShot = 0.36f;
        public float maxBloom = 3.0f;
        public float bloomRecoverPerSecond = 7.5f;
        [Tooltip("停火多久后开始恢复散布")]
        public float bloomRecoverDelay = 0.07f;
        [Tooltip("满速移动时额外增加的散布")]
        public float moveSpread = 0.55f;
        [Tooltip("腾空时额外增加的散布")]
        public float airborneSpread = 1.5f;

        [Header("后坐力（度）")]
        public float recoilPitch = 1.05f;
        public float recoilPitchRandom = 0.35f;
        public float recoilYaw = 0.40f;

        public int Ammo { get; private set; }
        public int MagSize => magSize;
        public bool IsReloading { get; private set; }
        public float ReloadProgress => IsReloading ? Mathf.Clamp01(1f - (_reloadEndTime - Time.time) / reloadTime) : 0f;

        /// <summary>当前散布半角（度），十字准星开合与弹道都用它</summary>
        public float CurrentSpreadDeg
        {
            get
            {
                float s = baseSpread + _bloom;
                if (_controller != null)
                {
                    float speedFactor = Mathf.Clamp01(_controller.PlanarVelocity.magnitude / _controller.walkSpeed);
                    s += speedFactor * moveSpread;
                    if (!_controller.IsGrounded) s += airborneSpread;
                }
                return s;
            }
        }

        FirstPersonController _controller;
        float _nextFireTime;
        float _lastShotTime = -99f;
        float _bloom;
        float _reloadEndTime;
        float _flashUntil = -1f;

        public void Init(FirstPersonController playerController)
        {
            _controller = playerController;
            Ammo = magSize;
        }

        /// <summary>重新部署：弹匣补满、取消装填、清空连射扩散与枪口火光</summary>
        public void ResetWeapon()
        {
            Ammo = magSize;
            IsReloading = false;
            _bloom = 0f;
            _nextFireTime = 0f;
            _lastShotTime = -99f;
            _flashUntil = -1f;
            if (view != null) view.SetReloading(false);
            if (muzzleFlash != null) muzzleFlash.SetActive(false);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // 枪口闪光开关
            if (muzzleFlash != null)
            {
                bool on = Time.time < _flashUntil;
                if (muzzleFlash.activeSelf != on) muzzleFlash.SetActive(on);
            }

            // 装填收尾
            if (IsReloading && Time.time >= _reloadEndTime)
            {
                IsReloading = false;
                Ammo = magSize;
                if (view != null) view.SetReloading(false);
            }

            // 散布恢复
            if (Time.time - _lastShotTime >= bloomRecoverDelay)
                _bloom = Mathf.Max(0f, _bloom - bloomRecoverPerSecond * dt);

            // 装填输入
            if (FpsInput.ReloadPressed && !IsReloading && Ammo < magSize) StartReload();

            // 开火（全自动）
            bool wantFire = FpsInput.FireHeld || FpsInput.FirePressed;
            if (wantFire && !IsReloading && Time.time >= _nextFireTime)
            {
                if (Ammo > 0) Fire();
                else StartReload();
            }
        }

        void StartReload()
        {
            if (IsReloading) return;
            IsReloading = true;
            _reloadEndTime = Time.time + reloadTime;
            if (view != null) view.SetReloading(true);
            SandboxSfx.PlayReload();
        }

        void Fire()
        {
            Ammo--;
            _nextFireTime = Time.time + 60f / rpm;
            _lastShotTime = Time.time;

            // 散布：基础 + 连射扩散 + 移动/腾空；开火后叠加扩散
            float spreadDeg = CurrentSpreadDeg;
            _bloom = Mathf.Min(maxBloom, _bloom + bloomPerShot);

            Transform ct = cam.transform;
            float spreadTan = Mathf.Tan(spreadDeg * Mathf.Deg2Rad);
            Vector2 r = Random.insideUnitCircle * spreadTan;
            Vector3 dir = (ct.forward + ct.right * r.x + ct.up * r.y).normalized;
            Vector3 origin = ct.position;
            Vector3 endPoint = origin + dir * range;

            RaycastHit hit;
            // 忽略第 2 层（Ignore Raycast）：玩家自身在 2 层，避免自射线打到自己
            if (Physics.Raycast(origin, dir, out hit, range, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;
                var guard = hit.collider.GetComponentInParent<EnemyGuard>();
                if (guard != null && guard.Alive)
                {
                    bool kill = guard.TakeHit(damage, hit.point, hit.normal, dir);
                    var stats = SandboxStats.Instance;
                    if (stats != null) stats.RegisterHit(kill);
                    SandboxFx.Impact(hit.point, hit.normal, guard.AccentColor, kill ? 8 : 5);
                    if (kill) SandboxSfx.PlayKill();
                    else SandboxSfx.PlayHit();
                }
                else
                {
                    SandboxFx.Impact(hit.point, hit.normal, new Color(0.65f, 0.9f, 1f, 1f), 5);
                }
            }

            if (muzzle != null) SandboxFx.Tracer(muzzle.position, endPoint);

            // 后坐力与镜头反馈
            if (rig != null)
            {
                rig.AddRecoil(recoilPitch + Random.Range(-recoilPitchRandom, recoilPitchRandom), Random.Range(-recoilYaw, recoilYaw));
                rig.AddFovKick(0.9f);
            }
            if (view != null) view.Kick(Random.Range(0.9f, 1.15f));
            if (muzzleFlash != null)
            {
                _flashUntil = Time.time + 0.045f;
                muzzleFlash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                float s = Random.Range(0.8f, 1.35f);
                muzzleFlash.transform.localScale = new Vector3(s, s, s);
            }

            var st = SandboxStats.Instance;
            if (st != null) st.RegisterShot();
            SandboxSfx.PlayShot();
        }
    }
}
