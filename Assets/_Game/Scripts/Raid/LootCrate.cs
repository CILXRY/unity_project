using System.Collections.Generic;
using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 补给箱：数据 + 外观（数据化的开箱进度由 RaidDirector 统一驱动）。
    /// 按住进度满后 Open()，盖子向后翻开；重置时重新随机内容。
    /// </summary>
    public class LootCrate : MonoBehaviour
    {
        [Tooltip("玩家可交互的水平距离")]
        public float interactRange = 2.4f;
        [Tooltip("按住 F 需要的时间（秒）")]
        public float searchTime = 1.1f;

        public bool Opened { get; private set; }
        public List<LootItem> Items { get; } = new List<LootItem>();
        [HideInInspector] public float InteractProgress;

        Transform _lid;
        Vector3 _lidBasePos;
        Quaternion _lidBaseRot;
        float _openT = -1f; // -1 未开盖；0..1 开盖动画进度

        public void Setup(LootItem[] items, int variant)
        {
            Items.Clear();
            Items.AddRange(items);
            Opened = false;
            InteractProgress = 0f;
            _openT = -1f;

            // 根节点碰撞体（子节点只做外观）
            if (GetComponent<Collider>() == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.33f, 0f);
                box.size = new Vector3(0.86f, 0.66f, 0.66f);
            }

            var bodyMat = MaterialLibrary.Cover;
            var lidMat = variant % 2 == 0 ? MaterialLibrary.AccentOrange : MaterialLibrary.AccentCyan;

            Prim(PrimitiveType.Cube, "Base", bodyMat, new Vector3(0f, 0.26f, 0f), new Vector3(0.78f, 0.52f, 0.58f), transform);
            Prim(PrimitiveType.Cube, "Lock", MaterialLibrary.GunMetal, new Vector3(0f, 0.40f, 0.30f), new Vector3(0.16f, 0.14f, 0.04f), transform);
            Prim(PrimitiveType.Cube, "Trim", MaterialLibrary.GunMetal, new Vector3(0f, 0.045f, 0f), new Vector3(0.86f, 0.09f, 0.66f), transform);

            _lid = new GameObject("Lid").transform;
            _lid.SetParent(transform, false);
            _lidBasePos = new Vector3(0f, 0.58f, 0f);
            _lidBaseRot = Quaternion.identity;
            _lid.localPosition = _lidBasePos;
            _lid.localRotation = _lidBaseRot;
            Prim(PrimitiveType.Cube, "LidTop", lidMat, Vector3.zero, new Vector3(0.84f, 0.12f, 0.64f), _lid);
            Prim(PrimitiveType.Cube, "LidHandle", MaterialLibrary.GunMetal, new Vector3(0f, 0.08f, 0f), new Vector3(0.32f, 0.05f, 0.09f), _lid);
        }

        Transform Prim(PrimitiveType type, string name, Material mat, Vector3 pos, Vector3 scale, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            return go.transform;
        }

        public void Open()
        {
            if (Opened) return;
            Opened = true;
            _openT = 0f;
        }

        /// <summary>重新部署：合盖并重新随机箱内物品</summary>
        public void ResetCrate()
        {
            Opened = false;
            InteractProgress = 0f;
            _openT = -1f;
            if (_lid != null)
            {
                _lid.localPosition = _lidBasePos;
                _lid.localRotation = _lidBaseRot;
            }
            int count = Items.Count;
            Items.Clear();
            for (int i = 0; i < count; i++) Items.Add(LootTable.RollCrate());
        }

        void Update()
        {
            if (_openT < 0f || _lid == null) return;
            if (_openT >= 1f) return;
            _openT = Mathf.MoveTowards(_openT, 1f, Time.deltaTime * 4.5f);
            float e = 1f - Mathf.Pow(1f - _openT, 3f); // ease-out cubic
            _lid.localRotation = Quaternion.Euler(-78f * e, 0f, 0f);
            _lid.localPosition = _lidBasePos + new Vector3(0f, 0.06f * e, -0.30f * e);
        }
    }
}
