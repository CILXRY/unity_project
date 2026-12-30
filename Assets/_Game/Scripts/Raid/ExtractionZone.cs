using UnityEngine;
using UnityEngine.Rendering;

namespace FeelSandbox
{
    /// <summary>撤离点：圆形区域判定 + 视觉（发光地台 + 四角灯柱 + 高空光柱 + 青色点光）</summary>
    public class ExtractionZone : MonoBehaviour
    {
        public float radius = 2.6f;

        public bool Contains(Vector3 worldPos)
        {
            float dx = worldPos.x - transform.position.x;
            float dz = worldPos.z - transform.position.z;
            return dx * dx + dz * dz <= radius * radius;
        }

        public void BuildVisual()
        {
            var cyan = MaterialLibrary.AccentCyan;
            var orange = MaterialLibrary.AccentOrange;
            var cover = MaterialLibrary.Cover;
            var floorAlt = MaterialLibrary.FloorAlt;

            // 外圈发光地台 + 内圈深色，视觉上形成光环
            Decor(PrimitiveType.Cylinder, "PadOuter", cyan, new Vector3(0f, 0.02f, 0f), new Vector3(radius * 2f, 0.02f, radius * 2f));
            Decor(PrimitiveType.Cylinder, "PadInner", floorAlt, new Vector3(0f, 0.035f, 0f), new Vector3(radius * 1.72f, 0.02f, radius * 1.72f));

            // 四角灯柱
            float c = radius * 0.74f;
            Vector3[] corners =
            {
                new Vector3(c, 0f, c), new Vector3(-c, 0f, c),
                new Vector3(c, 0f, -c), new Vector3(-c, 0f, -c),
            };
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 p = corners[i];
                Decor(PrimitiveType.Cube, "Post_" + i, cover, p + Vector3.up * 0.6f, new Vector3(0.18f, 1.2f, 0.18f));
                Decor(PrimitiveType.Cube, "PostLight_" + i, orange, p + Vector3.up * 1.28f, new Vector3(0.26f, 0.12f, 0.26f));
            }

            // 高空光柱（远距离可见的撤离标识）
            Decor(PrimitiveType.Cube, "Beacon", cyan, new Vector3(-c, 2.9f, -c), new Vector3(0.16f, 5.4f, 0.16f));

            // 地面青色点光
            var lightGo = new GameObject("ZoneLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.range = 11f;
            pl.intensity = 3.2f;
            pl.color = new Color(0.35f, 0.85f, 1f);
            pl.shadows = LightShadows.None;
        }

        void Decor(PrimitiveType type, string name, Material mat, Vector3 localPos, Vector3 localScale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
        }
    }
}
