using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 程序化音效：不依赖任何外部音频资源，全部用代码合成波形。
    /// 白盒手感阶段立刻有听觉反馈，后续可无缝替换为正式音效资源。
    /// </summary>
    public static class SandboxSfx
    {
        const int SampleRate = 44100;

        static AudioSource s_Source;
        static AudioClip s_Shot, s_Hit, s_Kill, s_Land, s_Reload;
        static AudioClip s_Hurt, s_Pickup, s_Open, s_EnemyShot, s_Success, s_Fail;

        public static void Init(GameObject host)
        {
            if (s_Source != null) return;
            s_Source = host.AddComponent<AudioSource>();
            s_Source.playOnAwake = false;
            s_Source.spatialBlend = 0f;
            s_Source.volume = 0.6f;
            s_Shot = BuildShot();
            s_Hit = BuildHit();
            s_Kill = BuildKill();
            s_Land = BuildLand();
            s_Reload = BuildReload();
            s_Hurt = BuildHurt();
            s_Pickup = BuildPickup();
            s_Open = BuildOpen();
            s_EnemyShot = BuildEnemyShot();
            s_Success = BuildSuccess();
            s_Fail = BuildFail();
        }

        public static void PlayShot()
        {
            if (s_Source == null) return;
            s_Source.pitch = Random.Range(0.95f, 1.05f);
            s_Source.PlayOneShot(s_Shot, 0.85f);
        }

        public static void PlayHit()
        {
            if (s_Source == null) return;
            s_Source.pitch = Random.Range(0.99f, 1.07f);
            s_Source.PlayOneShot(s_Hit, 0.5f);
        }

        public static void PlayKill()
        {
            if (s_Source == null) return;
            s_Source.pitch = 1f;
            s_Source.PlayOneShot(s_Kill, 0.7f);
        }

        public static void PlayLand(float strength01)
        {
            if (s_Source == null) return;
            s_Source.pitch = 1f;
            s_Source.PlayOneShot(s_Land, Mathf.Lerp(0.22f, 0.8f, Mathf.Clamp01(strength01)));
        }

        public static void PlayReload()
        {
            if (s_Source == null) return;
            s_Source.pitch = 1f;
            s_Source.PlayOneShot(s_Reload, 0.5f);
        }

        public static void PlayHurt()
        {
            if (s_Source == null) return;
            s_Source.pitch = Random.Range(0.95f, 1.05f);
            s_Source.PlayOneShot(s_Hurt, 0.85f);
        }

        public static void PlayPickup()
        {
            if (s_Source == null) return;
            s_Source.pitch = Random.Range(0.96f, 1.04f);
            s_Source.PlayOneShot(s_Pickup, 0.6f);
        }

        public static void PlayOpen()
        {
            if (s_Source == null) return;
            s_Source.pitch = 1f;
            s_Source.PlayOneShot(s_Open, 0.6f);
        }

        public static void PlayEnemyShot()
        {
            if (s_Source == null) return;
            s_Source.pitch = Random.Range(0.92f, 1.08f);
            s_Source.PlayOneShot(s_EnemyShot, 0.55f);
        }

        public static void PlaySuccess()
        {
            if (s_Source == null) return;
            s_Source.pitch = 1f;
            s_Source.PlayOneShot(s_Success, 0.75f);
        }

        public static void PlayFail()
        {
            if (s_Source == null) return;
            s_Source.pitch = 1f;
            s_Source.PlayOneShot(s_Fail, 0.75f);
        }

        // ---------------- 波形合成 ----------------

        // 枪声：低通噪声 + 下滑低频“炮膛声” + 极短高频爆裂
        static AudioClip BuildShot()
        {
            int n = (int)(0.16f * SampleRate);
            var data = new float[n];
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = Random.value * 2f - 1f;
                lp += (noise - lp) * 0.42f;
                phase += 2f * Mathf.PI * Mathf.Lerp(155f, 50f, Mathf.Clamp01(t / 0.09f)) / SampleRate;
                float body = Mathf.Sin(phase) * Mathf.Exp(-t * 34f) * 0.9f;
                float mix = (lp * 0.8f + body * 0.7f) * Mathf.Exp(-t * 42f) + noise * 0.28f * Mathf.Exp(-t * 150f);
                data[i] = Mathf.Clamp(mix, -1f, 1f);
            }
            return Build("sfx_shot", data);
        }

        // 命中提示：清脆短促的高频 tick
        static AudioClip BuildHit()
        {
            int n = (int)(0.055f * SampleRate);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                phase += 2f * Mathf.PI * Mathf.Lerp(2400f, 1500f, t / 0.055f) / SampleRate;
                data[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 85f) * 0.6f;
            }
            return Build("sfx_hit", data);
        }

        // 击杀提示：上扬的双段提示音
        static AudioClip BuildKill()
        {
            int n = (int)(0.22f * SampleRate);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float f = t < 0.07f ? Mathf.Lerp(720f, 1480f, t / 0.07f) : 1480f;
                phase += 2f * Mathf.PI * f / SampleRate;
                float env = Mathf.Exp(-t * 15f) * Mathf.Clamp01(t / 0.005f);
                data[i] = (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 1.5f) * 0.2f) * env * 0.85f;
            }
            return Build("sfx_kill", data);
        }

        // 落地闷响：低频下滑 + 低通噪声
        static AudioClip BuildLand()
        {
            int n = (int)(0.14f * SampleRate);
            var data = new float[n];
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = Random.value * 2f - 1f;
                lp += (noise - lp) * 0.18f;
                phase += 2f * Mathf.PI * Mathf.Lerp(115f, 46f, Mathf.Clamp01(t / 0.1f)) / SampleRate;
                float mix = Mathf.Sin(phase) * Mathf.Exp(-t * 30f) * 0.9f + lp * Mathf.Exp(-t * 45f) * 0.8f;
                data[i] = Mathf.Clamp(mix, -1f, 1f);
            }
            return Build("sfx_land", data);
        }

        // 装填：两下机械咔嗒
        static AudioClip BuildReload()
        {
            int n = (int)(0.18f * SampleRate);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = Random.value * 2f - 1f;
                lp += (noise - lp) * 0.5f;
                float e = 0f;
                if (t < 0.03f) e = Mathf.Exp(-t * 140f);
                else if (t > 0.08f && t < 0.14f) e = Mathf.Exp(-(t - 0.08f) * 110f) * 0.8f;
                data[i] = Mathf.Clamp(lp * e * 1.1f, -1f, 1f);
            }
            return Build("sfx_reload", data);
        }

        // 受伤：闷响 + 短促噪声冲击
        static AudioClip BuildHurt()
        {
            int n = (int)(0.18f * SampleRate);
            var data = new float[n];
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = Random.value * 2f - 1f;
                lp += (noise - lp) * 0.22f;
                phase += 2f * Mathf.PI * Mathf.Lerp(150f, 58f, Mathf.Clamp01(t / 0.12f)) / SampleRate;
                float mix = Mathf.Sin(phase) * Mathf.Exp(-t * 26f) * 0.95f + lp * Mathf.Exp(-t * 40f) * 0.9f;
                data[i] = Mathf.Clamp(mix, -1f, 1f);
            }
            return Build("sfx_hurt", data);
        }

        // 拾取/入包：清脆的两段上扬提示音
        static AudioClip BuildPickup()
        {
            int n = (int)(0.17f * SampleRate);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float f = t < 0.065f ? 1175f : 1568f;
                phase += 2f * Mathf.PI * f / SampleRate;
                float env = Mathf.Exp(-t * 17f) * Mathf.Clamp01(t / 0.004f);
                data[i] = Mathf.Sin(phase) * env * 0.6f;
            }
            return Build("sfx_pickup", data);
        }

        // 开箱：咔哒 + 短促滑动 + 落锁
        static AudioClip BuildOpen()
        {
            int n = (int)(0.28f * SampleRate);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = Random.value * 2f - 1f;
                lp += (noise - lp) * 0.3f;
                float e = 0f;
                if (t < 0.03f) e = Mathf.Exp(-t * 130f);
                else if (t > 0.05f && t < 0.19f) e = 0.35f * Mathf.Sin((t - 0.05f) / 0.14f * Mathf.PI);
                else if (t > 0.21f && t < 0.26f) e = Mathf.Exp(-(t - 0.21f) * 110f) * 0.8f;
                data[i] = Mathf.Clamp(lp * e * 1.2f, -1f, 1f);
            }
            return Build("sfx_open", data);
        }

        // 敌人开火：低沉的下行能量弹声
        static AudioClip BuildEnemyShot()
        {
            int n = (int)(0.22f * SampleRate);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                phase += 2f * Mathf.PI * Mathf.Lerp(880f, 250f, Mathf.Clamp01(t / 0.18f)) / SampleRate;
                float env = Mathf.Exp(-t * 17f) * Mathf.Clamp01(t / 0.004f);
                data[i] = (Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.18f) * env * 0.8f;
            }
            return Build("sfx_enemy_shot", data);
        }

        // 撤离成功：上行四音
        static AudioClip BuildSuccess()
        {
            int n = (int)(0.62f * SampleRate);
            var data = new float[n];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                int idx = Mathf.Min(notes.Length - 1, (int)(t / 0.12f));
                float lt = t - idx * 0.12f;
                float env = Mathf.Exp(-lt * 7.5f) * Mathf.Clamp01(lt / 0.008f);
                float phase = 2f * Mathf.PI * notes[idx] * lt;
                data[i] = (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2f) * 0.12f) * env * 0.7f;
            }
            return Build("sfx_success", data);
        }

        // 撤离失败：下行两音
        static AudioClip BuildFail()
        {
            int n = (int)(0.52f * SampleRate);
            var data = new float[n];
            float[] notes = { 311.13f, 207.65f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                int idx = t < 0.2f ? 0 : 1;
                float lt = idx == 0 ? t : t - 0.2f;
                float env = Mathf.Exp(-lt * 5.5f) * Mathf.Clamp01(lt / 0.01f);
                float phase = 2f * Mathf.PI * notes[idx] * lt;
                data[i] = (Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2f) * 0.15f) * env * 0.75f;
            }
            return Build("sfx_fail", data);
        }

        static AudioClip Build(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
