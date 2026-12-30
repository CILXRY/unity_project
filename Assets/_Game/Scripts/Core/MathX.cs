using UnityEngine;

namespace FeelSandbox
{
    /// <summary>手感调参用到的小工具：指数平滑、阻尼弹簧、颜色转换</summary>
    public static class MathX
    {
        /// <summary>帧率无关的指数平滑</summary>
        public static float ExpSmooth(float current, float target, float speed, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * dt));
        }

        public static Vector3 ExpSmooth(Vector3 current, Vector3 target, float speed, float dt)
        {
            return Vector3.Lerp(current, target, 1f - Mathf.Exp(-speed * dt));
        }

        /// <summary>阻尼弹簧：把 value 拉向 target，vel 为速度（会被修改），返回新 value</summary>
        public static float Spring(ref float value, ref float vel, float target, float stiffness, float damping, float dt)
        {
            float accel = -stiffness * (value - target) - damping * vel;
            vel += accel * dt;
            value += vel * dt;
            return value;
        }

        /// <summary>解析十六进制颜色并按 sRGB → 线性转换（与 Inspector 取色效果一致）</summary>
        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c.linear : Color.magenta;
        }

        /// <summary>线性色乘以强度生成 HDR 自发光色（alpha 固定为 1）</summary>
        public static Color Emission(Color linear, float scale)
        {
            return new Color(linear.r * scale, linear.g * scale, linear.b * scale, 1f);
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
