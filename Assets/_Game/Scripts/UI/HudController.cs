using System.Collections.Generic;
using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 全部用 OnGUI 绘制的轻量 HUD（以 1080p 高度为虚拟坐标系等比缩放）：
    /// 动态散布准星、命中标记、倒计时、携带价值与背包格位、血量与受击红屏、交互进度、拾取提示、结算面板。
    /// </summary>
    public class HudController : MonoBehaviour
    {
        public WeaponController weapon;
        public SandboxStats stats;
        public Camera cam;
        public PlayerCameraRig rig;
        public RaidDirector director;
        public PlayerHealth health;
        public RaidInventory inventory;

        const float VH = 1080f;
        const float ToastLife = 3.4f;

        struct ToastEntry
        {
            public string Text;
            public Color Color;
            public float Time;
        }

        Texture2D _white;
        GUIStyle _small, _sub, _label, _big, _title, _prompt, _value;
        bool _stylesReady;
        readonly List<ToastEntry> _toasts = new List<ToastEntry>();

        /// <summary>右上角浮动提示（拾取物资、背包已满等），新消息在上</summary>
        public void Toast(string text, Color color)
        {
            _toasts.Add(new ToastEntry { Text = text, Color = color, Time = Time.time });
            if (_toasts.Count > 12) _toasts.RemoveAt(0);
        }

        public void ClearToasts()
        {
            _toasts.Clear();
        }

        void OnGUI()
        {
            if (_white == null)
            {
                _white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }

            float s = Screen.height / VH;
            float vw = Screen.width / s;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));

            EnsureStyles();

            float cx = vw * 0.5f;
            float cy = VH * 0.5f;

            DrawVignette(vw);
            DrawCrosshair(cx, cy);
            DrawHitmarker(cx, cy);
            DrawAmmo(vw);
            DrawTimer(cx);
            DrawLootPanel();
            DrawHealth();
            DrawPrompt(cx);
            DrawToasts(vw);
            DrawHints(vw);
            if (director != null && !director.IsRaiding) DrawEndOverlay(vw);
            else if (director != null && !FpsInput.Locked) DrawClickToResume(vw, cy);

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
            Font font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI", "Arial" }, 22);
            _small = new GUIStyle { font = font, fontSize = 19, fontStyle = FontStyle.Normal, alignment = TextAnchor.LowerCenter };
            _sub = new GUIStyle { font = font, fontSize = 22, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter };
            _label = new GUIStyle { font = font, fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            _value = new GUIStyle { font = font, fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            _big = new GUIStyle { font = font, fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight };
            _title = new GUIStyle { font = font, fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _prompt = new GUIStyle { font = font, fontSize = 25, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        // ============================================================
        // 准星 / 命中标记 / 弹药
        // ============================================================
        void DrawCrosshair(float cx, float cy)
        {
            if (weapon == null) return;

            float fov = cam != null ? cam.fieldOfView : 90f;
            float spreadDeg = weapon.CurrentSpreadDeg;
            float gapPx = Mathf.Tan(spreadDeg * Mathf.Deg2Rad) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * (VH * 0.5f);
            gapPx = Mathf.Clamp(gapPx, 3f, 280f) + 3f;

            const float len = 9f;
            const float thick = 2f;
            float dim = weapon.IsReloading ? 0.35f : 0.9f;

            GUI.color = new Color(1f, 1f, 1f, dim);
            GUI.DrawTexture(new Rect(cx - gapPx - len, cy - thick * 0.5f, len, thick), _white);
            GUI.DrawTexture(new Rect(cx + gapPx, cy - thick * 0.5f, len, thick), _white);
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy - gapPx - len, thick, len), _white);
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy + gapPx, thick, len), _white);
            GUI.color = new Color(1f, 1f, 1f, 0.85f * (weapon.IsReloading ? 0.4f : 1f));
            GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), _white);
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
            float right = vw - 56f;
            float bottom = VH - 62f;

            string txt = weapon.IsReloading ? "装填中" : (weapon.Ammo + " / " + weapon.MagSize);
            Color col;
            if (weapon.IsReloading) col = new Color(1f, 0.74f, 0.38f, 0.95f);
            else if (weapon.Ammo <= 5) col = new Color(1f, 0.45f, 0.32f, 1f);
            else col = new Color(1f, 1f, 1f, 0.95f);

            _big.alignment = TextAnchor.LowerRight;
            _big.normal.textColor = col;
            GUI.Label(new Rect(right - 460f, bottom - 64f, 460f, 68f), txt, _big);

            if (weapon.IsReloading)
            {
                const float w = 150f;
                float top = bottom + 8f;
                GUI.color = new Color(1f, 1f, 1f, 0.16f);
                GUI.DrawTexture(new Rect(right - w, top, w, 3f), _white);
                GUI.color = new Color(1f, 0.8f, 0.45f, 0.95f);
                GUI.DrawTexture(new Rect(right - w, top, w * weapon.ReloadProgress, 3f), _white);
                GUI.color = Color.white;
            }
        }

        // ============================================================
        // 顶部：倒计时 + 剩余守卫
        // ============================================================
        void DrawTimer(float cx)
        {
            if (director == null) return;
            float t = Mathf.Max(0f, director.TimeLeft);
            int m = Mathf.FloorToInt(t / 60f);
            int sec = Mathf.CeilToInt(t - m * 60f);
            if (sec >= 60)
            {
                m++;
                sec -= 60;
            }
            bool urgent = t <= 30f;
            Color col = urgent
                ? new Color(1f, 0.42f, 0.34f, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 6f)))
                : new Color(1f, 1f, 1f, 0.95f);

            _title.alignment = TextAnchor.MiddleCenter;
            _title.fontSize = 46;
            _title.normal.textColor = col;
            GUI.Label(new Rect(cx - 200f, 18f, 400f, 58f), m.ToString("00") + ":" + sec.ToString("00"), _title);

            _sub.alignment = TextAnchor.MiddleCenter;
            _sub.fontSize = 20;
            _sub.normal.textColor = new Color(1f, 1f, 1f, 0.62f);
            GUI.Label(new Rect(cx - 200f, 76f, 400f, 28f), "剩余守卫  " + director.AliveGuards + " / " + director.TotalGuards, _sub);
        }

        // ============================================================
        // 左上：携带价值 + 背包格位 + 最佳纪录
        // ============================================================
        void DrawLootPanel()
        {
            if (inventory == null) return;
            const float x = 56f;

            _label.alignment = TextAnchor.UpperLeft;
            _label.fontSize = 19;
            _label.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
            GUI.Label(new Rect(x, 30f, 300f, 26f), "携带价值", _label);

            int total = inventory.TotalValue;
            _value.alignment = TextAnchor.UpperLeft;
            _value.normal.textColor = total > 0 ? new Color(1f, 0.84f, 0.42f, 0.98f) : new Color(1f, 1f, 1f, 0.82f);
            GUI.Label(new Rect(x, 52f, 420f, 50f), "¥ " + total.ToString("N0"), _value);

            // 背包格位
            float y = 114f;
            int cap = inventory.capacity;
            var items = inventory.Items;
            for (int i = 0; i < cap; i++)
            {
                float sx = x + i * 34f;
                if (i < items.Count)
                {
                    GUI.color = new Color(items[i].Color.r, items[i].Color.g, items[i].Color.b, 0.95f);
                    GUI.DrawTexture(new Rect(sx, y, 27f, 27f), _white);
                }
                else
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.11f);
                    GUI.DrawTexture(new Rect(sx, y, 27f, 27f), _white);
                }
            }
            GUI.color = Color.white;

            if (director != null)
            {
                _sub.alignment = TextAnchor.UpperLeft;
                _sub.fontSize = 19;
                _sub.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
                GUI.Label(new Rect(x, 156f, 420f, 26f), "最佳带出  ¥" + director.BestValue.ToString("N0"), _sub);
            }
        }

        // ============================================================
        // 左下：血量
        // ============================================================
        void DrawHealth()
        {
            if (health == null) return;
            const float x = 56f;
            float y = VH - 84f;
            float frac = health.Health01;

            _label.alignment = TextAnchor.LowerLeft;
            _label.fontSize = 22;
            _label.normal.textColor = frac < 0.32f ? new Color(1f, 0.45f, 0.36f, 1f) : new Color(1f, 1f, 1f, 0.9f);
            GUI.Label(new Rect(x, y - 38f, 260f, 30f), "生命  " + Mathf.CeilToInt(health.Health), _label);

            GUI.color = new Color(1f, 1f, 1f, 0.13f);
            GUI.DrawTexture(new Rect(x, y, 260f, 14f), _white);
            Color hpCol = Color.Lerp(new Color(1f, 0.36f, 0.30f, 0.95f), new Color(0.42f, 0.95f, 0.82f, 0.95f), frac);
            GUI.color = hpCol;
            GUI.DrawTexture(new Rect(x, y, 260f * frac, 14f), _white);
            GUI.color = Color.white;
        }

        // ============================================================
        // 受击红屏 / 低血量脉动
        // ============================================================
        void DrawVignette(float vw)
        {
            if (health == null) return;
            float flash = health.DamageFlash;
            float low = health.Health01 < 0.32f ? (0.32f - health.Health01) / 0.32f : 0f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.5f);
            float edge = flash * 0.30f + low * (0.10f + 0.08f * pulse);
            if (flash <= 0.002f && edge <= 0.002f) return;

            GUI.color = new Color(1f, 0.10f, 0.07f, flash * 0.10f + low * 0.03f);
            GUI.DrawTexture(new Rect(0f, 0f, vw, VH), _white);

            GUI.color = new Color(1f, 0.10f, 0.07f, Mathf.Clamp01(edge));
            const float T = 110f;
            GUI.DrawTexture(new Rect(0f, 0f, vw, T * 0.6f), _white);
            GUI.DrawTexture(new Rect(0f, VH - T * 0.6f, vw, T * 0.6f), _white);
            GUI.DrawTexture(new Rect(0f, 0f, T * 0.6f, VH), _white);
            GUI.DrawTexture(new Rect(vw - T * 0.6f, 0f, T * 0.6f, VH), _white);
            GUI.color = Color.white;
        }

        // ============================================================
        // 中下：交互提示 + 进度条（搜索 / 撤离）
        // ============================================================
        void DrawPrompt(float cx)
        {
            if (director == null || !director.IsRaiding) return;
            string p = director.PromptText;
            if (string.IsNullOrEmpty(p)) return;

            float w = 460f;
            float x = cx - w * 0.5f;
            float y = VH - 196f;

            _prompt.alignment = TextAnchor.MiddleCenter;
            _prompt.normal.textColor = new Color(1f, 0.9f, 0.66f, 0.96f);
            GUI.Label(new Rect(x, y, w, 36f), p, _prompt);

            float prog = Mathf.Clamp01(director.PromptProgress);
            if (prog > 0.001f)
            {
                float bx = cx - 130f;
                float by = y + 48f;
                GUI.color = new Color(1f, 1f, 1f, 0.16f);
                GUI.DrawTexture(new Rect(bx, by, 260f, 6f), _white);
                GUI.color = new Color(1f, 0.82f, 0.45f, 0.96f);
                GUI.DrawTexture(new Rect(bx, by, 260f * prog, 6f), _white);
                GUI.color = Color.white;
            }
        }

        // ============================================================
        // 右上：拾取浮动提示
        // ============================================================
        void DrawToasts(float vw)
        {
            int shown = 0;
            for (int i = _toasts.Count - 1; i >= 0 && shown < 6; i--)
            {
                float age = Time.time - _toasts[i].Time;
                if (age > ToastLife) continue;
                float a = Mathf.Clamp01((ToastLife - age) / 0.5f);
                float y = 300f + shown * 34f;
                _sub.alignment = TextAnchor.MiddleRight;
                _sub.fontSize = 22;
                Color c = _toasts[i].Color;
                _sub.normal.textColor = new Color(c.r, c.g, c.b, a);
                GUI.Label(new Rect(vw - 56f - 600f, y, 600f, 30f), _toasts[i].Text, _sub);
                shown++;
            }
        }

        // ============================================================
        // 底部操作提示 / 点击继续
        // ============================================================
        void DrawHints(float vw)
        {
            _small.alignment = TextAnchor.LowerCenter;
            _small.fontSize = 18;
            _small.normal.textColor = new Color(1f, 1f, 1f, 0.48f);
            GUI.Label(new Rect(0f, VH - 44f, vw, 28f),
                "WASD 移动    SHIFT 冲刺    SPACE 跳跃    LMB 射击    R 装填    F 搜索 / 撤离    ESC 鼠标", _small);
        }

        void DrawClickToResume(float vw, float cy)
        {
            GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.62f);
            GUI.DrawTexture(new Rect(vw * 0.5f - 210f, cy - 200f, 420f, 60f), _white);
            GUI.color = Color.white;
            _prompt.alignment = TextAnchor.MiddleCenter;
            _prompt.normal.textColor = new Color(1f, 0.86f, 0.55f, 0.98f);
            GUI.Label(new Rect(vw * 0.5f - 210f, cy - 200f, 420f, 60f), "点击画面继续游戏", _prompt);
        }

        // ============================================================
        // 结算面板
        // ============================================================
        void DrawEndOverlay(float vw)
        {
            var st = director.State;
            bool ok = st == RaidState.Extracted;
            float cx = vw * 0.5f;

            GUI.color = new Color(0.015f, 0.025f, 0.04f, 0.76f);
            GUI.DrawTexture(new Rect(0f, 0f, vw, VH), _white);
            GUI.color = Color.white;

            string title;
            Color titleCol;
            if (ok)
            {
                title = "撤离成功";
                titleCol = new Color(0.55f, 1f, 0.84f, 1f);
            }
            else if (st == RaidState.Dead)
            {
                title = "行动失败 · 阵亡";
                titleCol = new Color(1f, 0.45f, 0.36f, 1f);
            }
            else
            {
                title = "行动失败 · 超时未撤离";
                titleCol = new Color(1f, 0.45f, 0.36f, 1f);
            }

            _title.alignment = TextAnchor.MiddleCenter;
            _title.fontSize = 78;
            _title.normal.textColor = titleCol;
            GUI.Label(new Rect(cx - 600f, 320f, 1200f, 104f), title, _title);

            string line1 = ok
                ? "带出 " + director.LastRunCount + " 件物资 · 总价值  ¥" + director.LastRunValue.ToString("N0")
                : "损失 " + director.LastRunCount + " 件物资 · ¥" + director.LastRunValue.ToString("N0") + " 未能带出";
            _sub.alignment = TextAnchor.MiddleCenter;
            _sub.fontSize = 30;
            _sub.normal.textColor = new Color(1f, 1f, 1f, 0.93f);
            GUI.Label(new Rect(cx - 700f, 448f, 1400f, 44f), line1, _sub);

            bool record = ok && director.IsNewRecord;
            string line2 = record
                ? "新纪录！历史最高带出  ¥" + director.BestValue.ToString("N0")
                : "历史最高带出  ¥" + director.BestValue.ToString("N0");
            _sub.fontSize = 24;
            _sub.normal.textColor = record ? new Color(1f, 0.82f, 0.42f, 0.98f) : new Color(1f, 1f, 1f, 0.58f);
            GUI.Label(new Rect(cx - 700f, 502f, 1400f, 36f), line2, _sub);

            float pulse = 0.58f + 0.42f * Mathf.Abs(Mathf.Sin(Time.time * 3.2f));
            _prompt.alignment = TextAnchor.MiddleCenter;
            _prompt.fontSize = 27;
            _prompt.normal.textColor = new Color(1f, 0.9f, 0.64f, pulse);
            GUI.Label(new Rect(cx - 400f, 640f, 800f, 44f), "按  SPACE  重新部署", _prompt);

            _small.alignment = TextAnchor.MiddleCenter;
            _small.fontSize = 19;
            _small.normal.textColor = new Color(1f, 1f, 1f, 0.42f);
            GUI.Label(new Rect(cx - 400f, 694f, 800f, 30f), "重新部署后：箱子重新随机 · 守卫全部复位 · 计时重置", _small);
        }
    }
}
