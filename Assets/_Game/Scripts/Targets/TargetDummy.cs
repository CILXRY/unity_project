using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 白盒靶子：血量、受击闪白与压缩、死亡爆散、延迟重生、可选左右巡逻。
    /// 由 PlaygroundBuilder 创建根节点、CapsuleCollider 后调用 Setup() 生成外观。
    /// </summary>
    public class TargetDummy : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float respawnDelay = 2.6f;

        public bool Alive { get; private set; }
        /// <summary>靶子强调色（线性空间），用于命中火花与击杀爆散配色</summary>
        public Color AccentColor { get; private set; }

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        float _health;
        Vector3 _basePos;
        float _moveAmp, _moveFreq, _movePhase;
        float _flash;      // >0 受击闪白
        float _squash;     // 受击压缩，1 → 0
        float _spawnT;     // 出生弹出计时
        float _respawnAt = -1f;
        bool _emissionApplied;

        Transform _visual;
        Renderer[] _renderers;
        Collider _collider;
        MaterialPropertyBlock _mpb;

        public void Setup(Vector3 basePos, float moveAmp, float moveFreqHz, float movePhase, Color accentLinear, int styleSeed)
        {
            _basePos = basePos;
            _moveAmp = moveAmp;
            _moveFreq = moveFreqHz;
            _movePhase = movePhase;
            AccentColor = accentLinear;
            _health = maxHealth;
            Alive = true;
            _spawnT = 0f;
            transform.position = basePos;

            _collider = GetComponent<Collider>();
            _mpb = new MaterialPropertyBlock();

            // 外观：胶囊身体 + 球形头 + 自发光面罩与胸口核心（全部无碰撞体的基础几何体）
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);

            var headMat = MaterialLibrary.Lit(accentLinear, 0.35f, 0.05f, MathX.Emission(accentLinear, 0.32f));
            var glowMat = MaterialLibrary.Lit(MathX.Emission(accentLinear, 0.22f), 0.4f, 0f, MathX.Emission(accentLinear, 2.8f));

            MakePrimitive(PrimitiveType.Capsule, "Body", MaterialLibrary.DummyBody, new Vector3(0f, 0.93f, 0f), new Vector3(0.86f, 0.93f, 0.86f), Quaternion.identity);
            MakePrimitive(PrimitiveType.Sphere, "Head", headMat, new Vector3(0f, 1.87f, 0f), new Vector3(0.46f, 0.46f, 0.46f), Quaternion.identity);
            MakePrimitive(PrimitiveType.Cube, "Visor", glowMat, new Vector3(0f, 1.89f, 0.185f), new Vector3(0.30f, 0.065f, 0.08f), Quaternion.identity);
            MakePrimitive(PrimitiveType.Cube, "Core", glowMat, new Vector3(0f, 1.18f, 0.41f), new Vector3(0.13f, 0.13f, 0.05f), Quaternion.identity);

            _renderers = _visual.GetComponentsInChildren<Renderer>(true);
        }

        Transform MakePrimitive(PrimitiveType type, string name, Material mat, Vector3 localPos, Vector3 localScale, Quaternion localRot)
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
            go.transform.localRotation = localRot;
            return go.transform;
        }

        /// <summary>受到一次伤害，返回是否被击杀</summary>
        public bool TakeHit(float dmg, Vector3 point, Vector3 normal, Vector3 dir)
        {
            if (!Alive) return false;
            _health -= dmg;
            _flash = 0.09f;
            _squash = 1f;
            if (_health <= 0f)
            {
                Die();
                return true;
            }
            return false;
        }

        void Die()
        {
            Alive = false;
            _respawnAt = Time.time + respawnDelay;
            if (_collider != null) _collider.enabled = false;
            ApplyEmission(null);
            SandboxFx.Burst(transform.position + Vector3.up * 1.2f, AccentColor, 14);
        }

        void Respawn()
        {
            Alive = true;
            _health = maxHealth;
            _spawnT = 0f;
            _flash = 0f;
            _squash = 0f;
            _respawnAt = -1f;
            if (_collider != null) _collider.enabled = true;
            transform.position = _basePos;
            ApplyEmission(null);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (Alive)
            {
                // 左右巡逻
                if (_moveAmp > 0f)
                {
                    float x = Mathf.Sin(Time.time * _moveFreq * Mathf.PI * 2f + _movePhase) * _moveAmp;
                    transform.position = _basePos + Vector3.right * x;
                }

                _spawnT += dt;
                float pop = EaseOutBack(Mathf.Clamp01(_spawnT / 0.28f));

                // 受击闪白（自发光覆盖，用 MPB 不污染共享材质）
                _flash = Mathf.Max(0f, _flash - dt);
                if (_flash > 0f)
                {
                    float k = Mathf.Clamp01(_flash / 0.09f);
                    float e = 1.2f + 2.2f * k;
                    ApplyEmission(new Color(e, e, e, 1f));
                }
                else if (_emissionApplied)
                {
                    ApplyEmission(null);
                }

                // 受击压缩回弹
                _squash = Mathf.Max(0f, _squash - dt * 5.5f);
                float sq = _squash * _squash;
                _visual.localScale = new Vector3(pop * (1f + 0.14f * sq), pop * (1f - 0.10f * sq), pop * (1f + 0.14f * sq));
            }
            else
            {
                // 死亡：快速缩小消失 → 计时重生
                _visual.localScale = Vector3.MoveTowards(_visual.localScale, Vector3.zero, dt * 9f);
                if (_respawnAt > 0f && Time.time >= _respawnAt) Respawn();
            }
        }

        void ApplyEmission(Color? color)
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
