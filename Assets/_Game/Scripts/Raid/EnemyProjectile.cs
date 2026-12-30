using UnityEngine;
using UnityEngine.Rendering;

namespace FeelSandbox
{
    /// <summary>守卫发射的可见能量弹：直线飞行，可被走位躲开；命中玩家或场景后消失</summary>
    public class EnemyProjectile : MonoBehaviour
    {
        const float HitRadius = 0.13f;
        const float MaxLife = 5f;
        static readonly Color ImpactColor = new Color(1f, 0.62f, 0.32f, 1f);

        Vector3 _velocity;
        float _damage;
        float _life;

        public static void Spawn(Vector3 pos, Vector3 velocity, float damage, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "EnemyBolt";
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = MaterialLibrary.MuzzleFlash; // 复用暖色 HDR 自发光：明亮火球，容易被看见
            r.shadowCastingMode = ShadowCastingMode.Off;
            go.transform.localScale = Vector3.one * 0.17f;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var p = go.AddComponent<EnemyProjectile>();
            p._velocity = velocity;
            p._damage = damage;
            p._life = MaxLife;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _life -= dt;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 pos = transform.position;
            float dist = _velocity.magnitude * dt;
            Vector3 dir = _velocity.normalized;

            // 只与世界(层 0)和玩家(层 2)碰撞：守卫在层 6，不会打到自己或队友
            if (Physics.SphereCast(pos, HitRadius, dir, out RaycastHit hit, dist, (1 << 0) | (1 << 2), QueryTriggerInteraction.Ignore))
            {
                var health = hit.collider.GetComponentInParent<PlayerHealth>();
                if (health != null) health.TakeDamage(_damage);
                SandboxFx.Impact(hit.point, hit.normal, ImpactColor, 5);
                Destroy(gameObject);
                return;
            }

            pos += _velocity * dt;
            transform.position = pos;

            if (pos.y < -1f || Mathf.Abs(pos.x) > 30f || Mathf.Abs(pos.z) > 30f) Destroy(gameObject);
        }
    }
}
