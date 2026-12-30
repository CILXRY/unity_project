using UnityEngine;
using UnityEngine.Rendering;

namespace FeelSandbox
{
    /// <summary>地面掉落物：悬浮旋转的发光方块，玩家靠近且背包有空位时自动拾取</summary>
    public class LootPickup : MonoBehaviour
    {
        const float PickupDistance = 1.5f;

        LootItem _item;
        Vector3 _basePos;
        float _phase;

        public static LootPickup Spawn(Vector3 pos, LootItem item, Transform parent)
        {
            var go = new GameObject("Pickup_" + item.Name);
            if (parent != null) go.transform.SetParent(parent, false);

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = cube.GetComponent<Collider>();
            if (col != null) Destroy(col);
            cube.name = "Orb";
            cube.transform.SetParent(go.transform, false);
            cube.transform.localPosition = Vector3.zero;
            cube.transform.localScale = new Vector3(0.26f, 0.26f, 0.26f);
            cube.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            var r = cube.GetComponent<Renderer>();
            r.sharedMaterial = MaterialLibrary.Lit(item.Color, 0.5f, 0f, MathX.Emission(item.Color, 2.4f));
            r.shadowCastingMode = ShadowCastingMode.Off;

            var p = go.AddComponent<LootPickup>();
            p._item = item;
            p._basePos = pos;
            p._phase = Random.value * 6.28f;
            go.transform.position = pos;
            return p;
        }

        void Update()
        {
            var d = RaidDirector.Instance;
            if (d == null || !d.IsRaiding || d.PlayerTransform == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _phase += dt;
            transform.position = _basePos + Vector3.up * (Mathf.Sin(_phase * 3f) * 0.08f);
            transform.Rotate(0f, 110f * dt, 0f, Space.World);

            Vector3 to = d.PlayerTransform.position + Vector3.up * 1f - transform.position;
            if (to.sqrMagnitude > PickupDistance * PickupDistance) return;

            if (d.Inventory != null && d.Inventory.Add(_item))
            {
                SandboxFx.Impact(transform.position, Vector3.up, _item.Color, 4);
                Destroy(gameObject);
            }
        }
    }
}
