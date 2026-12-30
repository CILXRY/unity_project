using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 巡逻守卫：静止/横向巡逻 → 发现玩家（距离 + 视线）后警觉 → 保持距离走位并发射可躲避的能量弹。
    /// 受击闪白压缩、可被击杀并掉落物资；无重生，重新部署时由 RaidDirector 重置。
    /// </summary>
    public class EnemyGuard : MonoBehaviour
    {
        [Header("战斗")]
        public float maxHealth = 100f;
        public float sightRange = 26f;
        public float loseSightTime = 3.0f;
        public float fireIntervalMin = 1.6f;
        public float fireIntervalMax = 2.2f;
        public float projectileSpeed = 16f;
        public float projectileDamage = 12f;

        [Header("走位")]
        public float moveSpeed = 3.2f;
        public float preferredMin = 9f;
        public float preferredMax = 17f;

        public bool Alive { get; private set; }
        /// <summary>强调色（线性空间），用于命中火花与击杀爆散配色</summary>
        public Color AccentColor { get; private set; }

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Vector3 _basePos;
        float _patrolAmp, _patrolFreq, _patrolPhase;
        bool _mobile;
        float _health;
        float _flash, _squash, _spawnT, _visorFlash;
        bool _emissionApplied;
        float _alertUntil = -1f;
        float _nextFireTime;
        float _strafeDir = 1f;
        float _strafeTimer;

        Transform _visual;
        Renderer[] _renderers;
        Renderer _visor;
        Collider _collider;
        MaterialPropertyBlock _mpb;
        Transform _projectileRoot;

        public void Setup(Vector3 basePos, float patrolAmp, float patrolFreqHz, float patrolPhase, Color accentLinear, Transform projectileRoot, int styleSeed)
        {
            gameObject.layer = 6; // Guard 层：玩家子弹射线(~(1<<2))可命中；守卫视线/能量弹掩码不含此层
            _basePos = basePos;
            _patrolAmp = patrolAmp;
            _patrolFreq = patrolFreqHz;
            _patrolPhase = patrolPhase;
            _mobile = basePos.y <= 0.05f; // 高台上的守卫不移动，只转身开火
            _projectileRoot = projectileRoot;
            AccentColor = accentLinear;
            _health = maxHealth;
            Alive = true;
            _spawnT = 0f;
            transform.position = basePos;

            _collider = GetComponent<Collider>();
            _mpb = new MaterialPropertyBlock();
            BuildVisual(accentLinear);
        }

        void BuildVisual(Color accentLinear)
        {
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);

            var headMat = MaterialLibrary.Lit(accentLinear, 0.35f, 0.05f, MathX.Emission(accentLinear, 0.32f));
            var glowMat = MaterialLibrary.Lit(MathX.Emission(accentLinear, 0.22f), 0.4f, 0f, MathX.Emission(accentLinear, 2.8f));

            MakePrimitive(PrimitiveType.Capsule, "Body", MaterialLibrary.DummyBody, new Vector3(0f, 0.93f, 0f), new Vector3(0.86f, 0.93f, 0.86f));
            MakePrimitive(PrimitiveType.Sphere, "Head", headMat, new Vector3(0f, 1.87f, 0f), new Vector3(0.46f, 0.46f, 0.46f));
            var visor = MakePrimitive(PrimitiveType.Cube, "Visor", glowMat, new Vector3(0f, 1.89f, 0.185f), new Vector3(0.30f, 0.065f, 0.08f));
            MakePrimitive(PrimitiveType.Cube, "Core", glowMat, new Vector3(0f, 1.18f, 0.41f), new Vector3(0.13f, 0.13f, 0.05f));
            MakePrimitive(PrimitiveType.Cube, "Emblem", glowMat, new Vector3(0f, 1.55f, -0.40f), new Vector3(0.18f, 0.10f, 0.04f));

            _visor = visor;
            _renderers = _visual.GetComponentsInChildren<Renderer>(true);
        }

        Renderer MakePrimitive(PrimitiveType type, string name, Material mat, Vector3 localPos, Vector3 localScale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            go.transform.SetParent(_visual, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            return r;
        }

        /// <summary>受到一次伤害，返回是否被击杀</summary>
        public bool TakeHit(float dmg, Vector3 point, Vector3 normal, Vector3 dir)
        {
            if (!Alive) return false;
            _health -= dmg;
            _flash = 0.09f;
            _squash = 1f;
            _alertUntil = Mathf.Max(_alertUntil, Time.time + loseSightTime); // 被打必警觉
            if (_health <= 0f)
            {
                Die();
                return true;
            }
            return false;
        }

        /// <summary>重新部署时恢复满血站桩状态</summary>
        public void ResetGuard()
        {
            Alive = true;
            _health = maxHealth;
            _alertUntil = -1f;
            _nextFireTime = 0f;
            _flash = 0f;
            _squash = 0f;
            _visorFlash = 0f;
            _spawnT = 0f;
            _strafeTimer = 0f;
            transform.position = _basePos;
            transform.rotation = Quaternion.identity;
            if (_collider != null) _collider.enabled = true;
            ApplyAllEmission(null);
            if (_visor != null) _visor.SetPropertyBlock(null);
        }

        void Die()
        {
            Alive = false;
            if (_collider != null) _collider.enabled = false;
            ApplyAllEmission(null);
            SandboxFx.Burst(transform.position + Vector3.up * 1.2f, AccentColor, 14);
            var director = RaidDirector.Instance;
            if (director != null) director.NotifyGuardKilled(this);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (!Alive)
            {
                if (_visual != null) _visual.localScale = Vector3.MoveTowards(_visual.localScale, Vector3.zero, dt * 9f);
                UpdateEmission(dt);
                return;
            }

            var director = RaidDirector.Instance;
            bool raidActive = director != null && director.IsRaiding && director.PlayerTransform != null
                              && director.Health != null && !director.Health.IsDead;

            bool sees = false;
            if (raidActive)
            {
                Vector3 playerPos = director.PlayerTransform.position;
                float dist = Vector3.Distance(transform.position, playerPos);
                if (dist <= sightRange)
                {
                    Vector3 eye = transform.position + Vector3.up * 1.55f;
                    Vector3 target = playerPos + Vector3.up * 0.95f;
                    // 只看世界遮挡（层 0）：守卫在层 6，不会互相挡视线
                    sees = !Physics.Linecast(eye, target, out RaycastHit _, 1 << 0, QueryTriggerInteraction.Ignore);
                }
                if (sees) _alertUntil = Time.time + loseSightTime;
            }

            bool combat = Time.time < _alertUntil;

            if (combat && director != null && director.PlayerTransform != null)
            {
                Transform player = director.PlayerTransform;
                Vector3 to = player.position - transform.position;
                to.y = 0f;
                float dist = to.magnitude;

                // 面向玩家
                if (to.sqrMagnitude > 0.01f)
                {
                    float targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.Euler(0f, Mathf.MoveTowardsAngle(transform.rotation.eulerAngles.y, targetYaw, 260f * dt), 0f);
                }

                // 走位：保持距离 + 侧向横移
                MoveInCombat(dt, to, dist);

                // 开火（需要视线）
                if (sees && raidActive && Time.time >= _nextFireTime)
                {
                    Fire(player);
                    _nextFireTime = Time.time + Random.Range(fireIntervalMin, fireIntervalMax);
                }
            }
            else
            {
                // 巡逻：沿 X 轴正弦往返，缓慢回到自己的路线与朝向
                float x = Mathf.Sin(Time.time * _patrolFreq * Mathf.PI * 2f + _patrolPhase) * _patrolAmp;
                Vector3 patrolPos = _basePos + Vector3.right * x;
                transform.position = Vector3.MoveTowards(transform.position, patrolPos, moveSpeed * 0.7f * dt);
                transform.rotation = Quaternion.Euler(0f, Mathf.MoveTowardsAngle(transform.rotation.eulerAngles.y, 0f, 140f * dt), 0f);
            }

            // 外观：弹出、压缩、闪白
            _spawnT += dt;
            float pop = EaseOutBack(Mathf.Clamp01(_spawnT / 0.28f));
            _squash = Mathf.Max(0f, _squash - dt * 5.5f);
            float sq = _squash * _squash;
            _visual.localScale = new Vector3(pop * (1f + 0.14f * sq), pop * (1f - 0.10f * sq), pop * (1f + 0.14f * sq));
            UpdateEmission(dt);
        }

        void MoveInCombat(float dt, Vector3 to, float dist)
        {
            if (!_mobile) return;
            Vector3 dir = to.sqrMagnitude > 0.001f ? to.normalized : transform.forward;
            Vector3 move = Vector3.zero;
            if (dist > preferredMax) move += dir * moveSpeed;
            else if (dist < preferredMin) move -= dir * (moveSpeed * 0.8f);

            _strafeTimer -= dt;
            if (_strafeTimer <= 0f)
            {
                _strafeTimer = Random.Range(1.4f, 3.0f);
                _strafeDir = Random.value < 0.5f ? -1f : 1f;
            }
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            move += side * (_strafeDir * moveSpeed * 0.55f);
            if (move.sqrMagnitude < 0.0001f) return;

            // 白盒避障：前方约 1 米有障碍就只保留侧移分量（侧移也被挡就原地）
            Vector3 probe = transform.position + Vector3.up * 0.9f;
            if (Physics.Raycast(probe, move.normalized, out RaycastHit _, 1.0f, 1 << 0, QueryTriggerInteraction.Ignore))
            {
                Vector3 strafe = side * (_strafeDir * moveSpeed * 0.55f);
                if (Physics.Raycast(probe, strafe.normalized, out RaycastHit _, 0.9f, 1 << 0, QueryTriggerInteraction.Ignore)) strafe = Vector3.zero;
                move = strafe;
            }

            Vector3 p = transform.position + move * dt;
            p.x = Mathf.Clamp(p.x, -22f, 22f);
            p.z = Mathf.Clamp(p.z, -22f, 22f);
            p.y = _basePos.y;
            transform.position = p;
        }

        void Fire(Transform player)
        {
            Vector3 muzzle = transform.position + Vector3.up * 1.5f + transform.forward * 0.55f;
            Vector3 target = player.position + Vector3.up * 1.0f;
            Vector3 dir = (target - muzzle).normalized;

            // 1.4° 以内随机偏差：不贴脸时可靠走位/跳跃躲开
            float tan = Mathf.Tan(1.4f * Mathf.Deg2Rad);
            Vector2 r = Random.insideUnitCircle * tan;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 up = Vector3.Cross(dir, right);
            dir = (dir + right * r.x + up * r.y).normalized;

            EnemyProjectile.Spawn(muzzle, dir * projectileSpeed, projectileDamage, _projectileRoot);
            _visorFlash = 0.09f;
            SandboxSfx.PlayEnemyShot();
        }

        void UpdateEmission(float dt)
        {
            _flash = Mathf.Max(0f, _flash - dt);
            _visorFlash = Mathf.Max(0f, _visorFlash - dt);

            if (_flash > 0f)
            {
                float k = Mathf.Clamp01(_flash / 0.09f);
                float e = 1.2f + 2.2f * k;
                ApplyAllEmission(new Color(e, e, e, 1f)); // 弹道清不掉的关键字由材质常驻保证
            }
            else if (_emissionApplied)
            {
                ApplyAllEmission(null);
            }

            if (_visor != null)
            {
                if (_visorFlash > 0f)
                {
                    _mpb.SetColor(EmissionId, MathX.Emission(AccentColor, 6f));
                    _visor.SetPropertyBlock(_mpb);
                }
                else
                {
                    _visor.SetPropertyBlock(null);
                }
            }
        }

        void ApplyAllEmission(Color? color)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null) continue;
                if (color.HasValue)
                {
                    _mpb.SetColor(EmissionId, color.Value);
                    r.SetPropertyBlock(_mpb);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }
            _emissionApplied = color.HasValue;
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
