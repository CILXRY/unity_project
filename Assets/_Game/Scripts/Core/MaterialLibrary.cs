using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 运行时程序化材质库（URP Lit）。静态缓存；Play 退出后对象销毁，属性 getter 会自动重建。
    /// 配色：冷色深蓝灰场景 + 青色/橙色自发光点缀 + 高饱和彩色靶子。
    /// </summary>
    public static class MaterialLibrary
    {
        static Material s_Floor, s_FloorAlt, s_Wall, s_Cover, s_Cyan, s_Orange;
        static Material s_DummyBody, s_GunBody, s_GunMetal, s_GunAccent, s_MuzzleFlash;

        public static Material Floor => Ensure(ref s_Floor, "#242E3C", 0.38f, 0f, 0f);
        public static Material FloorAlt => Ensure(ref s_FloorAlt, "#1B2431", 0.30f, 0f, 0f);
        public static Material Wall => Ensure(ref s_Wall, "#2B3544", 0.22f, 0f, 0f);
        public static Material Cover => Ensure(ref s_Cover, "#36414F", 0.32f, 0.05f, 0f);
        public static Material AccentCyan => Ensure(ref s_Cyan, "#0B2730", 0.4f, 0f, 1f, new Color(0.30f, 1.85f, 2.65f));
        public static Material AccentOrange => Ensure(ref s_Orange, "#3B1E10", 0.4f, 0f, 1f, new Color(2.70f, 0.95f, 0.32f));

        public static Material DummyBody => Ensure(ref s_DummyBody, "#303C4E", 0.30f, 0.05f, 0f);
        public static Material GunBody => Ensure(ref s_GunBody, "#1F252E", 0.45f, 0.35f, 0f);
        public static Material GunMetal => Ensure(ref s_GunMetal, "#8B96A6", 0.58f, 0.65f, 0f);
        public static Material GunAccent => Ensure(ref s_GunAccent, "#0B2730", 0.5f, 0f, 1f, new Color(0.30f, 1.85f, 2.65f));
        public static Material MuzzleFlash => Ensure(ref s_MuzzleFlash, "#FFE2B0", 0.2f, 0f, 1f, new Color(6.5f, 3.6f, 1.4f));

        /// <summary>靶子强调色（sRGB 十六进制，按顺序循环使用）</summary>
        public static readonly string[] AccentHex = { "#FF6B4A", "#3BD4FF", "#FFB347", "#B4F05A", "#FF5CA8", "#9C8CFF" };

        static Material Ensure(ref Material m, string hex, float smoothness, float metallic, float emissionScale, Color? emissionOverride = null)
        {
            if (m == null)
            {
                Color emission = Color.black;
                if (emissionOverride.HasValue) emission = emissionOverride.Value;
                else if (emissionScale > 0f) emission = MathX.Emission(MathX.Hex(hex), emissionScale);
                m = Lit(MathX.Hex(hex), smoothness, metallic, emission);
            }
            return m;
        }

        /// <summary>创建 URP Lit 材质（颜色均为线性空间）</summary>
        public static Material Lit(Color baseColor, float smoothness, float metallic, Color emission)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader)
            {
                name = "RuntimeLit"
            };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
            else m.SetColor("_Color", baseColor);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            // 让材质常驻 _EMISSION 关键字，靶子受击闪白用 MaterialPropertyBlock 覆盖 _EmissionColor 才会生效
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            return m;
        }
    }
}
