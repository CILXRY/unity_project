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

        static AudioClip Build(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
