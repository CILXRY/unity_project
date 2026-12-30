using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 全部用 OnGUI 绘制的轻量 HUD：动态散布准星、命中/击杀标记、弹药与装填进度、命中率统计、操作提示。
    /// 以 1080p 高度为虚拟坐标系做等比缩放，不依赖任何 UI 资源。
    /// </summary>
    public class HudController : MonoBehaviour
    {
        public WeaponController weapon;
        public SandboxStats stats;
        public Camera cam;
        public PlayerCameraRig rig;

        const float VirtualHeight = 1080f;

        Texture2D _white;
        GUIStyle _small, _label, _big;
        bool _stylesReady;

        void OnGUI()
        {
            if (_white == null)
            {
                _white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }

            float s = Screen.height / VirtualHeight;
            float vw = Screen.width / s;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));

            EnsureStyles();

            float cx = vw * 0.5f;
            float cy = VirtualHeight * 0.5f;

            DrawCrosshair(cx, cy);
            DrawHitmarker(cx, cy);
            DrawAmmo(vw);
            DrawStats(vw);
            DrawHints(vw);

            GUI.color = Color.white;
            GUI.matrix = old;
        }

        void OnDestroy()
        {
            if (_white != null) Destroy(_white);
        }

        void EnsureStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;
            Font font = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI", "Arial" }, 22);
            _small = new GUIStyle { font = font, fontSize = 19, fontStyle = FontStyle.Normal, alignment = TextAnchor.LowerCenter };
            _label = new GUIStyle { font = font, fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerLeft };
            _big = new GUIStyle { font = font, fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight };
        }

        void DrawCrosshair(float cx, float cy)
        {
            if (weapon == null) return;

            float fov = cam != null ? cam.fieldOfView : 90f;
            float spreadDeg = weapon.CurrentSpreadDeg;
            // 把散布半角换算成虚拟 1080p 坐标系下的像素间距
            float gapPx = Mathf.Tan(spreadDeg * Mathf.Deg2Rad) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * (VirtualHeight * 0.5f);
            gapPx = Mathf.Clamp(gapPx, 3f, 280f) + 3f;

            const float len = 9f;
            const float thick = 2f;
            float dim = weapon.IsReloading ? 0.35f : 0.9f;

            GUI.color = new Color(1f, 1f, 1f, dim);
            GUI.DrawTexture(new Rect(cx - gapPx - len, cy - thick * 0.5f, len, thick), _white);   // 左
            GUI.DrawTexture(new Rect(cx + gapPx, cy - thick * 0.5f, len, thick), _white);          // 右
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy - gapPx - len, thick, len), _white);    // 上
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy + gapPx, thick, len), _white);          // 下
            GUI.color = new Color(1f, 1f, 1f, 0.85f * (weapon.IsReloading ? 0.4f : 1f));
            GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), _white);                        // 中心点
            GUI.color = Color.white;
        }

        void DrawHitmarker(float cx, float cy)
        {
            if (stats == null) return;
            float age = Time.time - stats.LastHitTime;
            if (age < 0f || age > 0.22f) return;

            float t = Mathf.Clamp01(age / 0.22f);
            bool kill = stats.LastKillTime >= stats.LastHitTime;
            float alpha = 1f - t;
            float inner = kill ? 7f : 5f;
            float size = kill ? 17f : 10f;
            float w = kill ? 3f : 2.2f;

            GUI.color = kill ? new Color(1f, 0.55f, 0.28f, alpha) : new Color(1f, 1f, 1f, alpha * 0.95f);
            for (int i = 0; i < 4; i++)
            {
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(45f + 90f * i, new Vector2(cx, cy));
                GUI.DrawTexture(new Rect(cx + inner, cy - w * 0.5f, size, w), _white);
                GUI.matrix = m;
            }
            GUI.color = Color.white;
        }

        void DrawAmmo(float vw)
        {
            if (weapon == null) return;
            float right = vw - 60f;
            float bottom = VirtualHeight - 100f;

            string txt = weapon.IsReloading ? "RELOADING" : (weapon.Ammo + " / " + weapon.MagSize);
            Color col;
            if (weapon.IsReloading) col = new Color(1f, 0.74f, 0.38f, 0.95f);
            else if (weapon.Ammo <= 5) col = new Color(1f, 0.45f, 0.32f, 1f);
            else col = new Color(1f, 1f, 1f, 0.95f);

            _big.alignment = TextAnchor.LowerRight;
            _big.normal.textColor = col;
            GUI.Label(new Rect(right - 460f, bottom - 44f, 460f, 68f), txt, _big);

            if (weapon.IsReloading)
            {
                const float w = 150f;
                float top = bottom + 22f;
                GUI.color = new Color(1f, 1f, 1f, 0.16f);
                GUI.DrawTexture(new Rect(right - w, top, w, 3f), _white);
                GUI.color = new Color(1f, 0.8f, 0.45f, 0.95f);
                GUI.DrawTexture(new Rect(right - w, top, w * weapon.ReloadProgress, 3f), _white);
                GUI.color = Color.white;
            }
        }

        void DrawStats(float vw)
        {
            if (stats == null) return;
            string line = "KILLS  " + stats.Kills + "      ACCURACY  " + Mathf.RoundToInt(stats.Accuracy * 100f) + "%      SHOTS  " + stats.Shots;
            _label.alignment = TextAnchor.LowerLeft;
            _label.normal.textColor = new Color(1f, 1f, 1f, 0.82f);
            GUI.Label(new Rect(56f, VirtualHeight - 100f, 900f, 34f), line, _label);
        }

        void DrawHints(float vw)
        {
            if (!FpsInput.Locked)
            {
                GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.62f);
                GUI.DrawTexture(new Rect(vw * 0.5f - 230f, VirtualHeight * 0.5f - 170f, 460f, 64f), _white);
                GUI.color = Color.white;
                _small.alignment = TextAnchor.MiddleCenter;
                _small.fontSize = 24;
                _small.normal.textColor = new Color(1f, 0.86f, 0.55f, 0.98f);
                GUI.Label(new Rect(vw * 0.5f - 230f, VirtualHeight * 0.5f - 170f, 460f, 64f), "CLICK TO LOCK CURSOR", _small);
                _small.fontSize = 19;
            }

            _small.alignment = TextAnchor.LowerCenter;
            _small.normal.textColor = new Color(1f, 1f, 1f, 0.5f);
            GUI.Label(new Rect(0f, VirtualHeight - 48f, vw, 28f),
                "WASD MOVE    SHIFT SPRINT    SPACE JUMP    LMB FIRE    R RELOAD    ESC CURSOR", _small);
        }
    }
}
