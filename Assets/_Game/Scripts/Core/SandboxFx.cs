using UnityEngine;
using UnityEngine.Rendering;

namespace FeelSandbox
{
    /// <summary>
    /// 轻量特效工厂：弹道拖尾、命中火花、击杀爆散。
    /// 全部用 LineRenderer + "Sprites/Default" 自发光材质，不依赖粒子系统资源和贴图。
    /// </summary>
    public static class SandboxFx
    {
        static Material s_LineMat;

        static Material LineMat
        {
            get
            {
                if (s_LineMat == null)
                {
                    var shader = Shader.Find("Sprites/Default");
                    if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
                    s_LineMat = new Material(shader) { name = "RuntimeFxLine" };
                }
                return s_LineMat;
            }
        }

        static LineRenderer NewLine(string name, Color start, Color end, float width, float endWidth)
        {
            var go = new GameObject(name);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = LineMat;
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = width;
            lr.endWidth = endWidth;
            lr.startColor = start;
            lr.endColor = end;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        /// <summary>枪口到命中点的发光弹道</summary>
        public static void Tracer(Vector3 from, Vector3 to)
        {
            var lr = NewLine("FxTracer",
                new Color(1f, 0.93f, 0.68f, 0.95f),
                new Color(1f, 0.82f, 0.5f, 0.35f),
                0.05f, 0.02f);
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.gameObject.AddComponent<FxLine>().Init(lr, 0.06f);
        }

        /// <summary>命中火花：沿法线方向喷溅的数道短线</summary>
        public static void Impact(Vector3 point, Vector3 normal, Color accent, int count = 5)
        {
            Color hot = new Color(1f, 0.95f, 0.8f, 1f);
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = (normal + Random.insideUnitSphere * 0.85f).normalized;
                float speed = Random.Range(2.8f, 7.5f);
                float life = Random.Range(0.14f, 0.30f);
                Color c = Color.Lerp(hot, accent, Random.Range(0.15f, 0.7f));
                var lr = NewLine("FxSpark", MathX.WithAlpha(c, 0.95f), MathX.WithAlpha(c, 0.3f), 0.03f, 0.012f);
                var spark = lr.gameObject.AddComponent<FxSpark>();
                spark.Init(lr, point + normal * 0.03f, dir * speed, life, Random.Range(0.07f, 0.16f), c, 0.034f, 16f);
            }
        }

        /// <summary>击杀爆散：向四周飞溅的较亮火花</summary>
        public static void Burst(Vector3 center, Color accent, int count = 14)
        {
            Color hot = new Color(1f, 0.92f, 0.75f, 1f);
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                float speed = Random.Range(2.5f, 7f);
                float life = Random.Range(0.26f, 0.5f);
                Color c = Color.Lerp(hot, accent, Random.Range(0.3f, 0.85f));
                var lr = NewLine("FxBurst", MathX.WithAlpha(c, 0.95f), MathX.WithAlpha(c, 0.25f), 0.045f, 0.02f);
                var spark = lr.gameObject.AddComponent<FxSpark>();
                spark.Init(lr, center + dir * 0.15f, dir * speed, life, Random.Range(0.12f, 0.24f), c, 0.05f, 9f);
            }
        }
    }
}
